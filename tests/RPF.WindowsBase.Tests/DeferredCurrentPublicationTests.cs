// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks live native publication references and typed observer boundaries.</summary>
public sealed class DeferredCurrentPublicationTests
{
    /// <summary>The original reference value.</summary>
    private const string Original = "original";

    /// <summary>The first reference value.</summary>
    private const string First = "first";

    /// <summary>The second reference value.</summary>
    private const string Second = "second";

    /// <summary>The third reference value.</summary>
    private const string Third = "third";

    /// <summary>The initial replay and accepted transition count.</summary>
    private const int ReplayAndChange = 2;

    /// <summary>Publication and retained argument reads do not populate the effective cache.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetainedArgumentsRemainLiveAfterEffectiveCacheAndReplacement()
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, Original);
        var physical = First;
        var calls = 0;
        owner.PublishAcceptedDeferredMutation(Owner.TextProperty, owner.CaptureDeferredCurrentValue(Owner.TextProperty), () =>
        {
            calls++;
            return physical;
        });
        var change = owner.LastChange;
        var copy = change;
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(change.OldValue).IsEqualTo(Original);
        await Assert.That(change.NewValue).IsEqualTo(First);
        physical = Second;
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Second);
        physical = Third;
        await Assert.That(owner.GetValue(Owner.TextProperty)).IsEqualTo(Second);
        await Assert.That(change.NewValue).IsEqualTo(Third);
        owner.SetValue(Owner.TextProperty, "replacement");
        physical = "fourth";
        await Assert.That(copy.NewValue).IsEqualTo("fourth");
        await Assert.That(change.Equals(copy)).IsTrue();
        var reconstructed = new DependencyPropertyChangedEventArgs(change.Property, change.OldValue, change.NewValue);
        await Assert.That(change.Equals(reconstructed)).IsFalse();
    }

    /// <summary>Ordinary writes preserve unresolved old references and equal rewrite eligibility.</summary>
    /// <param name="current">Whether to assign through SetCurrentValue.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OrdinaryEqualAssignmentDoesNotResolvePrevious(bool current)
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, "same");
        var physical = "same";
        var calls = 0;
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () =>
        {
            calls++;
            return physical;
        });
        var count = owner.Changes;
        if (current)
        {
            owner.SetCurrentValue(Owner.TextProperty, "same");
        }
        else
        {
            owner.SetValue(Owner.TextProperty, "same");
        }

        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(owner.Changes).IsEqualTo(count + 1);
        physical = "later";
        await Assert.That(owner.LastChange.OldValue).IsEqualTo("later");
        await Assert.That(owner.LastChange.NewValue).IsEqualTo("same");
    }

    /// <summary>Clearing the raw source preserves its live previous event reference.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearPreservesUnresolvedOldReference()
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, Original);
        var physical = First;
        var calls = 0;
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () =>
        {
            calls++;
            return physical;
        });
        owner.ClearValue(Owner.TextProperty);
        await Assert.That(calls).IsEqualTo(0);
        physical = Second;
        await Assert.That(owner.LastChange.OldValue).IsEqualTo(Second);
        await Assert.That(owner.LastChange.NewValue).IsEqualTo("default");
    }

    /// <summary>Two unresolved publications retain live old and new references.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapturedDeferredOldReferenceRemainsLive()
    {
        var owner = new Owner();
        var physical = First;
        owner.InstallDeferredCurrentValueRequest(Owner.TextProperty, () => physical);
        var previous = owner.CaptureDeferredCurrentValue(Owner.TextProperty);
        physical = Second;
        owner.PublishAcceptedDeferredMutation(Owner.TextProperty, previous, () => physical);
        var change = owner.LastChange;
        physical = Third;
        await Assert.That(change.OldValue).IsEqualTo(Third);
        await Assert.That(change.NewValue).IsEqualTo(Third);
    }

    /// <summary>Only matching subscribers demand effective materialization.</summary>
    /// <param name="matching">Whether the subscriber watches the changed identity.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ObserverDemandIsSpecificToProperty(bool matching)
    {
        var owner = new Owner();
        owner.SetValue(Owner.TextProperty, Original);
        var observed = new List<object?>();
        using var subscription = owner.ObserveValue(matching ? Owner.TextProperty : Owner.OtherProperty).Subscribe(new Observer(observed.Add));
        var calls = 0;
        owner.PublishAcceptedDeferredMutation(Owner.TextProperty, owner.CaptureDeferredCurrentValue(Owner.TextProperty), () =>
        {
            calls++;
            return "new";
        });
        await Assert.That(calls).IsEqualTo(matching ? 1 : 0);
        await Assert.That(observed.Count).IsEqualTo(matching ? ReplayAndChange : 1);
        if (!matching)
        {
            return;
        }

        await Assert.That(observed[1]).IsEqualTo("new");
    }

    /// <summary>A metadata owner that deliberately does not read event values.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>The changed property.</summary>
        internal static readonly DependencyProperty TextProperty = DependencyProperty.Register("PublicationText", typeof(string), typeof(Owner), new("default", static (owner, change) =>
        {
            var target = (Owner)owner;
            target.LastChange = change;
            target.Changes++;
        }));

        /// <summary>An unrelated observer property.</summary>
        internal static readonly DependencyProperty OtherProperty = DependencyProperty.Register("Other", typeof(string), typeof(Owner), new("other"));

        /// <summary>Gets or sets the last change without projecting it.</summary>
        internal DependencyPropertyChangedEventArgs LastChange { get; set; }

        /// <summary>Gets or sets the metadata callback count.</summary>
        internal int Changes { get; set; }
    }

    /// <summary>Records ordinary typed observer values.</summary>
    /// <param name="next">The recording callback.</param>
    private sealed class Observer(Action<object?> next) : IObserver<object?>
    {
        /// <inheritdoc/>
        public void OnNext(object? value) => next(value);

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnCompleted() { }
    }
}
