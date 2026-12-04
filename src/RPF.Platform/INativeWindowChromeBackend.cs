// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Optional native support for the border style, resize behaviour, taskbar button and transparency of a top-level window.</summary>
internal interface INativeWindowChromeBackend
{
    /// <summary>Gets the thickness of the sizing border the window keeps on the edges of <c>NonClientFrameEdges</c>, in device-independent units, so that the template moves over it.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <returns>The thickness; empty when the backend keeps no border.</returns>
    Thickness GetNonClientFrameBorder(ulong handle) => default;

    /// <summary>Creates a top-level window with its chrome.</summary>
    /// <param name="title">The UTF-8 title.</param>
    /// <param name="width">The client width in logical units.</param>
    /// <param name="height">The client height in logical units.</param>
    /// <param name="chrome">The chrome of the window.</param>
    /// <param name="hidden">Whether the window stays hidden until <see cref="INativeWindowShowBackend.ShowPrepared"/>. A backend that cannot hide a window ignores this.</param>
    /// <returns>The window identity, or zero on failure.</returns>
    ulong CreateWindow(ReadOnlySpan<byte> title, uint width, uint height, in NativeWindowChrome chrome, bool hidden);

    /// <summary>Changes the chrome of an existing window. The transparency of the window cannot change.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="chrome">The new chrome.</param>
    void SetChrome(ulong handle, in NativeWindowChrome chrome);
}
