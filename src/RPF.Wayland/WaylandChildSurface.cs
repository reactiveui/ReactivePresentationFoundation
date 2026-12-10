// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>A wl_surface of a hosted child that is placed over a window as a desynchronized subsurface.</summary>
/// <remarks>
/// The surface takes no pointer input: its input region is empty, so the compositor delivers pointer and keyboard input to the window
/// below, which routes it to the element that hosts the child.
/// </remarks>
internal sealed class WaylandChildSurface : IDisposable
{
    /// <summary>The number of buffers rotated between frames of the content.</summary>
    private const int BufferCount = 2;

    /// <summary>The surface of the child.</summary>
    private readonly WlSurface _surface;

    /// <summary>The client that owns the connection.</summary>
    private readonly WaylandClient _client;

    /// <summary>The buffers of the content.</summary>
    private ShmFramebuffer? _frames;

    /// <summary>The window the surface is placed over, or null while the child is parked.</summary>
    private WaylandWindow? _parent;

    /// <summary>The subsurface role, or null while the child is parked.</summary>
    private WlSubsurface? _subsurface;

    /// <summary>The viewport that crops the content, or null when the compositor has none.</summary>
    private WpViewport? _viewport;

    /// <summary>The buffer that shows the content.</summary>
    private WlBuffer? _buffer;

    /// <summary>The left edge of the bounds in device pixels.</summary>
    private int _x;

    /// <summary>The top edge of the bounds in device pixels.</summary>
    private int _y;

    /// <summary>The width of the bounds in device pixels.</summary>
    private int _width;

    /// <summary>The height of the bounds in device pixels.</summary>
    private int _height;

    /// <summary>The visible part relative to the bounds in device pixels, or null when all of it shows.</summary>
    private (int X, int Y, int Width, int Height)? _clip;

    /// <summary>Whether the child is shown.</summary>
    private bool _visible;

    /// <summary>Whether the surface was destroyed.</summary>
    private bool _disposed;

    /// <summary>Whether the child takes input.</summary>
    private bool _enabled = true;

    /// <summary>Initializes a new instance of the <see cref="WaylandChildSurface"/> class.</summary>
    /// <param name="client">The client that owns the connection.</param>
    /// <param name="surface">The surface that carries the content of the child.</param>
    internal WaylandChildSurface(WaylandClient client, WlSurface surface)
    {
        _client = client;
        _surface = surface;
    }

    /// <summary>Gets the id of the wl_surface, which the application and the host use as the handle of the child.</summary>
    internal uint Id => _surface.Id;

    /// <summary>Gets whether the surface is placed over a window.</summary>
    internal bool IsAttached => _subsurface is not null;

    /// <summary>Gets whether the child takes input. A disabled child cannot hold the keyboard focus of its window.</summary>
    internal bool IsEnabled => _enabled;

    /// <summary>Gets whether the child holds the keyboard focus of the window it is placed over and that window is active.</summary>
    internal bool HasFocus => _parent is { } parent && parent.HasChildFocus(Id);

    /// <summary>Gets the width of the content in device pixels.</summary>
    internal int ContentWidth { get; private set; }

