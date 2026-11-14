// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias royale;

using System.Windows.Controls;
using ScrollChrome = royale::Microsoft.Windows.Themes.ScrollChrome;
using ScrollGlyph = royale::Microsoft.Windows.Themes.ScrollGlyph;

namespace RPF.Themes.Tests;

/// <summary>Tests the Royale scroll chrome.</summary>
public sealed class RoyaleScrollChromeTests
{
    /// <summary>The length of the arranged thumb along the scroll direction.</summary>
    private const double ThumbLength = 40;

    /// <summary>The thickness of the arranged scroll bar, which is also the size of an arrow button.</summary>
    private const double BarThickness = 17;

    /// <summary>The size of an arrow button that is smaller than its arrow.</summary>
    private const double SmallButton = 12;

    /// <summary>The size of an arrow button with no room for an arrow.</summary>
    private const double TinyButton = 6;

    /// <summary>The number of drawings of a thumb: two frame lines and four gripper lines with their shadows.</summary>
    private const int ThumbDrawings = 10;

    /// <summary>The number of drawings of an arrow button: two frame lines and the arrow.</summary>
    private const int ButtonDrawings = 3;

    /// <summary>The number of frame lines.</summary>
    private const int FrameLines = 2;

    /// <summary>A value that is no glyph.</summary>
    private const int UnknownGlyph = 7;

    /// <summary>The outer frame line of the arranged horizontal thumb.</summary>
    private static readonly Rect HorizontalOuter = new(0.5, 1.5, 39, 15);

    /// <summary>The inner frame line of the arranged horizontal thumb.</summary>
    private static readonly Rect HorizontalInner = new(1.5, 2.5, 37, 13);

    /// <summary>The first gripper line of the arranged horizontal thumb.</summary>
    private static readonly Rect HorizontalLine = new(16, 6, 1, 5);

    /// <summary>The shadow of the first gripper line of the arranged horizontal thumb.</summary>
    private static readonly Rect HorizontalLineShadow = new(17, 7, 1, 5);

    /// <summary>The outer frame line of the arranged vertical thumb.</summary>
    private static readonly Rect VerticalOuter = new(1.5, 0.5, 15, 39);

    /// <summary>The first gripper line of the arranged vertical thumb.</summary>
    private static readonly Rect VerticalLine = new(6, 16, 5, 1);

    /// <summary>The outer frame line of the arranged horizontal thumb inside a padding of two units.</summary>
    private static readonly Rect PaddedOuter = new(2.5, 3.5, 35, 11);

    /// <summary>The outer frame line of a chrome without a glyph, which leaves no gap towards the content.</summary>
    private static readonly Rect PlainOuter = new(0.5, 0.5, 39, 16);

    /// <summary>The shape of the arrow that points up, before it is moved into the button.</summary>
    private static readonly Rect UpArrow = new(0, 0, 9, 6);

