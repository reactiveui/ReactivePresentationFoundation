// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using static RPF.FontOracle.ControlledTrueTypeFont;
using static RPF.FontOracle.GlyphTypefaceCffContractTests;

namespace RPF.Media.Tests;

/// <summary>Checks the structural and resource limits of RPF's CID-keyed CFF1 decoder.</summary>
public sealed class GlyphTypefaceCffCidValidationTests
{
    /// <summary>A glyph that uses the first private context.</summary>
    private const ushort FirstGlyph = 1;

    /// <summary>A glyph that uses the second private context.</summary>
    private const ushort SecondGlyph = 2;

    /// <summary>Rejects malformed FDSelect data when first decoding a glyph.</summary>
    /// <param name="hex">The complete replacement FDSelect bytes.</param>
    /// <param name="reason">The intended structural fault.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("00010001", "Format 0 truncates the GID array.")]
    [Arguments("0001000200010100", "Format 0 refers to an FD outside FDArray.")]
    [Arguments("0300", "The format 3 range count is truncated.")]
    [Arguments("0300000007", "Format 3 has no ranges.")]
    [Arguments("030008", "There are more ranges than glyphs.")]
    [Arguments("0300020000010001", "The last range record is truncated.")]
    [Arguments("03000100000100", "The sentinel is truncated.")]
    [Arguments("0300010001010007", "The first range starts after GID zero.")]
    [Arguments("0300020000010000000007", "Two ranges start at GID zero.")]
    [Arguments("0300030000010003000002010007", "Range starts are descending.")]
    [Arguments("0300020000010007000007", "The last range starts at the sentinel.")]
    [Arguments("0300010000010006", "The sentinel does not equal the glyph count.")]
    [Arguments("0300010000020007", "Format 3 refers to an FD outside FDArray.")]
    public async Task InvalidFontDictionarySelectionFailsAtFirstCffUse(string hex, string reason)
    {
        var face = CreateFace(CreateCffCid(useRanges: false, tableOverrides: (Convert.FromHexString(hex), null, null)));

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(face.CharacterToGlyphMap['A']).IsEqualTo(FirstGlyph);
        await Assert.That(() => face.AdvanceWidths[FirstGlyph]).ThrowsExactly<InvalidDataException>().Because(reason);
        await Assert.That(() => face.GetGlyphOutline(FirstGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>().Because(reason);
    }

    /// <summary>Rejects a malformed custom CID charset before interpreting glyph programs.</summary>
    /// <param name="hex">The complete replacement charset bytes.</param>
    /// <param name="reason">The intended structural fault.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("000022002300240025002600", "Format 0 truncates the last CID.")]
    [Arguments("00000000230024002500260027", "Format 0 uses CID zero for a nonzero glyph.")]
    [Arguments("010022", "Format 1 truncates a range count.")]
    [Arguments("01002206", "Format 1 covers too many glyphs.")]
    [Arguments("02FFFD0005", "Format 2 overflows the CID range.")]
    [Arguments("02002200", "Format 2 truncates a range count.")]
    public async Task InvalidCharsetFailsAtFirstCffUse(string hex, string reason)
    {
        var face = CreateFace(CreateCffCid(useRanges: false, tableOverrides: (null, Convert.FromHexString(hex), null)));

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(() => face.AdvanceWidths[FirstGlyph]).ThrowsExactly<InvalidDataException>().Because(reason);
        await Assert.That(() => face.GetGlyphOutline(FirstGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>().Because(reason);
    }

    /// <summary>Rejects an FDArray with an incomplete INDEX offset array or object data.</summary>
    /// <param name="hex">The truncated replacement FDArray INDEX.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("0002010102")]
    [Arguments("0002010102038B")]
    public async Task TruncatedFontDictionaryIndexFailsAtFirstCffUse(string hex)
    {
        var face = CreateFace(CreateCffCid(useRanges: false, tableOverrides: (null, null, Convert.FromHexString(hex))));

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(() => face.AdvanceWidths[FirstGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => face.GetGlyphOutline(FirstGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
    }

    /// <summary>Rejects empty and oversized Font DICT arrays.</summary>
    /// <param name="count">The number of Font DICTs in the array.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(257)]
    public async Task InvalidFontDictionaryCountFailsAtFirstCffUse(int count)
    {
        var face = CreateFace(CreateCffCid(useRanges: false, fontDictionaryCount: count));

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(() => face.AdvanceWidths[SecondGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => face.GetGlyphOutline(SecondGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
    }

    /// <summary>Rejects invalid Private DICT and Local Subrs offsets, including offsets into another CID structure.</summary>
    /// <param name="privateOffset">An invalid absolute Private DICT offset.</param>
    /// <param name="subrsOffset">An invalid relative Local Subrs offset.</param>
    /// <param name="overlapsSelect">Whether the Private DICT overlaps FDSelect.</param>
    /// <param name="overlapsLocal">Whether the second Private DICT overlaps the first Local Subrs INDEX.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(int.MaxValue, null, false, false)]
    [Arguments(null, int.MaxValue, false, false)]
    [Arguments(null, 0, false, false)]
    [Arguments(null, null, true, false)]
    [Arguments(null, null, false, true)]
    public async Task InvalidPrivateDataOffsetFailsAtFirstCffUse(int? privateOffset, int? subrsOffset, bool overlapsSelect, bool overlapsLocal)
    {
        var face = CreateFace(CreateCffCid(useRanges: true, offsetOverrides: (privateOffset, subrsOffset, overlapsSelect, overlapsLocal)));

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(() => face.AdvanceWidths[SecondGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => face.GetGlyphOutline(SecondGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
    }

    /// <summary>Rejects FDSelect formats other than 0 or 3.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedSelectionFormatFailsAtFirstCffUse()
    {
        byte[] format = [4];
        var face = CreateFace(CreateCffCid(useRanges: false, tableOverrides: (format, null, null)));

        await Assert.That(() => face.AdvanceWidths[FirstGlyph]).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => face.GetGlyphOutline(FirstGlyph, UnitsPerEm, 0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Rejects explicit per-Font-DICT matrices and CID Encoding entries.</summary>
    /// <param name="includeEncoding">Whether to add Encoding instead of the matrix.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnsupportedDictionaryMetadataFailsAtFirstCffUse(bool includeEncoding)
    {
        const double diagonal = 1D / UnitsPerEm;
        var matrix = includeEncoding ? null : CffFontMatrix(diagonal, diagonal);
        var face = CreateFace(CreateCffCid(useRanges: false, dictionaryOptions: (null, matrix, includeEncoding, false, false)));

        await Assert.That(() => face.AdvanceWidths[SecondGlyph]).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => face.GetGlyphOutline(SecondGlyph, UnitsPerEm, 0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Counts expanded global and selected local tokens against the same per-glyph limit.</summary>
    /// <param name="useRanges">Whether FDSelect uses ranges.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SelectedLocalSubroutineUsesSharedGlyphTokenBudget(bool useRanges)
    {
        const int limit = 4_096;
        const int existingSubroutineTokens = 9; // Global index, call and return, followed by four operands, rlineto and return.
        const double firstWidth = .5;
        const double secondWidth = .7;
        var within = CreateFace(CreateCffCid(useRanges, localPadding: DotSections(limit - existingSubroutineTokens)));
        var exceeds = CreateFace(CreateCffCid(useRanges, localPadding: DotSections(limit - existingSubroutineTokens + 1)));

        await Assert.That(within.AdvanceWidths[SecondGlyph]).IsEqualTo(secondWidth);
        await Assert.That(within.GetGlyphOutline(SecondGlyph, UnitsPerEm, 0).IsEmpty()).IsFalse();
        await Assert.That(() => exceeds.AdvanceWidths[SecondGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => exceeds.GetGlyphOutline(SecondGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
        await Assert.That(exceeds.AdvanceWidths[FirstGlyph]).IsEqualTo(firstWidth);
        await Assert.That(exceeds.GetGlyphOutline(FirstGlyph, UnitsPerEm, 0).IsEmpty()).IsFalse();
    }

    /// <summary>Builds accepted one-token dotsection operations with an empty operand stack.</summary>
    /// <param name="count">The number of operations.</param>
    /// <returns>The Type 2 token bytes.</returns>
    private static byte[] DotSections(int count)
    {
        const int operationSize = 2;
        const byte escape = 12;
        var bytes = new byte[count * operationSize];
        for (var offset = 0; offset < bytes.Length; offset += operationSize)
        {
            bytes[offset] = escape;
        }

        return bytes;
    }
}
