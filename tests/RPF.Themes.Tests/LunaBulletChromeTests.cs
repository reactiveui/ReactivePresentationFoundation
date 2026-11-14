// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias luna;

using BulletChrome = luna::Microsoft.Windows.Themes.BulletChrome;

namespace RPF.Themes.Tests;

/// <summary>Tests the Luna bullet chrome, which shares its source with the Royale one.</summary>
public sealed class LunaBulletChromeTests
{
    /// <summary>The size of a bullet with a border of one unit.</summary>
    private const double Size = 13;

    /// <summary>The precision of the points of the check mark, which a stream geometry keeps in single precision.</summary>
    private const double PointPrecision = 1e-6;

    /// <summary>The number of drawings of a checked bullet under the pointer: its fill, the glow, the glyph and its border.</summary>
    private const int HoverCheckedDrawings = 4;

    /// <summary>The check mark, which is drawn for a bullet of thirteen units.</summary>
    private static readonly Rect CheckMark = new(3, 3, 7.1, 7.4);

    /// <summary>The dot of the arranged radio button.</summary>
    private static readonly Rect Dot = new(4, 4, 5, 5);

    /// <summary>The check mark.</summary>
    private static readonly Color Green = Color.FromRgb(0x21, 0xA1, 0x21);

    /// <summary>The first color of the dot of a radio button.</summary>
    private static readonly Color DotStart = Color.FromRgb(0x60, 0xCF, 0x5D);

    /// <summary>Verifies that the dependency properties are owned by the Luna chrome and share the identity of the control properties.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesShareTheControlProperties()
    {
        await Assert.That(BulletChrome.BackgroundProperty).IsSameReferenceAs(System.Windows.Controls.Control.BackgroundProperty);
        await Assert.That(BulletChrome.BorderBrushProperty).IsSameReferenceAs(System.Windows.Controls.Border.BorderBrushProperty);
        await Assert.That(BulletChrome.BorderThicknessProperty).IsSameReferenceAs(System.Windows.Controls.Border.BorderThicknessProperty);
        await Assert.That(BulletChrome.IsCheckedProperty.OwnerType).IsEqualTo(typeof(BulletChrome));
        await Assert.That(BulletChrome.IsCheckedProperty.PropertyType).IsEqualTo(typeof(bool?));
    }

    /// <summary>Verifies the order a checked bullet under the pointer is drawn in: the fill, the glow, the glyph, the border.</summary>
    /// <param name="round">Whether the bullet is a radio button.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CheckedBulletUnderThePointerDrawsFourLayers(bool round)
    {
        var chrome = new BulletChrome
        {
            Background = Brushes.Yellow,
            BorderBrush = Brushes.Blue,
            BorderThickness = new(1),
            IsChecked = true,
            IsRound = round,
            RenderMouseOver = true,
        };
        var drawings = DrawingProbe.Draw(chrome, Size, Size);
        const int Glyph = 2;

        await Assert.That(drawings.Count).IsEqualTo(HoverCheckedDrawings);
        await Assert.That(DrawingProbe.FillOf(drawings[0])).IsEqualTo(Colors.Yellow);
        await Assert.That(drawings[1].Brush).IsNull();
        await Assert.That(DrawingProbe.HasBounds(drawings[Glyph], round ? Dot : CheckMark, PointPrecision)).IsTrue();
        await Assert.That(DrawingProbe.FillOf(drawings[Glyph])).IsEqualTo(round ? DotStart : Green);
        await Assert.That(DrawingProbe.StrokeOf(drawings[^1])).IsEqualTo(Colors.Blue);
    }
}
