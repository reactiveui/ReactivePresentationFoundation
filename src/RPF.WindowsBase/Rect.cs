// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides rect behavior.</summary>
/// <param name = "X">The X value.</param>
/// <param name = "Y">The Y value.</param>
/// <param name = "Width">The Width value.</param>
/// <param name = "Height">The Height value.</param>
public readonly record struct Rect(double X, double Y, double Width, double Height)
{
    /// <summary>Initializes a new instance of the <see cref="Rect"/> class.</summary>
    /// <param name = "location">The location value.</param>
    /// <param name = "size">The size value.</param>
    public Rect(Point location, Size size)
        : this(location.X, location.Y, size.Width, size.Height)
    {
    }

    /// <summary>Gets the left.</summary>
    public double Left => X;

    /// <summary>Gets the top.</summary>
    public double Top => Y;

    /// <summary>Gets the right.</summary>
    public double Right => X + Width;

    /// <summary>Gets the bottom.</summary>
    public double Bottom => Y + Height;

    /// <summary>Performs the contains operation.</summary>
    /// <param name = "point">The point value.</param>
    /// <returns>The operation result.</returns>
    public bool Contains(Point point) => point.X >= X && point.Y >= Y && point.X < Right && point.Y < Bottom;
}
