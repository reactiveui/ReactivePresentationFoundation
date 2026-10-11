// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Native WPF preservation of partially published grouped source admissions.</summary>
[NotInParallel]
public sealed class ListCollectionViewGroupedMovePartialExceptionTests
{
    /// <summary>Retains the first published membership after an admission callback throws.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AdmissionCallbackFailurePreservesPublishedMembershipOnNextSourceAddition()
    {
        const int excludedRank = 2;
        const int lastRank = 3;
        const int addedRank = 4;
        var first = new Row("a", 1, true, ["A"]);
        var excluded = new Row("b", excludedRank, false, ["A", "B"]);
        var last = new Row("c", lastRank, true, ["B"]);
        var source = new ObservableCollection<Row> { first, excluded, last };
        var view = new ListCollectionView(source) { Filter = static item => ((Row)item).Accepted };
        view.SortDescriptions.Add(new(nameof(Row.Rank), ListSortDirection.Ascending));
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        var events = new List<string>();
        var fail = true;
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) =>
        {
            events.Add(args.Action.ToString());
            if (!fail || args.Action != NotifyCollectionChangedAction.Add)
            {
                return;
            }

            fail = false;
            throw new InvalidOperationException("partial-admission");
        };
        excluded.Accepted = true;
        Exception? failure = null;
        try
        {
            source.Move(1, 0);
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        await Assert.That(failure?.Message).IsEqualTo("partial-admission");
        await Assert.That(Names(view)).IsEqualTo("a,b,c");
        await Assert.That(Names(((CollectionViewGroup)view.Groups![0]).Items)).IsEqualTo("a,b");
        await Assert.That(Names(((CollectionViewGroup)view.Groups[1]).Items)).IsEqualTo("c");
        source.Add(new("d", addedRank, true, ["D"]));
        await Assert.That(Names(view)).IsEqualTo("a,b,c,d");
        await Assert.That(Names(((CollectionViewGroup)view.Groups[0]).Items)).IsEqualTo("a,b");
        await Assert.That(Names(((CollectionViewGroup)view.Groups[1]).Items)).IsEqualTo("c");
        await Assert.That(string.Join(",", events)).IsEqualTo("Add,Add");
    }

    /// <summary>Reads the published item identity sequence.</summary>
    /// <param name="values">The published items.</param>
    /// <returns>The comma separated identities.</returns>
    private static string Names(IEnumerable values)
    {
        var names = new List<string>();
        foreach (Row row in values)
        {
            names.Add(row.Id);
        }

        return string.Join(",", names);
    }

    /// <summary>A sortable filterable source item.</summary>
    /// <param name="id">The item identity.</param>
    /// <param name="rank">The sort rank.</param>
    /// <param name="accepted">Whether the filter accepts the item.</param>
    /// <param name="group">The group identity.</param>
    private sealed class Row(string id, int rank, bool accepted, string[] group)
    {
        /// <summary>Gets the item identity.</summary>
        public string Id { get; } = id;

        /// <summary>Gets the sort rank.</summary>
        public int Rank { get; } = rank;

        /// <summary>Gets or sets a value indicating whether the filter accepts the item.</summary>
        public bool Accepted { get; set; } = accepted;

        /// <summary>Gets the group identity.</summary>
        public string[] Group { get; } = group;
    }
}
