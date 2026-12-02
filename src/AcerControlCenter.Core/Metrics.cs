namespace AcerControlCenter.Core;

/// <summary>Everything a telemetry source can report. Add a member here to introduce a new reading.</summary>
public enum Metric
{
    CpuLoad,
    CpuTemperature,
    CpuFanRpm,
    GpuLoad,
    GpuTemperature,
    GpuFanRpm,
    GpuMemoryUsedMb,
    GpuMemoryTotalMb,
    MemoryUsedBytes,
    MemoryTotalBytes,
    BatteryPercent,
    OnAcPower,
    Charging,
}

/// <summary>Compact fixed-size set of readings. Missing values are stored as NaN.</summary>
public sealed class MetricSet
{
    private static readonly int Size = Enum.GetValues<Metric>().Length;
    private readonly double[] _values = new double[Size];

    public MetricSet() => Array.Fill(_values, double.NaN);

    public double? this[Metric metric]
    {
        get
        {
            var value = _values[(int)metric];
            return double.IsNaN(value) ? null : value;
        }
        set => _values[(int)metric] = value ?? double.NaN;
    }

    public bool IsEmpty => Array.TrueForAll(_values, double.IsNaN);

    /// <summary>Copies readings this set does not have yet. Earlier (higher priority) sources win.</summary>
    public void FillFrom(MetricSet other)
    {
        for (var i = 0; i < _values.Length; i++)
        {
            if (double.IsNaN(_values[i])) _values[i] = other._values[i];
        }
    }
}
