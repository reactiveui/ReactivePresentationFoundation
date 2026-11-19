// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks vector division and normalization against WPF's reciprocal multiplication.</summary>
public sealed class Vector3DDivisionParityTests
{
    /// <summary>A subnormal divisor whose reciprocal overflows.</summary>
    private const double Subnormal = 1e-320;

    /// <summary>The normalized X value from reciprocal multiplication.</summary>
    private const double NormalizedX = 0.6000000000000001;

    /// <summary>The first finite component of the normalization fixture.</summary>
    private const double Three = 3;

    /// <summary>The second finite component of the normalization fixture.</summary>
    private const double Four = 4;

    /// <summary>Both division APIs propagate an overflowing reciprocal to each component.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SubnormalDivisorUsesReciprocal()
    {
        var vector = new Vector3D(Subnormal, 0, -Subnormal);
        var result = vector / Subnormal;
        var named = Vector3D.Divide(vector, Subnormal);
        await Assert.That(double.IsPositiveInfinity(result.X)).IsTrue();
        await Assert.That(double.IsNaN(result.Y)).IsTrue();
        await Assert.That(double.IsNegativeInfinity(result.Z)).IsTrue();
        await Assert.That(double.IsPositiveInfinity(named.X)).IsTrue();
        await Assert.That(double.IsNaN(named.Y)).IsTrue();
        await Assert.That(double.IsNegativeInfinity(named.Z)).IsTrue();
    }

    /// <summary>Normalization uses the same final reciprocal multiplication and rounding as WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NormalizationUsesReciprocalRounding()
    {
        var vector = new Vector3D(Three, Four, 0);
        vector.Normalize();
        await Assert.That(vector.X).IsEqualTo(NormalizedX);
    }
}
