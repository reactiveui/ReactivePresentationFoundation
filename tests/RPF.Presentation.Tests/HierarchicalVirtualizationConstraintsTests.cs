// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks hierarchical virtualization constraints against the pinned WPF source contract.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Maintainability",
    "SST1471",
    Justification = "Literal test vectors expose cache and viewport component order, value-copy mutations, special values, and canonical hash results.")]
public sealed class HierarchicalVirtualizationConstraintsTests
{
    /// <summary>Checks the implicit default retains all zero values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultValueHasZeroCachePixelUnitsAndZeroViewport()
    {
        HierarchicalVirtualizationConstraints value = default;
        await Assert.That(value.CacheLength.CacheBeforeViewport).IsEqualTo(0);
        await Assert.That(value.CacheLength.CacheAfterViewport).IsEqualTo(0);
        await Assert.That(value.CacheLengthUnit).IsEqualTo(VirtualizationCacheLengthUnit.Pixel);
        await Assert.That(value.Viewport.X).IsEqualTo(0);
        await Assert.That(value.Viewport.Y).IsEqualTo(0);
        await Assert.That(value.Viewport.Width).IsEqualTo(0);
        await Assert.That(value.Viewport.Height).IsEqualTo(0);
        await Assert.That(value.GetHashCode()).IsEqualTo(0);
    }

    /// <summary>Checks the constructor preserves argument order, negative cache values, and every unit value.</summary>
    /// <param name="unit">The unit value, including values outside the named enumeration.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(-1)]
    [Arguments(int.MinValue)]
    [Arguments(int.MaxValue)]
    public async Task ConstructorStoresAllArgumentsWithoutValidation(int unit)
    {
        var value = new HierarchicalVirtualizationConstraints(
            new VirtualizationCacheLength(-7.25, 13.5),
            (VirtualizationCacheLengthUnit)unit,
            new Rect(-11.5, 17.25, 23.75, 29.5));
        await Assert.That(value.CacheLength.CacheBeforeViewport).IsEqualTo(-7.25);
        await Assert.That(value.CacheLength.CacheAfterViewport).IsEqualTo(13.5);
        await Assert.That((int)value.CacheLengthUnit).IsEqualTo(unit);
        await Assert.That(value.Viewport.X).IsEqualTo(-11.5);
        await Assert.That(value.Viewport.Y).IsEqualTo(17.25);
        await Assert.That(value.Viewport.Width).IsEqualTo(23.75);
        await Assert.That(value.Viewport.Height).IsEqualTo(29.5);
    }

    /// <summary>Checks value storage preserves signed zeros, infinities, empty bounds, and NaN payload bits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructorRetainsSpecialValueBitsAndEmptyViewport()
    {
        var negativeZero = BitConverter.Int64BitsToDouble(long.MinValue);
        var payload = BitConverter.Int64BitsToDouble(0x7ff8000000001234);
        var value = new HierarchicalVirtualizationConstraints(
            new VirtualizationCacheLength(negativeZero, double.NegativeInfinity),
            VirtualizationCacheLengthUnit.Page,
            new Rect(payload, double.NegativeInfinity, double.PositiveInfinity, negativeZero));
        await Assert.That(BitConverter.DoubleToInt64Bits(value.CacheLength.CacheBeforeViewport)).IsEqualTo(long.MinValue);
        await Assert.That(value.CacheLength.CacheAfterViewport).IsEqualTo(double.NegativeInfinity);
        await Assert.That(BitConverter.DoubleToInt64Bits(value.Viewport.X)).IsEqualTo(0x7ff8000000001234L);
        await Assert.That(value.Viewport.Y).IsEqualTo(double.NegativeInfinity);
        await Assert.That(value.Viewport.Width).IsEqualTo(double.PositiveInfinity);
        await Assert.That(BitConverter.DoubleToInt64Bits(value.Viewport.Height)).IsEqualTo(long.MinValue);
        var empty = new HierarchicalVirtualizationConstraints(default, VirtualizationCacheLengthUnit.Pixel, Rect.Empty);
        await Assert.That(empty.Viewport.IsEmpty).IsTrue();
        await Assert.That(empty == new HierarchicalVirtualizationConstraints(default, VirtualizationCacheLengthUnit.Pixel, Rect.Empty)).IsTrue();
        await Assert.That(empty != new HierarchicalVirtualizationConstraints(default, VirtualizationCacheLengthUnit.Pixel, Rect.Empty)).IsFalse();
    }

