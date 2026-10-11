// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks captured-property validators before shifted deferred copies cache a candidate.</summary>
public sealed class FreezableFrozenCurrentBindingParityValidatorTests
{
    /// <summary>The deferred integer accepted by the captured property's type.</summary>
    private const int Candidate = 19;

    /// <summary>The replacement integer installed from a validator callback.</summary>
    private const int Replacement = 23;

    /// <summary>The original captured integer value.</summary>
    private const int Original = 7;

    /// <summary>The preserved local value beneath the deferred projection.</summary>
    private const string RawValue = "raw";

    /// <summary>The value appended to force a new backing array.</summary>
    private const string GrowthValue = "growth";

    /// <summary>The nested value accepted only by its own object property.</summary>
    private const string NestedValue = "nested";

    /// <summary>The number of providers evaluated after a retry or replacement.</summary>
    private const int TwoProviderCalls = 2;

    /// <summary>A type-valid candidate rejected by the captured validator remains retryable.</summary>
    /// <param name="frozen">Whether the copy is frozen.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectedCapturedValidationRetainsExactDeferredRequest(bool frozen)
    {
        var scenario = new Scenario();
        var request = scenario.Source.CaptureDeferredCurrentValue(scenario.Deferred).Value;
        var validationCalls = 0;
        scenario.ValidateCandidate = value =>
        {
            validationCalls++;
            return value != Candidate;
        };

        var failure = CaptureFailure(() => Copy(scenario.Source, frozen));

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(validationCalls).IsEqualTo(1);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
        await Assert.That(scenario.Source.CaptureDeferredCurrentValue(scenario.Deferred).Value).IsSameReferenceAs(request);
        await Assert.That(ReadRawLocalValue(scenario.Source, scenario.Deferred)).IsEqualTo(RawValue);
        await Assert.That(scenario.Source.GetValue(scenario.Middle)).IsEqualTo(Original);
        await Assert.That(scenario.Source.IsFrozen).IsFalse();

        scenario.ValidateCandidate = null;
        scenario.RestoreChild();
        var copy = Copy(scenario.Source, frozen);

        await Assert.That(copy.GetValue(scenario.Middle)).IsEqualTo(Candidate);
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(TwoProviderCalls);
    }

    /// <summary>A validator accepting the captured candidate permits the shifted projection.</summary>
    /// <param name="frozen">Whether the copy is frozen.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AcceptedCapturedValidationPermitsShiftedProjection(bool frozen)
    {
        var scenario = new Scenario();
        var validatedCandidate = false;
        scenario.ValidateCandidate = value =>
        {
            validatedCandidate |= value == Candidate;
            return true;
        };

        var copy = Copy(scenario.Source, frozen);

        await Assert.That(validatedCandidate).IsTrue();
        await Assert.That(copy.GetValue(scenario.Middle)).IsEqualTo(Candidate);
        await Assert.That(copy.GetValue(scenario.Deferred)).IsEqualTo(GrowthValue);
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
    }

    /// <summary>A validator's exception propagates unchanged and cannot poison a later ordinary read.</summary>
    /// <param name="frozen">Whether the copy is frozen.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowingCapturedValidationPreservesFailureAndDeferredRequest(bool frozen)
    {
        var scenario = new Scenario();
        var request = scenario.Source.CaptureDeferredCurrentValue(scenario.Deferred).Value;
        var expected = new InvalidOperationException("captured validator failed");
        scenario.ValidateCandidate = _ => throw expected;

        var failure = CaptureFailure(() => Copy(scenario.Source, frozen));

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
        await Assert.That(scenario.Source.CaptureDeferredCurrentValue(scenario.Deferred).Value).IsSameReferenceAs(request);
        await Assert.That(scenario.Source.GetValue(scenario.Middle)).IsEqualTo(Original);
        await Assert.That(ReadRawLocalValue(scenario.Source, scenario.Deferred)).IsEqualTo(RawValue);
        await Assert.That(scenario.Source.GetValue(scenario.Deferred)).IsEqualTo(Candidate);
        await Assert.That(scenario.Source.GetValue(scenario.Deferred)).IsEqualTo(Candidate);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(TwoProviderCalls);
    }

    /// <summary>A nested read in the validator keeps the nested object's own property validation.</summary>
    /// <param name="frozen">Whether the copy is frozen.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CapturedValidatorNestedReadUsesItsOwnObjectProperty(bool frozen)
    {
        var scenario = new Scenario();
        var nested = new Probe();
        var nestedCalls = 0;
        object? observed = null;
        nested.SetValue(scenario.Deferred, RawValue);
        nested.InstallDeferredCurrentValueRequest(scenario.Deferred, () =>
        {
            nestedCalls++;
            return NestedValue;
        });
        scenario.ValidateCandidate = _ =>
        {
            observed = nested.GetValue(scenario.Deferred);
            return true;
        };

        var copy = Copy(scenario.Source, frozen);

        await Assert.That(copy.GetValue(scenario.Middle)).IsEqualTo(Candidate);
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(observed).IsEqualTo(NestedValue);
        await Assert.That(nested.GetValue(scenario.Deferred)).IsEqualTo(NestedValue);
        await Assert.That(nestedCalls).IsEqualTo(1);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
    }

