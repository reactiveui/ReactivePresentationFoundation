// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Applies clock values above base dependency-property layers and below coercion.</summary>
public abstract class Animatable : Freezable, IAnimatable
{
    /// <summary>Stores the animation state of this object, created on first use.</summary>
    private AnimationStore? _animations;

    /// <summary>Initializes a new instance of the <see cref="Animatable"/> class.</summary>
    protected Animatable()
    {
    }

    /// <summary>Gets whether any property retains an animation or a held animation snapshot.</summary>
    public bool HasAnimatedProperties
    {
        get
        {
            ReadPreamble();
            return _animations?.HasAnimations == true;
        }
    }

    /// <summary>Gets the animation state of this object, creating it on first use.</summary>
    private AnimationStore Animations => _animations ??= new(this);

    /// <summary>Returns whether the stored weak reference should be serialized. It never is.</summary>
    /// <param name="target">The object being serialized.</param>
    /// <returns><see langword="false"/> for every target.</returns>
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public static bool ShouldSerializeStoredWeakReference(DependencyObject target) => false;

    /// <summary>Replaces animations using a snapshot of the current effective value.</summary>
    /// <param name="dp">The animated property.</param>
    /// <param name="clock">The clock, or null to remove all animation state.</param>
    public void ApplyAnimationClock(DependencyProperty dp, AnimationClock? clock) => ApplyAnimationClock(dp, clock, HandoffBehavior.SnapshotAndReplace);

    /// <summary>Applies a clock using replacement or composition.</summary>
    /// <param name="dp">The animated property.</param>
    /// <param name="clock">The clock, or null to remove replacement animation state.</param>
    /// <param name="handoffBehavior">The handoff policy.</param>
    public void ApplyAnimationClock(DependencyProperty dp, AnimationClock? clock, HandoffBehavior handoffBehavior) => Animations.ApplyAnimationClock(dp, clock, handoffBehavior);

    /// <summary>Begins a replacement animation or removes all animation state.</summary>
    /// <param name="dp">The property.</param>
    /// <param name="animation">The description, or null to restore the base value.</param>
    public void BeginAnimation(DependencyProperty dp, AnimationTimeline? animation) => BeginAnimation(dp, animation, HandoffBehavior.SnapshotAndReplace);

    /// <summary>Begins an animation with replacement or composition.</summary>
    /// <param name="dp">The property.</param>
    /// <param name="animation">The description, or null to restore the base value.</param>
    /// <param name="handoffBehavior">The handoff policy.</param>
    public void BeginAnimation(DependencyProperty dp, AnimationTimeline? animation, HandoffBehavior handoffBehavior) => Animations.BeginAnimation(dp, animation, handoffBehavior);

    /// <summary>Copies base local values without attached clocks or held snapshots.</summary>
    /// <returns>The mutable clone.</returns>
    public new Animatable Clone() => (Animatable)base.Clone();

    /// <summary>Reads the preserved precedence-layer value without animation or coercion.</summary>
    /// <param name="dp">The property to read.</param>
    /// <returns>The current base value.</returns>
    public object? GetAnimationBaseValue(DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(dp);
        ReadPreamble();
        return ReadAnimationBaseValue(dp);
    }

    /// <inheritdoc/>
    internal override bool TryReadAnimationOutput(DependencyProperty property, out object? value)
    {
        if (_animations is { } animations)
        {
            return animations.TryReadOutput(property, out value);
        }

        value = null;
        return false;
    }

    /// <inheritdoc/>
    internal override void AcceptAnimationOutput(DependencyProperty property, object identity, object? value, bool producesValue) =>
        _animations?.AcceptOutput(property, identity, value, producesValue);

    /// <inheritdoc/>
    protected override object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue) =>
        _animations is { } animations && animations.TryEvaluate(dependencyProperty, baseValue, out var value) ? value : base.EvaluateEffectiveValue(dependencyProperty, baseValue);

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking) => _animations?.HasAnimations != true && base.FreezeCore(isChecking);

    /// <inheritdoc/>
    protected override bool HasEffectiveValueModifier(DependencyProperty dependencyProperty) =>
        _animations?.HasModifier(dependencyProperty) == true || base.HasEffectiveValueModifier(dependencyProperty);
}
