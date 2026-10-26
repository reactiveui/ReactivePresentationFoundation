// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native change equality at the accepted storage boundary.</summary>
public sealed class DependencyObjectPublicationEqualityTests
{
    /// <summary>Identifies the outer accepted value.</summary>
    private const string IncomingName = "incoming";

    /// <summary>Equality observes the accepted value once, including when application equality throws.</summary>
    /// <param name="shouldThrow">Whether the actual equality callback throws.</param>
    /// <param name="observe">Whether a typed observer is subscribed.</param>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task ChangeEqualityObservesAcceptedValueOnce(bool shouldThrow, bool observe)
    {
        var owner = new Owner();
        var oldState = new ValueState("old");
        owner.SetValue(Owner.ValueProperty, new ObservedValue(oldState));
        var notifications = 0;
        using var subscription = observe ? owner.ObserveChanges(Owner.ValueProperty).Subscribe(new Observer(() => notifications++)) : null;
        var observations = new List<string>();
        var failure = new InvalidOperationException("Publication equality failure.");
        oldState.Compare = () =>
        {
            observations.Add(((ObservedValue)owner.GetValue(Owner.ValueProperty)).Name);
            if (!shouldThrow)
            {
                return;
            }

            throw failure;
        };
        owner.Changes = 0;
        object incoming = new ObservedValue(new(IncomingName));
        Exception? caught = null;
        try
        {
            owner.SetValue(Owner.ValueProperty, incoming);
        }
        catch (InvalidOperationException error)
        {
            caught = error;
        }

        var retained = ReferenceEquals(owner.GetValue(Owner.ValueProperty), incoming);
        var changes = owner.Changes;

        await Assert.That(observations.Count).IsEqualTo(1);
        await Assert.That(observations[0]).IsEqualTo(IncomingName);
        await Assert.That(retained).IsTrue();
        await Assert.That(ReferenceEquals(caught, shouldThrow ? failure : null)).IsTrue();
        await Assert.That(changes).IsEqualTo(shouldThrow ? 0 : 1);
        await Assert.That(notifications).IsEqualTo(observe && !shouldThrow ? 1 : 0);
    }

    /// <summary>An already stored box does not invoke application equality or change callbacks.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task SameBoxSkipsApplicationEquality()
    {
        var owner = new Owner();
        var state = new ValueState("same");
        object value = new ObservedValue(state);
        owner.SetValue(Owner.ValueProperty, value);
        var comparisons = 0;
        state.Compare = () => comparisons++;
        owner.Changes = 0;
        owner.SetValue(Owner.ValueProperty, value);
        var retained = ReferenceEquals(owner.GetValue(Owner.ValueProperty), value);
        var changes = owner.Changes;

        await Assert.That(comparisons).IsEqualTo(0);
        await Assert.That(changes).IsEqualTo(0);
        await Assert.That(retained).IsTrue();
    }

    /// <summary>A nested setter from equality preserves both accepted metadata transitions.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task NestedEqualityRetainsOuterMetadataTransition()
    {
        var owner = new Owner();
        var oldState = new ValueState("old");
        owner.SetValue(Owner.ValueProperty, new ObservedValue(oldState));
        object incoming = new ObservedValue(new(IncomingName));
        object nested = new ObservedValue(new("nested"));
        oldState.Compare = () =>
        {
            oldState.Compare = null;
            owner.SetValue(Owner.ValueProperty, nested);
        };
        owner.Transitions.Clear();
        owner.SetValue(Owner.ValueProperty, incoming);
        var transitions = owner.Transitions.ToArray();
        var retained = ReferenceEquals(owner.GetValue(Owner.ValueProperty), nested);

        const int expectedTransitions = 2;
        await Assert.That(transitions.Length).IsEqualTo(expectedTransitions);
        await Assert.That(transitions[0]).IsEqualTo("incoming:nested:nested");
        await Assert.That(transitions[1]).IsEqualTo("old:incoming:nested");
        await Assert.That(retained).IsTrue();
    }

    /// <summary>Retains mutable observation state in a declared value type.</summary>
    /// <param name="state">The observation state.</param>
    private readonly struct ObservedValue(ValueState state) : IEquatable<ObservedValue>
    {
        /// <summary>Gets the observed identity label.</summary>
        internal string Name => State?.Name ?? "default";

        /// <summary>Gets the independently retained state.</summary>
        private ValueState? State { get; } = state;

        /// <inheritdoc/>
        public bool Equals(ObservedValue other)
        {
            State?.Compare?.Invoke();
            return State?.Name == other.State?.Name;
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is ObservedValue other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => State?.Name.GetHashCode() ?? 0;
    }

    /// <summary>Counts typed changes without influencing the observed value.</summary>
    /// <param name="changed">The notification action.</param>
    private sealed class Observer(Action changed) : IObserver<RPF.Core.ReactivePropertyChange<object?>>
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

    /// <summary>Provides a genuine property and metadata change callback.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Identifies the observed value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "PublicationEquality",
            typeof(ObservedValue),
            typeof(Owner),
            new(default(ObservedValue), static (owner, change) =>
            {
                var target = (Owner)owner;
                target.Changes++;
                target.Transitions.Add($"{((ObservedValue)change.OldValue).Name}:{((ObservedValue)change.NewValue).Name}:{((ObservedValue)target.GetValue(ValueProperty)).Name}");
            }));

        /// <summary>Gets or sets actual metadata delivery count.</summary>
        internal int Changes { get; set; }

        /// <summary>Gets actual old, new and currently stored metadata observations.</summary>
        internal List<string> Transitions { get; } = [];
    }

    /// <summary>Supplies equality observation without global mutable state.</summary>
    /// <param name="name">The identity label.</param>
    private sealed class ValueState(string name)
    {
        /// <summary>Gets the identity label.</summary>
        internal string Name { get; } = name;

        /// <summary>Gets or sets the actual equality callback.</summary>
        internal Action? Compare { get; set; }
    }
}
