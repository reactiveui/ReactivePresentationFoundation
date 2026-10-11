// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias royale;

using BulletChrome = royale::Microsoft.Windows.Themes.BulletChrome;

namespace RPF.Themes.Tests;

/// <summary>Tests the Royale bullet chrome, which draws check boxes and radio buttons.</summary>
public sealed class RoyaleBulletChromeTests
{
    /// <summary>The size of a bullet with a border of one unit.</summary>
    private const double Size = 13;

    /// <summary>The size of a bullet with a border of two units.</summary>
    private const double ThickSize = 15;

    /// <summary>The thickness of the thick border.</summary>
    private const double Thick = 2;

    /// <summary>A size too small for a border.</summary>
    private const double Tiny = 4;

    /// <summary>The largest size of a radio button that shows no dot.</summary>
    private const double NoDotSize = 8;

    /// <summary>The thickness of the glow under the pointer.</summary>
    private const double GlowThickness = 2;

    /// <summary>The precision of the points of the check mark, which a stream geometry keeps in single precision.</summary>
    private const double PointPrecision = 1e-6;

    /// <summary>The number of drawings of an unchecked bullet: its fill and its border.</summary>
    private const int UncheckedDrawings = 2;

    /// <summary>The number of drawings of a bullet with a glyph or a glow: its fill, the addition and its border.</summary>
    private const int MarkedDrawings = 3;

    /// <summary>The fill of the arranged check box and, as its bounds, of the round face of the radio button.</summary>
    private static readonly Rect Face = new(1, 1, 11, 11);

    /// <summary>The middle of the border of the arranged bullet.</summary>
    private static readonly Rect BorderLine = new(0.5, 0.5, 12, 12);

    /// <summary>The middle of the glow of the arranged bullet.</summary>
    private static readonly Rect Glow = new(2, 2, 9, 9);

    /// <summary>The check mark, which is drawn for a bullet of thirteen units.</summary>
    private static readonly Rect CheckMark = new(3, 3, 7.1, 7.4);

    /// <summary>The indeterminate mark of the arranged check box.</summary>
    private static readonly Rect IndeterminateMark = new(3, 3, 7, 7);

    /// <summary>The dot of the arranged radio button.</summary>
    private static readonly Rect Dot = new(4, 4, 5, 5);

    /// <summary>The frame of a check box with a thick border.</summary>
    private static readonly Rect ThickFrame = new(0, 0, ThickSize, ThickSize);

    /// <summary>The border and the glyph of a disabled bullet.</summary>
    private static readonly Color Disabled = Color.FromRgb(0xCA, 0xC8, 0xBB);

    /// <summary>The check mark.</summary>
    private static readonly Color Green = Color.FromRgb(0x21, 0xA1, 0x21);

    /// <summary>The check mark and the indeterminate mark while pressed.</summary>
    private static readonly Color PressedGreen = Color.FromRgb(0x1A, 0x7E, 0x18);

    /// <summary>The indeterminate mark.</summary>
    private static readonly Color PaleGreen = Color.FromRgb(0x73, 0xC2, 0x73);

    /// <summary>The first color of the fill of a pressed bullet.</summary>
    private static readonly Color PressedStart = Color.FromRgb(0xB2, 0xB2, 0xA9);

    /// <summary>The last color of the fill of a pressed bullet.</summary>
    private static readonly Color PressedEnd = Color.FromRgb(0xEB, 0xEA, 0xDA);

    /// <summary>The first color of the glow of a check box.</summary>
    private static readonly Color CheckBoxGlow = Color.FromRgb(0xFF, 0xF0, 0xCF);

    /// <summary>The first color of the glow of a radio button.</summary>
    private static readonly Color RadioButtonGlow = Color.FromRgb(0xFE, 0xDF, 0x9C);

    /// <summary>The first color of the dot of a radio button.</summary>
    private static readonly Color DotStart = Color.FromRgb(0x60, 0xCF, 0x5D);

    /// <summary>The last color of the dot of a radio button.</summary>
    private static readonly Color DotEnd = Color.FromRgb(0x13, 0x92, 0x10);

