// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks that a collection face whose tables do not start on four-byte boundaries is read, as every shipping rasterizer reads it.</summary>
public sealed class GlyphTypefaceUnalignedCollectionTests
{
    /// <summary>The design units per em of the test font.</summary>
    private const int UnitsPerEm = 1000;

    /// <summary>The advance width of the second glyph.</summary>
    private const int Advance = 640;

    /// <summary>The design ascent.</summary>
    private const int Ascent = 800;

    /// <summary>The design descent.</summary>
    private const int Descent = -200;

    /// <summary>The character code of the mapped character.</summary>
    private const int Character = 0x41;

    /// <summary>The number of glyphs of the test font.</summary>
    private const int GlyphCount = 2;

    /// <summary>The glyph that the character maps to.</summary>
    private const int Glyph = 1;

    /// <summary>The Windows encoding of Unicode text.</summary>
    private const int WindowsUnicodeEncoding = 1;

    /// <summary>The OpenType specification requires four-byte boundaries for tables, yet real collections (the face tables of wqy-zenhei.ttc) do not keep them; the face loads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TablesOffFourByteBoundariesAreRead()
    {
        var tables = new List<(uint Tag, byte[] Data)>
        {
            (SyntheticSfnt.HeadTag, SyntheticSfnt.Head(UnitsPerEm)),
            (SyntheticSfnt.HheaTag, SyntheticSfnt.Hhea(Ascent, Descent, GlyphCount)),
            (SyntheticSfnt.MaxpTag, SyntheticSfnt.Maxp(GlyphCount)),
            (SyntheticSfnt.HmtxTag, SyntheticSfnt.Hmtx(0, Advance)),
            (SyntheticSfnt.CmapTag, SyntheticSfnt.Cmap((SyntheticSfnt.WindowsPlatform, WindowsUnicodeEncoding, SyntheticSfnt.CmapFormat6(Character, Glyph)))),
        };
        var collection = SyntheticSfnt.BuildUnalignedCollection(SyntheticSfnt.TrueTypeVersion, tables);

        var face = new GlyphTypeface(WriteSource(collection));

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(face.AdvanceWidths[Glyph]).IsEqualTo((double)Advance / UnitsPerEm);
        await Assert.That(face.CharacterToGlyphMap[Character]).IsEqualTo(Glyph);
        await Assert.That(face.Baseline).IsEqualTo((double)Ascent / UnitsPerEm);
    }

    /// <summary>Writes a collection to an isolated file and names its first face.</summary>
    /// <param name="bytes">The collection bytes.</param>
    /// <returns>The font URI of the first face.</returns>
    private static Uri WriteSource(byte[] bytes)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-glyph-collection-unaligned-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "fixture.ttc");
        File.WriteAllBytes(path, bytes);
        FixtureFileLifetime.CreatedPaths.Add(path);
        return new($"{new Uri(path).AbsoluteUri}#0");
    }
}
