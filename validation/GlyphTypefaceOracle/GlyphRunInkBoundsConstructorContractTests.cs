// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks native ink caching for the full glyph-run constructor.</summary>
public sealed class GlyphRunInkBoundsConstructorContractTests
{
    /// <summary>The full constructor uses caller-owned lists and caches the first ink result.</summary>
    /// <param name="firstGlyph">The first measured glyph, which may produce an empty box.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    public async Task ConstructorCachesFirstInkBoundsEvenWhenEmpty(int firstGlyph)
    {
        const double renderingSize = 10;
        const double advance = 5;
        const double initialX = 1.234;
        const double initialY = -2.345;
        const double replacementX = 30;
        const double replacementY = 40;
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture().Uri);
        ushort[] glyphs = [1];
        Point[] offsets = [new(initialX, initialY)];
        var run = new GlyphRun(face, 0, false, renderingSize, 1, glyphs, default, [advance], offsets, null, null, null, null, null);

        await Assert.That(ReferenceEquals(run.GlyphOffsets, offsets)).IsTrue();
        glyphs[0] = (ushort)firstGlyph;
        var firstBounds = run.ComputeInkBoundingBox();
        await Assert.That(firstBounds.IsEmpty).IsEqualTo(firstGlyph == 0);

        glyphs[0] = (ushort)(1 - firstGlyph);
        offsets[0] = new(replacementX, replacementY);
        await Assert.That(run.ComputeInkBoundingBox()).IsEqualTo(firstBounds);
    }
}