    /// <summary>Checks constructor arguments and property results remain independent value copies.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ViewportAndCachePropertiesReturnStoredValueCopies()
    {
        var viewport = new Rect(1, 2, 3, 4);
        var cache = new VirtualizationCacheLength(5, 6);
        var value = new HierarchicalVirtualizationConstraints(cache, VirtualizationCacheLengthUnit.Item, viewport);
        viewport.X = 99;
        cache = new(77, 88);
        var returned = value.Viewport;
        returned.Y = 100;
        await Assert.That(value.Viewport.X).IsEqualTo(1);
        await Assert.That(value.Viewport.Y).IsEqualTo(2);
        await Assert.That(value.CacheLength.CacheBeforeViewport).IsEqualTo(5);
        await Assert.That(value.CacheLength.CacheAfterViewport).IsEqualTo(6);
        await Assert.That(viewport.X).IsEqualTo(99);
        await Assert.That(returned.Y).IsEqualTo(100);
        await Assert.That(cache.CacheBeforeViewport).IsEqualTo(77);
    }

    /// <summary>Checks all equality entry points accept matching constraints.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MatchingValuesCompareEqualThroughEveryEntryPoint()
    {
        var left = new HierarchicalVirtualizationConstraints(new VirtualizationCacheLength(3, 5), VirtualizationCacheLengthUnit.Item, new Rect(7, 11, 13, 17));
        var right = new HierarchicalVirtualizationConstraints(new VirtualizationCacheLength(3, 5), VirtualizationCacheLengthUnit.Item, new Rect(7, 11, 13, 17));
        await Assert.That(left == right).IsTrue();
        await Assert.That(left != right).IsFalse();
        await Assert.That(left.Equals(right)).IsTrue();
        await Assert.That(left.Equals((object)right)).IsTrue();
        await Assert.That(left.GetHashCode()).IsEqualTo(right.GetHashCode());
        await Assert.That(left.Equals(null)).IsFalse();
        await Assert.That(left.Equals(new object())).IsFalse();
        await Assert.That(left.Equals(left.CacheLength)).IsFalse();
    }

    /// <summary>Checks each cache component and unit independently reject a comparison.</summary>
    /// <param name="before">The second cache length before the viewport.</param>
    /// <param name="after">The second cache length after the viewport.</param>
    /// <param name="unit">The second cache unit.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(19.0, 5.0, 1)]
    [Arguments(3.0, 23.0, 1)]
    [Arguments(3.0, 5.0, 2)]
    public async Task DifferentCacheOrUnitRejectsBothEqualityOverloads(double before, double after, int unit)
    {
        var left = new HierarchicalVirtualizationConstraints(new VirtualizationCacheLength(3, 5), VirtualizationCacheLengthUnit.Item, new Rect(7, 11, 13, 17));
        var right = new HierarchicalVirtualizationConstraints(new VirtualizationCacheLength(before, after), (VirtualizationCacheLengthUnit)unit, left.Viewport);
        await Assert.That(left == right).IsFalse();
        await Assert.That(left != right).IsTrue();
        await Assert.That(left.Equals(right)).IsFalse();
        await Assert.That(left.Equals((object)right)).IsFalse();
        await Assert.That(right == left).IsFalse();
        await Assert.That(right != left).IsTrue();
    }

    /// <summary>Checks the canonical equality quirk ignores every component of the first viewport.</summary>
    /// <param name="x">The second horizontal position.</param>
    /// <param name="y">The second vertical position.</param>
    /// <param name="width">The second width.</param>
    /// <param name="height">The second height.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(19.0, 11.0, 13.0, 17.0)]
    [Arguments(7.0, 19.0, 13.0, 17.0)]
    [Arguments(7.0, 11.0, 19.0, 17.0)]
    [Arguments(7.0, 11.0, 13.0, 19.0)]
    public async Task DifferentFiniteViewportsSatisfyBothOperators(double x, double y, double width, double height)
    {
        var left = new HierarchicalVirtualizationConstraints(new VirtualizationCacheLength(3, 5), VirtualizationCacheLengthUnit.Item, new Rect(7, 11, 13, 17));
        var right = new HierarchicalVirtualizationConstraints(left.CacheLength, left.CacheLengthUnit, new Rect(x, y, width, height));
        await Assert.That(left == right).IsTrue();
        await Assert.That(left != right).IsTrue();
        await Assert.That(left.Equals(right)).IsTrue();
        await Assert.That(left.Equals((object)right)).IsTrue();
        await Assert.That(right == left).IsTrue();
        await Assert.That(right != left).IsTrue();
    }

