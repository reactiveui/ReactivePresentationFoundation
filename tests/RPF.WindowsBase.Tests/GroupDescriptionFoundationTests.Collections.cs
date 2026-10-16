// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks active versus detached collections and accepted comparer transitions.</summary>
public sealed partial class GroupDescriptionFoundationTests
{
    /// <summary>The owner notification entry in the observed order.</summary>
    private const string OwnerNotification = "owner";

    /// <summary>The collection notification entry in the observed order.</summary>
    private const string CollectionNotification = "collection";

    /// <summary>Each instance owns its collection identities and only the first sort getter publishes.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task CollectionGettersAreOwnedStableAndPublishOnlySortCreation()
    {
        var first = new Probe();
        var second = new Probe();
        var names = first.GroupNames;
        Require(first.Published.Count == 0 && ReferenceEquals(names, first.GroupNames), "Names creation and repeated reads do not publish.");
        var sorts = first.SortDescriptions;
        Require(ReferenceEquals(sorts, first.SortDescriptions) && first.Published.SequenceEqual([SortsProperty]), "Only initial sort association publishes.");
        Require(!ReferenceEquals(names, second.GroupNames) && !ReferenceEquals(sorts, second.SortDescriptions), "Independent descriptions share no mutable collection.");
        return Task.CompletedTask;
    }

    /// <summary>Names changes publish accepted values before the caller's collection subscriber.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task NamesMutationsPublishAfterAcceptanceAndBeforeExternalCollectionHandlers()
    {
        var probe = new Probe();
        var names = probe.GroupNames;
        var order = new List<string>();
        var counts = new List<int>();
        ((INotifyPropertyChanged)probe).PropertyChanged += (_, e) =>
        {
            Require(e.PropertyName == NamesProperty, "Names changes do not notify unrelated properties.");
            order.Add(OwnerNotification);
            counts.Add(names.Count);
        };
        names.CollectionChanged += (_, _) => order.Add(CollectionNotification);
        var payload = new object();
        names.Add(payload);
        Require(ReferenceEquals(names[0], payload) && probe.ShouldSerializeGroupNames(), "The exact accepted name is serializable.");
        names[0] = new();
        names.RemoveAt(0);
        names.Clear();
        Require(
            order.SequenceEqual([
                OwnerNotification, CollectionNotification, OwnerNotification, CollectionNotification,
                OwnerNotification, CollectionNotification, OwnerNotification, CollectionNotification]),
            "Every actual names event follows its owner notification.");
        Require(counts.SequenceEqual([1, 1, 0, 0]) && !probe.ShouldSerializeGroupNames(), "Replacement, removal and empty clear expose already accepted counts.");
        return Task.CompletedTask;
    }

    /// <summary>Comparer storage never calls comparer equality or comparison, including duplicate and null writes.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task DuplicateColdComparerWritesAlwaysNotifyWithoutUserComparerCallbacks()
    {
        var probe = new Probe();
        var comparer = new ForbiddenComparer();
        probe.CustomSort = comparer;
        probe.CustomSort = comparer;
        probe.CustomSort = null;
        probe.CustomSort = null;
        Require(probe.Published.SequenceEqual([ComparerProperty, ComparerProperty, ComparerProperty, ComparerProperty]), "Every cold comparer write notifies, including repeated null.");
        Require(comparer.Calls == 0 && probe.CustomSort is null && !probe.ShouldSerializeSortDescriptions(), "Storage does not invoke user comparer code or create criteria.");
        return Task.CompletedTask;
    }

    /// <summary>Active criteria clear the comparer before CustomSort then SortDescriptions publication.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ActiveCriteriaAcceptBeforeClearingComparerAndPublishingBothProperties()
    {
        var probe = new Probe();
        var comparer = new ForbiddenComparer();
        probe.CustomSort = comparer;
        var sorts = probe.SortDescriptions;
        probe.Published.Clear();
        var input = new SortDescription("Current", ListSortDirection.Descending);
        ((INotifyPropertyChanged)probe).PropertyChanged += (_, _) => Require(
            probe.CustomSort is null && sorts.Count == 1 && sorts[0].IsSealed,
            "Both owner callbacks see accepted sealed criteria and a cleared comparer.");
        sorts.Add(input);
        Require(probe.Published.SequenceEqual([ComparerProperty, SortsProperty]), "Comparer notification precedes criteria notification.");
        Require(!input.IsSealed && probe.ShouldSerializeSortDescriptions() && comparer.Calls == 0, "Only the accepted copy is sealed and no comparer operation ran.");
        return Task.CompletedTask;
    }

