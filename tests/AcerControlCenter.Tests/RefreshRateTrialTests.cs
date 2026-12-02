using AcerControlCenter.Core;
using Xunit;

namespace AcerControlCenter.Tests;

public sealed class RefreshRateTrialTests
{
    private sealed class FakeDisplay : IDisplayController
    {
        public int Rate { get; private set; } = 240;
        public int Saved { get; private set; } = 240;
        public bool Refuses { get; set; }
        public IReadOnlyList<int> GetRefreshRates() => [60, 144, 240];
        public int? GetRefreshRate() => Rate;

        public bool TryApplyRefreshRate(int hertz, bool persist)
        {
            if (Refuses) return false;
            Rate = hertz;
            if (persist) Saved = hertz;
            return true;
        }
    }

    private readonly FakeDisplay _display = new();
    private readonly ManualTime _time = new();
    private RefreshRateTrial Create() => new(_display, _time);

    [Fact]
    public void Unconfirmed_rate_is_reverted_and_never_saved()
    {
        var trial = Create();
        Assert.True(trial.TryStart(60));
        Assert.Equal(240, _display.Saved);

        _time.Advance(14);
        trial.RevertIfExpired();
        Assert.Equal(60, _display.Rate);

        _time.Advance(1);
        trial.RevertIfExpired();
        Assert.Equal(240, _display.Rate);
        Assert.False(trial.IsPending);
    }

    [Fact]
    public void Confirmed_rate_is_saved()
    {
        var trial = Create();
        trial.TryStart(60);

        Assert.True(trial.Keep());
        Assert.Equal(60, _display.Saved);
        Assert.False(trial.IsPending);
    }

    [Fact]
    public void Late_confirmation_reverts_instead()
    {
        var trial = Create();
        trial.TryStart(60);
        _time.Advance(16);

        trial.Keep();

        Assert.Equal(240, _display.Rate);
        Assert.Equal(240, _display.Saved);
    }

    [Fact]
    public void Switching_again_still_reverts_to_the_last_confirmed_rate()
    {
        var trial = Create();
        trial.TryStart(60);
        trial.TryStart(144);

        trial.Revert();

        Assert.Equal(240, _display.Rate);
    }

    [Fact]
    public void Refused_revert_stays_pending_and_can_be_retried()
    {
        var trial = Create();
        trial.TryStart(60);
        _display.Refuses = true;
        Assert.False(trial.Revert());
        Assert.True(trial.IsPending);

        _display.Refuses = false;
        Assert.True(trial.Revert());
        Assert.Equal(240, _display.Rate);
    }

    [Fact]
    public void Choosing_the_current_rate_asks_nothing()
    {
        var trial = Create();

        Assert.True(trial.TryStart(240));
        Assert.False(trial.IsPending);
    }
}
