// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF's thickness hash contract.</summary>
public sealed class ThicknessHashCodeParityTests
{
    /// <summary>The second distinct edge in the fixture.</summary>
    private const double Second = 2;

    /// <summary>The third distinct edge in the fixture.</summary>
    private const double Third = 3;

    /// <summary>The fourth distinct edge in the fixture.</summary>
    private const double Fourth = 4;

    /// <summary>Hash codes use the four current sides, including non-finite values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HashCodeCombinesCurrentSides()
    {
        var value = new Thickness(1, Second, Third, Fourth);
        await Assert.That(value.GetHashCode()).IsEqualTo(HashCode.Combine(value.Left, value.Top, value.Right, value.Bottom));
        value.Left = double.NaN;
        value.Right = double.PositiveInfinity;
        await Assert.That(value.GetHashCode()).IsEqualTo(HashCode.Combine(value.Left, value.Top, value.Right, value.Bottom));
    }

    /// <summary>Equal values retain equal hash codes for NaN and signed zero.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EqualSpecialValuesHaveEqualHashes()
    {
        var first = new Thickness(double.NaN, -0D, Third, Fourth);
        var second = new Thickness(double.NaN, 0D, Third, Fourth);
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
    }
}
