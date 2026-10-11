// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Reflection;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the basic GlyphRun initialization lifecycle.</summary>
[SuppressMessage("Style", "SST1471", Justification = "Numeric literals are WPF contract test inputs and expected values.")]
public sealed class GlyphRunInitializationTests
{
    /// <summary>Successful initialization exposes the face, glyph indices and rounded advances.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitializesAndStoresAdvances()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var face = new GlyphTypeface(fixture.Uri);
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        init.BeginInit();
        run.GlyphTypeface = face;
        run.GlyphIndices = [1, 2];
        run.AdvanceWidths = [1.234, 2.346];
        run.FontRenderingEmSize = 10;
        init.EndInit();

        await Assert.That(run.GlyphTypeface).IsSameReferenceAs(face);
        await Assert.That(run.GlyphIndices.Count).IsEqualTo(2);
        await Assert.That(run.AdvanceWidths[0]).IsEqualTo(1.23);
        await Assert.That(run.AdvanceWidths[1]).IsEqualTo(2.35);
        await Assert.That(run.PixelsPerDip).IsEqualTo(1);
        await Assert.That(init.BeginInit).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>A failed EndInit leaves initialization open for correction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedInitializationCanBeRepaired()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        await Assert.That(() => run.GlyphTypeface).ThrowsExactly<InvalidOperationException>();
        init.BeginInit();
        run.GlyphTypeface = new(fixture.Uri);
        run.GlyphIndices = [1, 2];
        run.AdvanceWidths = [1];
        await Assert.That(init.EndInit).ThrowsExactly<ArgumentException>();
        run.AdvanceWidths = [1, 2];
        init.EndInit();
        await Assert.That(run.AdvanceWidths.Count).IsEqualTo(2);
    }

    /// <summary>An empty non-null offset list is rejected without terminating the process.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyOffsetsCanBeRepaired()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        init.BeginInit();
        run.GlyphTypeface = new(fixture.Uri);
        run.GlyphIndices = [1];
        run.AdvanceWidths = [1];
        run.FontRenderingEmSize = 10;
        run.GlyphOffsets = [];
        var error = await Assert.That(init.EndInit).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsEqualTo("glyphOffsets");
        run.GlyphOffsets = null!;
        init.EndInit();
        await Assert.That(run.GlyphOffsets).IsNull();
    }

    /// <summary>The implemented reference-type properties retain WPF's oblivious nullability metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclaredNullabilityMatchesWpfReference()
    {
        var context = new NullabilityInfoContext();
        var type = typeof(GlyphRun);
        var face = type.GetProperty(nameof(GlyphRun.GlyphTypeface))!;
        var indices = type.GetProperty(nameof(GlyphRun.GlyphIndices))!;
        var advances = type.GetProperty(nameof(GlyphRun.AdvanceWidths))!;
        var offsets = type.GetProperty(nameof(GlyphRun.GlyphOffsets))!;
        await Assert.That(context.Create(face).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(indices).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(advances).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(offsets).ReadState).IsEqualTo(NullabilityState.Unknown);
    }
}
