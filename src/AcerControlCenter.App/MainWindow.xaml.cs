using System.ComponentModel;
using System.Windows;
using AcerControlCenter.App.Services;
using AcerControlCenter.App.ViewModels;

namespace AcerControlCenter.App;

/// <summary>Window plumbing only. All behaviour lives in the view models.</summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly CancellationTokenSource _lifetime = new();

    public MainWindow(MainViewModel viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
        // Fit small or heavily scaled screens.
        Height = Math.Max(MinHeight, Math.Min(Height, SystemParameters.WorkArea.Height));
        DataContext = viewModel;
        Localizer.Instance.PropertyChanged += OnLanguageChanged;
        Loaded += async (_, _) => await _viewModel.RunAsync(_lifetime.Token);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        ThemeService.ApplyToFrame(this);
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        _viewModel.IsPaused = WindowState == WindowState.Minimized;
        // A borderless maximized window overhangs the screen by the resize frame.
        Root.Margin = new Thickness(WindowState == WindowState.Maximized ? 7 : 0);
        MaximizeIcon.Key = WindowState == WindowState.Maximized ? "Icon.FilterNone" : "Icon.CropSquare";
    }

    protected override void OnClosed(EventArgs e)
    {
        _lifetime.Cancel();
        _viewModel.Control.CancelTrial();
        Localizer.Instance.PropertyChanged -= OnLanguageChanged;
        base.OnClosed(e);
    }

    private void OnLanguageChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(Localizer.Language)) return;
        foreach (var page in _viewModel.Pages) page.RefreshTitle();
        _viewModel.Control.RefreshLabels();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
