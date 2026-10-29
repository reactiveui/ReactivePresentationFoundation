// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks source-grounded WPF deferred validation at a shifted copy cursor; native runtime execution is unverified.</summary>
public sealed class FreezableFrozenCurrentBindingParityDeferredCursor
{
    /// <summary>The raw object property's local value.</summary>
    private const string RawValue = "raw";

    /// <summary>The deferred string accepted by its own object property.</summary>
    private const string DeferredValue = "deferred";

    /// <summary>The entries appended to replace the captured backing array.</summary>
    private const string GrowthValue = "growth";

    /// <summary>The integer accepted by both the captured and actual properties.</summary>
    private const int CompatibleValue = 19;

    /// <summary>The original value of the integer property retained by the captured array.</summary>
    private const int MiddleValue = 7;

    /// <summary>The number of copy attempts made before reading the deferred value directly.</summary>
    private const int RepeatedCopyCount = 2;

    /// <summary>The provider calls after two rejected copies and a successful direct read.</summary>
    private const int ProviderCallsAfterRetryAndRead = 3;

    /// <summary>The extension and provider calls after a rejected copy followed by a direct read.</summary>
    private const int CallsAfterCopyAndDirectRead = 2;

    /// <summary>The calls needed to evaluate the original provider and its reentrant successor.</summary>
    private const int ReentrantResolutionCalls = 2;

    /// <summary>A deferred value must satisfy the captured property before its actual source slot is cached.</summary>
    /// <param name="frozen">Whether to create a frozen current-value copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShiftedDeferredValueRejectsCapturedTypeWithoutCaching(bool frozen)
    {
        var scenario = new Scenario(DeferredValue);
        var request = scenario.Source.CaptureDeferredCurrentValue(Properties.Deferred).Value;

        var first = CaptureFailure(() => Copy(scenario.Source, frozen));

        await Assert.That(first).IsTypeOf<InvalidOperationException>();
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
        await Assert.That(scenario.Source.CaptureDeferredCurrentValue(Properties.Deferred).Value).IsSameReferenceAs(request);
        await Assert.That(ReadRawLocalValue(scenario.Source, Properties.Deferred)).IsEqualTo(RawValue);

        // Restore the child so another copy reaches the same captured integer property.
        // The callback adds a fresh batch, replacing the backing array again before removal.
        scenario.RestoreChild();
        var second = CaptureFailure(() => Copy(scenario.Source, frozen));

        await Assert.That(second).IsTypeOf<InvalidOperationException>();
        await Assert.That(scenario.ProviderCalls).IsEqualTo(RepeatedCopyCount);
        await Assert.That(scenario.ChildCopies).IsEqualTo(RepeatedCopyCount);
        await Assert.That(scenario.Source.CaptureDeferredCurrentValue(Properties.Deferred).Value).IsSameReferenceAs(request);
        await Assert.That(scenario.Source.GetValue(Properties.Middle)).IsEqualTo(MiddleValue);
        await Assert.That(scenario.Source.IsFrozen).IsFalse();

        // Reading under the source's object identity accepts and caches the retained provider.
        await Assert.That(scenario.Source.GetValue(Properties.Deferred)).IsEqualTo(DeferredValue);
        await Assert.That(scenario.Source.GetValue(Properties.Deferred)).IsEqualTo(DeferredValue);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(ProviderCallsAfterRetryAndRead);
        await Assert.That(scenario.Source.ReadLocalValue(Properties.Deferred)).IsEqualTo(DeferredValue);
        await Assert.That(ReadRawLocalValue(scenario.Source, Properties.Deferred)).IsEqualTo(RawValue);
    }

