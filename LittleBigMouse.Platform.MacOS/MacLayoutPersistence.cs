#nullable enable
using LittleBigMouse.DisplayLayout.Monitors;
using LittleBigMouse.Platform.Linux;

namespace LittleBigMouse.Platform.MacOS;

/// <summary>
/// macOS persistence: the same JSON files as Linux, plus "Load at startup" through a launch
/// agent (<see cref="MacLaunchAgent"/>). Elevation does not exist on macOS and is ignored.
/// </summary>
public class MacLayoutPersistence : LinuxLayoutPersistence
{
    protected override bool IsAutostartScheduled(IMonitorsLayout layout) => MacLaunchAgent.IsScheduled();

    protected override void SetAutostart(IMonitorsLayout layout, bool enabled, bool elevated)
    {
        if (enabled) MacLaunchAgent.Schedule();
        else MacLaunchAgent.Unschedule();
    }
}
