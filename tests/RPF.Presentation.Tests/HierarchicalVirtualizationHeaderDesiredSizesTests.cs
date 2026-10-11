// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks hierarchical header desired sizes against pinned WPF source behavior.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Maintainability",
    "SST1471",
    Justification = "Literal test vectors distinguish logical and pixel dimensions and expose value-copy mutations and equality boundaries.")]
public sealed class HierarchicalVirtualizationHeaderDesiredSizesTests
{
    /// <summary>Construction and property retrieval preserve independent copies of each input size.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructorAndGettersCopyBothSizes()
    {
        var logical = new Size(2, 3);
        var pixel = new Size(41, 53);
        var value = new HierarchicalVirtualizationHeaderDesiredSizes(logicalSize: logical, pixelSize: pixel);
        logical.Width = 99;
        pixel.Height = 101;
        var retrievedLogical = value.LogicalSize;
        var retrievedPixel = value.PixelSize;
        retrievedLogical.Height = 103;
        retrievedPixel.Width = 107;
        await Assert.That(value.LogicalSize.Width).IsEqualTo(2);
        await Assert.That(value.LogicalSize.Height).IsEqualTo(3);
        await Assert.That(value.PixelSize.Width).IsEqualTo(41);
        await Assert.That(value.PixelSize.Height).IsEqualTo(53);
    }

    /// <summary>The default value contains two zero sizes and compares equal to explicit zero construction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultAndZeroConstructionMatch()
    {
        var value = default(HierarchicalVirtualizationHeaderDesiredSizes);
        var zero = new HierarchicalVirtualizationHeaderDesiredSizes(new Size(0, 0), new Size(0, 0));
        await Assert.That(value.LogicalSize.Width).IsEqualTo(0);
        await Assert.That(value.LogicalSize.Height).IsEqualTo(0);
        await Assert.That(value.PixelSize.Width).IsEqualTo(0);
        await Assert.That(value.PixelSize.Height).IsEqualTo(0);
        await Assert.That(value == zero).IsTrue();
        await Assert.That(value != zero).IsFalse();
        await Assert.That(value.Equals(zero)).IsTrue();
        await Assert.That(value.Equals((object)zero)).IsTrue();
        await Assert.That(value.GetHashCode()).IsEqualTo(0);
    }

    /// <summary>Each dimension independently affects both operators and both equality overloads.</summary>
    /// <param name="logicalWidth">The compared logical width.</param>
    /// <param name="logicalHeight">The compared logical height.</param>
    /// <param name="pixelWidth">The compared pixel width.</param>
    /// <param name="pixelHeight">The compared pixel height.</param>
    /// <param name="equal">The expected equality.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(2.0, 3.0, 41.0, 53.0, true)]
    [Arguments(7.0, 3.0, 41.0, 53.0, false)]
    [Arguments(2.0, 7.0, 41.0, 53.0, false)]
    [Arguments(2.0, 3.0, 7.0, 53.0, false)]
    [Arguments(2.0, 3.0, 41.0, 7.0, false)]
    [Arguments(7.0, 11.0, 13.0, 17.0, false)]
    public async Task EqualityDistinguishesEveryDimension(double logicalWidth, double logicalHeight, double pixelWidth, double pixelHeight, bool equal)
    {
        var left = new HierarchicalVirtualizationHeaderDesiredSizes(new Size(2, 3), new Size(41, 53));
        var right = new HierarchicalVirtualizationHeaderDesiredSizes(new Size(logicalWidth, logicalHeight), new Size(pixelWidth, pixelHeight));
        await Assert.That(left == right).IsEqualTo(equal);
        await Assert.That(right == left).IsEqualTo(equal);
        await Assert.That(left != right).IsEqualTo(!equal);
        await Assert.That(right != left).IsEqualTo(!equal);
        await Assert.That(left.Equals(comparisonHeaderSizes: right)).IsEqualTo(equal);
        await Assert.That(left.Equals(oCompare: (object)right)).IsEqualTo(equal);
    }

    /// <summary>Object equality rejects null and unrelated boxed values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ObjectEqualityRejectsNullAndOtherTypes()
    {
        var value = new HierarchicalVirtualizationHeaderDesiredSizes(new Size(2, 3), new Size(41, 53));
        await Assert.That(value.Equals((object?)null)).IsFalse();
        await Assert.That(value.Equals((object)new Size(2, 3))).IsFalse();
        await Assert.That(value.Equals("header")).IsFalse();
    }