    /// <summary>A compatible shifted projection is assigned to the captured property.</summary>
    /// <param name="frozen">Whether to create a frozen current-value copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShiftedCompatibleDeferredValueProjectsToCapturedProperty(bool frozen)
    {
        var scenario = new Scenario(CompatibleValue);

        var copy = Copy(scenario.Source, frozen);

        await Assert.That(copy.GetValue(Properties.Middle)).IsEqualTo(CompatibleValue);
        await Assert.That(copy.GetValue(Properties.Deferred)).IsEqualTo(GrowthValue);
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(copy.GetValue(Properties.Child)).IsTypeOf<Probe>();
        await Assert.That(scenario.ChildCopies).IsEqualTo(1);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
    }

    /// <summary>An ordinary current copy validates the deferred string against its own object property.</summary>
    /// <param name="frozen">Whether to create a frozen current-value copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnshiftedDeferredValueUsesOwnPropertyType(bool frozen)
    {
        var scenario = new Scenario(DeferredValue, shift: false);

        var copy = Copy(scenario.Source, frozen);

        await Assert.That(copy.GetValue(Properties.Middle)).IsEqualTo(MiddleValue);
        await Assert.That(copy.GetValue(Properties.Deferred)).IsEqualTo(DeferredValue);
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
        await Assert.That(scenario.Source.GetValue(Properties.Deferred)).IsEqualTo(DeferredValue);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
        await Assert.That(scenario.Source.ReadLocalValue(Properties.Deferred)).IsEqualTo(DeferredValue);
        await Assert.That(ReadRawLocalValue(scenario.Source, Properties.Deferred)).IsEqualTo(RawValue);
        await Assert.That(scenario.Source.IsFrozen).IsFalse();
    }

    /// <summary>A shifted copy still dispatches to the extension hook before evaluating its provider.</summary>
    /// <param name="frozen">Whether to create a frozen current-value copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShiftedDeferredValueHonorsOverrideWithoutEvaluatingProvider(bool frozen)
    {
        var scenario = new Scenario(DeferredValue);
        var request = scenario.Source.CaptureDeferredCurrentValue(Properties.Deferred).Value;
        var overrideCalls = 0;
        scenario.Source.OnRead = property =>
        {
            if (property == Properties.Deferred)
            {
                overrideCalls++;
                return CompatibleValue;
            }

            return scenario.Source.ReadBase(property);
        };

        var copy = Copy(scenario.Source, frozen);

        await Assert.That(copy.GetValue(Properties.Middle)).IsEqualTo(CompatibleValue);
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(overrideCalls).IsEqualTo(1);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(0);
        await Assert.That(scenario.Source.CaptureDeferredCurrentValue(Properties.Deferred).Value).IsSameReferenceAs(request);
    }

    /// <summary>Delegating an extension read to base retains shifted validation and the rejected request.</summary>
    /// <param name="frozen">Whether to create a frozen current-value copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShiftedDelegatingOverrideRejectsCapturedTypeAndRetainsProvider(bool frozen)
    {
        var scenario = new Scenario(DeferredValue);
        var request = scenario.Source.CaptureDeferredCurrentValue(Properties.Deferred).Value;
        var overrideCalls = 0;
        scenario.Source.OnRead = property =>
        {
            if (property == Properties.Deferred)
            {
                overrideCalls++;
            }

            return scenario.Source.ReadBase(property);
        };

        var failure = CaptureFailure(() => Copy(scenario.Source, frozen));

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(overrideCalls).IsEqualTo(1);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
        await Assert.That(scenario.Source.CaptureDeferredCurrentValue(Properties.Deferred).Value).IsSameReferenceAs(request);
        await Assert.That(scenario.Source.GetValue(Properties.Deferred)).IsEqualTo(DeferredValue);
        await Assert.That(overrideCalls).IsEqualTo(CallsAfterCopyAndDirectRead);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(CallsAfterCopyAndDirectRead);
    }

