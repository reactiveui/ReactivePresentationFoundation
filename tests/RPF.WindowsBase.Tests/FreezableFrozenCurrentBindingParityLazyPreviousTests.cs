// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks source-grounded lazy mutable-default history during assignment; native WPF execution remains unverified.</summary>
public sealed class FreezableFrozenCurrentBindingParityLazyPreviousTests
{
    /// <summary>The number of creation attempts after one failure and one successful retry.</summary>
    private const int RetryAttempts = 2;

    /// <summary>The distinct mutation applied to a retired default.</summary>
    private const int RetiredMutation = 17;

    /// <summary>The distinct mutation applied to the active child.</summary>
    private const int ActiveMutation = 29;

    /// <summary>The final mutation applied to a child after clearing its former owner.</summary>
    private const int DetachedMutation = 41;

    /// <summary>A fresh raw old entry must not clone its mutable default when nobody demands its value.</summary>
    /// <param name="freezableOwner">Whether the owner also participates in Freezable child ownership.</param>
    /// <param name="callback">Whether a metadata callback retains the arguments without reading their old value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task AssignmentWithoutOldValueDemandDoesNotClonePrototype(bool freezableOwner, bool callback)
    {
        var scenario = new Scenario(freezableOwner, callback);
        var replacement = new Probe();

        // Retained WPF DependencyObject.cs GetValueEntry returns a
        // DeferredMutableDefaultReference for factory metadata under RawEntry.
        // SetValueCommon requests that raw old entry before accepting a local value.
        scenario.Owner.SetValue(scenario.Property, replacement);

        await Assert.That(scenario.Creates).IsEqualTo(0);
        await Assert.That(scenario.Owner.GetValue(scenario.Property)).IsSameReferenceAs(replacement);
        await AssertLocalSource(scenario, replacement);
        await Assert.That(scenario.Changes.Count).IsEqualTo(callback ? 1 : 0);
    }

    /// <summary>Reading OldValue either in the callback or later creates one stable historical mutable child.</summary>
    /// <param name="freezableOwner">Whether the owner is a Freezable.</param>
    /// <param name="readInCallback">Whether the first demand occurs while the callback runs.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task RetainedArgumentsResolveOneOldDefaultWithoutReplacingLocalValue(bool freezableOwner, bool readInCallback)
    {
        var scenario = new Scenario(freezableOwner);
        object? observed = null;
        scenario.OnChanged = args =>
        {
            if (!readInCallback)
            {
                return;
            }

            observed = args.OldValue;
        };
        var replacement = new Probe();

        scenario.Owner.SetValue(scenario.Property, replacement);

        await Assert.That(scenario.Creates).IsEqualTo(readInCallback ? 1 : 0);
        var retained = scenario.Changes[0];
        var old = (Probe)retained.OldValue;
        await Assert.That(old.IsFrozen).IsFalse();
        await Assert.That(ReferenceEquals(old, scenario.Prototype)).IsFalse();
        await Assert.That(ReferenceEquals(old, replacement)).IsFalse();
        if (readInCallback)
        {
            await Assert.That(observed).IsSameReferenceAs(old);
        }

        await Assert.That(retained.OldValue).IsSameReferenceAs(old);
        await Assert.That(scenario.Changes[0].OldValue).IsSameReferenceAs(old);
        await Assert.That(retained.NewValue).IsSameReferenceAs(replacement);
        await Assert.That(scenario.Creates).IsEqualTo(1);
        old.Value = RetiredMutation;
        await Assert.That(scenario.Owner.GetValue(scenario.Property)).IsSameReferenceAs(replacement);
        await AssertLocalSource(scenario, replacement);
    }

