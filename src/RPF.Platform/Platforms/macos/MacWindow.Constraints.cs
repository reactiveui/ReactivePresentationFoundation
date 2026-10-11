// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;
using AppKit;
using CoreGraphics;

namespace RPF.Platform.MacOS;

/// <summary>Applies the size limits of the window and resizes a window without a border from its edges.</summary>
internal sealed partial class MacWindow
{
    /// <summary>The limits of the outer size of the window.</summary>
    private MacSizeLimits _limits = MacSizeLimits.None;

    /// <summary>The edge drag in progress, or null.</summary>
    private EdgeDrag? _edgeDrag;

    /// <summary>Sets the smallest and the largest outer size of the window and brings a window that is outside them back inside.</summary>
    /// <param name="minWidth">The minimum outer width in points.</param>
    /// <param name="minHeight">The minimum outer height in points.</param>
    /// <param name="maxWidth">The maximum outer width, or positive infinity.</param>
    /// <param name="maxHeight">The maximum outer height, or positive infinity.</param>
    internal void SetSizeConstraints(double minWidth, double minHeight, double maxWidth, double maxHeight)
    {
        _limits = MacSizeLimits.From(minWidth, minHeight, maxWidth, maxHeight);

        // MinSize and MaxSize limit the frame, which includes the title bar, as the limits of a WPF window limit its outer size.
        _window.MinSize = new(_limits.MinWidth, _limits.MinHeight);
        _window.MaxSize = new(_limits.MaxWidth, _limits.MaxHeight);
        ConstrainCurrentSize();
    }

    /// <summary>Starts a resize from an edge or a corner that follows the pointer press in progress, until the button goes up.</summary>
    /// <param name="direction">The edge or corner that was grabbed.</param>
    /// <returns>Whether the resize began.</returns>
    internal bool BeginResize(ResizeGripDirection direction)
    {
        if (direction == ResizeGripDirection.None || !LeftButtonDown || _window.IsZoomed || _window.IsMiniaturized)
        {
            return false;
        }

        var frame = _window.Frame;
        var mouse = NSEvent.CurrentMouseLocation;
        _edgeDrag = new(direction, new(frame.X, frame.Y, frame.Width, frame.Height), mouse.X, mouse.Y);
        return true;
    }

    /// <summary>Follows an edge drag: a drag moves the grabbed edges and the release of the button ends it.</summary>
    /// <param name="nativeEvent">The event.</param>
    /// <returns>Whether the event belongs to the drag and is not input for the content.</returns>
    private bool TrackEdgeResize(NSEvent nativeEvent)
    {
        if (_edgeDrag is not { } drag)
        {
            return false;
        }

        if (nativeEvent.Type == NSEventType.LeftMouseDragged)
        {
            ResizeTo(in drag);
            return true;
        }

        if (nativeEvent.Type != NSEventType.LeftMouseUp)
        {
            return false;
        }

        _edgeDrag = null;
        LeftButtonDown = false;
        return true;
    }

    /// <summary>Sets the frame the pointer has dragged the grabbed edges to.</summary>
    /// <param name="drag">The drag in progress.</param>
    private void ResizeTo(in EdgeDrag drag)
    {
        var mouse = NSEvent.CurrentMouseLocation;
        var frame = MacEdgeResize.Resize(drag.Start, mouse.X - drag.StartX, mouse.Y - drag.StartY, drag.Direction, _limits);
        _window.SetFrame(new(frame.X, frame.Y, frame.Width, frame.Height), true);
    }

    /// <summary>Resizes a window that is outside its limits, keeping its top left corner.</summary>
    private void ConstrainCurrentSize()
    {
        if (_window.IsZoomed || _window.IsMiniaturized)
        {
            return;
        }

        var frame = _window.Frame;
        var width = _limits.ConstrainWidth(frame.Width);
        var height = _limits.ConstrainHeight(frame.Height);
        if (Math.Abs(width - frame.Width) < double.Epsilon && Math.Abs(height - frame.Height) < double.Epsilon)
        {
            return;
        }

        _window.SetFrame(new(frame.X, frame.Y + frame.Height - height, width, height), true);
    }

    /// <summary>The state of an edge drag.</summary>
    /// <param name="Direction">The edge or corner that was grabbed.</param>
    /// <param name="Start">The frame when the drag began.</param>
    /// <param name="StartX">The horizontal screen position of the pointer when the drag began.</param>
    /// <param name="StartY">The vertical screen position of the pointer when the drag began.</param>
    private readonly record struct EdgeDrag(ResizeGripDirection Direction, MacFrame Start, double StartX, double StartY);
}
