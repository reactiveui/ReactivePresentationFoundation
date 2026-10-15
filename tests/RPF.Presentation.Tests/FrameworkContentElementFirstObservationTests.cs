// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Preserves current values when the first typed-context subscription initializes inherited storage.</summary>
public sealed class FrameworkContentElementFirstObservationTests
{
    /// <summary>A local write made by first-subscription coercion survives the obsolete outer initialization.</summary>
    /// <returns>The captured owner-thread assertions.</returns>
    [Test]
    public async Task FirstSubscriptionCoercionCannotOverwriteItsNestedLocalWinner()
    {
        var child = new FirstObservedContent();
        var winner = new object();
        var next = new object();
        var changes = new List<DependencyPropertyChangedEventArgs>();
        child.DuringCoerce = () => child.DataContext = winner;
        child.DataContextChanged += (_, args) => changes.Add(args);
        var beforeUpdate = changes.Count;
        var local = ReferenceEquals(child.ReadLocalValue(FrameworkContentElement.DataContextProperty), winner);
        var current = ReferenceEquals(child.DataContext, winner) && child.Parent is null;
        var callbacks = child.CallbackCalls;
        child.DataContext = next;
        var updated = ReferenceEquals(child.DataContext, next);
        var payload = IsSingleChange(changes, winner, next);
        await Assert.That(beforeUpdate).IsEqualTo(0);
        await Assert.That(callbacks).IsEqualTo(1);
        await Assert.That(local && current && updated && payload).IsTrue();
    }

    /// <summary>Actual ownership changes inside first-subscription coercion cannot restore an obsolete inherited context.</summary>
    /// <returns>The captured owner-thread assertions.</returns>
    [Test]
    public async Task FirstSubscriptionCoercionCannotOverwriteItsNestedReparentWinner()
    {
        var child = new FirstObservedContent();
        var previousContext = new object();
        var winner = new object();
        var next = new object();
        var previous = new ContentControl { DataContext = previousContext };
        var owner = new ContentControl { DataContext = winner };
        var changes = new List<DependencyPropertyChangedEventArgs>();
        child.DuringCoerce = () =>
        {
            previous.Content = child;
            previous.Content = null;
            owner.Content = child;
        };
        child.DataContextChanged += (_, args) => changes.Add(args);
        var beforeUpdate = changes.Count;
        var current = ReferenceEquals(child.Parent, owner) && ReferenceEquals(owner.Content, child) && previous.Content is null;
        var inherited = !child.HasLocalValue(FrameworkContentElement.DataContextProperty) && ReferenceEquals(child.DataContext, winner);
        var callbacks = child.CallbackCalls;
        owner.DataContext = next;
        var updated = ReferenceEquals(child.Parent, owner) && ReferenceEquals(child.DataContext, next);
        var payload = IsSingleChange(changes, winner, next);
        await Assert.That(beforeUpdate).IsEqualTo(0);
        await Assert.That(callbacks).IsEqualTo(1);
        await Assert.That(current && inherited && updated && payload).IsTrue();
    }

    /// <summary>Checks one actual typed-property event without resolving another value.</summary>
    /// <param name="changes">The captured committed events.</param>
    /// <param name="previous">The actual previous identity.</param>
    /// <param name="next">The actual new identity.</param>
    /// <returns>Whether exactly one event has the expected property and identities.</returns>
    private static bool IsSingleChange(List<DependencyPropertyChangedEventArgs> changes, object previous, object next) =>
        changes.Count == 1 && ReferenceEquals(changes[0].Property, FrameworkContentElement.DataContextProperty) &&
        ReferenceEquals(changes[0].OldValue, previous) && ReferenceEquals(changes[0].NewValue, next);

    /// <summary>Installs a real public metadata coercer on an otherwise unread nonvisual framework element.</summary>
    private sealed class FirstObservedContent : FrameworkContentElement
    {
        /// <summary>Initializes the unique derived metadata before any instance can be observed.</summary>
        static FirstObservedContent() => DataContextProperty.OverrideMetadata(
            typeof(FirstObservedContent),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits) { CoerceValueCallback = Coerce });

        /// <summary>Gets or sets one callback consumed before any reentrant public operation.</summary>
        internal Action? DuringCoerce { get; set; }

        /// <summary>Gets the actual consumed-callback count.</summary>
        internal int CallbackCalls { get; private set; }

        /// <summary>Returns the original proposed value after a one-shot application operation has selected a newer winner.</summary>
        /// <param name="target">The real derived element.</param>
        /// <param name="value">The value proposed before reentry.</param>
        /// <returns>The original proposed value, obsolete when the nested operation commits.</returns>
        private static object? Coerce(DependencyObject target, object? value)
        {
            var child = (FirstObservedContent)target;
            var callback = child.DuringCoerce;
            child.DuringCoerce = null;
            if (callback is null)
            {
                return value;
            }

            child.CallbackCalls++;
            callback();
            return value;
        }
    }
}
