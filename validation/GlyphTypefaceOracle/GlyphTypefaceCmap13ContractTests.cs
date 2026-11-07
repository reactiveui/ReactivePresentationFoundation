// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks the public dictionary contract for independently constructed Unicode format 13 fonts.</summary>
public sealed class GlyphTypefaceCmap13ContractTests
{
    /// <summary>The second fixture glyph.</summary>
    private const ushort GlyphTwo = 2;

    /// <summary>The third fixture glyph.</summary>
    private const ushort GlyphThree = 3;

    /// <summary>The fourth fixture glyph.</summary>
    private const ushort GlyphFour = 4;

    /// <summary>The fifth fixture glyph.</summary>
    private const ushort GlyphFive = 5;

    /// <summary>The sixth fixture glyph.</summary>
    private const ushort GlyphSix = 6;

    /// <summary>Each code in a valid range gets the same glyph, and only present codes appear in sorted views.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CharacterToGlyphMapExposesOrderedValidConstantRanges()
    {
        const uint wideGlyphId = 0x10001;
        var face = CreateFace(ControlledTrueTypeFont.CreateCmap13(
            [(0x41, 0x43, GlyphThree), (0x50, 0x52, 0), (0x60, 0x62, ControlledTrueTypeFont.GlyphCount), (0x70, 0x72, wideGlyphId),
             (0xD800, 0xD800, GlyphFour), (0xDFFF, 0xDFFF, GlyphFour), (0xFFFE, 0xFFFF, GlyphFive), (0x10000, 0x10002, GlyphTwo),
             (0x10FFFF, 0x10FFFF, GlyphSix)]));
        var map = face.CharacterToGlyphMap;
        KeyValuePair<int, ushort>[] expected =
        [
            new(0x41, GlyphThree), new(0x42, GlyphThree), new(0x43, GlyphThree), new(0xD800, GlyphFour), new(0xDFFF, GlyphFour), new(0xFFFE, GlyphFive),
            new(0xFFFF, GlyphFive), new(0x10000, GlyphTwo), new(0x10001, GlyphTwo), new(0x10002, GlyphTwo), new(0x10FFFF, GlyphSix),
        ];

        await Assert.That(face.Symbol).IsFalse();
        await Assert.That(map.Count).IsEqualTo(expected.Length);
        await Assert.That(map.SequenceEqual(expected)).IsTrue();
        var keys = new int[expected.Length];
        var values = new ushort[expected.Length];
        for (var index = 0; index < expected.Length; index++)
        {
            var (code, glyph) = expected[index];
            keys[index] = code;
            values[index] = glyph;
            await Assert.That(map.TryGetValue(code, out var found)).IsTrue();
            await Assert.That(found).IsEqualTo(glyph);
            await Assert.That(map[code]).IsEqualTo(glyph);
        }

        await Assert.That(map.Keys.SequenceEqual(keys)).IsTrue();
        await Assert.That(map.Values.SequenceEqual(values)).IsTrue();
        await Assert.That(map.TryGetValue(0x51, out var missing)).IsFalse();
        await Assert.That(missing).IsEqualTo((ushort)0);
        await Assert.That(map.TryGetValue(0x61, out _)).IsFalse();
        await Assert.That(map.TryGetValue(0x71, out _)).IsFalse();
        await Assert.That(map.ContainsKey(0xF041)).IsFalse();
        await Assert.That(() => map[0x10003]).ThrowsExactly<KeyNotFoundException>();
    }

