using System.Buffers.Binary;
using AcerControlCenter.Core;

namespace AcerControlCenter.Hardware.Sources;

/// <summary>Wire format of the NitroSense / PredatorSense "read sensor" request. Read-only by design.</summary>
public static class AcerSenseProtocol
{
    private const ushort ReadSensorCommand = 13;
    public const int ReplyLength = 13;

    public static readonly (uint Index, Metric Metric)[] Sensors =
    [
        (1, Metric.CpuTemperature),
        (2, Metric.CpuFanRpm),
        (6, Metric.GpuFanRpm),
        (10, Metric.GpuTemperature),
    ];

    public static byte[] BuildRequest(uint sensorIndex)
    {
        var frame = new byte[11];
        BinaryPrimitives.WriteUInt16LittleEndian(frame, ReadSensorCommand);
        frame[2] = 1; // argument count
        BinaryPrimitives.WriteUInt32LittleEndian(frame.AsSpan(3), 4); // argument length
        BinaryPrimitives.WriteUInt32LittleEndian(frame.AsSpan(7), 1u | (sensorIndex << 8));
        return frame;
    }

    public static int? ParseReply(ReadOnlySpan<byte> reply, Metric metric)
    {
        if (reply.Length < ReplyLength) return null;
        var packed = BinaryPrimitives.ReadUInt64LittleEndian(reply[5..]);
        var value = (int)((packed >> 8) & 0xFFFF);
        var limit = metric is Metric.CpuTemperature or Metric.GpuTemperature ? 130 : 20_000;
        return value > 0 && value < limit ? value : null;
    }
}