    /// <summary>Verifies the property defaults.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultsMatchWpf()
    {
        var chrome = new BulletChrome();

        await Assert.That(chrome.Background).IsNull();
        await Assert.That(chrome.BorderBrush).IsNull();
        await Assert.That(chrome.BorderThickness).IsEqualTo(default(Thickness));
        await Assert.That(chrome.RenderMouseOver || chrome.RenderPressed || chrome.IsRound).IsFalse();
        await Assert.That(chrome.IsChecked).IsFalse();
    }

    /// <summary>Verifies that a bullet asks for a box of eleven units plus its border, and that a radio button always has a border of one unit.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MeasureAddsTheBorderToTheBox()
    {
        var plain = new BulletChrome { BorderThickness = new(1) };
        var thick = new BulletChrome { BorderThickness = new(Thick) };
        var round = new BulletChrome { BorderThickness = new(Thick), IsRound = true };
        var squeezed = new BulletChrome { BorderThickness = new(1) };
        plain.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        thick.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        round.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        squeezed.Measure(new(Tiny, Size));

        await Assert.That(plain.DesiredSize).IsEqualTo(new(Size, Size));
        await Assert.That(thick.DesiredSize).IsEqualTo(new(ThickSize, ThickSize));
        await Assert.That(round.DesiredSize).IsEqualTo(new(Size, Size));
        await Assert.That(squeezed.DesiredSize).IsEqualTo(new(Tiny, Size));
    }

    /// <summary>Verifies that an unchecked check box draws its fill inside a border line, and nothing without brushes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UncheckedBoxDrawsItsFillAndItsBorder()
    {
        var drawings = DrawingProbe.Draw(CreateBox(), Size, Size);
        var bare = DrawingProbe.Draw(new BulletChrome { BorderThickness = new(1) }, Size, Size);

        await Assert.That(drawings.Count).IsEqualTo(UncheckedDrawings);
        await Assert.That(DrawingProbe.BoundsOf(drawings[0])).IsEqualTo(Face);
        await Assert.That(DrawingProbe.FillOf(drawings[0])).IsEqualTo(Colors.Yellow);
        await Assert.That(DrawingProbe.BoundsOf(drawings[1])).IsEqualTo(BorderLine);
        await Assert.That(DrawingProbe.StrokeOf(drawings[1])).IsEqualTo(Colors.Blue);
        await Assert.That(drawings[1].Brush).IsNull();
        await Assert.That(bare).IsEmpty();
    }

    /// <summary>Verifies the check mark and the indeterminate mark, which darken while the box is pressed.</summary>
    /// <param name="isChecked">Whether the box is checked; null for the indeterminate state.</param>
    /// <param name="pressed">Whether the box is pressed.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(true, true)]
    [Arguments(null, false)]
    [Arguments(null, true)]
    public async Task BoxDrawsItsGlyph(bool? isChecked, bool pressed)
    {
        var chrome = CreateBox();
        chrome.IsChecked = isChecked;
        chrome.RenderPressed = pressed;
        var drawings = DrawingProbe.Draw(chrome, Size, Size);
        var rest = isChecked is null ? PaleGreen : Green;

        await Assert.That(drawings.Count).IsEqualTo(MarkedDrawings);
        await Assert.That(DrawingProbe.HasBounds(drawings[1], isChecked is null ? IndeterminateMark : CheckMark, PointPrecision)).IsTrue();
        await Assert.That(DrawingProbe.FillOf(drawings[1])).IsEqualTo(pressed ? PressedGreen : rest);
        await Assert.That(drawings[1].Pen).IsNull();
        await Assert.That(DrawingProbe.FillOf(drawings[0])).IsEqualTo(pressed ? PressedStart : Colors.Yellow);
        await Assert.That(DrawingProbe.FillEndOf(drawings[0])).IsEqualTo(pressed ? PressedEnd : Colors.Yellow);
        await Assert.That(DrawingProbe.TransformsOf(chrome)).IsEmpty();
    }

