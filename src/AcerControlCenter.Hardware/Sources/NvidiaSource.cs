using System.Runtime.InteropServices;
using AcerControlCenter.Core;

namespace AcerControlCenter.Hardware.Sources;

/// <summary>
/// GPU readings through NVML (nvml.dll, shipped with the driver) instead of launching nvidia-smi.
/// The library is initialised per read so no handle keeps a hybrid laptop's GPU awake.
/// </summary>
public sealed class NvidiaSource : ITelemetrySource
{
    private const int Success = 0;

    public string Id => "nvidia";
    public TimeSpan CacheDuration => TimeSpan.FromSeconds(15);
    public bool PausesOnBattery => true;

    public Task<MetricSet?> ReadAsync(CancellationToken cancellationToken)
    {
        if (nvmlInit_v2() != Success) return Task.FromResult<MetricSet?>(null);
        try
        {
            if (nvmlDeviceGetHandleByIndex_v2(0, out var device) != Success) return Task.FromResult<MetricSet?>(null);

            var values = new MetricSet();
            if (nvmlDeviceGetTemperature(device, 0, out var temperature) == Success)
                values[Metric.GpuTemperature] = temperature;
            if (nvmlDeviceGetUtilizationRates(device, out var utilization) == Success)
                values[Metric.GpuLoad] = utilization.Gpu;
            if (nvmlDeviceGetMemoryInfo(device, out var memory) == Success)
            {
                values[Metric.GpuMemoryUsedMb] = memory.Used / 1048576d;
                values[Metric.GpuMemoryTotalMb] = memory.Total / 1048576d;
            }

            return Task.FromResult<MetricSet?>(values);
        }
        finally
        {
            _ = nvmlShutdown();
        }
    }

    [DllImport("nvml.dll")] private static extern int nvmlInit_v2();
    [DllImport("nvml.dll")] private static extern int nvmlShutdown();
    [DllImport("nvml.dll")] private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out nint device);
    [DllImport("nvml.dll")] private static extern int nvmlDeviceGetTemperature(nint device, int sensor, out uint celsius);
    [DllImport("nvml.dll")] private static extern int nvmlDeviceGetUtilizationRates(nint device, out Utilization utilization);
    [DllImport("nvml.dll")] private static extern int nvmlDeviceGetMemoryInfo(nint device, out Memory memory);

    [StructLayout(LayoutKind.Sequential)]
    private struct Utilization
    {
        public uint Gpu;
        public uint Memory;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Memory
    {
        public ulong Total;
        public ulong Free;
        public ulong Used;
    }
}
