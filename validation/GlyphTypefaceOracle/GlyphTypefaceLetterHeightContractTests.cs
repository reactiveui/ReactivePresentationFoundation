// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks native WPF letter-height source selection, bounds and lifetime.</summary>
public sealed class GlyphTypefaceLetterHeightContractTests
{
    /// <summary>Only version two or later with at least 96 bytes exposes raw heights.</summary>
    /// <param name="version">The OS/2 version.</param>
    /// <param name="length">The table length.</param>
    /// <param name="cap">The observed cap design height.</param>
    /// <param name="x">The observed x design height.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(0, 96, 600, 501)]
    [Arguments(1, 96, 600, 501)]
    [Arguments(2, 95, 600, 501)]
    [Arguments(2, 96, 719, 413)]
    [Arguments(3, 96, 719, 413)]
    [Arguments(4, 95, 600, 501)]
    [Arguments(4, 96, 719, 413)]
    [Arguments(5, 96, 719, 413)]
    [Arguments(4, 78, 600, 501)]
    [Arguments(4, 90, 600, 501)]
    [Arguments(4, -2, 600, 501)]
    public Task RawHeightsRequireVersionAndCompleteTable(int version, int length, int cap, int x) =>
        Check(ControlledTrueTypeFont.CreateLetterHeights(version: version, length: length, variant: 1), 0x3E8, cap, x);

    /// <summary>Cap and x independently accept their own bounds and otherwise use mapped header maxima.</summary>
    /// <param name="height">The shared raw input height.</param>
    /// <param name="cap">The expected cap height.</param>
    /// <param name="x">The expected x height.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(-1, 777, 333)]
    [Arguments(0, 777, 333)]
    [Arguments(1, 777, 333)]
    [Arguments(99, 777, 333)]
    [Arguments(100, 777, 333)]
    [Arguments(101, 101, 101)]
    [Arguments(899, 899, 899)]
    [Arguments(900, 900, 333)]
    [Arguments(999, 999, 333)]
    [Arguments(1000, 1000, 333)]
    [Arguments(1001, 777, 333)]
    [Arguments(32_767, 777, 333)]
    public Task RawHeightBoundsAreIndependent(int height, int cap, int x) =>
        Check(ControlledTrueTypeFont.CreateLetterHeights(x: height, cap: height, variant: 0x02), 0x3E8, cap, x);

    /// <summary>Glyph fallback uses yMax even for zero contours and ignores changed yMin.</summary>
    /// <param name="variant">The independent glyph/cmap/loca variant.</param>
    /// <param name="cap">The observed cap height.</param>
    /// <param name="x">The observed x height.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(0, 700, 500)]
    [Arguments(1, 600, 501)]
    [Arguments(2, 777, 333)]
    [Arguments(3, 777, 333)]
    [Arguments(4, 700, 500)]
    [Arguments(5, 700, 500)]
    [Arguments(6, 600, 501)]
    [Arguments(8, 700, 500)]
    [Arguments(9, 700, 500)]
    [Arguments(10, 700, 500)]
    public Task GlyphFallbackUsesMappedHeaderAndValidLocations(int variant, int cap, int x) =>
        Check(ControlledTrueTypeFont.CreateLetterHeights(length: -0x02, variant: variant), 0x3E8, cap, x);

    /// <summary>Mapped maxima obey the same separate thresholds as raw OS/2 heights.</summary>
    /// <param name="height">The shared glyph header maximum.</param>
    /// <param name="cap">The observed cap height.</param>
    /// <param name="x">The observed x height.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(-1, 700, 500)]
    [Arguments(0, 700, 500)]
    [Arguments(100, 700, 500)]
    [Arguments(101, 101, 101)]
    [Arguments(899, 899, 899)]
    [Arguments(900, 900, 500)]
    [Arguments(1000, 1000, 500)]
    [Arguments(1001, 700, 500)]
    [Arguments(32_767, 700, 500)]
    public Task GlyphHeightBoundsAreIndependent(int height, int cap, int x) =>
        Check(ControlledTrueTypeFont.CreateLetterHeights(length: -0x02, variant: 0x07, maxima: (height, height)), 0x3E8, cap, x);

