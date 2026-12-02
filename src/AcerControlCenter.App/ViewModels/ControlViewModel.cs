using System.Collections.ObjectModel;
using System.Windows.Input;
using AcerControlCenter.App.Services;
using AcerControlCenter.Core;

namespace AcerControlCenter.App.ViewModels;

public sealed class OptionViewModel(string labelKey, string? icon, Action select) : ObservableObject
{
    private bool _isSelected;

    /// <summary>A localisation key, or literal text such as "144 Hz".</summary>
    public string LabelKey { get; } = labelKey;
    public string Label => Localizer.Instance[LabelKey];
    public string? Icon { get; } = icon;

    /// <summary>Choosing an option (mouse, keyboard or screen reader) applies it.</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (Set(ref _isSelected, value) && value) select();
        }
    }

    /// <summary>Re-reads the state, which also reverts the toggle after a rejected change.</summary>
    public void Sync(bool selected)
    {
        _isSelected = selected;
        Raise(nameof(IsSelected));
    }

    public void RefreshLabel() => Raise(nameof(Label));
}

public sealed class ControlViewModel : ObservableObject
{
    private static readonly TimeSpan BrightnessDebounce = TimeSpan.FromMilliseconds(80);

    private readonly HardwareProfile _hardware;
    private double _brightness;
    private bool _hasBrightness;
    private bool _hasRefreshRates;
    private bool _failed;
    private bool _loaded;
    private int _brightnessRequest;
    private DateTime _brightnessTouched;
    private readonly RefreshRateTrial? _trial;
    private bool _countingDown;

    public ControlViewModel(HardwareProfile hardware)
    {
        _hardware = hardware;
        if (hardware.Display is not null) _trial = new RefreshRateTrial(hardware.Display);
        KeepRateCommand = new RelayCommand(() => _ = ApplyAsync(() => _trial!.Keep()));
        RevertRateCommand = new RelayCommand(() => _ = ApplyAsync(() => _trial!.Revert()));
        if (hardware.PowerMode is not null)
        {
            PowerModes =
            [
                Power(PowerMode.Efficiency, "Icon.Eco"),
                Power(PowerMode.Balanced, "Icon.Balance"),
                Power(PowerMode.Performance, "Icon.Bolt"),
            ];
        }
    }

    public IReadOnlyList<OptionViewModel> PowerModes { get; } = [];
    public ObservableCollection<OptionViewModel> RefreshRates { get; } = [];
    public bool HasPowerModes => PowerModes.Count > 0;
    public bool HasRefreshRates { get => _hasRefreshRates; private set => Set(ref _hasRefreshRates, value); }
    public bool HasBrightness { get => _hasBrightness; private set => Set(ref _hasBrightness, value); }
    public bool Failed { get => _failed; private set => Set(ref _failed, value); }
    public ICommand KeepRateCommand { get; }
    public ICommand RevertRateCommand { get; }
    public double MinimumBrightness => BrightnessLimits.Minimum;
    public double MaximumBrightness => BrightnessLimits.Maximum;
    public bool IsConfirming => _trial?.IsPending == true;
    public string ConfirmQuestion => string.Format(Localizer.Instance["KeepRate"], _trial?.Candidate);
    public string ConfirmCountdown => string.Format(Localizer.Instance["RevertIn"], _trial?.SecondsLeft);
    public bool IsEmpty => _loaded && !HasPowerModes && !HasRefreshRates && !HasBrightness;

    public double Brightness
    {
        get => _brightness;
        set
        {
            if (Set(ref _brightness, Math.Round(value))) _ = ApplyBrightnessAsync((int)_brightness);
        }
    }

    /// <summary>Reads the real state off the UI thread; slow queries are cached by the controllers.</summary>
    public async Task RefreshAsync()
    {
        var state = await Task.Run(() => (
            Mode: _hardware.PowerMode?.GetMode(),
            Rates: _hardware.Display?.GetRefreshRates() ?? [],
            Rate: _hardware.Display?.GetRefreshRate(),
            Brightness: _hardware.Brightness?.GetBrightness()));

        for (var i = 0; i < PowerModes.Count; i++) PowerModes[i].Sync(state.Mode == (PowerMode)i);

        HasRefreshRates = state.Rates.Count > 1;
        if (!RefreshRates.Select(option => option.LabelKey).SequenceEqual(state.Rates.Select(RateLabel)))
        {
            RefreshRates.Clear();
            foreach (var rate in state.Rates)
                RefreshRates.Add(new OptionViewModel(RateLabel(rate), null, () => _ = ChangeRateAsync(rate)));
        }

        for (var i = 0; i < RefreshRates.Count; i++) RefreshRates[i].Sync(state.Rates[i] == state.Rate);

        HasBrightness = state.Brightness is not null;
        // Never move the slider while the user is dragging it.
        if (state.Brightness is { } brightness && DateTime.UtcNow - _brightnessTouched > TimeSpan.FromSeconds(4))
            Set(ref _brightness, brightness, nameof(Brightness));

        _loaded = true;
        Raise(nameof(IsEmpty));
    }

    public void RefreshLabels()
    {
        foreach (var option in PowerModes) option.RefreshLabel();
        RaiseConfirmation();
    }

    /// <summary>Called on exit: an unconfirmed rate never outlives the app.</summary>
    public void CancelTrial() => _trial?.Revert();

    private async Task ChangeRateAsync(int rate)
    {
        await ApplyAsync(() => _trial!.TryStart(rate));
        await CountDownAsync();
    }

    // Runs on its own clock: it must fire even when the window is minimized or the screen is black.
    private async Task CountDownAsync()
    {
        if (_countingDown) return;
        _countingDown = true;
        try
        {
            while (_trial!.IsPending)
            {
                RaiseConfirmation();
                await Task.Delay(250);
                if (_trial.IsPending && _trial.SecondsLeft == 0) await ApplyAsync(() => _trial.RevertIfExpired());
            }
        }
        finally
        {
            _countingDown = false;
            RaiseConfirmation();
        }
    }

    private void RaiseConfirmation()
    {
        Raise(nameof(IsConfirming));
        Raise(nameof(ConfirmQuestion));
        Raise(nameof(ConfirmCountdown));
    }

    private static string RateLabel(int rate) => $"{rate} Hz";

    private OptionViewModel Power(PowerMode mode, string icon) =>
        new(mode.ToString(), icon, () => _ = ApplyAsync(() => _hardware.PowerMode!.TrySetMode(mode)));

    private async Task ApplyAsync(Func<bool> change)
    {
        Failed = !await Task.Run(change);
        await RefreshAsync();
        RaiseConfirmation();
    }

    private async Task ApplyBrightnessAsync(int percent)
    {
        _brightnessTouched = DateTime.UtcNow;
        var request = ++_brightnessRequest;
        await Task.Delay(BrightnessDebounce);
        if (request != _brightnessRequest) return; // a newer value replaced this one
        Failed = !await Task.Run(() => _hardware.Brightness!.TrySetBrightness(percent));
    }
}
