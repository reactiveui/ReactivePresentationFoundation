// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks distinguished identity arithmetic against WPF behavior.</summary>
public sealed class QuaternionIdentityArithmeticTests
{
    /// <summary>The scalar component produced by adding two identities.</summary>
    private const double IdentitySum = 2;

    /// <summary>Addition preserves the other operand's signed zeros with identity on either side.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AdditionPreservesSignedZero()
    {
        var value = new Quaternion(-0D, 0, 0, 1);
        await Assert.That(double.IsNegative((Quaternion.Identity + value).X)).IsTrue();
        await Assert.That(double.IsNegative(Quaternion.Add(value, default).X)).IsTrue();
        await Assert.That((Quaternion.Identity + Quaternion.Identity).W).IsEqualTo(IdentitySum);
        await Assert.That(double.IsNegative((new Quaternion(0, 0, 0, 1) + value).X)).IsFalse();
    }

    /// <summary>Subtraction preserves or negates components according to the identity side.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SubtractionPreservesOrNegatesSignedZero()
    {
        var negative = new Quaternion(-0D, 0, 0, 1);
        var positive = new Quaternion(0, 0, 0, 1);
        var otherPositive = new Quaternion(0, 0, 0, 1);
        await Assert.That(double.IsNegative((negative - Quaternion.Identity).X)).IsTrue();
        await Assert.That(double.IsNegative(Quaternion.Subtract(default, positive).X)).IsTrue();
        await Assert.That(double.IsNegative((positive - otherPositive).X)).IsFalse();
        await Assert.That(Quaternion.Subtract(Quaternion.Identity, default).W).IsEqualTo(0);
    }

    /// <summary>Conjugating the distinguished identity retains its multiplication behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConjugatedIdentityRemainsDistinguished()
    {
        var identity = Quaternion.Identity;
        identity.Conjugate();
        var result = identity * new Quaternion(double.PositiveInfinity, 0, 0, 1);
        await Assert.That(double.IsPositiveInfinity(result.X)).IsTrue();
        await Assert.That(result.Y).IsEqualTo(0);
        var value = new Quaternion(1, -0D, 0, 1);
        value.Conjugate();
        await Assert.That(value.X).IsEqualTo(-1);
        await Assert.That(double.IsNegative(value.Y)).IsFalse();
    }
}
