using KeyPulse.Core.Models;

namespace KeyPulse.Core.Engine;

public static class MonitorResolver
{
    public static IReadOnlyList<MonitorInfoModel> ResolveOverlayTargetMonitors(
        DisplaySettings display,
        IReadOnlyList<MonitorInfoModel> availableMonitors,
        int cursorX,
        int cursorY,
        string? activeWindowDeviceName)
    {
        if (availableMonitors.Count == 0)
        {
            return [];
        }

        switch (display.MonitorMode)
        {
            case MonitorTargetingMode.AllMonitors:
                return availableMonitors;

            case MonitorTargetingMode.FollowCursor:
            {
                var hit = availableMonitors.FirstOrDefault(m => m.Bounds.Contains(cursorX, cursorY));
                return [hit ?? GetPrimaryOrFirst(availableMonitors)];
            }

            case MonitorTargetingMode.FollowActiveWindow:
            {
                if (!string.IsNullOrWhiteSpace(activeWindowDeviceName))
                {
                    var match = availableMonitors.FirstOrDefault(m =>
                        string.Equals(m.DeviceName, activeWindowDeviceName, StringComparison.OrdinalIgnoreCase));
                    if (match is not null)
                    {
                        return [match];
                    }
                }
                return [GetPrimaryOrFirst(availableMonitors)];
            }

            case MonitorTargetingMode.SelectedMonitors:
            default:
            {
                if (display.SelectedMonitorIds.Count > 0)
                {
                    var selected = availableMonitors
                        .Where(m => display.SelectedMonitorIds.Contains(m.DeviceName, StringComparer.OrdinalIgnoreCase))
                        .ToList();
                    if (selected.Count > 0)
                    {
                        return selected;
                    }
                }
                return [GetPrimaryOrFirst(availableMonitors)];
            }
        }
    }

    public static MonitorInfoModel? ResolveMonitorAtPoint(
        IReadOnlyList<MonitorInfoModel> availableMonitors,
        int x,
        int y)
    {
        if (availableMonitors.Count == 0) return null;
        return availableMonitors.FirstOrDefault(m => m.Bounds.Contains(x, y))
            ?? GetPrimaryOrFirst(availableMonitors);
    }

    public static MonitorInfoModel GetPrimaryOrFirst(IReadOnlyList<MonitorInfoModel> monitors)
        => monitors.FirstOrDefault(m => m.IsPrimary) ?? monitors[0];
}
