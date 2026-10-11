// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Chooses the monitor of an area the way <c>MonitorFromRect</c> of Windows does, for backends that know only the list of their monitors.</summary>
internal static class NativeMonitorLookup
{
    /// <summary>Finds the monitor that holds most of an area, or the monitor nearest to it when no monitor holds any of it.</summary>
    /// <param name="monitors">The monitors, the primary one first.</param>
    /// <param name="area">The area in logical screen units; a rectangle without extent stands for a point.</param>
    /// <param name="monitor">The monitor.</param>
    /// <returns>True when there is a monitor and the area has finite edges.</returns>
    internal static bool TryFind(ReadOnlySpan<NativeMonitor> monitors, Rect area, out NativeMonitor monitor)
    {
        monitor = default;
        if (monitors.IsEmpty || !IsFinite(area))
        {
            return false;
        }

        var best = 0;
        var bestOverlap = GetOverlap(monitors[0].Bounds, area);
        var bestDistance = GetDistance(monitors[0].Bounds, area);
        for (var index = 1; index < monitors.Length; index++)
        {
            var overlap = GetOverlap(monitors[index].Bounds, area);
            var distance = GetDistance(monitors[index].Bounds, area);
            var comparison = overlap.CompareTo(bestOverlap);
            if (comparison > 0 || (comparison == 0 && distance < bestDistance))
            {
                best = index;
                bestOverlap = overlap;
                bestDistance = distance;
            }
        }

        monitor = monitors[best];
        return true;
    }

    /// <summary>Tells whether an area is not empty and has finite edges.</summary>
    /// <param name="area">The area.</param>
    /// <returns>Whether the area can be looked up.</returns>
    private static bool IsFinite(Rect area) => !area.IsEmpty && double.IsFinite(area.X) && double.IsFinite(area.Y) && double.IsFinite(area.Width) && double.IsFinite(area.Height);

    /// <summary>Measures how much of an area a monitor holds.</summary>
    /// <param name="bounds">The rectangle of the monitor.</param>
    /// <param name="area">The area.</param>
    /// <returns>The size of the common part; zero when the rectangles only touch or have nothing in common.</returns>
    private static double GetOverlap(Rect bounds, Rect area)
    {
        var width = Math.Min(bounds.Right, area.Right) - Math.Max(bounds.Left, area.Left);
        var height = Math.Min(bounds.Bottom, area.Bottom) - Math.Max(bounds.Top, area.Top);
        return width > 0 && height > 0 ? width * height : 0;
    }

    /// <summary>Measures how far a monitor is from an area.</summary>
    /// <param name="bounds">The rectangle of the monitor.</param>
    /// <param name="area">The area.</param>
    /// <returns>The squared distance between the nearest points of the rectangles; zero when they touch or overlap.</returns>
    private static double GetDistance(Rect bounds, Rect area)
    {
        var horizontal = Math.Max(0, Math.Max(bounds.Left - area.Right, area.Left - bounds.Right));
        var vertical = Math.Max(0, Math.Max(bounds.Top - area.Bottom, area.Top - bounds.Bottom));
        return (horizontal * horizontal) + (vertical * vertical);
    }
}
