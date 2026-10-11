// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Transforms animation progress using a 5 power curve.</summary>
public class QuinticEase : EasingFunctionBase
{
    /// <summary>Creates a new instance of this easing function.</summary>
    /// <returns>The new instance.</returns>
    protected override Freezable CreateInstanceCore() => new QuinticEase();

    /// <summary>Calculates the accelerating power curve.</summary>
    /// <param name="normalizedTime">The normalized animation progress.</param>
    /// <returns>The transformed progress.</returns>
    protected override double EaseInCore(double normalizedTime) => normalizedTime * normalizedTime * normalizedTime * normalizedTime * normalizedTime;
}
