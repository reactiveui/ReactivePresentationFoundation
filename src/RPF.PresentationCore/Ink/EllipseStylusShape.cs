// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Ink;

/// <summary>Describes an elliptical stylus tip.</summary>
public sealed class EllipseStylusShape : StylusShape
{
    /// <summary>Initializes a new instance of the <see cref="EllipseStylusShape"/> class with no rotation.</summary>
    /// <param name="width">The width of the ellipse.</param>
    /// <param name="height">The height of the ellipse.</param>
    public EllipseStylusShape(double width, double height)
        : this(width, height, 0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EllipseStylusShape"/> class.</summary>
    /// <param name="width">The width of the ellipse.</param>
    /// <param name="height">The height of the ellipse.</param>
    /// <param name="rotation">The rotation of the ellipse in degrees.</param>
    public EllipseStylusShape(double width, double height, double rotation)
        : base(StylusTip.Ellipse, width, height, rotation)
    {
    }
}