    /// <summary>Verifies the glow under the pointer, which a pressed or a disabled bullet does not show.</summary>
    /// <param name="round">Whether the bullet is a radio button.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PointerAddsAGlow(bool round)
    {
        var hover = CreateBox();
        hover.IsRound = round;
        hover.RenderMouseOver = true;
        var pressed = CreateBox();
        pressed.IsRound = round;
        pressed.RenderMouseOver = true;
        pressed.RenderPressed = true;
        var disabled = CreateBox();
        disabled.IsRound = round;
        disabled.RenderMouseOver = true;
        disabled.IsEnabled = false;
        var drawings = DrawingProbe.Draw(hover, Size, Size);

        await Assert.That(drawings.Count).IsEqualTo(MarkedDrawings);
        await Assert.That(DrawingProbe.HasBounds(drawings[1], Glow)).IsTrue();
        await Assert.That(DrawingProbe.StrokeOf(drawings[1])).IsEqualTo(round ? RadioButtonGlow : CheckBoxGlow);
        await Assert.That(drawings[1].Pen!.Thickness).IsEqualTo(GlowThickness);
        await Assert.That(DrawingProbe.Draw(pressed, Size, Size).Count).IsEqualTo(UncheckedDrawings);
        await Assert.That(DrawingProbe.Draw(disabled, Size, Size).Count).IsEqualTo(UncheckedDrawings);
    }

    /// <summary>Verifies that a disabled bullet is white with a gray border and a gray glyph, whatever its brushes are.</summary>
    /// <param name="round">Whether the bullet is a radio button.</param>
    /// <param name="isChecked">Whether the bullet is checked; null for the indeterminate state.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(false, true)]
    [Arguments(false, null)]
    [Arguments(true, true)]
    [Arguments(true, null)]
    public async Task DisabledBulletIsGray(bool round, bool? isChecked)
    {
        var chrome = CreateBox();
        chrome.IsRound = round;
        chrome.IsChecked = isChecked;
        chrome.IsEnabled = false;
        var drawings = DrawingProbe.Draw(chrome, Size, Size);
        var cleared = CreateBox();
        cleared.IsRound = round;
        cleared.IsEnabled = false;

        await Assert.That(drawings.Count).IsEqualTo(MarkedDrawings);
        await Assert.That(DrawingProbe.FillOf(drawings[0])).IsEqualTo(Colors.White);
        await Assert.That(DrawingProbe.FillOf(drawings[1])).IsEqualTo(Disabled);
        await Assert.That(DrawingProbe.StrokeOf(drawings[^1])).IsEqualTo(Disabled);
        await Assert.That(DrawingProbe.Draw(cleared, Size, Size).Count).IsEqualTo(UncheckedDrawings);
    }

    /// <summary>Verifies that a border that is not one unit thick is filled as a frame and moves the check mark into the box.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ThickBorderIsAFrameAndMovesTheCheckMark()
    {
        var chrome = CreateBox();
        chrome.BorderThickness = new(Thick);
        chrome.IsChecked = true;
        var drawings = DrawingProbe.Draw(chrome, ThickSize, ThickSize);
        var transforms = DrawingProbe.TransformsOf(chrome);
        chrome.IsEnabled = false;
        var disabled = DrawingProbe.Draw(chrome, ThickSize, ThickSize);

        await Assert.That(drawings.Count).IsEqualTo(MarkedDrawings);
        await Assert.That(DrawingProbe.BoundsOf(drawings[^1])).IsEqualTo(ThickFrame);
        await Assert.That(DrawingProbe.FillOf(drawings[^1])).IsEqualTo(Colors.Blue);
        await Assert.That(drawings[^1].Pen).IsNull();
        await Assert.That(DrawingProbe.HasBounds(drawings[1], CheckMark, PointPrecision)).IsTrue();
        await Assert.That(transforms.Count).IsEqualTo(1);
        await Assert.That(transforms[0]).IsEqualTo(new(1, 0, 0, 1, 1, 1));
        await Assert.That(DrawingProbe.FillOf(disabled[^1])).IsEqualTo(Disabled);
    }