    /// <summary>A nested public read of the same property uses its ordinary object type.</summary>
    /// <param name="frozen">Whether to create a frozen current-value copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShiftedOverrideNestedPublicReadMasksCapturedValidation(bool frozen)
    {
        var scenario = new Scenario(DeferredValue);
        object? nestedValue = null;
        var readingNested = false;
        var overrideCalls = 0;
        scenario.Source.OnRead = property =>
        {
            if (property != Properties.Deferred || readingNested)
            {
                return scenario.Source.ReadBase(property);
            }

            overrideCalls++;
            readingNested = true;
            try
            {
                nestedValue = scenario.Source.GetValue(property);
            }
            finally
            {
                readingNested = false;
            }

            return CompatibleValue;
        };

        var copy = Copy(scenario.Source, frozen);

        await Assert.That(copy.GetValue(Properties.Middle)).IsEqualTo(CompatibleValue);
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(nestedValue).IsEqualTo(DeferredValue);
        await Assert.That(overrideCalls).IsEqualTo(1);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
        scenario.Source.OnRead = null;
        await Assert.That(scenario.Source.GetValue(Properties.Deferred)).IsEqualTo(DeferredValue);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
    }

    /// <summary>A throwing extension read cannot leave captured validation attached to a later public read.</summary>
    /// <param name="frozen">Whether to create a frozen current-value copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShiftedThrowingOverrideRestoresOrdinaryReadContext(bool frozen)
    {
        var scenario = new Scenario(DeferredValue);
        var expected = new InvalidOperationException("extension read failed");
        scenario.Source.OnRead = property => property == Properties.Deferred
            ? throw expected
            : scenario.Source.ReadBase(property);

        var failure = CaptureFailure(() => Copy(scenario.Source, frozen));

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(0);
        scenario.Source.OnRead = null;
        await Assert.That(scenario.Source.GetValue(Properties.Deferred)).IsEqualTo(DeferredValue);
        await Assert.That(scenario.Source.GetValue(Properties.Deferred)).IsEqualTo(DeferredValue);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(1);
        await Assert.That(scenario.Source.ReadLocalValue(Properties.Deferred)).IsEqualTo(DeferredValue);
        await Assert.That(ReadRawLocalValue(scenario.Source, Properties.Deferred)).IsEqualTo(RawValue);
    }