    /// <summary>A typed observer receives the concrete prior child rather than an internal deferred-reference object.</summary>
    /// <param name="freezableOwner">Whether the owner is a Freezable.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TypedObserverReceivesMaterializedOldDefault(bool freezableOwner)
    {
        var scenario = new Scenario(freezableOwner);
        var observed = new List<RPF.Core.ReactivePropertyChange<object?>>();
        using var subscription = scenario.Owner.ObserveChanges(scenario.Property).Subscribe(new Observer(observed.Add));
        var old = (Probe)scenario.Owner.GetValue(scenario.Property);
        await AssertDefaultSource(scenario);
        var replacement = new Probe();

        scenario.Owner.SetValue(scenario.Property, replacement);

        await Assert.That(observed.Count).IsEqualTo(1);
        await Assert.That(observed[0].OldValue).IsSameReferenceAs(old);
        await Assert.That(observed[0].NewValue).IsSameReferenceAs(replacement);
        await Assert.That(scenario.Changes[0].OldValue).IsSameReferenceAs(old);
        await Assert.That(scenario.Creates).IsEqualTo(1);
        await AssertLocalSource(scenario, replacement);
    }

    /// <summary>A coercer demanding GetValue observes the prior mutable default before its replacement commits.</summary>
    /// <param name="freezableOwner">Whether the owner is a Freezable.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CoercionReadMaterializesPriorDefaultOnce(bool freezableOwner)
    {
        var scenario = new Scenario(freezableOwner);
        object? old = null;
        object? repeated = null;
        object? localDuringCoercion = null;
        scenario.Coerce = candidate =>
        {
            old = scenario.Owner.GetValue(scenario.Property);
            repeated = scenario.Owner.GetValue(scenario.Property);
            localDuringCoercion = scenario.Owner.ReadLocalValue(scenario.Property);
            return candidate;
        };
        var replacement = new Probe();

        scenario.Owner.SetValue(scenario.Property, replacement);

        await Assert.That(old).IsTypeOf<Probe>();
        await Assert.That(repeated).IsSameReferenceAs(old);
        await Assert.That(localDuringCoercion).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(scenario.Changes[0].OldValue).IsSameReferenceAs(old);
        await Assert.That(scenario.Creates).IsEqualTo(1);
        await AssertLocalSource(scenario, replacement);
    }

    /// <summary>Unset coercion demands the old default while retaining the newly supplied raw local value.</summary>
    /// <param name="freezableOwner">Whether the owner is a Freezable.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnsetCoercionRetainsOldDefaultAndNewRawLocalValue(bool freezableOwner)
    {
        var scenario = new Scenario(freezableOwner);
        scenario.Coerce = static _ => DependencyProperty.UnsetValue;
        var replacement = new Probe();

        // Retained WPF DependencyObject.cs ProcessCoerceValue resolves a deferred
        // old entry when the callback returns UnsetValue, then uses it as coercion.
        scenario.Owner.SetValue(scenario.Property, replacement);
        var retained = (Probe)scenario.Owner.GetValue(scenario.Property);

        await Assert.That(scenario.Creates).IsEqualTo(1);
        await Assert.That(retained.IsFrozen).IsFalse();
        await Assert.That(ReferenceEquals(retained, replacement)).IsFalse();
        await Assert.That(scenario.Owner.ReadLocalValue(scenario.Property)).IsSameReferenceAs(replacement);
        await Assert.That(scenario.Owner.ReadValueSource(scenario.Property, out _)).IsEqualTo(BaseValueSourceInternal.Local);
        await Assert.That(scenario.Owner.HasCoercedValueModifier(scenario.Property)).IsTrue();

        scenario.Coerce = null;
        scenario.Owner.CoerceValue(scenario.Property);
        await Assert.That(scenario.Owner.GetValue(scenario.Property)).IsSameReferenceAs(replacement);
        await Assert.That(scenario.Owner.HasCoercedValueModifier(scenario.Property)).IsFalse();
        await Assert.That(scenario.Creates).IsEqualTo(1);
    }

