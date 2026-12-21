// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks TrueType subsetting and system font enumeration.</summary>
public sealed class GlyphTypefaceSubsetTests
{
    /// <summary>The glyph kept by the subset tests.</summary>
    private const ushort KeptGlyph = 1;

    /// <summary>The expected glyph count after trailing glyphs are dropped.</summary>
    private const int KeptGlyphCount = 2;

    /// <summary>A glyph index outside the controlled font.</summary>
    private const ushort MissingGlyph = 200;

    /// <summary>The rendering size used to compare outlines.</summary>
    private const double OutlineSize = 100;

    /// <summary>A subset is a loadable font that keeps the requested glyph's metrics and outline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubsetKeepsRequestedGlyph()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var original = new GlyphTypeface(fixture.Uri);

        var subset = original.ComputeSubset([KeptGlyph]);
        var copy = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(subset).Uri);

        await Assert.That(copy.GlyphCount).IsEqualTo(KeptGlyphCount);
        await Assert.That(copy.AdvanceWidths[KeptGlyph]).IsEqualTo(original.AdvanceWidths[KeptGlyph]);
        await Assert.That(copy.GetGlyphOutline(KeptGlyph, OutlineSize, OutlineSize).Bounds)
            .IsEqualTo(original.GetGlyphOutline(KeptGlyph, OutlineSize, OutlineSize).Bounds);
    }

    /// <summary>Invalid glyph collections are rejected before any font data is read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubsetRejectsInvalidGlyphs()
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture().Uri);

        await Assert.That(() => face.ComputeSubset(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => face.ComputeSubset([])).ThrowsExactly<ArgumentException>();
        await Assert.That(() => face.ComputeSubset([MissingGlyph])).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => new GlyphTypeface().ComputeSubset([KeptGlyph])).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>System typefaces describe the listed system families and the lists never repeat a family.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemFontsAreConsistent()
    {
        var families = Fonts.SystemFontFamilies;
        var typefaces = Fonts.SystemTypefaces;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var family in families)
        {
            await Assert.That(seen.Add(family.Source)).IsTrue().Because($"The system catalog must list '{family.Source}' only once.");
        }

        foreach (var typeface in typefaces)
        {
            await Assert.That(seen.Contains(typeface.FontFamily.Source)).IsTrue();
        }

        await Assert.That(typefaces.Count >= families.Count).IsTrue();
    }
}
