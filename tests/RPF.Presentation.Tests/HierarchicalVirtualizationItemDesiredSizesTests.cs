// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Exercises all eight independent dimensions of hierarchical item desired sizes.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Maintainability",
    "SST1471",
    Justification = "Literal test vectors distinguish all eight size slots and dimensions and expose copy mutations and canonical XOR hash behavior.")]
public sealed class HierarchicalVirtualizationItemDesiredSizesTests
{
    /// <summary>Constructor arguments retain their order and properties return independent size copies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorPreservesEverySlotAndCopiesSizes()
    {
        var sizes = DistinctSizes();
        var value = Create(sizes);
        sizes[0] = Size.Empty;
        var actual = Read(value);
        for (var index = 0; index < actual.Length; index++)
        {
            await Assert.That(actual[index].Width).IsEqualTo((index * 2) + 1D);
            await Assert.That(actual[index].Height).IsEqualTo((index * 2) + 2D);
        }

        var returned = value.LogicalSize;
        returned.Width = 99;
        returned.Height = 100;
        await Assert.That(value.LogicalSize.Width).IsEqualTo(1D);
        await Assert.That(value.LogicalSize.Height).IsEqualTo(2D);
        var reassigned = value;
        await Assert.That(reassigned.Equals(value)).IsTrue();
        reassigned = default;
        await Assert.That(reassigned.LogicalSize).IsEqualTo(default(Size));
        await Assert.That(value.PixelSizeAfterViewport).IsEqualTo(new(15, 16));
    }

    /// <summary>Equal finite values traverse every successful comparison and boxed equality path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualValuesAndObjectBoundaries()
    {
        var first = Create(DistinctSizes());
        var second = Create(DistinctSizes());
        await Assert.That(first == second).IsTrue();
        await Assert.That(first != second).IsFalse();
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(first.Equals((object)second)).IsTrue();
        await Assert.That(first.Equals((object?)null)).IsFalse();
        await Assert.That(first.Equals(new object())).IsFalse();
        await Assert.That(first.Equals(new Size(1, 2))).IsFalse();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
    }

    /// <summary>Each width and height independently controls all four equality entry points.</summary>
    /// <param name="slot">The single size to change.</param>
    /// <param name="changeHeight">Whether to change height instead of width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(1, false)]
    [Arguments(2, false)]
    [Arguments(3, false)]
    [Arguments(4, false)]
    [Arguments(5, false)]
    [Arguments(6, false)]
    [Arguments(7, false)]
    [Arguments(0, true)]
    [Arguments(1, true)]
    [Arguments(2, true)]
    [Arguments(3, true)]
    [Arguments(4, true)]
    [Arguments(5, true)]
    [Arguments(6, true)]
    [Arguments(7, true)]
    public async Task EverySlotContributesToEquality(
        int slot,
        bool changeHeight)
    {
        var sizes = DistinctSizes();
        var first = Create(sizes);
        var changed = sizes[slot];
        if (changeHeight)
        {
            changed.Height++;
        }
        else
        {
            changed.Width++;
        }

        sizes[slot] = changed;
        var second = Create(sizes);
        await Assert.That(first == second).IsFalse();
        await Assert.That(second == first).IsFalse();
        await Assert.That(first != second).IsTrue();
        await Assert.That(second != first).IsTrue();
        await Assert.That(first.Equals(second)).IsFalse();
        await Assert.That(first.Equals((object)second)).IsFalse();
    }

    /// <summary>NaN retains operator inequality even when Size.Equals would report equality.</summary>
    /// <param name="slot">The size containing NaN.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(5)]
    [Arguments(6)]
    [Arguments(7)]
    public async Task NaNDoesNotBecomeValueEquality(int slot)
    {
        var sizes = DistinctSizes();
        sizes[slot] = new(double.NaN, double.PositiveInfinity);
        var first = Create(sizes);
        var second = Create(sizes);
        await Assert.That(first == second).IsFalse();
        await Assert.That(first != second).IsTrue();
        await Assert.That(first.Equals(second)).IsFalse();
        await Assert.That(first.Equals((object)second)).IsFalse();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
        await Assert.That(double.IsNaN(Read(first)[slot].Width)).IsTrue();
        await Assert.That(Read(first)[slot].Height).IsEqualTo(double.PositiveInfinity);
    }

