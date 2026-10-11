// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wayland;

/// <summary>A display the compositor drives, in logical units.</summary>
/// <param name="X">The left edge in the global compositor space.</param>
/// <param name="Y">The top edge in the global compositor space.</param>
/// <param name="Width">The width in logical units: the pixels of the current mode over the scale of the output.</param>
/// <param name="Height">The height in logical units.</param>
internal readonly record struct WaylandScreen(int X, int Y, int Width, int Height);
