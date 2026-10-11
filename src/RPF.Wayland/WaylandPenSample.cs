// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland;

/// <summary>One pen event of a frame of a tablet tool.</summary>
/// <param name="Kind">The pointer kind of the host packet that the sample becomes.</param>
/// <param name="X">The x position in surface units.</param>
/// <param name="Y">The y position in surface units.</param>
/// <param name="Pressure">The pressure from 0 to 1.</param>
/// <param name="TiltX">The tilt along x in degrees.</param>
/// <param name="TiltY">The tilt along y in degrees.</param>
/// <param name="Flags">The pen flags of the host packet: inverted and barrel button.</param>
internal readonly record struct WaylandPenSample(uint Kind, double X, double Y, float Pressure, float TiltX, float TiltY, uint Flags);
