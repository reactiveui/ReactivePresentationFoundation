// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks quaternion angle calculation at floating-point boundaries.</summary>
public sealed class QuaternionAngleParityTests
{
    /// <summary>A coefficient whose square underflows.</summary>
    private const double Tiny = 1e-200;

    /// <summary>The first coefficient of an overflowing finite vector part.</summary>
    private const double HugeX = 3e300;

    /// <summary>The second coefficient of an overflowing finite vector part.</summary>
    private const double HugeY = 4e300;

    /// <summary>The matching finite W component.</summary>
    private const double HugeW = 5e300;

    /// <summary>A full rotation in degrees.</summary>
    private const double FullTurn = 360;

    /// <summary>A quarter rotation in degrees.</summary>
    private const double QuarterTurn = 90;

    /// <summary>The tolerance for an ordinary finite angle.</summary>
    private const double Tolerance = 1e-12;

    /// <summary>Underflow and an infinite W preserve WPF's ordinary-first calculation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TinyVectorAndInfiniteWProduceZeroAngles()
    {
        await Assert.That(new Quaternion(Tiny, 0, 0, Tiny).Angle).IsEqualTo(0);
        await Assert.That(new Quaternion(1, 0, 0, double.PositiveInfinity).Angle).IsEqualTo(0);
    }

    /// <summary>Negative-zero W remains distinct when the vector component is zero.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NegativeZeroWProducesAFullTurn()
    {
        var negativeZero = BitConverter.Int64BitsToDouble(long.MinValue);
        await Assert.That(new Quaternion(0, 0, 0, negativeZero).Angle).IsEqualTo(FullTurn);
        await Assert.That(Quaternion.Identity.Angle).IsEqualTo(0);
        await Assert.That(Math.Abs(new Quaternion(1, 0, 0, 1).Angle - QuarterTurn)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(new Quaternion(HugeX, HugeY, 0, HugeW).Angle - QuarterTurn)).IsLessThan(Tolerance);
    }
}
