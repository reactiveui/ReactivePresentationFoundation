// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias aero;

using System.Windows.Controls;
using BulletChrome = aero::Microsoft.Windows.Themes.BulletChrome;

namespace RPF.Themes.Tests;

/// <summary>Tests the Aero bullet chrome.</summary>
public sealed class AeroBulletChromeTests
{
    /// <summary>The size of a square bullet.</summary>
    private const double SquareSize = 13;

    /// <summary>The size of a round bullet.</summary>
    private const double RoundSize = 12;

    /// <summary>An arranged size smaller than the bullet.</summary>
    private const double TooSmall = 4;

    /// <summary>The opacity of the check mark preview of a pressed bullet.</summary>
    private const double PreviewOpacity = 0.7;

    /// <summary>The tolerance used when comparing opacities.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The number of outlines of a resting bullet: inner border and border.</summary>
    private const int RestStrokes = 2;

    /// <summary>The number of outlines of a resting checked or indeterminate square bullet, which adds the glyph outline.</summary>
    private const int GlyphStrokes = 3;

    /// <summary>The fill color of the check mark.</summary>
    private static readonly Color CheckMarkColor = Color.FromRgb(0x31, 0x34, 0x7C);

    /// <summary>The fill color of the check mark of a disabled bullet.</summary>
    private static readonly Color DisabledCheckMarkColor = Color.FromRgb(0xAE, 0xB7, 0xCF);

    /// <summary>The background overlay color under the pointer.</summary>
    private static readonly Color HoverBackground = Color.FromRgb(0xDE, 0xF9, 0xFA);

    /// <summary>The border color under the pointer.</summary>
    private static readonly Color HoverBorder = Color.FromRgb(0x3C, 0x7F, 0xB1);

    /// <summary>The border color while pressed.</summary>
    private static readonly Color PressedBorder = Color.FromRgb(0x2C, 0x62, 0x8B);

    /// <summary>The border color while disabled.</summary>
    private static readonly Color DisabledBorder = Color.FromRgb(0xAD, 0xB2, 0xB5);

    /// <summary>The background overlay color while disabled.</summary>
    private static readonly Color DisabledBackground = Color.FromRgb(0xF4, 0xF4, 0xF4);

    /// <summary>The outline color of the radio glyph.</summary>
    private static readonly Color RadioGlyphOutline = Color.FromRgb(0x19, 0x3B, 0x55);

    /// <summary>The outline color of the radio glyph of a disabled bullet.</summary>
    private static readonly Color DisabledRadioGlyphOutline = Color.FromRgb(0xA2, 0xAE, 0xB9);

    /// <summary>The bounds of the border line of a square bullet.</summary>
    private static readonly Rect SquareBorderBounds = new(0.5, 0.5, 12, 12);

    /// <summary>The bounds of the highlight of an indeterminate square bullet.</summary>
    private static readonly Rect HighlightBounds = new(3.5, 3.5, 6, 6);

    /// <summary>Verifies the property defaults and that the brushes share the control properties.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultsMatchWpf()
    {
        var chrome = new BulletChrome();

        await Assert.That(chrome.Background).IsNull();
        await Assert.That(chrome.BorderBrush).IsNull();
        await Assert.That(chrome.IsChecked).IsFalse();
        await Assert.That(chrome.IsRound).IsFalse();
        await Assert.That(chrome.RenderMouseOver).IsFalse();
        await Assert.That(chrome.RenderPressed).IsFalse();
        await Assert.That(BulletChrome.BackgroundProperty).IsSameReferenceAs(Control.BackgroundProperty);
        await Assert.That(BulletChrome.BorderBrushProperty).IsSameReferenceAs(Border.BorderBrushProperty);
    }

    /// <summary>Verifies the bullet asks for the fixed Aero sizes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MeasureReturnsTheFixedBulletSize()
    {
        var square = new BulletChrome();
        square.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var round = new BulletChrome { IsRound = true };
        round.Measure(new(double.PositiveInfinity, double.PositiveInfinity));

        await Assert.That(square.DesiredSize).IsEqualTo(new(SquareSize, SquareSize));
        await Assert.That(round.DesiredSize).IsEqualTo(new(RoundSize, RoundSize));
    }

