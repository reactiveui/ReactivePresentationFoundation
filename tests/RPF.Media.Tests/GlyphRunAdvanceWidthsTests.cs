// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Tests;

/// <summary>Checks fixed-size advance storage for glyph-run initialization.</summary>
[SuppressMessage("Style", "SST1471", Justification = "Numeric literals are input and expected-output examples for the WPF contract.")]
public sealed class GlyphRunAdvanceWidthsTests
{
    /// <summary>Small rendering sizes store advances in thousandths of an em.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SmallEmSizeRoundsAndAllowsReplacement()
    {
        var advances = new GlyphRunAdvanceWidths(10, [1.234, 2.346]);
        await Assert.That(advances[0]).IsEqualTo(1.23);
        await Assert.That(advances[1]).IsEqualTo(2.35);
        advances[0] = 0.127;
        await Assert.That(advances[0]).IsEqualTo(0.13);
        await Assert.That(advances.IsReadOnly).IsFalse();
        await Assert.That(() => advances.Add(1)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Large sizes and values retain double precision, including after fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FallsBackToDoubleStorage()
    {
        var largeEm = new GlyphRunAdvanceWidths(49, [1.2345]);
        await Assert.That(largeEm[0]).IsEqualTo(1.2345);
        var advances = new GlyphRunAdvanceWidths(10, [1.234, 2.346]);
        advances[1] = 400;
        advances[0] = 1.2345;
        await Assert.That(advances[0]).IsEqualTo(1.2345);
        await Assert.That(advances[1]).IsEqualTo(400);
    }

    /// <summary>Clearing resets values without changing the collection's size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearRetainsCount()
    {
        var advances = new GlyphRunAdvanceWidths(10, [1, 2]);
        advances.Clear();
        await Assert.That(advances.Count).IsEqualTo(2);
        await Assert.That(advances[0]).IsEqualTo(0);
        await Assert.That(advances[1]).IsEqualTo(0);
    }
}
