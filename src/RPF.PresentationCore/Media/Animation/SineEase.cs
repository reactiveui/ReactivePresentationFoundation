// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates animation progress along a sinusoidal curve.</summary>
public class SineEase : EasingFunctionBase
{
    /// <summary>The fraction of a full turn defining the easing arc.</summary>
    private const double QuarterTurn = .5D;

    /// <summary>Computes the accelerating sinusoidal curve.</summary>
    /// <param name="normalizedTime">The animation progress.</param>
    /// <returns>The transformed progress.</returns>
    protected override double EaseInCore(double normalizedTime) => 1D - Math.Sin(Math.PI * QuarterTurn * (1D - normalizedTime));

    /// <summary>Creates an independent instance of this easing function.</summary>
    /// <returns>A mutable easing function with default values.</returns>
    protected override Freezable CreateInstanceCore() => new SineEase();
}
