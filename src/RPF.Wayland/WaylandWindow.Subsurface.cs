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

    /// <summary>Whether the window has the subsurface role, which it keeps while it is detached from its parent.</summary>
    private bool _isSubsurface;

    /// <summary>Whether the compositor activated the window.</summary>
    private bool _active;

    /// <summary>The subsurface that receives the keys of this window, or null.</summary>
    private WaylandWindow? _keyboardDelegate;

    /// <summary>The surface of the hosted child that holds the focus of this window, or zero.</summary>
    private uint _focusedChild;

    /// <summary>Whether the subsurface takes input.</summary>
    private bool _enabled = true;

    /// <summary>Whether the subsurface is shown.</summary>
    private bool _subsurfaceShown = true;

    /// <summary>The last frame presented, kept while the subsurface is hidden so that showing it again presents it.</summary>
    private byte[]? _hiddenFrame;

    /// <summary>The width of the hidden frame in pixels.</summary>
    private int _hiddenFrameWidth;

    /// <summary>The height of the hidden frame in pixels.</summary>
    private int _hiddenFrameHeight;

    /// <summary>The slot of the frame buffer that was presented last, or minus one.</summary>
    private int _presentedSlot = -1;

    /// <summary>The window the popup was requested for, which is a descendant of its owner when it was requested for a subsurface.</summary>
    private WaylandWindow? _popupBase;

    /// <summary>Gets a value indicating whether the window is a subsurface of another window.</summary>
    internal bool IsSubsurface => _isSubsurface;

    /// <summary>Gets the window this subsurface is a child of, or null for a top-level window and a popup.</summary>
    internal WaylandWindow? Parent => _parent;

    /// <summary>Gets the horizontal position of the subsurface in the logical client coordinates of its parent.</summary>
    internal int SubsurfaceX => _subsurfaceX;

    /// <summary>Gets the vertical position of the subsurface in the logical client coordinates of its parent.</summary>
    internal int SubsurfaceY => _subsurfaceY;

    /// <summary>Gets whether the subsurface is shown. A subsurface is shown until <see cref="SetSubsurfaceVisible"/> hides it.</summary>
    internal bool IsSubsurfaceVisible => _subsurfaceShown;

    /// <summary>Gets whether the subsurface takes input.</summary>
    internal bool IsSubsurfaceEnabled => _enabled;

    /// <summary>Gets the surface of the hosted child that holds the keyboard focus of this window, or zero.</summary>
    internal uint FocusedChildSurface => _focusedChild;

    /// <summary>Gets the surface of the subsurface that holds the keyboard focus of this window and takes its keys and text input, or zero.</summary>
    internal uint KeyboardDelegateSurface => _keyboardDelegate?.SurfaceId ?? 0;

    /// <summary>
    /// Gets the window that a popup anchored to this window is a child of on the wire: the window itself, or for a subsurface the window it is placed in, because
    /// only an <c>xdg_surface</c> can have a popup. Null for a subsurface that is not placed in a window.
    /// </summary>
    internal WaylandWindow? PopupRoot
    {
        get
        {
            var window = this;
            while (window._isSubsurface)
            {
                window = window._parent;
                if (window is null)
                {
                    return null;
                }
            }

            return window;
        }
    }

    /// <summary>Gets whether the window is a subsurface that its active parent gave its keyboard focus to.</summary>
    private bool HoldsParentKeyboardFocus => _isSubsurface && _parent is { IsActive: true } parent && ReferenceEquals(parent._keyboardDelegate, this);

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

    /// <summary>Gets whether a hosted child of this window has the keyboard focus: this window is active and the child is the one that holds its focus.</summary>
    /// <param name="surface">The surface of the child.</param>
    /// <returns>Whether the child has the keyboard focus.</returns>
    internal bool HasChildFocus(uint surface) => IsActive && surface != 0 && _focusedChild == surface;

    /// <summary>Shows or hides a subsurface on its own, without a parent request: a hidden subsurface has no buffer attached and does not take input.</summary>
    /// <remarks>
    /// The frame that was shown when the subsurface is hidden, or a newer frame that is presented or committed while it is hidden, is kept, and showing the subsurface
    /// shows it again. A buffer that was committed with <see cref="CommitFrame"/> is kept as it is, without a copy, and its owner is not told that it was released while
    /// it is kept; a buffer that its owner destroyed meanwhile is not shown.
    /// </remarks>
    /// <param name="visible">Whether the subsurface is shown.</param>
    internal unsafe void SetSubsurfaceVisible(bool visible)
    {
        if (!_isSubsurface || !IsOpen || visible == _subsurfaceShown)
        {
            return;
        }

        if (!visible)
        {
            if (!KeepShownBuffer())
            {
                KeepPresentedFrame();
            }

            _subsurfaceShown = false;
            _surface.Attach(null);
            _surface.Commit();
            _client.Connection.Flush();
            return;
        }

        _subsurfaceShown = true;
        if (ShowKeptBuffer() || _hiddenFrame is not { } frame || _hiddenFrameWidth == 0)
        {
            return;
        }

        fixed (byte* pixels = frame)
        {
            _ = Present((nint)pixels, _hiddenFrameWidth, _hiddenFrameHeight);
        }
    }

    /// <summary>Enables or disables a subsurface. A disabled subsurface neither takes input nor holds the keyboard focus of its parent.</summary>
    /// <param name="enabled">Whether the subsurface takes input.</param>
    internal void SetSubsurfaceEnabled(bool enabled)
    {
        if (!_isSubsurface || enabled == _enabled)
        {
            return;
        }

        _enabled = enabled;
        SetInputSuppressed(!enabled);
        if (!enabled)
        {
            _parent?.ReleaseKeyboardDelegate(this);
        }
    }

    /// <summary>Gives the keyboard focus of this window to one of its subsurfaces: the keys, the key repeat and the text input of this window then go to the subsurface.</summary>
    /// <param name="child">The subsurface, which must be placed in this window and enabled, or null to take the focus back.</param>
    /// <returns>Whether the focus is where it was asked for.</returns>
    internal bool SetKeyboardDelegate(WaylandWindow? child)
    {
        if (child is null)
        {
            ReleaseKeyboardDelegate(null);
            return true;
        }

        if (!IsOpen || !child.IsOpen || !ReferenceEquals(child._parent, this) || !child._enabled)
        {
            return false;
        }

        if (!ReferenceEquals(_keyboardDelegate, child))
        {
            _repeatCode = 0;
            _pendingAccent = '\0';
            _keyboardDelegate?.OnKeyboardLeft();
            _keyboardDelegate = child;
            _focusedChild = child.SurfaceId;
            _client.GetTextInput()?.Redirect(SurfaceId, child.SurfaceId);
            _client.KeyFilter?.OnKeyboardRedirect(SurfaceId, child.SurfaceId);
        }

        return true;
    }

    /// <summary>Gives the keyboard focus of this window to a hosted child that has no window of its own and takes no input.</summary>
    /// <param name="surface">The surface of the child.</param>
    /// <returns>Whether the focus is where it was asked for.</returns>
    internal bool SetFocusedChildSurface(uint surface)
    {
        if (!IsOpen || surface == 0)
        {
            return false;
        }

        ReleaseKeyboardDelegate(null);
        _focusedChild = surface;
        return true;
    }

    /// <summary>Takes the focus away from a hosted child.</summary>
    /// <param name="surface">The surface of the child.</param>
    internal void ClearFocusedChildSurface(uint surface)
    {
        if (surface == 0 || _focusedChild != surface)
        {
            return;
        }

        ReleaseKeyboardDelegate(null);
        _focusedChild = 0;
    }

    /// <summary>Makes the subsurface a child of another window, which the compositor treats as a new subsurface, because a subsurface has no request that changes its parent.</summary>
    /// <param name="parent">The window the subsurface is placed in.</param>
    /// <returns>Whether the subsurface is a child of the window; false when it is no subsurface, there is no subcompositor, or the window is the subsurface or one of its descendants.</returns>
    internal bool Attach(WaylandWindow parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        if (!_isSubsurface || !IsOpen || !parent.IsOpen || _client.GetSubcompositor() is not { } subcompositor || IsAncestorOrSelf(parent))
        {
            return false;
        }

        if (ReferenceEquals(_parent, parent) && _subsurface is not null)
        {
            return true;
        }

        Detach();
        _parent = parent;
        _subsurface = subcompositor.GetSubsurface(_surface, parent._surface);
        Scale = parent.Scale;
        _preferredFractionalScale = parent._preferredFractionalScale;
        _subsurface.SetDesync();
        _subsurface.SetPosition(_subsurfaceX, _subsurfaceY);
        ApplyScale();
        _surface.Commit();
        parent.CommitBaseSurface();
        return true;
    }

    /// <summary>Takes the subsurface out of its parent, which unmaps it. The window stays open and can be attached again.</summary>
    internal void Detach()
    {
        if (_subsurface is null)
        {
            return;
        }

        var parent = _parent;
        parent?.ReleaseKeyboardDelegate(this);
        _subsurface.Destroy();
        _subsurface = null;
        _parent = null;
        _client.Connection.Flush();
        if (parent is { IsOpen: true })
        {
            parent.CommitBaseSurface();
        }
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

    /// <summary>Converts a rectangle in the coordinates of this window to the coordinates of the window that carries the popup.</summary>
    /// <param name="bounds">The rectangle in the logical client coordinates of this window.</param>
    /// <returns>The rectangle in the logical client coordinates of <see cref="PopupRoot"/>.</returns>
    private PopupBounds ToRootBounds(PopupBounds bounds)
    {
        var x = bounds.X;
        var y = bounds.Y;
        for (var window = this; window._isSubsurface && window._parent is { } parent; window = parent)
        {
            x += window._subsurfaceX;
            y += window._subsurfaceY;
        }

        return new(x, y, bounds.Width, bounds.Height);
    }

    /// <summary>Gets whether a window is this window or has it among its parents.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Whether placing this window in the window would make a cycle.</returns>
    private bool IsAncestorOrSelf(WaylandWindow window)
    {
        for (WaylandWindow? current = window; current is not null; current = current._parent)
        {
            if (ReferenceEquals(current, this))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Takes the keyboard focus of the parent away from this window and from its surface, when it is a subsurface that is placed in a parent.</summary>
    private void ReleaseParentFocus()
    {
        if (_parent is not { } parent)
        {
            return;
        }

        parent.ReleaseKeyboardDelegate(this);
        parent.ClearFocusedChildSurface(SurfaceId);
    }

    /// <summary>Takes the keyboard focus back from a subsurface and ends the redirect of the text input.</summary>
    /// <param name="child">The subsurface that must hold the focus for the release to apply, or null for any.</param>
    private void ReleaseKeyboardDelegate(WaylandWindow? child)
    {
        if (_keyboardDelegate is not { } current || (child is not null && !ReferenceEquals(current, child)))
        {
            return;
        }

        current.OnKeyboardLeft();
        _keyboardDelegate = null;
        _focusedChild = _focusedChild == current.SurfaceId ? 0 : _focusedChild;
        _client.GetTextInput()?.Redirect(SurfaceId, 0);
        _client.KeyFilter?.OnKeyboardRedirect(SurfaceId, 0);
    }

    /// <summary>Copies the frame that was presented last, which the shared memory still holds, so that showing the subsurface again can present it.</summary>
    private void KeepPresentedFrame()
    {
        if (_framebuffer is not { } frames || _presentedSlot < 0)
        {
            return;
        }

        var size = frames.FrameSize;
        if (_hiddenFrame is null || _hiddenFrame.Length != size)
        {
            _hiddenFrame = new byte[size];
        }

        frames.Pixels(_presentedSlot).CopyTo(_hiddenFrame);
        _hiddenFrameWidth = frames.Width;
        _hiddenFrameHeight = frames.Height;
    }

    /// <summary>Keeps a frame that is presented while the subsurface is hidden.</summary>
    /// <param name="pixels">The first of width times height 32-bit pixels.</param>
    /// <param name="width">The frame width in buffer pixels.</param>
    /// <param name="height">The frame height in buffer pixels.</param>
    private unsafe void KeepHiddenFrame(nint pixels, int width, int height)
    {
        ReleaseKeptBuffer();
        var size = width * height * ShmFramebuffer.BytesPerPixel;
        if (_hiddenFrame is null || _hiddenFrame.Length != size)
        {
            _hiddenFrame = new byte[size];
        }

        new ReadOnlySpan<byte>((void*)pixels, size).CopyTo(_hiddenFrame);
        _hiddenFrameWidth = width;
        _hiddenFrameHeight = height;
    }
}
