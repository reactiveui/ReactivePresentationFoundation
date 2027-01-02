// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks native WPF explicit vertical advances and bearings independently.</summary>
public sealed class GlyphTypefaceVerticalMetricsContractTests
{
    /// <summary>Vertical words and declared glyph bounds determine all three metrics.</summary>
    /// <param name="variant">The authored metric and glyph-header variant.</param>
    /// <param name="units">The em normalization scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 0x3E8)]
    [Arguments(0, 0x800)]
    [Arguments(0, 0x10)]
    [Arguments(0, 0x4000)]
    [Arguments(1, 0x3E8)]
    [Arguments(0x2, 0x3E8)]
    [Arguments(0x3, 0x3E8)]
    public async Task ExplicitVerticalMetricsUseUnsignedAdvancesAndSignedBearings(int variant, int units)
    {
        var face = CreateFace(variant, units);
        int[] advances = [0, 0x4B0, 0xFFFF, 0x384, 0x3E8, 0x2BC, 0x44C];
        int[] tops = [-0x8000, 0x4B, 0x7FFF, -0x1E, 0x28, 0x5A, -0x64];
        int[] heights = [0, 0x258, 0x1F5, 0x12D, 0x12D, 0, 0x258];
        int[] minima = [0, 0, 0, 1, 1, 0, 0];
        minima[1] = variant == 0x2 ? -0x64 : 0;
        minima[0x6] = variant == 0x3 ? -0x12C : 0;
        heights[1] = variant == 0x2 ? 0x2BC : 0x258;
        heights[0x6] = variant == 0x3 ? 0x44C : 0x258;
        for (ushort glyph = 0; glyph < ControlledTrueTypeFont.GlyphCount; glyph++)
        {
            var advance = variant == 1 ? 0 : advances[glyph];
            var bottom = unchecked((short)(advance - tops[glyph] - heights[glyph]));
            var origin = unchecked((short)(tops[glyph] + heights[glyph] + minima[glyph]));
            var distance = advance - origin - bottom;
            await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).IsEqualTo(distance * (1D / units));
            await Assert.That(face.AdvanceHeights[glyph]).IsEqualTo(advance * (1D / units));
            await Assert.That(face.TopSideBearings[glyph]).IsEqualTo(tops[glyph] * (1D / units));
            await Assert.That(face.BottomSideBearings[glyph]).IsEqualTo(bottom * (1D / units));
        }
    }

    /// <summary>Absent or unusably short vertical tables synthesize metrics from the font ascent and descent.</summary>
    /// <param name="variant">The absent or empty table observation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(10)]
    [Arguments(11)]
    [Arguments(12)]
    [Arguments(13)]
    public async Task MissingVerticalTablesSynthesizeMetrics(int variant)
    {
        var face = CreateFace(variant, ControlledTrueTypeFont.UnitsPerEm);
        int[] maxima = [0, 0x258, 0x1F5, 0x12E, 0x12E, 0, 0x258];
        int[] minima = [0, 0, 0, 1, 1, 0, 0];
        for (ushort glyph = 0; glyph < ControlledTrueTypeFont.GlyphCount; glyph++)
        {
            await Assert.That(face.AdvanceHeights[glyph]).IsEqualTo(1D);
            await Assert.That(face.TopSideBearings[glyph]).IsEqualTo((0x320 - maxima[glyph]) * (1D / ControlledTrueTypeFont.UnitsPerEm));
            await Assert.That(face.BottomSideBearings[glyph]).IsEqualTo((0xC8 + minima[glyph]) * (1D / ControlledTrueTypeFont.UnitsPerEm));
            await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).IsEqualTo(-minima[glyph] * (1D / ControlledTrueTypeFont.UnitsPerEm));
        }
    }

    /// <summary>Synthesis selects typo words or saturated Windows words independently of selection flags.</summary>
    /// <param name="variant">The OS/2 observation.</param>
    /// <param name="ascent">The expected ascent in font units.</param>
    /// <param name="descent">The expected descent in font units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(20, 0, 0)]
    [Arguments(21, 32_767, 32_767)]
    [Arguments(22, 800, 32_767)]
    [Arguments(24, 800, 0)]
    [Arguments(25, 800, 0)]
    [Arguments(26, 900, 1)]
    [Arguments(27, 900, 32_767)]
    public async Task SynthesizedVerticalMetricsSelectIndependentOs2Words(int variant, int ascent, int descent)
    {
        var face = CreateFace(variant, ControlledTrueTypeFont.UnitsPerEm);
        int[] maxima = [0, 0x258, 0x1F5, 0x12E, 0x12E, 0, 0x258];
        int[] minima = [0, 0, 0, 1, 1, 0, 0];
        for (ushort glyph = 0; glyph < ControlledTrueTypeFont.GlyphCount; glyph++)
        {
            var top = unchecked((short)(ascent - maxima[glyph]));
            var bottom = unchecked((short)(descent + minima[glyph]));
            await Assert.That(face.AdvanceHeights[glyph]).IsEqualTo((ascent + descent) * (1D / ControlledTrueTypeFont.UnitsPerEm));
            await Assert.That(face.TopSideBearings[glyph]).IsEqualTo(top * (1D / ControlledTrueTypeFont.UnitsPerEm));
            await Assert.That(face.BottomSideBearings[glyph]).IsEqualTo(bottom * (1D / ControlledTrueTypeFont.UnitsPerEm));
            await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).IsEqualTo((descent - bottom) * (1D / ControlledTrueTypeFont.UnitsPerEm));
        }
    }

    /// <summary>Synthesized bearings wrap to signed words for extreme glyph bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SynthesizedVerticalMetricsWrapExtremeGlyphBounds()
    {
        var face = CreateFace(0x17, ControlledTrueTypeFont.UnitsPerEm);
        int[] maxima = [0, short.MaxValue, 0x1F5, 0x12E, 0x12E, 0, short.MinValue];
        int[] minima = [0, short.MinValue, 0, 1, 1, 0, short.MaxValue];
        const int ascent = 800;
        const int descent = 32_767;
        for (ushort glyph = 0; glyph < ControlledTrueTypeFont.GlyphCount; glyph++)
        {
            var top = unchecked((short)(ascent - maxima[glyph]));
            var bottom = unchecked((short)(descent + minima[glyph]));
            await Assert.That(face.AdvanceHeights[glyph]).IsEqualTo((ascent + descent) * (1D / ControlledTrueTypeFont.UnitsPerEm));
            await Assert.That(face.TopSideBearings[glyph]).IsEqualTo((double)top / ControlledTrueTypeFont.UnitsPerEm);
            await Assert.That(face.BottomSideBearings[glyph]).IsEqualTo((double)bottom / ControlledTrueTypeFont.UnitsPerEm);
            await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).IsEqualTo((double)(descent - bottom) / ControlledTrueTypeFont.UnitsPerEm);
        }
    }

    /// <summary>Metric dictionaries retain native read-only and range semantics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VerticalMetricCollectionsUseNativeLookupSemantics()
    {
        var face = CreateFace(0, 0x3E8);
        IDictionary<ushort, double>[] maps = [face.AdvanceHeights, face.TopSideBearings, face.BottomSideBearings, face.DistancesFromHorizontalBaselineToBlackBoxBottom];
        await Assert.That(ReferenceEquals(maps[0], face.AdvanceHeights)).IsFalse();
        await Assert.That(ReferenceEquals(maps[1], face.TopSideBearings)).IsFalse();
        await Assert.That(ReferenceEquals(maps[0x2], face.BottomSideBearings)).IsFalse();
        foreach (var map in maps)
        {
            await Assert.That(map.Count).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
            await Assert.That(string.Join(',', map.Keys)).IsEqualTo("0,1,2,3,4,5,6");
            await Assert.That(map.IsReadOnly).IsTrue();
            await Assert.That(map.Contains(new(1, -1))).IsTrue();
            await Assert.That(map.TryGetValue(ushort.MaxValue, out var value)).IsFalse();
            await Assert.That(value).IsEqualTo(0D);
            var error = await Assert.That(() => map[0x7]).ThrowsExactly<ArgumentOutOfRangeException>();
            await Assert.That(error!.ParamName).IsEqualTo("glyphIndex");
            await Assert.That(() => map.Add(0, 1)).ThrowsExactly<NotSupportedException>();
            await Assert.That(() => map[0] = 1).ThrowsExactly<NotSupportedException>();
            await Assert.That(() => map.Remove(0)).ThrowsExactly<NotSupportedException>();
            await Assert.That(map.Clear).ThrowsExactly<NotSupportedException>();
        }
    }

    /// <summary>Nonempty truncated arrays and invalid long-metric counts fail lazily for every glyph.</summary>
    /// <param name="variant">The malformed vertical table.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0xE)]
    [Arguments(0xF)]
    [Arguments(0x10)]
    [Arguments(0x11)]
    public async Task MalformedVerticalTablesFailOnValueAccess(int variant)
    {
        var face = CreateFace(variant, 0x3E8);
        foreach (var map in new[] { face.AdvanceHeights, face.TopSideBearings, face.BottomSideBearings, face.DistancesFromHorizontalBaselineToBlackBoxBottom })
        {
            await Assert.That(map.Count).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
            for (ushort glyph = 0; glyph < ControlledTrueTypeFont.GlyphCount; glyph++)
            {
                await Assert.That(() => map[glyph]).ThrowsExactly<FileFormatException>();
            }
        }
    }

    /// <summary>Initializes an independent native font retained for its cache lifetime.</summary>
    /// <param name="variant">The authored mutation.</param>
    /// <param name="units">The design scale.</param>
    /// <returns>The initialized face.</returns>
    private static GlyphTypeface CreateFace(int variant, int units) => new(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateVerticalMetrics(variant, units)).Uri);
}
