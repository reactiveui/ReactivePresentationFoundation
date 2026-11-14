// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias aerolite;

using System.Windows.Controls;
using ScrollChrome = aerolite::Microsoft.Windows.Themes.ScrollChrome;
using ScrollGlyph = aerolite::Microsoft.Windows.Themes.ScrollGlyph;

namespace RPF.Themes.Tests;

/// <summary>Tests the AeroLite scroll chrome.</summary>
public sealed class AeroLiteScrollChromeTests
{
    /// <summary>The length of the arranged thumb along the scroll direction.</summary>
    private const double ThumbLength = 40;

    /// <summary>The thickness of the arranged scroll bar.</summary>
    private const double BarThickness = 17;

    /// <summary>The length of a thumb too short to show its gripper.</summary>
    private const double ShortThumbLength = 16;

    /// <summary>The number of drawings of a thumb with a gripper: the bordered fill and three lines.</summary>
    private const int ThumbDrawings = 4;

    /// <summary>A value that is no glyph of this theme.</summary>
    private const int UnknownGlyph = 7;

    /// <summary>The fill at rest.</summary>
    private static readonly Color RestFill = Color.FromRgb(0xDD, 0xDD, 0xDD);

    /// <summary>The fill under the pointer and while pressed.</summary>
    private static readonly Color ActiveFill = Color.FromRgb(0xBD, 0xE6, 0xFD);

    /// <summary>The border at rest.</summary>
    private static readonly Color RestBorder = Color.FromRgb(0xA3, 0xA3, 0xA3);

    /// <summary>The border under the pointer.</summary>
    private static readonly Color HoverBorder = Color.FromRgb(0x21, 0xA1, 0xC4);

    /// <summary>The border while pressed.</summary>
    private static readonly Color PressedBorder = Color.FromRgb(0x00, 0x73, 0x94);

    /// <summary>The bounds of the border of the arranged horizontal thumb.</summary>
    private static readonly Rect HorizontalThumb = new(0.5, 1.5, 39, 15);

    /// <summary>The bounds of the border of the arranged vertical thumb.</summary>
    private static readonly Rect VerticalThumb = new(1.5, 0.5, 15, 39);

    /// <summary>The first gripper line of the horizontal thumb.</summary>
    private static readonly Rect HorizontalFirstLine = new(16, 5.5, 2, 7);

    /// <summary>The last gripper line of the horizontal thumb.</summary>
    private static readonly Rect HorizontalLastLine = new(22, 5.5, 2, 7);

    /// <summary>The first gripper line of the vertical thumb.</summary>
    private static readonly Rect VerticalFirstLine = new(5.5, 16, 7, 2);

