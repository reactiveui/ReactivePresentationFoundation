// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks retained WPF source behavior for deferred UnsetValue current copies; native runtime execution is unverified.</summary>
public sealed class FreezableFrozenCurrentBindingParityUnsetFallbackTests
{
    /// <summary>The distinct nonnull metadata default of the captured property.</summary>
    private const string CapturedDefault = "captured object metadata fallback";

    /// <summary>The distinct nonnull metadata default of the provider's own property.</summary>
    private const string DeferredDefault = "deferred object metadata fallback";

    /// <summary>The raw source value beneath the deferred projection.</summary>
    private const string RawValue = "raw source local value";

    /// <summary>The extension result that bypasses provider evaluation.</summary>
    private const string OverrideValue = "effective extension result";

    /// <summary>The provider evaluations after a rejected attempt and a retry.</summary>
    private const int RetryCalls = 2;

    /// <summary>Fully resolved current copies assign the default locally while retaining the cached source sentinel.</summary>
    /// <param name="frozen">Whether to create a frozen current-value copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnshiftedUnsetCachesSentinelAndAssignsMetadataFallback(bool frozen)
    {
        var scenario = new Scenario();
        object? assigned = null;
        object? sourceAtAssignment = null;
        scenario.Source.OnCopyAssignment = (property, value) =>
        {
            if (property != scenario.Deferred)
            {
                return;
            }

            assigned = value;
            sourceAtAssignment = scenario.Source.ReadLocalValue(property);
        };

        var first = Copy(scenario.Source, frozen);
        var second = Copy(scenario.Source, frozen);

        await Assert.That(assigned).IsEqualTo(DeferredDefault);
        await Assert.That(sourceAtAssignment).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(first.GetValue(scenario.Deferred)).IsEqualTo(DeferredDefault);
        await Assert.That(first.ReadLocalValue(scenario.Deferred)).IsEqualTo(DeferredDefault);
        await Assert.That(second.GetValue(scenario.Deferred)).IsEqualTo(DeferredDefault);
        await Assert.That(second.ReadLocalValue(scenario.Deferred)).IsEqualTo(DeferredDefault);
        await Assert.That(first.IsFrozen).IsEqualTo(frozen);
        await Assert.That(second.IsFrozen).IsEqualTo(frozen);
        await Assert.That(scenario.Source.GetValue(scenario.Deferred)).IsEqualTo(DeferredDefault);
        await Assert.That(scenario.Source.GetValue(scenario.Deferred)).IsEqualTo(DeferredDefault);
        await Assert.That(scenario.Source.ReadLocalValue(scenario.Deferred)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(ReadRaw(scenario.Source, scenario.Deferred)).IsEqualTo(RawValue);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
        await Assert.That(scenario.Source.IsFrozen).IsFalse();
    }

    /// <summary>A validator can reject the object-typed sentinel without consuming its exact deferred request.</summary>
    /// <param name="frozen">Whether to create a frozen current-value copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnshiftedRejectedSentinelRemainsRetryable(bool frozen)
    {
        var scenario = new Scenario();
        var request = scenario.Source.CaptureDeferredCurrentValue(scenario.Deferred).Value;
        var sentinelValidations = 0;
        scenario.ValidateDeferred = value =>
        {
            if (!ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                return true;
            }

            sentinelValidations++;
            return false;
        };

        var failure = CaptureFailure(() => Copy(scenario.Source, frozen));

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(sentinelValidations).IsEqualTo(1);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
        await Assert.That(scenario.Source.CaptureDeferredCurrentValue(scenario.Deferred).Value).IsSameReferenceAs(request);
        await Assert.That(ReadRaw(scenario.Source, scenario.Deferred)).IsEqualTo(RawValue);
        scenario.ValidateDeferred = null;

        var retry = Copy(scenario.Source, frozen);

        await Assert.That(retry.ReadLocalValue(scenario.Deferred)).IsEqualTo(DeferredDefault);
        await Assert.That(retry.IsFrozen).IsEqualTo(frozen);
        await Assert.That(scenario.Source.GetValue(scenario.Deferred)).IsEqualTo(DeferredDefault);
        await Assert.That(scenario.Source.ReadLocalValue(scenario.Deferred)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(RetryCalls);
    }

    /// <summary>Accepting validation observes the unresolved request before source caching and target fallback assignment.</summary>
    /// <param name="frozen">Whether to create a frozen current-value copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnshiftedAcceptingValidatorSeesSentinelBeforeFallbackAssignment(bool frozen)
    {
        var scenario = new Scenario();
        var request = scenario.Source.CaptureDeferredCurrentValue(scenario.Deferred).Value;
        var sentinelValidations = 0;
        var requestRetainedAtValidation = false;
        var sentinelCachedAtAssignment = false;
        scenario.ValidateDeferred = value =>
        {
            if (!ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                return true;
            }

            sentinelValidations++;
            requestRetainedAtValidation = ReferenceEquals(request, scenario.Source.CaptureDeferredCurrentValue(scenario.Deferred).Value);
            return true;
        };
        scenario.Source.OnCopyAssignment = (property, _) =>
        {
            if (property != scenario.Deferred)
            {
                return;
            }

            sentinelCachedAtAssignment = ReferenceEquals(scenario.Source.ReadLocalValue(property), DependencyProperty.UnsetValue);
        };

        var copy = Copy(scenario.Source, frozen);

        await Assert.That(sentinelValidations).IsEqualTo(1);
        await Assert.That(requestRetainedAtValidation).IsTrue();
        await Assert.That(sentinelCachedAtAssignment).IsTrue();
        await Assert.That(copy.ReadLocalValue(scenario.Deferred)).IsEqualTo(DeferredDefault);
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
    }

    /// <summary>A shifted rejection uses the captured object's validator and leaves both attempts retryable.</summary>
    /// <param name="frozen">Whether to create a frozen current-value copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShiftedRejectedSentinelUsesCapturedValidatorWithoutCaching(bool frozen)
    {
        var scenario = new Scenario(shift: true);
        var request = scenario.Source.CaptureDeferredCurrentValue(scenario.Deferred).Value;
        var capturedValidations = 0;
        var deferredValidations = 0;
        scenario.ValidateCaptured = value =>
        {
            if (!ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                return true;
            }

            capturedValidations++;
            return false;
        };
        scenario.ValidateDeferred = _ =>
        {
            deferredValidations++;
            return true;
        };

        var first = CaptureFailure(() => Copy(scenario.Source, frozen));
        scenario.RestoreChild();
        var second = CaptureFailure(() => Copy(scenario.Source, frozen));

        await Assert.That(first).IsTypeOf<InvalidOperationException>();
        await Assert.That(second).IsTypeOf<InvalidOperationException>();
        await Assert.That(capturedValidations).IsEqualTo(RetryCalls);
        await Assert.That(deferredValidations).IsEqualTo(0);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(RetryCalls);
        await Assert.That(scenario.Source.CaptureDeferredCurrentValue(scenario.Deferred).Value).IsSameReferenceAs(request);
        await Assert.That(scenario.Source.GetValue(scenario.Captured)).IsEqualTo(RawValue);
        await Assert.That(ReadRaw(scenario.Source, scenario.Deferred)).IsEqualTo(RawValue);
        await Assert.That(scenario.Source.IsFrozen).IsFalse();
    }

    /// <summary>A shifted accepted sentinel reaches target assignment with the captured metadata default.</summary>
    /// <param name="frozen">Whether to attempt a frozen current-value copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShiftedAcceptedSentinelUsesCapturedFallbackAtAssignmentBoundary(bool frozen)
    {
        var scenario = new Scenario(shift: true);
        var expected = new InvalidOperationException("stop at captured fallback assignment");
        var capturedValidations = 0;
        object? assigned = null;
        scenario.ValidateCaptured = value =>
        {
            if (!ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                return true;
            }

            capturedValidations++;
            return true;
        };
        scenario.Source.OnCopyAssignment = (property, value) =>
        {
            if (property != scenario.Captured)
            {
                return;
            }

            assigned = value;
            throw expected;
        };

        var failure = CaptureFailure(() => Copy(scenario.Source, frozen));

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(assigned).IsEqualTo(CapturedDefault);
        await Assert.That(capturedValidations).IsEqualTo(1);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);

        // Native GetEffectiveValue writes an entry with the live property's identity at
        // CheckEntryIndex(capturedProperty.GlobalIndex). The subsequent shifted source
        // layout is not asserted without a native runtime observation.
    }

    /// <summary>An effective-read override can bypass or delegate to sentinel resolution through the same extension boundary.</summary>
    /// <param name="frozen">Whether to create a frozen current-value copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OverrideCanBypassThenDelegateToUnsetFallback(bool frozen)
    {
        var scenario = new Scenario();
        var request = scenario.Source.CaptureDeferredCurrentValue(scenario.Deferred).Value;
        scenario.Source.OnRead = static _ => OverrideValue;

        var overridden = Copy(scenario.Source, frozen);

        await Assert.That(overridden.ReadLocalValue(scenario.Deferred)).IsEqualTo(OverrideValue);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(0);
        await Assert.That(scenario.Source.CaptureDeferredCurrentValue(scenario.Deferred).Value).IsSameReferenceAs(request);
        var delegatedReads = 0;
        scenario.Source.OnRead = property =>
        {
            delegatedReads++;
            return scenario.Source.ReadBase(property);
        };

        var delegated = Copy(scenario.Source, frozen);

        await Assert.That(delegatedReads).IsEqualTo(1);
        await Assert.That(delegated.ReadLocalValue(scenario.Deferred)).IsEqualTo(DeferredDefault);
        await Assert.That(delegated.IsFrozen).IsEqualTo(frozen);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
        scenario.Source.OnRead = null;
        await Assert.That(scenario.Source.GetValue(scenario.Deferred)).IsEqualTo(DeferredDefault);
        await Assert.That(scenario.Source.ReadLocalValue(scenario.Deferred)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>A cached factory fallback is copied as a local value and child-copy reentry retains ordinary sentinel rejection.</summary>
    /// <param name="frozen">Whether to create a frozen current-value copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CachedFactoryFallbackCopiesChildWithoutLeakingDeferredFrame(bool frozen)
    {
        var prototype = new Probe();
        prototype.Freeze();
        var property = DependencyProperty.RegisterAttached(
            $"FactoryFallback{Guid.NewGuid():N}",
            typeof(object),
            typeof(Probe),
            System.Windows.PropertyMetadata.CreateFreezableDefault(prototype));
        var source = new Probe();
        var fallback = (Probe)source.GetValue(property);
        var nested = new Probe();
        var nestedCalls = 0;
        nested.InstallDeferredCurrentValueRequest(property, () =>
        {
            nestedCalls++;
            return DependencyProperty.UnsetValue;
        });
        var nestedRequest = nested.CaptureDeferredCurrentValue(property).Value;
        var providerCalls = 0;
        source.InstallDeferredCurrentValueRequest(property, () =>
        {
            providerCalls++;
            return DependencyProperty.UnsetValue;
        });
        var childCopies = 0;
        Exception? nestedFailure = null;
        fallback.OnCreate = () =>
        {
            childCopies++;
            nestedFailure = CaptureFailure(() => nested.GetValue(property));
        };

        var copy = Copy(source, frozen);
        var copiedChild = (Probe)copy.GetValue(property);

        await Assert.That(ReferenceEquals(copiedChild, fallback)).IsFalse();
        await Assert.That(copy.ReadLocalValue(property)).IsSameReferenceAs(copiedChild);
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(copiedChild.IsFrozen).IsEqualTo(frozen);
        await Assert.That(source.GetValue(property)).IsSameReferenceAs(fallback);
        await Assert.That(source.ReadLocalValue(property)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(providerCalls).IsEqualTo(1);
        await Assert.That(childCopies).IsEqualTo(1);
        await Assert.That(nestedFailure).IsTypeOf<ArgumentException>();
        await Assert.That(nestedCalls).IsEqualTo(1);
        await Assert.That(nested.CaptureDeferredCurrentValue(property).Value).IsSameReferenceAs(nestedRequest);
    }

    /// <summary>Reads physical local storage beneath a deferred projection.</summary>
    /// <param name="source">The owner.</param>
    /// <param name="property">The local property.</param>
    /// <returns>The raw local assignment.</returns>
    private static object? ReadRaw(Probe source, DependencyProperty property)
    {
        var values = new Dictionary<DependencyProperty, object?>();
        source.CopyLocalValuesTo(values);
        return values[property];
    }

    /// <summary>Runs the selected current-value copy.</summary>
    /// <param name="source">The mutable owner.</param>
    /// <param name="frozen">Whether to freeze the result.</param>
    /// <returns>The copy.</returns>
    private static Probe Copy(Probe source, bool frozen) => (Probe)(frozen ? source.GetCurrentValueAsFrozen() : source.CloneCurrentValue());

    /// <summary>Captures a callback's exact failure.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The exception, if any.</returns>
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

    /// <summary>Owns unique object properties, validators and repeatable captured-array mutation.</summary>
    private sealed class Scenario
    {
        /// <summary>The value appended to replace the captured backing array.</summary>
        private const string GrowthValue = "later array growth value";

        /// <summary>The number of later entries that forces replacement of a small captured array.</summary>
        private const int GrowthCount = 64;

        /// <summary>The first child whose copy can replace and shift the source array.</summary>
        private readonly Probe _child = new();

        /// <summary>The first registered property, removed to shift the live numeric cursor.</summary>
        private readonly DependencyProperty _childProperty;

        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        /// <param name="shift">Whether child copying shifts the deferred slot onto the captured property.</param>
        internal Scenario(bool shift = false)
        {
            _childProperty = Register("Child", null);
            Captured = DependencyProperty.RegisterAttached($"Captured{Guid.NewGuid():N}", typeof(object), typeof(Scenario), new(CapturedDefault), value => ValidateCaptured?.Invoke(value) ?? true);
            Deferred = DependencyProperty.RegisterAttached($"Deferred{Guid.NewGuid():N}", typeof(object), typeof(Scenario), new(DeferredDefault), value => ValidateDeferred?.Invoke(value) ?? true);
            if (shift)
            {
                Source.SetValue(_childProperty, _child);
                Source.SetValue(Captured, RawValue);
                var batches = new DependencyProperty[RetryCalls][];
                for (var batch = 0; batch < batches.Length; batch++)
                {
                    batches[batch] = new DependencyProperty[GrowthCount];
                    for (var index = 0; index < batches[batch].Length; index++)
                    {
                        batches[batch][index] = Register("Growth", null);
                    }
                }

                var childCopies = 0;
                _child.OnCreate = () =>
                {
                    var batchIndex = childCopies;
                    childCopies++;
                    foreach (var property in batches[batchIndex])
                    {
                        Source.SetValue(property, GrowthValue);
                    }

                    Source.ClearValue(_childProperty);
                };
            }

            Source.SetValue(Deferred, RawValue);
            Source.InstallDeferredCurrentValueRequest(Deferred, () =>
            {
                ProviderCalls++;
                return DependencyProperty.UnsetValue;
            });
        }

        /// <summary>Gets the mutable source.</summary>
        internal Probe Source { get; } = new();

        /// <summary>Gets the object property retained by the old array.</summary>
        internal DependencyProperty Captured { get; }

        /// <summary>Gets the object property owning the provider.</summary>
        internal DependencyProperty Deferred { get; }

        /// <summary>Gets the deferred provider evaluations.</summary>
        internal int ProviderCalls { get; private set; }

        /// <summary>Gets or sets the captured property's post-setup validation.</summary>
        internal Func<object, bool>? ValidateCaptured { get; set; }

        /// <summary>Gets or sets the provider property's post-setup validation.</summary>
        internal Func<object, bool>? ValidateDeferred { get; set; }

        /// <summary>Restores the first slot before another shifted attempt.</summary>
        internal void RestoreChild() => Source.SetValue(_childProperty, _child);

        /// <summary>Registers an isolated ordinary object property.</summary>
        /// <param name="name">The descriptive name prefix.</param>
        /// <param name="defaultValue">The metadata default.</param>
        /// <returns>The property.</returns>
        private static DependencyProperty Register(string name, object? defaultValue) =>
            DependencyProperty.RegisterAttached($"{name}{Guid.NewGuid():N}", typeof(object), typeof(Scenario), new(defaultValue));
    }

    /// <summary>Exposes read, child creation and target assignment extension boundaries.</summary>
    private sealed class Probe : Freezable
    {
        /// <summary>Gets or sets the callback made before creating this instance's copy.</summary>
        internal Action? OnCreate { get; set; }

        /// <summary>Gets or sets the effective read extension.</summary>
        internal Func<DependencyProperty, object>? OnRead { get; set; }

        /// <summary>Gets or sets the callback inherited only by new copy targets.</summary>
        internal Action<DependencyProperty, object>? OnCopyAssignment { get; set; }

        /// <summary>Gets or sets this copy target's assignment callback.</summary>
        private Action<DependencyProperty, object>? OnAssignment { get; set; }

        /// <summary>Reads through the base extension implementation.</summary>
        /// <param name="property">The property identity.</param>
        /// <returns>The effective value.</returns>
        internal object ReadBase(DependencyProperty property) => base.GetValueCore(property);

        /// <inheritdoc/>
        protected override object GetValueCore(DependencyProperty dp) => OnRead is { } read ? read(dp) : base.GetValueCore(dp);

        /// <inheritdoc/>
        protected override void SetValueCore(DependencyProperty dp, object value)
        {
            OnAssignment?.Invoke(dp, value);
            base.SetValueCore(dp, value);
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore()
        {
            OnCreate?.Invoke();
            return new Probe { OnAssignment = OnCopyAssignment };
        }
    }
}
