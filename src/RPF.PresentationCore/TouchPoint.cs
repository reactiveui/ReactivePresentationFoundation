// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Describes one contact point of a touch device at the moment it was reported.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2301", Justification = "WPF TouchPoint is not sealed, so derived types keep the equality contract that the framework defines.")]
public class TouchPoint : IEquatable<TouchPoint>
{
    /// <summary>Initializes a new instance of the <see cref="TouchPoint"/> class.</summary>
    /// <param name="device">The touch device that reported the contact.</param>
    /// <param name="position">The contact position in window coordinates.</param>
    /// <param name="bounds">The bounds of the contact in window coordinates.</param>
    /// <param name="action">The action that the contact performed.</param>
    public TouchPoint(TouchDevice device, Point position, Rect bounds, TouchAction action)
    {
        TouchDevice = device;
        Position = position;
        Bounds = bounds;
        Action = action;
    }

    /// <summary>Gets the action that the contact performed.</summary>
    public TouchAction Action { get; }

    /// <summary>Gets the bounds of the contact.</summary>
    public Rect Bounds { get; }

    /// <summary>Gets the contact position.</summary>
    public Point Position { get; }

    /// <summary>Gets the size of the contact.</summary>
    public Size Size => Bounds.Size;

    /// <summary>Gets the touch device that reported the contact.</summary>
    public TouchDevice TouchDevice { get; }

    /// <summary>Reports whether another contact has the same device, position, bounds and action.</summary>
    /// <param name="other">The contact to compare with.</param>
    /// <returns>Whether the contacts are equal.</returns>
    public bool Equals(TouchPoint other) =>
        other is not null
        && ReferenceEquals(TouchDevice, other.TouchDevice)
        && Position == other.Position
        && Bounds == other.Bounds
        && Action == other.Action;

    /// <summary>Reports whether an object is an equal contact.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>Whether the object is an equal contact.</returns>
    public override bool Equals(object obj) => obj is TouchPoint other && Equals(other);

    /// <summary>Gets a hash code that is consistent with equality.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => HashCode.Combine(TouchDevice, Position, Bounds, Action);
}

#nullable restore annotations
