// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TUnit.Core.Executors;

namespace TextTrimmingOracle;

/// <summary>Distinguishes native space glyph substitution from its layout advance.</summary>
[STAThreadExecutor]
public sealed class IdeographicSpaceTests
{
    /// <summary>The shared requested native font.</summary>
    private const string FontName = "Consolas";

    /// <summary>Checks normalized space glyphs retain the original ideographic advance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IdeographicSpaceUsesFullEmAdvance()
    {
        const double FontSize = 20;
        const double Extent = 1000;
        var target = new TextBlock { Text = "\u3000", FontFamily = new(FontName), FontSize = FontSize };
        target.Measure(new(Extent, Extent));
        target.Arrange(new(0, 0, Extent, Extent));
        target.UpdateLayout();
        var glyphs = Glyphs(VisualTreeHelper.GetDrawing(target));
        await Assert.That(glyphs.Count).IsEqualTo(1);
        await Assert.That(glyphs[0].Characters.Count).IsEqualTo(1);
        await Assert.That(glyphs[0].Characters[0]).IsEqualTo(' ');
        await Assert.That(glyphs[0].AdvanceWidths[0]).IsEqualTo(FontSize);
        var ordinary = new FormattedText(" ", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(FontName), FontSize, Brushes.Black, 1);
        await Assert.That(glyphs[0].AdvanceWidths[0]).IsGreaterThan(ordinary.WidthIncludingTrailingWhitespace);
    }

    /// <summary>Checks collapsing retains the wide advance before the synthetic symbol.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IdeographicSpacePreservesTrimmingPlacement()
    {
        const double FontSize = 20;
        const double Extent = 1000;
        const double Tolerance = 0.1;
        var face = new Typeface(FontName);
        var prefix = new FormattedText("A\u3000B", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, FontSize, Brushes.Black, 1);
        var symbol = new FormattedText("…", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, FontSize, Brushes.Black, 1);
        var width = prefix.WidthIncludingTrailingWhitespace + symbol.WidthIncludingTrailingWhitespace + Tolerance;
        var target = new TextBlock { Text = "A\u3000BCDEFG", FontFamily = face.FontFamily, FontSize = FontSize, TextTrimming = TextTrimming.CharacterEllipsis };
        target.Measure(new(width, Extent));
        target.Arrange(new(0, 0, width, Extent));
        target.UpdateLayout();
        var glyphs = Glyphs(VisualTreeHelper.GetDrawing(target));
        var last = glyphs[^1];
        await Assert.That(last.Characters[0]).IsEqualTo('…');
        await Assert.That(last.BaselineOrigin.X).IsEqualTo(prefix.WidthIncludingTrailingWhitespace);
    }

    /// <summary>Collects native positioned glyph runs.</summary>
    /// <param name="drawing">The retained native drawing.</param>
    /// <returns>The positioned runs.</returns>
    private static List<GlyphRun> Glyphs(Drawing? drawing)
    {
        List<GlyphRun> result = [];
        if (drawing is GlyphRunDrawing glyph)
        {
            result.Add(glyph.GlyphRun);
        }
        else if (drawing is DrawingGroup group)
        {
            foreach (var child in group.Children)
            {
                result.AddRange(Glyphs(child));
            }
        }

        return result;
    }
}
