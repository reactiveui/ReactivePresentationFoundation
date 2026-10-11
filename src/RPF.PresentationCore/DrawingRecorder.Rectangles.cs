// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.Presentation;

#nullable disable annotations

/// <summary>Records animated rectangles as live retained geometry.</summary>
public partial class DrawingRecorder
{
    /// <summary>Draws a rectangle with an optional rectangle clock.</summary>
    /// <param name="brush">The optional fill.</param>
    /// <param name="pen">The optional stroke.</param>
    /// <param name="rectangle">The base rectangle.</param>
    /// <param name="rectangleAnimations">The optional rectangle clock.</param>
    public override void DrawRectangle(Brush brush, Pen pen, Rect rectangle, AnimationClock rectangleAnimations) =>
        DrawRoundedRectangle(brush, pen, rectangle, rectangleAnimations, 0, null, 0, null);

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
    public override void DrawRoundedRectangle(
        Brush brush,
        Pen pen,
        Rect rectangle,
        AnimationClock rectangleAnimations,
        double radiusX,
        AnimationClock radiusXAnimations,
        double radiusY,
        AnimationClock radiusYAnimations)
    {
        VerifyApiNonstructuralChange();
        if (brush is null && pen is null)
        {
            return;
        }

        if (rectangleAnimations is null && radiusXAnimations is null && radiusYAnimations is null)
        {
            DrawRoundedRectangle(brush, pen, rectangle, radiusX, radiusY);
            return;
        }

        RectangleGeometry geometry = new(rectangle, radiusX, radiusY);
        ApplyPrimitiveClock(geometry, RectangleGeometry.RectProperty, rectangleAnimations);
        ApplyPrimitiveClock(geometry, RectangleGeometry.RadiusXProperty, radiusXAnimations);
        ApplyPrimitiveClock(geometry, RectangleGeometry.RadiusYProperty, radiusYAnimations);
        _commands.Add(new GeometryDrawCommand(brush, pen, geometry)
        {
            IsGeneratedPrimitive = true,
            PrimitiveClocks =
            [
                (RectangleGeometry.RectProperty, rectangleAnimations),
                (RectangleGeometry.RadiusXProperty, radiusXAnimations),
                (RectangleGeometry.RadiusYProperty, radiusYAnimations),
            ],
        });
    }
}