    /// <summary>A coercion failure preserves default provenance and only creates the old child if the callback read it.</summary>
    /// <param name="readBeforeThrow">Whether the failing callback demands the old value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowingCoercionPreservesDefaultAndRetry(bool readBeforeThrow)
    {
        var scenario = new Scenario();
        var expected = new InvalidOperationException("coercion rejected replacement");
        object? old = null;
        scenario.Coerce = _ =>
        {
            if (readBeforeThrow)
            {
                old = scenario.Owner.GetValue(scenario.Property);
            }

            throw expected;
        };
        var replacement = new Probe();

        var failure = CaptureFailure(() => scenario.Owner.SetValue(scenario.Property, replacement));

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(scenario.Creates).IsEqualTo(readBeforeThrow ? 1 : 0);
        await Assert.That(scenario.Changes.Count).IsEqualTo(0);
        await AssertDefaultSource(scenario);
        scenario.Coerce = null;
        if (readBeforeThrow)
        {
            await Assert.That(scenario.Owner.GetValue(scenario.Property)).IsSameReferenceAs(old);
        }

        scenario.Owner.SetValue(scenario.Property, replacement);
        await AssertLocalSource(scenario, replacement);
        await Assert.That(scenario.Creates).IsEqualTo(readBeforeThrow ? 1 : 0);
    }

    /// <summary>A factory failure in a retained old-value read does not roll back the accepted assignment and can be retried.</summary>
    /// <param name="freezableOwner">Whether the owner is a Freezable.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetainedOldDefaultFactoryFailureRemainsRetryable(bool freezableOwner)
    {
        var scenario = new Scenario(freezableOwner);
        var expected = new InvalidOperationException("prototype creation failed");
        scenario.OnCreate = () => throw expected;
        var replacement = new Probe();
        scenario.Owner.SetValue(scenario.Property, replacement);
        await Assert.That(scenario.Creates).IsEqualTo(0);
        var retained = scenario.Changes[0];

        var failure = CaptureFailure(() => _ = retained.OldValue);

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(scenario.Creates).IsEqualTo(1);
        await AssertLocalSource(scenario, replacement);
        scenario.OnCreate = null;
        var old = (Probe)retained.OldValue;
        await Assert.That(retained.OldValue).IsSameReferenceAs(old);
        await Assert.That(scenario.Creates).IsEqualTo(RetryAttempts);
        await Assert.That(scenario.Owner.GetValue(scenario.Property)).IsSameReferenceAs(replacement);
        await AssertLocalSource(scenario, replacement);
    }

    /// <summary>A throwing factory demanded inside coercion leaves the owner defaulted until assignment is retried.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FactoryFailureDuringCoercionPreservesUnassignedOwner()
    {
        var scenario = new Scenario();
        var expected = new InvalidOperationException("coercion old default failed");
        scenario.OnCreate = () => throw expected;
        scenario.Coerce = candidate =>
        {
            _ = scenario.Owner.GetValue(scenario.Property);
            return candidate;
        };
        var replacement = new Probe();

        var failure = CaptureFailure(() => scenario.Owner.SetValue(scenario.Property, replacement));

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(scenario.Creates).IsEqualTo(1);
        await AssertDefaultSource(scenario);
        scenario.OnCreate = null;
        scenario.Owner.SetValue(scenario.Property, replacement);
        await Assert.That(scenario.Creates).IsEqualTo(RetryAttempts);
        await AssertLocalSource(scenario, replacement);
    }

    /// <summary>A replacement accepted during a callback survives later demand of the outer assignment's old default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedReplacementRemainsOwnerAfterOuterOldValueRead()
    {
        var scenario = new Scenario();
        var outer = new Probe();
        var nested = new Probe();
        object? old = null;
        scenario.OnChanged = args =>
        {
            if (!ReferenceEquals(args.NewValue, outer))
            {
                return;
            }

            scenario.Owner.SetValue(scenario.Property, nested);
            old = args.OldValue;
        };

        scenario.Owner.SetValue(scenario.Property, outer);

        await Assert.That(scenario.Changes.Count).IsEqualTo(RetryAttempts);
        await Assert.That(scenario.Changes[1].OldValue).IsSameReferenceAs(outer);
        await Assert.That(scenario.Changes[0].OldValue).IsSameReferenceAs(old);
        await Assert.That(scenario.Creates).IsEqualTo(1);
        ((Probe)old!).Value = RetiredMutation;
        await Assert.That(scenario.Owner.GetValue(scenario.Property)).IsSameReferenceAs(nested);
        await AssertLocalSource(scenario, nested);
    }

