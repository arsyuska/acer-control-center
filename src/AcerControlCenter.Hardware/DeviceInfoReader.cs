using AcerControlCenter.Core;
using AcerControlCenter.Hardware.Sources;
using Microsoft.Win32;

namespace AcerControlCenter.Hardware;

/// <summary>Reads static device facts from the registry. Does not wake any hardware.</summary>
public static class DeviceInfoReader
{
    private const string BiosKey = @"HARDWARE\DESCRIPTION\System\BIOS";
    private const string CpuKey = @"HARDWARE\DESCRIPTION\System\CentralProcessor\0";
    private const string DisplayClassKey = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";

    public static DeviceInfo Read()
    {
        var bios = string.Join(" · ", new[] { Value(BiosKey, "BIOSVersion"), Value(BiosKey, "BIOSReleaseDate") }
            .Where(part => part.Length > 0));
        var build = Environment.OSVersion.Version.Build;

        return new DeviceInfo(
            Value(BiosKey, "SystemManufacturer"),
            Value(BiosKey, "SystemProductName"),
            Value(CpuKey, "ProcessorNameString"),
            ReadGraphics(),
            Value(BiosKey, "BaseBoardProduct"),
            bios,
            $"Windows {(build >= 22000 ? 11 : 10)} · {build}",
            WindowsSystemSource.ReadMemory()?.Total ?? 0);
    }

    private static string Value(string path, string name)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(path);
            return (key?.GetValue(name) as string)?.Trim() ?? "";
        }
        catch (Exception exception) when (exception is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return "";
        }
    }

    private static string[] ReadGraphics()
    {
        try
        {
            using var root = Registry.LocalMachine.OpenSubKey(DisplayClassKey);
            if (root is null) return [];
            return root.GetSubKeyNames()
                .Where(name => name.Length == 4 && name.All(char.IsAsciiDigit))
                .Select(name => Value($@"{DisplayClassKey}\{name}", "DriverDesc"))
                .Where(name => name.Length > 0 && !name.Contains("Virtual", StringComparison.OrdinalIgnoreCase))
                .Distinct()
                .ToArray();
        }
        catch (Exception exception) when (exception is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return [];
        }
    }
}