    /// <summary>Verifies the check mark follows the checked state and is previewed while an unchecked bullet is pressed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CheckMarkFollowsCheckedAndPressedStates()
    {
        var rest = Shapes(Render(Square(false), SquareSize));
        var selected = Shapes(Render(Square(true), SquareSize));
        var preview = Shapes(Render(Pressed(Square(false)), SquareSize));
        var disabled = Shapes(Render(Disabled(Square(true)), SquareSize));

        await Assert.That(StrokeCount(rest)).IsEqualTo(RestStrokes);
        await Assert.That(StrokedBounds(rest, Colors.Gray)).IsEqualTo(SquareBorderBounds);
        await Assert.That(FillOpacity(rest, CheckMarkColor)).IsNull();
        await Assert.That(StrokeCount(selected)).IsEqualTo(GlyphStrokes);
        await Assert.That(FillOpacity(selected, CheckMarkColor)).IsEqualTo(1);
        await Assert.That(Math.Abs(FillOpacity(preview, CheckMarkColor)!.Value - PreviewOpacity)).IsLessThan(Tolerance);
        await Assert.That(FillOpacity(disabled, DisabledCheckMarkColor)).IsEqualTo(1);
        await Assert.That(FillOpacity(disabled, CheckMarkColor)).IsNull();
    }

    /// <summary>Verifies each state draws the overlays WPF uses for it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StatesDrawTheirOverlays()
    {
        var rest = Shapes(Render(Square(false), SquareSize));
        var hover = Shapes(Render(Hovered(Square(false)), SquareSize));
        var pressed = Shapes(Render(Pressed(Hovered(Square(false))), SquareSize));
        var disabled = Shapes(Render(Disabled(Square(false)), SquareSize));

        await Assert.That(StrokedBounds(rest, HoverBorder)).IsNull();
        await Assert.That(FillOpacity(rest, HoverBackground)).IsNull();
        await Assert.That(StrokedBounds(hover, HoverBorder)).IsEqualTo(SquareBorderBounds);
        await Assert.That(FillOpacity(hover, HoverBackground)).IsEqualTo(1);
        await Assert.That(StrokedBounds(pressed, PressedBorder)).IsEqualTo(SquareBorderBounds);
        await Assert.That(StrokedBounds(pressed, HoverBorder)).IsNull();
        await Assert.That(StrokedBounds(disabled, DisabledBorder)).IsEqualTo(SquareBorderBounds);
        await Assert.That(FillOpacity(disabled, DisabledBackground)).IsEqualTo(1);
        await Assert.That(GradientFillCount<LinearGradientBrush>(rest)).IsEqualTo(1);
        await Assert.That(GradientFillCount<LinearGradientBrush>(disabled)).IsEqualTo(0);
    }

    /// <summary>Verifies the indeterminate state draws its highlight instead of a check mark, also while disabled.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task IndeterminateDrawsHighlight()
    {
        var indeterminate = Shapes(Render(Square(null), SquareSize));
        var disabled = Shapes(Render(Disabled(Square(null)), SquareSize));

        await Assert.That(StrokeCount(indeterminate)).IsEqualTo(GlyphStrokes);
        await Assert.That(HasStrokeAt(indeterminate, HighlightBounds)).IsTrue();
        await Assert.That(FillOpacity(indeterminate, CheckMarkColor)).IsNull();
        await Assert.That(HasStrokeAt(disabled, HighlightBounds)).IsTrue();
        await Assert.That(GradientFillCount<LinearGradientBrush>(disabled)).IsEqualTo(1);
        await Assert.That(HasStrokeAt(Shapes(Render(Square(true), SquareSize)), HighlightBounds)).IsFalse();
    }

