// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Exercises cmap selection and alias state in the standalone font parser.</summary>
public sealed class OpenTypeFontMixedCharacterMapTests
{
    /// <summary>Windows symbol aliases are active only when a verified mixed directory selects the symbol map.</summary>
    /// <param name="encoding">The last record's Unicode encoding identity, or zero for a verified mixed directory.</param>
    /// <param name="usesSymbolMap">Whether symbol alias handling is active.</param>
    /// <param name="expectedGlyph">The glyph selected for the letter A.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, true, 2)]
    [Arguments(4, false, 1)]
    public async Task MixedDirectoryKeepsLegacyLookupWhenAnUnverifiedRecordIsPresent(int encoding, bool usesSymbolMap, int expectedGlyph)
    {
        const uint cmapTag = 0x636D6170;
        const int oneRecordDirectoryLength = 12;
        const int lastRecordEncodingLowByte = 23;
        const ushort unicodeGlyphB = 2;
        var tables = OpenTypeFontMetricsTests.CreateTables("bmp");
        var unicodeBmp = tables[cmapTag][oneRecordDirectoryLength..];
        var symbol = OpenTypeFontMetricsTests.CreateTables("array")[cmapTag][oneRecordDirectoryLength..];
        var directory = Convert.FromHexString("00000003000300000000001C00000003000000400000000000000060");
        directory[lastRecordEncodingLowByte] = (byte)encoding;
        tables[cmapTag] = [.. directory, .. symbol, .. unicodeBmp, .. unicodeBmp];
        var font = OpenTypeFontMetrics.Parse(OpenTypeFontMetricsTests.CreateFont(tables));

        await Assert.That(font.UsesSymbolMap).IsEqualTo(usesSymbolMap);
        await Assert.That(font.MapCharacter('A')).IsEqualTo((ushort)expectedGlyph);
        await Assert.That(font.MapCharacter(0xF041)).IsEqualTo(usesSymbolMap ? (ushort)expectedGlyph : (ushort)0);
        await Assert.That(font.MapCharacter('B')).IsEqualTo(usesSymbolMap ? (ushort)0 : unicodeGlyphB);
    }
}
