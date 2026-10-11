// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Reflection;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks collection of glyph usage from initialized runs.</summary>
[SuppressMessage("Style", "SST1471", Justification = "Numeric literals identify glyph indices used in the WPF contract examples.")]
public sealed class FontEmbeddingManagerTests
{
    /// <summary>Runs accumulate distinct glyphs and expose live key collections.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecordsAndAccumulatesGlyphs()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var face = new GlyphTypeface(fixture.Uri);
        var manager = new FontEmbeddingManager();
        var uris = manager.GlyphTypefaceUris;
        manager.RecordUsage(CreateRun(face, [1, 2, 1]));
        var glyphs = manager.GetUsedGlyphs(fixture.Uri);
        manager.RecordUsage(CreateRun(face, [2, 3]));

        await Assert.That(uris.Count).IsEqualTo(1);
        await Assert.That(uris.Contains(fixture.Uri)).IsTrue();
        await Assert.That(glyphs.Count).IsEqualTo(3);
        await Assert.That(glyphs.Contains(1)).IsTrue();
        await Assert.That(glyphs.Contains(2)).IsTrue();
        await Assert.That(glyphs.Contains(3)).IsTrue();
        await Assert.That(() => glyphs.Add(4)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Null runs, incomplete runs and unknown font URIs are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsInvalidUsage()
    {
        var manager = new FontEmbeddingManager();
        await Assert.That(() => manager.RecordUsage(null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => manager.RecordUsage(new(1))).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => manager.GetUsedGlyphs(new("file:///missing.ttf"))).ThrowsExactly<KeyNotFoundException>();
        await Assert.That(() => manager.GetUsedGlyphs(null!)).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>Font collection face fragments identify separate recorded glyph sets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DistinguishesFontCollectionFaces()
    {
        var bytes = ControlledTrueTypeFont.CreateCollection(false, Guid.NewGuid().ToString("N"));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        var firstUri = new Uri($"{fixture.Uri.AbsoluteUri}#0");
        var secondUri = new Uri($"{fixture.Uri.AbsoluteUri}#1");
        var manager = new FontEmbeddingManager();
        manager.RecordUsage(CreateRun(new(firstUri), [1]));
        manager.RecordUsage(CreateRun(new(secondUri), [2]));

        await Assert.That(manager.GlyphTypefaceUris.Count).IsEqualTo(2);
        await Assert.That(manager.GetUsedGlyphs(firstUri).Contains(1)).IsTrue();
        await Assert.That(manager.GetUsedGlyphs(firstUri).Contains(2)).IsFalse();
        await Assert.That(manager.GetUsedGlyphs(secondUri).Contains(2)).IsTrue();
    }

    /// <summary>The declared reference-type nullability remains oblivious as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclaredNullabilityMatchesWpfReference()
    {
        var context = new NullabilityInfoContext();
        var type = typeof(FontEmbeddingManager);
        var property = type.GetProperty(nameof(FontEmbeddingManager.GlyphTypefaceUris))!;
        var propertyInfo = context.Create(property);
        var record = type.GetMethod(nameof(FontEmbeddingManager.RecordUsage))!;
        var lookup = type.GetMethod(nameof(FontEmbeddingManager.GetUsedGlyphs))!;
        await Assert.That(propertyInfo.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(propertyInfo.GenericTypeArguments[0].ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(record.GetParameters()[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(lookup.GetParameters()[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(lookup.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Creates an initialized run with one advance per glyph.</summary>
    /// <param name="face">The font face.</param>
    /// <param name="glyphs">The glyph indices.</param>
    /// <returns>The initialized run.</returns>
    private static GlyphRun CreateRun(GlyphTypeface face, IList<ushort> glyphs)
    {
        var run = new GlyphRun(1);
        var initialization = (ISupportInitialize)run;
        initialization.BeginInit();
        run.GlyphTypeface = face;
        run.GlyphIndices = glyphs;
        run.AdvanceWidths = new double[glyphs.Count];
        run.FontRenderingEmSize = 10;
        initialization.EndInit();
        return run;
    }
}
