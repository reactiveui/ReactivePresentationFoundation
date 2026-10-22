// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates animation progress along a circular curve.</summary>
public class CircleEase : EasingFunctionBase
{
    /// <summary>Computes the accelerating circular curve.</summary>
    /// <param name="normalizedTime">The animation progress, clamped to the unit interval.</param>
    /// <returns>The transformed progress.</returns>
    protected override double EaseInCore(double normalizedTime)
    {
        var progress = Math.Max(0D, Math.Min(1D, normalizedTime));
        return 1D - Math.Sqrt(1D - (progress * progress));
    }

    /// <summary>Creates an independent instance of this easing function.</summary>
    /// <returns>A mutable easing function with default values.</returns>
    protected override Freezable CreateInstanceCore() => new CircleEase();
}
