using System.Management;
using System.Runtime.InteropServices;
using AcerControlCenter.Core;

namespace AcerControlCenter.Hardware.Controls;

/// <summary>Built-in panel brightness via WMI. Returns null on desktops and external monitors.</summary>
public sealed class WmiBrightnessController : IBrightnessController
{
    private const string Scope = @"root\WMI";
    private readonly CachedValue<int?> _brightness = new(Query, TimeSpan.FromSeconds(3));

    public int? GetBrightness() => _brightness.Value;

    public bool TrySetBrightness(int percent)
    {
        try
        {
            var done = false;
            using var searcher = new ManagementObjectSearcher(Scope, "SELECT * FROM WmiMonitorBrightnessMethods");
            using var results = searcher.Get();
            foreach (var item in results)
            {
                using var monitor = (ManagementObject)item;
                monitor.InvokeMethod("WmiSetBrightness", [1u, (byte)Math.Clamp(percent, BrightnessLimits.Minimum, BrightnessLimits.Maximum)]);
                done = true;
            }

            _brightness.Invalidate();
            return done;
        }
        catch (Exception exception) when (exception is ManagementException or COMException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static int? Query()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(Scope, "SELECT CurrentBrightness FROM WmiMonitorBrightness");
            using var results = searcher.Get();
            foreach (var monitor in results)
            {
                using (monitor) return Convert.ToInt32(monitor["CurrentBrightness"]);
            }
        }
        catch (Exception exception) when (exception is ManagementException or COMException or UnauthorizedAccessException)
        {
        }

        return null;
    }
}
