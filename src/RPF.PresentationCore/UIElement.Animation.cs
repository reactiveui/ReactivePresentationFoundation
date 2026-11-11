// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace System.Windows;

/// <summary>Lets an element animate its dependency properties through the same layer that animatables use.</summary>
public partial class UIElement
{
    /// <summary>Stores the animation state of this element, created on first use.</summary>
    private AnimationStore? _animationStore;

    /// <summary>Gets a value indicating whether any property of this element is animated.</summary>
    public bool HasAnimatedProperties => _animationStore?.HasAnimations == true;

    /// <summary>Gets the animation state of this element, creating it on first use.</summary>
    private AnimationStore AnimationState => _animationStore ??= new(this);

    /// <summary>Replaces animations using a snapshot of the current effective value.</summary>
    /// <param name="dp">The animated property.</param>
    /// <param name="clock">The clock, or null to remove all animation state.</param>
    public void ApplyAnimationClock(DependencyProperty dp, AnimationClock? clock) => ApplyAnimationClock(dp, clock, HandoffBehavior.SnapshotAndReplace);

    /// <summary>Applies a clock using replacement or composition.</summary>
    /// <param name="dp">The animated property.</param>
    /// <param name="clock">The clock, or null to remove replacement animation state.</param>
    /// <param name="handoffBehavior">The handoff policy.</param>
    public void ApplyAnimationClock(DependencyProperty dp, AnimationClock? clock, HandoffBehavior handoffBehavior) => AnimationState.ApplyAnimationClock(dp, clock, handoffBehavior);

    /// <summary>Begins a replacement animation or removes all animation state.</summary>
    /// <param name="dp">The property.</param>
    /// <param name="animation">The description, or null to restore the base value.</param>
    public void BeginAnimation(DependencyProperty dp, AnimationTimeline? animation) => BeginAnimation(dp, animation, HandoffBehavior.SnapshotAndReplace);

    /// <summary>Begins an animation with replacement or composition.</summary>
    /// <param name="dp">The property.</param>
    /// <param name="animation">The description, or null to restore the base value.</param>
    /// <param name="handoffBehavior">The handoff policy.</param>
    public void BeginAnimation(DependencyProperty dp, AnimationTimeline? animation, HandoffBehavior handoffBehavior) => AnimationState.BeginAnimation(dp, animation, handoffBehavior);

    /// <summary>Reads the base value of a property without animation or coercion.</summary>
    /// <param name="dp">The property to read.</param>
    /// <returns>The current base value.</returns>
    public object? GetAnimationBaseValue(DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(dp);
        VerifyAccess();
        return ReadAnimationBaseValue(dp);
    }

    /// <summary>Applies a clock to a property of this element.</summary>
    /// <param name="dp">The animated property.</param>
    /// <param name="clock">The clock, or null to remove replacement animation state.</param>
    /// <param name="handoffBehavior">The handoff policy.</param>
    internal void ApplyElementAnimationClock(DependencyProperty dp, AnimationClock? clock, HandoffBehavior handoffBehavior) =>
        ApplyAnimationClock(dp, clock, handoffBehavior);

    /// <inheritdoc/>
    internal override bool TryReadAnimationOutput(DependencyProperty property, out object? value)
    {
        if (_animationStore is { } store)
        {
            return store.TryReadOutput(property, out value);
        }

        value = null;
        return false;
    }

    /// <inheritdoc/>
    internal override void AcceptAnimationOutput(DependencyProperty property, object identity, object? value, bool producesValue) =>
        _animationStore?.AcceptOutput(property, identity, value, producesValue);

    /// <inheritdoc/>
    protected override object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue) =>
        _animationStore is { } store && store.TryEvaluate(dependencyProperty, baseValue, out var value) ? value : base.EvaluateEffectiveValue(dependencyProperty, baseValue);

    /// <inheritdoc/>
    protected override bool HasEffectiveValueModifier(DependencyProperty dependencyProperty) =>
        _animationStore?.HasModifier(dependencyProperty) == true || base.HasEffectiveValueModifier(dependencyProperty);
}
