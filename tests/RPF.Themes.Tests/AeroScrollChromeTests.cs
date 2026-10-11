// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias aero;

using System.Windows.Controls;
using ScrollChrome = aero::Microsoft.Windows.Themes.ScrollChrome;
using ScrollGlyph = aero::Microsoft.Windows.Themes.ScrollGlyph;

namespace RPF.Themes.Tests;

/// <summary>Tests the Aero scroll chrome.</summary>
public sealed class AeroScrollChromeTests
{
    /// <summary>The length of the arranged thumb along the scroll direction.</summary>
    private const double ThumbLength = 40;

    /// <summary>The thickness of the arranged scroll bar, which is also the size of an arrow button.</summary>
    private const double BarThickness = 17;

    /// <summary>A thumb too short to show its gripper.</summary>
    private const double ShortThumbLength = 16;

    /// <summary>The size of an arrow button that is smaller than its arrow.</summary>
    private const double TinyButton = 6;

    /// <summary>The number of lines the frame strokes: shadow, outer border and inner border.</summary>
    private const int FrameStrokes = 3;

    /// <summary>The number of lines of a gripper.</summary>
    private const int GripperLines = 3;

    /// <summary>The thickness of a gripper line.</summary>
    private const double GripperLineThickness = 2;

    /// <summary>The tolerance used when comparing coordinates.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>A value outside the scroll glyph enumeration.</summary>
    private const int UndefinedGlyph = 42;

    /// <summary>The outer border color at rest.</summary>
    private static readonly Color RestBorder = Color.FromRgb(0x95, 0x95, 0x95);

    /// <summary>The outer border color under the pointer.</summary>
    private static readonly Color HoverBorder = Color.FromRgb(0x3C, 0x7F, 0xB1);

    /// <summary>The outer border color while pressed.</summary>
    private static readonly Color PressedBorder = Color.FromRgb(0x15, 0x59, 0x8A);

    /// <summary>The bounds of the outer border of the arranged horizontal thumb.</summary>
    private static readonly Rect ThumbBorderBounds = new(0.5, 1.5, 38, 14);

    /// <summary>The bounds of the up arrow centered in the arranged arrow button.</summary>
    private static readonly Rect UpArrowBounds = new(5, 6, 7, 4);

    /// <summary>The bounds of the left arrow centered in the arranged arrow button.</summary>
    private static readonly Rect LeftArrowBounds = new(6, 5, 4, 7);

    /// <summary>The bounds of the up arrow shrunk into the tiny arrow button.</summary>
    private static readonly Rect TinyArrowBounds = new(2.5, 1.5, 1, 2);

