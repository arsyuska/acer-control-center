using System.Runtime.InteropServices;
using AcerControlCenter.Core;

namespace AcerControlCenter.Hardware.Controls;

/// <summary>The Windows "power mode" setting (Settings → Power). Fully reversible, no firmware access.</summary>
public sealed class WindowsPowerModeController : IPowerModeController
{
    private static readonly Dictionary<PowerMode, Guid> Overlays = new()
    {
        [PowerMode.Efficiency] = new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a"),
        [PowerMode.Balanced] = Guid.Empty,
        [PowerMode.Performance] = new Guid("ded574b5-45a0-4f42-8737-46345c09c238"),
    };

    private WindowsPowerModeController()
    {
    }

    public static WindowsPowerModeController? TryCreate()
    {
        var controller = new WindowsPowerModeController();
        return controller.GetMode() is null ? null : controller;
    }

    public PowerMode? GetMode()
    {
        try
        {
            if (PowerGetEffectiveOverlayScheme(out var active) != 0) return null;
            foreach (var (mode, id) in Overlays)
            {
                if (id == active) return mode;
            }

            return null;
        }
        catch (EntryPointNotFoundException)
        {
            return null;
        }
    }

    public bool TrySetMode(PowerMode mode)
    {
        try
        {
            return PowerSetActiveOverlayScheme(Overlays[mode]) == 0;
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
    }

    [DllImport("powrprof.dll")] private static extern uint PowerGetEffectiveOverlayScheme(out Guid overlay);
    [DllImport("powrprof.dll")] private static extern uint PowerSetActiveOverlayScheme(Guid overlay);
}
