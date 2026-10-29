// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks validation before unshifted deferred current-value copies cache their source candidate.</summary>
public sealed class FreezableFrozenCurrentBindingParityUnshiftedValidatorTests
{
    /// <summary>The original local integer retained beneath the projection.</summary>
    private const int Original = 7;

    /// <summary>The type-valid deferred candidate.</summary>
    private const int Candidate = 19;

    /// <summary>The nested candidate rejected by the copy validator.</summary>
    private const int NestedCandidate = 23;

    /// <summary>The provider evaluations after a failed copy and a successful retry.</summary>
    private const int RetryCalls = 2;

    /// <summary>The provider's position in the inflation and assignment sequence.</summary>
    private const int ProviderOrder = 1;

    /// <summary>The first validator's position in the sequence.</summary>
    private const int ValidationOrder = 2;

    /// <summary>The target assignment's position in the sequence.</summary>
    private const int AssignmentOrder = 3;

    /// <summary>A rejected candidate cannot be cached and the exact request can be retried.</summary>
    /// <param name="frozen">Whether to produce a frozen copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectedValidatorRetainsExactRequestForRetry(bool frozen)
    {
        var scenario = new Scenario();
        var request = scenario.Source.CaptureDeferredCurrentValue(scenario.Property).Value;
        var validationCalls = 0;
        scenario.Validate = _ =>
        {
            validationCalls++;
            return false;
        };

        var failure = CaptureFailure(() => Copy(scenario.Source, frozen));

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(validationCalls).IsEqualTo(1);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
        await Assert.That(scenario.Source.CaptureDeferredCurrentValue(scenario.Property).Value).IsSameReferenceAs(request);
        await Assert.That(ReadRaw(scenario)).IsEqualTo(Original);
        await Assert.That(scenario.Source.IsFrozen).IsFalse();

        scenario.Validate = null;
        var copy = Copy(scenario.Source, frozen);

        await Assert.That(copy.GetValue(scenario.Property)).IsEqualTo(Candidate);
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(RetryCalls);
        await Assert.That(scenario.Source.GetValue(scenario.Property)).IsEqualTo(Candidate);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(RetryCalls);
        await Assert.That(ReadRaw(scenario)).IsEqualTo(Original);
    }

    /// <summary>A throwing validator propagates its exact exception and leaves its request retryable.</summary>
    /// <param name="frozen">Whether to produce a frozen copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowingValidatorRetainsExceptionAndRetryableRequest(bool frozen)
    {
        var scenario = new Scenario();
        var request = scenario.Source.CaptureDeferredCurrentValue(scenario.Property).Value;
        var expected = new InvalidOperationException("unshifted validator failed");
        scenario.Validate = _ => throw expected;

        var failure = CaptureFailure(() => Copy(scenario.Source, frozen));

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
        await Assert.That(scenario.Source.CaptureDeferredCurrentValue(scenario.Property).Value).IsSameReferenceAs(request);
        await Assert.That(ReadRaw(scenario)).IsEqualTo(Original);

        scenario.Validate = null;
        var copy = Copy(scenario.Source, frozen);

        await Assert.That(copy.GetValue(scenario.Property)).IsEqualTo(Candidate);
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(scenario.Source.GetValue(scenario.Property)).IsEqualTo(Candidate);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(RetryCalls);
    }

    /// <summary>Source inflation validates and caches the candidate before assigning the target.</summary>
    /// <param name="frozen">Whether to produce a frozen copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AcceptingValidatorPrecedesSourceCacheAndTargetAssignment(bool frozen)
    {
        var scenario = new Scenario();
        var request = scenario.Source.CaptureDeferredCurrentValue(scenario.Property).Value;
        var sequence = 0;
        var providerOrder = 0;
        var validationOrder = 0;
        var assignmentOrder = 0;
        var requestRetainedDuringValidation = false;
        object? sourceAtAssignment = null;
        scenario.OnProvide = () =>
        {
            ++sequence;
            providerOrder = sequence;
        };
        scenario.Validate = _ =>
        {
            if (validationOrder != 0)
            {
                return true;
            }

            ++sequence;
            validationOrder = sequence;
            requestRetainedDuringValidation = ReferenceEquals(request, scenario.Source.CaptureDeferredCurrentValue(scenario.Property).Value);
            return true;
        };
        scenario.Source.OnCopyAssignment = (_, _) =>
        {
            ++sequence;
            assignmentOrder = sequence;
            sourceAtAssignment = scenario.Source.CaptureDeferredCurrentValue(scenario.Property).Value;
        };

        var copy = Copy(scenario.Source, frozen);

        await Assert.That(providerOrder).IsEqualTo(ProviderOrder);
        await Assert.That(validationOrder).IsEqualTo(ValidationOrder);
        await Assert.That(assignmentOrder).IsEqualTo(AssignmentOrder);
        await Assert.That(requestRetainedDuringValidation).IsTrue();
        await Assert.That(sourceAtAssignment).IsEqualTo(Candidate);
        await Assert.That(copy.GetValue(scenario.Property)).IsEqualTo(Candidate);
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(scenario.Source.GetValue(scenario.Property)).IsEqualTo(Candidate);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
        await Assert.That(ReadRaw(scenario)).IsEqualTo(Original);
    }

