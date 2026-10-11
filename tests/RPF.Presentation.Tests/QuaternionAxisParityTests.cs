// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks axis-angle construction at floating-point length limits.</summary>
public sealed class QuaternionAxisParityTests
{
    /// <summary>An axis coefficient whose square underflows.</summary>
    private const double Tiny = 1e-200;

    /// <summary>The first large axis coefficient.</summary>
    private const double HugeX = 3e300;

    /// <summary>The second large axis coefficient.</summary>
    private const double HugeY = 4e300;

    /// <summary>A quarter-turn angle in degrees.</summary>
    private const double QuarterTurn = 90;

    /// <summary>Tolerance for the independently calculated cosine.</summary>
    private const double Tolerance = 1e-12;

    /// <summary>The half-angle cosine fixture.</summary>
    private const double Half = 0.5;

    /// <summary>An underflowed axis length is rejected just like a zero-length axis.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TinyAxisLengthUnderflowsToZero()
    {
        await Assert.That(static () => new Quaternion(new(Tiny, 0, 0), QuarterTurn)).Throws<InvalidOperationException>();
    }

    /// <summary>An overflowed finite axis length scales the axis to zero.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HugeAxisLengthOverflows()
    {
        var value = new Quaternion(new(HugeX, HugeY, 0), QuarterTurn);
        await Assert.That(value.X).IsEqualTo(0);
        await Assert.That(value.Y).IsEqualTo(0);
        await Assert.That(value.Z).IsEqualTo(0);
        await Assert.That(Math.Abs(value.W - Math.Sqrt(Half))).IsLessThan(Tolerance);
    }
}
