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

    /// <summary>The tolerance of an outline coordinate, in device-independent units.</summary>
    private const double OutlineTolerance = 0.02;

    /// <summary>An off-diagonal matrix operand that adds the horizontal coordinate to the vertical one.</summary>
    private const double ShearOperand = 0.001;

    /// <summary>One half, the scale that undoes a doubling.</summary>
    private const double Half = 0.5;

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

    /// <summary>Rejects FDSelect formats that a CFF1 font does not have.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownSelectionFormatFailsAtFirstCffUse()
    {
        byte[] format = [4];
        var face = CreateFace(CreateCffCid(useRanges: false, tableOverrides: (format, null, null)));

        await Assert.That(() => face.AdvanceWidths[FirstGlyph]).ThrowsExactly<InvalidDataException>();
        await Assert.That(() => face.GetGlyphOutline(FirstGlyph, UnitsPerEm, 0)).ThrowsExactly<InvalidDataException>();
    }

    /// <summary>Reads CID fonts that carry an Encoding entry, which has no use in an OpenType font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncodingEntryIsIgnored()
    {
        var face = CreateFace(CreateCffCid(useRanges: false, options: new(IncludeEncoding: true)));

        await Assert.That(face.AdvanceWidths[SecondGlyph]).IsGreaterThan(0);
        await Assert.That(face.GetGlyphOutline(SecondGlyph, UnitsPerEm, 0).IsEmpty()).IsFalse();
    }

    /// <summary>Applies any Font DICT matrix, alone or combined with the Top DICT matrix, to the outline of a glyph.</summary>
    /// <param name="unitsPerEm">The head table's design units.</param>
    /// <param name="horizontalFactor">The horizontal matrix multiplier of the reciprocal design scale.</param>
    /// <param name="verticalFactor">The vertical matrix multiplier of the reciprocal design scale.</param>
    /// <param name="translate">The horizontal translation, in em.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(6554, 1D, 1D, 0D)]
    [Arguments(6554, .25, .25, 0D)]
    [Arguments(1000, 1D, .5, 0D)]
    [Arguments(1000, 1D, 1D, 1D)]
    [Arguments(1000, .50001, .50001, 0D)]
    [Arguments(1000, 3D, 3D, 0D)]
    public async Task FontDictionaryMatrixScalesAndTranslatesTheOutline(int unitsPerEm, double horizontalFactor, double verticalFactor, double translate)
    {
        var reciprocal = 1D / unitsPerEm;
        var baseline = CreateFace(CreateCffCid(useRanges: false, options: new(DesignUnits: unitsPerEm))).GetGlyphOutline(SecondGlyph, unitsPerEm, 0).Bounds;
        var matrix = CreateFontMatrix(horizontalFactor * reciprocal, 0, verticalFactor * reciprocal, translate);
        var face = CreateFace(CreateCffCid(useRanges: false, options: new(Matrices: (null, null, matrix), DesignUnits: unitsPerEm)));

        var bounds = face.GetGlyphOutline(SecondGlyph, unitsPerEm, 0).Bounds;
        await Assert.That(bounds.Width).IsEqualTo(baseline.Width * horizontalFactor).Within(OutlineTolerance);
        await Assert.That(bounds.Height).IsEqualTo(baseline.Height * verticalFactor).Within(OutlineTolerance);
        await Assert.That(bounds.X).IsEqualTo((baseline.X * horizontalFactor) + (translate * unitsPerEm)).Within(OutlineTolerance);
    }

    /// <summary>Shears the outline of a glyph with a Font DICT matrix that has an off-diagonal entry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontDictionaryMatrixMayShearTheOutline()
    {
        const int unitsPerEm = 1000;
        const double reciprocal = 1D / unitsPerEm;
        var baseline = CreateFace(CreateCffCid(useRanges: false)).GetGlyphOutline(SecondGlyph, unitsPerEm, 0).Bounds;
        var face = CreateFace(CreateCffCid(useRanges: false, options: new(Matrices: (null, null, CreateFontMatrix(reciprocal, ShearOperand, reciprocal, 0)))));

        var bounds = face.GetGlyphOutline(SecondGlyph, unitsPerEm, 0).Bounds;
        await Assert.That(bounds.Height).IsNotEqualTo(baseline.Height);
        await Assert.That(bounds.Width).IsEqualTo(baseline.Width).Within(OutlineTolerance);
    }

    /// <summary>Concatenates the Font DICT matrix with the Top DICT matrix, so that two halves make the reciprocal of the design units.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TopAndFontDictionaryMatricesAreConcatenated()
    {
        const int unitsPerEm = 1000;
        const double reciprocal = 1D / unitsPerEm;
        const double doubled = reciprocal + reciprocal;
        var baseline = CreateFace(CreateCffCid(useRanges: false)).GetGlyphOutline(SecondGlyph, unitsPerEm, 0).Bounds;
        var fontDictionary = CreateFontMatrix(Half, 0, Half, 0);
        var face = CreateFace(CreateCffCid(useRanges: false, options: new(Matrices: (CffFontMatrix(doubled, doubled), null, fontDictionary))));

        var bounds = face.GetGlyphOutline(SecondGlyph, unitsPerEm, 0).Bounds;
        await Assert.That(bounds.Width).IsEqualTo(baseline.Width).Within(OutlineTolerance);
        await Assert.That(bounds.Height).IsEqualTo(baseline.Height).Within(OutlineTolerance);
    }

    /// <summary>Reads a CID font with a Top DICT matrix at a high design scale through the table metrics, as for a font without a matrix.</summary>
    /// <param name="factor">The matrix's multiplier of the reciprocal design scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(.25)]
    [Arguments(.5)]
    [Arguments(.75)]
    [Arguments(1.5)]
    [Arguments(2D)]
    [Arguments(4D)]
    public async Task HighDesignScaleTopDictionaryMatrixUsesTableMetrics(double factor)
    {
        const int unitsPerEm = 13_108;
        var diagonal = factor / unitsPerEm;
        var face = CreateFace(CreateCffCid(useRanges: true, options: new(Matrices: (CffFontMatrix(diagonal, diagonal), null, null), DesignUnits: unitsPerEm)));

        await Assert.That(face.GlyphCount).IsEqualTo(GlyphCount);
        await Assert.That(face.AdvanceWidths[SecondGlyph]).IsGreaterThanOrEqualTo(0);
        await Assert.That(face.GetGlyphOutline(SecondGlyph, unitsPerEm, 0).IsEmpty()).IsTrue();
    }

    /// <summary>Preserves the matrix-free CID profile above the Font DICT matrix limit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MatrixFreeFontDictionariesRetainTheExistingDesignScaleRange()
    {
        const int unitsPerEm = 6554;
        const double secondDefaultWidth = 700;
        var face = CreateFace(CreateCffCid(useRanges: false, options: new(DesignUnits: unitsPerEm)));

        await Assert.That(face.AdvanceWidths[SecondGlyph]).IsEqualTo(secondDefaultWidth / unitsPerEm);
        await Assert.That(face.GetGlyphOutline(SecondGlyph, unitsPerEm, 0).IsEmpty()).IsFalse();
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

    /// <summary>Encodes a Font DICT matrix with a diagonal, a vertical shear and a horizontal translation.</summary>
    /// <param name="horizontal">The horizontal scale.</param>
    /// <param name="shear">The off-diagonal operand that shears the horizontal axis vertically.</param>
    /// <param name="vertical">The vertical scale.</param>
    /// <param name="translate">The horizontal translation, in em.</param>
    /// <returns>The encoded FontMatrix entry.</returns>
    private static byte[] CreateFontMatrix(double horizontal, double shear, double vertical, double translate)
    {
        const byte zero = 139;
        const byte escape = 12;
        const byte fontMatrix = 7;
        return
        [
            .. CffReal(horizontal), .. CffReal(shear), zero,
            .. CffReal(vertical), .. CffReal(translate), zero, escape, fontMatrix,
        ];
    }
}
