// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks replacement publication against independent official public-API observations.</summary>
public sealed partial class SortDescriptionFoundationTests
{
    /// <summary>Different replacement criteria are already stored during both captured notifications.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task DifferentReplacementPublishesRemoveThenAddAfterAcceptance()
    {
        AssertReplacementPair(new(ReplacementName, ListSortDirection.Descending));
        return Task.CompletedTask;
    }

    /// <summary>Equality does not suppress the observed paired replacement notifications.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task EqualReplacementStillPublishesBothCapturedNotifications()
    {
        AssertReplacementPair(new(CriteriaName, ListSortDirection.Ascending));
        return Task.CompletedTask;
    }

    /// <summary>A failed first Remove subscriber stops later callbacks without undoing accepted storage.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task FirstRemoveSubscriberFailureStopsAddAfterAcceptance()
    {
        var collection = CreateReplacementCollection();
        var expected = new InvalidOperationException("first remove subscriber");
        var actions = new List<NotifyCollectionChangedAction>();
        var laterCalls = 0;
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, e) =>
        {
            actions.Add(e.Action);
            throw expected;
        };
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, _) => laterCalls++;
        var input = new SortDescription(ReplacementName, ListSortDirection.Descending);
        var caught = Expect<InvalidOperationException>(() => collection[0] = input);
        Require(ReferenceEquals(caught, expected), "The exact first subscriber error propagates.");
        Require(
            actions.SequenceEqual([NotifyCollectionChangedAction.Remove]) && laterCalls == 0,
            "A failed Remove stops its remaining subscribers and the following Add.");
        Require(
            collection.Count == 2 && collection[0] == input && collection[0].IsSealed && collection[1].PropertyName == ThirdName,
            "The replacement was accepted once and the unaffected item survives the error.");
        Require(!input.IsSealed, "The caller's replacement input remains unsealed after the error.");
        return Task.CompletedTask;
    }

    /// <summary>Invalid indexed writes preserve storage, caller copies and the absence of notifications.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task InvalidIndexedReplacementNeverPublishesOrChangesStorage()
    {
        var collection = CreateReplacementCollection();
        var input = new SortDescription(ReplacementName, ListSortDirection.Descending);
        var calls = 0;
        ((INotifyCollectionChanged)collection).CollectionChanged += (_, _) => calls++;
        var negative = Expect<ArgumentOutOfRangeException>(() => collection[-1] = input);
        var pastEnd = Expect<ArgumentOutOfRangeException>(() => collection[collection.Count] = input);
        Require(negative.ParamName == "index" && pastEnd.ParamName == "index", "Both invalid indices retain the index parameter.");
        Require(
            calls == 0 && !input.IsSealed && collection.Count == 2 &&
            collection[0] is { PropertyName: CriteriaName, IsSealed: true } && collection[1] is { PropertyName: ThirdName, IsSealed: true },
            "Rejected writes do not publish, seal the input or disturb either stored value.");
        return Task.CompletedTask;
    }

    /// <summary>Captures every callback while checking the full accepted list before interpreting event payloads.</summary>
    /// <param name="input">An unsealed equal or different replacement.</param>
    private static void AssertReplacementPair(SortDescription input)
    {
        var collection = CreateReplacementCollection();
        var old = collection[0];
        var events = new List<NotifyCollectionChangedEventArgs>();
        ((INotifyCollectionChanged)collection).CollectionChanged += (sender, e) =>
        {
            Require(ReferenceEquals(sender, collection), "Both callbacks use the actual publisher.");
            Require(
                collection.Count == 2 && collection[0] == input && collection[0].IsSealed &&
                collection[1] is { PropertyName: ThirdName, Direction: ListSortDirection.Descending, IsSealed: true },
                "Both callbacks see the complete accepted replacement and unchanged remaining item.");
            events.Add(e);
        };
        collection[0] = input;
        Require(!input.IsSealed && events.Count == 2, "The unsealed caller copy produces exactly two notifications.");
        var removed = events[0];
        var added = events[1];
        AssertRemovedPayload(removed, old);
        AssertAddedPayload(added, input);
    }

    /// <summary>Checks the removal half independently of the current collection state.</summary>
    /// <param name="removed">The captured first notification.</param>
    /// <param name="old">The previously stored sealed copy.</param>
    private static void AssertRemovedPayload(NotifyCollectionChangedEventArgs removed, SortDescription old)
    {
        Require(
            removed.Action == NotifyCollectionChangedAction.Remove && removed.OldStartingIndex == 0 && removed.NewStartingIndex == -1,
            "Remove retains the previous value's index and has no new index.");
        Require(
            removed.NewItems is null && removed.OldItems is { Count: 1 } oldItems && oldItems[0] is SortDescription previous && previous == old && previous.IsSealed,
            "Remove contains only the sealed previous value.");
    }

    /// <summary>Checks the insertion half's captured accepted value independently of later storage.</summary>
    /// <param name="added">The captured second notification.</param>
    /// <param name="input">The caller's unsealed replacement.</param>
    private static void AssertAddedPayload(NotifyCollectionChangedEventArgs added, SortDescription input)
    {
        Require(
            added.Action == NotifyCollectionChangedAction.Add && added.NewStartingIndex == 0 && added.OldStartingIndex == -1,
            "Add retains the accepted replacement's index and has no old index.");
        Require(
            added.OldItems is null && added.NewItems is { Count: 1 } newItems && newItems[0] is SortDescription current && current == input && current.IsSealed,
            "Add contains only the captured sealed replacement.");
    }

    /// <summary>Creates two distinguishable stored items before any observer is attached.</summary>
    /// <returns>The ordinary collection with sealed accepted copies.</returns>
    private static SortDescriptionCollection CreateReplacementCollection() =>
    [
        new(CriteriaName, ListSortDirection.Ascending),
        new(ThirdName, ListSortDirection.Descending)
    ];
}