    /// <summary>Verifies the property defaults, the attached glyph accessors and that glyphs of other themes are refused.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultsAndAttachedGlyphMatchWpf()
    {
        var chrome = new ScrollChrome();
        var host = new Border();
        ScrollChrome.SetScrollGlyph(host, ScrollGlyph.VerticalGripper);

        await Assert.That(chrome.RenderMouseOver).IsFalse();
        await Assert.That(chrome.RenderPressed).IsFalse();
        await Assert.That(ScrollChrome.GetScrollGlyph(chrome)).IsEqualTo(ScrollGlyph.None);
        await Assert.That(ScrollChrome.GetScrollGlyph(host)).IsEqualTo(ScrollGlyph.VerticalGripper);
        await Assert.That(chrome.DesiredSize).IsEqualTo(default(Size));
        await Assert.That(static () => ScrollChrome.GetScrollGlyph(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ScrollChrome.SetScrollGlyph(null!, ScrollGlyph.None)).Throws<ArgumentNullException>();
        await Assert.That(() => ScrollChrome.SetScrollGlyph(host, (ScrollGlyph)UnknownGlyph)).Throws<ArgumentException>();
    }

    /// <summary>Verifies a thumb is a bordered flat fill with three gripper lines across its middle, and nothing is drawn without a glyph.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ThumbIsABorderedFillWithGripperLines()
    {
        var horizontal = Flatten(Render(Thumb(ScrollGlyph.HorizontalGripper), ThumbLength, BarThickness));
        var vertical = Flatten(Render(Thumb(ScrollGlyph.VerticalGripper), BarThickness, ThumbLength));
        var shortThumb = Flatten(Render(Thumb(ScrollGlyph.HorizontalGripper), ShortThumbLength, BarThickness));
        var none = Flatten(Render(new(), ThumbLength, BarThickness));

        await Assert.That(horizontal.Count).IsEqualTo(ThumbDrawings);
        await Assert.That(BoundsOf(horizontal[0])).IsEqualTo(HorizontalThumb);
        await Assert.That(FillOf(horizontal[0])).IsEqualTo(RestFill);
        await Assert.That(BorderOf(horizontal[0])).IsEqualTo(RestBorder);
        await Assert.That(BoundsOf(horizontal[1])).IsEqualTo(HorizontalFirstLine);
        await Assert.That(BoundsOf(horizontal[^1])).IsEqualTo(HorizontalLastLine);
        await Assert.That(FillOf(horizontal[1])).IsEqualTo(Colors.Black);
        await Assert.That(vertical.Count).IsEqualTo(ThumbDrawings);
        await Assert.That(BoundsOf(vertical[0])).IsEqualTo(VerticalThumb);
        await Assert.That(BoundsOf(vertical[1])).IsEqualTo(VerticalFirstLine);
        await Assert.That(shortThumb.Count).IsEqualTo(1);
        await Assert.That(none.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the pointer and the pressed state change the fill and the border, and a disabled thumb grays its gripper.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StatesChangeFillBorderAndGripper()
    {
        var hoveredChrome = Thumb(ScrollGlyph.HorizontalGripper);
        hoveredChrome.RenderMouseOver = true;
        var pressedChrome = Thumb(ScrollGlyph.HorizontalGripper);
        pressedChrome.RenderMouseOver = true;
        pressedChrome.RenderPressed = true;
        var disabledChrome = Thumb(ScrollGlyph.HorizontalGripper);
        disabledChrome.IsEnabled = false;
        var hovered = Flatten(Render(hoveredChrome, ThumbLength, BarThickness));
        var pressed = Flatten(Render(pressedChrome, ThumbLength, BarThickness));
        var disabled = Flatten(Render(disabledChrome, ThumbLength, BarThickness));

        await Assert.That(FillOf(hovered[0])).IsEqualTo(ActiveFill);
        await Assert.That(BorderOf(hovered[0])).IsEqualTo(HoverBorder);
        await Assert.That(FillOf(pressed[0])).IsEqualTo(ActiveFill);
        await Assert.That(BorderOf(pressed[0])).IsEqualTo(PressedBorder);
        await Assert.That(FillOf(disabled[0])).IsEqualTo(RestFill);
        await Assert.That(disabled[1].Brush).IsSameReferenceAs(SystemColors.GrayTextBrush);
    }

    /// <summary>Creates a chrome that shows a glyph.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <returns>The chrome.</returns>
    private static ScrollChrome Thumb(ScrollGlyph glyph)
    {
        var chrome = new ScrollChrome();
        ScrollChrome.SetScrollGlyph(chrome, glyph);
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

    /// <summary>Lists the geometry drawings of a drawing in the order they were drawn.</summary>
    /// <param name="drawing">The drawing; may be null.</param>
    /// <returns>The geometry drawings.</returns>
    private static List<GeometryDrawing> Flatten(Drawing? drawing)
    {
        List<GeometryDrawing> found = [];
        Collect(drawing, found);
        return found;
    }

    /// <summary>Adds the geometry drawings of a drawing to a list.</summary>
    /// <param name="drawing">The drawing; may be null.</param>
    /// <param name="found">The list.</param>
    private static void Collect(Drawing? drawing, List<GeometryDrawing> found)
    {
        if (drawing is GeometryDrawing geometry)
        {
            found.Add(geometry);
            return;
        }

        if (drawing is not DrawingGroup group)
        {
            return;
        }

        foreach (var child in group.Children)
        {
            Collect(child, found);
        }
    }

    /// <summary>Gets the bounds of the shape of a drawing, without its outline.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <returns>The bounds; empty when the drawing has no shape.</returns>
    private static Rect BoundsOf(GeometryDrawing drawing) => drawing.Geometry?.Bounds ?? default;

    /// <summary>Gets the color a drawing is filled with.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <returns>The color; transparent when the fill is no solid brush.</returns>
    private static Color FillOf(GeometryDrawing drawing) => drawing.Brush is SolidColorBrush fill ? fill.Color : Colors.Transparent;

    /// <summary>Gets the color a drawing is outlined with.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <returns>The color; transparent when the drawing has no solid outline.</returns>
    private static Color BorderOf(GeometryDrawing drawing) => drawing.Pen?.Brush is SolidColorBrush stroke ? stroke.Color : Colors.Transparent;
}
