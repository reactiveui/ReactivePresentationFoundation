// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media.TextFormatting;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Exercises concurrent misses and warmed reads of a shared face.</summary>
public sealed class FaceAdvanceCacheTests
{
    /// <summary>Warmed glyph lookups require no thread-local managed allocations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WarmedReadsDoNotAllocate()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var cache = new FaceAdvanceCache(new GlyphTypeface(fixture.Uri));
        const int iterations = 10_000;
        var total = 0.0;
        for (var iteration = 0; iteration < iterations; iteration++)
        {
            total += cache.GetAdvance(0);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var iteration = 0; iteration < iterations; iteration++)
        {
            total += cache.GetAdvance(0);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(double.IsFinite(total)).IsTrue();
    }

    /// <summary>Concurrent formatters preserve all cached widths, including missing glyphs.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConcurrentMissesPreserveAdvances()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var face = new GlyphTypeface(fixture.Uri);
        var widths = face.AdvanceWidths;
        const int glyphCount = 4096;
        const int workers = 8;
        const int rounds = 8;
        var expected = new double[glyphCount];
        for (var glyph = 0; glyph < expected.Length; glyph++)
        {
            expected[glyph] = widths.TryGetValue((ushort)glyph, out var width) ? width : 0;
        }

        for (var round = 0; round < rounds; round++)
        {
            var cache = new FaceAdvanceCache(face);
            var mismatches = 0;
            _ = Parallel.For(0, workers, worker =>
            {
                for (var offset = 0; offset < glyphCount; offset++)
                {
                    var glyph = (ushort)((offset + (worker * (glyphCount / workers))) % glyphCount);
                    if (BitConverter.DoubleToInt64Bits(cache.GetAdvance(glyph)) != BitConverter.DoubleToInt64Bits(expected[glyph]))
                    {
                        _ = Interlocked.Increment(ref mismatches);
                    }
                }
            });

            await Assert.That(mismatches).IsEqualTo(0);
            for (var glyph = 0; glyph < glyphCount; glyph++)
            {
                await Assert.That(cache.GetAdvance((ushort)glyph)).IsEqualTo(expected[glyph]);
            }
        }
    }
}
