// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates animation progress along an exponential curve.</summary>
public class ExponentialEase : EasingFunctionBase
{
    /// <summary>Identifies the <see cref="Exponent"/> dependency property.</summary>
    public static readonly DependencyProperty ExponentProperty = DependencyProperty.Register(
        nameof(Exponent),
        typeof(double),
        typeof(ExponentialEase),
        new(DefaultExponent));

    /// <summary>The default exponent defining the curve.</summary>
    private const double DefaultExponent = 2D;

    /// <summary>The WPF near-zero threshold, ten times double precision machine epsilon.</summary>
    private const double ZeroThreshold = 2.2204460492503131e-15;

    /// <summary>Gets or sets the exponent controlling the curve. The default is two.</summary>
    public double Exponent
    {
        get => (double)GetValue(ExponentProperty)!;
        set => SetValue(ExponentProperty, value);
    }

    /// <summary>Computes the accelerating exponential curve.</summary>
    /// <param name="normalizedTime">The animation progress.</param>
    /// <returns>The transformed progress, or linear progress for a near-zero exponent.</returns>
    protected override double EaseInCore(double normalizedTime)
    {
        var exponent = Exponent;
        return Math.Abs(exponent) < ZeroThreshold
            ? normalizedTime
            : (Math.Exp(exponent * normalizedTime) - 1D) / (Math.Exp(exponent) - 1D);
    }

    /// <summary>Creates an independent instance of this easing function.</summary>
    /// <returns>A mutable easing function with default values.</returns>
    protected override Freezable CreateInstanceCore() => new ExponentialEase();
}
