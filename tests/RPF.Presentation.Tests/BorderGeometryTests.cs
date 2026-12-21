// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Pins the drawing of Border to dotnet/wpf v11.0.0 for corner radii and border thicknesses that differ per corner and per side.</summary>
public sealed class BorderGeometryTests
{
    /// <summary>The tolerance of the comparisons of computed values.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The width of the border.</summary>
    private const double BorderWidth = 100;

    /// <summary>The height of the border.</summary>
    private const double BorderHeight = 60;

    /// <summary>The thickness used on the thin sides.</summary>
    private const double Thin = 2;

    /// <summary>The thickness used on the thick sides.</summary>
    private const double Thick = 6;

    /// <summary>The thickness of the thin sides on both sides.</summary>
    private const double ThinExtent = 2 * Thin;

    /// <summary>The thickness of the thick sides on both sides.</summary>
    private const double ThickExtent = 2 * Thick;

    /// <summary>Half the thin thickness.</summary>
    private const double ThinHalf = Thin / 2;

    /// <summary>Half the thick thickness.</summary>
    private const double ThickHalf = Thick / 2;

    /// <summary>The number of commands of four sides and a background.</summary>
    private const int SideCommands = 5;

    /// <summary>The number of drawing commands for the stroke and background.</summary>
    private const int StrokeAndBackgroundCommands = 2;

    /// <summary>The width of the border after it is made wider.</summary>
    private const double WideWidth = BorderWidth * 2;

    /// <summary>A corner radius used in the tests.</summary>
    private const double Radius = 10;

    /// <summary>A second corner radius used in the tests.</summary>
    private const double SecondRadius = 20;

    /// <summary>A radius that is larger than the border.</summary>
    private const double HugeRadius = 500;

    /// <summary>The number of figures of the border ring: the outer and the inner outline.</summary>
    private const int RingFigures = 2;

    /// <summary>Equal corners and equal sides draw the inset stroke and the inner background separately, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UniformCornersAndSidesDrawInsetStrokeAndBackground()
    {
        var commands = Record(CreateBorder(new(Radius), new(Thin)));
        var command = (RectangleDrawCommand)commands[0];
        var background = (RectangleDrawCommand)commands[1];
        await Assert.That(commands.Count).IsEqualTo(StrokeAndBackgroundCommands);
        await Assert.That(command.RadiusX).IsEqualTo(Radius);
        await Assert.That(command.RadiusY).IsEqualTo(Radius);
        await Assert.That(command.Pen!.Thickness).IsEqualTo(Thin);
        await Assert.That(command.Rect).IsEqualTo(new(ThinHalf, ThinHalf, BorderWidth - Thin, BorderHeight - Thin));
        await Assert.That(command.Brush).IsNull();
        await Assert.That(background.Brush).IsEqualTo(Brushes.White);
        await Assert.That(background.Pen).IsNull();
        await Assert.That(background.Rect).IsEqualTo(new(Thin, Thin, BorderWidth - ThinExtent, BorderHeight - ThinExtent));
        await Assert.That(background.RadiusX).IsEqualTo(Radius - ThinHalf);
    }

    /// <summary>A square border also keeps the stroke and background inside their respective edges.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UniformSquareBorderDrawsInsideItsBounds()
    {
        var commands = Record(CreateBorder(new(0), new(Thin)));
        var stroke = (RectangleDrawCommand)commands[0];
        var background = (RectangleDrawCommand)commands[1];
        await Assert.That(commands.Count).IsEqualTo(StrokeAndBackgroundCommands);
        await Assert.That(stroke.Rect).IsEqualTo(new(ThinHalf, ThinHalf, BorderWidth - Thin, BorderHeight - Thin));
        await Assert.That(stroke.RadiusX).IsEqualTo(0);
        await Assert.That(background.Rect).IsEqualTo(new(Thin, Thin, BorderWidth - ThinExtent, BorderHeight - ThinExtent));
        await Assert.That(background.RadiusX).IsEqualTo(0);
    }

