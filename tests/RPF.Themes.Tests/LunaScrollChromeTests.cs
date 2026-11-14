// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias luna;

using System.Windows.Controls;
using ScrollChrome = luna::Microsoft.Windows.Themes.ScrollChrome;
using ScrollGlyph = luna::Microsoft.Windows.Themes.ScrollGlyph;
using ThemeColor = luna::Microsoft.Windows.Themes.ThemeColor;

namespace RPF.Themes.Tests;

/// <summary>Tests the Luna scroll chrome in its three color schemes.</summary>
public sealed class LunaScrollChromeTests
{
    /// <summary>The length of the arranged thumb along the scroll direction.</summary>
    private const double ThumbLength = 40;

    /// <summary>The thickness of the arranged scroll bar, which is also the size of an arrow button.</summary>
    private const double BarThickness = 17;

    /// <summary>The size of an arrow button that is smaller than its arrow.</summary>
    private const double SmallButton = 12;

    /// <summary>The number of drawings of a thumb: the shadow, two frame lines and four gripper lines with their shadows.</summary>
    private const int ThumbDrawings = 11;

    /// <summary>The number of drawings of an arrow button: the shadow, two frame lines and the arrow.</summary>
    private const int ButtonDrawings = 4;

    /// <summary>The number of drawings before the glyph: the shadow and two frame lines.</summary>
    private const int FrameDrawings = 3;

    /// <summary>The position of the inner frame line.</summary>
    private const int InnerLine = 2;

    /// <summary>The padding of the padded thumb.</summary>
    private const double PaddingSize = 2;

    /// <summary>The horizontal scale of the arrow in the small button, which leaves five of its nine units.</summary>
    private const double SmallArrowScale = 5.0 / 9.0;

    /// <summary>The largest rounding error allowed in a scale.</summary>
    private const double Tolerance = 1e-12;

    /// <summary>The state of a chrome at rest.</summary>
    private const string Rest = "rest";

    /// <summary>The state of a chrome under the pointer.</summary>
    private const string Hover = "hover";

    /// <summary>The state of a pressed chrome, which is also under the pointer.</summary>
    private const string Pressed = "pressed";

    /// <summary>A value that is no glyph or color scheme.</summary>
    private const int Unknown = 7;

    /// <summary>The shadow of the arranged horizontal thumb.</summary>
    private static readonly Rect HorizontalShadow = new(0.5, 3.5, 39, 13);

    /// <summary>The outer frame line of the arranged horizontal thumb.</summary>
    private static readonly Rect HorizontalOuter = new(0.5, 1.5, 38, 14);

    /// <summary>The inner frame line of the arranged horizontal thumb.</summary>
    private static readonly Rect HorizontalInner = new(1.5, 2.5, 36, 12);

    /// <summary>The first gripper line of the arranged horizontal thumb.</summary>
    private static readonly Rect HorizontalLine = new(15.5, 5.5, 1, 5);

    /// <summary>The shadow of the first gripper line of the arranged horizontal thumb.</summary>
    private static readonly Rect HorizontalLineShadow = new(16.5, 6.5, 1, 5);

    /// <summary>The outer frame line of the arranged vertical thumb.</summary>
    private static readonly Rect VerticalOuter = new(1.5, 0.5, 14, 38);

    /// <summary>The first gripper line of the arranged vertical thumb.</summary>
    private static readonly Rect VerticalLine = new(5.5, 15.5, 5, 1);

    /// <summary>The outer frame line of the arranged horizontal thumb inside a padding of two units.</summary>
    private static readonly Rect PaddedOuter = new(2.5, 3.5, 34, 10);

    /// <summary>The frame line of the arranged horizontal thumb without an outer border, which is then its only one.</summary>
    private static readonly Rect BorderlessLine = new(0.5, 1.5, 39, 15);

    /// <summary>The shape of the arrow that points up, before it is moved into the button.</summary>
    private static readonly Rect UpArrow = new(0, 0, 9, 6);

