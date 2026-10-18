// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using RPF.Core;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises actual production storage through its constructor and internal owner seam.</summary>
[NotInParallel]
public sealed partial class AcceptedStorageHookTests
{
    /// <summary>Calls the existing production certificate overload without reflection wrapping exceptions.</summary>
    /// <typeparam name="T">The property value type.</typeparam>
    /// <param name="property">The actual key.</param>
    /// <param name="value">The proposed value.</param>
    /// <param name="committed">The actual write certificate.</param>
    private delegate void StoreWrite<T>(ReactiveProperty<T> property, T value, ref bool committed);

    /// <summary>Creates the real production store with its actual internal constructor.</summary>
    /// <param name="accepted">The trusted capture callback.</param>
    /// <returns>The real store instance.</returns>
    private static ReactivePropertyStore CreateStore(Action<object, object?, object?> accepted) =>
        (ReactivePropertyStore)typeof(ReactivePropertyStore).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [typeof(Action<object, object?, object?>)],
            null)!.Invoke([accepted]);

    /// <summary>Binds the actual certificate method on the actual store instance.</summary>
    /// <typeparam name="T">The property's value type.</typeparam>
    /// <param name="store">The real store.</param>
    /// <returns>The bound production method.</returns>
    private static StoreWrite<T> BindWrite<T>(ReactivePropertyStore store) =>
        typeof(ReactivePropertyStore).GetMethod("SetValue", BindingFlags.Instance | BindingFlags.NonPublic)!
            .MakeGenericMethod(typeof(T)).CreateDelegate<StoreWrite<T>>(store);

    /// <summary>Checks an independently observed result.</summary>
    /// <param name="condition">Whether the contract holds.</param>
    /// <param name="message">The violated requirement.</param>
    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    /// <summary>Captures the original exception without hiding successful completion.</summary>
    /// <param name="action">The actual operation.</param>
    /// <returns>The original exception or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Retains only accepted key/value snapshots.</summary>
    /// <param name="Storage">The accepted storage key.</param>
    /// <param name="Previous">The value replaced at acceptance.</param>
    /// <param name="Current">The accepted value.</param>
    private readonly record struct Acceptance(object Storage, object? Previous, object? Current);

    /// <summary>Provides an ordinary source to the actual production binding expression.</summary>
    public sealed class BindingSource : System.ComponentModel.INotifyPropertyChanged
    {
        /// <summary>Stores the current source value.</summary>
        private int _number = 5;

        /// <inheritdoc/>
        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the source number and publishes a real source notification.</summary>
        public int Number
        {
            get => _number;
            set
            {
                _number = value;
                PropertyChanged?.Invoke(this, new(nameof(Number)));
            }
        }
    }

    /// <summary>Receives real observable delivery without altering production observer implementation.</summary>
    /// <typeparam name="T">The delivered value type.</typeparam>
    /// <param name="next">The application callback.</param>
    private sealed class Observer<T>(Action<T> next) : IObserver<T>
    {
        /// <inheritdoc/>
        public void OnNext(T value) => next(value);

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnCompleted() { }
    }

    /// <summary>Provides one-shot ordinary application equality.</summary>
    private sealed class Payload
    {
        /// <summary>Gets or sets the next comparison action.</summary>
        internal Action? Comparing { get; set; }

        /// <summary>Gets or sets whether different payloads compare equal.</summary>
        internal bool Equal { get; set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            var callback = Comparing;
            Comparing = null;
            callback?.Invoke();
            return ReferenceEquals(this, obj) || (Equal && obj is Payload);
        }

        /// <inheritdoc/>
        public override int GetHashCode() => 0;
    }

    /// <summary>Consumes the real owner seam and exposes real preparation callbacks.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Identifies the integer property used for publication routes.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "AcceptedStorageValue",
            typeof(int),
            typeof(Owner),
            new(0, static (owner, _) => ((Owner)owner).Changed(), static (owner, value) => ((Owner)owner).Coerce(value)),
            static value => value is int integer && integer >= 0);

        /// <summary>Identifies a separate property with the same default.</summary>
        internal static readonly DependencyProperty OtherProperty = DependencyProperty.Register("AcceptedStorageOther", typeof(int), typeof(Owner), new(0));

        /// <summary>Identifies a property whose payload can execute equality callbacks.</summary>
        internal static readonly DependencyProperty PayloadProperty = DependencyProperty.Register("AcceptedStoragePayload", typeof(Payload), typeof(Owner));

        /// <summary>Initializes a real owner, optionally writing during its constructor body.</summary>
        /// <param name="writeInConstructor">Whether to exercise construction-time storage creation.</param>
        internal Owner(bool writeInConstructor = false)
        {
            if (writeInConstructor)
            {
                SetValue(ValueProperty, 7);
            }
        }

        /// <summary>Gets the actual owner-bound acceptance snapshots.</summary>
        internal List<Acceptance> Accepted { get; } = [];

        /// <summary>Gets or sets the next public Begin action.</summary>
        internal Action? Beginning { get; set; }

        /// <summary>Gets or sets the next coercer.</summary>
        internal Func<object?, object?>? Coercing { get; set; }

        /// <summary>Gets or sets the next metadata notification action.</summary>
        internal Action? Changing { get; set; }

        /// <summary>Gets or sets the next precommit hook action.</summary>
        internal Action? Entering { get; set; }

        /// <inheritdoc/>
        internal override void OnPropertyStorageAccepted(object storage, object? previous, object? current)
        {
            base.OnPropertyStorageAccepted(storage, previous, current);
            Accepted.Add(new(storage, previous, current));
        }

        /// <inheritdoc/>
        internal override object? PreparePropertyPublication(DependencyPropertyChangedEventArgs args) => this;

        /// <inheritdoc/>
        internal override void EnterPropertyCommit(DependencyPropertyChangedEventArgs args, object token)
        {
            var callback = Entering;
            Entering = null;
            callback?.Invoke();
        }

        /// <inheritdoc/>
        protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
        {
            var callback = Beginning;
            Beginning = null;
            callback?.Invoke();
            return base.BeginPropertyChange(args);
        }

        /// <summary>Runs a one-shot ordinary coercion callback.</summary>
        /// <param name="value">The proposed value.</param>
        /// <returns>The prepared value.</returns>
        private object? Coerce(object? value)
        {
            var callback = Coercing;
            Coercing = null;
            return callback is null ? value : callback(value);
        }

        /// <summary>Runs a one-shot ordinary metadata callback.</summary>
        private void Changed()
        {
            var callback = Changing;
            Changing = null;
            callback?.Invoke();
        }
    }
}