    /// <summary>Zero initialization, signed zero, infinite sizes and Empty follow Size operator semantics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultEmptyAndInfiniteSizes()
    {
        var zero = default(HierarchicalVirtualizationItemDesiredSizes);
        var sizes = new Size[8];
        var explicitZero = Create(sizes);
        await Assert.That(zero == explicitZero).IsTrue();
        await Assert.That(zero != explicitZero).IsFalse();
        await Assert.That(zero.GetHashCode()).IsEqualTo(0);
        foreach (var size in Read(zero))
        {
            await Assert.That(size.IsEmpty).IsFalse();
            await Assert.That(size.Width).IsEqualTo(0D);
            await Assert.That(size.Height).IsEqualTo(0D);
        }

        Array.Fill(sizes, new(-0D, 0D));
        var signedZero = Create(sizes);
        await Assert.That(zero == signedZero).IsTrue();
        await Assert.That(zero.GetHashCode()).IsEqualTo(signedZero.GetHashCode());
        Array.Fill(sizes, Size.Empty);
        var empty = Create(sizes);
        var emptyCopy = Create(sizes);
        foreach (var size in Read(empty))
        {
            await Assert.That(size.IsEmpty).IsTrue();
        }

        await Assert.That(empty == emptyCopy).IsTrue();
        await Assert.That(empty != emptyCopy).IsFalse();
        await Assert.That(empty.Equals(emptyCopy)).IsTrue();
        await Assert.That(empty.Equals((object)emptyCopy)).IsTrue();
        await Assert.That(empty.GetHashCode()).IsEqualTo(0);
        await Assert.That(empty == zero).IsFalse();
        await Assert.That(empty != zero).IsTrue();
        Array.Fill(sizes, new(double.PositiveInfinity, double.PositiveInfinity));
        var infinite = Create(sizes);
        var infiniteCopy = Create(sizes);
        await Assert.That(infinite == infiniteCopy).IsTrue();
        await Assert.That(infinite != infiniteCopy).IsFalse();
    }

    /// <summary>Every slot contributes its Size hash, and pairs cancel under canonical XOR hashing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HashUsesEverySizeAndXorCombination()
    {
        var sizes = new Size[8];
        var impulse = new Size(17.25, 29.5);
        var impulseHash = impulse.GetHashCode();
        await Assert.That(impulseHash == 0).IsFalse();
        for (var slot = 0; slot < sizes.Length; slot++)
        {
            Array.Clear(sizes);
            sizes[slot] = impulse;
            await Assert.That(Create(sizes).GetHashCode()).IsEqualTo(impulseHash);
            sizes[(slot + 1) % sizes.Length] = impulse;
            await Assert.That(Create(sizes).GetHashCode()).IsEqualTo(0);
        }

        var distinct = DistinctSizes();
        var expected = 0;
        foreach (var size in distinct)
        {
            expected ^= size.GetHashCode();
        }

        await Assert.That(Create(distinct).GetHashCode()).IsEqualTo(expected);
        Array.Reverse(distinct);
        await Assert.That(Create(distinct).GetHashCode()).IsEqualTo(expected);
    }

    /// <summary>Creates unique dimensions that expose constructor argument transposition.</summary>
    /// <returns>Eight distinct sizes.</returns>
    private static Size[] DistinctSizes() =>
    [
        new(1, 2), new(3, 4), new(5, 6), new(7, 8),
        new(9, 10), new(11, 12), new(13, 14), new(15, 16),
    ];

    /// <summary>Constructs the value from the canonical argument order.</summary>
    /// <param name="sizes">The eight constructor arguments.</param>
    /// <returns>The constructed value.</returns>
    private static HierarchicalVirtualizationItemDesiredSizes Create(Size[] sizes) =>
        new(sizes[0], sizes[1], sizes[2], sizes[3], sizes[4], sizes[5], sizes[6], sizes[7]);

    /// <summary>Reads all properties in constructor order.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>The eight sizes.</returns>
    private static Size[] Read(HierarchicalVirtualizationItemDesiredSizes value) =>
    [
        value.LogicalSize, value.LogicalSizeInViewport, value.LogicalSizeBeforeViewport, value.LogicalSizeAfterViewport,
        value.PixelSize, value.PixelSizeInViewport, value.PixelSizeBeforeViewport, value.PixelSizeAfterViewport,
    ];
}