    /// <summary>Gets the height of the content in device pixels.</summary>
    internal int ContentHeight { get; private set; }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Detach();
        _frames?.Dispose();
        _surface.Destroy();
        _client.ReleaseChildSurface(Id);
        _client.Connection.Flush();
    }

    /// <summary>Makes the surface a subsurface of a window, above it, that takes no input and commits without waiting for the window.</summary>
    /// <param name="parent">The window.</param>
    /// <returns>Whether the surface is placed.</returns>
    internal bool Attach(WaylandWindow parent)
    {
        if (_disposed || _client.GetSubcompositor() is not { } subcompositor)
        {
            return false;
        }

        if (ReferenceEquals(_parent, parent))
        {
            return true;
        }

        Detach();
        _parent = parent;
        _subsurface = subcompositor.GetSubsurface(_surface, parent.BaseSurface);
        _subsurface.SetDesync();
        _subsurface.PlaceAbove(parent.BaseSurface);
        var empty = _client.Compositor.CreateRegion();
        _surface.SetInputRegion(empty);
        empty.Destroy();
        _viewport = _client.GetViewporter()?.GetViewport(_surface);
        Apply();
        return true;
    }

    /// <summary>Takes the subsurface role away, which unmaps the surface.</summary>
    internal void Detach()
    {
        if (_subsurface is null)
        {
            return;
        }

        _parent?.ClearFocusedChildSurface(Id);
        _viewport?.Destroy();
        _viewport = null;
        _subsurface.Destroy();
        _subsurface = null;
        var parent = _parent;
        _parent = null;
        parent?.CommitBaseSurface();
    }

    /// <summary>Replaces the content of the child.</summary>
    /// <param name="bgra">The pixels, four bytes each, premultiplied BGRA, row by row.</param>
    /// <param name="width">The width in device pixels.</param>
    /// <param name="height">The height in device pixels.</param>
    internal void SetContent(ReadOnlySpan<byte> bgra, int width, int height)
    {
        if (_disposed || width <= 0 || height <= 0 || bgra.Length < width * height * ShmFramebuffer.BytesPerPixel)
        {
            return;
        }

        if (_frames is null || _frames.Width != width || _frames.Height != height)
        {
            _frames?.Dispose();
            _frames = new(_client.Connection, _client.Shm, width, height, BufferCount, WlShm.Argb8888);
        }

        var slot = _frames.AcquireFree();
        if (slot < 0)
        {
            return;
        }

        bgra[.._frames.FrameSize].CopyTo(_frames.Pixels(slot));
        _buffer = _frames.Submit(slot);
        ContentWidth = width;
        ContentHeight = height;
        Apply();
    }

    /// <summary>Moves and sizes the child.</summary>
    /// <param name="x">The left edge in device pixels.</param>
    /// <param name="y">The top edge in device pixels.</param>
    /// <param name="width">The width in device pixels.</param>
    /// <param name="height">The height in device pixels.</param>
    internal void SetBounds(int x, int y, int width, int height)
    {
        (_x, _y, _width, _height) = (x, y, width, height);
        Apply();
    }

    /// <summary>Limits the visible part of the child.</summary>
    /// <param name="clip">The visible part relative to the bounds in device pixels, or null to show all of the child.</param>
    internal void SetClip((int X, int Y, int Width, int Height)? clip)
    {
        _clip = clip;
        Apply();
    }

    /// <summary>Enables or disables the child. The surface of a child has an empty input region, so this is only the state that keyboard focus follows.</summary>
    /// <param name="enabled">Whether the child takes input.</param>
    internal void SetEnabled(bool enabled)
    {
        _enabled = enabled;
        if (!enabled)
        {
            _parent?.ClearFocusedChildSurface(Id);
        }
    }

    /// <summary>Gives the keyboard focus of the window the child is placed over to the child. The keys still arrive at the window and reach the element that hosts the child.</summary>
    /// <returns>Whether the child holds the focus: false while it is parked or disabled.</returns>
    internal bool Focus() => _enabled && _parent is { } parent && parent.SetFocusedChildSurface(Id);

    /// <summary>Shows or hides the child.</summary>
    /// <param name="visible">Whether the child is shown.</param>
    internal void SetVisible(bool visible)
    {
        _visible = visible;
        Apply();
    }

    /// <summary>Sends the state of the child to the compositor: position, viewport and content, then commits the child and its parent.</summary>
    private void Apply()
    {
        if (_disposed || _subsurface is not { } subsurface || _parent is not { } parent)
        {
            return;
        }

        var scale = Math.Max(parent.ScaleFactor, 1);
        var bufferScale = parent.UsesViewport ? 1 : Math.Max(parent.Scale, 1);
        var plan = WaylandSubsurfaceGeometry.Plan(_width, _height, ContentWidth, ContentHeight, bufferScale, scale, _clip);
        subsurface.SetPosition(WaylandSubsurfaceGeometry.ToSurface(_x, scale) + plan.OffsetX, WaylandSubsurfaceGeometry.ToSurface(_y, scale) + plan.OffsetY);
        ApplyViewport(plan);
        _surface.SetBufferScale(bufferScale);
        CommitContent();
        parent.CommitBaseSurface();
    }

    /// <summary>Attaches the buffer when the child is shown, or none when it is hidden or clipped away, and commits the child surface.</summary>
    private void CommitContent()
    {
        var shown = _visible && _buffer is not null && (_clip is not { } clip || (clip.Width > 0 && clip.Height > 0));
        _surface.Attach(shown ? _buffer : null);
        if (shown)
        {
            _surface.DamageBuffer(0, 0, ContentWidth, ContentHeight);
        }

        _surface.Commit();
    }

    /// <summary>Crops and scales the content to the visible part, when the compositor has a viewporter.</summary>
    /// <param name="plan">The viewport plan.</param>
    private void ApplyViewport(in WaylandViewportPlan plan)
    {
        if (_viewport is not { } viewport || ContentWidth == 0 || ContentHeight == 0)
        {
            return;
        }

        if (plan.IsIdentity)
        {
            viewport.SetSource(WaylandSubsurfaceGeometry.Unset, WaylandSubsurfaceGeometry.Unset, WaylandSubsurfaceGeometry.Unset, WaylandSubsurfaceGeometry.Unset);
            viewport.SetDestination(WaylandSubsurfaceGeometry.Unset, WaylandSubsurfaceGeometry.Unset);
            return;
        }

        if (plan.SourceWidth <= 0 || plan.SourceHeight <= 0)
        {
            return;
        }

        viewport.SetSource(plan.SourceX, plan.SourceY, plan.SourceWidth, plan.SourceHeight);
        viewport.SetDestination(plan.DestinationWidth, plan.DestinationHeight);
    }
}
