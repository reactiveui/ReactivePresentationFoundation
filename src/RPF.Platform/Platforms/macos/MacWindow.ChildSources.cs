// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using CoreAnimation;
using CoreGraphics;

namespace RPF.Platform.MacOS;

/// <summary>Keeps the window of a child HwndSource at its place in the client area of its parent, and hides the part outside that area.</summary>
/// <remarks>Cocoa moves a child window with its parent, but it neither clips the child nor keeps the distance to the top when the parent changes its height.</remarks>
internal sealed partial class MacWindow
{
    /// <summary>The child sources of this window, or null.</summary>
    private List<MacWindow>? _childSources;

    /// <summary>The window whose client area this child source is part of, or null.</summary>
    private MacWindow? _sourceParent;

    /// <summary>The distance from the top-left corner of the parent's client area in points.</summary>
    private CGPoint _sourceOffset;

    /// <summary>The background and the opacity of the window before it was clipped, or null while it is not clipped.</summary>
    private (NSColor Background, bool IsOpaque)? _unclipped;

    /// <summary>Makes this window a child of another one.</summary>
    /// <param name="parent">The parent.</param>
    /// <param name="left">The distance from the left edge of the parent's client area in points.</param>
    /// <param name="top">The distance from the top edge of the parent's client area in points.</param>
    private void JoinParent(MacWindow parent, double left, double top)
    {
        _sourceParent = parent;
        _sourceOffset = new(left, top);
        (parent._childSources ??= []).Add(this);
        _window.HasShadow = false;
        PlaceInParent();
        parent._window.AddChildWindow(_window, NSWindowOrderingMode.Above);
    }

    /// <summary>Forgets the parent before the window closes.</summary>
    private void LeaveParent()
    {
        _ = _sourceParent?._childSources?.Remove(this);
        _sourceParent = null;
    }

    /// <summary>Places the child sources after this window changed its size.</summary>
    private void PlaceChildSources()
    {
        if (_childSources is not { } children)
        {
            return;
        }

        for (var index = 0; index < children.Count; index++)
        {
            children[index].PlaceInParent();
        }
    }

    /// <summary>Moves a child source to its place, clips it and then places its own children.</summary>
    private void PlaceInParent()
    {
        if (_sourceParent is not { } parent)
        {
            return;
        }

        var client = parent.ClientRectangle();
        _window.SetFrameTopLeftPoint(new(client.X + _sourceOffset.X, client.Y + client.Height - _sourceOffset.Y));
        Clip(parent.VisibleClientRectangle());
        PlaceChildSources();
    }

    /// <summary>Gets the client area.</summary>
    /// <returns>The client area in Cocoa screen coordinates.</returns>
    private CGRect ClientRectangle() => _window.ConvertRectToScreen(_window.ContentView!.Frame);

    /// <summary>Gets the client area without the parts that the parents hide.</summary>
    /// <returns>The visible client area in Cocoa screen coordinates.</returns>
    private CGRect VisibleClientRectangle() =>
        _sourceParent is { } parent ? CGRect.Intersect(ClientRectangle(), parent.VisibleClientRectangle()) : ClientRectangle();

    /// <summary>Hides the content outside an area. The hidden part is transparent, so that the pointer reaches the window below it.</summary>
    /// <param name="area">The visible area in Cocoa screen coordinates.</param>
    private void Clip(CGRect area)
    {
        if (_window.ContentView?.Layer is not { } layer)
        {
            return;
        }

        var client = ClientRectangle();
        if (area.Contains(client))
        {
            if (_unclipped is not { } original)
            {
                return;
            }

            layer.Mask = null;
            _window.BackgroundColor = original.Background;
            _window.IsOpaque = original.IsOpaque;
            _unclipped = null;
            return;
        }

        _unclipped ??= (_window.BackgroundColor, _window.IsOpaque);
        _window.IsOpaque = false;
        _window.BackgroundColor = NSColor.Clear;
        var visible = CGRect.Intersect(client, area);
        layer.Mask = new CAShapeLayer { Path = CGPath.FromRect(visible.IsEmpty ? CGRect.Empty : new(visible.X - client.X, visible.Y - client.Y, visible.Width, visible.Height)) };
    }
}
