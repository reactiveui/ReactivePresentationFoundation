// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF character dictionary contract against independent SFNT fixtures.</summary>
public sealed class OpenTypeFontCharacterMapTests
{
    /// <summary>The grinning-face code point present in the full-repertoire fixture.</summary>
    private const int GrinningFace = 0x1F600;

    /// <summary>The next supplementary code point present in the fixture.</summary>
    private const int GrinningFaceNext = 0x1F601;

    /// <summary>A code point outside the Unicode range.</summary>
    private const int BeyondUnicode = 0x110000;

    /// <summary>The glyph mapped by the letter A in the full-repertoire fixture.</summary>
    private const ushort FullRepertoireAGlyph = 3;

    /// <summary>The second mapped glyph in the fixture.</summary>
    private const ushort SecondGlyph = 2;

    /// <summary>The number of entries in the full-repertoire fixture.</summary>
    private const int FullMappingCount = 3;

    /// <summary>Direct mapping excludes absent and zero-valued glyphs.</summary>
    /// <param name="scalar">The requested code point.</param>
    /// <param name="expected">The expected glyph, or zero for absence.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x41, 3)]
    [Arguments(GrinningFace, 1)]
    [Arguments(GrinningFaceNext, 2)]
    [Arguments(0x42, 0)]
    [Arguments(0xD800, 0)]
    [Arguments(0xFFFF, 0)]
    [Arguments(BeyondUnicode, 0)]
    [Arguments(int.MaxValue, 0)]
    public async Task LookupMatchesMappedAndMissingCodePoints(int scalar, int expected)
    {
        var map = CreateMap("full");
        var found = map.TryGetValue(scalar, out var glyph);
        await Assert.That(found).IsEqualTo(expected != 0);
        await Assert.That(glyph).IsEqualTo((ushort)expected);
        await Assert.That(map.ContainsKey(scalar)).IsEqualTo(expected != 0);
        if (expected == 0)
        {
            await Assert.That(() => map[scalar]).ThrowsExactly<KeyNotFoundException>();
            return;
        }

        await Assert.That(map[scalar]).IsEqualTo((ushort)expected);
    }

    /// <summary>Negative inputs fail the checked conversion used by WPF's lookup methods.</summary>
    /// <param name="scalar">The negative code point.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(int.MinValue)]
    public async Task NegativeLookupThrowsOverflow(int scalar)
    {
        var map = CreateMap("bmp");
        await Assert.That(() => map[scalar]).ThrowsExactly<OverflowException>();
        await Assert.That(() => map.ContainsKey(scalar)).ThrowsExactly<OverflowException>();
        await Assert.That(() => map.TryGetValue(scalar, out _)).ThrowsExactly<OverflowException>();
        await Assert.That(() => map.Contains(new(scalar, 1))).ThrowsExactly<OverflowException>();
    }

    /// <summary>All collection views enumerate the same nonzero mappings in Unicode order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumerationIsOrderedAndExcludesZeroGlyphs()
    {
        var map = CreateMap("full");
        var pairs = new List<KeyValuePair<int, ushort>>(map);

        var nongeneric = new List<KeyValuePair<int, ushort>>();
        foreach (KeyValuePair<int, ushort> pair in (IEnumerable)map)
        {
            nongeneric.Add(pair);
        }

        await Assert.That(map.Count).IsEqualTo(FullMappingCount);
        await Assert.That(pairs[0]).IsEqualTo(new('A', FullRepertoireAGlyph));
        await Assert.That(pairs[1]).IsEqualTo(new(GrinningFace, 1));
        await Assert.That(pairs[2]).IsEqualTo(new(GrinningFaceNext, SecondGlyph));
        int[] keys = [.. map.Keys];
        ushort[] values = [.. map.Values];
        await Assert.That(nongeneric.Count).IsEqualTo(FullMappingCount);
        await Assert.That(keys.Length).IsEqualTo(FullMappingCount);
        await Assert.That(values.Length).IsEqualTo(FullMappingCount);
        for (var index = 0; index < FullMappingCount; index++)
        {
            var pair = pairs[index];
            await Assert.That(nongeneric[index]).IsEqualTo(pair);
            await Assert.That(keys[index]).IsEqualTo(pair.Key);
            await Assert.That(values[index]).IsEqualTo(pair.Value);
        }
    }

