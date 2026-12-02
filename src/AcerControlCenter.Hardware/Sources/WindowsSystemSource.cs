using System.Runtime.InteropServices;
using AcerControlCenter.Core;

namespace AcerControlCenter.Hardware.Sources;

/// <summary>CPU load, memory and battery from Win32. Costs microseconds per read.</summary>
public sealed class WindowsSystemSource : ITelemetrySource
{
    private (ulong Idle, ulong Total)? _previous;

    public string Id => "windows";
    public TimeSpan CacheDuration => TimeSpan.Zero;
    public bool PausesOnBattery => false;

    public Task<MetricSet?> ReadAsync(CancellationToken cancellationToken)
    {
        var values = new MetricSet { [Metric.CpuLoad] = ReadCpuLoad() };

        if (ReadMemory() is { } memory)
        {
            values[Metric.MemoryUsedBytes] = memory.Used;
            values[Metric.MemoryTotalBytes] = memory.Total;
        }

        if (GetSystemPowerStatus(out var power))
        {
            const byte unknown = 255;
            const byte chargingFlag = 8;
            const byte noBatteryFlag = 128;
            if (power.AcLineStatus != unknown) values[Metric.OnAcPower] = power.AcLineStatus;
            if (power.BatteryLifePercent != unknown && (power.BatteryFlag & noBatteryFlag) == 0)
            {
                values[Metric.BatteryPercent] = power.BatteryLifePercent;
                values[Metric.Charging] = power.BatteryFlag != unknown && (power.BatteryFlag & chargingFlag) != 0 ? 1 : 0;
            }
        }

        return Task.FromResult<MetricSet?>(values);
    }

    public static (ulong Used, ulong Total)? ReadMemory()
    {
        var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        return GlobalMemoryStatusEx(ref status)
            ? (status.TotalPhysical - status.AvailablePhysical, status.TotalPhysical)
            : null;
    }

    private double? ReadCpuLoad()
    {
        if (!GetSystemTimes(out var idle, out var kernel, out var user)) return null;

        // Kernel time already includes idle time.
        var current = (Idle: (ulong)idle, Total: (ulong)(kernel + user));
        var previous = _previous;
        _previous = current;
        if (previous is not { } last) return null;

        var total = current.Total - last.Total;
        var idleDelta = current.Idle - last.Idle;
        return total == 0 || idleDelta > total ? null : (total - idleDelta) * 100d / total;
    }

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out long idleTime, out long kernelTime, out long userTime);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus buffer);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemPowerStatus(out PowerStatus status);

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PowerStatus
    {
        public byte AcLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte Reserved;
        public uint BatteryLifeTime;
        public uint BatteryFullLifeTime;
    }
}
