// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Media;
using CmapCase = (string Name, System.Func<byte[]> CreateFont, bool Symbol, System.Func<System.Collections.Generic.KeyValuePair<int, ushort>[]> CreateExpected);
using CmapRecord = (int Platform, int Encoding, int Format, (int Code, int Glyph)[] Mappings);

namespace RPF.FontOracle;

/// <summary>Checks which mapping WPF exposes when a font contains both symbol and Unicode records.</summary>
public sealed class GlyphTypefaceMixedCmapContractTests
{
    /// <summary>Gets measured mixed symbol and Unicode cmap cases for each directory order.</summary>
    /// <returns>The scenario names, font factories, public Symbol values, and selected mappings.</returns>
    public static IEnumerable<CmapCase> Cases()
    {
        const int bmpFormat = 4;
        const int fullFormat = 12;
        const int constantFormat = 13;
        const int windows = 3;
        const int unicode = 0;
        const int windowsBmp = 1;
        const int windowsFull = 10;
        const int unicodeBmp = 3;
        const int unicodeFull = 4;
        const int unicodeConstant = 6;
        const int supplementary = 0x10000;
        const int glyphFour = 4;
        const int glyphFive = 5;
        CmapRecord bmp = (windows, windowsBmp, bmpFormat, [('A', glyphFour), ('D', glyphFive), (0xF041, glyphFive), (0xF045, glyphFour)]);
        CmapRecord windowsFullMap = (windows, windowsFull, fullFormat, [.. bmp.Mappings, (supplementary + 1, glyphFour)]);
        CmapRecord unicodeFullMap = (unicode, unicodeFull, fullFormat, windowsFullMap.Mappings);
        CmapRecord unicodeConstantMap = (unicode, unicodeConstant, constantFormat, [('A', glyphFive), ('E', glyphFour), (0xD800, glyphFour), (supplementary + 1, 1)]);
        KeyValuePair<int, ushort>[] bmpExpected = [new('A', glyphFour), new('D', glyphFive), new(0xF041, glyphFive), new(0xF045, glyphFour)];
        KeyValuePair<int, ushort>[] fullExpected = [.. bmpExpected, new(supplementary + 1, glyphFour)];
        KeyValuePair<int, ushort>[] constantExpected = [new('A', glyphFive), new('E', glyphFour), new(0xD800, glyphFour), new(supplementary + 1, 1)];
        foreach (var format in new[] { bmpFormat, fullFormat })
        {
            var (symbol, symbolExpected) = CreateSymbolRecord(format, format == fullFormat);
            foreach (var (text, expected) in new[] { (bmp, bmpExpected), (windowsFullMap, fullExpected), (unicodeFullMap, fullExpected), (unicodeConstantMap, constantExpected) })
            {
                yield return Case(string.Create(CultureInfo.InvariantCulture, $"Symbol {format} before {text.Platform},{text.Encoding}/{text.Format}"), false, expected, symbol, text);
                yield return Case(string.Create(CultureInfo.InvariantCulture, $"{text.Platform},{text.Encoding}/{text.Format} before symbol {format}"), false, expected, text, symbol);
            }

            for (var encoding = 0; encoding <= unicodeBmp; encoding++)
            {
                CmapRecord legacy = (unicode, encoding, bmpFormat, bmp.Mappings);
                yield return Case(string.Create(CultureInfo.InvariantCulture, $"Symbol {format} before Unicode BMP {encoding}"), true, symbolExpected, symbol, legacy);
                yield return Case(string.Create(CultureInfo.InvariantCulture, $"Unicode BMP {encoding} before symbol {format}"), true, symbolExpected, legacy, symbol);
            }

            CmapRecord emptySymbol = (windows, 0, format, []);
            CmapRecord emptyBmp = (windows, windowsBmp, bmpFormat, []);
            CmapRecord emptyFull = (windows, windowsFull, fullFormat, []);
            CmapRecord nextSymbol = (windows, 0, format == bmpFormat ? fullFormat : bmpFormat, [(0xF046, glyphFive)]);
            CmapRecord legacyBmp = (unicode, unicodeBmp, bmpFormat, bmp.Mappings);
            yield return Case(string.Create(CultureInfo.InvariantCulture, $"First symbol {format} wins the symbol tie"), true, symbolExpected, legacyBmp, symbol, nextSymbol);
            yield return Case(string.Create(CultureInfo.InvariantCulture, $"Empty first symbol {format} wins the symbol tie"), true, [], emptySymbol, legacyBmp, symbol);
            yield return Case(string.Create(CultureInfo.InvariantCulture, $"Empty Windows BMP beats symbol {format}"), false, [], symbol, emptyBmp, bmp);
            yield return Case(string.Create(CultureInfo.InvariantCulture, $"Empty Windows full repertoire beats symbol {format} and Windows BMP"), false, [], bmp, symbol, emptyFull);
            yield return Case(string.Create(CultureInfo.InvariantCulture, $"Windows BMP beats symbol {format} and Unicode BMP"), false, bmpExpected, legacyBmp, symbol, bmp);
            yield return Case(string.Create(CultureInfo.InvariantCulture, $"Full repertoire beats an empty symbol {format} and Windows BMP"), false, fullExpected, emptySymbol, bmp, windowsFullMap);
            var fullTieName = string.Create(CultureInfo.InvariantCulture, $"First full repertoire wins the tie with symbol {format} between");
            yield return Case(fullTieName, false, fullExpected, windowsFullMap, symbol, unicodeConstantMap);
            var constantTieName = string.Create(CultureInfo.InvariantCulture, $"First constant map wins the tie with symbol {format} between");
            yield return Case(constantTieName, false, constantExpected, unicodeConstantMap, symbol, windowsFullMap);
        }
    }

