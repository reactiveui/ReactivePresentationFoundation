// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Supplies actual publication hooks and independent cleanup observations.</summary>
public sealed partial class PreparedPropertyPublicationTests
{
    /// <summary>Creates effective storage without leaving a local value that masks inherited requests.</summary>
    /// <returns>The reset owner with an initialized zero effective value.</returns>
    private static PublicationOwner WarmOwner()
    {
        var owner = new PublicationOwner();
        owner.SetValue(PublicationOwner.ValueProperty, 0);
        owner.ClearValue(PublicationOwner.ValueProperty);
        owner.Reset();
        return owner;
    }

    /// <summary>Captures the original exception raised by an actual publication.</summary>
    /// <param name="action">The real dependency-property operation.</param>
    /// <returns>The exception, or null if the operation completes.</returns>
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

    /// <summary>Checks actual callback, state and error outcomes.</summary>
    /// <param name="condition">Whether the observed requirement holds.</param>
    /// <param name="message">The violated contract.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Provides distinct boxes that compare equal for a declared value-type property.</summary>
    private readonly struct EqualValue : IEquatable<EqualValue>
    {
        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is EqualValue;

        /// <inheritdoc/>
        public bool Equals(EqualValue other) => true;

        /// <inheritdoc/>
        public override int GetHashCode() => 0;
    }

    /// <summary>Supplies actual publication hooks and independent cleanup observations.</summary>
    private sealed class PublicationOwner : DependencyObject
    {
        /// <summary>The actual property used for value, expression, inheritance and child publication.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("PreparedPublicationValue", typeof(object), typeof(PublicationOwner), new(0));

        /// <summary>The independently declared value-equality property.</summary>
        internal static readonly DependencyProperty EqualProperty = DependencyProperty.Register("PreparedEqualValue", typeof(EqualValue), typeof(PublicationOwner));

        /// <summary>The live internal cleanup tokens in preparation order.</summary>
        private readonly List<object> _tokens = [];

        /// <summary>The independently observed cleanup results.</summary>
        private readonly List<ReleaseRecord> _releases = [];

        /// <summary>The actual values in commit-entry order, independently of preparation order.</summary>
        private readonly List<object?> _enteredValues = [];

        /// <summary>The current actual inherited request revision.</summary>
        private ulong _inheritedRequest;

        /// <summary>The number of internal preparation calls.</summary>
        private int _prepareCount;

        /// <summary>The number of actual public Begin calls.</summary>
        private int _beginCount;

        /// <summary>The number of actual public End calls.</summary>
        private int _endCount;

        /// <summary>The number of completed effective notifications.</summary>
        private int _effectiveCount;

        /// <summary>Gets or sets the one-shot callback run inside public Begin.</summary>
        internal Action? BeginAction { get; set; }

        /// <summary>Gets or sets the public End failure.</summary>
        internal Exception? EndFailure { get; set; }

        /// <summary>Gets or sets the failure raised after actual prepared cleanup.</summary>
        internal Exception? ReleaseFailure { get; set; }

        /// <summary>Gets or sets whether preparation opts out of ownership tracking.</summary>
        internal bool UseNullToken { get; set; }

        /// <summary>Captures actual lifecycle state for synchronous owner-thread assertions.</summary>
        /// <returns>An independent observation snapshot.</returns>
        internal PublicationSnapshot Snapshot() => new(_tokens.Count, _prepareCount, _beginCount, _endCount, _effectiveCount, _releases.ToArray(), _enteredValues.ToArray());

        /// <summary>Forgets observations only after proving earlier cleanup completed.</summary>
        internal void Reset()
        {
            Check(_tokens.Count == 0, "Warm-up must not conceal an earlier prepared-scope leak.");
            _prepareCount = 0;
            _beginCount = 0;
            _endCount = 0;
            _effectiveCount = 0;
            _releases.Clear();
            _enteredValues.Clear();
        }

        /// <summary>Uses the real protected inherited-value API.</summary>
        /// <param name="value">The inherited request value.</param>
        internal void AssignInherited(object value) => SetInheritedValue(ValueProperty, value);