    /// <summary>An effective-value override can supply the copy without touching the deferred provider.</summary>
    /// <param name="frozen">Whether to produce a frozen copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OverrideShortCircuitRetainsUntouchedProvider(bool frozen)
    {
        var scenario = new Scenario();
        var request = scenario.Source.CaptureDeferredCurrentValue(scenario.Property).Value;
        var overrideCalls = 0;
        scenario.Source.OnRead = _ =>
        {
            overrideCalls++;
            return NestedCandidate;
        };

        var copy = Copy(scenario.Source, frozen);

        await Assert.That(copy.GetValue(scenario.Property)).IsEqualTo(NestedCandidate);
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(overrideCalls).IsEqualTo(1);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(0);
        await Assert.That(scenario.Source.CaptureDeferredCurrentValue(scenario.Property).Value).IsSameReferenceAs(request);
        scenario.Source.OnRead = null;
        await Assert.That(scenario.Source.GetValue(scenario.Property)).IsEqualTo(Candidate);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
    }

    /// <summary>A validator's nested ordinary read keeps type-only deferred validation on another owner.</summary>
    /// <param name="frozen">Whether to produce a frozen copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedOrdinaryReadDoesNotInheritCopyValidator(bool frozen)
    {
        var scenario = new Scenario();
        var nested = new Probe();
        var nestedCalls = 0;
        var nestedValidationCalls = 0;
        object? observed = null;
        nested.SetValue(scenario.Property, Original);
        nested.InstallDeferredCurrentValueRequest(scenario.Property, () =>
        {
            nestedCalls++;
            return NestedCandidate;
        });
        scenario.Validate = value =>
        {
            if (value == NestedCandidate)
            {
                nestedValidationCalls++;
                return false;
            }

            observed = nested.GetValue(scenario.Property);
            return true;
        };

        var copy = Copy(scenario.Source, frozen);

        await Assert.That(copy.GetValue(scenario.Property)).IsEqualTo(Candidate);
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(observed).IsEqualTo(NestedCandidate);
        await Assert.That(nested.GetValue(scenario.Property)).IsEqualTo(NestedCandidate);
        await Assert.That(nestedCalls).IsEqualTo(1);
        await Assert.That(nestedValidationCalls).IsEqualTo(0);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
    }

    /// <summary>Reads raw storage without evaluating the deferred provider.</summary>
    /// <param name="scenario">The isolated source scenario.</param>
    /// <returns>The original local value.</returns>
    private static object? ReadRaw(Scenario scenario)
    {
        var values = new Dictionary<DependencyProperty, object?>();
        scenario.Source.CopyLocalValuesTo(values);
        return values[scenario.Property];
    }

    /// <summary>Creates the selected current-value copy.</summary>
    /// <param name="source">The mutable source.</param>
    /// <param name="frozen">Whether to freeze the result.</param>
    /// <returns>The copy.</returns>
    private static Probe Copy(Probe source, bool frozen) => (Probe)(frozen ? source.GetCurrentValueAsFrozen() : source.CloneCurrentValue());

    /// <summary>Captures an operation's precise failure.</summary>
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

    /// <summary>Owns a unique validated property and one unresolved source request.</summary>
    private sealed class Scenario
    {
        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        internal Scenario()
        {
            Property = DependencyProperty.RegisterAttached(
                $"Deferred{Guid.NewGuid():N}",
                typeof(int),
                typeof(Scenario),
                new(0),
                value => value is int integer && (Validate?.Invoke(integer) ?? true));
            Source.SetValue(Property, Original);
            Source.InstallDeferredCurrentValueRequest(Property, () =>
            {
                ProviderCalls++;
                OnProvide?.Invoke();
                return Candidate;
            });
        }

        /// <summary>Gets the source being copied.</summary>
        internal Probe Source { get; } = new();

        /// <summary>Gets the isolated validated integer property.</summary>
        internal DependencyProperty Property { get; }

        /// <summary>Gets the number of deferred provider evaluations.</summary>
        internal int ProviderCalls { get; private set; }

        /// <summary>Gets or sets validation after setup.</summary>
        internal Func<int, bool>? Validate { get; set; }

        /// <summary>Gets or sets the provider observation callback.</summary>
        internal Action? OnProvide { get; set; }
    }

    /// <summary>Exposes source reads and target assignments at their extension boundaries.</summary>
    private sealed class Probe : Freezable
    {
        /// <summary>Gets or sets the source effective-read override.</summary>
        internal Func<DependencyProperty, object>? OnRead { get; set; }

        /// <summary>Gets or sets the assignment callback installed only on new copies.</summary>
        internal Action<DependencyProperty, object>? OnCopyAssignment { get; set; }

        /// <summary>Gets or sets the callback for this instance's assignments.</summary>
        private Action<DependencyProperty, object>? OnAssignment { get; set; }

        /// <inheritdoc/>
        protected override object GetValueCore(DependencyProperty dp) => OnRead is { } read ? read(dp) : base.GetValueCore(dp);

        /// <inheritdoc/>
        protected override void SetValueCore(DependencyProperty dp, object value)
        {
            OnAssignment?.Invoke(dp, value);
            base.SetValueCore(dp, value);
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new Probe { OnAssignment = OnCopyAssignment };
    }
}
