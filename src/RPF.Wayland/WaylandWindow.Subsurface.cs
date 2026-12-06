// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland;

/// <summary>The subsurface role of a window: a window that is a child of another window and moves with it.</summary>
internal sealed partial class WaylandWindow
{
    /// <summary>The horizontal position of the subsurface in the logical client coordinates of its parent.</summary>
    private int _subsurfaceX;

    /// <summary>The vertical position of the subsurface in the logical client coordinates of its parent.</summary>
    private int _subsurfaceY;

    /// <summary>Gets a value indicating whether the window is a subsurface of another window.</summary>
    internal bool IsSubsurface => _subsurface is not null;

    /// <summary>Gets the window this subsurface is a child of, or null for a top-level window and a popup.</summary>
    internal WaylandWindow? Parent => _parent;

    /// <summary>Gets the horizontal position of the subsurface in the logical client coordinates of its parent.</summary>
    internal int SubsurfaceX => _subsurfaceX;

    /// <summary>Gets the vertical position of the subsurface in the logical client coordinates of its parent.</summary>
    internal int SubsurfaceY => _subsurfaceY;

    /// <summary>Creates a window that is a subsurface of another window. It takes pointer input of its own and presents frames independently of its parent.</summary>
    /// <param name="client">The client.</param>
    /// <param name="parent">The window the subsurface is a child of.</param>
    /// <param name="bounds">The rectangle of the subsurface in the logical client coordinates of the parent.</param>
    /// <returns>The window; null when the compositor has no <c>wl_subcompositor</c>, or the parent is not open.</returns>
    internal static WaylandWindow? OpenSubsurface(WaylandClient client, WaylandWindow parent, PopupBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(parent);
        if (!parent.IsOpen || client.GetSubcompositor() is not { } subcompositor)
        {
            return null;
        }

        WaylandWindow window = new(client, parent, subcompositor, bounds);
        window.InitializeSubsurface();
        return window;
    }

    /// <summary>Moves the subsurface. The position takes effect with the next commit of the parent, which this call makes.</summary>
    /// <param name="x">The horizontal position in the logical client coordinates of the parent.</param>
    /// <param name="y">The vertical position in the logical client coordinates of the parent.</param>
    internal void SetPosition(int x, int y)
    {
        if (_subsurface is null || !IsOpen || (x == _subsurfaceX && y == _subsurfaceY))
        {
            return;
        }

        _subsurfaceX = x;
        _subsurfaceY = y;
        _subsurface.SetPosition(x, y);
        _parent?.CommitBaseSurface();
    }

    /// <summary>Sets the size of the subsurface, which the next frame presents at.</summary>
    /// <param name="width">The width in logical units, or NaN to retain it.</param>
    /// <param name="height">The height in logical units, or NaN to retain it.</param>
    private void ResizeSubsurface(double width, double height)
    {
        if (!IsOpen)
        {
            return;
        }

        if (!double.IsNaN(width))
        {
            Width = ToLogicalSize(width);
        }

        if (!double.IsNaN(height))
        {
            Height = ToLogicalSize(height);
        }
    }

    /// <summary>Places the subsurface, takes the scale of the parent and makes the window known to the client for input.</summary>
    private void InitializeSubsurface()
    {
        AttachFractionalScale();
        _preferredFractionalScale = _parent!._preferredFractionalScale;
        _surface.PreferredScaleChanged = scale => Scale = Math.Max(1, scale);
        _surface.SetBufferScale(BufferScale);
        _committedScale = BufferScale;
        _subsurface!.SetDesync();
        _subsurface.SetPosition(_subsurfaceX, _subsurfaceY);
        _client.Attach(_surface.Id, this);
        _configured = true;
        IsOpen = true;
        _surface.Commit();
        _parent.CommitBaseSurface();
    }
}
