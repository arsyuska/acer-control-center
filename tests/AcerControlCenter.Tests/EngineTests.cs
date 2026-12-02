using AcerControlCenter.Core;
using Xunit;

namespace AcerControlCenter.Tests;

internal sealed class ManualTime : TimeProvider
{
    private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => _now;
    public void Advance(double seconds) => _now = _now.AddSeconds(seconds);
}

internal sealed class FakeSource(string id, Func<MetricSet?> read, double cacheSeconds = 0, bool pauses = false) : ITelemetrySource
{
    public int Reads { get; private set; }
    public string Id => id;
    public TimeSpan CacheDuration => TimeSpan.FromSeconds(cacheSeconds);
    public bool PausesOnBattery => pauses;

    public Task<MetricSet?> ReadAsync(CancellationToken cancellationToken)
    {
        Reads++;
        return Task.FromResult(read());
    }
}

public sealed class EngineTests
{
    private static MetricSet Values(Metric metric, double value) => new() { [metric] = value };

    [Fact]
    public async Task First_source_wins_and_gaps_are_filled_by_the_next()
    {
        var first = new FakeSource("a", () => Values(Metric.GpuTemperature, 50));
        var second = new FakeSource("b", () => new MetricSet { [Metric.GpuTemperature] = 90, [Metric.GpuLoad] = 10 });

        var snapshot = await new TelemetryEngine([first, second]).ReadAsync();

        Assert.Equal(50, snapshot.Values[Metric.GpuTemperature]);
        Assert.Equal(10, snapshot.Values[Metric.GpuLoad]);
    }

    [Fact]
    public async Task Readings_are_served_from_memory_until_they_expire()
    {
        var time = new ManualTime();
        var source = new FakeSource("a", () => Values(Metric.CpuLoad, 1), cacheSeconds: 10);
        var engine = new TelemetryEngine([source], time);

        await engine.ReadAsync();
        time.Advance(9);
        var cached = await engine.ReadAsync();
        Assert.Equal(1, source.Reads);
        Assert.Equal(1, cached.Values[Metric.CpuLoad]);

        time.Advance(2);
        await engine.ReadAsync();
        Assert.Equal(2, source.Reads);
    }

    [Fact]
    public async Task A_failing_source_is_isolated_and_retried_with_backoff()
    {
        var time = new ManualTime();
        var broken = new FakeSource("broken", () => throw new DllNotFoundException());
        var healthy = new FakeSource("ok", () => Values(Metric.CpuLoad, 5));
        var engine = new TelemetryEngine([broken, healthy], time);

        var snapshot = await engine.ReadAsync();
        Assert.Equal(5, snapshot.Values[Metric.CpuLoad]);
        Assert.Equal(SourceState.Unavailable, snapshot.Sources[0].State);

        time.Advance(1);
        await engine.ReadAsync();
        Assert.Equal(1, broken.Reads);

        time.Advance(2); // past the first 2 s back-off
        await engine.ReadAsync();
        Assert.Equal(2, broken.Reads);

        time.Advance(2); // second back-off is 4 s
        await engine.ReadAsync();
        Assert.Equal(2, broken.Reads);
    }

    [Fact]
    public async Task Power_hungry_sources_pause_on_battery_and_resume_at_once()
    {
        double onAc = 0;
        var power = new FakeSource("windows", () => Values(Metric.OnAcPower, onAc));
        var gpu = new FakeSource("gpu", () => Values(Metric.GpuLoad, 40), cacheSeconds: 30, pauses: true);
        var engine = new TelemetryEngine([power, gpu]);

        var paused = await engine.ReadAsync();
        Assert.Equal(0, gpu.Reads);
        Assert.Null(paused.Values[Metric.GpuLoad]);
        Assert.Equal(SourceState.Paused, paused.Sources[1].State);

        onAc = 1;
        var resumed = await engine.ReadAsync();
        Assert.Equal(40, resumed.Values[Metric.GpuLoad]);
    }

    [Fact]
    public async Task A_hanging_source_times_out_and_is_not_started_twice()
    {
        var hanging = new HangingSource();
        var time = new ManualTime();
        var engine = new TelemetryEngine([hanging], time, TimeSpan.FromMilliseconds(50));

        var snapshot = await engine.ReadAsync();
        time.Advance(120);
        await engine.ReadAsync();

        Assert.Equal(SourceState.Unavailable, snapshot.Sources[0].State);
        Assert.Equal(1, hanging.Reads);
    }

    private sealed class HangingSource : ITelemetrySource
    {
        private readonly TaskCompletionSource<MetricSet?> _never = new();
        public int Reads { get; private set; }
        public string Id => "hang";
        public TimeSpan CacheDuration => TimeSpan.Zero;
        public bool PausesOnBattery => false;

        public Task<MetricSet?> ReadAsync(CancellationToken cancellationToken)
        {
            Reads++;
            return _never.Task;
        }
    }
}
