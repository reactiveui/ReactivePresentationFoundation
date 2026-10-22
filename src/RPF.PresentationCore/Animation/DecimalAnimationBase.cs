// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Computes decimal animation values from a clock's timing.</summary>
public abstract class DecimalAnimationBase : AnimationTimeline
{
    /// <summary>Initializes a new instance of the <see cref="DecimalAnimationBase"/> class.</summary>
    protected DecimalAnimationBase()
    {
    }

    /// <inheritdoc/>
    public sealed override Type TargetPropertyType => typeof(decimal);

    /// <summary>Copies base animation parameters.</summary>
    /// <returns>The mutable animation.</returns>
    public new DecimalAnimationBase Clone() => (DecimalAnimationBase)base.Clone();

    /// <inheritdoc/>
    public sealed override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
    {
        if (defaultOriginValue is not decimal origin || defaultDestinationValue is not decimal destination)
        {
            throw new ArgumentException("Both implicit values must be doubles.");
        }

        return GetCurrentValue(origin, destination, animationClock);
    }

    /// <summary>Computes the typed output of this animation.</summary>
    /// <param name="defaultOriginValue">The implicit origin.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <param name="animationClock">The timing source.</param>
    /// <returns>The current decimal value.</returns>
    public decimal GetCurrentValue(decimal defaultOriginValue, decimal defaultDestinationValue, AnimationClock animationClock)
    {
        ArgumentNullException.ThrowIfNull(animationClock);
        ReadPreamble();
        animationClock.VerifyAccess();
        return animationClock.CurrentState == ClockState.Stopped ? defaultDestinationValue : GetCurrentValueCore(defaultOriginValue, defaultDestinationValue, animationClock);
    }

    /// <summary>Computes the animated decimal from active clock timing.</summary>
    /// <param name="defaultOriginValue">The implicit origin.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <param name="animationClock">The timing source.</param>
    /// <returns>The current decimal value.</returns>
    protected abstract decimal GetCurrentValueCore(decimal defaultOriginValue, decimal defaultDestinationValue, AnimationClock animationClock);
}
