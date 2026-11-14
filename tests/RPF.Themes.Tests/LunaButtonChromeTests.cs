// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias luna;

using System.Windows.Controls;
using ButtonChrome = luna::Microsoft.Windows.Themes.ButtonChrome;
using ThemeColor = luna::Microsoft.Windows.Themes.ThemeColor;

namespace RPF.Themes.Tests;

/// <summary>Tests the Luna button chrome in its three color schemes.</summary>
public sealed class LunaButtonChromeTests
{
    /// <summary>The width of the arranged chrome.</summary>
    private const double Width = 80;

    /// <summary>The height of the arranged chrome.</summary>
    private const double Height = 24;

    /// <summary>The desired width of the test child.</summary>
    private const double ChildWidth = 30;

    /// <summary>The desired height of the test child.</summary>
    private const double ChildHeight = 12;

    /// <summary>The space the chrome takes from a dimension of its child.</summary>
    private const double Frame = 8;

    /// <summary>The space the chrome takes on one side of its child.</summary>
    private const double Side = 4;

    /// <summary>The inset of the middle of the outer highlight from the edge.</summary>
    private const double HighlightInset = 2.0 / 3.0;

    /// <summary>The thickness of the outer highlight.</summary>
    private const double HighlightThickness = 1.3333333333;

    /// <summary>The inset of the fill inside the outer highlight.</summary>
    private const double FillInset = 0.75;

    /// <summary>The width of the fill.</summary>
    private const double FillWidth = Width - FillInset - FillInset;

    /// <summary>The height of the fill.</summary>
    private const double FillHeight = Height - FillInset - FillInset;

    /// <summary>The inset of the shades from the edge of the chrome.</summary>
    private const double ShadeInset = 1.05;

    /// <summary>The depth of a shade.</summary>
    private const double ShadeDepth = 6;

    /// <summary>The width of the shades along the upper and the lower edge.</summary>
    private const double ShadeWidth = Width - ShadeInset - ShadeInset;

    /// <summary>The height of the shades along the left and the right edge.</summary>
    private const double ShadeHeight = Height - ShadeInset - ShadeInset;

    /// <summary>The inset of the middle of the border from the edge of the chrome.</summary>
    private const double BorderInset = 1.25;

    /// <summary>The inset of the middle of the ring from the edge of the chrome.</summary>
    private const double RingInset = FillInset + (4.0 / 3.0);

    /// <summary>The thickness of the ring.</summary>
    private const double RingThickness = 2.6666666667;

    /// <summary>The position of the ring among the drawings, counted from the end: it comes just before the border.</summary>
    private const int RingFromEnd = 2;

    /// <summary>The number of drawings of a button at rest: the outer highlight, the fill, two shades and the border.</summary>
    private const int RestDrawings = 5;

    /// <summary>The number of drawings of a pressed button: the outer highlight, the fill, three shades and the border.</summary>
    private const int PressedDrawings = 6;

    /// <summary>The number of drawings of a disabled button: the fill and the border.</summary>
    private const int DisabledDrawings = 2;

    /// <summary>The position of the shade along the right edge of a button at rest.</summary>
    private const int RightShade = 3;

    /// <summary>The position of the shade along the left edge of a pressed button.</summary>
    private const int PressedLeftShade = 4;

    /// <summary>A size with room for the outer highlight only.</summary>
    private const double HighlightOnly = 1.4;

    /// <summary>A size with room for the outer highlight and the fill only.</summary>
    private const double FillOnly = 2;

    /// <summary>A value that is no color scheme.</summary>
    private const int UnknownScheme = 3;

    /// <summary>The bounds of the fill of the arranged chrome.</summary>
    private static readonly Rect FillBounds = new(FillInset, FillInset, FillWidth, FillHeight);

    /// <summary>The bounds of the shade along the lower edge.</summary>
    private static readonly Rect BottomShadeBounds = new(ShadeInset, Height - ShadeInset - ShadeDepth, ShadeWidth, ShadeDepth);

