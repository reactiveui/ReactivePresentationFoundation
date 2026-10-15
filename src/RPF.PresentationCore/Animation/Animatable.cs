// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Windows.Media.Animation;

/// <summary>Applies clock values above base dependency-property layers and below coercion.</summary>
public abstract class Animatable : Freezable, IAnimatable
{
    /// <summary>Stores attached clocks and held snapshots by property.</summary>
    private readonly Dictionary<DependencyProperty, AnimationStorage> _animations = [];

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
            return _animations.Count != 0;
        }
    }

    /// <summary>Replaces animations using a snapshot of the current effective value.</summary>
    /// <param name="dp">The animated property.</param>
    /// <param name="clock">The clock, or null to remove all animation state.</param>
    public void ApplyAnimationClock(DependencyProperty dp, AnimationClock? clock) => ApplyAnimationClock(dp, clock, HandoffBehavior.SnapshotAndReplace);

    /// <summary>Applies a clock using replacement or composition.</summary>
    /// <param name="dp">The animated property.</param>
    /// <param name="clock">The clock, or null to remove replacement animation state.</param>
    /// <param name="handoffBehavior">The handoff policy.</param>
    public void ApplyAnimationClock(DependencyProperty dp, AnimationClock? clock, HandoffBehavior handoffBehavior)
    {
        ValidateApplication(dp, handoffBehavior);
        ValidateClock(dp, clock);

        if (clock is null && handoffBehavior == HandoffBehavior.Compose)
        {
            return;
        }

        var snapshot = GetInitializedEffectiveValue(dp);
        ValidateClockValue(dp, clock, snapshot);

        if (handoffBehavior == HandoffBehavior.SnapshotAndReplace)
        {
            DetachStorage(dp);
        }

        if (clock is not null)
        {
            ref var storage = ref CollectionsMarshal.GetValueRefOrAddDefault(_animations, dp, out _);
            storage ??= new(snapshot);
            storage.Clocks.Add(new(this, dp, clock));
        }

        InvalidateEffectiveValue(dp);
        if (!Equals(snapshot, GetValue(dp)))
        {
            return;
        }

        WritePostscript();
    }

    /// <summary>Begins a replacement animation or removes all animation state.</summary>
    /// <param name="dp">The property.</param>
    /// <param name="animation">The description, or null to restore the base value.</param>
    public void BeginAnimation(DependencyProperty dp, AnimationTimeline? animation) => BeginAnimation(dp, animation, HandoffBehavior.SnapshotAndReplace);

    /// <summary>Begins an animation with replacement or composition.</summary>
    /// <param name="dp">The property.</param>
    /// <param name="animation">The description, or null to restore the base value.</param>
    /// <param name="handoffBehavior">The handoff policy.</param>
    public void BeginAnimation(DependencyProperty dp, AnimationTimeline? animation, HandoffBehavior handoffBehavior)
    {
        ValidateApplication(dp, handoffBehavior);
        if (animation is null)
        {
            ApplyAnimationClock(dp, null, handoffBehavior);
            return;
        }

        if (animation.TargetPropertyType != dp.PropertyType)
        {
            throw new ArgumentException("The animation's value type does not match the property.", nameof(animation));
        }

        if (animation.BeginTime is null)
        {
            if (handoffBehavior == HandoffBehavior.Compose)
            {
                return;
            }

            var snapshot = GetInitializedEffectiveValue(dp);
            DetachStorage(dp);
            _animations.Add(dp, new(snapshot) { IsHeld = true });
            InvalidateEffectiveValue(dp);
            WritePostscript();
            return;
        }

        ApplyAnimationClock(dp, (AnimationClock)animation.CreateClock(false), handoffBehavior);
    }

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
        return GetBaseValue(dp);
    }

    /// <inheritdoc/>
    protected override object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue)
    {
        if (!_animations.TryGetValue(dependencyProperty, out var storage))
        {
            return base.EvaluateEffectiveValue(dependencyProperty, baseValue);
        }

        var value = storage.Origin;
        var producesValue = storage.IsHeld;
        foreach (var binding in storage.Clocks)
        {
            if (binding.Clock.CurrentState == ClockState.Stopped)
            {
                producesValue |= binding.Clock.IsWaitingForBegin;
                continue;
            }

            value = binding.Clock.GetCurrentValue(value!, baseValue!);
            producesValue = true;
        }

        if (producesValue && !dependencyProperty.IsValidValue(value))
        {
            throw new InvalidOperationException("The animation produced an invalid property value.");
        }

        return producesValue ? value : baseValue;
    }

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking) => _animations.Count == 0 && base.FreezeCore(isChecking);

    /// <inheritdoc/>
    protected override bool HasEffectiveValueModifier(DependencyProperty dependencyProperty)
    {
        if (_animations.TryGetValue(dependencyProperty, out var storage))
        {
            if (storage.IsHeld)
            {
                return true;
            }

            foreach (var binding in storage.Clocks)
            {
                if (binding.Clock.CurrentState != ClockState.Stopped || binding.Clock.IsWaitingForBegin)
                {
                    return true;
                }
            }
        }

        return base.HasEffectiveValueModifier(dependencyProperty);
    }

    /// <summary>Removes every callback associated with a property animation chain.</summary>
    /// <param name="property">The animated dependency property.</param>
    private void DetachStorage(DependencyProperty property)
    {
        if (!_animations.Remove(property, out var storage))
        {
            return;
        }

        foreach (var binding in storage.Clocks)
        {
            binding.Detach();
        }
    }

    /// <summary>Detaches one composed clock and restores the remaining effective value.</summary>
    /// <param name="property">The animated dependency property.</param>
    /// <param name="binding">The individual clock attachment.</param>
    private void RemoveBinding(DependencyProperty property, ClockBinding binding)
    {
        WritePreamble();
        var previous = GetValue(property);
        binding.Detach();
        if (_animations.TryGetValue(property, out var storage))
        {
            _ = storage.Clocks.Remove(binding);
            if (storage.Clocks.Count == 0 && !storage.IsHeld)
            {
                _ = _animations.Remove(property);
            }
        }

        InvalidateEffectiveValue(property);
        if (!Equals(previous, GetValue(property)))
        {
            return;
        }

        WritePostscript();
    }

    /// <summary>Validates property mutability, thread ownership, and handoff policy.</summary>
    /// <param name="property">The animated dependency property.</param>
    /// <param name="handoffBehavior">The replacement or composition policy.</param>
    private void ValidateApplication(DependencyProperty property, HandoffBehavior handoffBehavior)
    {
        ArgumentNullException.ThrowIfNull(property);
        WritePreamble();
        if (property.GetMetadata(GetType()) is UIPropertyMetadata { IsAnimationProhibited: true })
        {
            throw new ArgumentException("The dependency property metadata prohibits animation.", nameof(property));
        }

        if (property.ReadOnly)
        {
            throw new ArgumentException("A read-only dependency property cannot be animated.", nameof(property));
        }

        if (handoffBehavior is HandoffBehavior.Compose or HandoffBehavior.SnapshotAndReplace)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(handoffBehavior));
    }

    /// <summary>Checks clock ownership and animated value type.</summary>
    /// <param name="property">The animated dependency property.</param>
    /// <param name="clock">The optional clock.</param>
    private void ValidateClock(DependencyProperty property, AnimationClock? clock)
    {
        if (clock is null)
        {
            return;
        }

        clock.VerifyAccess();
        if (ReferenceEquals(clock.Dispatcher, Dispatcher) && clock.Timeline.TargetPropertyType == property.PropertyType)
        {
            return;
        }

        throw new ArgumentException("The clock must belong to this dispatcher and animate the property's value type.", nameof(clock));
    }

    /// <summary>Checks the first effective animation value before attachment.</summary>
    /// <param name="property">The animated dependency property.</param>
    /// <param name="clock">The optional clock.</param>
    /// <param name="snapshot">The origin captured at handoff.</param>
    private void ValidateClockValue(DependencyProperty property, AnimationClock? clock, object? snapshot)
    {
        if (clock is null || clock.CurrentState == ClockState.Stopped)
        {
            return;
        }

        var candidate = clock.GetCurrentValue(snapshot!, GetBaseValue(property)!);
        if (property.IsValidValue(candidate))
        {
            return;
        }

        throw new ArgumentException("The animation produces an invalid property value.", nameof(clock));
    }

    /// <summary>Preserves an animation origin and ordered clock attachments.</summary>
    /// <param name="origin">The seek origin or preserved animation origin.</param>
    private sealed class AnimationStorage(object? origin)
    {
        /// <summary>Gets the preserved origin captured at handoff.</summary>
        internal object? Origin { get; } = origin;

        /// <summary>Gets or sets whether an animation snapshot is held without clocks.</summary>
        internal bool IsHeld { get; set; }

        /// <summary>Gets the ordered clock attachments.</summary>
        internal List<ClockBinding> Clocks { get; } = [];
    }

    /// <summary>Provides owner-thread animation state.</summary>
    private sealed class ClockBinding
    {
        /// <summary>Stores a weak animated target to avoid retaining detached objects.</summary>
        private readonly WeakReference<Animatable> _owner;

        /// <summary>Stores the animated property identity.</summary>
        private readonly DependencyProperty _property;

        /// <summary>Tracks whether all callbacks have been removed.</summary>
        private bool _detached;

        /// <summary>Initializes a new instance of the <see cref="ClockBinding"/> class.</summary>
        /// <param name="owner">The animated target.</param>
        /// <param name="property">The animated dependency property.</param>
        /// <param name="clock">The clock to operate on.</param>
        internal ClockBinding(Animatable owner, DependencyProperty property, AnimationClock clock)
        {
            _owner = new(owner);
            _property = property;
            Clock = clock;
            clock.CurrentTimeInvalidated += OnInvalidated;
            clock.RemoveRequested += OnRemoved;
        }

        /// <summary>Gets the attached timing source.</summary>
        internal AnimationClock Clock { get; }

        /// <summary>Removes time and removal callbacks exactly once.</summary>
        internal void Detach()
        {
            if (_detached)
            {
                return;
            }

            _detached = true;
            Clock.CurrentTimeInvalidated -= OnInvalidated;
            Clock.RemoveRequested -= OnRemoved;
        }

        /// <summary>Refreshes a live target or detaches callbacks from a dead target.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="args">The event arguments.</param>
        private void OnInvalidated(object? sender, EventArgs args)
        {
            if (_detached)
            {
                return;
            }

            if (_owner.TryGetTarget(out var owner))
            {
                owner.InvalidateEffectiveValue(_property);
            }
            else
            {
                Detach();
            }
        }

        /// <summary>Detaches this clock from its target after a controller removal request.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="args">The event arguments.</param>
        private void OnRemoved(object? sender, EventArgs args)
        {
            if (!_detached && _owner.TryGetTarget(out var owner))
            {
                owner.RemoveBinding(_property, this);
            }
            else
            {
                Detach();
            }
        }
    }
}