    /// <summary>NaN in any dimension makes even copied values unequal, unlike Size.Equals.</summary>
    /// <param name="logicalWidth">The logical width.</param>
    /// <param name="logicalHeight">The logical height.</param>
    /// <param name="pixelWidth">The pixel width.</param>
    /// <param name="pixelHeight">The pixel height.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(double.NaN, 3.0, 41.0, 53.0)]
    [Arguments(2.0, double.NaN, 41.0, 53.0)]
    [Arguments(2.0, 3.0, double.NaN, 53.0)]
    [Arguments(2.0, 3.0, 41.0, double.NaN)]
    public async Task NaNUsesSizeOperatorsInEveryEqualityPath(double logicalWidth, double logicalHeight, double pixelWidth, double pixelHeight)
    {
        var value = new HierarchicalVirtualizationHeaderDesiredSizes(new Size(logicalWidth, logicalHeight), new Size(pixelWidth, pixelHeight));
        var copy = value;
        await Assert.That(value.LogicalSize.Equals(copy.LogicalSize)).IsTrue();
        await Assert.That(value.PixelSize.Equals(copy.PixelSize)).IsTrue();
        await Assert.That(value == copy).IsFalse();
        await Assert.That(value != copy).IsTrue();
        await Assert.That(value.Equals(copy)).IsFalse();
        await Assert.That(value.Equals((object)copy)).IsFalse();
        await Assert.That(value.GetHashCode()).IsEqualTo(copy.GetHashCode());
    }

    /// <summary>Empty sentinels remain distinct from zeros and survive in either stored size.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptySizesRemainSentinels()
    {
        var both = new HierarchicalVirtualizationHeaderDesiredSizes(Size.Empty, Size.Empty);
        var logicalOnly = new HierarchicalVirtualizationHeaderDesiredSizes(Size.Empty, default);
        var pixelOnly = new HierarchicalVirtualizationHeaderDesiredSizes(default, Size.Empty);
        var copy = new HierarchicalVirtualizationHeaderDesiredSizes(Size.Empty, Size.Empty);
        await Assert.That(both.LogicalSize.IsEmpty).IsTrue();
        await Assert.That(both.PixelSize.IsEmpty).IsTrue();
        await Assert.That(logicalOnly.PixelSize.IsEmpty).IsFalse();
        await Assert.That(pixelOnly.LogicalSize.IsEmpty).IsFalse();
        await Assert.That(both == copy).IsTrue();
        await Assert.That(both != copy).IsFalse();
        await Assert.That(both.Equals(copy)).IsTrue();
        await Assert.That(both.Equals((object)copy)).IsTrue();
        await Assert.That(both == logicalOnly).IsFalse();
        await Assert.That(both == pixelOnly).IsFalse();
        await Assert.That(both.GetHashCode()).IsEqualTo(0);
    }

    /// <summary>Positive infinity and signed zero remain accepted and compare by numeric value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InfinityAndSignedZeroPreserveSizeBehavior()
    {
        var value = new HierarchicalVirtualizationHeaderDesiredSizes(new Size(double.PositiveInfinity, -0.0), new Size(0, double.PositiveInfinity));
        var equivalent = new HierarchicalVirtualizationHeaderDesiredSizes(new Size(double.PositiveInfinity, 0), new Size(-0.0, double.PositiveInfinity));
        await Assert.That(double.IsPositiveInfinity(value.LogicalSize.Width)).IsTrue();
        await Assert.That(BitConverter.DoubleToInt64Bits(value.LogicalSize.Height)).IsEqualTo(long.MinValue);
        await Assert.That(double.IsPositiveInfinity(value.PixelSize.Height)).IsTrue();
        await Assert.That(value == equivalent).IsTrue();
        await Assert.That(value != equivalent).IsFalse();
        await Assert.That(value.Equals(equivalent)).IsTrue();
        await Assert.That(value.GetHashCode()).IsEqualTo(equivalent.GetHashCode());
    }

    /// <summary>Hashing uses the exclusive OR of both stored size hashes, with equal components cancelling.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HashUsesBothSizeComponents()
    {
        var logical = new Size(2, 3);
        var pixel = new Size(41, 53);
        var value = new HierarchicalVirtualizationHeaderDesiredSizes(logical, pixel);
        var swapped = new HierarchicalVirtualizationHeaderDesiredSizes(pixel, logical);
        var repeated = new HierarchicalVirtualizationHeaderDesiredSizes(logical, logical);
        var emptyLogical = new HierarchicalVirtualizationHeaderDesiredSizes(Size.Empty, pixel);
        var emptyPixel = new HierarchicalVirtualizationHeaderDesiredSizes(logical, Size.Empty);
        await Assert.That(value.GetHashCode()).IsEqualTo(logical.GetHashCode() ^ pixel.GetHashCode());
        await Assert.That(swapped.GetHashCode()).IsEqualTo(value.GetHashCode());
        await Assert.That(swapped == value).IsFalse();
        await Assert.That(repeated.GetHashCode()).IsEqualTo(0);
        await Assert.That(emptyLogical.GetHashCode()).IsEqualTo(pixel.GetHashCode());
        await Assert.That(emptyPixel.GetHashCode()).IsEqualTo(logical.GetHashCode());
    }
}