    /// <summary>The border thickness still deflates the background when the border brush is absent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingBrushDoesNotPaintOverBorderArea()
    {
        var border = CreateBorder(new(0), new(Thin));
        border.BorderBrush = null;
        var commands = Record(border);
        await Assert.That(commands.Count).IsEqualTo(1);
        var background = (RectangleDrawCommand)commands[0];
        await Assert.That(background.Brush).IsEqualTo(Brushes.White);
        await Assert.That(background.Pen).IsNull();
        await Assert.That(background.Rect).IsEqualTo(new(Thin, Thin, BorderWidth - ThinExtent, BorderHeight - ThinExtent));
    }

    /// <summary>The frozen stroke pen is reused across redraws and replaced when the thickness changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenUniformPenIsReusedOnlyForMatchingThickness()
    {
        var border = CreateBorder(new(0), new(Thin));
        var first = ((RectangleDrawCommand)Record(border)[0]).Pen;
        border.Background = Brushes.Red;
        var second = ((RectangleDrawCommand)Record(border)[0]).Pen;
        border.BorderThickness = new(Thick);
        var third = ((RectangleDrawCommand)Record(border)[0]).Pen;
        border.BorderBrush = Brushes.Blue;
        var fourth = ((RectangleDrawCommand)Record(border)[0]).Pen;

        await Assert.That(first!.IsFrozen).IsTrue();
        await Assert.That(second).IsSameReferenceAs(first);
        await Assert.That(third).IsNotSameReferenceAs(first);
        await Assert.That(third!.Thickness).IsEqualTo(Thick);
        await Assert.That(fourth).IsNotSameReferenceAs(third);
        await Assert.That(fourth!.Brush).IsSameReferenceAs(Brushes.Blue);
    }

    /// <summary>A border that switches back to its previous frozen brush, as a hovered control does, draws with the pen it drew with before.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ABorderSwitchingBackToItsPreviousBrushReusesItsPen()
    {
        var border = CreateBorder(new(0), new(Thin));
        var normal = border.BorderBrush;
        var first = ((RectangleDrawCommand)Record(border)[0]).Pen;
        border.BorderBrush = Brushes.Blue;
        var hovered = ((RectangleDrawCommand)Record(border)[0]).Pen;
        border.BorderBrush = normal;
        var back = ((RectangleDrawCommand)Record(border)[0]).Pen;
        border.BorderBrush = Brushes.Blue;
        var again = ((RectangleDrawCommand)Record(border)[0]).Pen;
        border.BorderThickness = new(Thick);
        var thicker = ((RectangleDrawCommand)Record(border)[0]).Pen;

        await Assert.That(hovered!.Brush).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(back).IsSameReferenceAs(first);
        await Assert.That(again).IsSameReferenceAs(hovered);
        await Assert.That(thicker).IsNotSameReferenceAs(again);
        await Assert.That(thicker!.Thickness).IsEqualTo(Thick);
        await Assert.That(thicker.Brush).IsSameReferenceAs(Brushes.Blue);
    }

    /// <summary>A mutable brush remains attached to an unfrozen pen and can change between redraws.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutableUniformBrushIsNotFrozenOrCached()
    {
        var brush = new SolidColorBrush(Colors.Black);
        var border = CreateBorder(new(0), new(Thin));
        border.BorderBrush = brush;
        var first = ((RectangleDrawCommand)Record(border)[0]).Pen;
        brush.Color = Colors.Blue;
        border.Background = Brushes.Red;
        var second = ((RectangleDrawCommand)Record(border)[0]).Pen;

        await Assert.That(brush.IsFrozen).IsFalse();
        await Assert.That(first!.IsFrozen).IsFalse();
        await Assert.That(second).IsNotSameReferenceAs(first);
        await Assert.That(second!.Brush).IsSameReferenceAs(brush);
        await Assert.That(brush.Color).IsEqualTo(Colors.Blue);
    }

