// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies polynomial easing curves, direction transforms, and Freezable behavior.</summary>
public sealed class EasingPolynomialTests
{
    /// <summary>Defines a progress value that distinguishes the three directions.</summary>
    private const double Quarter = .25D;

    /// <summary>Defines the midpoint of normalized progress.</summary>
    private const double Midpoint = .5D;

    /// <summary>Defines the exponent used to verify independent cloning.</summary>
    private const double CubePower = 3D;

    /// <summary>Defines the quartic exponent.</summary>
    private const double QuarticPower = 4D;

    /// <summary>Defines the quintic exponent.</summary>
    private const double QuinticPower = 5D;

    /// <summary>Defines the default exponent.</summary>
    private const double DefaultPower = 2D;

    /// <summary>Defines an unsupported easing direction.</summary>
    private const int InvalidMode = 100;

    /// <summary>Checks all polynomial curves against their independent power formula.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PolynomialCurvesMatchTheirPowersAndEndpoints()
    {
        EasingFunctionBase[] curves = [new QuadraticEase(), new CubicEase(), new QuarticEase(), new QuinticEase(), new PowerEase()];
        double[] powers = [DefaultPower, CubePower, QuarticPower, QuinticPower, DefaultPower];
        for (var index = 0; index < curves.Length; index++)
        {
            var curve = curves[index];
            await Assert.That(curve.EasingMode).IsEqualTo(EasingMode.EaseOut);
            foreach (var mode in Enum.GetValues<EasingMode>())
            {
                curve.EasingMode = mode;
                await Assert.That(curve.Ease(0D)).IsEqualTo(0D);
                await Assert.That(curve.Ease(1D)).IsEqualTo(1D);
            }

            curve.EasingMode = EasingMode.EaseIn;
            await Assert.That(curve.Ease(Quarter)).IsEqualTo(Math.Pow(Quarter, powers[index]));
            curve.EasingMode = EasingMode.EaseOut;
            await Assert.That(curve.Ease(Quarter)).IsEqualTo(1D - Math.Pow(1D - Quarter, powers[index]));
            curve.EasingMode = EasingMode.EaseInOut;
            await Assert.That(curve.Ease(Quarter)).IsEqualTo(Math.Pow(Midpoint, powers[index]) * Midpoint);
            await Assert.That(curve.Ease(Midpoint)).IsEqualTo(Midpoint);
            await Assert.That(curve.Ease(1D - Quarter)).IsEqualTo(1D - (Math.Pow(Midpoint, powers[index]) * Midpoint));
        }
    }

    /// <summary>Checks dependency-property validation and property-system access.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DependencyPropertiesRetainValuesAndRejectInvalidModes()
    {
        var curve = new PowerEase();
        await Assert.That(curve.Power).IsEqualTo(DefaultPower);
        curve.SetValue(PowerEase.PowerProperty, CubePower);
        curve.SetValue(EasingFunctionBase.EasingModeProperty, EasingMode.EaseIn);
        await Assert.That(curve.Power).IsEqualTo(CubePower);
        await Assert.That(curve.Ease(Midpoint)).IsEqualTo(Math.Pow(Midpoint, CubePower));
        await Assert.That(() => curve.EasingMode = (EasingMode)InvalidMode).Throws<ArgumentException>();
        await Assert.That(() => curve.SetValue(EasingFunctionBase.EasingModeProperty, (EasingMode)InvalidMode)).Throws<ArgumentException>();
        curve.ClearValue(PowerEase.PowerProperty);
        await Assert.That(curve.Power).IsEqualTo(DefaultPower);
    }

    /// <summary>Checks the zero exponent and negative-exponent normalization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonpositivePowerUsesZeroExponent()
    {
        var curve = new PowerEase { EasingMode = EasingMode.EaseIn, Power = 0D };
        await Assert.That(curve.Ease(Quarter)).IsEqualTo(1D);
        curve.Power = -1D;
        await Assert.That(curve.Power).IsEqualTo(-1D);
        await Assert.That(curve.Ease(Quarter)).IsEqualTo(1D);
    }

    /// <summary>Checks cloning and frozen mutation for each concrete curve.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClonesKeepConcreteTypesAndFrozenCurvesRejectMutation()
    {
        foreach (var curve in new EasingFunctionBase[] { new QuadraticEase(), new CubicEase(), new QuarticEase(), new QuinticEase(), new PowerEase { Power = CubePower } })
        {
            curve.EasingMode = EasingMode.EaseInOut;
            curve.Freeze();
            var clone = (EasingFunctionBase)curve.Clone();
            var currentClone = (EasingFunctionBase)curve.CloneCurrentValue();
            await Assert.That(clone.GetType()).IsEqualTo(curve.GetType());
            await Assert.That(currentClone.GetType()).IsEqualTo(curve.GetType());
            await Assert.That(clone.IsFrozen).IsFalse();
            await Assert.That(currentClone.IsFrozen).IsFalse();
            await Assert.That(clone.EasingMode).IsEqualTo(EasingMode.EaseInOut);
            await Assert.That(clone.Ease(Quarter)).IsEqualTo(curve.Ease(Quarter));
            await Assert.That(currentClone.Ease(Quarter)).IsEqualTo(curve.Ease(Quarter));
            clone.EasingMode = EasingMode.EaseIn;
            await Assert.That(curve.EasingMode).IsEqualTo(EasingMode.EaseInOut);
            await Assert.That(() => curve.EasingMode = EasingMode.EaseIn).Throws<InvalidOperationException>();
        }
    }
}