    /// <summary>Verifies the defaults, that the child is centered inside the chrome and that values that are no color scheme are refused.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ChildIsCenteredInsideTheChrome()
    {
        var child = new Border { Width = ChildWidth, Height = ChildHeight };
        var chrome = new ButtonChrome { Child = child };
        chrome.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        chrome.Arrange(new(default, chrome.DesiredSize));
        var empty = new ButtonChrome();
        empty.Measure(new(Side, Height));

        await Assert.That(chrome.ThemeColor).IsEqualTo(ThemeColor.NormalColor);
        await Assert.That(chrome.Fill).IsNull();
        await Assert.That(chrome.BorderBrush).IsNull();
        await Assert.That(chrome.RenderDefaulted || chrome.RenderMouseOver || chrome.RenderPressed).IsFalse();
        await Assert.That(chrome.DesiredSize).IsEqualTo(new(ChildWidth + Frame, ChildHeight + Frame));
        await Assert.That(child.TranslatePoint(default, chrome)).IsEqualTo(new(Side, Side));
        await Assert.That(empty.DesiredSize).IsEqualTo(new(Side, Frame));
        await Assert.That(() => chrome.ThemeColor = (ThemeColor)UnknownScheme).Throws<ArgumentException>();
    }

    /// <summary>Verifies a button at rest: a soft outer highlight, its fill, shades along the lower and the right edge in the colors of the scheme, and a border.</summary>
    /// <param name="schemeName">The name of the color scheme.</param>
    /// <param name="bottomEnd">The last color of the shade along the lower edge.</param>
    /// <param name="rightEnd">The last color of the shade along the right edge.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(nameof(ThemeColor.NormalColor), "#35592F00", "#28592F00")]
    [Arguments(nameof(ThemeColor.Homestead), "#FFE3D1B8", "#FFE3D1B8")]
    [Arguments(nameof(ThemeColor.Metallic), "#FFE3D1B8", "#28592F00")]
    public async Task RestHasAHighlightAndTwoShades(string schemeName, string bottomEnd, string rightEnd)
    {
        var scheme = Enum.Parse<ThemeColor>(schemeName);
        var rest = DrawingProbe.Draw(new ButtonChrome { ThemeColor = scheme, Fill = Brushes.Green, BorderBrush = Brushes.Blue }, Width, Height);
        var bare = DrawingProbe.Draw(new ButtonChrome { ThemeColor = scheme }, Width, Height);

        await Assert.That(rest.Count).IsEqualTo(RestDrawings);
        await Assert.That(DrawingProbe.HasBounds(rest[0], new(HighlightInset, HighlightInset, Width - HighlightInset - HighlightInset, Height - HighlightInset - HighlightInset))).IsTrue();
        await Assert.That(DrawingProbe.StrokeOf(rest[0])).IsEqualTo(Color.FromArgb(0x20, 0x00, 0x00, 0x00));
        await Assert.That(rest[0].Pen!.Thickness).IsEqualTo(HighlightThickness);
        await Assert.That(rest[1].Brush).IsSameReferenceAs(Brushes.Green);
        await Assert.That(DrawingProbe.HasBounds(rest[1], FillBounds)).IsTrue();
        await Assert.That(DrawingProbe.HasBounds(rest[RightShade - 1], BottomShadeBounds)).IsTrue();
        await Assert.That(DrawingProbe.FillEndOf(rest[RightShade - 1])).IsEqualTo(Parse(bottomEnd));
        await Assert.That(DrawingProbe.HasBounds(rest[RightShade], new(Width - ShadeInset - ShadeDepth, ShadeInset, ShadeDepth, ShadeHeight))).IsTrue();
        await Assert.That(DrawingProbe.FillEndOf(rest[RightShade])).IsEqualTo(Parse(rightEnd));
        await Assert.That(rest[^1].Brush).IsNull();
        await Assert.That(DrawingProbe.StrokeOf(rest[^1])).IsEqualTo(Colors.Blue);
        await Assert.That(DrawingProbe.HasBounds(rest[^1], new(BorderInset, BorderInset, Width - BorderInset - BorderInset, Height - BorderInset - BorderInset))).IsTrue();
        await Assert.That(bare.Count).IsEqualTo(RestDrawings - RingFromEnd);
    }

