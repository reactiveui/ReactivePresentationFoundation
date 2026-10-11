// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

#nullable disable annotations

/// <summary>Computes a typed animated property value from a clock.</summary>
public abstract class AnimationTimeline : Timeline
{
    /// <summary>Identifies whether an animation adds its value to the base value.</summary>
    public static readonly DependencyProperty IsAdditiveProperty = DependencyProperty.Register("IsAdditive", typeof(bool), typeof(AnimationTimeline), new(false));

    /// <summary>Identifies whether an animation accumulates its value across iterations.</summary>
    public static readonly DependencyProperty IsCumulativeProperty = DependencyProperty.Register("IsCumulative", typeof(bool), typeof(AnimationTimeline), new(false));

    /// <summary>Initializes a new instance of the <see cref="AnimationTimeline"/> class.</summary>
    protected AnimationTimeline()
    {
    }

    /// <summary>Gets the animated property's required value type.</summary>
    public abstract Type TargetPropertyType { get; }

    /// <summary>Gets whether the implicit destination supplies the final value.</summary>
    public virtual bool IsDestinationDefault
    {
        get
        {
            ReadPreamble();
            return false;
        }
    }

    /// <summary>Copies base animation parameters.</summary>
    /// <returns>The mutable animation.</returns>
    public new AnimationTimeline Clone() => (AnimationTimeline)base.Clone();

    /// <summary>Creates a controllable animation clock.</summary>
    /// <returns>The new clock.</returns>
    public new AnimationClock CreateClock() => (AnimationClock)base.CreateClock();

    /// <summary>Computes the output for the supplied clock.</summary>
    /// <param name="defaultOriginValue">The implicit origin.</param>
    /// <param name="defaultDestinationValue">The implicit destination.</param>
    /// <param name="animationClock">The timing source.</param>
    /// <returns>The animated value.</returns>
    public virtual object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
    {
        ReadPreamble();
        return defaultDestinationValue;
    }

    /// <inheritdoc/>
    protected internal override Clock AllocateClock() => AnimationClock.AllocateAnimation(this);

    /// <inheritdoc/>
    protected override Duration GetNaturalDurationCore(Clock clock) => new(TimeSpan.FromSeconds(1));
}
