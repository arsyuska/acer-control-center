using System.IO;
using System.Windows;
using System.Windows.Threading;
using AcerControlCenter.App.Services;
using AcerControlCenter.App.ViewModels;
using AcerControlCenter.Core;
using AcerControlCenter.Hardware;

namespace AcerControlCenter.App;

/// <summary>Composition root: the only place that knows which concrete services are used.</summary>
public partial class App : Application
{
    private SingleInstance? _instance;
    private bool _failed;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instance = SingleInstance.TryAcquire(() => Dispatcher.BeginInvoke(ActivateMainWindow));
        if (_instance is null)
        {
            Shutdown();
            return;
        }

        DispatcherUnhandledException += OnUnhandledException;

        var preferences = PreferencesStore.Load();
        Localizer.Instance.Language = preferences.Language;
        ThemeService.Apply(preferences.DarkTheme);

        var hardware = HardwareCatalog.Detect();
        var viewModel = new MainViewModel(hardware, new TelemetryEngine(hardware.Sources), preferences);
        MainWindow = new MainWindow(viewModel);
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _instance?.Dispose();
        base.OnExit(e);
    }

    private void ActivateMainWindow()
    {
        if (MainWindow is not { } window) return;
        if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
        window.Activate();
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        if (_failed) return; // report the first failure only
        _failed = true;

        try
        {
            Directory.CreateDirectory(PreferencesStore.Folder);
            File.AppendAllText(Path.Combine(PreferencesStore.Folder, "error.log"), $"{DateTime.Now:O} {e.Exception}{Environment.NewLine}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }

        MessageBox.Show(e.Exception.Message, "Acer Control Center", MessageBoxButton.OK, MessageBoxImage.Error);
        Shutdown(1);
    }
}
