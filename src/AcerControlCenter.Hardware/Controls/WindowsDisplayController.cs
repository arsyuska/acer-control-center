using System.Runtime.InteropServices;
using AcerControlCenter.Core;

namespace AcerControlCenter.Hardware.Controls;

/// <summary>Refresh rate of the primary display, through the same API Windows Settings uses.</summary>
public sealed class WindowsDisplayController : IDisplayController
{
    private const int CurrentSettings = -1;
    private const int Success = 0;
    private const uint UpdateRegistry = 0x01;
    private const uint TestOnly = 0x02;
    private const uint ResolutionFields = 0x80000 | 0x100000;
    private const uint FrequencyField = 0x400000;

    private readonly CachedValue<int[]> _rates = new(EnumerateRates, TimeSpan.FromSeconds(30));

    public IReadOnlyList<int> GetRefreshRates() => _rates.Value;

    public int? GetRefreshRate() => TryRead(CurrentSettings, out var mode) ? (int)mode.DisplayFrequency : null;

    public bool TryApplyRefreshRate(int hertz, bool persist)
    {
        if (!_rates.Value.Contains(hertz) || !TryRead(CurrentSettings, out var mode)) return false;

        mode.DisplayFrequency = (uint)hertz;
        mode.Fields = ResolutionFields | FrequencyField;
        // Validate first: a mode the panel rejects is never applied.
        return ChangeDisplaySettingsEx(null, ref mode, 0, TestOnly, 0) == Success
               && ChangeDisplaySettingsEx(null, ref mode, 0, persist ? UpdateRegistry : 0, 0) == Success;
    }

    private static int[] EnumerateRates()
    {
        if (!TryRead(CurrentSettings, out var current)) return [];

        var rates = new SortedSet<int>();
        for (var index = 0; TryRead(index, out var mode); index++)
        {
            if (mode.PelsWidth == current.PelsWidth && mode.PelsHeight == current.PelsHeight && mode.DisplayFrequency > 1)
                rates.Add((int)mode.DisplayFrequency);
        }

        // 59 and 119 Hz are legacy twins of 60 and 120 Hz; showing both only confuses.
        rates.RemoveWhere(rate => rate % 10 == 9 && rates.Contains(rate + 1));

        return [.. rates];
    }

    private static bool TryRead(int index, out DeviceMode mode)
    {
        mode = new DeviceMode { Size = (ushort)Marshal.SizeOf<DeviceMode>() };
        return EnumDisplaySettings(null, index, ref mode);
    }

    [DllImport("user32.dll", EntryPoint = "EnumDisplaySettingsW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplaySettings(string? deviceName, int modeIndex, ref DeviceMode mode);

    [DllImport("user32.dll", EntryPoint = "ChangeDisplaySettingsExW", CharSet = CharSet.Unicode)]
    private static extern int ChangeDisplaySettingsEx(string? deviceName, ref DeviceMode mode, nint window, uint flags, nint parameter);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DeviceMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        public ushort SpecVersion;
        public ushort DriverVersion;
        public ushort Size;
        public ushort DriverExtra;
        public uint Fields;
        public int PositionX;
        public int PositionY;
        public uint DisplayOrientation;
        public uint DisplayFixedOutput;
        public short Color;
        public short Duplex;
        public short YResolution;
        public short TTOption;
        public short Collate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string FormName;
        public ushort LogPixels;
        public uint BitsPerPel;
        public uint PelsWidth;
        public uint PelsHeight;
        public uint DisplayFlags;
        public uint DisplayFrequency;
        public uint IcmMethod;
        public uint IcmIntent;
        public uint MediaType;
        public uint DitherType;
        public uint Reserved1;
        public uint Reserved2;
        public uint PanningWidth;
        public uint PanningHeight;
    }
}
