// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Ink;

/// <summary>Describes a rectangular stylus tip.</summary>
public sealed class RectangleStylusShape : StylusShape
{
    /// <summary>Initializes a new instance of the <see cref="RectangleStylusShape"/> class with no rotation.</summary>
    /// <param name="width">The width of the rectangle.</param>
    /// <param name="height">The height of the rectangle.</param>
    public RectangleStylusShape(double width, double height)
        : this(width, height, 0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RectangleStylusShape"/> class.</summary>
    /// <param name="width">The width of the rectangle.</param>
    /// <param name="height">The height of the rectangle.</param>
    /// <param name="rotation">The rotation of the rectangle in degrees.</param>
    public RectangleStylusShape(double width, double height, double rotation)
        : base(StylusTip.Rectangle, width, height, rotation)
    {
    }
}
