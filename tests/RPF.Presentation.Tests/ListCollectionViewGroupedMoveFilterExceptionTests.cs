// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Specialized;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Native WPF exception behavior for grouped source move filter admission.</summary>
[NotInParallel]
public sealed class ListCollectionViewGroupedMoveFilterExceptionTests
{
    /// <summary>Preserves published groups and currency when admission grouping throws.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GroupConverterFailureDuringMoveAdmissionPreservesPublishedState()
    {
        const int excludedRank = 2;
        const int lastRank = 3;
        const int addedRank = 4;
        const int initiallyAccepted = 2;
        var first = new Row("a", 1, true, "A");
        var excluded = new Row("b", excludedRank, false, "B");
        var last = new Row("c", lastRank, true, "A");
        var source = new ObservableCollection<Row> { first, excluded, last };
        var view = new ListCollectionView(source) { Filter = static item => ((Row)item).Accepted };
        view.SortDescriptions.Add(new(nameof(Row.Rank), ListSortDirection.Ascending));
        var converter = new FailingConverter();
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group), converter));
        _ = view.MoveCurrentTo(last);
        var events = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => events.Add(args.Action.ToString());
        excluded.Accepted = true;
        converter.Fail = true;
        Exception? failure = null;
        try
        {
            source.Move(1, 0);
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        await Assert.That(failure?.Message).IsEqualTo("group-admission");
        await Assert.That(events.Count).IsEqualTo(0);
        await Assert.That(Names(view)).IsEqualTo("a,c");
        await Assert.That(view.Count).IsEqualTo(initiallyAccepted);
        await Assert.That(ReferenceEquals(view.CurrentItem, last)).IsTrue();
        await Assert.That(view.CurrentPosition).IsEqualTo(1);
        await Assert.That(Names(((CollectionViewGroup)view.Groups![0]).Items)).IsEqualTo("a,c");
        converter.Fail = false;
        source.Add(new("d", addedRank, true, "D"));
        await Assert.That(Names(view)).IsEqualTo("a,c,d");
        await Assert.That(string.Join(",", events)).IsEqualTo("Add");
        await Assert.That(view.CurrentPosition).IsEqualTo(1);
        view.Refresh();
        await Assert.That(Names(view)).IsEqualTo("a,c,b,d");
        await Assert.That(string.Join(",", events)).IsEqualTo("Add,Reset");
        await Assert.That(ReferenceEquals(view.CurrentItem, last)).IsTrue();
        await Assert.That(view.CurrentPosition).IsEqualTo(1);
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
    private sealed class Row(string id, int rank, bool accepted, string group)
    {
        /// <summary>Gets the item identity.</summary>
        public string Id { get; } = id;

        /// <summary>Gets the sort rank.</summary>
        public int Rank { get; } = rank;

        /// <summary>Gets or sets a value indicating whether the filter accepts the item.</summary>
        public bool Accepted { get; set; } = accepted;

        /// <summary>Gets the group identity.</summary>
        public string Group { get; } = group;
    }

    /// <summary>Fails grouping on demand.</summary>
    private sealed class FailingConverter : IValueConverter
    {
        /// <summary>Gets or sets a value indicating whether conversion throws.</summary>
        public bool Fail { get; set; }

        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            Fail ? throw new InvalidOperationException("group-admission") : value;

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
