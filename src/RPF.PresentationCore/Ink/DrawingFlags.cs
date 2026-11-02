// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Ink;

/// <summary>Holds the drawing flags that accompany a stroke's attributes.</summary>
[Flags]
internal enum DrawingFlags
{
    /// <summary>Draws the stroke as a polyline.</summary>
    Polyline = 0,

    /// <summary>Fits the stroke to a curve.</summary>
    FitToCurve = 1,

    /// <summary>Draws the stroke with subtractive transparency.</summary>
    SubtractiveTransparency = 2,

    /// <summary>Ignores stylus pressure.</summary>
    IgnorePressure = 4,

    /// <summary>Draws the stroke anti-aliased.</summary>
    AntiAliased = 16,

    /// <summary>Ignores stylus rotation.</summary>
    IgnoreRotation = 32,

    /// <summary>Ignores stylus angle.</summary>
    IgnoreAngle = 64,
}
