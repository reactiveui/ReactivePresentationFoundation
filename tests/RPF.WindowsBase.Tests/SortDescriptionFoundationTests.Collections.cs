// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks actual collection clients and accepted mutation notifications.</summary>
public sealed partial class SortDescriptionFoundationTests
{
    /// <summary>Both event surfaces subscribe to one protected event without adding a public event.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ProtectedAndInterfaceSubscriptionsShareOnePublication()
    {
        var collection = new TrackingCollection();
        var order = new List<string>();
        NotifyCollectionChangedEventHandler first = (_, _) => order.Add("protected");
        NotifyCollectionChangedEventHandler second = (_, _) => order.Add("interface");
        collection.Subscribe(first);
        ((INotifyCollectionChanged)collection).CollectionChanged += second;
        collection.Add(new(CriteriaName, ListSortDirection.Ascending));
        Require(
            order.SequenceEqual(["protected", "interface"]),
            "Both surfaces participate in the same invocation order.");
        collection.Unsubscribe(first);
        ((INotifyCollectionChanged)collection).CollectionChanged -= second;
        collection.Clear();
        Require(
            order.Count == 2,
            "Removing each subscription prevents later callbacks.");
        return Task.CompletedTask;
    }

    /// <summary>All protected mutation overrides remain reachable through inherited clients.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task InheritedClientsRouteThroughAllProtectedOverrides()
    {
        var collection = new TrackingCollection();
        ICollection<SortDescription> generic = collection;
        generic.Add(new(CriteriaName, ListSortDirection.Ascending));
        ((IList)collection)[0] = new SortDescription(ReplacementName, ListSortDirection.Descending);
        collection.RemoveAt(0);
        generic.Clear();
        Require(
            collection.Calls.SequenceEqual(["Insert", "Set", "Remove", "Clear"]),
            "Canonical virtual hooks receive typed, generic and nongeneric mutations.");
        return Task.CompletedTask;
    }

    /// <summary>Payloads expose accepted values and indices and remain snapshots after later changes.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ActionsCaptureAcceptedSealedValuesAndOriginalIndices()
    {
        var collection = new SortDescriptionCollection();
        var events = new List<NotifyCollectionChangedEventArgs>();
        var counts = new List<int>();
        ((INotifyCollectionChanged)collection).CollectionChanged += (sender, e) =>
        {
            Require(
                ReferenceEquals(sender, collection),
                "The actual collection is the event sender.");
            events.Add(e);
            counts.Add(collection.Count);
        };
        collection.Insert(0, new(CriteriaName, ListSortDirection.Ascending));
        collection[0] = new(ReplacementName, ListSortDirection.Descending);
        collection.RemoveAt(0);
        collection.Clear();
        Require(
            counts.SequenceEqual([1, 1, 1, 0, 0]),
            "Each callback sees already accepted storage.");
        Require(
            EventActions(events).SequenceEqual(
                [NotifyCollectionChangedAction.Add, NotifyCollectionChangedAction.Remove, NotifyCollectionChangedAction.Add,
                NotifyCollectionChangedAction.Remove, NotifyCollectionChangedAction.Reset]),
            "Every accepted operation has its specific action.");
        var added = (SortDescription)events[0].NewItems![0]!;
        var replaced = (SortDescription)events[2].NewItems![0]!;
        var previous = (SortDescription)events[1].OldItems![0]!;
        var removed = (SortDescription)events[3].OldItems![0]!;
        Require(
            added.PropertyName == CriteriaName && previous == added && removed == replaced && replaced.PropertyName == ReplacementName,
            "Later replacement and clearing cannot rewrite captured payloads.");
        Require(
            added.IsSealed && previous.IsSealed && replaced.IsSealed && removed.IsSealed,
            "Event payload copies retain their accepted sealed state.");
        AssertCapturedIndices(events);
        _ = Expect<NotSupportedException>(() => events[0].NewItems!.Add(default(SortDescription)));
        return Task.CompletedTask;
    }

