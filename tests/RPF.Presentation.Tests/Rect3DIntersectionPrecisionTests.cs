// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks the calculated extents of intersecting bounds.</summary>
public sealed class Rect3DIntersectionPrecisionTests
{
    /// <summary>The computed extent retains the sign of zero on every axis.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TouchingZeroExtentsRetainTheirNegativeSigns()
    {
        var negativeZero = BitConverter.Int64BitsToDouble(long.MinValue);
        var first = new Rect3D(0, 0, 0, negativeZero, negativeZero, negativeZero);
        var second = new Rect3D(negativeZero, negativeZero, negativeZero, negativeZero, negativeZero, negativeZero);
        var result = Rect3D.Intersect(first, second);
        await Assert.That(result.IsEmpty).IsFalse();
        await Assert.That(result.SizeX).IsEqualTo(0);
        await Assert.That(double.IsNegative(result.SizeX)).IsTrue();
        await Assert.That(double.IsNegative(result.SizeY)).IsTrue();
        await Assert.That(double.IsNegative(result.SizeZ)).IsTrue();
    }

    /// <summary>Non-overlapping bounds produce an empty intersection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisjointBoundsProduceEmptyIntersection()
    {
        const double outside = 2;
        var first = new Rect3D(0, 0, 0, 1, 1, 1);
        first.Intersect(new(outside, 0, 0, 1, 1, 1));
        await Assert.That(first.IsEmpty).IsTrue();
    }
}
