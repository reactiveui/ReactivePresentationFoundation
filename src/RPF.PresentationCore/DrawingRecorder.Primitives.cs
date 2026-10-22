// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.Presentation;

#nullable disable annotations

/// <summary>Records line and ellipse drawing primitives as live geometry.</summary>
public partial class DrawingRecorder
{
    /// <summary>Draws a line using the supplied stroke.</summary>
    /// <param name="pen">The stroke, or null to draw nothing.</param>
    /// <param name="point0">The start point.</param>
    /// <param name="point1">The end point.</param>
    public override void DrawLine(Pen pen, Point point0, Point point1) => DrawLine(pen, point0, null, point1, null);

    /// <summary>Draws a line with independently animated endpoints.</summary>
    /// <param name="pen">The stroke, or null to draw nothing.</param>
    /// <param name="point0">The base start point.</param>
    /// <param name="point0Animations">The optional start point clock.</param>
    /// <param name="point1">The base end point.</param>
    /// <param name="point1Animations">The optional end point clock.</param>
    public override void DrawLine(Pen pen, Point point0, AnimationClock point0Animations, Point point1, AnimationClock point1Animations)
    {
        VerifyApiNonstructuralChange();
        if (pen is null)
        {
            return;
        }

        LineGeometry geometry = new(point0, point1);
        ApplyPrimitiveClock(geometry, LineGeometry.StartPointProperty, point0Animations);
        ApplyPrimitiveClock(geometry, LineGeometry.EndPointProperty, point1Animations);
        if (point0Animations is null && point1Animations is null)
        {
            geometry.Freeze();
        }

        _commands.Add(new GeometryDrawCommand(null, pen, geometry)
        {
            IsGeneratedPrimitive = true,
            PrimitiveClocks = point0Animations is null && point1Animations is null
                ? null
                : [(LineGeometry.StartPointProperty, point0Animations), (LineGeometry.EndPointProperty, point1Animations)],
        });
    }

    /// <summary>Draws an ellipse using the absolute values of its radii.</summary>
    /// <param name="brush">The optional fill.</param>
    /// <param name="pen">The optional stroke.</param>
    /// <param name="center">The center point.</param>
    /// <param name="radiusX">The horizontal radius.</param>
    /// <param name="radiusY">The vertical radius.</param>
    public override void DrawEllipse(Brush brush, Pen pen, Point center, double radiusX, double radiusY) =>
        DrawEllipse(brush, pen, center, null, radiusX, null, radiusY, null);

    /// <summary>Draws an ellipse with independently animated center and radii.</summary>
    /// <param name="brush">The optional fill.</param>
    /// <param name="pen">The optional stroke.</param>
    /// <param name="center">The base center point.</param>
    /// <param name="centerAnimations">The optional center point clock.</param>
    /// <param name="radiusX">The base horizontal radius; its absolute value is drawn.</param>
    /// <param name="radiusXAnimations">The optional horizontal radius clock.</param>
    /// <param name="radiusY">The base vertical radius; its absolute value is drawn.</param>
    /// <param name="radiusYAnimations">The optional vertical radius clock.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1472", Justification = "WPF declares this eight-parameter animation overload.")]
    public override void DrawEllipse(
        Brush brush,
        Pen pen,
        Point center,
        AnimationClock centerAnimations,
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

        EllipseGeometry geometry = new(center, radiusX, radiusY);
        ApplyPrimitiveClock(geometry, EllipseGeometry.CenterProperty, centerAnimations);
        ApplyPrimitiveClock(geometry, EllipseGeometry.RadiusXProperty, radiusXAnimations);
        ApplyPrimitiveClock(geometry, EllipseGeometry.RadiusYProperty, radiusYAnimations);
        if (centerAnimations is null && radiusXAnimations is null && radiusYAnimations is null)
        {
            geometry.Freeze();
        }

        _commands.Add(new GeometryDrawCommand(brush, pen, geometry)
        {
            IsGeneratedPrimitive = true,
            PrimitiveClocks = centerAnimations is null && radiusXAnimations is null && radiusYAnimations is null
                ? null
                : [(EllipseGeometry.CenterProperty, centerAnimations), (EllipseGeometry.RadiusXProperty, radiusXAnimations), (EllipseGeometry.RadiusYProperty, radiusYAnimations)],
        });
    }

    /// <summary>Attaches actual clocks without allocating animation state for ordinary primitives.</summary>
    /// <param name="geometry">The newly recorded geometry.</param>
    /// <param name="property">The animated property.</param>
    /// <param name="clock">The optional clock.</param>
    private static void ApplyPrimitiveClock(Geometry geometry, DependencyProperty property, AnimationClock clock)
    {
        if (clock is null)
        {
            return;
        }

        geometry.ApplyAnimationClock(property, clock);
    }
}
