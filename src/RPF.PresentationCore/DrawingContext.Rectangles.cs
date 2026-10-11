// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Provides animated rectangle drawing operations.</summary>
public abstract partial class DrawingContext
{
    /// <summary>Draws a rectangle with an optional rectangle clock.</summary>
    /// <param name="brush">The optional fill.</param>
    /// <param name="pen">The optional stroke.</param>
    /// <param name="rectangle">The base rectangle.</param>
    /// <param name="rectangleAnimations">The optional rectangle clock.</param>
    public abstract void DrawRectangle(Brush brush, Pen pen, Rect rectangle, AnimationClock rectangleAnimations);

    /// <summary>Draws a rounded rectangle with independent rectangle and radius clocks.</summary>
    /// <param name="brush">The optional fill.</param>
    /// <param name="pen">The optional stroke.</param>
    /// <param name="rectangle">The base rectangle.</param>
    /// <param name="rectangleAnimations">The optional rectangle clock.</param>
    /// <param name="radiusX">The base horizontal corner radius.</param>
    /// <param name="radiusXAnimations">The optional horizontal radius clock.</param>
    /// <param name="radiusY">The base vertical corner radius.</param>
    /// <param name="radiusYAnimations">The optional vertical radius clock.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1472", Justification = "WPF declares this eight-parameter animation overload.")]
    public abstract void DrawRoundedRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle,
        AnimationClock rectangleAnimations,
        double radiusX,
        AnimationClock radiusXAnimations,
        double radiusY,
        AnimationClock radiusYAnimations);
}