    /// <summary>Late historical children cannot repromote or forward Changed after replacement or clear.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LateOldDefaultCannotOwnReplacementOrFreshClearedDefault()
    {
        var scenario = new Scenario();
        var owner = (Probe)scenario.Owner;
        var replacement = new Probe();
        owner.SetValue(scenario.Property, replacement);
        var old = (Probe)scenario.Changes[0].OldValue;
        var ownerChanges = 0;
        owner.Changed += (_, _) => ownerChanges++;

        old.Value = RetiredMutation;

        await Assert.That(ownerChanges).IsEqualTo(0);
        await AssertLocalSource(scenario, replacement);
        replacement.Value = ActiveMutation;
        await Assert.That(ownerChanges).IsEqualTo(1);

        owner.ClearValue(scenario.Property);
        var fresh = (Probe)owner.GetValue(scenario.Property);
        await AssertDefaultSource(scenario);
        await Assert.That(ReferenceEquals(fresh, old)).IsFalse();
        await Assert.That(ReferenceEquals(fresh, replacement)).IsFalse();
        await Assert.That(fresh.Value).IsEqualTo(0);
        await Assert.That(scenario.Creates).IsEqualTo(RetryAttempts);
        var afterClear = ownerChanges;
        old.Value = DetachedMutation;
        replacement.Value = DetachedMutation;
        await Assert.That(ownerChanges).IsEqualTo(afterClear);
        await Assert.That(owner.GetValue(scenario.Property)).IsSameReferenceAs(fresh);
        await AssertDefaultSource(scenario);

        fresh.Value = ActiveMutation;
        await Assert.That(ownerChanges > afterClear).IsTrue();
        await AssertLocalSource(scenario, fresh);
    }

    /// <summary>An ordinary frozen default is returned directly rather than treated as a per-owner factory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OrdinaryFrozenDefaultRemainsSharedWithoutPrototypeClone()
    {
        var scenario = new Scenario(factory: false);
        var replacement = new Probe();

        scenario.Owner.SetValue(scenario.Property, replacement);

        await Assert.That(scenario.Changes[0].OldValue).IsSameReferenceAs(scenario.Prototype);
        await Assert.That(scenario.Creates).IsEqualTo(0);
        await AssertLocalSource(scenario, replacement);
    }

    /// <summary>An existing higher-priority origin supplies assignment history without consulting the metadata factory.</summary>
    /// <param name="local">Whether the prior origin is local rather than style.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExistingOriginProvidesOldValueWithoutCreatingDefault(bool local)
    {
        var scenario = new Scenario();
        var original = new Probe();
        var replacement = new Probe();
        if (local)
        {
            scenario.Owner.SetValue(scenario.Property, original);
        }
        else
        {
            ((Probe)scenario.Owner).PublishStyle(scenario.Property, original);
        }

        // Style setup itself remains unverified native behavior and may create a factory prototype.
        var createsBeforeAssignment = scenario.Creates;
        scenario.Changes.Clear();
        scenario.Owner.SetValue(scenario.Property, replacement);

        await Assert.That(scenario.Creates).IsEqualTo(createsBeforeAssignment);
        await Assert.That(scenario.Changes.Count).IsEqualTo(1);
        await Assert.That(scenario.Changes[0].OldValue).IsSameReferenceAs(original);
        await Assert.That(scenario.Creates).IsEqualTo(createsBeforeAssignment);
        await AssertLocalSource(scenario, replacement);
    }