    /// <summary>Verifies the ring of the button under the pointer, which wins over the ring of the default button, in the colors of the scheme.</summary>
    /// <param name="schemeName">The name of the color scheme.</param>
    /// <param name="hover">The first color of the ring under the pointer.</param>
    /// <param name="defaulted">The first color of the ring of the default button.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(nameof(ThemeColor.NormalColor), "#FFFFF0CF", "#FFCEE7FF")]
    [Arguments(nameof(ThemeColor.Homestead), "#FFFCC595", "#FFC2D18F")]
    [Arguments(nameof(ThemeColor.Metallic), "#FFFFF0CF", "#FFCEE7FF")]
    public async Task PointerAndDefaultStateAddARing(string schemeName, string hover, string defaulted)
    {
        var scheme = Enum.Parse<ThemeColor>(schemeName);
        var hovered = DrawingProbe.Draw(
            new ButtonChrome { ThemeColor = scheme, Fill = Brushes.Green, BorderBrush = Brushes.Blue, RenderMouseOver = true, RenderDefaulted = true },
            Width,
            Height);
        var defaultButton = DrawingProbe.Draw(new ButtonChrome { ThemeColor = scheme, Fill = Brushes.Green, BorderBrush = Brushes.Blue, RenderDefaulted = true }, Width, Height);
        var ring = new Rect(RingInset, RingInset, Width - RingInset - RingInset, Height - RingInset - RingInset);

        await Assert.That(hovered.Count).IsEqualTo(RestDrawings + 1);
        await Assert.That(DrawingProbe.HasBounds(hovered[^RingFromEnd], ring)).IsTrue();
        await Assert.That(DrawingProbe.StrokeOf(hovered[^RingFromEnd])).IsEqualTo(Parse(hover));
        await Assert.That(hovered[^RingFromEnd].Pen!.Thickness).IsEqualTo(RingThickness);
        await Assert.That(defaultButton.Count).IsEqualTo(RestDrawings + 1);
        await Assert.That(DrawingProbe.StrokeOf(defaultButton[^RingFromEnd])).IsEqualTo(Parse(defaulted));
    }

    /// <summary>Verifies that only the silver color scheme replaces the fill of the button under the pointer.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SilverHasAFillUnderThePointer()
    {
        var silver = DrawingProbe.Draw(new ButtonChrome { ThemeColor = ThemeColor.Metallic, Fill = Brushes.Green, RenderMouseOver = true }, Width, Height);
        var olive = DrawingProbe.Draw(new ButtonChrome { ThemeColor = ThemeColor.Homestead, Fill = Brushes.Green, RenderMouseOver = true }, Width, Height);

        await Assert.That(DrawingProbe.FillOf(silver[1])).IsEqualTo(Colors.White);
        await Assert.That(DrawingProbe.FillEndOf(silver[1])).IsEqualTo(Color.FromRgb(0xC6, 0xC5, 0xD7));
        await Assert.That(olive[1].Brush).IsSameReferenceAs(Brushes.Green);
    }

    /// <summary>Verifies a pressed button: the fill of the scheme, shadows along the upper and the left edge, a highlight along the lower one, and no ring.</summary>
    /// <param name="schemeName">The name of the color scheme.</param>
    /// <param name="fillStart">The first color of the fill.</param>
    /// <param name="fillEnd">The last color of the fill.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(nameof(ThemeColor.NormalColor), "#FFE6E6E0", "#FFE2E2DA")]
    [Arguments(nameof(ThemeColor.Homestead), "#FFEEE9D5", "#FFECE4CE")]
    [Arguments(nameof(ThemeColor.Metallic), "#FFB3B2C5", "#FFFFFFFF")]
    public async Task PressedSinks(string schemeName, string fillStart, string fillEnd)
    {
        var scheme = Enum.Parse<ThemeColor>(schemeName);
        var chrome = new ButtonChrome { ThemeColor = scheme, Fill = Brushes.Green, BorderBrush = Brushes.Blue, RenderPressed = true, RenderMouseOver = true, RenderDefaulted = true };
        var pressed = DrawingProbe.Draw(chrome, Width, Height);
        const int TopShade = 2;

        await Assert.That(pressed.Count).IsEqualTo(PressedDrawings);
        await Assert.That(DrawingProbe.FillOf(pressed[1])).IsEqualTo(Parse(fillStart));
        await Assert.That(DrawingProbe.FillEndOf(pressed[1])).IsEqualTo(Parse(fillEnd));
        await Assert.That(DrawingProbe.HasBounds(pressed[TopShade], new(ShadeInset, ShadeInset, ShadeWidth, ShadeDepth))).IsTrue();
        await Assert.That(DrawingProbe.FillOf(pressed[TopShade])).IsEqualTo(Color.FromRgb(0x97, 0x8B, 0x72));
        await Assert.That(DrawingProbe.HasBounds(pressed[PressedLeftShade - 1], BottomShadeBounds)).IsTrue();
        await Assert.That(DrawingProbe.FillEndOf(pressed[PressedLeftShade - 1])).IsEqualTo(Colors.White);
        await Assert.That(DrawingProbe.HasBounds(pressed[PressedLeftShade], new(ShadeInset, ShadeInset, ShadeDepth, ShadeHeight))).IsTrue();
        await Assert.That(DrawingProbe.FillOf(pressed[PressedLeftShade])).IsEqualTo(Color.FromRgb(0xAA, 0x9D, 0x87));
        await Assert.That(DrawingProbe.StrokeOf(pressed[^1])).IsEqualTo(Colors.Blue);
    }

