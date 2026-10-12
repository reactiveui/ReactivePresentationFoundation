// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Describes wheel input and its root-local pointer position.</summary>
/// <param name="delta">The wheel delta, with 120 units per detent.</param>
public sealed class MouseWheelEventArgs(int delta) : RoutedEventArgs
{
    /// <summary>Stores the root-local pointer position.</summary>
    private Point _position;

    /// <summary>Gets the wheel delta.</summary>
    public int Delta { get; } = delta;

    /// <summary>Gets whether this packet scrolls horizontally.</summary>
    public bool IsHorizontal { get; private set; }

    /// <summary>Returns the pointer position relative to an element.</summary>
    /// <param name="relativeTo">The element, or null for root coordinates.</param>
    /// <returns>The relative pointer position.</returns>
    public Point GetPosition(UIElement? relativeTo)
    {
        var point = _position;
        for (Media.Visual? current = relativeTo; current?.VisualParent is not null; current = current.VisualParent)
        {
            point = new(point.X - current.Bounds.X, point.Y - current.Bounds.Y);
        }

        return point;
    }

    /// <summary>Initializes the native pointer position and scrolling axis.</summary>
    /// <param name="position">The root-local position.</param>
    /// <param name="horizontal">Whether scrolling is horizontal.</param>
    internal void SetNativePosition(Point position, bool horizontal)
    {
        _position = position;
        IsHorizontal = horizontal;
    }
}
