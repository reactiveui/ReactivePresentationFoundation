// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Combines a captured animation timeline with independent timing state.</summary>
public class AnimationClock : Clock
{
    /// <summary>Initializes a new instance of the <see cref="AnimationClock"/> class.</summary>
    /// <param name="animation">The source animation.</param>
    protected internal AnimationClock(AnimationTimeline animation)
        : base(animation)
    {
    }

    /// <summary>Gets the immutable animation snapshot.</summary>
    public new AnimationTimeline Timeline => (AnimationTimeline)base.Timeline;

    /// <summary>Computes this clock's current value.</summary>
    /// <param name="defaultOriginValue">The implicit origin.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <returns>The current output, or the destination when stopped.</returns>
    public object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue)
    {
        VerifyAccess();
        return CurrentState == ClockState.Stopped ? defaultDestinationValue : Timeline.GetCurrentValue(defaultOriginValue, defaultDestinationValue, this);
    }

    /// <summary>Allocates an animation clock before timing begins.</summary>
    /// <param name="animation">The animation description.</param>
    /// <returns>The new unscheduled animation clock.</returns>
    internal static AnimationClock AllocateAnimation(AnimationTimeline animation) => new(animation);
}
