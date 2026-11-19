// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks vector angles near parallel and antiparallel directions.</summary>
public sealed class Vector3DAngleParityTests
{
    /// <summary>The offset between the nearly parallel directions.</summary>
    private const double NearParallelOffset = 4.440892098500626e-16;

    /// <summary>The expected lower angle bound in degrees.</summary>
    private const double LowerAngle = 1.4e-14;

    /// <summary>The expected upper angle bound in degrees.</summary>
    private const double UpperAngle = 1.45e-14;

    /// <summary>The near-parallel angle follows the WPF half-angle calculation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NearlyParallelDirectionsRetainWpfResult()
    {
        var angle = Vector3D.AngleBetween(new(1, 1, 0), new(1, 1 + NearParallelOffset, 0));
        await Assert.That(angle).IsGreaterThan(LowerAngle);
        await Assert.That(angle).IsLessThan(UpperAngle);
    }

    /// <summary>Opposite directions and a zero vector retain their expected results.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OppositeAndZeroDirections()
    {
        const double halfTurn = 180;
        await Assert.That(Vector3D.AngleBetween(new(1, 0, 0), new(-1, 0, 0))).IsEqualTo(halfTurn);
        await Assert.That(double.IsNaN(Vector3D.AngleBetween(default, new(1, 0, 0)))).IsTrue();
    }
}
