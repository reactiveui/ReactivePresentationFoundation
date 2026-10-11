// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Provides real mutation/getter/factory/public-scope callbacks for the proposed helper checks.</summary>
public sealed partial class DerivedReadOnlyBooleanTests
{
    /// <summary>Initializes a real Boolean raw/effective key and then resets only diagnostic counters.</summary>
    /// <param name="value">The starting Boolean source and flag.</param>
    /// <returns>The initialized owner.</returns>
    private static Owner WarmOwner(bool value)
    {
        var owner = new Owner { Source = value };
        owner.WriteFlag(value);
        owner.Reset();
        return owner;
    }

    /// <summary>Captures the exact original exception from a real operation.</summary>
    /// <param name="action">The requested operation.</param>
    /// <returns>The thrown exception, or null.</returns>
    private static Exception? Capture(Action action)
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

    /// <summary>Asserts independently observable values, callback order and original error identity.</summary>
    /// <param name="condition">Whether the outcome is correct.</param>
    /// <param name="message">The violated contract.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Retains no owner in metadata and exercises actual optional RPF callbacks.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Authorizes the actual Boolean target used by ordinary and derived writes.</summary>
        internal static readonly DependencyPropertyKey FlagKey = DependencyProperty.RegisterReadOnly(
            "DerivedReadOnlyFlag",
            typeof(bool),
            typeof(Owner),
            new(false, null, static (owner, value) => ((Owner)owner).Coerce(value)));

        /// <summary>Identifies the target without exposing authorization to ordinary setters.</summary>
        internal static readonly DependencyProperty FlagProperty = FlagKey.DependencyProperty;

        /// <summary>Supplies a real requested-value validator that permits only false.</summary>
        internal static readonly DependencyPropertyKey ValidatedKey = DependencyProperty.RegisterReadOnly(
            "DerivedReadOnlyValidated",
            typeof(bool),
            typeof(Owner),
            new(false),
            static value => value is false);

        /// <summary>Gets or sets the current source read by the trusted static factory.</summary>
        internal bool Source { get; set; }

        /// <summary>Gets the actual effective flag without arming another application getter.</summary>
        internal bool Flag => (bool)base.GetValueCore(FlagProperty)!;

        /// <summary>Gets or sets whether the next relevant prephase hook should reenter.</summary>
        internal bool ArmGuard { get; set; }

        /// <summary>Gets or sets whether reentry occurs in the getter rather than verification.</summary>
        internal bool GetterGuard { get; set; }

        /// <summary>Gets or sets whether the optional getter deliberately reports the opposite value.</summary>
        internal bool ReportOpposite { get; set; }

        /// <summary>Gets or sets the one-shot factory callback for failure or accepted-write tests.</summary>
        internal Func<Owner, bool>? FactoryAction { get; set; }

        /// <summary>Gets or sets the one-shot effective coercion callback.</summary>
        internal Func<object?, object?>? CoerceAction { get; set; }

        /// <summary>Gets or sets the one-shot public Begin callback.</summary>
        internal Action? BeginAction { get; set; }

        /// <summary>Gets or sets a later public End failure.</summary>
        internal Exception? EndFailure { get; set; }

        /// <summary>Gets the number of actual virtual verification calls.</summary>
        internal int Verifications { get; private set; }

        /// <summary>Gets the number of actual target getter calls.</summary>
        internal int Getters { get; private set; }

        /// <summary>Gets the number of entered one-shot guards.</summary>
        internal int Guards { get; private set; }

        /// <summary>Gets the number of invoked factories.</summary>
        internal int Factories { get; private set; }

        /// <summary>Gets the number of entered public Begin calls.</summary>
        internal int Begins { get; private set; }

        /// <summary>Gets the number of actual public End calls.</summary>
        internal int Ends { get; private set; }

        /// <summary>Gets the ordered independent callback observations.</summary>
        internal List<string> Trace { get; } = [];

        /// <summary>Uses the real public keyed setter for a nested accepted write.</summary>
        /// <param name="value">The accepted nested value.</param>
        internal void WriteFlag(bool value) => SetValue(FlagKey, value);

