// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks quaternion normalization at floating-point magnitude limits.</summary>
public sealed class QuaternionNormalizationParityTests
{
    /// <summary>A coefficient whose square underflows.</summary>
    private const double Tiny = 1e-200;

    /// <summary>The first coefficient of an overflowing magnitude.</summary>
    private const double HugeX = 3e300;

    /// <summary>The second coefficient of an overflowing magnitude.</summary>
    private const double HugeY = 4e300;

    /// <summary>The expected first normalized component.</summary>
    private const double ExpectedX = 0.6;

    /// <summary>The expected second normalized component.</summary>
    private const double ExpectedY = 0.8;

    /// <summary>The tolerance for finite normalization.</summary>
    private const double Tolerance = 1e-12;

    /// <summary>An underflowed squared magnitude produces infinity and NaNs.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TinyMagnitudeUnderflowsBeforeNormalization()
    {
        var value = new Quaternion(Tiny, 0, 0, 0);
        value.Normalize();
        await Assert.That(double.IsPositiveInfinity(value.X)).IsTrue();
        await Assert.That(double.IsNaN(value.Y)).IsTrue();
        await Assert.That(double.IsNaN(value.Z)).IsTrue();
        await Assert.That(double.IsNaN(value.W)).IsTrue();
    }

    /// <summary>Overflowing finite magnitudes are scaled, and identity remains identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HugeMagnitudeUsesOverflowFallback()
    {
        var value = new Quaternion(HugeX, HugeY, 0, 0);
        value.Normalize();
        await Assert.That(Math.Abs(value.X - ExpectedX)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(value.Y - ExpectedY)).IsLessThan(Tolerance);
        var identity = Quaternion.Identity;
        identity.Normalize();
        await Assert.That(identity.IsIdentity).IsTrue();
    }
}
