// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Retracts animation progress before accelerating toward its destination.</summary>
public class BackEase : EasingFunctionBase
{
    /// <summary>Identifies the <see cref="Amplitude"/> dependency property.</summary>
    public static readonly DependencyProperty AmplitudeProperty = DependencyProperty.Register(
        nameof(Amplitude),
        typeof(double),
        typeof(BackEase),
        new(1D));

    /// <summary>The power of the forward acceleration term.</summary>
    private const double ForwardPower = 3D;

    /// <summary>Gets or sets the retraction amplitude. The default is one.</summary>
    public double Amplitude
    {
        get => (double)GetValue(AmplitudeProperty)!;
        set => SetValue(AmplitudeProperty, value);
    }

    /// <summary>Computes the retracting acceleration curve.</summary>
    /// <param name="normalizedTime">The animation progress.</param>
    /// <returns>The transformed progress, using zero retraction for a negative amplitude.</returns>
    protected override double EaseInCore(double normalizedTime)
    {
        var amplitude = Math.Max(0D, Amplitude);
        return Math.Pow(normalizedTime, ForwardPower) - (normalizedTime * amplitude * Math.Sin(Math.PI * normalizedTime));
    }

    /// <summary>Creates an independent instance of this easing function.</summary>
    /// <returns>A mutable easing function with default values.</returns>
    protected override Freezable CreateInstanceCore() => new BackEase();
}
