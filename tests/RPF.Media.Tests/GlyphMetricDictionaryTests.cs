// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;

namespace RPF.Media.Tests;

/// <summary>Checks the WPF-compatible read-only glyph metric collection.</summary>
public sealed class GlyphMetricDictionaryTests
{
    /// <summary>The number of glyphs in the sample view.</summary>
    private const ushort SampleGlyphCount = 3;

    /// <summary>The last valid index in the sample view.</summary>
    private const ushort LastGlyph = 2;

    /// <summary>The scale used by the sample metric accessor.</summary>
    private const double Half = 0.5;

    /// <summary>The sentinel that surrounds copied values.</summary>
    private const int Sentinel = 99;

    /// <summary>The arbitrary replacement passed to mutation methods.</summary>
    private const int Replacement = 5;

    /// <summary>The arbitrary index outside the sample font.</summary>
    private const ushort OutOfRangeGlyph = 17;

    /// <summary>Keys, values and entries enumerate every glyph in numeric order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesKeysValuesAndEntriesInGlyphOrder()
    {
        var metrics = Create();
        await Assert.That(metrics.Count).IsEqualTo((int)SampleGlyphCount);
        await Assert.That(metrics.IsReadOnly).IsTrue();
        await Assert.That(string.Join(",", metrics.Keys)).IsEqualTo("0,1,2");
        var values = new double[SampleGlyphCount];
        var valueIndex = 0;
        foreach (var value in metrics.Values)
        {
            values[valueIndex] = value;
            valueIndex++;
        }

        await Assert.That(valueIndex).IsEqualTo((int)SampleGlyphCount);
        await Assert.That(values[0]).IsEqualTo(0);
        await Assert.That(values[1]).IsEqualTo(Half);
        await Assert.That(values[2]).IsEqualTo(1);
        var entryKeys = new ushort[SampleGlyphCount];
        var entryIndex = 0;
        foreach (var item in metrics)
        {
            entryKeys[entryIndex] = item.Key;
            entryIndex++;
        }

        await Assert.That(entryIndex).IsEqualTo((int)SampleGlyphCount);
        await Assert.That(string.Join(",", entryKeys)).IsEqualTo("0,1,2");
        await Assert.That(((IEnumerable)metrics).GetEnumerator().MoveNext()).IsTrue();
        await Assert.That(metrics.Keys.IsReadOnly).IsTrue();
        await Assert.That(metrics.Values.IsReadOnly).IsTrue();
    }