    /// <summary>Verifies a disabled button is the plain fill and the gray border of the scheme, without highlight, shades or ring.</summary>
    /// <param name="schemeName">The name of the color scheme.</param>
    /// <param name="fill">The fill.</param>
    /// <param name="border">The border.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(nameof(ThemeColor.NormalColor), "#FFF5F4EA", "#FFC9C7BA")]
    [Arguments(nameof(ThemeColor.Homestead), "#FFF6F2E9", "#FFCAC4B8")]
    [Arguments(nameof(ThemeColor.Metallic), "#FFF1F1ED", "#FFC4C3BF")]
    public async Task DisabledIsPlain(string schemeName, string fill, string border)
    {
        var scheme = Enum.Parse<ThemeColor>(schemeName);
        var chrome = new ButtonChrome { ThemeColor = scheme, Fill = Brushes.Green, BorderBrush = Brushes.Blue, RenderMouseOver = true, RenderPressed = true, IsEnabled = false };
        var disabled = DrawingProbe.Draw(chrome, Width, Height);

        await Assert.That(disabled.Count).IsEqualTo(DisabledDrawings);
        await Assert.That(DrawingProbe.FillOf(disabled[0])).IsEqualTo(Parse(fill));
        await Assert.That(DrawingProbe.HasBounds(disabled[0], FillBounds)).IsTrue();
        await Assert.That(DrawingProbe.StrokeOf(disabled[1])).IsEqualTo(Parse(border));
    }

    /// <summary>Verifies that a chrome too small for a part leaves it out, and that the border follows a change of its brush or of the color scheme.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SmallChromesLeaveOutPartsAndTheBorderFollowsItsBrush()
    {
        var chrome = new ButtonChrome { Fill = Brushes.Green, BorderBrush = Brushes.Blue };
        var nothing = DrawingProbe.Draw(chrome, 1, 1);
        var highlight = DrawingProbe.Draw(chrome, HighlightOnly, HighlightOnly);
        var fill = DrawingProbe.Draw(chrome, FillOnly, FillOnly);
        chrome.BorderBrush = Brushes.Red;
        var red = DrawingProbe.Draw(chrome, Width, Height);
        chrome.BorderBrush = null;
        var borderless = DrawingProbe.Draw(chrome, Width, Height);

        await Assert.That(nothing).IsEmpty();
        await Assert.That(highlight.Count).IsEqualTo(1);
        await Assert.That(highlight[0].Brush).IsNull();
        await Assert.That(fill.Count).IsEqualTo(DisabledDrawings);
        await Assert.That(fill[1].Brush).IsSameReferenceAs(Brushes.Green);
        await Assert.That(DrawingProbe.StrokeOf(red[^1])).IsEqualTo(Colors.Red);
        await Assert.That(borderless.Count).IsEqualTo(RestDrawings - 1);
    }

    /// <summary>Reads a color written as its alpha, red, green and blue bytes.</summary>
    /// <param name="text">The color, such as #FFE3D1B8.</param>
    /// <returns>The color.</returns>
    private static Color Parse(string text) => (Color)ColorConverter.ConvertFromString(text)!;
}
