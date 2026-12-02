namespace AcerControlCenter.Core;

/// <summary>A read-only provider of hardware readings. Implement this to support a new vendor, sensor or API.</summary>
public interface ITelemetrySource
{
    string Id { get; }

    /// <summary>How long a successful reading is served from memory before the source is queried again.</summary>
    TimeSpan CacheDuration { get; }

    /// <summary>True when querying would cost noticeable battery (for example by waking a discrete GPU).</summary>
    bool PausesOnBattery { get; }

    /// <summary>Returns null (or an empty set) when the hardware or service is not available.</summary>
    Task<MetricSet?> ReadAsync(CancellationToken cancellationToken);
}

public enum SourceState
{
    Online,
    Paused,
    Unavailable,
}

public sealed record SourceStatus(string Id, SourceState State);

public sealed record TelemetrySnapshot(MetricSet Values, IReadOnlyList<SourceStatus> Sources, DateTimeOffset Timestamp);
