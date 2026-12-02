namespace AcerControlCenter.Core;

/// <summary>
/// Merges all sources into one snapshot. Each source has its own in-memory cache, timeout and
/// exponential back-off, so a slow or missing source never blocks or breaks the others.
/// </summary>
public sealed class TelemetryEngine
{
    public static readonly TimeSpan MaxBackoff = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan MinBackoff = TimeSpan.FromSeconds(2);

    private readonly Slot[] _slots;
    private readonly TimeProvider _time;
    private readonly TimeSpan _timeout;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <param name="sources">Ordered by priority: when two sources report one metric, the first wins.</param>
    public TelemetryEngine(IEnumerable<ITelemetrySource> sources, TimeProvider? time = null, TimeSpan? timeout = null)
    {
        _slots = sources.Select(source => new Slot(source)).ToArray();
        _time = time ?? TimeProvider.System;
        _timeout = timeout ?? TimeSpan.FromSeconds(3);
    }

    public async Task<TelemetrySnapshot> ReadAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Power state comes from the always-on sources, so those are read first.
            await RefreshAsync(_slots.Where(slot => !slot.Source.PausesOnBattery), cancellationToken).ConfigureAwait(false);
            var onBattery = Merge()[Metric.OnAcPower] == 0;

            var powerHungry = _slots.Where(slot => slot.Source.PausesOnBattery).ToArray();
            if (onBattery)
            {
                foreach (var slot in powerHungry) slot.Pause();
            }
            else
            {
                await RefreshAsync(powerHungry, cancellationToken).ConfigureAwait(false);
            }

            var statuses = Array.ConvertAll(_slots, slot => new SourceStatus(slot.Source.Id, slot.State));
            return new TelemetrySnapshot(Merge(), statuses, _time.GetUtcNow());
        }
        finally
        {
            _gate.Release();
        }
    }

    private MetricSet Merge()
    {
        var merged = new MetricSet();
        foreach (var slot in _slots)
        {
            if (slot.Cached is { } values) merged.FillFrom(values);
        }

        return merged;
    }

    private Task RefreshAsync(IEnumerable<Slot> slots, CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow();
        var due = slots.Where(slot => now >= slot.NextRead).Select(slot => RefreshSlotAsync(slot, cancellationToken)).ToArray();
        return Task.WhenAll(due);
    }

    private async Task RefreshSlotAsync(Slot slot, CancellationToken cancellationToken)
    {
        MetricSet? values = null;
        // A source that ignored its timeout is still running: never start a second copy of it.
        if (slot.Running is not { IsCompleted: false })
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(_timeout);
            try
            {
                var token = timeout.Token;
                slot.Running = Task.Run(() => slot.Source.ReadAsync(token), token);
                values = await slot.Running.WaitAsync(token).ConfigureAwait(false);
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                // Isolation boundary: hardware drivers can fail in any way. Report "unavailable" and retry later.
            }
        }

        var now = _time.GetUtcNow();
        if (values is { IsEmpty: false })
        {
            slot.Succeed(values, now + slot.Source.CacheDuration);
        }
        else
        {
            slot.Fail(now);
        }
    }

    private sealed class Slot(ITelemetrySource source)
    {
        private int _failures;

        public ITelemetrySource Source { get; } = source;
        public MetricSet? Cached { get; private set; }
        public DateTimeOffset NextRead { get; private set; } = DateTimeOffset.MinValue;
        public SourceState State { get; private set; } = SourceState.Unavailable;
        public Task<MetricSet?>? Running { get; set; }

        public void Succeed(MetricSet values, DateTimeOffset nextRead) =>
            (Cached, NextRead, State, _failures) = (values, nextRead, SourceState.Online, 0);

        public void Fail(DateTimeOffset now)
        {
            _failures = Math.Min(_failures + 1, 6);
            var backoff = MinBackoff * Math.Pow(2, _failures - 1);
            (Cached, NextRead, State) = (null, now + (backoff < MaxBackoff ? backoff : MaxBackoff), SourceState.Unavailable);
        }

        public void Pause() => (Cached, NextRead, State) = (null, DateTimeOffset.MinValue, SourceState.Paused);
    }
}
