// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks application equality after actual Core acceptance rather than only coercer reentry.</summary>
public sealed partial class FrameworkCoercionAuthorityTests
{
    /// <summary>A newer write from poststorage equality owns final state and prevents continued expansion.</summary>
    /// <returns>The completed TUnit assertions.</returns>
    [Test]
    public async Task PostStorageEqualityCannotRestoreOlderFrameworkValue()
    {
        const int ExpectedAcceptances = 2;
        var state = new EqualityState();
        var owner = new EqualityOwner();
        owner.SetValue(EqualityOwner.ValueProperty, new EqualityValue(Initial, state));
        owner.RejectWrites = true;
        owner.Transform = true;
        owner.Preparing = () => state.Comparing = () =>
        {
            owner.Transform = false;
            owner.RejectWrites = false;
            try
            {
                owner.SetValue(EqualityOwner.ValueProperty, new EqualityValue(Replacement, state));
            }
            finally
            {
                owner.RejectWrites = true;
            }
        };

        var acceptedCount = owner.Accepted.Count;
        var notificationCount = owner.Notified.Count;
        var mayContinue = owner.TryCoerceFrameworkValue(EqualityOwner.ValueProperty, static () => true);
        var value = ((EqualityValue)owner.GetValue(EqualityOwner.ValueProperty)).Number;
        var accepted = new int[owner.Accepted.Count - acceptedCount];
        for (var index = 0; index < accepted.Length; index++)
        {
            accepted[index] = owner.Accepted[acceptedCount + index];
        }

        var publicError = Capture(() => owner.CoerceValue(EqualityOwner.ValueProperty));

        await Assert.That(mayContinue).IsFalse();
        await Assert.That(value).IsEqualTo(Replacement);
        await Assert.That(accepted.Length).IsEqualTo(ExpectedAcceptances);
        await Assert.That(accepted[0]).IsEqualTo(Initial + 1);
        await Assert.That(accepted[1]).IsEqualTo(Replacement);
        await Assert.That(owner.Notified.Count - notificationCount).IsEqualTo(ExpectedAcceptances);
        await Assert.That(owner.Notified[notificationCount]).IsEqualTo(Replacement);
        await Assert.That(owner.Notified[notificationCount + 1]).IsEqualTo(Initial + 1);
        await Assert.That(publicError is InvalidOperationException).IsTrue();
    }

    /// <summary>Supplies an actual value-type property comparer with application callouts.</summary>
    /// <param name="number">The independently observable value.</param>
    /// <param name="state">The optional comparison state.</param>
    private readonly struct EqualityValue(int number, EqualityState? state) : IEquatable<EqualityValue>
    {
        /// <summary>Stores the application comparison state.</summary>
        private readonly EqualityState? _state = state;

        /// <summary>Gets the actual value, independently of equality callback state.</summary>
        internal int Number { get; } = number;

        /// <inheritdoc/>
        public bool Equals(EqualityValue other)
        {
            var action = _state?.Comparing;
            if (_state is not null)
            {
                _state.Comparing = null;
            }

            action?.Invoke();
            return Number == other.Number;
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is EqualityValue other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => Number;

        /// <summary>Creates a transformed value without changing callback ownership.</summary>
        /// <returns>The distinguishable transformed value.</returns>
        internal EqualityValue Transform() => new(Number + 1, _state);
    }

    /// <summary>Retains a one-shot application equality callback without storing it in framework metadata.</summary>
    private sealed class EqualityState
    {
        /// <summary>Gets or sets the next ordinary comparer action.</summary>
        internal Action? Comparing { get; set; }
    }

    /// <summary>Arms equality at real publication preparation, after metadata coercion comparisons are finished.</summary>
    private sealed class EqualityOwner : DependencyObject
    {
        /// <summary>Identifies the actual value-type comparer property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "FrameworkAuthorityEquality",
            typeof(EqualityValue),
            typeof(EqualityOwner),
            new(
                new EqualityValue(Initial, null),
                static (owner, args) => ((EqualityOwner)owner).Notified.Add(((EqualityValue)args.NewValue).Number),
                static (owner, value) => ((EqualityOwner)owner).Transform ? ((EqualityValue)value).Transform() : value));

        /// <summary>Gets or sets ordinary mutation rejection.</summary>
        internal bool RejectWrites { get; set; }

        /// <summary>Gets or sets the metadata constraint.</summary>
        internal bool Transform { get; set; }

        /// <summary>Gets or sets one-shot publication preparation.</summary>
        internal Action? Preparing { get; set; }

        /// <summary>Gets actual accepted numeric values before application comparisons.</summary>
        internal List<int> Accepted { get; } = [];

        /// <summary>Gets metadata notifications for genuinely accepted transitions, including an obsolete outer history.</summary>
        internal List<int> Notified { get; } = [];

        /// <inheritdoc/>
        internal override object? PreparePropertyPublication(DependencyPropertyChangedEventArgs args)
        {
            var action = Preparing;
            Preparing = null;
            action?.Invoke();
            return null;
        }

        /// <inheritdoc/>
        internal override void OnPropertyStorageAccepted(object storage, object? previous, object? current)
        {
            if (!ReferenceEquals(storage, ValueProperty.Storage))
            {
                return;
            }

            Accepted.Add(((EqualityValue)current!).Number);
        }

        /// <inheritdoc/>
        protected override void VerifyMutationAccess()
        {
            base.VerifyMutationAccess();
            if (!RejectWrites)
            {
                return;
            }

            throw new InvalidOperationException("Application comparer owner policy rejected mutation.");
        }
    }
}
