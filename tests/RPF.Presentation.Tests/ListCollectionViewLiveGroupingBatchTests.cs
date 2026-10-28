// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Native WPF observations for multiple rows dirty in one live-grouping pass.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveGroupingBatchTests
{
    /// <summary>All new group memberships appear before either old membership is removed.</summary>
    /// <param name="currentId">The row made current before grouping changes.</param>
    /// <param name="expected">The ordered native callback snapshots.</param>
    /// <param name="finalPosition">The current position after the pass.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("a", "Add:-1>2|flat=a,c,a,b|groups=A:[a,c];C:[a];B:[b]|count=4|current=a@0\nAdd:-1>4|flat=a,c,a,b,b|groups=A:[a,c];C:[a];B:[b];D:[b]|count=5|current=a@0\nRemove:0>-1|flat=c,a,b,b|groups=A:[c];C:[a];B:[b];D:[b]|count=4|current=a@0\nRemove:2>-1|flat=c,a,b|groups=A:[c];C:[a];D:[b]|count=3|current=a@0", 0)]
    [Arguments("b", "Add:-1>2|flat=a,c,a,b|groups=A:[a,c];C:[a];B:[b]|count=4|current=b@3\nAdd:-1>4|flat=a,c,a,b,b|groups=A:[a,c];C:[a];B:[b];D:[b]|count=5|current=b@3\nRemove:0>-1|flat=c,a,b,b|groups=A:[c];C:[a];B:[b];D:[b]|count=4|current=b@2\nRemove:2>-1|flat=c,a,b|groups=A:[c];C:[a];D:[b]|count=3|current=b@2", 2)]
    [Arguments("c", "Add:-1>2|flat=a,c,a,b|groups=A:[a,c];C:[a];B:[b]|count=4|current=c@1\nAdd:-1>4|flat=a,c,a,b,b|groups=A:[a,c];C:[a];B:[b];D:[b]|count=5|current=c@1\nRemove:0>-1|flat=c,a,b,b|groups=A:[c];C:[a];B:[b];D:[b]|count=4|current=c@0\nRemove:2>-1|flat=c,a,b|groups=A:[c];C:[a];D:[b]|count=3|current=c@0", 0)]
    public async Task BatchAddsAllMembershipsBeforeRemovingOldOnesAsync(
        string currentId,
        string expected,
        int finalPosition)
    {
        var a = new Row("a", "A");
        var b = new Row("b", "B");
        var c = new Row("c", "A");
        var view = new ListCollectionView(new ObservableCollection<Row> { a, b, c });
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        view.IsLiveGrouping = true;
        var current = currentId switch
        {
            "a" => a,
            "b" => b,
            _ => c,
        };
        _ = view.MoveCurrentTo(current);
        var initialPosition = view.CurrentPosition;
        var callbacks = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, e) =>
            callbacks.Add($"{e.Action}:{e.OldStartingIndex}>{e.NewStartingIndex}|{Snapshot(view)}");
        view.CurrentChanging += (_, _) => callbacks.Add($"CurrentChanging|{Snapshot(view)}");
        view.CurrentChanged += (_, _) => callbacks.Add($"CurrentChanged|{Snapshot(view)}");

        a.Group = "C";
        b.Group = "D";
        var immediate = Snapshot(view);
        var immediateCallbackCount = callbacks.Count;
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(
            DispatcherPriority.ApplicationIdle,
            new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);

        await Assert.That(immediate).IsEqualTo(
            $"flat=a,c,b|groups=A:[a,c];B:[b]|count=3|current={currentId}@{initialPosition}");
        await Assert.That(immediateCallbackCount).IsEqualTo(0);
        await Assert.That(string.Join('\n', callbacks)).IsEqualTo(expected);
        await Assert.That(view.CurrentItem).IsSameReferenceAs(current);
        await Assert.That(view.CurrentPosition).IsEqualTo(finalPosition);
    }

    /// <summary>Formats the projected order, hierarchy, count and currency.</summary>
    /// <param name="view">The observed view.</param>
    /// <returns>The callback snapshot.</returns>
    private static string Snapshot(ListCollectionView view)
    {
        var groups = new List<string>();
        foreach (var item in view.Groups!)
        {
            var group = (CollectionViewGroup)item;
            groups.Add($"{group.Name}:[{Names(group.Items)}]");
        }

        var currentId = (view.CurrentItem as Row)?.Id ?? "null";
        return $"flat={Names(view)}|groups={string.Join(';', groups)}|count={view.Count}" +
            $"|current={currentId}@{view.CurrentPosition}";
    }

    /// <summary>Formats row identities in collection order.</summary>
    /// <param name="items">The collection to inspect.</param>
    /// <returns>The row identities.</returns>
    private static string Names(IEnumerable items)
    {
        var names = new List<string>();
        foreach (Row item in items)
        {
            names.Add(item.Id);
        }

        return string.Join(',', names);
    }

    /// <summary>An observable row with a stable identity and mutable group.</summary>
    /// <param name="id">The row identity.</param>
    /// <param name="group">The initial group.</param>
    private sealed class Row(string id, string group) : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the row identity.</summary>
        public string Id { get; } = id;

        /// <summary>Gets or sets the observable group.</summary>
        public string Group
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Group)));
            }
        } = group;
    }
}
