// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>
/// Pins the layout rounding of Border to dotnet/wpf v11.0.0 Border.cs: MeasureOverride and ArrangeOverride round the border thickness
/// with UIElement.RoundLayoutValue, and OnRender rounds the thickness of the pen.
/// </summary>
public sealed class LayoutRoundingBorderTests
{
    /// <summary>The tolerance of the expected values, which are computed by dividing a rounded pixel count by the DPI scale.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The border thickness of the border.</summary>
    private const double Thickness = 1.3;

    /// <summary>The width of the child.</summary>
    private const double ChildWidth = 10.4;

    /// <summary>The height of the child.</summary>
    private const double ChildHeight = 20.6;

    /// <summary>The scale of a 96 DPI screen.</summary>
    private const double Scale100 = 1.0;

    /// <summary>The scale of a 120 DPI screen.</summary>
    private const double Scale125 = 1.25;

    /// <summary>The border thickness at scale 1: 1.3 rounds to 1.</summary>
    private const double Thickness100 = 1;

    /// <summary>The border thickness at scale 1.25: 1.625 pixels round to 2 pixels.</summary>
    private const double Thickness125 = 1.6;

    /// <summary>The width of the child at scale 1: 10.4 rounds to 10.</summary>
    private const double Width100 = 10;

    /// <summary>The height of the child at scale 1: 20.6 rounds to 21.</summary>
    private const double Height100 = 21;

    /// <summary>The height of the child at scale 1.25: 25.75 pixels round to 26 pixels.</summary>
    private const double Height125 = 20.8;

    /// <summary>The number of sides that carry the border thickness in one direction.</summary>
    private const int Sides = 2;

    /// <summary>With layout rounding at scale 1 the border thickness is whole pixels (Border.MeasureOverride, ArrangeOverride).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThicknessIsRoundedAtScaleOne()
    {
        var (border, child) = CreateBorder(true, Scale100);
        Layout(border);

        await Assert.That(border.DesiredSize.Width).IsEqualTo(Width100 + (Sides * Thickness100)).Within(Tolerance);
        await Assert.That(border.DesiredSize.Height).IsEqualTo(Height100 + (Sides * Thickness100)).Within(Tolerance);
        await Assert.That(VisualTreeHelper.GetOffset(child).X).IsEqualTo(Thickness100).Within(Tolerance);
        await Assert.That(VisualTreeHelper.GetOffset(child).Y).IsEqualTo(Thickness100).Within(Tolerance);
    }

    /// <summary>With layout rounding at scale 1.25 the border thickness is a multiple of 0.8 (Border.MeasureOverride, ArrangeOverride).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThicknessIsRoundedAtScale125()
    {
        var (border, child) = CreateBorder(true, Scale125);
        Layout(border);

        await Assert.That(border.DesiredSize.Width).IsEqualTo(ChildWidth + (Sides * Thickness125)).Within(Tolerance);
        await Assert.That(border.DesiredSize.Height).IsEqualTo(Height125 + (Sides * Thickness125)).Within(Tolerance);
        await Assert.That(VisualTreeHelper.GetOffset(child).X).IsEqualTo(Thickness125).Within(Tolerance);
        await Assert.That(VisualTreeHelper.GetOffset(child).Y).IsEqualTo(Thickness125).Within(Tolerance);
    }

    /// <summary>Without layout rounding the border thickness stays fractional.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThicknessIsNotRoundedWithoutTheProperty()
    {
        var (border, child) = CreateBorder(false, Scale125);
        Layout(border);

        await Assert.That(border.DesiredSize.Width).IsEqualTo(ChildWidth + (Sides * Thickness)).Within(Tolerance);
        await Assert.That(border.DesiredSize.Height).IsEqualTo(ChildHeight + (Sides * Thickness)).Within(Tolerance);
        await Assert.That(VisualTreeHelper.GetOffset(child).X).IsEqualTo(Thickness).Within(Tolerance);
    }

    /// <summary>The pen of the border is as thick as the rounded border thickness (Border.OnRender, pen.Thickness).</summary>
    /// <param name="rounding">Whether layout rounding is on.</param>
    /// <param name="scale">The DPI scale.</param>
    /// <param name="expected">The expected thickness of the pen.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, Scale100, Thickness100)]
    [Arguments(true, Scale125, Thickness125)]
    [Arguments(false, Scale125, Thickness)]
    public async Task PenThicknessIsRounded(bool rounding, double scale, double expected)
    {
        var (border, _) = CreateBorder(rounding, scale);
        border.BorderBrush = Brushes.Black;
        Layout(border);
        using var drawing = new DrawingRecorder();
        border.RenderDrawing(drawing);

        var command = (RectangleDrawCommand)drawing.Commands[0];
        await Assert.That(command.Pen!.Thickness).IsEqualTo(expected).Within(Tolerance);
    }

    /// <summary>WPF uses the original thickness for the inner corner radius even when layout rounds the inner bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoundedBackgroundUsesOriginalThicknessForItsRadius()
    {
        const double Radius = 5;
        const double Half = 0.5;
        var (border, _) = CreateBorder(true, Scale100);
        border.CornerRadius = new(Radius);
        border.BorderBrush = Brushes.Black;
        border.Background = Brushes.White;
        Layout(border);
        using var drawing = new DrawingRecorder();
        border.RenderDrawing(drawing);

        var background = (RectangleDrawCommand)drawing.Commands[1];
        await Assert.That(background.RadiusX).IsEqualTo(Radius - (Thickness * Half)).Within(Tolerance);
        await Assert.That(background.Rect.X).IsEqualTo(Thickness100).Within(Tolerance);
    }

    /// <summary>Different original side thicknesses use side strokes even if layout rounds them to the same value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoundedEqualSidesRetainTheOriginalStrokePath()
    {
        const double Horizontal = 1.1;
        const double Vertical = 1.2;
        const int StrokeCount = 4;
        var border = new Border { BorderThickness = new(Horizontal, Vertical, Horizontal, Vertical), BorderBrush = Brushes.Black, UseLayoutRounding = true };
        VisualTreeHelper.SetRootDpi(border, new(Scale100, Scale100));
        border.Measure(new(ChildWidth, ChildHeight));
        border.Arrange(new(0, 0, ChildWidth, ChildHeight));
        using var drawing = new DrawingRecorder();
        border.RenderDrawing(drawing);

        await Assert.That(drawing.Commands.Count).IsEqualTo(StrokeCount);
        var line = (GeometryDrawCommand)drawing.Commands[0];
        await Assert.That(line.Geometry).IsTypeOf<LineGeometry>();
    }

    /// <summary>Builds a border around a fractional child.</summary>
    /// <param name="rounding">Whether the border turns layout rounding on.</param>
    /// <param name="scale">The DPI scale of the root.</param>
    /// <returns>The border and its child.</returns>
    private static (Border Border, FrameworkElement Child) CreateBorder(bool rounding, double scale)
    {
        var child = new FrameworkElement { Width = ChildWidth, Height = ChildHeight };
        var border = new Border { BorderThickness = new(Thickness), UseLayoutRounding = rounding, Child = child };
        VisualTreeHelper.SetRootDpi(border, new(scale, scale));
        return (border, child);
    }

    /// <summary>Measures an element with unbounded space and arranges it at the origin.</summary>
    /// <param name="root">The root element.</param>
    private static void Layout(FrameworkElement root)
    {
        root.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        root.Arrange(new(root.DesiredSize));
    }
}
