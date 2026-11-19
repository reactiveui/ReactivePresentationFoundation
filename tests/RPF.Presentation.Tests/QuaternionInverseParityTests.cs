// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks quaternion inversion at floating-point magnitude limits.</summary>
public sealed class QuaternionInverseParityTests
{
    /// <summary>A coefficient whose square underflows.</summary>
    private const double Tiny = 1e-200;

    /// <summary>The first coefficient of an overflowing magnitude.</summary>
    private const double HugeX = 3e300;

    /// <summary>The second coefficient of an overflowing magnitude.</summary>
    private const double HugeY = 4e300;

    /// <summary>An ordinary nonunit component.</summary>
    private const double Two = 2;

    /// <summary>The inverse component for the ordinary fixture.</summary>
    private const double Quarter = 0.25;

    /// <summary>An underflowed squared magnitude produces negative infinity and NaNs.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TinyMagnitudeUnderflowsDuringInversion()
    {
        var value = new Quaternion(Tiny, 0, 0, 0);
        value.Invert();
        await Assert.That(double.IsNegativeInfinity(value.X)).IsTrue();
        await Assert.That(double.IsNaN(value.Y)).IsTrue();
        await Assert.That(double.IsNaN(value.Z)).IsTrue();
        await Assert.That(double.IsNaN(value.W)).IsTrue();
    }

    /// <summary>An overflowed magnitude yields signed zero; finite and identity cases remain usable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HugeMagnitudeOverflowsDuringInversion()
    {
        var value = new Quaternion(HugeX, HugeY, 0, 0);
        value.Invert();
        await Assert.That(value.X).IsEqualTo(0);
        await Assert.That(double.IsNegative(value.X)).IsTrue();
        await Assert.That(double.IsNegative(value.Y)).IsTrue();
        await Assert.That(double.IsNegative(value.Z)).IsTrue();
        await Assert.That(value.W).IsEqualTo(0);
        var ordinary = new Quaternion(Two, 0, 0, Two);
        ordinary.Invert();
        await Assert.That(ordinary.X).IsEqualTo(-Quarter);
        await Assert.That(ordinary.W).IsEqualTo(Quarter);
        var identity = Quaternion.Identity;
        identity.Invert();
        await Assert.That(identity.IsIdentity).IsTrue();
    }
}