        /// <inheritdoc/>
        internal override (ulong ParentVersion, ulong RequestVersion, ulong SourceVersion) BeginInheritedValueUpdate(DependencyProperty property)
        {
            _inheritedRequest++;
            return (0, _inheritedRequest, 0);
        }

        /// <inheritdoc/>
        internal override (ulong ParentVersion, ulong RequestVersion, ulong SourceVersion) ReadInheritedValueContext(DependencyProperty property) => (0, _inheritedRequest, 0);

        /// <inheritdoc/>
        internal override object? PreparePropertyPublication(DependencyPropertyChangedEventArgs args)
        {
            _prepareCount++;
            if (UseNullToken)
            {
                return null;
            }

            var token = new object();
            _tokens.Add(token);
            return token;
        }

        /// <inheritdoc/>
        internal override void EnterPropertyCommit(DependencyPropertyChangedEventArgs args, object token)
        {
            Check(_tokens.Count != 0 && ReferenceEquals(_tokens[^1], token), "Only the current prepared token can enter its actual raw write.");
            _enteredValues.Add(args.NewValue);
        }

        /// <inheritdoc/>
        internal override void ReleasePropertyPublication(DependencyPropertyChangedEventArgs args, object token, bool committed)
        {
            Check(_tokens.Count != 0 && ReferenceEquals(_tokens[^1], token), "Each real token must be released once in nested LIFO order.");
            _tokens.RemoveAt(_tokens.Count - 1);
            _releases.Add(new(args.NewValue, committed));
            if (ReleaseFailure is not { } failure)
            {
                return;
            }

            throw failure;
        }

        /// <inheritdoc/>
        protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
        {
            var state = base.BeginPropertyChange(args);
            _beginCount++;
            var action = BeginAction;
            BeginAction = null;
            action?.Invoke();
            return state;
        }

        /// <inheritdoc/>
        protected override void EndPropertyChange(DependencyPropertyChangedEventArgs args, object? state)
        {
            _endCount++;
            base.EndPropertyChange(args, state);
            if (EndFailure is not { } failure)
            {
                return;
            }

            throw failure;
        }

        /// <inheritdoc/>
        protected override void OnEffectiveValueCommitted(DependencyPropertyChangedEventArgs args)
        {
            _effectiveCount++;
            base.OnEffectiveValueCommitted(args);
        }
    }

    /// <summary>Mutates an actual retained Freezable child through dependency-property storage.</summary>
    private sealed class MutableChild : Freezable
    {
        /// <summary>The actual mutable child property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("PreparedChildValue", typeof(int), typeof(MutableChild), new(0));

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new MutableChild();
    }

    /// <summary>Runs an actual early reactive store subscriber.</summary>
    /// <typeparam name="T">The published change type.</typeparam>
    /// <param name="next">The observer callback.</param>
    private sealed class Observer<T>(Action<T> next) : IObserver<T>
    {
        /// <inheritdoc/>
        public void OnNext(T value) => next(value);

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnCompleted()
        {
        }
    }

    /// <summary>Records a completed cleanup with the attempted new value and actual store certificate.</summary>
    /// <param name="Value">The attempted effective value.</param>
    /// <param name="Committed">Whether this invocation wrote storage.</param>
    private sealed record ReleaseRecord(object? Value, bool Committed);

    /// <summary>Captures lifecycle observations before assertions read them.</summary>
    /// <param name="Depth">The count of unreleased prepared tokens.</param>
    /// <param name="PrepareCount">The number of preparation calls.</param>
    /// <param name="BeginCount">The actual public Begin count.</param>
    /// <param name="EndCount">The actual public End count.</param>
    /// <param name="EffectiveCount">The completed effective callback count.</param>
    /// <param name="Releases">The completed release observations in actual order.</param>
    /// <param name="EnteredValues">The attempted values in actual commit-entry order.</param>
    private sealed record PublicationSnapshot(int Depth, int PrepareCount, int BeginCount, int EndCount, int EffectiveCount, ReleaseRecord[] Releases, object?[] EnteredValues);
}