    /// <summary>A full format 13 range exposes every code point in ascending order, including surrogates and noncharacters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CharacterToGlyphMapEnumeratesFullCodeSpace()
    {
        const int lastCode = 0x10FFFF;
        const int expectedCount = 1_114_112;
        var face = CreateFace(ControlledTrueTypeFont.CreateCmap13([(0, lastCode, GlyphThree)]));
        var map = face.CharacterToGlyphMap;
        var nextCode = 0;
        var ordered = true;
        foreach (var (code, glyph) in map)
        {
            ordered &= code == nextCode && glyph == GlyphThree;
            nextCode++;
        }

        var firstKey = -1;
        var lastKey = -1;
        foreach (var key in map.Keys)
        {
            if (firstKey == -1)
            {
                firstKey = key;
            }

            lastKey = key;
        }

        ushort firstValue = 0;
        ushort lastValue = 0;
        var hasValue = false;
        foreach (var value in map.Values)
        {
            if (!hasValue)
            {
                firstValue = value;
                hasValue = true;
            }

            lastValue = value;
        }

        await Assert.That(map.Count).IsEqualTo(expectedCount);
        await Assert.That(nextCode).IsEqualTo(expectedCount);
        await Assert.That(ordered).IsTrue();
        await Assert.That(firstKey).IsEqualTo(0);
        await Assert.That(lastKey).IsEqualTo(lastCode);
        await Assert.That(firstValue).IsEqualTo(GlyphThree);
        await Assert.That(lastValue).IsEqualTo(GlyphThree);
        await Assert.That(map[0xD800]).IsEqualTo(GlyphThree);
        await Assert.That(map[0xDFFF]).IsEqualTo(GlyphThree);
        await Assert.That(map[0xFFFE]).IsEqualTo(GlyphThree);
        await Assert.That(map[0xFFFF]).IsEqualTo(GlyphThree);
        await Assert.That(map[lastCode]).IsEqualTo(GlyphThree);
    }

    /// <summary>Format 13 outranks the BMP records and ties the full-repertoire records, where the first record wins.</summary>
    /// <param name="platform">The competing record's platform.</param>
    /// <param name="encoding">The competing record's encoding.</param>
    /// <param name="format">The competing record's format.</param>
    /// <param name="otherFirst">Whether the competing record comes first.</param>
    /// <param name="format13Wins">Whether the selected record uses format 13.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 3, 4, true, true)]
    [Arguments(0, 3, 4, false, true)]
    [Arguments(3, 1, 4, true, true)]
    [Arguments(3, 1, 4, false, true)]
    [Arguments(0, 4, 12, true, false)]
    [Arguments(0, 4, 12, false, true)]
    [Arguments(3, 10, 12, true, false)]
    [Arguments(3, 10, 12, false, true)]
    public async Task CharacterToGlyphMapSelectsCompetingRecordsByRankAndDirectoryOrder(int platform, int encoding, int format, bool otherFirst, bool format13Wins)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateCmap13([(0x41, 0x42, GlyphThree), (0x10000, 0x10001, GlyphTwo)], (platform, encoding, format, otherFirst)));
        KeyValuePair<int, ushort>[] expected = format13Wins
            ? [new(0x41, GlyphThree), new(0x42, GlyphThree), new(0x10000, GlyphTwo), new(0x10001, GlyphTwo)]
            : [new(0x41, GlyphSix), new(0x50, GlyphFour)];

        await Assert.That(face.CharacterToGlyphMap.SequenceEqual(expected)).IsTrue();
        await Assert.That(face.CharacterToGlyphMap.TryGetValue(0x50, out _)).IsEqualTo(!format13Wins);
        await Assert.That(face.CharacterToGlyphMap.TryGetValue(0x10001, out _)).IsEqualTo(format13Wins);
    }

    /// <summary>An empty selected subtable leaves the dictionary empty.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CharacterToGlyphMapIsEmptyWhenSelectedRecordIsEmpty()
    {
        const int windows = 3;
        const int fullRepertoire = 10;
        const int format12 = 12;
        var face = CreateFace(ControlledTrueTypeFont.CreateCmap13([], (windows, fullRepertoire, format12, false)));
        var map = face.CharacterToGlyphMap;

        await Assert.That(map.Count).IsEqualTo(0);
        await Assert.That(map.TryGetValue(0x41, out _)).IsFalse();
    }

    /// <summary>Without OS/2 heights, the face uses the format 13 mappings for H and x.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LetterHeightsUseFormat13RangeInteriors()
    {
        const double expectedCapsHeight = 777D / ControlledTrueTypeFont.UnitsPerEm;
        const double expectedXHeight = 333D / ControlledTrueTypeFont.UnitsPerEm;
        var face = CreateFace(ControlledTrueTypeFont.CreateCmap13(
            [('G', 'I', 1), ('w', 'y', GlyphTwo)],
            useGlyphLetterHeights: true));

        await Assert.That(face.CapsHeight).IsEqualTo(expectedCapsHeight);
        await Assert.That(face.XHeight).IsEqualTo(expectedXHeight);
    }

    /// <summary>Opens the fixture through the public constructor.</summary>
    /// <param name="bytes">The standalone font data.</param>
    /// <returns>The public font face.</returns>
    private static GlyphTypeface CreateFace(byte[] bytes) => new(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
}
