// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF quaternion multiplication at identity and rounding boundaries.</summary>
public sealed class QuaternionMultiplyParityTests
{
    /// <summary>A large component used to expose addition order.</summary>
    private const double Large = 1e16;

    /// <summary>The expected rounded component.</summary>
    private const double Rounded = -9999999999999998D;

    /// <summary>Distinguished identity preserves nonfinite and signed-zero components on either side.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DistinguishedIdentityReturnsTheOtherOperand()
    {
        var operand = new Quaternion(double.PositiveInfinity, -0D, 0, 1);
        var left = Quaternion.Identity * operand;
        var right = Quaternion.Multiply(operand, default);
        await Assert.That(double.IsPositiveInfinity(left.X)).IsTrue();
        await Assert.That(double.IsNegative(left.Y)).IsTrue();
        await Assert.That(left.W).IsEqualTo(1);
        await Assert.That(double.IsPositiveInfinity(right.X)).IsTrue();
        await Assert.That(double.IsNegative(right.Y)).IsTrue();
        await Assert.That(right.W).IsEqualTo(1);
        var explicitIdentity = new Quaternion(0, 0, 0, 1);
        await Assert.That(double.IsNaN((explicitIdentity * operand).Y)).IsTrue();
    }

    /// <summary>Finite products preserve WPF's component evaluation order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProductUsesWpfAdditionOrder()
    {
        var result = new Quaternion(Large, 1, 0, 1) * new Quaternion(0, 1, 1, 1);
        await Assert.That(result.Y).IsEqualTo(Rounded);
    }
}
