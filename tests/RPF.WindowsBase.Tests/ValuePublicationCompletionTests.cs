// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using RPF.Core;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks acceptance certificates, sealing and sticky authority across completion.</summary>
public sealed partial class ValuePublicationAuthorityTests
{
    /// <summary>Equal or away-and-back writes still accept real sources and obsolete older candidates.</summary>
    /// <param name="changeAwayFirst">Whether a distinct intermediate value is accepted.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task AcceptedEqualSourcePermanentlySupersedesOlderCandidate(bool changeAwayFirst)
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
        Check(Equals(owner.ReadLocalValue(Owner.ValueProperty), 1) && Equals(owner.GetValue(Owner.ValueProperty), 1), "Returning to an earlier numeric value cannot restore an obsolete attempt.");
        return Task.CompletedTask;
    }

    /// <summary>A Core write remains accepted even when its observer throws before WB metadata delivery.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task CaughtCommittedObserverFailureStillSupersedesOuterRefresh()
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
        owner.CoerceValue(Owner.ValueProperty);
        Check(errors.Count == 1 && ReferenceEquals(errors[0], expected), "The caught failure must be the original post-write observer exception.");
        Check(
            Equals(owner.ReadLocalValue(Owner.ValueProperty), NestedValue) && Equals(owner.GetValue(Owner.ValueProperty), NestedValue),
            "A callback delivery failure must not revoke an actual accepted Core write.");
        return Task.CompletedTask;
    }

    /// <summary>A completed freeze wins over an older mutable coercion continuation.</summary>
    /// <param name="initialize">Whether storage initialization is still in progress.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task CompletedFreezePreventsMutableContinuation(bool initialize)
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

        Check(
            owner.IsFrozen && owner.IsSealed && Equals(owner.GetValue(FreezingOwner.ValueProperty), initialize ? 0 : 1),
            "Completed immutable publication must preserve its captured effective value.");
        return Task.CompletedTask;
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

        /// <summary>Freezes once and returns a candidate that must never overwrite the immutable snapshot.</summary>
        /// <param name="value">The incoming candidate.</param>
        /// <returns>An unmistakable obsolete value after the callback, or the original input.</returns>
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
