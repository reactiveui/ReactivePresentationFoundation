// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Shows the cursor of the window that holds pointer focus.</summary>
internal sealed partial class WaylandClient
{
    /// <summary>The manager that creates the cursor shape device of the pointer.</summary>
    private WpCursorShapeManagerV1? _cursorShapeManager;

    /// <summary>The device that sets the cursor shape of the pointer.</summary>
    private WpCursorShapeDeviceV1? _cursorShapeDevice;

    /// <summary>The pointer that <see cref="_cursorShapeDevice"/> was created for.</summary>
    private WlPointer? _cursorShapePointer;

    /// <summary>The surface that shows custom cursors as the cursor image of the pointer.</summary>
    private WlSurface? _cursorSurface;

    /// <summary>The buffers of the custom cursor that is shown.</summary>
    private WaylandCursorBuffers? _cursorBuffers;

    /// <summary>Gets a value indicating whether the compositor lets a client choose a cursor by shape.</summary>
    internal bool SupportsCursorShapes => _globals.ContainsKey(WpCursorShapeManagerV1.InterfaceName);

    /// <summary>Sets the cursor of a window and shows it at once when the window holds pointer focus.</summary>
    /// <param name="window">The window.</param>
    /// <param name="shape">The shape from <see cref="CursorShapes"/>, or <see cref="CursorShapes.Hidden"/>.</param>
    /// <returns>Whether the compositor can show cursors by shape.</returns>
    internal bool SetWindowCursor(WaylandWindow window, uint shape)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.CursorShape = shape;
        window.CustomCursor = null;
        if (ReferenceEquals(PointerWindow(), window))
        {
            ApplyWindowCursor(window);
        }

        return SupportsCursorShapes || shape == CursorShapes.Hidden;
    }

    /// <summary>Sets a cursor made of images and shows it at once when the window holds pointer focus. It stays until a cursor shape is set.</summary>
    /// <param name="window">The window.</param>
    /// <param name="cursor">The cursor.</param>
    /// <returns>Whether the cursor is shown.</returns>
    internal bool SetWindowCustomCursor(WaylandWindow window, WaylandCustomCursor cursor)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(cursor);
        window.CustomCursor = cursor;
        window.CursorStep = 0;
        if (ReferenceEquals(PointerWindow(), window))
        {
            ApplyWindowCursor(window);
        }

        return true;
    }

    /// <summary>Gets whether a window holds the pointer focus.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Whether the pointer is over the window.</returns>
    internal bool HoldsPointer(WaylandWindow window) => ReferenceEquals(PointerWindow(), window);

    /// <summary>Shows the current step of the custom cursor of a window.</summary>
    /// <param name="window">The window, which holds pointer focus.</param>
    internal void ShowCursorStep(WaylandWindow window)
    {
        if (window.CustomCursor is not null && _pointer is { } pointer)
        {
            ShowCustomCursor(pointer, window, window.CustomCursor);
            Connection.Flush();
        }
    }

    /// <summary>Sends the cursor of a window to the compositor.</summary>
    /// <param name="window">The window holding pointer focus, or null.</param>
    private void ApplyWindowCursor(WaylandWindow? window)
    {
        if (window is null || _pointer is not { } pointer)
        {
            return;
        }

        if (window.CustomCursor is { } custom)
        {
            ShowCustomCursor(pointer, window, custom);
            return;
        }

        if (window.CursorShape == CursorShapes.Hidden)
        {
            pointer.SetCursor(pointer.EnterSerial, 0, 0, 0);
            return;
        }

        var device = CursorShapeDeviceFor(pointer);
        device?.SetShape(pointer.EnterSerial, window.CursorShape);
    }

    /// <summary>Shows one step of a custom cursor: the image goes into the buffer of a cursor surface, which the pointer shows with its hot spot.</summary>
    /// <param name="pointer">The pointer.</param>
    /// <param name="window">The window holding pointer focus.</param>
    /// <param name="cursor">The cursor.</param>
    private void ShowCustomCursor(WlPointer pointer, WaylandWindow window, WaylandCustomCursor cursor)
    {
        var scale = OutputScale;
        if (_cursorBuffers is null || !ReferenceEquals(_cursorBuffers.Cursor, cursor) || _cursorBuffers.Scale != scale)
        {
            _cursorBuffers?.Dispose();
            _cursorBuffers = new(Shm, cursor, scale);
        }

        var step = window.CursorStep % cursor.Sequence.Length;
        var index = cursor.Sequence[step];
        var frame = cursor.Frames[index];
        var surface = _cursorSurface ??= Compositor.CreateSurface();
        surface.SetBufferScale(scale);
        surface.Attach(_cursorBuffers.BufferOf(index));
        surface.DamageBuffer(0, 0, frame.Width * scale, frame.Height * scale);
        surface.Commit();
        pointer.SetCursor(pointer.EnterSerial, surface.Id, frame.HotspotX, frame.HotspotY);
        window.ScheduleCursorStep(cursor.DelaysMilliseconds[step]);
    }

    /// <summary>Gets the device that sets the cursor shape of a pointer.</summary>
    /// <param name="pointer">The pointer.</param>
    /// <returns>The device, or null when the compositor offers no cursor shape protocol.</returns>
    private WpCursorShapeDeviceV1? CursorShapeDeviceFor(WlPointer pointer)
    {
        if (ReferenceEquals(_cursorShapePointer, pointer))
        {
            return _cursorShapeDevice;
        }

        _cursorShapeDevice?.Destroy();
        _cursorShapeDevice = null;
        _cursorShapePointer = pointer;
        if (_cursorShapeManager is null &&
            TryBindGlobal("wp_cursor_shape_manager_v1"u8, WpCursorShapeManagerV1.InterfaceName, 1, static c => new WpCursorShapeManagerV1(c), out var manager))
        {
            _cursorShapeManager = manager;
        }

        _cursorShapeDevice = _cursorShapeManager?.GetPointer(pointer);
        return _cursorShapeDevice;
    }
}
