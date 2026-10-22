// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
namespace System.Windows.Media.Animation;

/// <summary>Computes string animation values from a clock's timing.</summary>
public abstract class StringAnimationBase : AnimationTimeline
{
    /// <summary>Initializes a new instance of the <see cref="StringAnimationBase"/> class.</summary>
    protected StringAnimationBase()
    {
    }

    /// <inheritdoc/>
    public sealed override Type TargetPropertyType => typeof(string);

    /// <summary>Copies base animation parameters.</summary>
    /// <returns>The mutable animation.</returns>
    public new StringAnimationBase Clone() => (StringAnimationBase)base.Clone();

    /// <inheritdoc/>
    public sealed override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
    {
        return GetCurrentValue((string)defaultOriginValue, (string)defaultDestinationValue, animationClock);
    }

    /// <summary>Computes the typed output of this animation.</summary>
    /// <param name="defaultOriginValue">The implicit origin.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <param name="animationClock">The timing source.</param>
    /// <returns>The current string value.</returns>
    public string GetCurrentValue(string defaultOriginValue, string defaultDestinationValue, AnimationClock animationClock)
    {
        ArgumentNullException.ThrowIfNull(animationClock);
        ReadPreamble();
        animationClock.VerifyAccess();
        return animationClock.CurrentState == ClockState.Stopped ? defaultDestinationValue : GetCurrentValueCore(defaultOriginValue, defaultDestinationValue, animationClock);
    }

    /// <summary>Computes the animated string from active clock timing.</summary>
    /// <param name="defaultOriginValue">The implicit origin.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <param name="animationClock">The timing source.</param>
    /// <returns>The current string value.</returns>
    protected abstract string GetCurrentValueCore(string defaultOriginValue, string defaultDestinationValue, AnimationClock animationClock);
}
