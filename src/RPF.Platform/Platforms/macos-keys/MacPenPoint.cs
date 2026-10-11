// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>The state of a pen that a mouse event with tablet data reports.</summary>
/// <param name="X">The x position in client pixels.</param>
/// <param name="Y">The y position in client pixels.</param>
/// <param name="Pressure">The pressure from 0 to 1.</param>
/// <param name="TiltX">The tilt along x in degrees.</param>
/// <param name="TiltY">The tilt along y in degrees.</param>
/// <param name="ButtonMask">The <c>NSEventButtonMask</c> bits of the pen buttons.</param>
internal readonly record struct MacPenPoint(float X, float Y, float Pressure, float TiltX, float TiltY, ulong ButtonMask);