        /// <summary>Uses a capture-free factory without retaining it in the tested helper.</summary>
        internal void WriteDerived() => SetDerivedReadOnlyBoolean(FlagKey, static owner => ((Owner)owner).Compute());

        /// <summary>Clears only independent counters after warmup or observer installation.</summary>
        internal void Reset()
        {
            Verifications = 0;
            Getters = 0;
            Guards = 0;
            Factories = 0;
            Begins = 0;
            Ends = 0;
            Trace.Clear();
        }

        /// <inheritdoc/>
        protected override void VerifyMutationAccess()
        {
            base.VerifyMutationAccess();
            Verifications++;
            if (!ArmGuard || GetterGuard)
            {
                return;
            }

            Reenter();
        }

        /// <inheritdoc/>
#nullable disable annotations
        protected override object GetValueCore(DependencyProperty dp)
#nullable restore annotations
        {
            if (!ReferenceEquals(dp, FlagProperty))
            {
                return base.GetValueCore(dp);
            }

            Getters++;
            if (ArmGuard && GetterGuard)
            {
                Reenter();
            }

            var value = (bool)base.GetValueCore(dp)!;
            return ReportOpposite ? !value : value;
        }

        /// <inheritdoc/>
        protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
        {
            Begins++;
            var callback = BeginAction;
            BeginAction = null;
            callback?.Invoke();
            return base.BeginPropertyChange(args);
        }

        /// <inheritdoc/>
        protected override void EndPropertyChange(DependencyPropertyChangedEventArgs args, object? state)
        {
            Ends++;
            base.EndPropertyChange(args, state);
            if (EndFailure is not { } failure)
            {
                return;
            }

            throw failure;
        }

        /// <summary>Completes one actual nested flag write before returning to the prephase caller.</summary>
        private void Reenter()
        {
            ArmGuard = false;
            Guards++;
            Source = false;
            WriteFlag(false);
            Trace.Add("guard-exit");
        }

        /// <summary>Computes once after prephase callbacks and forwards an optional one-shot test callback.</summary>
        /// <returns>The current requested Boolean.</returns>
        private bool Compute()
        {
            Factories++;
            Trace.Add("factory");
            var callback = FactoryAction;
            FactoryAction = null;
            return callback is null ? Source : callback(this);
        }

        /// <summary>Invokes only the current effective-value coercion callback.</summary>
        /// <param name="value">The normal prepared candidate.</param>
        /// <returns>The callback result or unchanged candidate.</returns>
        private object? Coerce(object? value)
        {
            var callback = CoerceAction;
            CoerceAction = null;
            return callback is null ? value : callback(value);
        }
    }

    /// <summary>Uses the real Freezable publication while a derived attempt owns its phase.</summary>
    private sealed class FreezingOwner : Freezable
    {
        /// <summary>Authorizes the Boolean snapshot captured by freezing.</summary>
        internal static readonly DependencyPropertyKey FlagKey = DependencyProperty.RegisterReadOnly(
            "DerivedReadOnlyFrozenFlag",
            typeof(bool),
            typeof(FreezingOwner),
            new(false));

        /// <summary>Gets the number of actual derived factory calls.</summary>
        internal int Factories { get; private set; }

        /// <summary>Completes a genuine freeze before returning a mutable candidate.</summary>
        internal void DeriveAndFreeze() => SetDerivedReadOnlyBoolean(FlagKey, static owner =>
        {
            var current = (FreezingOwner)owner;
            current.Factories++;
            current.Freeze();
            return true;
        });

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new FreezingOwner();
    }

    /// <summary>Observes only actual Core deliveries.</summary>
    /// <typeparam name="T">The observed value.</typeparam>
    /// <param name="next">The independent delivery callback.</param>
    private sealed class Observer<T>(Action<T> next) : IObserver<T>
    {
        /// <inheritdoc/>
        public void OnCompleted()
        {
        }

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnNext(T value) => next(value);
    }
}
