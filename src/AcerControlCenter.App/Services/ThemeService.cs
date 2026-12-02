using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace AcerControlCenter.App.Services;

public static class ThemeService
{
    private const int DarkModeAttribute = 20;
    private const int CornerPreferenceAttribute = 33;
    private const int RoundCorners = 2;

    private static bool _dark = true;

    public static void Apply(bool dark)
    {
        _dark = dark;
        Application.Current.Resources.MergedDictionaries[0] = new ResourceDictionary
        {
            Source = new Uri($"Themes/{(dark ? "Dark" : "Light")}.xaml", UriKind.Relative),
        };

        foreach (Window window in Application.Current.Windows) ApplyToFrame(window);
    }

    /// <summary>Matches the native frame (shadow, rounded corners) to the theme.</summary>
    public static void ApplyToFrame(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == 0) return;

        var dark = _dark ? 1 : 0;
        var corners = RoundCorners;
        _ = DwmSetWindowAttribute(handle, DarkModeAttribute, ref dark, sizeof(int));
        // Ignored by Windows 10, which has no rounded corners.
        _ = DwmSetWindowAttribute(handle, CornerPreferenceAttribute, ref corners, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);
}