    /// <summary>A validator replacing the request projects the successor rather than the retired candidate.</summary>
    /// <param name="frozen">Whether the copy is frozen.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CapturedValidatorReplacementRetiresOldCandidate(bool frozen)
    {
        var scenario = new Scenario();
        var replacementCalls = 0;
        var replaced = false;
        scenario.ValidateCandidate = _ =>
        {
            if (replaced)
            {
                return true;
            }

            replaced = true;
            scenario.Source.InstallDeferredCurrentValueRequest(scenario.Deferred, () =>
            {
                replacementCalls++;
                return Replacement;
            });

            return true;
        };

        var copy = Copy(scenario.Source, frozen);

        await Assert.That(replaced).IsTrue();
        await Assert.That(copy.GetValue(scenario.Middle)).IsEqualTo(Replacement);
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
        await Assert.That(replacementCalls).IsEqualTo(1);
    }

    /// <summary>Reads physical local storage without projecting or evaluating a deferred current value.</summary>
    /// <param name="source">The source whose backing value is inspected.</param>
    /// <param name="property">The local property to inspect.</param>
    /// <returns>The raw local value beneath any deferred projection.</returns>
    private static object? ReadRawLocalValue(Probe source, DependencyProperty property)
    {
        var values = new Dictionary<DependencyProperty, object?>();
        source.CopyLocalValuesTo(values);
        return values[property];
    }

    /// <summary>Runs the selected current-value copy operation.</summary>
    /// <param name="source">The mutable source.</param>
    /// <param name="frozen">Whether to freeze the copy.</param>
    /// <returns>The copy.</returns>
    private static Probe Copy(Probe source, bool frozen) => (Probe)(frozen ? source.GetCurrentValueAsFrozen() : source.CloneCurrentValue());

    /// <summary>Captures the precise callback failure.</summary>
    /// <param name="action">The copy operation.</param>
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

    /// <summary>Owns isolated property identities and two repeatable growth-and-shift attempts.</summary>
    private sealed class Scenario
    {
        /// <summary>The number of independent copy attempts with fresh growth properties.</summary>
        private const int GrowthBatches = 2;

        /// <summary>The entries needed to replace the captured backing array.</summary>
        private const int GrowthBatchSize = 64;

        /// <summary>The source child whose copying shifts the later entries.</summary>
        private readonly Probe _child = new();

        /// <summary>The growth properties registered after the deferred entry.</summary>
        private readonly DependencyProperty[][] _growth = new DependencyProperty[GrowthBatches][];

        /// <summary>The child property registered before the captured validator slot.</summary>
        private readonly DependencyProperty _childProperty;

        /// <summary>The next fresh batch used by the child callback.</summary>
        private int _nextBatch;

        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        internal Scenario()
        {
            var suffix = Guid.NewGuid().ToString("N");
            _childProperty = DependencyProperty.RegisterAttached($"Child{suffix}", typeof(object), typeof(Scenario));
            Middle = DependencyProperty.RegisterAttached($"Middle{suffix}", typeof(int), typeof(Scenario), new(0), value =>
                value is int integer && (ValidateCandidate?.Invoke(integer) ?? true));
            Deferred = DependencyProperty.RegisterAttached($"Deferred{suffix}", typeof(object), typeof(Scenario));
            for (var batch = 0; batch < _growth.Length; batch++)
            {
                _growth[batch] = new DependencyProperty[GrowthBatchSize];
                for (var index = 0; index < GrowthBatchSize; index++)
                {
                    _growth[batch][index] = DependencyProperty.RegisterAttached($"Growth{suffix}_{batch}_{index}", typeof(object), typeof(Scenario));
                }
            }

            Source.SetValue(_childProperty, _child);
            Source.SetValue(Middle, Original);
            Source.SetValue(Deferred, RawValue);
            Source.InstallDeferredCurrentValueRequest(Deferred, () =>
            {
                ProviderCalls++;
                return Candidate;
            });
            _child.OnCreate = () =>
            {
                var batch = _nextBatch;
                _nextBatch++;
                foreach (var property in _growth[batch])
                {
                    Source.SetValue(property, GrowthValue);
                }

                Source.ClearValue(_childProperty);
            };
        }

        /// <summary>Gets the source being copied.</summary>
        internal Probe Source { get; } = new();

        /// <summary>Gets the captured integer identity with its real validation callback.</summary>
        internal DependencyProperty Middle { get; }

        /// <summary>Gets the actual deferred object identity.</summary>
        internal DependencyProperty Deferred { get; }

        /// <summary>Gets the number of original provider evaluations.</summary>
        internal int ProviderCalls { get; private set; }

        /// <summary>Gets or sets the per-scenario validator behavior after initial setup.</summary>
        internal Func<int, bool>? ValidateCandidate { get; set; }

        /// <summary>Restores the earlier entry so a retry reaches the same captured validator.</summary>
        internal void RestoreChild() => Source.SetValue(_childProperty, _child);
    }

    /// <summary>Runs a child callback during creation of its current-value copy.</summary>
    private sealed class Probe : Freezable
    {
        /// <summary>Gets or sets the child-copy callback.</summary>
        internal Action? OnCreate { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore()
        {
            OnCreate?.Invoke();
            return new Probe();
        }
    }
}
