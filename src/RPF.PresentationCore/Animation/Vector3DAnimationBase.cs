// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media.Animation;

/// <summary>Computes Vector3D animation values from a clock's timing.</summary>
public abstract class Vector3DAnimationBase : AnimationTimeline
{
    /// <summary>Initializes a new instance of the <see cref="Vector3DAnimationBase"/> class.</summary>
    protected Vector3DAnimationBase()
    {
    }

    /// <inheritdoc/>
    public sealed override Type TargetPropertyType => typeof(Vector3D);

    /// <summary>Copies base animation parameters.</summary>
    /// <returns>The mutable animation.</returns>
    public new Vector3DAnimationBase Clone() => (Vector3DAnimationBase)base.Clone();

    /// <inheritdoc/>
    public sealed override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
    {
        if (defaultOriginValue is not Vector3D origin || defaultDestinationValue is not Vector3D destination)
        {
            throw new ArgumentException("Both implicit values must be Vector3Ds.");
        }

        return GetCurrentValue(origin, destination, animationClock);
    }

    /// <summary>Computes the typed output of this animation.</summary>
    /// <param name="defaultOriginValue">The implicit origin.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <param name="animationClock">The timing source.</param>
    /// <returns>The current Vector3D value.</returns>
    public Vector3D GetCurrentValue(Vector3D defaultOriginValue, Vector3D defaultDestinationValue, AnimationClock animationClock)
    {
        ArgumentNullException.ThrowIfNull(animationClock);
        ReadPreamble();
        animationClock.VerifyAccess();
        return animationClock.CurrentState == ClockState.Stopped ? defaultDestinationValue : GetCurrentValueCore(defaultOriginValue, defaultDestinationValue, animationClock);
    }

    /// <summary>Computes the animated Vector3D from active clock timing.</summary>
    /// <param name="defaultOriginValue">The implicit origin.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <param name="animationClock">The timing source.</param>
    /// <returns>The current Vector3D value.</returns>
    protected abstract Vector3D GetCurrentValueCore(Vector3D defaultOriginValue, Vector3D defaultDestinationValue, AnimationClock animationClock);
}
