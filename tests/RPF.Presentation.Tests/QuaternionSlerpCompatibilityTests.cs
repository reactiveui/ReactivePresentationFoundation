// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF's quaternion interpolation fallback branches and magnitude ordering.</summary>
public sealed class QuaternionSlerpCompatibilityTests
{
    /// <summary>The interpolation midpoint.</summary>
    private const double Half = .5;

    /// <summary>A nearly parallel rotation angle in degrees.</summary>
    private const double SmallAngle = .1;

    /// <summary>A nearly opposite quaternion component.</summary>
    private const double Epsilon = 1e-6;

    /// <summary>The trigonometric tolerance.</summary>
    private const double Tolerance = 1e-14;

    /// <summary>The small input magnitude.</summary>
    private const double SmallMagnitude = 1e-150;

    /// <summary>The large input magnitude.</summary>
    private const double LargeMagnitude = 1e160;

    /// <summary>Near-parallel interpolation retains the raw linear blend without renormalization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NearParallelUsesUnnormalizedBlend()
    {
        var destination = new Quaternion(new Vector3D(0, 0, 1), SmallAngle);
        var result = Quaternion.Slerp(Quaternion.Identity, destination, Half);
        await Assert.That(Math.Abs(result.Z - (destination.Z * Half)) < Tolerance).IsTrue();
        await Assert.That(Math.Abs(result.W - ((1 + destination.W) * Half)) < Tolerance).IsTrue();
        await Assert.That((result.Z * result.Z) + (result.W * result.W)).IsLessThan(1D);
    }

    /// <summary>Near-opposite interpolation uses WPF's fixed perpendicular orientation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NearOppositeUsesFixedPerpendicular()
    {
        Quaternion destination = new(Epsilon, 0, 0, -Math.Sqrt(1 - (Epsilon * Epsilon)));
        var result = Quaternion.Slerp(Quaternion.Identity, destination, Half, false);
        await Assert.That(Math.Abs(result.Z + 1) < Tolerance).IsTrue();
        await Assert.That(Math.Abs(result.X) < Tolerance).IsTrue();
        await Assert.That(Math.Abs(result.W) < Tolerance).IsTrue();
    }

    /// <summary>Magnitude ratio overflow is retained instead of using a logarithmic substitute.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MagnitudeRatioOverflowAndZeroInputsArePreserved()
    {
        var result = Quaternion.Slerp(new(0, 0, 0, SmallMagnitude), new(0, 0, 0, LargeMagnitude), Half);
        await Assert.That(double.IsPositiveInfinity(result.W)).IsTrue();
        await Assert.That(double.IsNaN(result.X)).IsTrue();
        result = Quaternion.Slerp(new(0, 0, 0, 0), Quaternion.Identity, Half);
        await Assert.That(double.IsNaN(result.X)).IsTrue();
        await Assert.That(double.IsNaN(result.W)).IsTrue();
    }
}
