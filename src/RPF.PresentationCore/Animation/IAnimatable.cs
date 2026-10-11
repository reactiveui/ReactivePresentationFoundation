// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Defines dependency-property animation application.</summary>
public interface IAnimatable
{
    /// <summary>Gets whether animation state is attached.</summary>
    bool HasAnimatedProperties { get; }

    /// <summary>Applies a replacement clock or removes animations.</summary>
    /// <param name="dp">The dependency property.</param>
    /// <param name="clock">The clock, or null to remove animation state.</param>
    void ApplyAnimationClock(DependencyProperty dp, AnimationClock? clock);

    /// <summary>Applies a clock with the requested handoff policy.</summary>
    /// <param name="dp">The dependency property.</param>
    /// <param name="clock">The clock, or null to remove animation state.</param>
    /// <param name="handoffBehavior">The handoff policy.</param>
    void ApplyAnimationClock(DependencyProperty dp, AnimationClock? clock, HandoffBehavior handoffBehavior);

    /// <summary>Begins a replacement animation or restores the base value.</summary>
    /// <param name="dp">The dependency property.</param>
    /// <param name="animation">The animation description, or null to restore the base value.</param>
    void BeginAnimation(DependencyProperty dp, AnimationTimeline? animation);

    /// <summary>Begins an animation with the requested handoff policy.</summary>
    /// <param name="dp">The dependency property.</param>
    /// <param name="animation">The animation description, or null to restore the base value.</param>
    /// <param name="handoffBehavior">The handoff policy.</param>
    void BeginAnimation(DependencyProperty dp, AnimationTimeline? animation, HandoffBehavior handoffBehavior);

    /// <summary>Reads the unanimated base value.</summary>
    /// <param name="dp">The dependency property.</param>
    /// <returns>The preserved precedence-layer value.</returns>
    object? GetAnimationBaseValue(DependencyProperty dp);
}
