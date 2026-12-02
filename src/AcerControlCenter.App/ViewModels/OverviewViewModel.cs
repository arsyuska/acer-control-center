using System.Globalization;
using AcerControlCenter.App.Services;
using AcerControlCenter.Core;

namespace AcerControlCenter.App.ViewModels;

public sealed class TileViewModel(string titleKey, string icon, string unit) : ObservableObject
{
    private string _icon = icon;
    private string _value = OverviewViewModel.Empty;
    private string _detail = "";
    private double _progress;

    public string TitleKey { get; } = titleKey;
    public string Unit { get; } = unit;
    public string Icon { get => _icon; set => Set(ref _icon, value); }
    public string Value { get => _value; set => Set(ref _value, value); }
    public string Detail { get => _detail; set => Set(ref _detail, value); }

    /// <summary>0–100, drives the thin bar under the value.</summary>
    public double Progress { get => _progress; set => Set(ref _progress, Math.Clamp(value, 0, 100)); }
}

public sealed class OverviewViewModel(DeviceInfo device) : ObservableObject
{
    public const string Empty = "—";
    private const double MaxFanRpm = 7000;
    private const int HistoryLength = 120; // three minutes

    private int _revision;
    private string _memoryText = Empty;
    private double _memoryProgress;
    private bool _senseMissing;

    public string DeviceName { get; } = device.Model;
    public TileViewModel Cpu { get; } = new("Cpu", "Icon.Memory", "°C");
    public TileViewModel Gpu { get; } = new("Gpu", "Icon.DeveloperBoard", "°C");
    public TileViewModel Fans { get; } = new("Fans", "Icon.ModeFan", "RPM");
    public TileViewModel Battery { get; } = new("Battery", "Icon.BatteryFull", "%");
    public IReadOnlyList<TileViewModel> Tiles => [Cpu, Gpu, Fans, Battery];

    public RingBuffer<double?> CpuHistory { get; } = new(HistoryLength);
    public RingBuffer<double?> GpuHistory { get; } = new(HistoryLength);

    /// <summary>Increments with every sample so the chart knows when to redraw.</summary>
    public int Revision { get => _revision; private set => Set(ref _revision, value); }

    public string MemoryText { get => _memoryText; private set => Set(ref _memoryText, value); }
    public double MemoryProgress { get => _memoryProgress; private set => Set(ref _memoryProgress, value); }
    public bool SenseMissing { get => _senseMissing; private set => Set(ref _senseMissing, value); }

    private DateTimeOffset _lastSample;

    public void Apply(TelemetrySnapshot snapshot)
    {
        var values = snapshot.Values;
        var text = Localizer.Instance;

        var cpuTemperature = values[Metric.CpuTemperature];
        Cpu.Value = Format(cpuTemperature);
        Cpu.Detail = LoadText(values[Metric.CpuLoad]);
        Cpu.Progress = values[Metric.CpuLoad] ?? 0;

        var gpuTemperature = values[Metric.GpuTemperature];
        var gpuPaused = snapshot.Sources.Any(source => source is { Id: "nvidia", State: SourceState.Paused });
        Gpu.Value = Format(gpuTemperature);
        Gpu.Detail = gpuPaused ? text["Paused"] : LoadText(values[Metric.GpuLoad]);
        Gpu.Progress = values[Metric.GpuLoad] ?? 0;

        var cpuFan = values[Metric.CpuFanRpm];
        Fans.Value = Format(cpuFan);
        Fans.Detail = $"GPU  {Format(values[Metric.GpuFanRpm])} RPM";
        Fans.Progress = (cpuFan ?? 0) / MaxFanRpm * 100;

        var battery = values[Metric.BatteryPercent];
        var charging = values[Metric.Charging] == 1;
        Battery.Value = Format(battery);
        Battery.Progress = battery ?? 0;
        Battery.Icon = charging ? "Icon.BatteryChargingFull" : "Icon.BatteryFull";
        Battery.Detail = battery is null ? "" : charging ? text["Charging"]
            : values[Metric.OnAcPower] == 0 ? text["OnBattery"] : text["PluggedIn"];

        if (values[Metric.MemoryUsedBytes] is { } used && values[Metric.MemoryTotalBytes] is { } total && total > 0)
        {
            const double gigabyte = 1024d * 1024 * 1024;
            MemoryText = string.Create(CultureInfo.InvariantCulture, $"{used / gigabyte:0.0} / {total / gigabyte:0.0} GB");
            MemoryProgress = used / total * 100;
        }

        SenseMissing = snapshot.Sources.Any(source => source is { Id: "acer", State: SourceState.Unavailable });

        // A language switch re-applies the same snapshot; do not record it twice.
        if (snapshot.Timestamp != _lastSample)
        {
            _lastSample = snapshot.Timestamp;
            CpuHistory.Add(cpuTemperature);
            GpuHistory.Add(gpuTemperature);
            Revision++;
        }
    }

    private static string Format(double? value) =>
        value is { } number ? number.ToString("0", CultureInfo.InvariantCulture) : Empty;

    private static string LoadText(double? load) =>
        $"{Localizer.Instance["Load"]}  {(load is null ? Empty : Format(load) + "%")}";
}