    /// <summary>Verifies the property defaults, the attached glyph accessors and that values that are no glyph are refused.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultsAndAttachedGlyphMatchWpf()
    {
        var chrome = new ScrollChrome();
        var host = new Border();
        ScrollChrome.SetScrollGlyph(host, ScrollGlyph.DownArrow);

        await Assert.That(chrome.HasOuterBorder).IsTrue();
        await Assert.That(chrome.RenderMouseOver || chrome.RenderPressed).IsFalse();
        await Assert.That(chrome.Padding).IsEqualTo(default(Thickness));
        await Assert.That(ScrollChrome.GetScrollGlyph(chrome)).IsEqualTo(ScrollGlyph.None);
        await Assert.That(ScrollChrome.GetScrollGlyph(host)).IsEqualTo(ScrollGlyph.DownArrow);
        await Assert.That(static () => ScrollChrome.GetScrollGlyph(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => ScrollChrome.SetScrollGlyph(host, (ScrollGlyph)UnknownGlyph)).Throws<ArgumentException>();
    }

    /// <summary>Verifies a thumb is a two line frame around a soft fill with four gripper lines and their shadows.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ThumbIsAFrameWithAGripper()
    {
        var horizontal = DrawingProbe.Draw(Create(ScrollGlyph.HorizontalGripper), ThumbLength, BarThickness);
        var vertical = DrawingProbe.Draw(Create(ScrollGlyph.VerticalGripper), BarThickness, ThumbLength);
        var padded = Create(ScrollGlyph.HorizontalGripper);
        padded.Padding = new(FrameLines);
        var plain = DrawingProbe.Draw(new ScrollChrome(), ThumbLength, BarThickness);

        await Assert.That(horizontal.Count).IsEqualTo(ThumbDrawings);
        await Assert.That(DrawingProbe.BoundsOf(horizontal[0])).IsEqualTo(HorizontalOuter);
        await Assert.That(DrawingProbe.FillOf(horizontal[0])).IsEqualTo(Colors.White);
        await Assert.That(DrawingProbe.FillEndOf(horizontal[0])).IsEqualTo(Color.FromRgb(0xC1, 0xD5, 0xED));
        await Assert.That(DrawingProbe.StrokeOf(horizontal[0])).IsEqualTo(Color.FromRgb(0x85, 0x99, 0xB1));
        await Assert.That(DrawingProbe.BoundsOf(horizontal[1])).IsEqualTo(HorizontalInner);
        await Assert.That(horizontal[1].Brush).IsNull();
        await Assert.That(DrawingProbe.StrokeOf(horizontal[1])).IsEqualTo(Colors.White);
        await Assert.That(DrawingProbe.BoundsOf(horizontal[FrameLines])).IsEqualTo(HorizontalLine);
        await Assert.That(DrawingProbe.FillOf(horizontal[FrameLines])).IsEqualTo(Colors.White);
        await Assert.That(DrawingProbe.BoundsOf(horizontal[FrameLines + 1])).IsEqualTo(HorizontalLineShadow);
        await Assert.That(DrawingProbe.FillOf(horizontal[FrameLines + 1])).IsEqualTo(Color.FromRgb(0x83, 0x97, 0xAF));
        await Assert.That(vertical.Count).IsEqualTo(ThumbDrawings);
        await Assert.That(DrawingProbe.BoundsOf(vertical[0])).IsEqualTo(VerticalOuter);
        await Assert.That(DrawingProbe.FillEndOf(vertical[0])).IsEqualTo(Color.FromRgb(0xBD, 0xD1, 0xE9));
        await Assert.That(DrawingProbe.BoundsOf(vertical[FrameLines])).IsEqualTo(VerticalLine);
        await Assert.That(DrawingProbe.BoundsOf(DrawingProbe.Draw(padded, ThumbLength, BarThickness)[0])).IsEqualTo(PaddedOuter);
        await Assert.That(plain.Count).IsEqualTo(FrameLines);
        await Assert.That(DrawingProbe.BoundsOf(plain[0])).IsEqualTo(PlainOuter);
    }

    /// <summary>Verifies an arrow button has its arrow in the middle, smaller when the button is, and none when there is no room.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ArrowButtonHasItsArrow()
    {
        var up = DrawingProbe.Draw(Create(ScrollGlyph.UpArrow), BarThickness, BarThickness);
        var small = DrawingProbe.Draw(Create(ScrollGlyph.LeftArrow), SmallButton, SmallButton);
        var tiny = DrawingProbe.Draw(Create(ScrollGlyph.LeftArrow), TinyButton, TinyButton);

        await Assert.That(up.Count).IsEqualTo(ButtonDrawings);
        await Assert.That(DrawingProbe.FillEndOf(up[0])).IsEqualTo(Color.FromRgb(0xC1, 0xD5, 0xED));
        await Assert.That(DrawingProbe.FillOf(up[^1])).IsEqualTo(Color.FromRgb(0x5B, 0x64, 0x73));
        await Assert.That(DrawingProbe.BoundsOf(up[^1])).IsEqualTo(UpArrow);
        await Assert.That(small.Count).IsEqualTo(ButtonDrawings);
        await Assert.That(tiny.Count).IsEqualTo(FrameLines);
    }

    /// <summary>Verifies the pointer, pressing and the disabled state change the fill, the frame and the glyph.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StatesChangeFillFrameAndGlyph()
    {
        var hoveredChrome = Create(ScrollGlyph.UpArrow);
        hoveredChrome.RenderMouseOver = true;
        var pressedChrome = Create(ScrollGlyph.VerticalGripper);
        pressedChrome.RenderPressed = true;
        var disabledChrome = Create(ScrollGlyph.HorizontalGripper);
        disabledChrome.IsEnabled = false;
        var disabledArrowChrome = Create(ScrollGlyph.DownArrow);
        disabledArrowChrome.IsEnabled = false;
        var hovered = DrawingProbe.Draw(hoveredChrome, BarThickness, BarThickness);
        var pressed = DrawingProbe.Draw(pressedChrome, BarThickness, ThumbLength);
        var disabled = DrawingProbe.Draw(disabledChrome, ThumbLength, BarThickness);
        var disabledArrow = DrawingProbe.Draw(disabledArrowChrome, BarThickness, BarThickness);

        await Assert.That(DrawingProbe.StrokeOf(hovered[0])).IsEqualTo(Color.FromRgb(0x52, 0x66, 0x7E));
        await Assert.That(DrawingProbe.FillOf(hovered[^1])).IsEqualTo(Color.FromRgb(0x6B, 0x7B, 0x84));
        await Assert.That(DrawingProbe.StrokeOf(pressed[0])).IsEqualTo(Color.FromRgb(0x52, 0x66, 0x7E));
        await Assert.That(DrawingProbe.FillEndOf(pressed[0])).IsEqualTo(Color.FromRgb(0xC1, 0xD5, 0xED));
        await Assert.That(DrawingProbe.FillOf(disabled[0])).IsEqualTo(Color.FromRgb(0xF2, 0xF7, 0xFF));
        await Assert.That(DrawingProbe.StrokeOf(disabled[0])).IsEqualTo(Color.FromRgb(0xE1, 0xEE, 0xFF));
        await Assert.That(DrawingProbe.FillOf(disabled[FrameLines])).IsEqualTo(Color.FromRgb(0xB7, 0xCB, 0xE3));
        await Assert.That(DrawingProbe.FillOf(disabled[FrameLines + 1])).IsEqualTo(Color.FromRgb(0xB9, 0xB9, 0xB2));
        await Assert.That(DrawingProbe.FillOf(disabledArrow[^1])).IsEqualTo(Color.FromRgb(0xB7, 0xCB, 0xE3));
    }

    /// <summary>Creates a chrome that shows a glyph.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <returns>The chrome.</returns>
    private static ScrollChrome Create(ScrollGlyph glyph)
    {
        var chrome = new ScrollChrome();
        ScrollChrome.SetScrollGlyph(chrome, glyph);
        return chrome;
    }
}
