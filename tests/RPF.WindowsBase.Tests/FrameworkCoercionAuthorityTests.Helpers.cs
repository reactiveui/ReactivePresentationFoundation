// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Supplies actual public guards, callbacks, bindings and accepted storage observations.</summary>
public sealed partial class FrameworkCoercionAuthorityTests
{
    /// <summary>The untouched raw metadata input.</summary>
    private const int Initial = 10;

    /// <summary>The later independently accepted raw source.</summary>
    private const int Replacement = 20;

    /// <summary>Identifies the real application callback boundary under test.</summary>
    public enum CallbackStage
    {
        /// <summary>The raw style source resolver.</summary>
        Resolve,

        /// <summary>The optional effective getter.</summary>
        Getter,

        /// <summary>The effective value evaluator.</summary>
        Evaluate,

        /// <summary>The metadata coercion callback.</summary>
        Coerce,

        /// <summary>The publication begin callback.</summary>
        Begin,

        /// <summary>The metadata changed callback.</summary>
        Changed,

        /// <summary>The publication end callback.</summary>
        End,
    }

    /// <summary>Captures the original failure without substituting an assertion or wrapping exception.</summary>
    /// <param name="action">The synchronous real operation.</param>
    /// <returns>The original exception, or null.</returns>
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

    /// <summary>Invokes real typed storage delivery without reading or replacing accepted values itself.</summary>
    /// <param name="changed">The observer action.</param>
    private sealed class ChangeObserver(Action changed) : IObserver<RPF.Core.ReactivePropertyChange<object?>>
    {
        /// <inheritdoc/>
        public void OnCompleted()
        {
        }

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnNext(RPF.Core.ReactivePropertyChange<object?> value) => changed();
    }