    /// <summary>Different corners draw the ring and the background as two geometries, with the arcs of the corner radii.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DifferentCornersDrawBorderAndBackgroundGeometry()
    {
        var commands = Record(CreateBorder(new(Radius, SecondRadius, 0, 0), new(Thin)));
        await Assert.That(commands.Count).IsEqualTo(RingFigures);
        var ring = (GeometryDrawCommand)commands[0];
        var background = (GeometryDrawCommand)commands[1];
        await Assert.That(ring.Brush).IsEqualTo(Brushes.Black);
        await Assert.That(background.Brush).IsEqualTo(Brushes.White);
        var ringFigures = ((StreamGeometry)ring.Geometry).GetFlattenedPathGeometry().Figures;
        await Assert.That(ringFigures.Count).IsEqualTo(RingFigures);
        var backgroundBounds = background.Geometry.Bounds;
        await Assert.That(backgroundBounds.X).IsEqualTo(Thin).Within(Tolerance);
        await Assert.That(backgroundBounds.Y).IsEqualTo(Thin).Within(Tolerance);
        await Assert.That(backgroundBounds.Width).IsEqualTo(BorderWidth - ThinExtent).Within(Tolerance);
        await Assert.That(backgroundBounds.Height).IsEqualTo(BorderHeight - ThinExtent).Within(Tolerance);
    }

    /// <summary>The outer outline of the ring follows the outer radius, which is the corner radius plus half the thickness, and the inner one the corner radius minus half of it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RadiiOfTheOuterAndInnerEdgeUseHalfTheThickness()
    {
        var border = CreateBorder(new(SecondRadius, 0, 0, 0), new(Thick, Thin, Thick, Thin));
        var commands = Record(border);
        var ring = (GeometryDrawCommand)commands[0];
        var figure = ((StreamGeometry)ring.Geometry).GetFlattenedPathGeometry().Figures[0];
        var outerStart = figure.StartPoint;
        await Assert.That(outerStart.X).IsEqualTo(SecondRadius + ThickHalf).Within(Tolerance);
        var background = (GeometryDrawCommand)commands[1];
        var innerFigure = ((StreamGeometry)background.Geometry).GetFlattenedPathGeometry().Figures[0];
        await Assert.That(innerFigure.StartPoint.X).IsEqualTo(Thick + SecondRadius - ThickHalf).Within(Tolerance);
    }

    /// <summary>Different thicknesses with square corners and an opaque solid brush draw four lines and the background rectangle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DifferentThicknessWithSquareCornersDrawsLinesAndTheBackground()
    {
        var commands = Record(CreateBorder(default, new(Thin, Thick, Thin, Thick)));
        await Assert.That(commands.Count).IsEqualTo(SideCommands);
        var left = (GeometryDrawCommand)commands[0];
        await Assert.That(left.Pen!.Thickness).IsEqualTo(Thin);
        var line = (LineGeometry)left.Geometry;
        await Assert.That(line.StartPoint).IsEqualTo(new(ThinHalf, 0));
        await Assert.That(line.EndPoint).IsEqualTo(new(ThinHalf, BorderHeight));
        var top = (GeometryDrawCommand)commands[2];
        await Assert.That(top.Pen!.Thickness).IsEqualTo(Thick);
        var background = (RectangleDrawCommand)commands[4];
        await Assert.That(background.Rect).IsEqualTo(new(Thin, Thick, BorderWidth - ThinExtent, BorderHeight - ThickExtent));
    }

    /// <summary>Different thicknesses with a translucent or a non solid border brush use the geometry path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DifferentThicknessWithGradientBrushUsesGeometry()
    {
        var border = CreateBorder(default, new(Thin, Thick, Thin, Thick));
        border.BorderBrush = new LinearGradientBrush(Colors.Red, Colors.Blue, 0);
        var commands = Record(border);
        await Assert.That(commands.Count).IsEqualTo(RingFigures);
        await Assert.That(commands[0]).IsTypeOf<GeometryDrawCommand>();
        await Assert.That(commands[1]).IsTypeOf<GeometryDrawCommand>();
    }

