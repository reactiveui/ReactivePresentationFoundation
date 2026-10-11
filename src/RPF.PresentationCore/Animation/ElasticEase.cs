// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Produces oscillations with an exponentially increasing amplitude.</summary>
public class ElasticEase : EasingFunctionBase
{
    /// <summary>Identifies the number of oscillations.</summary>
    public static readonly DependencyProperty OscillationsProperty = DependencyProperty.Register(nameof(Oscillations), typeof(int), typeof(ElasticEase), new(3));

    /// <summary>Identifies the rate of amplitude growth.</summary>
    public static readonly DependencyProperty SpringinessProperty = DependencyProperty.Register(nameof(Springiness), typeof(double), typeof(ElasticEase), new(3D));

    /// <summary>The ZeroThreshold coefficient used to evaluate the curve.</summary>
    private const double ZeroThreshold = 2.2204460492503131e-15;

    /// <summary>The FullTurnFactor coefficient used to evaluate the curve.</summary>
    private const double FullTurnFactor = 2;

    /// <summary>The QuarterTurnFactor coefficient used to evaluate the curve.</summary>
    private const double QuarterTurnFactor = 0.5;

    /// <summary>Gets or sets the number of oscillations.</summary>
    public int Oscillations
    {
        get => (int)GetValue(OscillationsProperty)!;
        set => SetValue(OscillationsProperty, value);
    }

    /// <summary>Gets or sets the rate of amplitude growth.</summary>
    public double Springiness
    {
        get => (double)GetValue(SpringinessProperty)!;
        set => SetValue(SpringinessProperty, value);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new ElasticEase();

    /// <inheritdoc/>
    protected override double EaseInCore(double normalizedTime)
    {
        var oscillations = Math.Max(0, Oscillations);
        var springiness = Math.Max(0, Springiness);
        var envelope = Math.Abs(springiness) < ZeroThreshold
            ? normalizedTime
            : (Math.Exp(springiness * normalizedTime) - 1) / (Math.Exp(springiness) - 1);
        return envelope * Math.Sin(((FullTurnFactor * Math.PI * oscillations) + (Math.PI * QuarterTurnFactor)) * normalizedTime);
    }
}
