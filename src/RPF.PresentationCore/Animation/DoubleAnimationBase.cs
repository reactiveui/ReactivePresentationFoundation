// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Computes double animation values from a clock's timing.</summary>
public abstract class DoubleAnimationBase : AnimationTimeline
{
    /// <summary>Initializes a new instance of the <see cref="DoubleAnimationBase"/> class.</summary>
    protected DoubleAnimationBase()
    {
    }

    /// <inheritdoc/>
    public sealed override Type TargetPropertyType => typeof(double);

    /// <summary>Copies base animation parameters.</summary>
    /// <returns>The mutable animation.</returns>
    public new DoubleAnimationBase Clone() => (DoubleAnimationBase)base.Clone();

    /// <inheritdoc/>
    public sealed override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
    {
        if (defaultOriginValue is not double origin || defaultDestinationValue is not double destination)
        {
            throw new ArgumentException("Both implicit values must be doubles.");
        }

        return GetCurrentValue(origin, destination, animationClock);
    }

    /// <summary>Computes the typed output of this animation.</summary>
    /// <param name="defaultOriginValue">The implicit origin.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <param name="animationClock">The timing source.</param>
    /// <returns>The current double value.</returns>
    public double GetCurrentValue(double defaultOriginValue, double defaultDestinationValue, AnimationClock animationClock)
    {
        ArgumentNullException.ThrowIfNull(animationClock);
        ReadPreamble();
        animationClock.VerifyAccess();
        return animationClock.CurrentState == ClockState.Stopped ? defaultDestinationValue : GetCurrentValueCore(defaultOriginValue, defaultDestinationValue, animationClock);
    }

    /// <summary>Computes the animated double from active clock timing.</summary>
    /// <param name="defaultOriginValue">The implicit origin.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <param name="animationClock">The timing source.</param>
    /// <returns>The current double value.</returns>
    protected abstract double GetCurrentValueCore(double defaultOriginValue, double defaultDestinationValue, AnimationClock animationClock);
}