    /// <summary>A gradient brush uses the geometry ring even when all the sides are equal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UniformThicknessWithGradientBrushUsesGeometry()
    {
        var border = CreateBorder(new(Radius), new(Thin));
        border.BorderBrush = new LinearGradientBrush(Colors.Red, Colors.Blue, 0);
        var commands = Record(border);
        await Assert.That(commands.Count).IsEqualTo(RingFigures);
        await Assert.That(commands[0]).IsTypeOf<GeometryDrawCommand>();
        await Assert.That(commands[1]).IsTypeOf<GeometryDrawCommand>();
    }

    /// <summary>Radii that are larger than the border are scaled so that adjacent arcs meet and nothing throws.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RadiiLargerThanTheBorderAreScaled()
    {
        var border = CreateBorder(new(HugeRadius, Radius, HugeRadius, Radius), new(Thin, Thick, Thin, Thick));
        var commands = Record(border);
        var ring = (GeometryDrawCommand)commands[0];
        var bounds = ring.Geometry.Bounds;
        await Assert.That(bounds.Width).IsLessThanOrEqualTo(BorderWidth + Tolerance);
        await Assert.That(bounds.Height).IsLessThanOrEqualTo(BorderHeight + Tolerance);
        await Assert.That(double.IsFinite(bounds.Width)).IsTrue();
    }

    /// <summary>Every combination of square, rounded and huge corners with equal and different thicknesses draws without throwing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoCombinationOfRadiiAndThicknessThrows()
    {
        double[] radii = [0, Radius, HugeRadius];
        double[] thicknesses = [0, Thin, Thick];
        var drawn = 0;
        foreach (var topLeft in radii)
        {
            foreach (var bottomRight in radii)
            {
                foreach (var left in thicknesses)
                {
                    foreach (var top in thicknesses)
                    {
                        var border = CreateBorder(new(topLeft, Radius, bottomRight, 0), new(left, top, Thin, Thick));
                        drawn += Record(border).Count > 0 ? 1 : 0;
                    }
                }
            }
        }

        await Assert.That(drawn).IsGreaterThan(0);
    }

    /// <summary>A corner radius with negative or not finite values is rejected as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidCornerRadiusIsRejected()
    {
        var border = new Border();
        await Assert.That(() => border.CornerRadius = new(-1)).Throws<ArgumentException>();
        await Assert.That(() => border.CornerRadius = new(double.NaN)).Throws<ArgumentException>();
    }

    /// <summary>The geometry follows a change of the corner radius or of the size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeometryCacheFollowsPropertiesAndSize()
    {
        var border = CreateBorder(new(Radius, SecondRadius, 0, 0), new(Thin));
        var first = ((GeometryDrawCommand)Record(border)[1]).Geometry.Bounds;
        border.Width = WideWidth;
        border.Measure(new(WideWidth, BorderHeight));
        border.Arrange(new(0, 0, WideWidth, BorderHeight));
        var wider = ((GeometryDrawCommand)Record(border)[1]).Geometry.Bounds;
        await Assert.That(wider.Width).IsEqualTo(first.Width + BorderWidth).Within(Tolerance);

        border.CornerRadius = new(Radius);
        var commands = Record(border);
        await Assert.That(commands[0]).IsTypeOf<RectangleDrawCommand>();
    }

    /// <summary>Creates a border of the test size.</summary>
    /// <param name="radius">The corner radius.</param>
    /// <param name="thickness">The border thickness.</param>
    /// <returns>The arranged border.</returns>
    private static Border CreateBorder(CornerRadius radius, Thickness thickness)
    {
        var border = new Border
        {
            Width = BorderWidth,
            Height = BorderHeight,
            CornerRadius = radius,
            BorderThickness = thickness,
            BorderBrush = Brushes.Black,
            Background = Brushes.White,
        };
        border.Measure(new(BorderWidth, BorderHeight));
        border.Arrange(new(0, 0, BorderWidth, BorderHeight));
        return border;
    }

    /// <summary>Records the drawing of an element.</summary>
    /// <param name="border">The border.</param>
    /// <returns>The drawing commands.</returns>
    private static IReadOnlyList<DrawCommand> Record(Border border)
    {
        using var drawing = new DrawingRecorder();
        border.RenderDrawing(drawing);
        return [.. drawing.Commands];
    }
}
