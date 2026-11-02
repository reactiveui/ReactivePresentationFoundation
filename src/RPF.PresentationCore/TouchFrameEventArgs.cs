// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes one frame of touch contact points, in window coordinates.</summary>
public sealed class TouchFrameEventArgs : EventArgs
{
    /// <summary>Stores the contact points of the frame.</summary>
    private readonly TouchPointCollection _points;

    /// <summary>Initializes a new instance of the <see cref="TouchFrameEventArgs"/> class.</summary>
    /// <param name="timestamp">The platform timestamp of the frame.</param>
    /// <param name="points">The contact points of the frame, in window coordinates.</param>
    internal TouchFrameEventArgs(int timestamp, TouchPointCollection points)
    {
        Timestamp = timestamp;
        _points = points;
    }

    /// <summary>Gets the platform timestamp of the frame.</summary>
    public int Timestamp { get; }

    /// <summary>Gets whether mouse promotion from touch input is suspended until the next touch-up.</summary>
    internal bool MousePromotionSuspended { get; private set; }

    /// <summary>Gets the first contact point of the frame, in the coordinates of an element.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The first contact point, or null when the frame has no contacts.</returns>
    public TouchPoint GetPrimaryTouchPoint(IInputElement relativeTo)
    {
        var points = GetTouchPoints(relativeTo);
        return points.Count == 0 ? null : points[0];
    }

    /// <summary>Gets the contact points of the frame, in the coordinates of an element.</summary>
    /// <param name="relativeTo">The element to measure against.</param>
    /// <returns>The contact points of the frame.</returns>
    public TouchPointCollection GetTouchPoints(IInputElement relativeTo)
    {
        ArgumentNullException.ThrowIfNull(relativeTo);
        TouchPointCollection converted = new();
        foreach (var point in _points)
        {
            Point position = MouseGeometry.FromRoot(point.Position, relativeTo);
            Point topLeft = MouseGeometry.FromRoot(point.Bounds.TopLeft, relativeTo);
            Rect bounds = new(topLeft, point.Bounds.Size);
            converted.Add(new(point.TouchDevice, position, bounds, point.Action));
        }

        return converted;
    }

    /// <summary>Suspends mouse promotion from touch input until the next touch-up.</summary>
    public void SuspendMousePromotionUntilTouchUp() => MousePromotionSuspended = true;
}

/// <summary>Represents a method that handles a touch frame.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The touch frame data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF TouchFrameEventHandler delegate name.")]
public delegate void TouchFrameEventHandler(object sender, TouchFrameEventArgs e);

#nullable restore annotations
