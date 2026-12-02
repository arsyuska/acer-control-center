using System.Windows.Input;
using AcerControlCenter.App.Services;
using AcerControlCenter.Core;

namespace AcerControlCenter.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(1.5);

    private readonly TelemetryEngine _engine;
    private readonly Preferences _preferences;
    private readonly SemaphoreSlim _wake = new(0, 1);
    private TelemetrySnapshot? _latest;
    private NavigationItem _selected;
    private bool _isPaused;

    public MainViewModel(HardwareProfile hardware, TelemetryEngine engine, Preferences preferences)
    {
        _engine = engine;
        _preferences = preferences;

        Overview = new OverviewViewModel(hardware.Device);
        Control = new ControlViewModel(hardware);
        Device = new DeviceViewModel(hardware.Device);
        Pages =
        [
            new NavigationItem("Overview", "Icon.Dashboard", Overview),
            new NavigationItem("Control", "Icon.Tune", Control),
            new NavigationItem("Device", "Icon.LaptopWindows", Device),
        ];

        _selected = Pages[Math.Clamp(preferences.Page, 0, Pages.Count - 1)];
        _selected.IsSelected = true;
        foreach (var page in Pages) page.Selected += Select;

        ToggleThemeCommand = new RelayCommand(ToggleTheme);
        ToggleLanguageCommand = new RelayCommand(ToggleLanguage);
    }

    public OverviewViewModel Overview { get; }
    public ControlViewModel Control { get; }
    public DeviceViewModel Device { get; }
    public IReadOnlyList<NavigationItem> Pages { get; }
    public ICommand ToggleThemeCommand { get; }
    public ICommand ToggleLanguageCommand { get; }

    public NavigationItem Selected
    {
        get => _selected;
        private set => Set(ref _selected, value);
    }

    public string ThemeIcon => _preferences.DarkTheme ? "Icon.LightMode" : "Icon.DarkMode";

    /// <summary>Set while the window is minimized: no polling, no CPU use.</summary>
    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            if (Set(ref _isPaused, value) && !value && _wake.CurrentCount == 0) _wake.Release();
        }
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                if (!IsPaused)
                {
                    _latest = await _engine.ReadAsync(cancellationToken);
                    Apply(_latest);
                    if (Selected.Content == Control) await Control.RefreshAsync();
                }

                await _wake.WaitAsync(IsPaused ? Timeout.InfiniteTimeSpan : RefreshInterval, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void Apply(TelemetrySnapshot snapshot)
    {
        Overview.Apply(snapshot);
        Device.Apply(snapshot.Sources);
    }

    private async void Select(NavigationItem page)
    {
        Selected = page;
        _preferences.Page = Pages.TakeWhile(item => item != page).Count();
        PreferencesStore.Save(_preferences);
        if (page.Content == Control) await Control.RefreshAsync();
    }

    private void ToggleTheme()
    {
        _preferences.DarkTheme = !_preferences.DarkTheme;
        ThemeService.Apply(_preferences.DarkTheme);
        Raise(nameof(ThemeIcon));
        PreferencesStore.Save(_preferences);
    }

    private void ToggleLanguage()
    {
        Localizer.Instance.Language = _preferences.Language = Localizer.Instance.Language == "uk" ? "en" : "uk";
        if (_latest is { } snapshot) Apply(snapshot);
        PreferencesStore.Save(_preferences);
    }
}

public sealed class NavigationItem(string titleKey, string icon, ObservableObject content) : ObservableObject
{
    private bool _isSelected;

    public event Action<NavigationItem>? Selected;

    public string TitleKey { get; } = titleKey;
    public string Icon { get; } = icon;
    public ObservableObject Content { get; } = content;
    public string Title => Localizer.Instance[TitleKey];

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (Set(ref _isSelected, value) && value) Selected?.Invoke(this);
        }
    }

    public void RefreshTitle() => Raise(nameof(Title));
}