    /// <summary>WPF's pair containment deliberately checks the key and ignores the paired value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PairContainmentChecksOnlyTheCharacter()
    {
        var map = CreateMap("bmp");
        await Assert.That(map.Contains(new(0x41, ushort.MaxValue))).IsTrue();
        await Assert.That(map.Contains(new(0x43, 1))).IsFalse();
    }

    /// <summary>The mapping and its key/value collections reject mutation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DictionaryAndViewsAreReadOnly()
    {
        var map = CreateMap("bmp");
        var pair = new KeyValuePair<int, ushort>('A', 1);
        await Assert.That(map.IsReadOnly).IsTrue();
        await Assert.That(() => map.Add(0x41, 1)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => map.Add(new(0x41, 1))).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => map.Remove(0x41)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => map.Remove(pair)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => map.Clear()).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => map[0x41] = 1).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => map.Keys.Add(0x41)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => map.Values.Add(1)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Copying validates the target and index using WPF's exact range rule.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyToChecksIndexAndCopiesInOrder()
    {
        var map = CreateMap("bmp");
        var destination = new KeyValuePair<int, ushort>[FullMappingCount];
        map.CopyTo(destination, 1);
        await Assert.That(destination[1]).IsEqualTo(new('A', 1));
        await Assert.That(destination[SecondGlyph]).IsEqualTo(new('B', SecondGlyph));
        await Assert.That(() => map.CopyTo(null!, 0)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => map.CopyTo(destination, -1)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => map.CopyTo(destination, destination.Length)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => map.CopyTo(destination, SecondGlyph)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Even an empty map rejects a copy index equal to the array length.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyMapCopyRejectsEndIndex()
    {
        var tables = OpenTypeFontMetricsTests.CreateTables("full");
        tables[0x636D6170] = Convert.FromHexString("000000010003000A0000000C000C0000000000100000000000000000");
        var metrics = OpenTypeFontMetrics.Parse(OpenTypeFontMetricsTests.CreateFont(tables));
        var map = new OpenTypeFontCharacterMap(metrics);
        await Assert.That(map.Count).IsEqualTo(0);
        await Assert.That(() => map.CopyTo([], 0)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Format-four glyph arrays resolve nonzero aliases without giving glyph zero the segment delta.</summary>
    /// <param name="code">The original or alternate character code.</param>
    /// <param name="expected">The expected glyph, or zero for absence.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x41, 2)]
    [Arguments(0xF041, 2)]
    [Arguments(0x42, 0)]
    [Arguments(0xF042, 0)]
    [Arguments(0x100, 0)]
    public async Task SymbolFormatFourAliasesIndexedGlyphs(int code, int expected)
    {
        const int encodingLowByteOffset = 7;
        var tables = OpenTypeFontMetricsTests.CreateTables("array");
        tables[0x636D6170][encodingLowByteOffset] = 0;
        var metrics = OpenTypeFontMetrics.Parse(OpenTypeFontMetricsTests.CreateFont(tables));
        var map = new OpenTypeFontCharacterMap(metrics);

        await Assert.That(metrics.MapCharacter(code)).IsEqualTo((ushort)expected);
        await Assert.That(map.TryGetValue(code, out var glyph)).IsEqualTo(expected != 0);
        await Assert.That(glyph).IsEqualTo((ushort)expected);
    }

    /// <summary>Builds an independent font fixture and its character-map view.</summary>
    /// <param name="kind">The fixture's cmap variant.</param>
    /// <returns>The read-only mapping.</returns>
    private static OpenTypeFontCharacterMap CreateMap(string kind) =>
        new(OpenTypeFontMetrics.Parse(OpenTypeFontMetricsTests.CreateFont(OpenTypeFontMetricsTests.CreateTables(kind))));
}
