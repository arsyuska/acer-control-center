using AcerControlCenter.Core;
using AcerControlCenter.Hardware;
using AcerControlCenter.Hardware.Sources;
using Xunit;

namespace AcerControlCenter.Tests;

public sealed class ComponentTests
{
    [Fact]
    public void Ring_buffer_keeps_the_newest_items_in_order()
    {
        var buffer = new RingBuffer<int>(3);
        for (var i = 1; i <= 5; i++) buffer.Add(i);

        Assert.Equal(3, buffer.Count);
        Assert.Equal([3, 4, 5], Enumerable.Range(0, 3).Select(i => buffer[i]));
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer[3]);
    }

    [Fact]
    public void Cached_value_is_built_once_until_expired_or_invalidated()
    {
        var time = new ManualTime();
        var builds = 0;
        var cache = new CachedValue<int>(() => ++builds, TimeSpan.FromSeconds(5), time);

        Assert.Equal(1, cache.Value);
        Assert.Equal(1, cache.Value);
        time.Advance(5);
        Assert.Equal(2, cache.Value);
        cache.Invalidate();
        Assert.Equal(3, cache.Value);
    }

    [Fact]
    public void Acer_request_frame_matches_the_service_protocol()
    {
        Assert.Equal<byte>([13, 0, 1, 4, 0, 0, 0, 1, 10, 0, 0], AcerSenseProtocol.BuildRequest(10));
    }

    [Theory]
    [InlineData(62, Metric.CpuTemperature, 62)]
    [InlineData(3600, Metric.CpuFanRpm, 3600)]
    [InlineData(0, Metric.CpuFanRpm, null)]
    [InlineData(500, Metric.GpuTemperature, null)]
    public void Acer_reply_is_decoded_and_implausible_values_are_dropped(int raw, Metric metric, int? expected)
    {
        var reply = new byte[AcerSenseProtocol.ReplyLength];
        reply[6] = (byte)(raw & 0xFF);
        reply[7] = (byte)(raw >> 8);

        Assert.Equal(expected, AcerSenseProtocol.ParseReply(reply, metric));
    }

    [Fact]
    public void Adapters_apply_only_to_matching_devices_and_keep_priority()
    {
        var other = new DeviceInfo("Contoso", "Book", "", [], "", "", "", 0);
        var acer = other with { Manufacturer = "Acer" };

        Assert.Equal(["windows"], Ids(HardwareBuilder.Compose(other, [new AcerAdapter(), new WindowsAdapter()])));
        Assert.Equal(["windows", "acer"], Ids(HardwareBuilder.Compose(acer, [new AcerAdapter(), new WindowsAdapter()])));

        static IEnumerable<string> Ids(HardwareProfile profile) => profile.Sources.Select(source => source.Id);
    }
}

/// <summary>Runs against the real machine. Writes only the values that are already set.</summary>
[Trait("Category", "Hardware")]
public sealed class HardwareTests
{
    [Fact]
    public async Task Detected_hardware_reports_memory_and_accepts_current_settings()
    {
        var hardware = HardwareCatalog.Detect();
        var engine = new TelemetryEngine(hardware.Sources);
        await engine.ReadAsync();
        await Task.Delay(1100);
        var snapshot = await engine.ReadAsync();

        Assert.True(snapshot.Values[Metric.MemoryTotalBytes] > 0);
        Assert.NotNull(snapshot.Values[Metric.CpuLoad]);

        if (hardware.PowerMode?.GetMode() is { } mode)
        {
            Assert.True(hardware.PowerMode.TrySetMode(mode));
            Assert.Equal(mode, hardware.PowerMode.GetMode());
        }

        if (hardware.Display?.GetRefreshRate() is { } rate && hardware.Display.GetRefreshRates().Contains(rate))
            Assert.True(hardware.Display.TryApplyRefreshRate(rate, persist: false));

        if (hardware.Brightness?.GetBrightness() is { } brightness && brightness >= BrightnessLimits.Minimum)
            Assert.True(hardware.Brightness.TrySetBrightness(brightness));

        foreach (var source in snapshot.Sources) Console.WriteLine($"{source.Id}: {source.State}");
    }
}