    /// <summary>A provider replacing itself still resolves its compatible successor through the extension hook.</summary>
    /// <param name="frozen">Whether to create a frozen current-value copy.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShiftedDelegatingOverrideResolvesReentrantProviderSuccessor(bool frozen)
    {
        var scenario = new Scenario(DeferredValue);
        var providerCalls = 0;
        var overrideCalls = 0;
        scenario.Source.InstallDeferredCurrentValueRequest(Properties.Deferred, () =>
        {
            providerCalls++;
            scenario.Source.InstallDeferredCurrentValueRequest(Properties.Deferred, () =>
            {
                providerCalls++;
                return CompatibleValue;
            });
            return DeferredValue;
        });
        scenario.Source.OnRead = property =>
        {
            if (property == Properties.Deferred)
            {
                overrideCalls++;
            }

            return scenario.Source.ReadBase(property);
        };

        var copy = Copy(scenario.Source, frozen);

        await Assert.That(copy.GetValue(Properties.Middle)).IsEqualTo(CompatibleValue);
        await Assert.That(copy.IsFrozen).IsEqualTo(frozen);
        await Assert.That(providerCalls).IsEqualTo(ReentrantResolutionCalls);
        await Assert.That(overrideCalls).IsEqualTo(ReentrantResolutionCalls);
        await Assert.That(scenario.ProviderCalls).IsEqualTo(0);
        scenario.Source.OnRead = null;
        await Assert.That(scenario.Source.GetValue(Properties.Deferred)).IsEqualTo(CompatibleValue);
        await Assert.That(providerCalls).IsEqualTo(ReentrantResolutionCalls);
        await Assert.That(scenario.Source.ReadLocalValue(Properties.Deferred)).IsEqualTo(CompatibleValue);
        await Assert.That(ReadRawLocalValue(scenario.Source, Properties.Deferred)).IsEqualTo(RawValue);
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

    /// <summary>Captures an operation's exact failure without asserting in its callback.</summary>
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

    /// <summary>Registers integer and object slots before the later storage-growth entries.</summary>
    private static class Properties
    {
        /// <summary>The child copied before the integer entry.</summary>
        internal static readonly DependencyProperty Child = DependencyProperty.RegisterAttached(nameof(Child), typeof(object), typeof(Properties));

        /// <summary>The property retained by the old array at numeric index one.</summary>
        internal static readonly DependencyProperty Middle = DependencyProperty.RegisterAttached(nameof(Middle), typeof(int), typeof(Properties), new(0));

        /// <summary>The provider shifted onto numeric index one in the replacement array.</summary>
        internal static readonly DependencyProperty Deferred = DependencyProperty.RegisterAttached(nameof(Deferred), typeof(object), typeof(Properties));

        /// <summary>Two batches ensure each attempted copy replaces its captured backing array.</summary>
        internal static readonly DependencyProperty[][] Growth = CreateGrowth();

        /// <summary>Registers two consecutive batches of later object properties.</summary>
        /// <returns>The registered growth properties.</returns>
        private static DependencyProperty[][] CreateGrowth()
        {
            var batches = new DependencyProperty[2][];
            for (var batch = 0; batch < batches.Length; batch++)
            {
                batches[batch] = new DependencyProperty[64];
                for (var index = 0; index < batches[batch].Length; index++)
                {
                    batches[batch][index] = DependencyProperty.RegisterAttached($"Growth{batch}_{index}", typeof(object), typeof(Properties));
                }
            }

            return batches;
        }
    }

    /// <summary>Owns a repeatable mutation from a child copy callback.</summary>
    private sealed class Scenario
    {
        /// <summary>The source child whose copy triggers the mutation.</summary>
        private readonly Probe _child = new();

        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        /// <param name="projection">The deferred value.</param>
        /// <param name="shift">Whether child copying shifts the deferred entry onto the integer cursor.</param>
        internal Scenario(object projection, bool shift = true)
        {
            Source.SetValue(Properties.Child, _child);
            Source.SetValue(Properties.Middle, MiddleValue);
            Source.SetValue(Properties.Deferred, RawValue);
            Source.InstallDeferredCurrentValueRequest(Properties.Deferred, () =>
            {
                ProviderCalls++;
                return projection;
            });
            _child.OnCreate = () =>
            {
                var batch = ChildCopies++;
                if (!shift)
                {
                    return;
                }

                foreach (var property in Properties.Growth[batch])
                {
                    Source.SetValue(property, GrowthValue);
                }

                Source.ClearValue(Properties.Child);
            };
        }

        /// <summary>Gets the source whose numeric entries are copied.</summary>
        internal Probe Source { get; } = new();

        /// <summary>Gets the number of provider evaluations.</summary>
        internal int ProviderCalls { get; private set; }

        /// <summary>Gets the number of child copy callbacks.</summary>
        internal int ChildCopies { get; private set; }

        /// <summary>Restores the initial source entry before repeating the copy.</summary>
        internal void RestoreChild() => Source.SetValue(Properties.Child, _child);
    }

    /// <summary>Invokes a source callback while creating a fresh child copy.</summary>
    private sealed class Probe : Freezable
    {
        /// <summary>Gets or sets the callback.</summary>
        internal Action? OnCreate { get; set; }

        /// <summary>Gets or sets the optional effective-value extension callback.</summary>
        internal Func<DependencyProperty, object>? OnRead { get; set; }

        /// <summary>Reads through the inherited extension implementation.</summary>
        /// <param name="property">The property to read.</param>
        /// <returns>The inherited effective value.</returns>
        internal object ReadBase(DependencyProperty property) => base.GetValueCore(property);

        /// <inheritdoc/>
        protected override object GetValueCore(DependencyProperty dp) => OnRead is { } read ? read(dp) : base.GetValueCore(dp);

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore()
        {
            OnCreate?.Invoke();
            return new Probe();
        }
    }
}