    /// <summary>Fallback fractions truncate in design units, including half-unit ties.</summary>
    /// <param name="units">The independent em scale.</param>
    /// <param name="cap">The observed cap design height.</param>
    /// <param name="x">The observed x design height.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(16, 11, 8)]
    [Arguments(17, 11, 8)]
    [Arguments(19, 13, 9)]
    [Arguments(21, 14, 10)]
    [Arguments(25, 17, 12)]
    [Arguments(35, 24, 17)]
    [Arguments(45, 31, 22)]
    [Arguments(1001, 700, 500)]
    [Arguments(1005, 703, 502)]
    [Arguments(2048, 1433, 1024)]
    public Task MissingSourcesUseTruncatedDesignUnitFractions(int units, int cap, int x) =>
        Check(ControlledTrueTypeFont.CreateLetterHeights(units: units, length: -0x02), units, cap, x);

    /// <summary>Nondecimal scales retain exact raw design-unit division and independent thresholds.</summary>
    /// <param name="units">The em scale.</param>
    /// <param name="height">The raw height.</param>
    /// <param name="cap">The observed cap height.</param>
    /// <param name="x">The observed x height.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(25, 2, 17, 12)]
    [Arguments(25, 3, 3, 3)]
    [Arguments(1001, 100, 700, 500)]
    [Arguments(1001, 101, 101, 101)]
    [Arguments(1001, 900, 900, 900)]
    [Arguments(1001, 901, 901, 500)]
    [Arguments(2048, 413, 413, 413)]
    public Task RawHeightsUseIndependentEmScale(int units, int height, int cap, int x) =>
        Check(ControlledTrueTypeFont.CreateLetterHeights(units: units, x: height, cap: height), units, cap, x);

    /// <summary>Both getters require completed initialization.</summary>
    /// <param name="begin">Whether initialization has begun.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LetterHeightsRequireInitialization(bool begin)
    {
        var face = new GlyphTypeface();
        if (begin)
        {
            ((ISupportInitialize)face).BeginInit();
        }

        _ = await Assert.That(() => face.CapsHeight).ThrowsExactly<InvalidOperationException>();
        _ = await Assert.That(() => face.XHeight).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Cached cap and x heights retain their original values after source replacement.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LetterHeightsRetainInitializedSnapshot()
    {
        const double expectedCapsHeight = (double)0x2CF / 0x3E8;
        const double expectedXHeight = (double)0x19D / 0x3E8;
        var path = WriteFont(ControlledTrueTypeFont.CreateLetterHeights());
        var face = new GlyphTypeface(new Uri(path));
        await Assert.That(face.CapsHeight).IsEqualTo(expectedCapsHeight);
        await Assert.That(face.XHeight).IsEqualTo(expectedXHeight);

        var movedDirectory = Path.Combine(Path.GetTempPath(), $"rpf-letter-height-snapshot-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(movedDirectory);
        var moved = Path.Combine(movedDirectory, "original.ttf");
        File.Move(path, moved);
        FixtureFileLifetime.CreatedPaths.Add(moved);
        await File.WriteAllBytesAsync(path, ControlledTrueTypeFont.CreateLetterHeights(x: 0x14D, cap: 0x309));
        await Assert.That(face.CapsHeight).IsEqualTo(expectedCapsHeight);
        await Assert.That(face.XHeight).IsEqualTo(expectedXHeight);
    }

    /// <summary>Asserts the two independently recorded design-unit results.</summary>
    /// <param name="font">The controlled source bytes.</param>
    /// <param name="units">The em scale.</param>
    /// <param name="cap">The observed cap height.</param>
    /// <param name="x">The observed x height.</param>
    /// <returns>The assertions.</returns>
    private static async Task Check(byte[] font, int units, int cap, int x)
    {
        var face = new GlyphTypeface(new Uri(WriteFont(font)));
        await Assert.That(face.CapsHeight).IsEqualTo((double)cap / units);
        await Assert.That(face.XHeight).IsEqualTo((double)x / units);
    }

    /// <summary>Keeps each native cache source in its own directory.</summary>
    /// <param name="font">The independent source bytes.</param>
    /// <returns>The unique absolute font path.</returns>
    private static string WriteFont(byte[] font)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-letter-height-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "letters.ttf");
        File.WriteAllBytes(path, font);
        FixtureFileLifetime.CreatedPaths.Add(path);
        return path;
    }
}
