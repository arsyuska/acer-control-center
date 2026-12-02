using System.Collections.ObjectModel;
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

    public ControlViewModel(HardwareProfile hardware)
    {
        _hardware = hardware;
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
                RefreshRates.Add(new OptionViewModel(RateLabel(rate), null, () => _ = ApplyAsync(() => _hardware.Display!.TrySetRefreshRate(rate))));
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
    }

    private static string RateLabel(int rate) => $"{rate} Hz";

    private OptionViewModel Power(PowerMode mode, string icon) =>
        new(mode.ToString(), icon, () => _ = ApplyAsync(() => _hardware.PowerMode!.TrySetMode(mode)));

    private async Task ApplyAsync(Func<bool> change)
    {
        Failed = !await Task.Run(change);
        await RefreshAsync();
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
