// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Creates the native windows of window sources and exposes the handles and window messages of native windows.</summary>
/// <remarks>The identities are the ones of <see cref="INativeWindowBackend"/>, so a source window is polled, drawn on and closed through it.</remarks>
internal interface INativeHwndSourceBackend
{
    /// <summary>Gets whether the window procedure of the platform offers its messages to <see cref="INativeWindowMessageHook"/> instances.</summary>
    bool SupportsWindowMessages { get; }

    /// <summary>Creates the native window of a window source.</summary>
    /// <param name="creation">The class style, style, extended style, position, size, name and parent.</param>
    /// <param name="hook">The hook that sees the messages of the window from its first message on, or null.</param>
    /// <returns>The window identity, or zero when the platform cannot create the window.</returns>
    ulong CreateSourceWindow(NativeHwndSourceCreation creation, INativeWindowMessageHook? hook);

    /// <summary>Reads the native handle of a window.</summary>
    /// <param name="identity">The window identity.</param>
    /// <returns>The HWND on Windows, the NSWindow or NSView pointer on macOS, the wl_surface object identity on Wayland, or zero when the window is not open.</returns>
    nint GetNativeHandle(ulong identity);

    /// <summary>Connects the hook that sees the messages of a window before the host handles them.</summary>
    /// <param name="identity">The window identity.</param>
    /// <param name="hook">The hook, or null to remove it.</param>
    void SetMessageHook(ulong identity, INativeWindowMessageHook? hook);

    /// <summary>Resizes a window.</summary>
    /// <param name="identity">The window identity.</param>
    /// <param name="pixelWidth">The width in device pixels.</param>
    /// <param name="pixelHeight">The height in device pixels.</param>
    /// <param name="isClientSize">Whether the size is the one of the client area.</param>
    /// <returns>Whether the window was resized.</returns>
    bool ResizeWindow(ulong identity, int pixelWidth, int pixelHeight, bool isClientSize);
}
