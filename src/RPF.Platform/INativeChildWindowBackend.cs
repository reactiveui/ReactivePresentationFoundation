// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Optional native support for showing child windows, views or subsurfaces that a derived HwndHost built, over a window.</summary>
/// <remarks>
/// The meaning of a child handle depends on the backend: an HWND on Windows, an NSView pointer on macOS and the id of a wl_surface on Wayland.
/// Positions are device pixels in the client area of the window with the origin at the top left corner.
/// </remarks>
internal interface INativeChildWindowBackend
{
    /// <summary>Gets whether a window can carry child windows now.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <returns>Whether children can be attached.</returns>
    bool SupportsChildWindows(ulong handle);

    /// <summary>Gets the handle a derived HwndHost receives as the parent of the window it builds.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <returns>The parent handle, or zero when the window has none.</returns>
    nint GetChildParentHandle(ulong handle);

    /// <summary>Makes a built window a child of the native window.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="child">The handle of the child.</param>
    /// <param name="messageHook">The hook that sees the messages of the child, on backends that deliver them.</param>
    /// <returns>The outcome of the check and the attach.</returns>
    NativeChildAttachResult AttachChild(ulong handle, nint child, System.Windows.Interop.HwndSourceHook? messageHook);

    /// <summary>Hides a child and takes it away from the native window without destroying it.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="child">The handle of the child.</param>
    void DetachChild(ulong handle, nint child);

    /// <summary>Gets whether a child is still alive.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="child">The handle of the child.</param>
    /// <returns>Whether the child is alive.</returns>
    bool IsChild(ulong handle, nint child);

    /// <summary>Reads the size of a child.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="child">The handle of the child.</param>
    /// <param name="width">Receives the width in device pixels.</param>
    /// <param name="height">Receives the height in device pixels.</param>
    /// <returns>Whether the size is known.</returns>
    bool TryGetChildSize(ulong handle, nint child, out int width, out int height);

    /// <summary>Moves and sizes a child.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="child">The handle of the child.</param>
    /// <param name="x">The left edge in device pixels.</param>
    /// <param name="y">The top edge in device pixels.</param>
    /// <param name="width">The width in device pixels.</param>
    /// <param name="height">The height in device pixels.</param>
    void SetChildBounds(ulong handle, nint child, int x, int y, int width, int height);

    /// <summary>Limits the visible part of a child.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="child">The handle of the child.</param>
    /// <param name="x">The left edge of the visible part, relative to the child.</param>
    /// <param name="y">The top edge of the visible part, relative to the child.</param>
    /// <param name="width">The width of the visible part.</param>
    /// <param name="height">The height of the visible part.</param>
    void SetChildClip(ulong handle, nint child, int x, int y, int width, int height);

    /// <summary>Shows all of a child.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="child">The handle of the child.</param>
    void ClearChildClip(ulong handle, nint child);

    /// <summary>Shows or hides a child.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="child">The handle of the child.</param>
    /// <param name="visible">Whether the child is shown.</param>
    void SetChildVisible(ulong handle, nint child, bool visible);

    /// <summary>Enables or disables input for a child.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="child">The handle of the child.</param>
    /// <param name="enabled">Whether the child takes input.</param>
    void SetChildEnabled(ulong handle, nint child, bool enabled);

    /// <summary>Moves keyboard focus to a child.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="child">The handle of the child.</param>
    /// <returns>Whether the child has focus afterwards.</returns>
    bool FocusChild(ulong handle, nint child);

    /// <summary>Gets whether a child, or something inside it, has keyboard focus.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="child">The handle of the child.</param>
    /// <returns>Whether focus is inside the child.</returns>
    bool ChildHasFocus(ulong handle, nint child);
}
