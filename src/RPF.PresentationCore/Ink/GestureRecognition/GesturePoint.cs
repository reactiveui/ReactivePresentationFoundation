// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Ink.GestureRecognition;

/// <summary>A position in the plane of the ink, in device independent units with the vertical axis pointing down.</summary>
internal readonly record struct GesturePoint
{
    /// <summary>Initializes a new instance of the <see cref="GesturePoint"/> struct.</summary>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    internal GesturePoint(double x, double y)
    {
        X = x;
        Y = y;
    }

    /// <summary>Gets the horizontal position.</summary>
    internal double X { get; }

    /// <summary>Gets the vertical position.</summary>
    internal double Y { get; }
}