    /// <summary>Membership checks key bounds, and TryGetValue does not invoke a missing key.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LookupAndPairMembershipFollowWpfKeyRules()
    {
        var calls = 0;
        var metrics = new GlyphMetricDictionary(SampleGlyphCount, glyph =>
        {
            calls++;
            return glyph * Half;
        });
        await Assert.That(metrics.ContainsKey(LastGlyph)).IsTrue();
        await Assert.That(metrics.ContainsKey(SampleGlyphCount)).IsFalse();
        await Assert.That(metrics.Contains(new(1, -Sentinel))).IsTrue();
        await Assert.That(metrics.Contains(new(SampleGlyphCount, 0))).IsFalse();
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(metrics.TryGetValue(LastGlyph, out var existing)).IsTrue();
        await Assert.That(existing).IsEqualTo(1);
        await Assert.That(metrics.TryGetValue(SampleGlyphCount, out var missing)).IsFalse();
        await Assert.That(missing).IsEqualTo(0);
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Indexer lookup delegates index validation to the font metric accessor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndexerDelegatesEvenAnOutOfRangeGlyph()
    {
        ushort observed = 0;
        var metrics = new GlyphMetricDictionary(1, glyph =>
        {
            observed = glyph;
            return -1;
        });
        await Assert.That(metrics[OutOfRangeGlyph]).IsEqualTo(-1);
        await Assert.That(observed).IsEqualTo(OutOfRangeGlyph);
    }

    /// <summary>WPF compares value collection membership with the double equality operator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValueMembershipUsesOperatorEquality()
    {
        var metrics = new GlyphMetricDictionary(LastGlyph, static glyph => glyph == 0 ? double.NaN : Half);
        await Assert.That(metrics.Values.Contains(Half)).IsTrue();
        await Assert.That(metrics.Values.Contains(double.NaN)).IsFalse();
        var keys = metrics.Keys;
        await Assert.That(keys.Contains(1)).IsTrue();
        await Assert.That(keys.Contains(LastGlyph)).IsFalse();
    }

    /// <summary>Signed zeros compare equal, while a NaN search still visits every glyph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValueMembershipVisitsGlyphsForNanAndMatchesSignedZero()
    {
        var calls = 0;
        var metrics = new GlyphMetricDictionary(LastGlyph, glyph =>
        {
            calls++;
            return glyph == 0 ? BitConverter.Int64BitsToDouble(long.MinValue) : double.NaN;
        });
        await Assert.That(metrics.Values.Contains(0)).IsTrue();
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(metrics.Values.Contains(double.NaN)).IsFalse();
        await Assert.That(calls).IsEqualTo((int)SampleGlyphCount);
    }

    /// <summary>Copying preserves existing surrounding elements and returns glyph-order values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyToWritesEntriesKeysAndValuesAtTheRequestedOffset()
    {
        var metrics = Create();
        var entries = new KeyValuePair<ushort, double>[5];
        var keys = new ushort[5];
        var values = new double[5];
        keys[0] = Sentinel;
        values[0] = Sentinel;
        metrics.CopyTo(entries, 1);
        metrics.Keys.CopyTo(keys, 1);
        metrics.Values.CopyTo(values, 1);
        await Assert.That(entries[1]).IsEqualTo(new(0, 0));
        await Assert.That(entries[2]).IsEqualTo(new(1, Half));
        await Assert.That(entries[SampleGlyphCount]).IsEqualTo(new(LastGlyph, 1));
        await Assert.That(string.Join(",", keys)).IsEqualTo("99,0,1,2,0");
        await Assert.That(values[0]).IsEqualTo(Sentinel);
        await Assert.That(values[1]).IsEqualTo(0);
        await Assert.That(values[LastGlyph]).IsEqualTo(Half);
        await Assert.That(values[SampleGlyphCount]).IsEqualTo(1);
        await Assert.That(values[4]).IsEqualTo(0);
    }

    /// <summary>WPF rejects null, negative, end and insufficient copy destinations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyToValidatesEveryCollectionDestination()
    {
        var metrics = Create();
        await Assert.That(() => metrics.CopyTo(null!, 0)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => metrics.Keys.CopyTo(null!, 0)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => metrics.Values.CopyTo(null!, 0)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => metrics.CopyTo(new KeyValuePair<ushort, double>[SampleGlyphCount], -1)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => metrics.Keys.CopyTo(new ushort[SampleGlyphCount], SampleGlyphCount)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => metrics.Values.CopyTo(new double[SampleGlyphCount], 1)).ThrowsExactly<ArgumentOutOfRangeException>();
        var empty = new GlyphMetricDictionary(0, static _ => 0);
        await Assert.That(() => empty.CopyTo([], 0)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => empty.Keys.CopyTo([], 0)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => empty.Values.CopyTo([], 0)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Neither the dictionary nor either exposed collection allows mutation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AllMutationOperationsThrowNotSupported()
    {
        var metrics = Create();
        await Assert.That(() => metrics.Add(0, Replacement)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => metrics.Add(new(0, Replacement))).ThrowsExactly<NotSupportedException>();
        await Assert.That(metrics.Clear).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => metrics.Remove((ushort)0)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => metrics.Remove(new KeyValuePair<ushort, double>(0, 0))).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => metrics[0] = Replacement).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => metrics.Keys.Add(0)).ThrowsExactly<NotSupportedException>();
        await Assert.That(metrics.Keys.Clear).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => metrics.Keys.Remove(0)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => metrics.Values.Add(0)).ThrowsExactly<NotSupportedException>();
        await Assert.That(metrics.Values.Clear).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => metrics.Values.Remove(0)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Creates three on-demand metrics with distinguishable values.</summary>
    /// <returns>The metric view.</returns>
    private static GlyphMetricDictionary Create() => new(SampleGlyphCount, static glyph => glyph * Half);
}
