// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland;

/// <summary>One touch event of a frame of the touch screen.</summary>
/// <param name="Kind">The pointer kind of the host packet that the sample becomes.</param>
/// <param name="Id">The contact id of the compositor.</param>
/// <param name="Surface">The id of the surface the contact started on.</param>
/// <param name="X">The x position in surface units.</param>
/// <param name="Y">The y position in surface units.</param>
/// <param name="Width">The width of the contact area in surface units, or 0 when the compositor reports no shape.</param>
/// <param name="Height">The height of the contact area in surface units, or 0 when the compositor reports no shape.</param>
internal readonly record struct WaylandTouchSample(uint Kind, int Id, uint Surface, double X, double Y, float Width, float Height);
