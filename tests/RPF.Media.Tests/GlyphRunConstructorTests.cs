// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks direct glyph-run construction and caller-owned data.</summary>
public sealed class GlyphRunConstructorTests
{
    /// <summary>The direct constructor preserves every supplied list and initializes immediately.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetainsCallerLists()
    {
        const double renderingSize = 10;
        const double advance = 1.234;
        const float pixelsPerDip = 2;
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture().Uri);
        ushort[] indices = [1];
        double[] advances = [advance];
        Point[] offsets = [new(advance, advance)];
        char[] characters = ['a'];
        ushort[] clusters = [0];
        bool[] carets = [true, false];
        var language = XmlLanguage.GetLanguage("en-us");
        var run = new GlyphRun(face, 0, false, renderingSize, pixelsPerDip, indices, default, advances, offsets, characters, "device", clusters, carets, language);
        await Assert.That(run.GlyphTypeface).IsSameReferenceAs(face);
        await Assert.That(run.GlyphIndices).IsSameReferenceAs(indices);
        await Assert.That(run.AdvanceWidths).IsSameReferenceAs(advances);
        await Assert.That(run.GlyphOffsets).IsSameReferenceAs(offsets);
        await Assert.That(run.Characters).IsSameReferenceAs(characters);
        await Assert.That(run.ClusterMap).IsSameReferenceAs(clusters);
        await Assert.That(run.CaretStops).IsSameReferenceAs(carets);
        await Assert.That(run.Language).IsSameReferenceAs(language);
        await Assert.That(run.DeviceFontName).IsEqualTo("device");
        await Assert.That(run.PixelsPerDip).IsEqualTo(pixelsPerDip);
        await Assert.That(run.AdvanceWidths[0]).IsEqualTo(advance);
        await Assert.That(((ISupportInitialize)run).BeginInit).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.FontRenderingEmSize = 0).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Rendering size is validated before required reference arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidatesRenderingSizeFirst()
    {
        var error = await Assert.That(static () => new GlyphRun(null!, 0, false, double.NaN, 1, null!, default, null!, null!, null!, null!, null!, null!, null!))
            .ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(error!.ParamName).IsEqualTo("renderingEmSize");
    }

    /// <summary>Negative zero is accepted by the fast path and rejected by fallback validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NegativeZeroUsesWpfValidationPaths()
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture().Uri);
        var run = new GlyphRun(face, 0, false, -0.0, 1, [1], default, [0], null!, null!, null!, null!, null!, null!);
        await Assert.That(double.IsNegative(run.FontRenderingEmSize)).IsTrue();
        var error = await Assert.That(static () => new GlyphRun(null!, 0, false, -0.0, 1, [1], default, [0], null!, null!, null!, null!, null!, null!))
            .ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(error!.ParamName).IsEqualTo("renderingEmSize");
    }

    /// <summary>Empty offsets produce the deterministic safety exception used by initialization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsEmptyOffsetsSafely()
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture().Uri);
        var error = await Assert.That(() => new GlyphRun(face, 0, false, 0, 1, [1], default, [0], [], null!, null!, null!, null!, null!)).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsEqualTo("glyphOffsets");
    }
}
