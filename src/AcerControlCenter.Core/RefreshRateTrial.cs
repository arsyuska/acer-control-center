namespace AcerControlCenter.Core;

/// <summary>
/// A refresh rate change that undoes itself unless the user confirms it, so a mode the panel
/// cannot show never sticks. Nothing is saved to the registry before confirmation.
/// </summary>
public sealed class RefreshRateTrial(IDisplayController display, TimeProvider? time = null)
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private readonly Lock _lock = new();
    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private DateTimeOffset _deadline;
    private int? _previous;
    private int _candidate;

    public bool IsPending
    {
        get { lock (_lock) return _previous is not null; }
    }

    public int Candidate
    {
        get { lock (_lock) return _candidate; }
    }

    public int SecondsLeft
    {
        get
        {
            lock (_lock)
                return _previous is null ? 0 : Math.Max(0, (int)Math.Ceiling((_deadline - _time.GetUtcNow()).TotalSeconds));
        }
    }

    public bool TryStart(int hertz)
    {
        lock (_lock)
        {
            // While a trial runs, the way back is always the last confirmed rate.
            if (_previous == hertz) return Revert();
            if ((_previous ?? display.GetRefreshRate()) is not { } original) return false;
            if (_previous is null && original == hertz) return true;
            if (!display.TryApplyRefreshRate(hertz, persist: false)) return false;

            (_previous, _candidate, _deadline) = (original, hertz, _time.GetUtcNow() + Timeout);
            return true;
        }
    }

    public bool Keep()
    {
        lock (_lock)
        {
            if (_previous is null) return false;
            // A late confirmation must not save a mode that is already due to be undone.
            if (_time.GetUtcNow() >= _deadline) return Revert();
            if (!display.TryApplyRefreshRate(_candidate, persist: true)) return false;
            _previous = null;
            return true;
        }
    }

    /// <summary>Stays pending when Windows refuses, so the caller can retry.</summary>
    public bool Revert()
    {
        lock (_lock)
        {
            if (_previous is not { } previous) return true;
            if (!display.TryApplyRefreshRate(previous, persist: false)) return false;
            _previous = null;
            return true;
        }
    }

    public bool RevertIfExpired()
    {
        lock (_lock) return _previous is null || _time.GetUtcNow() < _deadline || Revert();
    }
}
