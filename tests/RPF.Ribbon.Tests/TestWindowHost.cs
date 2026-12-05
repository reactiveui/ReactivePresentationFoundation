// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Ribbon.Tests;

/// <summary>A window host without an operating system window: a desktop of a fixed size with the window at a fixed place.</summary>
/// <param name="window">The window the host presents.</param>
internal sealed class TestWindowHost(Window window) : IPopupWindowHost
{
    /// <summary>The horizontal place of the client area of every window on the desktop.</summary>
    internal const double OriginX = 100;

    /// <summary>The vertical place of the client area of every window on the desktop.</summary>
    internal const double OriginY = 50;

    /// <summary>The side of the square desktop.</summary>
    internal const double DesktopSize = 2000;

    /// <inheritdoc/>
    public bool IsOpen { get; private set; }

    /// <inheritdoc/>
    public bool Topmost { get; set; }

    /// <inheritdoc/>
    public Point ClientOrigin => new(OriginX, OriginY);

    /// <inheritdoc/>
    public Rect WorkArea => new(0, 0, DesktopSize, DesktopSize);

    /// <summary>Gets the monitors of the desktop with their bounds and work areas; a window takes the monitors of the nearest owner that has some, and none means the host knows no monitors.</summary>
    internal List<(Rect Bounds, Rect WorkArea)> Monitors { get; } = [];

    /// <summary>Gets the window the host presents.</summary>
    internal Window Window { get; } = window;

    /// <summary>Gets the bounds the popup was last given on the desktop; empty for a window that is no popup.</summary>
    internal Rect PopupBounds { get; private set; } = Rect.Empty;

    /// <inheritdoc/>
    public bool TryGetMonitor(Rect area, out Rect monitor, out Rect workArea)
    {
        monitor = default;
        workArea = default;
        for (var current = Window; current is not null; current = current.Owner)
        {
            if (RibbonTestSetup.Hosts.Find(current)?.Monitors is not { Count: > 0 } monitors)
            {
                continue;
            }

            var found = monitors[0];
            foreach (var candidate in monitors)
            {
                if (candidate.Bounds.Contains(area.TopLeft))
                {
                    found = candidate;
                    break;
                }
            }

            monitor = found.Bounds;
            workArea = found.WorkArea;
            return true;
        }

        return false;
    }

    /// <inheritdoc/>
    public void ConfigurePopup(Rect bounds, bool activate) => PopupBounds = bounds;

    /// <inheritdoc/>
    public void Show() => IsOpen = true;

    /// <inheritdoc/>
    public void Pump()
    {
    }

    /// <inheritdoc/>
    public void Invalidate()
    {
    }

    /// <inheritdoc/>
    public void Dispose() => IsOpen = false;
}
