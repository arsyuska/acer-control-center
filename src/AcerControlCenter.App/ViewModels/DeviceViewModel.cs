using System.Collections.ObjectModel;
using System.Globalization;
using AcerControlCenter.App.Services;
using AcerControlCenter.Core;

namespace AcerControlCenter.App.ViewModels;

public sealed record InfoRow(string LabelKey, string Icon, string Value);

public sealed class SourceViewModel(string id) : ObservableObject
{
    private SourceState _state;

    public string Id { get; } = id;
    public string Name => Id switch { "windows" => "Windows", "acer" => "NitroSense", "nvidia" => "NVIDIA", _ => Id };
    public bool IsOnline => _state == SourceState.Online;
    public string Icon => _state switch
    {
        SourceState.Online => "Icon.CheckCircle",
        SourceState.Paused => "Icon.PauseCircle",
        _ => "Icon.DoNotDisturbOn",
    };
    public string Status => Localizer.Instance[_state switch
    {
        SourceState.Online => "Online",
        SourceState.Paused => "Paused",
        _ => "Unavailable",
    }];

    public void Apply(SourceState state)
    {
        _state = state;
        Raise(nameof(IsOnline));
        Raise(nameof(Icon));
        Raise(nameof(Status));
    }
}

public sealed class DeviceViewModel(DeviceInfo device) : ObservableObject
{
    public IReadOnlyList<InfoRow> Rows { get; } = new InfoRow[]
    {
        new("Model", "Icon.LaptopWindows", $"{device.Manufacturer} {device.Model}".Trim()),
        new("Cpu", "Icon.Memory", device.Processor),
        new("Graphics", "Icon.DeveloperBoard", string.Join(Environment.NewLine, device.Graphics)),
        new("Memory", "Icon.MemoryAlt", string.Create(CultureInfo.InvariantCulture, $"{device.MemoryBytes / 1073741824d:0.0} GB")),
        new("System", "Icon.Monitor", device.OperatingSystem),
        new("Board", "Icon.DeveloperBoard", device.Board),
        new("BIOS", "Icon.Info", device.Bios),
    }.Where(row => row.Value.Length > 0).ToArray();

    public ObservableCollection<SourceViewModel> Sources { get; } = [];

    public void Apply(IReadOnlyList<SourceStatus> statuses)
    {
        foreach (var status in statuses)
        {
            var source = Sources.FirstOrDefault(item => item.Id == status.Id);
            if (source is null) Sources.Add(source = new SourceViewModel(status.Id));
            source.Apply(status.State);
        }
    }
}
