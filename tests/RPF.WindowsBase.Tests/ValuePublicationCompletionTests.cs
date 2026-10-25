// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using RPF.Core;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks acceptance certificates, sealing and sticky authority across completion.</summary>
public sealed partial class ValuePublicationAuthorityTests
{
    /// <summary>Equal or away-and-back writes inside a coercer do not cancel the admitted outer result.</summary>
    /// <param name="changeAwayFirst">Whether a distinct intermediate value is accepted.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AcceptedEqualSourceDoesNotCancelAdmittedOuterCoercion(bool changeAwayFirst)
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 1);
        owner.Coercing = _ =>
        {
            if (changeAwayFirst)
            {
                owner.SetValue(Owner.ValueProperty, NestedValue);
            }

            owner.SetValue(Owner.ValueProperty, 1);
            return StaleValue;
        };
        owner.CoerceValue(Owner.ValueProperty);
        await Assert.That(owner.ReadLocalValue(Owner.ValueProperty)).IsEqualTo(1);
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(StaleValue);
    }

    /// <summary>A caught nested observer failure leaves the outer coercer admitted and each actual write remains accepted.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task CaughtCommittedObserverFailureDoesNotCancelOuterCoercion()
    {
        var owner = new Owner();
        owner.SetValue(Owner.ValueProperty, 1);
        var expected = new InvalidOperationException("Observer failed after its actual store write.");
        var errors = new List<Exception>();
        using var subscription = owner.ObserveChanges(Owner.ValueProperty).Subscribe(new ThrowingObserver(expected));
        owner.Coercing = _ =>
        {
            errors.Add(Capture(() => owner.SetValue(Owner.ValueProperty, NestedValue)) ?? throw new InvalidOperationException("The actual observer did not fail."));
            return StaleValue;
        };
        var outerFailure = Capture(() => owner.CoerceValue(Owner.ValueProperty));
        await Assert.That(errors.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(errors[0], expected)).IsTrue();
        await Assert.That(ReferenceEquals(outerFailure, expected)).IsTrue();
        await Assert.That(owner.ReadLocalValue(Owner.ValueProperty)).IsEqualTo(1);
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(StaleValue);
    }

    /// <summary>An admitted coercion updates the frozen snapshot while observation initialization retains its captured snapshot.</summary>
    /// <param name="initialize">Whether observation initializes storage instead of admitting an explicit coercion.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FreezeDistinguishesAdmittedCoercionFromObservation(bool initialize)
    {
        var owner = new FreezingOwner();
        if (!initialize)
        {
            owner.SetValue(FreezingOwner.ValueProperty, 1);
        }

        owner.Callback = owner.Freeze;
        if (initialize)
        {
            _ = owner.ObserveChanges(FreezingOwner.ValueProperty);
        }
        else
        {
            owner.CoerceValue(FreezingOwner.ValueProperty);
        }

        await Assert.That(owner.IsFrozen).IsTrue();
        await Assert.That(owner.IsSealed).IsTrue();
        await Assert.That(owner.GetValue(FreezingOwner.ValueProperty)).IsEqualTo(initialize ? 0 : StaleValue);
    }

    /// <summary>Provides a genuine freeze publication from an actual coercion callback.</summary>
    private sealed class FreezingOwner : Freezable
    {
        /// <summary>Identifies the actual coerced value captured by freezing.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "FreezingAuthorityValue",
            typeof(int),
            typeof(FreezingOwner),
            new(0, null, static (owner, value) => ((FreezingOwner)owner).Coerce(value)));

        /// <summary>Gets or sets the one-shot freeze callback.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new FreezingOwner();

        /// <summary>Freezes once and returns a distinct candidate to distinguish admission from observation.</summary>
        /// <param name="value">The incoming candidate.</param>
        /// <returns>The distinct result after freezing, or the original input without a callback.</returns>
        private object? Coerce(object? value)
        {
            var callback = Callback;
            Callback = null;
            if (callback is null)
            {
                return value;
            }

            callback();
            return StaleValue;
        }
    }

    /// <summary>Throws only during real Core change delivery after the write was accepted.</summary>
    /// <param name="failure">The exact first error to preserve.</param>
    private sealed class ThrowingObserver(Exception failure) : IObserver<ReactivePropertyChange<object?>>
    {
        /// <inheritdoc/>
        public void OnCompleted()
        {
        }

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnNext(ReactivePropertyChange<object?> value) => throw failure;
    }
}
