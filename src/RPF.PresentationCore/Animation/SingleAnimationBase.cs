// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Computes float animation values from a clock's timing.</summary>
public abstract class SingleAnimationBase : AnimationTimeline
{
    /// <summary>Initializes a new instance of the <see cref="SingleAnimationBase"/> class.</summary>
    protected SingleAnimationBase()
    {
    }

    /// <inheritdoc/>
    public sealed override Type TargetPropertyType => typeof(float);

    /// <summary>Copies base animation parameters.</summary>
    /// <returns>The mutable animation.</returns>
    public new SingleAnimationBase Clone() => (SingleAnimationBase)base.Clone();

    /// <inheritdoc/>
    public sealed override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
    {
        if (defaultOriginValue is not float origin || defaultDestinationValue is not float destination)
        {
            throw new ArgumentException("Both implicit values must be doubles.");
        }

        return GetCurrentValue(origin, destination, animationClock);
    }

    /// <summary>Computes the typed output of this animation.</summary>
    /// <param name="defaultOriginValue">The implicit origin.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <param name="animationClock">The timing source.</param>
    /// <returns>The current float value.</returns>
    public float GetCurrentValue(float defaultOriginValue, float defaultDestinationValue, AnimationClock animationClock)
    {
        ArgumentNullException.ThrowIfNull(animationClock);
        ReadPreamble();
        animationClock.VerifyAccess();
        return animationClock.CurrentState == ClockState.Stopped ? defaultDestinationValue : GetCurrentValueCore(defaultOriginValue, defaultDestinationValue, animationClock);
    }

    /// <summary>Computes the animated float from active clock timing.</summary>
    /// <param name="defaultOriginValue">The implicit origin.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <param name="animationClock">The timing source.</param>
    /// <returns>The current float value.</returns>
    protected abstract float GetCurrentValueCore(float defaultOriginValue, float defaultDestinationValue, AnimationClock animationClock);
}
