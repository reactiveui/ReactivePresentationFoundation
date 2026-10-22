// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Provides retained drawing operations.</summary>
public abstract partial class DrawingContext
{
    /// <summary>Draws a line.</summary>
    /// <param name="pen">The pen value.</param>
    /// <param name="point0">The point0 value.</param>
    /// <param name="point1">The point1 value.</param>
    public abstract void DrawLine(Pen pen, Point point0, Point point1);

    /// <summary>Draws an animated line.</summary>
    /// <param name="pen">The pen value.</param>
    /// <param name="point0">The point0 value.</param>
    /// <param name="point0Animations">The point0Animations value.</param>
    /// <param name="point1">The point1 value.</param>
    /// <param name="point1Animations">The point1Animations value.</param>
    public abstract void DrawLine(Pen pen, Point point0, AnimationClock point0Animations, Point point1, AnimationClock point1Animations);

    /// <summary>Draws an ellipse.</summary>
    /// <param name="brush">The brush value.</param>
    /// <param name="pen">The pen value.</param>
    /// <param name="center">The center value.</param>
    /// <param name="radiusX">The radiusX value.</param>
    /// <param name="radiusY">The radiusY value.</param>
    public abstract void DrawEllipse(Brush brush, Pen pen, Point center, double radiusX, double radiusY);

    /// <summary>Draws an animated ellipse.</summary>
    /// <param name="brush">The brush value.</param>
    /// <param name="pen">The pen value.</param>
    /// <param name="center">The center value.</param>
    /// <param name="centerAnimations">The centerAnimations value.</param>
    /// <param name="radiusX">The radiusX value.</param>
    /// <param name="radiusXAnimations">The radiusXAnimations value.</param>
    /// <param name="radiusY">The radiusY value.</param>
    /// <param name="radiusYAnimations">The radiusYAnimations value.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1472", Justification = "WPF declares this eight-parameter animation overload.")]
    public abstract void DrawEllipse(
        Brush brush,
        Pen pen,
        Point center,
        AnimationClock centerAnimations,
        double radiusX,
        AnimationClock radiusXAnimations,
        double radiusY,
        AnimationClock radiusYAnimations);
}
