namespace AcerControlCenter.Core;

public sealed record DeviceInfo(
    string Manufacturer,
    string Model,
    string Processor,
    IReadOnlyList<string> Graphics,
    string Board,
    string Bios,
    string OperatingSystem,
    ulong MemoryBytes);

public enum PowerMode
{
    Efficiency,
    Balanced,
    Performance,
}

// Control contracts. The UI depends only on these; a missing implementation hides the control.
// New capabilities (fan curves, charge limit, keyboard light) get their own contract here.

public interface IPowerModeController
{
    PowerMode? GetMode();
    bool TrySetMode(PowerMode mode);
}

public interface IDisplayController
{
    IReadOnlyList<int> GetRefreshRates();
    int? GetRefreshRate();
    /// <param name="persist">False keeps the change out of the registry, so a restart undoes it.</param>
    bool TryApplyRefreshRate(int hertz, bool persist);
}

public static class BrightnessLimits
{
    /// <summary>Lower values leave some panels unreadable.</summary>
    public const int Minimum = 10;
    public const int Maximum = 100;
}

public interface IBrightnessController
{
    int? GetBrightness();
    bool TrySetBrightness(int percent);
}

/// <summary>A plug-in for one platform or laptop family.</summary>
public interface IHardwareAdapter
{
    bool Supports(DeviceInfo device);
    void Register(HardwareBuilder builder);
}

/// <summary>Collects what the matching adapters offer. Earlier registrations of a controller win.</summary>
public sealed class HardwareBuilder
{
    private readonly List<(int Priority, ITelemetrySource Source)> _sources = [];
    private IPowerModeController? _powerMode;
    private IDisplayController? _display;
    private IBrightnessController? _brightness;

    /// <param name="priority">Lower numbers win when two sources report the same metric.</param>
    public void AddSource(ITelemetrySource source, int priority) => _sources.Add((priority, source));
    public void UsePowerMode(IPowerModeController controller) => _powerMode ??= controller;
    public void UseDisplay(IDisplayController controller) => _display ??= controller;
    public void UseBrightness(IBrightnessController controller) => _brightness ??= controller;

    public static HardwareProfile Compose(DeviceInfo device, IEnumerable<IHardwareAdapter> adapters)
    {
        var builder = new HardwareBuilder();
        foreach (var adapter in adapters.Where(adapter => adapter.Supports(device))) adapter.Register(builder);
        return new HardwareProfile(
            device,
            builder._sources.OrderBy(entry => entry.Priority).Select(entry => entry.Source).ToArray(),
            builder._powerMode,
            builder._display,
            builder._brightness);
    }
}

public sealed record HardwareProfile(
    DeviceInfo Device,
    IReadOnlyList<ITelemetrySource> Sources,
    IPowerModeController? PowerMode,
    IDisplayController? Display,
    IBrightnessController? Brightness);
