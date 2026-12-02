using AcerControlCenter.Core;
using AcerControlCenter.Hardware.Controls;
using AcerControlCenter.Hardware.Sources;

namespace AcerControlCenter.Hardware;

/// <summary>Source priorities: lower numbers win when two sources report the same metric.</summary>
public static class SourcePriority
{
    public const int Windows = 0;
    public const int Vendor = 10;
    public const int Graphics = 20;
}

/// <summary>Works on every Windows laptop: system load, memory, battery and standard controls.</summary>
public sealed class WindowsAdapter : IHardwareAdapter
{
    public bool Supports(DeviceInfo device) => true;

    public void Register(HardwareBuilder builder)
    {
        builder.AddSource(new WindowsSystemSource(), SourcePriority.Windows);
        if (WindowsPowerModeController.TryCreate() is { } power) builder.UsePowerMode(power);
        builder.UseDisplay(new WindowsDisplayController());
        builder.UseBrightness(new WmiBrightnessController());
    }
}

/// <summary>Acer laptops that run the NitroSense or PredatorSense background service.</summary>
public sealed class AcerAdapter : IHardwareAdapter
{
    public bool Supports(DeviceInfo device) =>
        device.Manufacturer.Contains("Acer", StringComparison.OrdinalIgnoreCase);

    public void Register(HardwareBuilder builder) => builder.AddSource(new AcerSenseSource(), SourcePriority.Vendor);
}

/// <summary>Any machine with the NVIDIA driver installed.</summary>
public sealed class NvidiaAdapter : IHardwareAdapter
{
    public bool Supports(DeviceInfo device) =>
        File.Exists(Path.Combine(Environment.SystemDirectory, "nvml.dll"));

    public void Register(HardwareBuilder builder) => builder.AddSource(new NvidiaSource(), SourcePriority.Graphics);
}

public static class HardwareCatalog
{
    /// <summary>Add new adapters to this list. Vendor adapters go before the generic Windows one.</summary>
    public static HardwareProfile Detect() => HardwareBuilder.Compose(
        DeviceInfoReader.Read(),
        [new AcerAdapter(), new NvidiaAdapter(), new WindowsAdapter()]);
}