    /// <summary>Verifies that the check mark is mirrored in a right to left layout.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CheckMarkIsMirroredRightToLeft()
    {
        var chrome = CreateBox();
        chrome.IsChecked = true;
        chrome.FlowDirection = FlowDirection.RightToLeft;
        var drawings = DrawingProbe.Draw(chrome, Size, Size);
        var transforms = DrawingProbe.TransformsOf(chrome);

        await Assert.That(drawings.Count).IsEqualTo(MarkedDrawings);
        await Assert.That(transforms.Count).IsEqualTo(1);
        await Assert.That(transforms[0]).IsEqualTo(new(-1, 0, 0, 1, Size, 0));
    }

    /// <summary>Verifies the round face, the dot and the round border of a radio button; only a checked one has a dot.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RadioButtonDrawsARoundFaceAndADot()
    {
        var chrome = CreateBox();
        chrome.IsRound = true;
        chrome.BorderThickness = new(Thick);
        chrome.IsChecked = true;
        var drawings = DrawingProbe.Draw(chrome, Size, Size);
        chrome.IsChecked = null;
        var indeterminate = DrawingProbe.Draw(chrome, Size, Size);

        await Assert.That(drawings.Count).IsEqualTo(MarkedDrawings);
        await Assert.That(drawings[0].Geometry).IsTypeOf<EllipseGeometry>();
        await Assert.That(DrawingProbe.HasBounds(drawings[0], Face)).IsTrue();
        await Assert.That(DrawingProbe.HasBounds(drawings[1], Dot)).IsTrue();
        await Assert.That(DrawingProbe.FillOf(drawings[1])).IsEqualTo(DotStart);
        await Assert.That(DrawingProbe.FillEndOf(drawings[1])).IsEqualTo(DotEnd);
        await Assert.That(DrawingProbe.HasBounds(drawings[^1], BorderLine)).IsTrue();
        await Assert.That(DrawingProbe.StrokeOf(drawings[^1])).IsEqualTo(Colors.Blue);
        await Assert.That(indeterminate.Count).IsEqualTo(UncheckedDrawings);
    }

    /// <summary>Verifies that parts that do not fit are left out: the border below five units, the dot up to eight.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SmallBulletsLeaveOutWhatDoesNotFit()
    {
        var box = CreateBox();
        box.IsChecked = true;
        var radio = CreateBox();
        radio.IsRound = true;
        radio.IsChecked = true;
        var tinyRadio = DrawingProbe.Draw(radio, Tiny, Tiny);
        var smallRadio = DrawingProbe.Draw(radio, NoDotSize, NoDotSize);

        await Assert.That(DrawingProbe.Draw(box, Tiny, Tiny)).IsEmpty();
        await Assert.That(tinyRadio.Count).IsEqualTo(1);
        await Assert.That(DrawingProbe.FillOf(tinyRadio[0])).IsEqualTo(Colors.Yellow);
        await Assert.That(smallRadio.Count).IsEqualTo(UncheckedDrawings);
    }

    /// <summary>Verifies that the border follows a change of the border brush.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BorderFollowsItsBrush()
    {
        var chrome = CreateBox();
        var before = DrawingProbe.Draw(chrome, Size, Size);
        chrome.BorderBrush = Brushes.Red;
        var after = DrawingProbe.Draw(chrome, Size, Size);
        chrome.BorderBrush = null;
        var without = DrawingProbe.Draw(chrome, Size, Size);

        await Assert.That(DrawingProbe.StrokeOf(before[^1])).IsEqualTo(Colors.Blue);
        await Assert.That(DrawingProbe.StrokeOf(after[^1])).IsEqualTo(Colors.Red);
        await Assert.That(without.Count).IsEqualTo(1);
    }

    /// <summary>Creates an unchecked check box with a yellow fill and a blue border of one unit.</summary>
    /// <returns>The chrome.</returns>
    private static BulletChrome CreateBox() => new() { Background = Brushes.Yellow, BorderBrush = Brushes.Blue, BorderThickness = new(1) };
}
