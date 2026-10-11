// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if INDEXED_GLYPH_RUN_WPF_ORACLE
using System.Reflection;
using System.Windows.Media;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;
#endif
using System.Windows.Media.TextFormatting;

namespace RPF.Media.Tests;

/// <summary>Checks the source range and glyph run returned by the formatter's indexed glyph run.</summary>
public sealed class IndexedGlyphRunTests
{
    /// <summary>Construction preserves the source range and original glyph run instance.</summary>
    /// <param name="index">The source index to store.</param>
    /// <param name="length">The source length to store.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(7, 3)]
    [Arguments(0, 0)]
    [Arguments(-1, -2)]
    [Arguments(int.MinValue, int.MaxValue)]
    [Arguments(int.MaxValue, int.MinValue)]
    [Arguments(int.MaxValue, 1)]
    public async Task ConstructorPreservesSourceRangeAndGlyphRun(int index, int length)
    {
        var glyphRun = new GlyphRun(1F);
        var indexedGlyphRun = CreateIndexedGlyphRun(index, length, glyphRun);

        await Assert.That(indexedGlyphRun.TextSourceCharacterIndex).IsEqualTo(index);
        await Assert.That(indexedGlyphRun.TextSourceLength).IsEqualTo(length);
        await Assert.That(ReferenceEquals(indexedGlyphRun.GlyphRun, glyphRun)).IsTrue();
    }

    /// <summary>A null glyph run is stored as supplied by the caller.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task ConstructorPreservesNullGlyphRun()
    {
        var indexedGlyphRun = CreateIndexedGlyphRun(0, 0, null!);

        await Assert.That(indexedGlyphRun.GlyphRun).IsNull();
    }

    /// <summary>Invokes the formatter's internal constructor.</summary>
    /// <param name="index">The source index to store.</param>
    /// <param name="length">The source length to store.</param>
    /// <param name="glyphRun">The glyph run to store.</param>
    /// <returns>The constructed indexed glyph run.</returns>
    private static IndexedGlyphRun CreateIndexedGlyphRun(int index, int length, GlyphRun glyphRun)
    {
#if INDEXED_GLYPH_RUN_WPF_ORACLE
        var constructor = typeof(IndexedGlyphRun).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            [typeof(int), typeof(int), typeof(GlyphRun)],
            modifiers: null)!;
        return (IndexedGlyphRun)constructor.Invoke([index, length, glyphRun]);
#else
        return new(index, length, glyphRun);
#endif
    }
}
