// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the character maps that formats other than 4, 12 and 13 describe, and fonts without a usable map.</summary>
public sealed class GlyphTypefaceCmapFormatTests
{
    /// <summary>The design units per em of the test fonts.</summary>
    private const int UnitsPerEm = 1000;

    /// <summary>The character code of the first mapped character.</summary>
    private const int FirstCode = 0x41;

    /// <summary>The number of glyphs of the test fonts.</summary>
    private const int GlyphCount = 4;

    /// <summary>The first glyph that a map assigns.</summary>
    private const int FirstGlyph = 1;

    /// <summary>The second glyph that a map assigns.</summary>
    private const int SecondGlyph = 2;

    /// <summary>The third glyph that a map assigns.</summary>
    private const int ThirdGlyph = 3;

    /// <summary>The advance width of the first glyph, in design units.</summary>
    private const int FirstAdvance = 500;

    /// <summary>The Unicode platform encoding of the Basic Multilingual Plane.</summary>
    private const int UnicodeBmpEncoding = 3;

    /// <summary>The Unicode platform encoding of the full repertoire.</summary>
    private const int UnicodeFullEncoding = 4;

    /// <summary>The Windows encoding of Unicode text.</summary>
    private const int WindowsUnicodeEncoding = 1;

    /// <summary>The Unicode platform encoding of variation sequences.</summary>
    private const int VariationEncoding = 5;

    /// <summary>The number of the cmap subtable format of variation sequences.</summary>
    private const byte VariationSelectorFormat = 14;

    /// <summary>A format 6 map of a Windows Unicode record maps a short range of characters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TrimmedTableMapsItsRange()
    {
        var face = Open(SyntheticSfnt.Cmap((SyntheticSfnt.WindowsPlatform, WindowsUnicodeEncoding, SyntheticSfnt.CmapFormat6(FirstCode, FirstGlyph, SecondGlyph, ThirdGlyph))));

        await Assert.That(face.CharacterToGlyphMap[FirstCode]).IsEqualTo(FirstGlyph);
        await Assert.That(face.CharacterToGlyphMap[FirstCode + SecondGlyph]).IsEqualTo(ThirdGlyph);
        await Assert.That(face.CharacterToGlyphMap.ContainsKey(FirstCode + ThirdGlyph)).IsFalse();
    }

    /// <summary>A format 10 map of the Unicode platform maps characters beyond the Basic Multilingual Plane.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TrimmedArrayMapsSupplementaryCharacters()
    {
        const int supplementary = 0x1F600;
        var map = SyntheticSfnt.CmapFormat10(supplementary, SecondGlyph, 0, ThirdGlyph);
        var face = Open(SyntheticSfnt.Cmap((SyntheticSfnt.UnicodePlatform, UnicodeFullEncoding, map)));

        await Assert.That(face.CharacterToGlyphMap[supplementary]).IsEqualTo(SecondGlyph);
        await Assert.That(face.CharacterToGlyphMap[supplementary + SecondGlyph]).IsEqualTo(ThirdGlyph);
        await Assert.That(face.CharacterToGlyphMap.ContainsKey(supplementary + 1)).IsFalse();
    }

    /// <summary>A font with only a Macintosh Roman map maps the Unicode characters of the Roman codes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MacintoshRomanMapIsConvertedToUnicode()
    {
        const int romanEAcute = 0x8E;
        const int unicodeEAcute = 0xE9;
        var map = SyntheticSfnt.CmapFormat0(new Dictionary<int, int> { [FirstCode] = FirstGlyph, [romanEAcute] = SecondGlyph });
        var face = Open(SyntheticSfnt.Cmap((SyntheticSfnt.MacintoshPlatform, 0, map)));

        await Assert.That(face.CharacterToGlyphMap[FirstCode]).IsEqualTo(FirstGlyph);
        await Assert.That(face.CharacterToGlyphMap[unicodeEAcute]).IsEqualTo(SecondGlyph);
        await Assert.That(face.CharacterToGlyphMap.ContainsKey(romanEAcute)).IsFalse();
    }

    /// <summary>A font without a cmap table opens with an empty character map.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontWithoutCmapHasAnEmptyCharacterMap()
    {
        var face = Open(null);

        await Assert.That(face.CharacterToGlyphMap.Count).IsEqualTo(0);
        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(face.AdvanceWidths[FirstGlyph]).IsEqualTo((double)FirstAdvance / UnitsPerEm);
    }

    /// <summary>A font whose only map has a format that maps no characters opens with an empty character map.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontWithOnlyAVariationSelectorMapHasAnEmptyCharacterMap()
    {
        byte[] subtable = [0, VariationSelectorFormat, 0, 0, 0, 1, 0, 0, 0, 0];
        var face = Open(SyntheticSfnt.Cmap((SyntheticSfnt.UnicodePlatform, VariationEncoding, subtable)));

        await Assert.That(face.CharacterToGlyphMap.Count).IsEqualTo(0);
    }

    /// <summary>A format 6 map of the Unicode platform serves the same characters as one of the Windows platform.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnicodePlatformTrimmedTableMapsItsRange()
    {
        var face = Open(SyntheticSfnt.Cmap((SyntheticSfnt.UnicodePlatform, UnicodeBmpEncoding, SyntheticSfnt.CmapFormat6(FirstCode, FirstGlyph))));

        await Assert.That(face.CharacterToGlyphMap[FirstCode]).IsEqualTo(FirstGlyph);
    }

    /// <summary>Opens a font with four glyphs and the given character map.</summary>
    /// <param name="cmap">The cmap table, or null for none.</param>
    /// <returns>The glyph typeface.</returns>
    private static GlyphTypeface Open(byte[]? cmap)
    {
        const int ascent = 800;
        const int descent = -200;
        const int secondAdvance = 600;
        const int thirdAdvance = 700;
        var tables = new List<(uint Tag, byte[] Data)>
        {
            (SyntheticSfnt.HeadTag, SyntheticSfnt.Head(UnitsPerEm)),
            (SyntheticSfnt.HheaTag, SyntheticSfnt.Hhea(ascent, descent, GlyphCount)),
            (SyntheticSfnt.MaxpTag, SyntheticSfnt.Maxp(GlyphCount)),
            (SyntheticSfnt.HmtxTag, SyntheticSfnt.Hmtx(0, FirstAdvance, secondAdvance, thirdAdvance)),
        };
        if (cmap is not null)
        {
            tables.Add((SyntheticSfnt.CmapTag, cmap));
        }

        var font = SyntheticSfnt.Build(SyntheticSfnt.TrueTypeVersion, tables);
        return new(new GlyphTypefaceContractTests.FontFixture(font).Uri);
    }
}
