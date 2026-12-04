// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.Presentation;

/// <summary>Allows a presentation host to show native child windows over its window. This interface is an RPF addition to WPF.</summary>
/// <remarks>
/// <see cref="HwndHost"/> uses it to place the window its derived class builds. The meaning of a handle depends on the platform:
/// an HWND on Windows, an NSView pointer on macOS and the id of a wl_surface of the connection of the host on Wayland.
/// All positions are device pixels in the client area of the host window, with the origin at its top left corner.
/// </remarks>
public interface INativeChildWindowHost
{
    /// <summary>Gets whether the native window of the host can carry child windows now.</summary>
    bool SupportsNativeChildWindows { get; }

    /// <summary>Gets the handle a derived <see cref="HwndHost"/> receives as the parent of the window it builds, or zero when the host has no native window.</summary>
    IntPtr ChildParentHandle { get; }

    /// <summary>Makes a window built for the host a child of its native window.</summary>
    /// <param name="child">The handle of the child window.</param>
    /// <param name="messageHook">The hook that sees the messages of the child on platforms that deliver them, or null.</param>
    /// <returns>The outcome of the check and the attach.</returns>
    NativeChildAttachResult AttachChildWindow(IntPtr child, HwndSourceHook? messageHook);

    /// <summary>Hides a child window and removes it from the native window without destroying it.</summary>
    /// <param name="child">The handle of the child window.</param>
    void DetachChildWindow(IntPtr child);

    /// <summary>Gets whether a handle still identifies a live child window.</summary>
    /// <param name="child">The handle of the child window.</param>
    /// <returns><see langword="true"/> if the window is alive.</returns>
    bool IsChildWindow(IntPtr child);

    /// <summary>Reads the current size of a child window.</summary>
    /// <param name="child">The handle of the child window.</param>
    /// <param name="width">Receives the width in device pixels.</param>
    /// <param name="height">Receives the height in device pixels.</param>
    /// <returns><see langword="true"/> if the platform knows the size; otherwise, <see langword="false"/>.</returns>
    bool TryGetChildSize(IntPtr child, out int width, out int height);

    /// <summary>Moves and sizes a child window.</summary>
    /// <param name="child">The handle of the child window.</param>
    /// <param name="x">The left edge in device pixels.</param>
    /// <param name="y">The top edge in device pixels.</param>
    /// <param name="width">The width in device pixels.</param>
    /// <param name="height">The height in device pixels.</param>
    void SetChildBounds(IntPtr child, int x, int y, int width, int height);

    /// <summary>Limits the visible part of a child window to a rectangle.</summary>
    /// <param name="child">The handle of the child window.</param>
    /// <param name="x">The left edge of the visible part, relative to the left edge of the child, in device pixels.</param>
    /// <param name="y">The top edge of the visible part, relative to the top edge of the child, in device pixels.</param>
    /// <param name="width">The width of the visible part in device pixels.</param>
    /// <param name="height">The height of the visible part in device pixels.</param>
    void SetChildClip(IntPtr child, int x, int y, int width, int height);

    /// <summary>Shows all of a child window again.</summary>
    /// <param name="child">The handle of the child window.</param>
    void ClearChildClip(IntPtr child);

    /// <summary>Shows or hides a child window.</summary>
    /// <param name="child">The handle of the child window.</param>
    /// <param name="visible">Whether the window is shown.</param>
    void SetChildVisible(IntPtr child, bool visible);

    /// <summary>Enables or disables input for a child window.</summary>
    /// <param name="child">The handle of the child window.</param>
    /// <param name="enabled">Whether the window takes input.</param>
    void SetChildEnabled(IntPtr child, bool enabled);

    /// <summary>Moves keyboard focus to a child window.</summary>
    /// <param name="child">The handle of the child window.</param>
    /// <returns><see langword="true"/> if the window has focus afterwards.</returns>
    bool FocusChild(IntPtr child);

    /// <summary>Gets whether a child window, or a window inside it, has keyboard focus.</summary>
    /// <param name="child">The handle of the child window.</param>
    /// <returns><see langword="true"/> if focus is inside the window.</returns>
    bool ChildHasFocus(IntPtr child);
}