    /// <summary>Checks raw default provenance without materializing its value.</summary>
    /// <param name="scenario">The isolated factory scenario.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertDefaultSource(Scenario scenario)
    {
        await Assert.That(scenario.Owner.ReadLocalValue(scenario.Property)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(scenario.Owner.ReadValueSource(scenario.Property, out var flags)).IsEqualTo(BaseValueSourceInternal.Default);
        await Assert.That(flags).IsEqualTo(default((bool, bool, bool, bool)));
    }

    /// <summary>Checks raw local provenance without an effective-value getter.</summary>
    /// <param name="scenario">The isolated factory scenario.</param>
    /// <param name="value">The expected exact local object.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertLocalSource(Scenario scenario, Probe value)
    {
        await Assert.That(scenario.Owner.ReadLocalValue(scenario.Property)).IsSameReferenceAs(value);
        await Assert.That(scenario.Owner.ReadValueSource(scenario.Property, out var flags)).IsEqualTo(BaseValueSourceInternal.Local);
        await Assert.That(flags).IsEqualTo(default((bool, bool, bool, bool)));
    }

    /// <summary>Captures an exact failure without assertions inside property callbacks.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The failure, if any.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Owns an isolated factory property and observable prototype creation.</summary>
    private sealed class Scenario
    {
        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        /// <param name="freezableOwner">Whether the owner participates in Freezable ownership.</param>
        /// <param name="callback">Whether to retain metadata notifications.</param>
        /// <param name="factory">Whether metadata supplies mutable per-owner defaults.</param>
        internal Scenario(bool freezableOwner = true, bool callback = true, bool factory = true)
        {
            Owner = freezableOwner ? new Probe() : new DependencyObject();
            Prototype.OnCreate = () =>
            {
                Creates++;
                OnCreate?.Invoke();
            };
            Prototype.Freeze();
            PropertyChangedCallback? changed = callback ? (_, args) =>
            {
                Changes.Add(args);
                OnChanged?.Invoke(args);
            } : null;
            var metadata = factory
                ? System.Windows.PropertyMetadata.CreateFreezableDefault(Prototype, changed)
                : new System.Windows.PropertyMetadata(Prototype, changed);
            metadata.CoerceValueCallback = (_, candidate) => Coerce?.Invoke(candidate) ?? candidate;
            Property = DependencyProperty.RegisterAttached($"LazyPrevious{Guid.NewGuid():N}", typeof(Probe), typeof(Scenario), metadata);
        }

        /// <summary>Gets the owner being assigned.</summary>
        internal DependencyObject Owner { get; }

        /// <summary>Gets the isolated dependency property.</summary>
        internal DependencyProperty Property { get; }

        /// <summary>Gets the shared immutable prototype.</summary>
        internal Probe Prototype { get; } = new();

        /// <summary>Gets the prototype clone attempt count.</summary>
        internal int Creates { get; private set; }

        /// <summary>Gets the retained metadata change arguments.</summary>
        internal List<DependencyPropertyChangedEventArgs> Changes { get; } = [];

        /// <summary>Gets or sets the additional action performed during prototype cloning.</summary>
        internal Action? OnCreate { get; set; }

        /// <summary>Gets or sets the additional metadata notification callback.</summary>
        internal Action<DependencyPropertyChangedEventArgs>? OnChanged { get; set; }

        /// <summary>Gets or sets coercion of the proposed assignment.</summary>
        internal Func<object, object>? Coerce { get; set; }
    }

    /// <summary>Provides a mutable child, distinguishable factory creation and a style-origin publisher.</summary>
    private sealed class Probe : Freezable
    {
        /// <summary>The child scalar whose mutation emits Changed.</summary>
        private static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(Probe), new(0));

        /// <summary>Gets or sets the mutable child scalar.</summary>
        internal int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>Gets or sets this exact prototype's creation hook.</summary>
        internal Action? OnCreate { get; set; }

        /// <summary>Publishes a value below the local layer.</summary>
        /// <param name="property">The property identity.</param>
        /// <param name="value">The style value.</param>
        internal void PublishStyle(DependencyProperty property, Probe value) => SetStyleValue(property, value);

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore()
        {
            OnCreate?.Invoke();
            return new Probe();
        }
    }

    /// <summary>Records concrete typed changes from the property store.</summary>
    /// <param name="next">The change consumer.</param>
    private sealed class Observer(Action<RPF.Core.ReactivePropertyChange<object?>> next) : IObserver<RPF.Core.ReactivePropertyChange<object?>>
    {
        /// <inheritdoc/>
        public void OnCompleted()
        {
        }

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnNext(RPF.Core.ReactivePropertyChange<object?> value) => next(value);
    }
}