    /// <summary>Verifies a round bullet draws its glyph when checked or pressed and fills its arranged bounds.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RoundBulletDrawsRadioGlyph()
    {
        var restDrawing = Render(Round(false), RoundSize);
        var rest = Shapes(restDrawing);
        var selected = Shapes(Render(Round(true), RoundSize));
        var pressed = Shapes(Render(Pressed(Round(false)), RoundSize));
        var disabled = Shapes(Render(Disabled(Round(true)), RoundSize));
        var indeterminate = Shapes(Render(Round(null), RoundSize));

        await Assert.That(restDrawing!.Bounds).IsEqualTo(new(0, 0, RoundSize, RoundSize));
        await Assert.That(GradientFillCount<RadialGradientBrush>(rest)).IsEqualTo(0);
        await Assert.That(StrokeCount(rest)).IsEqualTo(RestStrokes);
        await Assert.That(GradientFillCount<RadialGradientBrush>(selected)).IsEqualTo(1);
        await Assert.That(StrokedBounds(selected, RadioGlyphOutline)).IsNotNull();
        await Assert.That(GradientFillCount<RadialGradientBrush>(pressed)).IsEqualTo(1);
        await Assert.That(StrokedBounds(pressed, RadioGlyphOutline)).IsNotNull();
        await Assert.That(StrokedBounds(disabled, DisabledRadioGlyphOutline)).IsNotNull();
        await Assert.That(StrokedBounds(disabled, RadioGlyphOutline)).IsNull();
        await Assert.That(GradientFillCount<RadialGradientBrush>(indeterminate)).IsEqualTo(0);
    }

    /// <summary>Verifies the check mark is mirrored for right to left content, and a bullet arranged smaller than its size is still drawn in full.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CheckMarkMirrorsAndBulletKeepsItsSize()
    {
        var leftToRight = Render(new() { IsChecked = true }, SquareSize);
        var rightToLeft = Render(new() { IsChecked = true, FlowDirection = FlowDirection.RightToLeft }, SquareSize);
        var tiny = Render(Square(false), TooSmall);

        await Assert.That(HasTransform(leftToRight)).IsFalse();
        await Assert.That(HasTransform(rightToLeft)).IsTrue();
        await Assert.That(StrokeCount(Shapes(rightToLeft))).IsEqualTo(StrokeCount(Shapes(leftToRight)));
        await Assert.That(tiny!.Bounds).IsEqualTo(new(0, 0, SquareSize, SquareSize));
    }

    /// <summary>Creates a square bullet with a white background and a gray border.</summary>
    /// <param name="isChecked">The checked state.</param>
    /// <returns>The bullet.</returns>
    private static BulletChrome Square(bool? isChecked) => new() { Background = Brushes.White, BorderBrush = Brushes.Gray, IsChecked = isChecked };

    /// <summary>Creates a round bullet with a white background and a gray border.</summary>
    /// <param name="isChecked">The checked state.</param>
    /// <returns>The bullet.</returns>
    private static BulletChrome Round(bool? isChecked) => new() { Background = Brushes.White, BorderBrush = Brushes.Gray, IsChecked = isChecked, IsRound = true };

    /// <summary>Disables a bullet.</summary>
    /// <param name="chrome">The bullet.</param>
    /// <returns>The same bullet.</returns>
    private static BulletChrome Disabled(BulletChrome chrome)
    {
        chrome.IsEnabled = false;
        return chrome;
    }

    /// <summary>Marks a bullet as under the pointer.</summary>
    /// <param name="chrome">The bullet.</param>
    /// <returns>The same bullet.</returns>
    private static BulletChrome Hovered(BulletChrome chrome)
    {
        chrome.RenderMouseOver = true;
        return chrome;
    }

    /// <summary>Marks a bullet as pressed.</summary>
    /// <param name="chrome">The bullet.</param>
    /// <returns>The same bullet.</returns>
    private static BulletChrome Pressed(BulletChrome chrome)
    {
        chrome.RenderPressed = true;
        return chrome;
    }

    /// <summary>Arranges a bullet to a square size and records its drawing.</summary>
    /// <param name="chrome">The bullet to render.</param>
    /// <param name="size">The arranged width and height.</param>
    /// <returns>The recorded drawing, or null when nothing was drawn.</returns>
    private static DrawingGroup? Render(BulletChrome chrome, double size)
    {
        chrome.Measure(new(size, size));
        chrome.Arrange(new(0, 0, size, size));
        using var recorder = new DrawingRecorder();
        chrome.RenderDrawing(recorder);
        return VisualTreeHelper.GetDrawing(chrome);
    }

