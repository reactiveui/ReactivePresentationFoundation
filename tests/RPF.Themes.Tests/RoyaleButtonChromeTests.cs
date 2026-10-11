// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias royale;

using System.Windows.Controls;
using ButtonChrome = royale::Microsoft.Windows.Themes.ButtonChrome;

namespace RPF.Themes.Tests;

/// <summary>Tests the Royale button chrome.</summary>
public sealed class RoyaleButtonChromeTests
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

    /// <summary>The inset of the shades from the edge.</summary>
    private const double ShadeInset = 0.3;

    /// <summary>The depth of a shade.</summary>
    private const double ShadeDepth = 6;

    /// <summary>The height of the shades along the left and the right edge.</summary>
    private const double ShadeHeight = Height - ShadeInset - ShadeInset;

    /// <summary>The width of the shades along the upper and the lower edge.</summary>
    private const double ShadeWidth = Width - ShadeInset - ShadeInset;

    /// <summary>The middle of a border of one unit.</summary>
    private const double HalfLine = 0.5;

    /// <summary>The position of the ring among the drawings, counted from the end: it comes just before the border.</summary>
    private const int RingFromEnd = 2;

    /// <summary>The inset of the middle of the ring from the edge.</summary>
    private const double RingInset = 4.0 / 3.0;

    /// <summary>The thickness of the ring.</summary>
    private const double RingThickness = 2.6666666667;

    /// <summary>The number of drawings of a button at rest: the fill, three shades and the border.</summary>
    private const int RestDrawings = 5;

    /// <summary>The number of drawings of a disabled button: the fill and the border.</summary>
    private const int DisabledDrawings = 2;

    /// <summary>The number of shades of a button at rest.</summary>
    private const int Shades = 3;

    /// <summary>A size too small for anything but the fill.</summary>
    private const double Tiny = 0.5;

    /// <summary>Verifies the defaults and that the child is centered inside the chrome.</summary>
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

        await Assert.That(chrome.Fill).IsNull();
        await Assert.That(chrome.BorderBrush).IsNull();
        await Assert.That(chrome.RenderDefaulted || chrome.RenderMouseOver || chrome.RenderPressed).IsFalse();
        await Assert.That(chrome.DesiredSize).IsEqualTo(new(ChildWidth + Frame, ChildHeight + Frame));
        await Assert.That(child.TranslatePoint(default, chrome)).IsEqualTo(new(Side, Side));
        await Assert.That(empty.DesiredSize).IsEqualTo(new(Side, Frame));
    }

    /// <summary>Verifies a button at rest is its fill, shades along three edges and a border, and the pointer or the default state adds a ring.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RestHasShadesAndStatesAddARing()
    {
        var rest = DrawingProbe.Draw(new ButtonChrome { Fill = Brushes.Green, BorderBrush = Brushes.Blue }, Width, Height);
        var hovered = DrawingProbe.Draw(new ButtonChrome { Fill = Brushes.Green, BorderBrush = Brushes.Blue, RenderMouseOver = true, RenderDefaulted = true }, Width, Height);
        var defaulted = DrawingProbe.Draw(new ButtonChrome { Fill = Brushes.Green, BorderBrush = Brushes.Blue, RenderDefaulted = true }, Width, Height);
        var bare = DrawingProbe.Draw(new ButtonChrome(), Width, Height);
        var tiny = DrawingProbe.Draw(new ButtonChrome { Fill = Brushes.Green, BorderBrush = Brushes.Blue }, Tiny, Tiny);
        var ring = new Rect(RingInset, RingInset, Width - RingInset - RingInset, Height - RingInset - RingInset);

        await Assert.That(rest.Count).IsEqualTo(RestDrawings);
        await Assert.That(rest[0].Brush).IsSameReferenceAs(Brushes.Green);
        await Assert.That(DrawingProbe.BoundsOf(rest[0])).IsEqualTo(new(0, 0, Width, Height));
        await Assert.That(DrawingProbe.HasBounds(rest[1], new(ShadeInset, Height - ShadeInset - ShadeDepth, ShadeWidth, ShadeDepth))).IsTrue();
        await Assert.That(DrawingProbe.FillEndOf(rest[1])).IsEqualTo(Color.FromArgb(0x35, 0x59, 0x2F, 0x00));
        await Assert.That(DrawingProbe.HasBounds(rest[Shades - 1], new(ShadeInset, ShadeInset, ShadeDepth, ShadeHeight))).IsTrue();
        await Assert.That(DrawingProbe.HasBounds(rest[Shades], new(Width - ShadeInset - ShadeDepth, ShadeInset, ShadeDepth, ShadeHeight))).IsTrue();
        await Assert.That(rest[^1].Brush).IsNull();
        await Assert.That(DrawingProbe.StrokeOf(rest[^1])).IsEqualTo(Colors.Blue);
        await Assert.That(DrawingProbe.BoundsOf(rest[^1])).IsEqualTo(new(HalfLine, HalfLine, Width - 1, Height - 1));
        await Assert.That(hovered.Count).IsEqualTo(RestDrawings + 1);
        await Assert.That(DrawingProbe.HasBounds(hovered[^RingFromEnd], ring)).IsTrue();
        await Assert.That(DrawingProbe.StrokeOf(hovered[^RingFromEnd])).IsEqualTo(Color.FromRgb(0xFF, 0xF0, 0xCF));
        await Assert.That(hovered[^RingFromEnd].Pen!.Thickness).IsEqualTo(RingThickness);
        await Assert.That(DrawingProbe.StrokeOf(defaulted[^RingFromEnd])).IsEqualTo(Color.FromRgb(0xCE, 0xE7, 0xFF));
        await Assert.That(bare.Count).IsEqualTo(Shades);
        await Assert.That(tiny.Count).IsEqualTo(1);
    }

    /// <summary>Verifies a pressed button has its own fill and shadows and no ring, and a disabled button is white with a gray border.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PressedSinksAndDisabledIsPlain()
    {
        var pressed = DrawingProbe.Draw(new ButtonChrome { Fill = Brushes.Green, BorderBrush = Brushes.Blue, RenderPressed = true, RenderMouseOver = true }, Width, Height);
        var disabled = DrawingProbe.Draw(new ButtonChrome { Fill = Brushes.Green, BorderBrush = Brushes.Blue, RenderMouseOver = true, IsEnabled = false }, Width, Height);

        await Assert.That(pressed.Count).IsEqualTo(RestDrawings);
        await Assert.That(DrawingProbe.FillOf(pressed[0])).IsEqualTo(Colors.White);
        await Assert.That(DrawingProbe.FillEndOf(pressed[0])).IsEqualTo(Color.FromRgb(0xA6, 0xB8, 0xCF));
        await Assert.That(DrawingProbe.HasBounds(pressed[1], new(ShadeInset, ShadeInset, ShadeWidth, ShadeDepth))).IsTrue();
        await Assert.That(DrawingProbe.FillOf(pressed[1])).IsEqualTo(Color.FromRgb(0x97, 0x8B, 0x72));
        await Assert.That(DrawingProbe.FillEndOf(pressed[Shades - 1])).IsEqualTo(Colors.White);
        await Assert.That(DrawingProbe.FillOf(pressed[Shades])).IsEqualTo(Color.FromRgb(0xAA, 0x9D, 0x87));
        await Assert.That(DrawingProbe.StrokeOf(pressed[^1])).IsEqualTo(Colors.Blue);
        await Assert.That(disabled.Count).IsEqualTo(DisabledDrawings);
        await Assert.That(disabled[0].Brush).IsSameReferenceAs(Brushes.White);
        await Assert.That(DrawingProbe.StrokeOf(disabled[1])).IsEqualTo(Color.FromRgb(0xC6, 0xC5, 0xC9));
    }
}