    /// <summary>Only the selected record supplies direct lookups and enumeration, with aliases confined to a selected symbol map.</summary>
    /// <param name="name">The measured directory scenario.</param>
    /// <param name="createFont">Creates the controlled font bytes.</param>
    /// <param name="symbol">The expected public classification with a neutral PANOSE family.</param>
    /// <param name="createExpected">Creates the expected ordered and filtered mappings.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task CharacterToGlyphMapUsesOnlySelectedCmap(string name, Func<byte[]> createFont, bool symbol, Func<KeyValuePair<int, ushort>[]> createExpected)
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(createFont()).Uri);
        var map = face.CharacterToGlyphMap;
        var expected = createExpected();
        var expectedCodes = new HashSet<int>();

        await Assert.That(face.Symbol).IsEqualTo(symbol).Because(name);
        await Assert.That(map.Count).IsEqualTo(expected.Length).Because(name);
        await Assert.That(map.SequenceEqual(expected)).IsTrue().Because(name);
        foreach (var (code, glyph) in expected)
        {
            _ = expectedCodes.Add(code);
            await Assert.That(map.TryGetValue(code, out var found)).IsTrue().Because(name);
            await Assert.That(found).IsEqualTo(glyph).Because(name);
            await Assert.That(map[code]).IsEqualTo(glyph).Because(name);
        }

        foreach (var code in new[] { 'A', 'B', 'C', 'D', 'E', 'F', 'G', 0xD800, 0xDFFF, 0xF041, 0xF042, 0xF043, 0xF045, 0xF046, 0xF047, 0x10000, 0x10001 })
        {
            if (!expectedCodes.Contains(code))
            {
                await Assert.That(map.ContainsKey(code)).IsFalse().Because(name);
                await Assert.That(map.TryGetValue(code, out var missing)).IsFalse().Because(name);
                await Assert.That(missing).IsEqualTo((ushort)0).Because(name);
            }
        }
    }

    /// <summary>Creates a symbol record containing aliasable zero and out-of-range glyphs.</summary>
    /// <param name="format">The cmap format.</param>
    /// <param name="includeSupplementary">Whether the format can map a supplementary code point.</param>
    /// <returns>The symbol record and its expected ordered and filtered mapping.</returns>
    private static (CmapRecord Record, KeyValuePair<int, ushort>[] Expected) CreateSymbolRecord(int format, bool includeSupplementary)
    {
        const int windows = 3;
        const int glyphTwo = 2;
        const int glyphThree = 3;
        const int glyphFour = 4;
        const int glyphFive = 5;
        const int supplementary = 0x10000;
        (int Code, int Glyph)[] mappings = [('A', 1), ('B', 0), ('C', ControlledTrueTypeFont.GlyphCount), ('G', 0), (0xDFFF, glyphFive),
            (0xF041, glyphThree), (0xF042, glyphTwo), (0xF043, glyphFour), (0xF047, ControlledTrueTypeFont.GlyphCount)];
        KeyValuePair<int, ushort>[] expected = [new('A', 1), new('B', glyphTwo), new('C', glyphFour), new(0xDFFF, glyphFive),
            new(0xF041, glyphThree), new(0xF042, glyphTwo), new(0xF043, glyphFour)];
        if (includeSupplementary)
        {
            mappings = [.. mappings, (supplementary, glyphTwo)];
            expected = [.. expected, new(supplementary, glyphTwo)];
        }

        return ((windows, 0, format, mappings), expected);
    }

    /// <summary>Creates a case that supplies independent font bytes and expected entries to each test.</summary>
    /// <param name="name">The measured scenario.</param>
    /// <param name="symbol">The expected public classification.</param>
    /// <param name="expected">The expected ordered entries.</param>
    /// <param name="records">The cmap records in directory order.</param>
    /// <returns>The test data.</returns>
    private static CmapCase Case(string name, bool symbol, KeyValuePair<int, ushort>[] expected, params CmapRecord[] records) =>
        (name, () => ControlledTrueTypeFont.CreateMixedCmap(records), symbol, () => [.. expected]);
}
