// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Transforms animation progress using a configurable power curve.</summary>
public class PowerEase : EasingFunctionBase
{
    /// <summary>Identifies the Power dependency property.</summary>
    public static readonly DependencyProperty PowerProperty = DependencyProperty.Register(
        nameof(Power),
        typeof(double),
        typeof(PowerEase),
        new(DefaultPower));

    /// <summary>Defines the default quadratic exponent.</summary>
    private const double DefaultPower = 2D;

    /// <summary>Gets or sets the power of the interpolation curve.</summary>
    public double Power { get => (double)GetValue(PowerProperty)!; set => SetValue(PowerProperty, value); }

    /// <summary>Creates a new instance of this easing function.</summary>
    /// <returns>The new instance.</returns>
    protected override Freezable CreateInstanceCore() => new PowerEase();

    /// <summary>Calculates the accelerating power curve.</summary>
    /// <param name="normalizedTime">The normalized animation progress.</param>
    /// <returns>The transformed progress.</returns>
    protected override double EaseInCore(double normalizedTime) => Math.Pow(normalizedTime, Math.Max(0D, Power));
}