    /// <summary>Nested mutation publishes its own state without stale outer writes.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    [SuppressMessage("Maintainability", "CA1508", Justification = "The actual collection callback changes the captured outer payload during synchronous nested publication.")]
    public Task NestedAcceptedMutationsPreserveNewerStorageAndOuterPayload()
    {
        var collection = new SortDescriptionCollection();
        NotifyCollectionChangedEventArgs? outer = null;
        var actions = new List<NotifyCollectionChangedAction>();
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, e) =>
        {
            actions.Add(e.Action);
            if (outer is not null)
            {
                return;
            }

            outer = e;
            collection[0] = new(ReplacementName, ListSortDirection.Descending);
            collection.Add(new(ThirdName, ListSortDirection.Ascending));
        };
        collection.Add(new(CriteriaName, ListSortDirection.Ascending));
        Require(
            collection.Count == 2 && collection[0].PropertyName == ReplacementName && collection[1].PropertyName == ThirdName,
            "The outer publication cannot overwrite either newer accepted mutation.");
        Require(
            actions.SequenceEqual([NotifyCollectionChangedAction.Add, NotifyCollectionChangedAction.Remove, NotifyCollectionChangedAction.Add, NotifyCollectionChangedAction.Add]),
            "Nested events publish synchronously under the admitted policy.");
        Require(
            outer?.NewItems?[0] is SortDescription { PropertyName: CriteriaName, IsSealed: true },
            "The outer payload remains the original accepted descriptor.");
        return Task.CompletedTask;
    }

    /// <summary>An original callback error preserves accepted nested state and normal multicast stopping.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ThrowingOuterSubscriberPreservesNestedWinnerAndOriginalError()
    {
        var collection = new SortDescriptionCollection();
        var failure = new InvalidOperationException("original subscriber error");
        var laterCalls = 0;
        var entered = false;
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, e) =>
        {
            if (entered || e.Action != NotifyCollectionChangedAction.Add)
            {
                return;
            }

            entered = true;
            collection[0] = new(ReplacementName, ListSortDirection.Descending);
            throw failure;
        };
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, _) => laterCalls++;
        var caught = Expect<InvalidOperationException>(() => collection.Add(new(CriteriaName, ListSortDirection.Ascending)));
        Require(
            ReferenceEquals(failure, caught),
            "The original subscriber exception is propagated unchanged.");
        Require(
            collection.Count == 1 && collection[0] is { PropertyName: ReplacementName, IsSealed: true },
            "The nested accepted replacement remains stored after the outer callback throws.");
        Require(
            entered && laterCalls == ReplacementNotifications,
            "The later subscriber sees nested Remove and Add, then is skipped after the outer Add throws.");
        return Task.CompletedTask;
    }

    /// <summary>Clear notifications differ from a failed absent removal.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    [SuppressMessage("Maintainability", "CA1508", Justification = "Both actual collection callbacks update the captured reset counter before this assertion.")]
    public Task EmptyMutableClearPublishesButAbsentRemoveDoesNot()
    {
        var collection = new SortDescriptionCollection();
        var resets = 0;
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, e) =>
        {
            Require(
                e.Action == NotifyCollectionChangedAction.Reset,
                "Only explicit clears publish in this case.");
            resets++;
        };
        Require(
            !collection.Remove(new("Missing", ListSortDirection.Ascending)),
            "Removing an absent criterion reports false.");
        collection.Clear();
        collection.Clear();
        Require(
            resets == RepeatedClears && collection.Count == 0,
            "Both accepted empty clears publish resets under the admitted policy.");
        return Task.CompletedTask;
    }

    /// <summary>An ordinary existing enumerator follows underlying List versioning.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task MutationInvalidatesOnlyTheAffectedEnumerator()
    {
        var collection = new SortDescriptionCollection { new(CriteriaName, ListSortDirection.Ascending) };
        var independent = new SortDescriptionCollection { new(ReplacementName, ListSortDirection.Descending) };
        using var first = collection.GetEnumerator();
        using var second = independent.GetEnumerator();
        Require(
            first.MoveNext() && second.MoveNext(),
            "Both enumerators initially observe their own stored item.");
        collection.Add(new(ThirdName, ListSortDirection.Ascending));
        _ = Expect<InvalidOperationException>(() => first.MoveNext());
        Require(
            !second.MoveNext(),
            "Mutation of another collection cannot invalidate this enumerator.");
        return Task.CompletedTask;
    }

    /// <summary>Empty retains its distinct generic and nongeneric client capabilities.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task EmptyAndMutableClientCapabilitiesAgreeWithStorage()
    {
        var empty = SortDescriptionCollection.Empty;
        Require(
            ReferenceEquals(empty, SortDescriptionCollection.Empty) && empty.Count == 0,
            "The readonly field exposes one empty instance.");
        Require(
            !((ICollection<SortDescription>)empty).IsReadOnly && ((IList)empty).IsReadOnly && ((IList)empty).IsFixedSize,
            "Empty reports generic mutable capability but nongeneric readonly and fixed-size capability.");
        var mutable = new SortDescriptionCollection();
        Require(
            !((ICollection<SortDescription>)mutable).IsReadOnly && !((IList)mutable).IsReadOnly && !((IList)mutable).IsFixedSize,
            "An ordinary instance reports mutable storage.");
        return Task.CompletedTask;
    }

    /// <summary>Empty rejects supported mutations while retaining index/type validation and absent-removal behavior.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task EmptyMutationAndValidationRetainClientPrecedence()
    {
        var empty = SortDescriptionCollection.Empty;
        var expected = EmptyClientFailures();
        var calls = 0;
        NotifyCollectionChangedEventHandler handler = (_, _) => calls++;
        ((INotifyCollectionChanged)empty).CollectionChanged += handler;
        try
        {
            var actions = ReadonlyClientActions();
            Require(actions.Length == expected.Length, "Every original client operation retains a specific expected outcome.");
            for (var index = 0; index < actions.Length; index++)
            {
                var action = actions[index];
                var actual = ObserveFailure(() => action(empty));
                Require(
                    actual == expected[index],
                    "Each client preserves its specific mutation, index, type or absent-removal outcome.");
            }
        }
        finally
        {
            ((INotifyCollectionChanged)empty).CollectionChanged -= handler;
        }

        Require(
            empty.Count == 0 && calls == 0,
            "No rejected operation changes Empty or invokes a subscriber.");
        return Task.CompletedTask;
    }
}
