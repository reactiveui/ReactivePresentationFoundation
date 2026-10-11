// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace System.Windows;

/// <summary>Lets a content element animate its dependency properties through the same layer that animatables use.</summary>
public partial class ContentElement
{
    /// <summary>Stores the animation state of this element, created on first use.</summary>
    private AnimationStore? _animationStore;

    /// <summary>Gets the animation state of this element, creating it on first use.</summary>
    private AnimationStore AnimationState => _animationStore ??= new(this);

    /// <summary>Applies a clock to a property of this element.</summary>
    /// <param name="dp">The animated property.</param>
    /// <param name="clock">The clock, or null to remove replacement animation state.</param>
    /// <param name="handoffBehavior">The handoff policy.</param>
    internal void ApplyElementAnimationClock(DependencyProperty dp, AnimationClock? clock, HandoffBehavior handoffBehavior) =>
        AnimationState.ApplyAnimationClock(dp, clock, handoffBehavior);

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
