// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Optional native support for the backdrop behind a top-level window and for the dark mode of its title bar.</summary>
internal interface INativeWindowBackdropBackend
{
    /// <summary>Tells whether the system can draw a backdrop.</summary>
    /// <param name="kind">The backdrop.</param>
    /// <returns>Whether it is supported; <see cref="WindowBackdropKind.None"/> always is.</returns>
    bool IsBackdropSupported(WindowBackdropKind kind);

    /// <summary>Draws a backdrop behind a window, or removes it.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="kind">The backdrop; <see cref="WindowBackdropKind.None"/> removes it.</param>
    /// <returns>Whether the system accepted the backdrop.</returns>
    bool SetBackdrop(ulong handle, WindowBackdropKind kind);

    /// <summary>Switches the title bar of a window to the dark mode, or back.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="useDarkMode">Whether to use the dark mode.</param>
    /// <returns>Whether the system accepted the mode.</returns>
    bool SetImmersiveDarkMode(ulong handle, bool useDarkMode);

    /// <summary>Tells whether what is behind a window shows through the pixels of its frames that are transparent: a backdrop, extended glass or per-pixel alpha.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <returns>Whether the window presents its frames with alpha.</returns>
    bool ShowsBehind(ulong handle);
}
