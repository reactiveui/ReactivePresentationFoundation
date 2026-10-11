// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Transforms animation progress using an easing curve and direction.</summary>
public abstract class EasingFunctionBase : Freezable, IEasingFunction
{
    /// <summary>Identifies the EasingMode dependency property.</summary>
    public static readonly DependencyProperty EasingModeProperty = DependencyProperty.Register(
        nameof(EasingMode),
        typeof(EasingMode),
        typeof(EasingFunctionBase),
        new(EasingMode.EaseOut),
        static value => value is EasingMode.EaseIn or EasingMode.EaseOut or EasingMode.EaseInOut);

    /// <summary>Defines the midpoint of normalized progress.</summary>
    private const double Midpoint = .5D;

    /// <summary>Defines the scale from a half interval to a full interval.</summary>
    private const double HalfIntervalScale = 2D;

    /// <summary>Initializes a new instance of the <see cref="EasingFunctionBase"/> class.</summary>
    protected EasingFunctionBase()
    {
    }

    /// <summary>Gets or sets the direction in which the easing curve is applied.</summary>
    public EasingMode EasingMode { get => (EasingMode)GetValue(EasingModeProperty)!; set => SetValue(EasingModeProperty, value); }

    /// <summary>Transforms normalized animation progress.</summary>
    /// <param name="normalizedTime">The normalized animation progress.</param>
    /// <returns>The transformed progress.</returns>
    public double Ease(double normalizedTime) => EasingMode switch
    {
        EasingMode.EaseIn => EaseInCore(normalizedTime),
        EasingMode.EaseOut => 1D - EaseInCore(1D - normalizedTime),
        _ => normalizedTime < Midpoint
            ? EaseInCore(normalizedTime * HalfIntervalScale) * Midpoint
            : ((1D - EaseInCore((1D - normalizedTime) * HalfIntervalScale)) * Midpoint) + Midpoint,
    };

    /// <summary>Calculates the accelerating portion of the easing curve.</summary>
    /// <param name="normalizedTime">The normalized animation progress.</param>
    /// <returns>The transformed progress for the ease-in direction.</returns>
    protected abstract double EaseInCore(double normalizedTime);
}
