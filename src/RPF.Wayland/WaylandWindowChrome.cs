// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wayland;

/// <summary>Holds what a window asks of the compositor besides its content: decorations, a fixed size and per-pixel alpha.</summary>
/// <param name="Decorated">Whether the compositor should draw a title bar and border.</param>
/// <param name="FixedSize">Whether the user cannot resize the window.</param>
/// <param name="Transparent">Whether the frames have per-pixel alpha.</param>
internal readonly record struct WaylandWindowChrome(bool Decorated, bool FixedSize, bool Transparent);
