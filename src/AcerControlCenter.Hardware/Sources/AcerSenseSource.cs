using System.IO.Pipes;
using AcerControlCenter.Core;

namespace AcerControlCenter.Hardware.Sources;

/// <summary>Temperatures and fan speeds from the Acer background service. Never writes fan or EC settings.</summary>
public sealed class AcerSenseSource : ITelemetrySource
{
    private const string PipeName = "PredatorSense_service_namedpipe";
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromMilliseconds(600);

    public string Id => "acer";
    public TimeSpan CacheDuration => TimeSpan.FromSeconds(1);
    public bool PausesOnBattery => false;

    public async Task<MetricSet?> ReadAsync(CancellationToken cancellationToken)
    {
        var values = new MetricSet();
        foreach (var (index, metric) in AcerSenseProtocol.Sensors)
        {
            try
            {
                values[metric] = await ReadSensorAsync(index, metric, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is IOException or TimeoutException or UnauthorizedAccessException
                                              || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
            {
                // Service missing or busy. If nothing answered yet, stop early instead of waiting four times.
                if (values.IsEmpty) return null;
            }
        }

        return values;
    }

    private static async Task<int?> ReadSensorAsync(uint index, Metric metric, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(RequestTimeout);

        // The service accepts one request per connection.
        await using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        await pipe.ConnectAsync(timeout.Token).ConfigureAwait(false);
        await pipe.WriteAsync(AcerSenseProtocol.BuildRequest(index), timeout.Token).ConfigureAwait(false);
        await pipe.FlushAsync(timeout.Token).ConfigureAwait(false);

        var reply = new byte[AcerSenseProtocol.ReplyLength];
        await pipe.ReadExactlyAsync(reply, timeout.Token).ConfigureAwait(false);
        return AcerSenseProtocol.ParseReply(reply, metric);
    }
}
