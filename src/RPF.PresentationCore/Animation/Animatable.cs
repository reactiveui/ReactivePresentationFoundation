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
    public void ApplyAnimationClock(DependencyProperty dp, AnimationClock? clock, HandoffBehavior handoffBehavior)
    {
        ValidateApplication(dp, handoffBehavior);
        if (clock is null && handoffBehavior == HandoffBehavior.Compose)
        {
            return;
        }

        var token = BeginAnimationPublication(dp);
        try
        {
            ApplyAnimationClock(dp, clock, handoffBehavior, token);
        }
        finally
        {
            EndAnimationPublication(dp, token);
        }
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

        var token = BeginAnimationPublication(dp);
        try
        {
            if (animation.TargetPropertyType != dp.PropertyType)
            {
                throw new ArgumentException("The animation's value type does not match the property.", nameof(animation));
            }

            if (!IsAnimationPublicationCurrent(dp, token))
            {
                return;
            }

            var beginTime = animation.BeginTime;
            if (!IsAnimationPublicationCurrent(dp, token))
            {
                return;
            }

            if (beginTime is null)
            {
                if (handoffBehavior == HandoffBehavior.Compose)
                {
                    return;
                }

                var snapshot = ReadAnimationOrigin(dp, token);
                if (!IsAnimationPublicationCurrent(dp, token))
                {
                    return;
                }

                WritePreamble();
                DetachStorage(dp, token);
                _animations.Add(dp, new(snapshot, true) { IsHeld = true });
                AcceptAnimationPublication(dp, token);
                RefreshAnimationPublication(dp, token);
                if (IsAnimationPublicationCurrent(dp, token))
                {
                    WritePostscript();
                }

                return;
            }

            var clock = (AnimationClock)animation.CreateClock(false);
            if (IsAnimationPublicationCurrent(dp, token))
            {
                ApplyAnimationClock(dp, clock, handoffBehavior, token);
            }
        }
        finally
        {
            EndAnimationPublication(dp, token);
        }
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
        return ReadAnimationBaseValue(dp);
    }

    /// <inheritdoc/>
    internal override bool TryReadAnimationOutput(DependencyProperty property, out object? value)
    {
        if (_animations.TryGetValue(property, out var storage) && storage.HasOutput)
        {
            value = storage.Output;
            return true;
        }

        value = null;
        return false;
    }

    /// <inheritdoc/>
    internal override void AcceptAnimationOutput(DependencyProperty property, object identity, object? value, bool producesValue)
    {
        if (!_animations.TryGetValue(property, out var storage) || !ReferenceEquals(storage, identity))
        {
            return;
        }

        storage.Output = value;
        storage.HasOutput = producesValue;
    }

    /// <inheritdoc/>
    protected override object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue)
    {
        if (!_animations.TryGetValue(dependencyProperty, out var storage))
        {
            return base.EvaluateEffectiveValue(dependencyProperty, baseValue);
        }

        storage.RetireStartedSnapshot();
        var value = storage.HasOrigin ? storage.Origin : baseValue;
        var producesValue = storage.HasSnapshotValue;
        foreach (var binding in storage.Clocks)
        {
            if (binding.Clock.CurrentState == ClockState.Stopped)
            {
                producesValue |= binding.Clock.IsWaitingForBegin;
                continue;
            }

            value = binding.Clock.GetCurrentValue(value!, baseValue!);
            if (!IsAnimationEvaluationCurrent(dependencyProperty))
            {
                return baseValue;
            }

            producesValue = true;
        }

        if (producesValue)
        {
            var valid = dependencyProperty.IsValidValue(value);
            if (!IsAnimationEvaluationCurrent(dependencyProperty))
            {
                return baseValue;
            }

            if (!valid)
            {
                throw new InvalidOperationException("The animation produced an invalid property value.");
            }
        }

        StageAnimationOutput(dependencyProperty, storage, value, producesValue);

        return producesValue ? value : baseValue;
    }

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking) => _animations.Count == 0 && base.FreezeCore(isChecking);

    /// <inheritdoc/>
    protected override bool HasEffectiveValueModifier(DependencyProperty dependencyProperty)
    {
        if (_animations.TryGetValue(dependencyProperty, out var storage))
        {
            storage.RetireStartedSnapshot();
            if (storage.HasSnapshotValue)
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
    /// <param name="token">The exact animation attempt.</param>
    private void DetachStorage(DependencyProperty property, object token)
    {
        if (!_animations.Remove(property, out var storage))
        {
            return;
        }

        AcceptAnimationPublication(property, token);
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
        var token = BeginAnimationPublication(property);
        try
        {
            var previous = GetValue(property);
            if (!IsAnimationPublicationCurrent(property, token) || !ContainsBinding(property, binding))
            {
                return;
            }

            binding.Detach();
            var storage = _animations[property];
            if (ReferenceEquals(storage.SnapshotOwner, binding))
            {
                storage.SnapshotOwner = null;
            }

            _ = storage.Clocks.Remove(binding);
            AcceptAnimationPublication(property, token);
            if (storage.Clocks.Count == 0 && !storage.IsHeld)
            {
                _ = _animations.Remove(property);
                AcceptAnimationPublication(property, token);
            }

            FinishAnimationPublication(property, token, previous);
        }
        finally
        {
            EndAnimationPublication(property, token);
        }
    }

    /// <summary>Applies a validated handoff under its caller's single lexical phase.</summary>
    /// <param name="property">The animated identity.</param>
    /// <param name="clock">The optional new clock.</param>
    /// <param name="handoffBehavior">The handoff policy.</param>
    /// <param name="token">The exact animation attempt.</param>
    private void ApplyAnimationClock(DependencyProperty property, AnimationClock? clock, HandoffBehavior handoffBehavior, object token)
    {
        ValidateClock(property, clock);
        if (!IsAnimationPublicationCurrent(property, token))
        {
            return;
        }

        var snapshot = ReadAnimationOrigin(property, token);
        var hasSnapshot = _animations.TryGetValue(property, out var previousStorage) && previousStorage.HasOutput;
        if (!IsAnimationPublicationCurrent(property, token) || !ValidateClockValue(property, clock, snapshot, hasSnapshot, token))
        {
            return;
        }

        WritePreamble();
        if (handoffBehavior == HandoffBehavior.SnapshotAndReplace)
        {
            DetachStorage(property, token);
        }

        if (clock is not null)
        {
            AttachClock(property, clock, handoffBehavior, snapshot, hasSnapshot);
            AcceptAnimationPublication(property, token);
        }

        FinishAnimationPublication(property, token, snapshot);
    }

    /// <summary>Attaches one clock and gives a stopped replacement ownership of an actual snapshot.</summary>
    /// <param name="property">The animated identity.</param>
    /// <param name="clock">The validated clock.</param>
    /// <param name="handoffBehavior">The handoff policy.</param>
    /// <param name="snapshot">The previously effective animation value.</param>
    /// <param name="hasSnapshot">Whether an accepted animation supplied a snapshot.</param>
    private void AttachClock(DependencyProperty property, AnimationClock clock, HandoffBehavior handoffBehavior, object? snapshot, bool hasSnapshot)
    {
        ref var storage = ref CollectionsMarshal.GetValueRefOrAddDefault(_animations, property, out _);
        storage ??= new(snapshot, hasSnapshot);
        var binding = new ClockBinding(this, property, clock);
        storage.Clocks.Add(binding);
        if (handoffBehavior != HandoffBehavior.SnapshotAndReplace || !hasSnapshot || clock.CurrentState != ClockState.Stopped)
        {
            return;
        }

        storage.SnapshotOwner = binding;
    }

    /// <summary>Refreshes accepted state and emits only the existing unchanged-value notification.</summary>
    /// <param name="property">The animated identity.</param>
    /// <param name="token">The exact animation attempt.</param>
    /// <param name="previous">The value observed before the producer changed.</param>
    private void FinishAnimationPublication(DependencyProperty property, object token, object? previous)
    {
        RefreshAnimationPublication(property, token);
        if (!IsAnimationPublicationCurrent(property, token))
        {
            return;
        }

        var effective = GetValue(property);
        if (!IsAnimationPublicationCurrent(property, token))
        {
            return;
        }

        var equal = Equals(previous, effective);
        if (!equal || !IsAnimationPublicationCurrent(property, token))
        {
            return;
        }

        WritePostscript();
    }

    /// <summary>Checks actual storage membership without application equality or callbacks.</summary>
    /// <param name="property">The animated identity.</param>
    /// <param name="binding">The exact attachment.</param>
    /// <returns>Whether this attachment still belongs to the property's current chain.</returns>
    private bool ContainsBinding(DependencyProperty property, ClockBinding binding)
    {
        if (!_animations.TryGetValue(property, out var storage))
        {
            return false;
        }

        foreach (var current in storage.Clocks)
        {
            if (ReferenceEquals(current, binding))
            {
                return true;
            }
        }

        return false;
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
    /// <param name="hasSnapshot">Whether a prior animation supplied the captured origin.</param>
    /// <param name="token">The exact animation attempt.</param>
    /// <returns>Whether the validated attempt remains eligible.</returns>
    private bool ValidateClockValue(DependencyProperty property, AnimationClock? clock, object? snapshot, bool hasSnapshot, object token)
    {
        if (clock is null || clock.CurrentState == ClockState.Stopped)
        {
            return IsAnimationPublicationCurrent(property, token);
        }

        var baseValue = GetBaseValue(property);
        if (!IsAnimationPublicationCurrent(property, token))
        {
            return false;
        }

        var candidate = clock.GetCurrentValue((hasSnapshot ? snapshot : baseValue)!, baseValue!);
        if (!IsAnimationPublicationCurrent(property, token))
        {
            return false;
        }

        var valid = property.IsValidValue(candidate);
        if (!IsAnimationPublicationCurrent(property, token))
        {
            return false;
        }

        if (valid)
        {
            return true;
        }

        throw new ArgumentException("The animation produces an invalid property value.", nameof(clock));
    }

    /// <summary>Provides owner-thread animation state.</summary>
    internal sealed class ClockBinding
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
            clock.CurrentStateInvalidated += OnStateInvalidated;
            clock.RemoveRequested += OnRemoved;
        }

        /// <summary>Gets the attached timing source.</summary>
        internal AnimationClock Clock { get; }

        /// <summary>Invalidates only a live, exact attachment after accepted timing state.</summary>
        /// <param name="clock">The clock whose fields were actually written.</param>
        internal void AcceptTimingMutation(Clock clock)
        {
            if (_detached || !ReferenceEquals(Clock, clock) || !_owner.TryGetTarget(out var owner) || !owner.ContainsBinding(_property, this))
            {
                return;
            }

            owner._animations[_property].RetireStartedSnapshot();
            owner.AcceptAnimationClockMutation(_property);
        }

        /// <summary>Removes time and removal callbacks exactly once.</summary>
        internal void Detach()
        {
            if (_detached)
            {
                return;
            }

            _detached = true;
            Clock.CurrentTimeInvalidated -= OnInvalidated;
            Clock.CurrentStateInvalidated -= OnStateInvalidated;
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
                try
                {
                    owner.InvalidateEffectiveValue(_property);
                }
                catch (Exception exception)
                {
                    throw new AnimationException(
                        Clock,
                        _property,
                        owner,
                        AnimationExceptionResources.Format(_property.Name, owner.GetType().FullName, Clock.Timeline.GetType().FullName),
                        exception);
                }
            }
            else
            {
                Detach();
            }
        }

        /// <summary>Releases an initial snapshot after its exact head first becomes active or filling.</summary>
        /// <param name="sender">The timing source.</param>
        /// <param name="args">The event arguments.</param>
        private void OnStateInvalidated(object? sender, EventArgs args)
        {
            if (_detached || !_owner.TryGetTarget(out var owner) || !owner.ContainsBinding(_property, this))
            {
                return;
            }

            owner._animations[_property].RetireStartedSnapshot();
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

    /// <summary>Preserves an animation origin and ordered clock attachments.</summary>
    /// <param name="origin">The seek origin or preserved animation origin.</param>
    /// <param name="hasOrigin">Whether an actual prior animation supplied the origin, including null.</param>
    private sealed class AnimationStorage(object? origin, bool hasOrigin)
    {
        /// <summary>Gets or sets whether an effective publication accepted an output.</summary>
        internal bool HasOutput { get; set; }

        /// <summary>Gets or sets the accepted output before current and metadata coercion.</summary>
        internal object? Output { get; set; }

        /// <summary>Gets the preserved origin captured at handoff.</summary>
        internal object? Origin { get; } = origin;

        /// <summary>Gets whether the origin is an actual captured animation snapshot.</summary>
        internal bool HasOrigin { get; } = hasOrigin;

        /// <summary>Gets or sets the exact cold head retaining the captured snapshot until activation.</summary>
        internal ClockBinding? SnapshotOwner { get; set; }

        /// <summary>Gets or sets whether an animation snapshot is held without clocks.</summary>
        internal bool IsHeld { get; set; }

        /// <summary>Gets whether a held or pending snapshot currently supplies an animation value.</summary>
        internal bool HasSnapshotValue => IsHeld || SnapshotOwner is not null;

        /// <summary>Gets the ordered clock attachments.</summary>
        internal List<ClockBinding> Clocks { get; } = [];

        /// <summary>Retires the initial hold permanently after observing accepted nonstopped timing.</summary>
        internal void RetireStartedSnapshot()
        {
            if (SnapshotOwner is not { Clock.CurrentState: not ClockState.Stopped })
            {
                return;
            }

            SnapshotOwner = null;
        }
    }
}
