// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Guards the allocation of per-glyph reads of the metrics of a glyph typeface.</summary>
[NotInParallel]
public sealed class GlyphTypefaceMetricViewTests
{
    /// <summary>The number of measured reads.</summary>
    private const int Reads = 10_000;

    /// <summary>
    /// The largest allocation per read through a metric property, in bytes. As in WPF, each read returns a new dictionary view of about
    /// 32 bytes; creating its accessor delegate as well allocated 88 bytes per read.
    /// </summary>
    private const double BytesPerReadBound = 40;

    /// <summary>The number of characters of the shorter glyphs element.</summary>
    private const int ShortRun = 100;

    /// <summary>The number of characters of the longer glyphs element.</summary>
    private const int LongRun = 300;

    /// <summary>The number of measured conversions of each glyphs element.</summary>
    private const int Conversions = 50;

    /// <summary>The font size of the glyphs elements.</summary>
    private const double EmSize = 12;

    /// <summary>
    /// The largest allocation per additional glyph of a glyphs conversion, in bytes. Its share of the glyph arrays
    /// remains; reading each advance through a new dictionary view and accessor delegate added about 88 bytes per glyph, and an object per
    /// parsed glyph in a list that grew by doubling kept the conversion at about 93 bytes per glyph.
    /// </summary>
    private const double BytesPerGlyphBound = 64;

    /// <summary>Reading an advance width through the dictionary property allocates only the new view.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadingAnAdvanceWidthThroughThePropertyAllocatesOnlyTheView()
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture().Uri);
        var expected = face.AdvanceWidths[0];
        var sum = 0D;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Reads; index++)
        {
            sum += face.AdvanceWidths[0];
        }

        var bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Reads;
        await TestContext.Current!.OutputWriter.WriteLineAsync($"AdvanceWidths read: {bytes:F1} bytes");
        await Assert.That(bytes).IsLessThanOrEqualTo(BytesPerReadBound);
        await Assert.That(sum).IsGreaterThan(expected * (Reads - 1));
    }

    /// <summary>Converting a glyphs element reads each advance without creating a metric view per glyph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertingGlyphsReadsAdvancesWithoutAViewPerGlyph()
    {
        var uri = new GlyphTypefaceContractTests.FontFixture().Uri;
        var shortBytes = MeasureConversion(uri, ShortRun, out var shortCount);
        var longBytes = MeasureConversion(uri, LongRun, out var longCount);
        var bytesPerGlyph = (longBytes - shortBytes) / (LongRun - ShortRun);

        await TestContext.Current!.OutputWriter.WriteLineAsync($"Glyphs conversion: {bytesPerGlyph:F1} bytes per glyph");
        await Assert.That(shortCount).IsEqualTo(ShortRun);
        await Assert.That(longCount).IsEqualTo(LongRun);
        await Assert.That(bytesPerGlyph).IsLessThanOrEqualTo(BytesPerGlyphBound);
    }

    /// <summary>A typeface that is not initialized still refuses its metric views and direct reads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnUninitializedTypefaceStillRefusesItsMetrics()
    {
        var face = new GlyphTypeface();

        await Assert.That(() => face.AdvanceWidths).Throws<InvalidOperationException>();
        await Assert.That(() => face.AdvanceHeights).Throws<InvalidOperationException>();
        await Assert.That(() => face.ReadAdvanceWidth(0)).Throws<InvalidOperationException>();
        await Assert.That(() => face.ReadAdvanceHeight(0)).Throws<InvalidOperationException>();
    }

    /// <summary>Measures the average allocation of converting a glyphs element after a font size change.</summary>
    /// <param name="uri">The font file.</param>
    /// <param name="characters">The number of characters of the element.</param>
    /// <param name="count">The number of glyphs of the last run.</param>
    /// <returns>The average bytes per conversion.</returns>
    private static double MeasureConversion(Uri uri, int characters, out int count)
    {
        var glyphs = new Glyphs { FontUri = uri, FontRenderingEmSize = EmSize, UnicodeString = new('a', characters) };
        count = glyphs.ToGlyphRun()!.GlyphIndices.Count;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Conversions; index++)
        {
            glyphs.FontRenderingEmSize = EmSize + (index & 1) + 1;
            count = glyphs.ToGlyphRun()!.GlyphIndices.Count;
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Conversions;
    }
}
