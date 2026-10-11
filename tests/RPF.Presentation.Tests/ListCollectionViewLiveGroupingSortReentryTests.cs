// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native live357 grouped-sort callback reentry trace.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveGroupingSortReentryTests
{
    /// <summary>The sort key that moves the first item to the end.</summary>
    private const int ChangedSortKey = 4;

    /// <summary>Checks paired notifications, dispatcher failure, retained state and transaction commit.</summary>
    /// <param name="mode">The active transaction mode.</param>
    /// <param name="expectedAfterPump">The state after the failing and subsequent dispatcher pumps.</param>
    /// <param name="expectedAfterCommit">The state after committing and pumping again.</param>
    /// <param name="expectedCommitEvents">The transaction's commit notifications.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("none", "b,c,a|G:b,c,a|False|False", "b,c,a|G:b,c,a|False|False", "")]
    [Arguments(
        "add",
        "b,c,a,n|G:b,c,a;n|True|False",
        "b,c,a,n|G:b,c,a,n|False|False",
        "View:Remove:3>-1:n:b,c,a:b,c,a:False:False|Leaf:Add:-1>3:n:b,c,a,n:b,c,a,n:False:False|View:Add:-1>3:n:b,c,a,n:b,c,a,n:False:False")]
    [Arguments(
        "edit",
        "b,c,a|G:b,c,a|False|True",
        "c,b,a|H:c;G:b,a|False|False",
        "Leaf:Remove:1>-1:c:b,a:b,a:False:False|View:Remove:1>-1:c:b,a:b,a:False:False|View:Add:-1>0:c:b,a:c,b,a:False:False")]
    public async Task SortKeyChangedDuringLeafMoveMatchesNative(
        string mode,
        string expectedAfterPump,
        string expectedAfterCommit,
        string expectedCommitEvents)
    {
        var (view, a, c, events) = CreateView();
        BeginTransaction(view, c, mode);

        events.Clear();
        c.Group = "H";
        a.Key = ChangedSortKey;
        var beforePump = Snapshot(view);
        var beforePumpEvents = events.Count;
        var pumpException = CapturePumpException();

        var moveEvents = string.Join('|', events);
        var afterPump = Snapshot(view);
        Pump();
        var afterSecondPump = Snapshot(view);
        var afterSecondPumpEvents = string.Join('|', events);
        var retainedSorting = view.IsLiveSorting;
        var retainedGrouping = view.IsLiveGrouping;
        events.Clear();
        if (mode == "add")
        {
            view.CommitNew();
        }
        else if (mode == "edit")
        {
            view.CommitEdit();
        }

        Pump();
        var afterCommit = Snapshot(view);
        var commitEvents = string.Join('|', events);

        await Assert.That(beforePump).IsEqualTo(mode == "add" ? "a,b,c,n|G:a,b,c;n|True|False" : $"a,b,c|G:a,b,c|False|{mode == "edit"}");
        await Assert.That(beforePumpEvents).IsEqualTo(0);
        await Assert.That(pumpException is InvalidOperationException).IsTrue();
        var callbackState = $"{(mode == "add" ? "b,c,a,n" : "b,c,a")}:{mode == "add"}:{mode == "edit"}";
        await Assert.That(moveEvents).IsEqualTo($"Leaf:Move:0>2:a:b,c,a:{callbackState}|View:Move:0>2:a:b,c,a:{callbackState}");
        await Assert.That(afterPump).IsEqualTo(expectedAfterPump);
        await Assert.That(afterSecondPump).IsEqualTo(expectedAfterPump);
        await Assert.That(afterSecondPumpEvents).IsEqualTo(moveEvents);
        await Assert.That(retainedSorting).IsTrue();
        await Assert.That(retainedGrouping).IsFalse();
        await Assert.That(afterCommit).IsEqualTo(expectedAfterCommit);
        await Assert.That(commitEvents).IsEqualTo(expectedCommitEvents);
    }

    /// <summary>Captures an exception raised during dispatcher processing.</summary>
    /// <returns>The dispatcher exception, if any.</returns>
    private static Exception? CapturePumpException()
    {
        try
        {
            Pump();
            return null;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    /// <summary>Creates the sorted grouped view and captures reentrant notifications.</summary>
    /// <returns>The view, rows to mutate and captured events.</returns>
    private static (ListCollectionView View, Row A, Row C, List<string> Events) CreateView()
    {
        const int secondSortKey = 2;
        const int thirdSortKey = 3;
        const int reentrantSortKey = 5;

        var a = new Row("a", 1);
        var b = new Row("b", secondSortKey);
        var c = new Row("c", thirdSortKey);
        var view = new ListCollectionView(new ObservableCollection<Row> { a, b, c });
        view.SortDescriptions.Add(new(nameof(Row.Key), ListSortDirection.Ascending));
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        view.IsLiveSorting = true;
        view.IsLiveGrouping = false;
        var leaf = (CollectionViewGroup)view.Groups![0]!;
        var events = new List<string>();
        var changed = false;
        ((INotifyCollectionChanged)leaf.Items).CollectionChanged += (_, e) =>
        {
            events.Add(Describe("Leaf", e, leaf, view));

            if (e.Action != NotifyCollectionChangedAction.Move || changed)
            {
                return;
            }

            changed = true;
            b.Key = reentrantSortKey;
        };

        ((INotifyCollectionChanged)view).CollectionChanged += (_, e) => events.Add(Describe("View", e, leaf, view));
        return (view, a, c, events);
    }

    /// <summary>Starts the selected transaction, if any.</summary>
    /// <param name="view">The observed view.</param>
    /// <param name="row">The row to edit.</param>
    /// <param name="mode">The transaction mode.</param>
    private static void BeginTransaction(ListCollectionView view, Row row, string mode)
    {
        const int newItemSortKey = 9;

        if (mode == "add")
        {
            _ = view.AddNewItem(new Row("n", newItemSortKey));
        }
        else if (mode == "edit")
        {
            view.EditItem(row);
        }
    }

    /// <summary>Formats a notification and the state visible in its callback.</summary>
    /// <param name="source">The event source.</param>
    /// <param name="e">The collection change.</param>
    /// <param name="leaf">The original group.</param>
    /// <param name="view">The observed view.</param>
    /// <returns>The callback snapshot.</returns>
    private static string Describe(string source, NotifyCollectionChangedEventArgs e, CollectionViewGroup leaf, ListCollectionView view) =>
        $"{source}:{e.Action}:{e.OldStartingIndex}>{e.NewStartingIndex}:{Names(e.NewItems ?? e.OldItems!)}:{Names(leaf.Items)}:{Names(view)}:{view.IsAddingNew}:{view.IsEditingItem}";

    /// <summary>Formats the view, group and transaction state.</summary>
    /// <param name="view">The observed view.</param>
    /// <returns>The state snapshot.</returns>
    private static string Snapshot(ListCollectionView view)
    {
        var groups = new List<string>();
        foreach (var item in view.Groups!)
        {
            groups.Add(item is CollectionViewGroup group ? $"{group.Name}:{Names(group.Items)}" : ((Row)item).Name);
        }

        return $"{Names(view)}|{string.Join(';', groups)}|{view.IsAddingNew}|{view.IsEditingItem}";
    }

    /// <summary>Formats row identities in order.</summary>
    /// <param name="items">The observed rows.</param>
    /// <returns>The comma-separated names.</returns>
    private static string Names(IEnumerable items)
    {
        var names = new List<string>();
        foreach (Row item in items)
        {
            names.Add(item.Name);
        }

        return string.Join(',', names);
    }

    /// <summary>Processes queued dispatcher work.</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>An editable row with an observable sort key.</summary>
    /// <param name="name">The stable identity.</param>
    /// <param name="key">The initial sort key.</param>
    private sealed class Row(string name, int key) : INotifyPropertyChanged, IEditableObject
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the stable identity.</summary>
        public string Name { get; } = name;

        /// <summary>Gets or sets the silently changed group.</summary>
        public string Group { get; set; } = "G";

        /// <summary>Gets or sets the observable sort key.</summary>
        public int Key
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Key)));
            }
        } = key;

        /// <inheritdoc />
        public void BeginEdit()
        {
        }

        /// <inheritdoc />
        public void CancelEdit()
        {
        }

        /// <inheritdoc />
        public void EndEdit()
        {
        }
    }
}