    /// <summary>Collects every geometry drawing of a drawing.</summary>
    /// <param name="drawing">The drawing to search, or null.</param>
    /// <returns>The geometry drawings in drawing order.</returns>
    private static List<GeometryDrawing> Shapes(Drawing? drawing)
    {
        var shapes = new List<GeometryDrawing>();
        Collect(drawing, shapes);
        return shapes;
    }

    /// <summary>Adds every geometry drawing of a drawing to a list.</summary>
    /// <param name="drawing">The drawing to search, or null.</param>
    /// <param name="shapes">The list to add to.</param>
    private static void Collect(Drawing? drawing, List<GeometryDrawing> shapes)
    {
        if (drawing is GeometryDrawing geometry)
        {
            shapes.Add(geometry);
            return;
        }

        if (drawing is not DrawingGroup group)
        {
            return;
        }

        foreach (var child in group.Children)
        {
            Collect(child, shapes);
        }
    }

    /// <summary>Determines whether any group of a drawing carries a transform.</summary>
    /// <param name="drawing">The drawing to search, or null.</param>
    /// <returns>Whether a transformed group exists.</returns>
    private static bool HasTransform(Drawing? drawing)
    {
        if (drawing is not DrawingGroup group)
        {
            return false;
        }

        if (group.Transform is not null)
        {
            return true;
        }

        foreach (var child in group.Children)
        {
            if (HasTransform(child))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Counts the stroked shapes.</summary>
    /// <param name="shapes">The shapes.</param>
    /// <returns>The number of shapes that have a pen.</returns>
    private static int StrokeCount(List<GeometryDrawing> shapes)
    {
        var count = 0;
        foreach (var shape in shapes)
        {
            count += shape.Pen is null ? 0 : 1;
        }

        return count;
    }

    /// <summary>Finds the bounds of the shape stroked with a solid color.</summary>
    /// <param name="shapes">The shapes.</param>
    /// <param name="color">The pen color to find.</param>
    /// <returns>The bounds of the shape's geometry, or null when no shape uses the color.</returns>
    private static Rect? StrokedBounds(List<GeometryDrawing> shapes, Color color)
    {
        foreach (var shape in shapes)
        {
            if (shape.Pen?.Brush is SolidColorBrush stroke && stroke.Color == color && shape.Geometry is { } outline)
            {
                return outline.Bounds;
            }
        }

        return null;
    }

    /// <summary>Determines whether a shape is stroked along the given bounds.</summary>
    /// <param name="shapes">The shapes.</param>
    /// <param name="bounds">The geometry bounds to find.</param>
    /// <returns>Whether a stroked shape has the bounds.</returns>
    private static bool HasStrokeAt(List<GeometryDrawing> shapes, Rect bounds)
    {
        foreach (var shape in shapes)
        {
            if (shape is { Pen: not null, Geometry: { } outline } && outline.Bounds == bounds)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the opacity of the brush that fills a shape with a solid color.</summary>
    /// <param name="shapes">The shapes.</param>
    /// <param name="color">The fill color to find.</param>
    /// <returns>The opacity of the brush, or null when no shape is filled with the color.</returns>
    private static double? FillOpacity(List<GeometryDrawing> shapes, Color color)
    {
        foreach (var shape in shapes)
        {
            if (shape.Brush is SolidColorBrush fill && fill.Color == color)
            {
                return fill.Opacity;
            }
        }

        return null;
    }

    /// <summary>Counts the shapes filled with a gradient of the given kind.</summary>
    /// <typeparam name="T">The kind of gradient brush.</typeparam>
    /// <param name="shapes">The shapes.</param>
    /// <returns>The number of shapes filled with such a gradient.</returns>
    private static int GradientFillCount<T>(List<GeometryDrawing> shapes)
        where T : GradientBrush
    {
        var count = 0;
        foreach (var shape in shapes)
        {
            count += shape.Brush is T ? 1 : 0;
        }

        return count;
    }
}