    /// <summary>Checks NaN makes the second viewport self-comparison false, preserving operand asymmetry.</summary>
    /// <param name="x">The possibly NaN horizontal position.</param>
    /// <param name="y">The possibly NaN vertical position.</param>
    /// <param name="width">The possibly NaN width.</param>
    /// <param name="height">The possibly NaN height.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(double.NaN, 11.0, 13.0, 17.0)]
    [Arguments(7.0, double.NaN, 13.0, 17.0)]
    [Arguments(7.0, 11.0, double.NaN, 17.0)]
    [Arguments(7.0, 11.0, 13.0, double.NaN)]
    public async Task NaNViewportMakesEqualityDependOnOperandOrder(double x, double y, double width, double height)
    {
        var finite = new HierarchicalVirtualizationConstraints(new VirtualizationCacheLength(3, 5), VirtualizationCacheLengthUnit.Item, new Rect(7, 11, 13, 17));
        var nan = new HierarchicalVirtualizationConstraints(finite.CacheLength, finite.CacheLengthUnit, new Rect(x, y, width, height));
        var copy = nan;
        await Assert.That(finite == nan).IsFalse();
        await Assert.That(nan == finite).IsTrue();
        await Assert.That(finite != nan).IsTrue();
        await Assert.That(nan != finite).IsTrue();
        await Assert.That(nan == copy).IsFalse();
        await Assert.That(nan != copy).IsTrue();
        await Assert.That(finite.Equals(nan)).IsFalse();
        await Assert.That(nan.Equals(finite)).IsTrue();
        await Assert.That(finite.Equals((object)nan)).IsFalse();
        await Assert.That(nan.Equals((object)finite)).IsTrue();
    }

    /// <summary>Checks cache infinities and signed zeros retain ordinary double equality.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SignedZeroAndInfiniteCachesCompareByNumericValue()
    {
        var negativeZero = BitConverter.Int64BitsToDouble(long.MinValue);
        var left = new HierarchicalVirtualizationConstraints(new VirtualizationCacheLength(negativeZero, double.PositiveInfinity), VirtualizationCacheLengthUnit.Page, default);
        var right = new HierarchicalVirtualizationConstraints(new VirtualizationCacheLength(0, double.PositiveInfinity), VirtualizationCacheLengthUnit.Page, default);
        var negativeInfinity = new HierarchicalVirtualizationConstraints(new VirtualizationCacheLength(0, double.NegativeInfinity), VirtualizationCacheLengthUnit.Page, default);
        await Assert.That(left == right).IsTrue();
        await Assert.That(left != right).IsFalse();
        await Assert.That(left == negativeInfinity).IsFalse();
        await Assert.That(left != negativeInfinity).IsTrue();
    }

    /// <summary>Checks hashing includes the viewport even where the equality operator ignores it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HashUsesCacheUnitAndActualViewportDespiteEqualityQuirk()
    {
        var cache = new VirtualizationCacheLength(3, 5);
        var viewport = new Rect(7, 11, 13, 17);
        var otherViewport = new Rect(19, 11, 13, 17);
        var left = new HierarchicalVirtualizationConstraints(cache, VirtualizationCacheLengthUnit.Item, viewport);
        var right = new HierarchicalVirtualizationConstraints(cache, VirtualizationCacheLengthUnit.Item, otherViewport);
        var expected = 8 ^ 1 ^ viewport.GetHashCode();
        var otherExpected = 8 ^ 1 ^ otherViewport.GetHashCode();
        await Assert.That(left.GetHashCode()).IsEqualTo(expected);
        await Assert.That(right.GetHashCode()).IsEqualTo(otherExpected);
        await Assert.That(left == right).IsTrue();
        await Assert.That(left.GetHashCode() == right.GetHashCode()).IsFalse();
    }

    /// <summary>Checks the mutable internal scroll generation starts at zero and is excluded from comparison and hashing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InternalScrollGenerationIsMutableIndependentState()
    {
        var generation = typeof(HierarchicalVirtualizationConstraints).GetProperty("ScrollGeneration", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var original = new HierarchicalVirtualizationConstraints(new VirtualizationCacheLength(3, 5), VirtualizationCacheLengthUnit.Item, new Rect(7, 11, 13, 17));
        object boxed = original;
        object zero = default(HierarchicalVirtualizationConstraints);
        await Assert.That((long)generation.GetValue(boxed)!).IsEqualTo(0L);
        await Assert.That((long)generation.GetValue(zero)!).IsEqualTo(0L);
        generation.SetValue(boxed, long.MaxValue);
        await Assert.That((long)generation.GetValue(boxed)!).IsEqualTo(long.MaxValue);
        var changed = (HierarchicalVirtualizationConstraints)boxed;
        await Assert.That(changed == original).IsTrue();
        await Assert.That(changed != original).IsFalse();
        await Assert.That(changed.Equals(original)).IsTrue();
        await Assert.That(changed.GetHashCode()).IsEqualTo(original.GetHashCode());
        await Assert.That((long)generation.GetValue(original)!).IsEqualTo(0L);
        generation.SetValue(boxed, long.MinValue);
        await Assert.That((long)generation.GetValue(boxed)!).IsEqualTo(long.MinValue);
    }
}
