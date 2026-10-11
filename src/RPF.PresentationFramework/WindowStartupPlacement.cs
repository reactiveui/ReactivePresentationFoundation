// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs (CalculateWindowLocation, CalculateCenterScreenPosition).
namespace RPF.Presentation;

/// <summary>Calculates the position a window takes when it is first shown. This class is an RPF addition to WPF.</summary>
public static class WindowStartupPlacement
{
    /// <summary>The divisor that centers a rectangle inside another one.</summary>
    private const double Half = 2;

    /// <summary>The distance under which two positions are the same.</summary>
    private const double Tolerance = 0.000001;

    /// <summary>Calculates where a window opens for a startup location.</summary>
    /// <param name="location">The startup location of the window.</param>
    /// <param name="windowSize">The outer size of the window.</param>
    /// <param name="ownerBounds">The outer bounds of the owner in its normal state, or <see cref="Rect.Empty"/> when the window has no owner that can be centered over.</param>
    /// <param name="ownerWorkArea">The work area of the monitor of the owner, or <see cref="Rect.Empty"/> when it is unknown.</param>
    /// <param name="screenWorkArea">The work area to center on for <see cref="WindowStartupLocation.CenterScreen"/>: that of the owner if there is one, else that of the pointer.</param>
    /// <param name="position">The position to start from. It receives the calculated position.</param>
    /// <returns>Whether the position changed.</returns>
    public static bool TryCalculate(WindowStartupLocation location, Size windowSize, Rect ownerBounds, Rect ownerWorkArea, Rect screenWorkArea, ref Point position)
    {
        var start = position;
        if (location == WindowStartupLocation.CenterScreen)
        {
            CenterOnScreen(windowSize, screenWorkArea, ref position);
        }

        if (location == WindowStartupLocation.CenterOwner)
        {
            CenterOnOwner(windowSize, ownerBounds, ownerWorkArea, ref position);
        }

        return Math.Abs(start.X - position.X) > Tolerance || Math.Abs(start.Y - position.Y) > Tolerance;
    }

    /// <summary>Centers a window in a work area.</summary>
    /// <param name="windowSize">The outer size of the window.</param>
    /// <param name="workArea">The work area.</param>
    /// <param name="position">Receives the position when the work area is known.</param>
    private static void CenterOnScreen(Size windowSize, Rect workArea, ref Point position)
    {
        if (workArea.IsEmpty)
        {
            return;
        }

        position = new(workArea.Left + ((workArea.Width - windowSize.Width) / Half), workArea.Top + ((workArea.Height - windowSize.Height) / Half));
    }

    /// <summary>Centers a window over its owner and keeps it inside the work area of the owner.</summary>
    /// <param name="windowSize">The outer size of the window.</param>
    /// <param name="ownerBounds">The outer bounds of the owner.</param>
    /// <param name="ownerWorkArea">The work area of the owner, or empty.</param>
    /// <param name="position">Receives the position when the owner is known.</param>
    private static void CenterOnOwner(Size windowSize, Rect ownerBounds, Rect ownerWorkArea, ref Point position)
    {
        if (ownerBounds.IsEmpty)
        {
            return;
        }

        var left = ownerBounds.X + ((ownerBounds.Width - windowSize.Width) / Half);
        var top = ownerBounds.Y + ((ownerBounds.Height - windowSize.Height) / Half);
        if (!ownerWorkArea.IsEmpty)
        {
            left = Math.Max(Math.Min(left, ownerWorkArea.Right - windowSize.Width), ownerWorkArea.Left);
            top = Math.Max(Math.Min(top, ownerWorkArea.Bottom - windowSize.Height), ownerWorkArea.Top);
        }

        position = new(left, top);
    }
}