    /// <summary>Exercises real ordinary value publication with an application mutation policy.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Identifies the coerced and bound property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "FrameworkAuthorityValue",
            typeof(int),
            typeof(Owner),
            new(
                Initial,
                static (owner, args) => ((Owner)owner).NotifyMetadata(args),
                static (owner, value) => ((Owner)owner).Coerce(value)));

        /// <summary>Identifies an independent property used by callback adversaries.</summary>
        internal static readonly DependencyProperty OtherProperty = DependencyProperty.Register(
            "FrameworkAuthorityOther",
            typeof(int),
            typeof(Owner),
            new(0));

        /// <summary>Authorizes only the real keyed setter, never framework recoercion.</summary>
        internal static readonly DependencyPropertyKey ReadOnlyKey = DependencyProperty.RegisterReadOnly(
            "FrameworkAuthorityReadOnly",
            typeof(int),
            typeof(Owner),
            new(Initial));

        /// <summary>Gets or sets whether ordinary public mutations must be rejected.</summary>
        internal bool RejectPublicWrites { get; set; }

        /// <summary>Gets or sets whether coercion adds a distinct constraint.</summary>
        internal bool Transform { get; set; }

        /// <summary>Gets or sets whether metadata returns UnsetValue.</summary>
        internal bool ReturnUnset { get; set; }

        /// <summary>Gets or sets the next observed callback stage.</summary>
        internal CallbackStage? Stage { get; set; }

        /// <summary>Gets or sets a one-shot application action at that real stage.</summary>
        internal Action? Callback { get; set; }

        /// <summary>Gets actual virtual mutation guard entries.</summary>
        internal int GuardCalls { get; private set; }

        /// <summary>Gets actual optional getter entries.</summary>
        internal int GetterCalls { get; private set; }

        /// <summary>Gets actual optional effective evaluation entries.</summary>
        internal int EvaluationCalls { get; private set; }

        /// <summary>Gets actual callback entries after one-shot arming.</summary>
        internal int CallbackCalls { get; private set; }

        /// <summary>Gets independently accepted effective values at Core's actual boundary.</summary>
        internal List<object?> Accepted { get; } = [];

        /// <summary>Gets effective metadata notifications.</summary>
        internal List<(object? Old, object? New)> Changes { get; } = [];

        /// <summary>Gets metadata history independently of virtual notification continuation.</summary>
        internal List<(object? Old, object? New)> MetadataChanges { get; } = [];

        /// <summary>Gets genuine effective state without the deliberately observed getter override.</summary>
        internal int Value => (int)base.GetValueCore(ValueProperty)!;

        /// <summary>Attempts ordinary writes and initialization while retaining every original rejection.</summary>
        /// <returns>The errors in public mutation, recoercion and ordinary observer initialization order.</returns>
        internal Exception?[] TryPublicAdversaries() =>
        [
            Capture(() => SetValue(ValueProperty, Replacement)),
            Capture(() => CoerceValue(ValueProperty)),
            Capture(() => ObserveChanges(OtherProperty)),
        ];

        /// <inheritdoc/>
        internal override void OnPropertyStorageAccepted(object storage, object? previous, object? current)
        {
            if (!ReferenceEquals(storage, ValueProperty.Storage))
            {
                return;
            }

            Accepted.Add(current);
        }

        /// <inheritdoc/>
        protected override void VerifyMutationAccess()
        {
            base.VerifyMutationAccess();
            GuardCalls++;
            if (!RejectPublicWrites)
            {
                return;
            }

            throw new InvalidOperationException("Application mutation policy rejected the write.");
        }

        /// <inheritdoc/>
        protected override object? GetValueCore(DependencyProperty dp)
        {
            GetterCalls++;
            var value = base.GetValueCore(dp);
            Run(CallbackStage.Getter);
            return value;
        }

        /// <inheritdoc/>
        protected override bool TryGetDefaultStyleValue(DependencyProperty dependencyProperty, out object? value)
        {
            Run(CallbackStage.Resolve);
            value = null;
            return false;
        }

        /// <inheritdoc/>
        protected override object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue)
        {
            EvaluationCalls++;
            Run(CallbackStage.Evaluate);
            return baseValue;
        }

        /// <inheritdoc/>
        protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
        {
            Run(CallbackStage.Begin);
            return base.BeginPropertyChange(args);
        }

        /// <inheritdoc/>
        protected override void EndPropertyChange(DependencyPropertyChangedEventArgs args, object? state)
        {
            base.EndPropertyChange(args, state);
            Run(CallbackStage.End);
        }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            Changes.Add((e.OldValue, e.NewValue));
            base.OnPropertyChanged(e);
        }

        /// <summary>Retains accepted metadata history before invoking the armed application callback.</summary>
        /// <param name="args">The accepted effective transition.</param>
        private void NotifyMetadata(DependencyPropertyChangedEventArgs args)
        {
            MetadataChanges.Add((args.OldValue, args.NewValue));
            Run(CallbackStage.Changed);
        }

        /// <summary>Runs one armed stage once, allowing actual nested source acceptance.</summary>
        /// <param name="stage">The current real callback boundary.</param>
        private void Run(CallbackStage stage)
        {
            if (Stage != stage || Callback is not { } callback)
            {
                return;
            }

            Callback = null;
            CallbackCalls++;
            callback();
        }

        /// <summary>Applies the one-shot application callback before computing the actual constraint.</summary>
        /// <param name="value">The admitted preserved raw input.</param>
        /// <returns>The application coercion result.</returns>
        private object Coerce(object value)
        {
            Run(CallbackStage.Coerce);
            if (ReturnUnset)
            {
                return DependencyProperty.UnsetValue;
            }

            return Transform ? (int)value + 1 : value;
        }
    }

    /// <summary>Exercises AddOwner without deriving from the property's original owner.</summary>
    private sealed class AddedOwner : DependencyObject
    {
        /// <summary>Registers the same exact identity with independent owner metadata.</summary>
        internal static readonly DependencyProperty ValueProperty = Owner.ValueProperty.AddOwner(
            typeof(AddedOwner),
            new(Initial, null, static (_, value) => (int)value + 1));

        /// <inheritdoc/>
        protected override void VerifyMutationAccess() => throw new InvalidOperationException("Application writes are rejected.");
    }

    /// <summary>Exercises intrinsic frozen rejection independently of an optional verifier omitting its base.</summary>
    private sealed class FrozenOwner : Freezable
    {
        /// <summary>Identifies the actual frozen snapshot value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "FrameworkAuthorityFrozen",
            typeof(int),
            typeof(FrozenOwner),
            new(Initial, null, static (owner, value) => ((FrozenOwner)owner).Coerce(value)));

        /// <summary>Gets or sets whether the next coercer performs real immutable publication.</summary>
        internal bool FreezeDuringCoercion { get; set; }

        /// <summary>Gets or sets whether metadata transforms its preserved input.</summary>
        internal bool Transform { get; set; }

        /// <summary>Gets actual callback entries.</summary>
        internal int CoercerCalls { get; private set; }

        /// <inheritdoc/>
        protected override void VerifyMutationAccess()
        {
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new FrozenOwner();

        /// <summary>Publishes a real freeze before returning a distinguishable obsolete value.</summary>
        /// <param name="value">The preserved raw input.</param>
        /// <returns>The constrained input.</returns>
        private object Coerce(object value)
        {
            CoercerCalls++;
            if (FreezeDuringCoercion)
            {
                FreezeDuringCoercion = false;
                Freeze();
            }

            return Transform ? (int)value + 1 : value;
        }
    }

    /// <summary>Publishes actual binding source notifications.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the actual source value.</summary>
        public int Value
        {
            get => field;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = Initial;
    }
}
