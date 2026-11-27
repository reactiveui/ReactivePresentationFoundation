// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Holds the properties of a window that decide how its native window looks: border, resize behaviour, taskbar button and transparency.</summary>
/// <param name="Style">The border style.</param>
/// <param name="ResizeMode">How the user can resize the window.</param>
/// <param name="ShowInTaskbar">Whether the window has a taskbar button.</param>
/// <param name="AllowsTransparency">Whether the surface of the window has per-pixel alpha, which is fixed when the native window is created.</param>
/// <param name="Frame">The values of the <c>WindowChrome</c> of the window; null is the standard frame.</param>
internal readonly record struct NativeWindowChrome(WindowStyle Style, ResizeMode ResizeMode, bool ShowInTaskbar, bool AllowsTransparency, NativeWindowFrame? Frame = null);