    /// <summary>Reset disassociates the old list without clearing it or retaining its owner notification route.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ComparerResetRetainsDetachedValuesAndCreatesDistinctCurrentCriteria()
    {
        var probe = new Probe();
        var old = probe.SortDescriptions;
        old.Add(new("Old", ListSortDirection.Ascending));
        var comparer = new ForbiddenComparer();
        probe.Published.Clear();
        probe.CustomSort = comparer;
        Require(
            probe.Published.SequenceEqual([SortsProperty, ComparerProperty]) && !probe.ShouldSerializeSortDescriptions(),
            "Reset is visible before comparer publication without forcing a new getter.");
        Require(old is { Count: 1 } && old[0] is { PropertyName: "Old", IsSealed: true }, "Reset leaves accepted values in the escaped old list.");
        var current = probe.SortDescriptions;
        Require(
            !ReferenceEquals(old, current) && current.Count == 0 && ReferenceEquals(probe.CustomSort, comparer),
            "The next getter accepts a distinct empty current list without clearing the comparer.");
        probe.Published.Clear();
        old.Add(new("Detached", ListSortDirection.Descending));
        old.Clear();
        Require(
            probe.Published.Count == 0 && !probe.ShouldSerializeSortDescriptions() && ReferenceEquals(probe.CustomSort, comparer),
            "Detached mutations do not publish or alter current state.");
        return Task.CompletedTask;
    }

    /// <summary>Assigning null discards an existing current association even when the comparer was already null.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task RepeatedNullComparerStillResetsExistingCriteriaAssociation()
    {
        var probe = new Probe();
        var old = probe.SortDescriptions;
        probe.Published.Clear();
        probe.CustomSort = null;
        Require(probe.Published.SequenceEqual([SortsProperty, ComparerProperty]), "An existing empty association resets before repeated-null notification.");
        var current = probe.SortDescriptions;
        Require(!ReferenceEquals(old, current) && current.Count == 0, "A later read creates a new identity even though both collections are empty.");
        return Task.CompletedTask;
    }

    /// <summary>Corrected indexed replacement emits two owner notifications while storage is accepted once.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ActiveReplacementForwardsBothPairedNotificationsWithAcceptedState()
    {
        var probe = new Probe();
        var sorts = probe.SortDescriptions;
        sorts.Add(new("Previous", ListSortDirection.Ascending));
        probe.Published.Clear();
        var trace = new List<string>();
        ((INotifyPropertyChanged)probe).PropertyChanged += (_, e) =>
        {
            Require(e.PropertyName == SortsProperty && sorts.Count == 1 && sorts[0].PropertyName == "Replacement", "Both owner callbacks see the complete replacement.");
            trace.Add(OwnerNotification);
        };
        ((INotifyCollectionChanged)sorts).CollectionChanged += (_, e) => trace.Add(e.Action.ToString());
        sorts[0] = new("Replacement", ListSortDirection.Descending);
        Require(trace.SequenceEqual([OwnerNotification, "Remove", OwnerNotification, "Add"]), "The owner forwards both accepted replacement halves before external subscribers.");
        Require(probe.Published.SequenceEqual([SortsProperty, SortsProperty]) && sorts[0].IsSealed, "Neither paired callback invents comparer changes or unseals accepted storage.");
        return Task.CompletedTask;
    }

    /// <summary>Predicates inspect current accepted state without lazily creating or notifying a reset association.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task SerializationPredicatesIgnoreDetachedContentsWithoutPublishing()
    {
        var probe = new Probe();
        var old = probe.SortDescriptions;
        old.Add(new("Retained", ListSortDirection.Ascending));
        Require(probe.ShouldSerializeSortDescriptions(), "Active nonempty criteria are serializable.");
        probe.CustomSort = null;
        probe.Published.Clear();
        Require(!probe.ShouldSerializeSortDescriptions() && !probe.ShouldSerializeGroupNames() && old.Count == 1, "Detached contents do not make the reset current property serializable.");
        Require(probe.Published.Count == 0, "Predicates do not invoke the initializing getter.");
        return Task.CompletedTask;
    }

    /// <summary>Names mutation does not change an accepted custom comparer or initialize sort criteria.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ExplicitNamesRemainIndependentOfCustomSort()
    {
        var probe = new Probe();
        var comparer = new ForbiddenComparer();
        probe.CustomSort = comparer;
        probe.Published.Clear();
        probe.GroupNames.Add("Explicit");
        probe.GroupNames.Clear();
        Require(probe.Published.SequenceEqual([NamesProperty, NamesProperty]), "Only group names are published.");
        Require(ReferenceEquals(probe.CustomSort, comparer) && !probe.ShouldSerializeSortDescriptions(), "Names do not reset the comparer or create sort criteria.");
        return Task.CompletedTask;
    }
}