    /// <summary>Verifies the property defaults and the attached glyph accessors.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultsAndAttachedGlyphMatchWpf()
    {
        var chrome = new ScrollChrome();
        var host = new Border();
        ScrollChrome.SetScrollGlyph(host, ScrollGlyph.DownArrow);

        await Assert.That(chrome.RenderMouseOver).IsFalse();
        await Assert.That(chrome.RenderPressed).IsFalse();
        await Assert.That(ScrollChrome.GetScrollGlyph(chrome)).IsEqualTo(ScrollGlyph.None);
        await Assert.That(ScrollChrome.GetScrollGlyph(host)).IsEqualTo(ScrollGlyph.DownArrow);
        await Assert.That(static () => ScrollChrome.GetScrollGlyph(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ScrollChrome.SetScrollGlyph(null!, ScrollGlyph.None)).Throws<ArgumentNullException>();
        await Assert.That(() => ScrollChrome.SetScrollGlyph(host, (ScrollGlyph)UndefinedGlyph)).Throws<ArgumentException>();
    }

    /// <summary>Verifies the chrome asks for no space and fills the space it is given.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LayoutAsksForNothingAndFillsTheArrangement()
    {
        var chrome = new ScrollChrome();
        chrome.Measure(new(ThumbLength, BarThickness));
        chrome.Arrange(new(0, 0, ThumbLength, BarThickness));

        await Assert.That(chrome.DesiredSize).IsEqualTo(default(Size));
        await Assert.That(chrome.RenderSize).IsEqualTo(new(ThumbLength, BarThickness));
    }

    /// <summary>Verifies a thumb always draws its frame and takes the border color of its state.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ThumbDrawsFrameInEveryState()
    {
        var rest = Shapes(Render(Thumb(ScrollGlyph.HorizontalGripper), ThumbLength, BarThickness));
        var disabled = Shapes(Render(Disabled(Thumb(ScrollGlyph.HorizontalGripper)), ThumbLength, BarThickness));
        var hover = Shapes(Render(Hovered(Thumb(ScrollGlyph.HorizontalGripper)), ThumbLength, BarThickness));
        var pressed = Shapes(Render(Pressed(Hovered(Thumb(ScrollGlyph.HorizontalGripper))), ThumbLength, BarThickness));

        await Assert.That(StrokeCount(rest)).IsEqualTo(FrameStrokes);
        await Assert.That(StrokeCount(disabled)).IsEqualTo(FrameStrokes);
        await Assert.That(StrokedBounds(rest, RestBorder)).IsEqualTo(ThumbBorderBounds);
        await Assert.That(StrokedBounds(disabled, RestBorder)).IsEqualTo(ThumbBorderBounds);
        await Assert.That(StrokedBounds(hover, HoverBorder)).IsEqualTo(ThumbBorderBounds);
        await Assert.That(StrokedBounds(pressed, PressedBorder)).IsEqualTo(ThumbBorderBounds);
        await Assert.That(StrokedBounds(pressed, HoverBorder)).IsNull();
    }

    /// <summary>Verifies the gripper is three lines across the scroll direction and is left out of a short thumb.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GripperNeedsRoomAlongTheScrollDirection()
    {
        var horizontal = Shapes(Render(Thumb(ScrollGlyph.HorizontalGripper), ThumbLength, BarThickness));
        var vertical = Shapes(Render(Thumb(ScrollGlyph.VerticalGripper), BarThickness, ThumbLength));
        var shortThumb = Shapes(Render(Thumb(ScrollGlyph.HorizontalGripper), ShortThumbLength, BarThickness));

        await Assert.That(GripperLineCount(horizontal, static bounds => bounds.Width)).IsEqualTo(GripperLines);
        await Assert.That(GripperLineCount(vertical, static bounds => bounds.Height)).IsEqualTo(GripperLines);
        await Assert.That(GripperLineCount(shortThumb, static bounds => bounds.Width)).IsEqualTo(0);
        await Assert.That(StrokeCount(shortThumb)).IsEqualTo(FrameStrokes);
    }

    /// <summary>Verifies an arrow button only draws its arrow while disabled and gains the frame when enabled, hovered or pressed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ArrowButtonFrameFollowsState()
    {
        var disabled = Render(Disabled(Thumb(ScrollGlyph.UpArrow)), BarThickness, BarThickness);
        var sideways = Render(Disabled(Thumb(ScrollGlyph.LeftArrow)), BarThickness, BarThickness);
        var enabled = Shapes(Render(Thumb(ScrollGlyph.UpArrow), BarThickness, BarThickness));
        var hover = Shapes(Render(Hovered(Disabled(Thumb(ScrollGlyph.UpArrow))), BarThickness, BarThickness));
        var pressed = Shapes(Render(Pressed(Disabled(Thumb(ScrollGlyph.UpArrow))), BarThickness, BarThickness));

        await Assert.That(StrokeCount(Shapes(disabled))).IsEqualTo(0);
        await Assert.That(Shapes(disabled).Count).IsEqualTo(1);
        await Assert.That(Distance(disabled!.Bounds, UpArrowBounds)).IsLessThan(Tolerance);
        await Assert.That(Distance(sideways!.Bounds, LeftArrowBounds)).IsLessThan(Tolerance);
        await Assert.That(StrokeCount(enabled)).IsEqualTo(FrameStrokes);
        await Assert.That(StrokedBounds(enabled, RestBorder)).IsNotNull();
        await Assert.That(StrokeCount(hover)).IsEqualTo(1);
        await Assert.That(StrokedBounds(hover, HoverBorder)).IsNotNull();
        await Assert.That(StrokedBounds(pressed, PressedBorder)).IsNotNull();
    }

    /// <summary>Verifies an arrow is shrunk into a button smaller than the arrow, and nothing is drawn without a glyph or without size.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ArrowShrinksAndEmptyChromeDrawsNothing()
    {
        var tiny = Render(Disabled(Thumb(ScrollGlyph.UpArrow)), TinyButton, TinyButton);
        var noGlyph = Render(Disabled(new()), BarThickness, BarThickness);
        var noSize = Render(Thumb(ScrollGlyph.UpArrow), 0, 0);

        await Assert.That(Distance(tiny!.Bounds, TinyArrowBounds)).IsLessThan(Tolerance);
        await Assert.That(noGlyph).IsNull();
        await Assert.That(noSize).IsNull();
    }

    /// <summary>Creates a chrome that draws the given glyph.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <returns>The chrome.</returns>
    private static ScrollChrome Thumb(ScrollGlyph glyph)
    {
        var chrome = new ScrollChrome();
        ScrollChrome.SetScrollGlyph(chrome, glyph);
        return chrome;
    }

    /// <summary>Disables a chrome.</summary>
    /// <param name="chrome">The chrome.</param>
    /// <returns>The same chrome.</returns>
    private static ScrollChrome Disabled(ScrollChrome chrome)
    {
        chrome.IsEnabled = false;
        return chrome;
    }

    /// <summary>Marks a chrome as under the pointer.</summary>
    /// <param name="chrome">The chrome.</param>
    /// <returns>The same chrome.</returns>
    private static ScrollChrome Hovered(ScrollChrome chrome)
    {
        chrome.RenderMouseOver = true;
        return chrome;
    }

    /// <summary>Marks a chrome as pressed.</summary>
    /// <param name="chrome">The chrome.</param>
    /// <returns>The same chrome.</returns>
    private static ScrollChrome Pressed(ScrollChrome chrome)
    {
        chrome.RenderPressed = true;
        return chrome;
    }

    /// <summary>Arranges a chrome to a size and records its drawing.</summary>
    /// <param name="chrome">The chrome to render.</param>
    /// <param name="width">The arranged width.</param>
    /// <param name="height">The arranged height.</param>
    /// <returns>The recorded drawing, or null when nothing was drawn.</returns>
    private static DrawingGroup? Render(ScrollChrome chrome, double width, double height)
    {
        chrome.Measure(new(width, height));
        chrome.Arrange(new(0, 0, width, height));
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

    /// <summary>Counts the gradient filled gripper lines.</summary>
    /// <param name="shapes">The shapes.</param>
    /// <param name="thickness">Selects the extent of a shape along the scroll direction.</param>
    /// <returns>The number of unstroked gradient shapes that are as thick as a gripper line.</returns>
    private static int GripperLineCount(List<GeometryDrawing> shapes, Func<Rect, double> thickness)
    {
        var count = 0;
        foreach (var shape in shapes)
        {
            if (shape is { Pen: null, Brush: LinearGradientBrush, Geometry: { } line } && Math.Abs(thickness(line.Bounds) - GripperLineThickness) < Tolerance)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Measures how far two rectangles are apart.</summary>
    /// <param name="actual">The first rectangle.</param>
    /// <param name="expected">The second rectangle.</param>
    /// <returns>The largest difference between corresponding edges.</returns>
    private static double Distance(Rect actual, Rect expected) =>
        Math.Max(
            Math.Max(Math.Abs(actual.X - expected.X), Math.Abs(actual.Y - expected.Y)),
            Math.Max(Math.Abs(actual.Width - expected.Width), Math.Abs(actual.Height - expected.Height)));
}