    /// <summary>Verifies the property defaults, the attached glyph accessors and that values that are no glyph or color scheme are refused.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultsAndAttachedGlyphMatchWpf()
    {
        var chrome = new ScrollChrome();
        var host = new Border();
        ScrollChrome.SetScrollGlyph(host, ScrollGlyph.DownArrow);

        await Assert.That(chrome.ThemeColor).IsEqualTo(ThemeColor.NormalColor);
        await Assert.That(chrome.HasOuterBorder).IsTrue();
        await Assert.That(chrome.RenderMouseOver || chrome.RenderPressed).IsFalse();
        await Assert.That(chrome.Padding).IsEqualTo(default(Thickness));
        await Assert.That(ScrollChrome.GetScrollGlyph(chrome)).IsEqualTo(ScrollGlyph.None);
        await Assert.That(ScrollChrome.GetScrollGlyph(host)).IsEqualTo(ScrollGlyph.DownArrow);
        await Assert.That(static () => ScrollChrome.GetScrollGlyph(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ScrollChrome.SetScrollGlyph(null!, ScrollGlyph.None)).Throws<ArgumentNullException>();
        await Assert.That(() => ScrollChrome.SetScrollGlyph(host, (ScrollGlyph)Unknown)).Throws<ArgumentException>();
        await Assert.That(() => chrome.ThemeColor = (ThemeColor)Unknown).Throws<ArgumentException>();
    }

    /// <summary>Verifies a thumb is a two line frame around a soft fill, above a shadow, with four gripper lines and their shadows.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ThumbIsAFrameWithAShadowAndAGripper()
    {
        var horizontal = DrawingProbe.Draw(Create(ScrollGlyph.HorizontalGripper), ThumbLength, BarThickness);
        var vertical = DrawingProbe.Draw(Create(ScrollGlyph.VerticalGripper), BarThickness, ThumbLength);
        var padded = Create(ScrollGlyph.HorizontalGripper);
        padded.Padding = new(PaddingSize);
        var plain = DrawingProbe.Draw(new ScrollChrome(), ThumbLength, BarThickness);

        await Assert.That(horizontal.Count).IsEqualTo(ThumbDrawings);
        await Assert.That(DrawingProbe.BoundsOf(horizontal[0])).IsEqualTo(HorizontalShadow);
        await Assert.That(horizontal[0].Brush).IsNull();
        await Assert.That(DrawingProbe.StrokeOf(horizontal[0])).IsEqualTo(Color.FromArgb(0x00, 0xA0, 0xB5, 0xD3));
        await Assert.That(DrawingProbe.BoundsOf(horizontal[1])).IsEqualTo(HorizontalOuter);
        await Assert.That(DrawingProbe.FillOf(horizontal[1])).IsEqualTo(Color.FromRgb(0xC9, 0xD8, 0xFC));
        await Assert.That(((LinearGradientBrush)horizontal[1].Brush!).EndPoint).IsEqualTo(new(0, 1));
        await Assert.That(DrawingProbe.StrokeOf(horizontal[1])).IsEqualTo(Colors.White);
        await Assert.That(DrawingProbe.BoundsOf(horizontal[InnerLine])).IsEqualTo(HorizontalInner);
        await Assert.That(horizontal[InnerLine].Brush).IsNull();
        await Assert.That(DrawingProbe.StrokeOf(horizontal[InnerLine])).IsEqualTo(Color.FromRgb(0xB4, 0xC8, 0xF6));
        await Assert.That(DrawingProbe.BoundsOf(horizontal[FrameDrawings])).IsEqualTo(HorizontalLine);
        await Assert.That(DrawingProbe.FillOf(horizontal[FrameDrawings])).IsEqualTo(Color.FromRgb(0xEE, 0xF4, 0xFE));
        await Assert.That(DrawingProbe.BoundsOf(horizontal[FrameDrawings + 1])).IsEqualTo(HorizontalLineShadow);
        await Assert.That(DrawingProbe.FillOf(horizontal[FrameDrawings + 1])).IsEqualTo(Color.FromRgb(0x8C, 0xB0, 0xF8));
        await Assert.That(vertical.Count).IsEqualTo(ThumbDrawings);
        await Assert.That(DrawingProbe.BoundsOf(vertical[1])).IsEqualTo(VerticalOuter);
        await Assert.That(((LinearGradientBrush)vertical[1].Brush!).EndPoint).IsEqualTo(new(1, 0));
        await Assert.That(DrawingProbe.BoundsOf(vertical[FrameDrawings])).IsEqualTo(VerticalLine);
        await Assert.That(DrawingProbe.BoundsOf(DrawingProbe.Draw(padded, ThumbLength, BarThickness)[1])).IsEqualTo(PaddedOuter);
        await Assert.That(plain.Count).IsEqualTo(FrameDrawings);
    }

    /// <summary>Verifies an arrow button has its arrow in the middle, smaller when the button is.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ArrowButtonHasItsArrow()
    {
        var upChrome = Create(ScrollGlyph.UpArrow);
        var up = DrawingProbe.Draw(upChrome, BarThickness, BarThickness);
        var placed = DrawingProbe.TransformsOf(upChrome);
        var smallChrome = Create(ScrollGlyph.UpArrow);
        var small = DrawingProbe.Draw(smallChrome, SmallButton, SmallButton);
        var shrunk = DrawingProbe.TransformsOf(smallChrome);
        const double Offset = 4;

        await Assert.That(up.Count).IsEqualTo(ButtonDrawings);
        await Assert.That(DrawingProbe.FillOf(up[1])).IsEqualTo(Color.FromRgb(0xE1, 0xEA, 0xFE));
        await Assert.That(DrawingProbe.FillEndOf(up[1])).IsEqualTo(Color.FromRgb(0xBB, 0xCD, 0xF9));
        await Assert.That(DrawingProbe.FillOf(up[^1])).IsEqualTo(Color.FromRgb(0x4D, 0x61, 0x85));
        await Assert.That(DrawingProbe.BoundsOf(up[^1])).IsEqualTo(UpArrow);
        await Assert.That(placed.Count).IsEqualTo(1);
        await Assert.That(placed[0]).IsEqualTo(new(1, 0, 0, 1, Offset, Offset));
        await Assert.That(small.Count).IsEqualTo(ButtonDrawings);
        await Assert.That(Math.Abs(shrunk[0].M11 - SmallArrowScale)).IsLessThan(Tolerance);
    }

    /// <summary>Verifies the colors of a thumb in each state of each color scheme: the end of its fill, its inner frame line and its gripper.</summary>
    /// <param name="schemeName">The name of the color scheme.</param>
    /// <param name="state">The state: rest, hover or pressed.</param>
    /// <param name="fillEnd">The last color of the fill.</param>
    /// <param name="inner">The inner frame line.</param>
    /// <param name="gripper">The lines of the gripper.</param>
    /// <param name="gripperShadow">The shadows of the lines of the gripper.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(nameof(ThemeColor.NormalColor), Rest, "#FFB6CDFB", "#FFB4C8F6", "#FFEEF4FE", "#FF8CB0F8")]
    [Arguments(nameof(ThemeColor.NormalColor), Hover, "#FFCAE0FF", "#FFACCEFF", "#FFFCFDFF", "#FF9CC5FF")]
    [Arguments(nameof(ThemeColor.NormalColor), Pressed, "#FF98B0EE", "#FF838FDA", "#FFCFDDFD", "#FF839ED8")]
    [Arguments(nameof(ThemeColor.Homestead), Rest, "#FF95A775", "#FF8E997D", "#FFD0DFAC", "#FF8C9D73")]
    [Arguments(nameof(ThemeColor.Homestead), Hover, "#FFC3D096", "#FFBDCB96", "#FFEBF5D4", "#FFB6C68E")]
    [Arguments(nameof(ThemeColor.Homestead), Pressed, "#FF95AA72", "#FF7A8B63", "#FFB9D097", "#FF7A8B63")]
    [Arguments(nameof(ThemeColor.Metallic), Rest, "#FFC7C8D6", "#FFFFFFFF", "#FFFFFFFF", "#FF8E95A2")]
    [Arguments(nameof(ThemeColor.Metallic), Hover, "#FFC3C5D6", "#FFFFFFFF", "#FFFFFFFF", "#FF8E95A2")]
    [Arguments(nameof(ThemeColor.Metallic), Pressed, "#FFFFFFFF", "#FFFFFFFF", "#FFFFFFFF", "#FF8E95A2")]
    public async Task ThumbColorsFollowSchemeAndState(string schemeName, string state, string fillEnd, string inner, string gripper, string gripperShadow)
    {
        var chrome = Create(ScrollGlyph.VerticalGripper, schemeName, state);
        var drawings = DrawingProbe.Draw(chrome, BarThickness, ThumbLength);
        var frame = drawings.Count - (ThumbDrawings - FrameDrawings);

        await Assert.That(DrawingProbe.FillEndOf(drawings[frame - InnerLine])).IsEqualTo(Parse(fillEnd));
        await Assert.That(DrawingProbe.StrokeOf(drawings[frame - 1])).IsEqualTo(Parse(inner));
        await Assert.That(DrawingProbe.FillOf(drawings[frame])).IsEqualTo(Parse(gripper));
        await Assert.That(DrawingProbe.FillOf(drawings[frame + 1])).IsEqualTo(Parse(gripperShadow));
    }

    /// <summary>Verifies the colors of an arrow button in each state of each color scheme: the end of its fill, its inner frame line and its arrow.</summary>
    /// <param name="schemeName">The name of the color scheme.</param>
    /// <param name="state">The state: rest, hover or pressed.</param>
    /// <param name="fillEnd">The last color of the fill.</param>
    /// <param name="inner">The inner frame line.</param>
    /// <param name="arrow">The arrow.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(nameof(ThemeColor.NormalColor), Rest, "#FFBBCDF9", "#FFB4C8F6", "#FF4D6185")]
    [Arguments(nameof(ThemeColor.NormalColor), Hover, "#FFB9DAFB", "#FF98B1E4", "#FF4D6185")]
    [Arguments(nameof(ThemeColor.NormalColor), Pressed, "#FFD2DEEB", "#FF838FDA", "#FF4D6185")]
    [Arguments(nameof(ThemeColor.Homestead), Rest, "#FF95A775", "#FF8E997D", "#FFFFFFFF")]
    [Arguments(nameof(ThemeColor.Homestead), Pressed, "#FF95AA72", "#FF7A8B63", "#FFFFFFFF")]
    [Arguments(nameof(ThemeColor.Metallic), Rest, "#FFC7C8D6", "#FFFFFFFF", "#FF3F3D3D")]
    [Arguments(nameof(ThemeColor.Metallic), Hover, "#FFC3C5D6", "#FFFFFFFF", "#FF202020")]
    [Arguments(nameof(ThemeColor.Metallic), Pressed, "#FFFFFFFF", "#FFFFFFFF", "#FF202020")]
    public async Task ArrowButtonColorsFollowSchemeAndState(string schemeName, string state, string fillEnd, string inner, string arrow)
    {
        var drawings = DrawingProbe.Draw(Create(ScrollGlyph.LeftArrow, schemeName, state), BarThickness, BarThickness);

        await Assert.That(DrawingProbe.FillEndOf(drawings[^FrameDrawings])).IsEqualTo(Parse(fillEnd));
        await Assert.That(DrawingProbe.StrokeOf(drawings[^InnerLine])).IsEqualTo(Parse(inner));
        await Assert.That(DrawingProbe.FillOf(drawings[^1])).IsEqualTo(Parse(arrow));
    }

    /// <summary>Verifies the silver color scheme has no shadow, runs its fill down the middle and darkens its outer line with the state.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SilverDarkensItsOuterLine()
    {
        const string Scheme = nameof(ThemeColor.Metallic);
        var rest = DrawingProbe.Draw(Create(ScrollGlyph.HorizontalGripper, Scheme, Rest), ThumbLength, BarThickness);
        var hover = DrawingProbe.Draw(Create(ScrollGlyph.HorizontalGripper, Scheme, Hover), ThumbLength, BarThickness);
        var pressedThumb = DrawingProbe.Draw(Create(ScrollGlyph.HorizontalGripper, Scheme, Pressed), ThumbLength, BarThickness);
        var pressedButton = DrawingProbe.Draw(Create(ScrollGlyph.DownArrow, Scheme, Pressed), BarThickness, BarThickness);
        var borderless = Create(ScrollGlyph.HorizontalGripper, Scheme, Rest);
        borderless.HasOuterBorder = false;
        var hoverLine = Color.FromRgb(0x5B, 0x66, 0x65);

        await Assert.That(rest.Count).IsEqualTo(ThumbDrawings - 1);
        await Assert.That(DrawingProbe.StrokeOf(rest[0])).IsEqualTo(Color.FromRgb(0x94, 0x95, 0xA2));
        await Assert.That(((LinearGradientBrush)rest[0].Brush!).StartPoint).IsEqualTo(new(HalfOf(1), 0));
        await Assert.That(DrawingProbe.StrokeOf(hover[0])).IsEqualTo(hoverLine);
        await Assert.That(DrawingProbe.StrokeOf(pressedThumb[0])).IsEqualTo(Color.FromRgb(0x43, 0x48, 0x48));
        await Assert.That(DrawingProbe.StrokeOf(pressedButton[0])).IsEqualTo(hoverLine);
        await Assert.That(DrawingProbe.Draw(borderless, ThumbLength, BarThickness).Count).IsEqualTo(ThumbDrawings - 1);
    }

    /// <summary>Verifies a chrome without an outer border has no shadow and a single frame line, which then carries the fill.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WithoutOuterBorderTheInnerLineCarriesTheFill()
    {
        var chrome = Create(ScrollGlyph.HorizontalGripper);
        chrome.HasOuterBorder = false;
        var drawings = DrawingProbe.Draw(chrome, ThumbLength, BarThickness);

        await Assert.That(drawings.Count).IsEqualTo(ThumbDrawings - InnerLine);
        await Assert.That(DrawingProbe.BoundsOf(drawings[0])).IsEqualTo(BorderlessLine);
        await Assert.That(DrawingProbe.FillOf(drawings[0])).IsEqualTo(Color.FromRgb(0xC9, 0xD8, 0xFC));
        await Assert.That(DrawingProbe.StrokeOf(drawings[0])).IsEqualTo(Color.FromRgb(0xB4, 0xC8, 0xF6));
    }

    /// <summary>Verifies a disabled chrome is gray in every color scheme, with a gray shadow even in the silver one.</summary>
    /// <param name="schemeName">The name of the color scheme.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(nameof(ThemeColor.NormalColor))]
    [Arguments(nameof(ThemeColor.Homestead))]
    [Arguments(nameof(ThemeColor.Metallic))]
    public async Task DisabledIsGray(string schemeName)
    {
        var thumbChrome = Create(ScrollGlyph.HorizontalGripper, schemeName, Pressed);
        thumbChrome.IsEnabled = false;
        var arrowChrome = Create(ScrollGlyph.RightArrow, schemeName, Hover);
        arrowChrome.IsEnabled = false;
        var thumb = DrawingProbe.Draw(thumbChrome, ThumbLength, BarThickness);
        var arrow = DrawingProbe.Draw(arrowChrome, BarThickness, BarThickness);
        var gray = Color.FromRgb(0xC9, 0xC9, 0xC2);

        await Assert.That(thumb.Count).IsEqualTo(ThumbDrawings);
        await Assert.That(DrawingProbe.StrokeOf(thumb[0])).IsEqualTo(Color.FromArgb(0x00, 0xCC, 0xCC, 0xBA));
        await Assert.That(DrawingProbe.FillOf(thumb[1])).IsEqualTo(Color.FromRgb(0xF7, 0xF7, 0xF7));
        await Assert.That(DrawingProbe.FillEndOf(thumb[1])).IsEqualTo(Color.FromRgb(0xE3, 0xE3, 0xE3));
        await Assert.That(DrawingProbe.StrokeOf(thumb[1])).IsEqualTo(Colors.White);
        await Assert.That(DrawingProbe.StrokeOf(thumb[InnerLine])).IsEqualTo(Color.FromRgb(0xE8, 0xE8, 0xDF));
        await Assert.That(DrawingProbe.FillOf(thumb[FrameDrawings])).IsEqualTo(gray);
        await Assert.That(DrawingProbe.FillOf(thumb[FrameDrawings + 1])).IsEqualTo(Color.FromRgb(0xB9, 0xB9, 0xB2));
        await Assert.That(DrawingProbe.FillOf(arrow[^1])).IsEqualTo(gray);
    }

    /// <summary>Halves a value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Half of the value.</returns>
    private static double HalfOf(double value)
    {
        const double Two = 2;
        return value / Two;
    }

    /// <summary>Reads a color written as its alpha, red, green and blue bytes.</summary>
    /// <param name="text">The color, such as #FFE3D1B8.</param>
    /// <returns>The color.</returns>
    private static Color Parse(string text) => (Color)ColorConverter.ConvertFromString(text)!;

    /// <summary>Creates a chrome in the blue color scheme that shows a glyph.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <returns>The chrome.</returns>
    private static ScrollChrome Create(ScrollGlyph glyph)
    {
        var chrome = new ScrollChrome();
        ScrollChrome.SetScrollGlyph(chrome, glyph);
        return chrome;
    }

    /// <summary>Creates a chrome that shows a glyph in a color scheme and a state.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <param name="schemeName">The name of the color scheme.</param>
    /// <param name="state">The state: rest, hover or pressed. A pressed chrome is also under the pointer.</param>
    /// <returns>The chrome.</returns>
    private static ScrollChrome Create(ScrollGlyph glyph, string schemeName, string state)
    {
        var chrome = Create(glyph);
        chrome.ThemeColor = Enum.Parse<ThemeColor>(schemeName);
        chrome.RenderMouseOver = state != Rest;
        chrome.RenderPressed = state == Pressed;
        return chrome;
    }
}
