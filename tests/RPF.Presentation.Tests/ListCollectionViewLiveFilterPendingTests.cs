// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks pending item observation in a live-filtered collection view.</summary>
public sealed partial class ListCollectionViewDetachedLiveShapingTests
{
    /// <summary>The live filtering configuration.</summary>
    private const string FilterMode = "filter";

    /// <summary>Checks subscriptions during a pending item transaction and after commit.</summary>
    /// <param name="synchronized">Whether synchronization is registered.</param>
    /// <param name="passes">Whether the pending item passes the filter.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task LiveFilterPendingCommitObservationMatchesNative(bool synchronized, bool passes)
    {
        var visible = new Row("a", 1);
        var hidden = new Row("b", SecondValue);
        var pending = new Row("c", passes ? 1 : SecondValue);
        var source = new ObservableCollection<Row> { visible, hidden };
        var gate = new object();
        if (synchronized)
        {
            BindingOperations.EnableCollectionSynchronization(source, gate);
        }

        var view = new ListCollectionView(source);
        Configure(view, FilterMode);
        try
        {
            _ = view.AddNewItem(pending);
            await Assert.That(pending.Subscribers).IsEqualTo(0);
            await Assert.That(visible.Subscribers).IsEqualTo(1);
            await Assert.That(hidden.Subscribers).IsEqualTo(1);
            view.CommitNew();
            await Assert.That(pending.Subscribers).IsEqualTo(passes ? 1 : 0);
            await Assert.That(view.Contains(pending)).IsEqualTo(passes);
            var other = new Row("d", 1);
            source.Add(other);
            _ = source.Remove(other);
            await Assert.That(pending.Subscribers).IsEqualTo(passes ? 1 : 0);
            if (!passes)
            {
                await CheckRejectedFilterCommit(view, pending);
            }
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }
    }

    /// <summary>Cancel does not subscribe a pending filtered item.</summary>
    /// <param name="passes">Whether the pending item passes the filter.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LiveFilterCancelDoesNotObservePendingItem(bool passes)
    {
        var source = new ObservableCollection<Row> { new("a", 1) };
        var view = new ListCollectionView(source);
        Configure(view, FilterMode);
        var pending = new Row("c", passes ? 1 : SecondValue);
        _ = view.AddNewItem(pending);
        await Assert.That(pending.Subscribers).IsEqualTo(0);
        view.CancelNew();
        await Assert.That(pending.Subscribers).IsEqualTo(0);
        await Assert.That(source.Count).IsEqualTo(1);
    }

    /// <summary>A rejected commit publishes removal before moving currency off the pending item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LiveFilterRejectedCommitPublishesNativeCurrencyOrder()
    {
        var visible = new Row("a", 1);
        var pending = new Row("c", SecondValue);
        var source = new ObservableCollection<Row> { visible };
        var view = new ListCollectionView(source);
        Configure(view, FilterMode);
        _ = view.AddNewItem(pending);
        var events = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => events.Add(args.Action.ToString());
        view.CurrentChanging += (_, _) => events.Add("changing");
        view.CurrentChanged += (_, _) => events.Add("changed");
        view.CommitNew();
        await Assert.That(string.Join(';', events)).IsEqualTo("Remove;changing;changed");
        await Assert.That(ReferenceEquals(view.CurrentItem, visible)).IsTrue();
        await Assert.That(view.CurrentPosition).IsEqualTo(0);
    }

    /// <summary>Transaction-end callbacks see the ordinary filtered list without the pending decoration.</summary>
    /// <param name="passes">Whether the pending item will pass the filter.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LiveFilterCommitHidesPendingDecorationBeforeCallbacks(bool passes)
    {
        var visible = new Row("a", 1);
        var pending = new Row("c", passes ? 1 : SecondValue);
        var source = new ObservableCollection<Row> { visible };
        var view = new ListCollectionView(source);
        Configure(view, FilterMode);
        _ = view.AddNewItem(pending);
        var state = string.Empty;
        ((INotifyPropertyChanged)view).PropertyChanged += (_, args) =>
        {
            if (args.PropertyName != nameof(view.CurrentAddItem))
            {
                return;
            }

            state = $"{Names(view)}:{view.CurrentPosition}:{pending.Subscribers}";
        };
        view.CommitNew();
        await Assert.That(state).IsEqualTo("a:1:0");
    }

    /// <summary>Changing live filtering rebuilds rejected pending-item observations.</summary>
    /// <param name="changeBeforeToggle">Whether the item begins passing before the mode changes.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectedCommitIsReobservedWhenLiveFilteringIsToggled(bool changeBeforeToggle)
    {
        var pending = new Row("c", SecondValue);
        var source = new ObservableCollection<Row> { new("a", 1) };
        var view = new ListCollectionView(source);
        Configure(view, FilterMode);
        _ = view.AddNewItem(pending);
        view.CommitNew();
        if (changeBeforeToggle)
        {
            pending.Value = 0;
        }

        view.IsLiveFiltering = false;
        if (changeBeforeToggle)
        {
            await Assert.That(view.Contains(pending)).IsTrue();
        }

        view.IsLiveFiltering = true;
        await Assert.That(pending.Subscribers).IsEqualTo(1);
        pending.Value = 0;
        view.Dispatcher.Pump();
        await Assert.That(view.Contains(pending)).IsTrue();
    }

    /// <summary>Reentrant insertion during commit reports WPF's stale-position failure.</summary>
    /// <param name="passes">Whether the pending row passes the filter.</param>
    /// <param name="synchronized">Whether synchronization is registered.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task CommitCallbackInsertionThrowsForStalePendingPosition(bool passes, bool synchronized)
    {
        var source = new ObservableCollection<Row> { new("a", 1) };
        var gate = new object();
        if (synchronized)
        {
            BindingOperations.EnableCollectionSynchronization(source, gate);
        }

        var view = new ListCollectionView(source);
        Configure(view, FilterMode);
        _ = view.AddNewItem(new Row("c", passes ? 1 : SecondValue));
        var inserted = false;
        ((INotifyPropertyChanged)view).PropertyChanged += (_, args) => InsertOnCommit(args, source, ref inserted);
        try
        {
            var failure = Capture(view.CommitNew);
            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
            await Assert.That(failure?.Message).IsEqualTo("Added item does not appear at given index '1'.");
            await Assert.That(Names(view)).IsEqualTo("ba");
            await Assert.That(view.CurrentItem).IsNull();
            await Assert.That(view.CurrentPosition).IsEqualTo(SecondValue);
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }
    }

    /// <summary>An existing duplicate reference keeps its original observer.</summary>
    /// <param name="passes">Whether the repeated item passes the filter.</param>
    /// <param name="commit">Whether to commit rather than cancel.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task LiveFilterPendingDuplicateKeepsOriginalObserver(bool passes, bool commit)
    {
        var duplicate = new Row("c", passes ? 1 : SecondValue);
        var source = new ObservableCollection<Row> { new("a", 1), duplicate };
        var view = new ListCollectionView(source);
        Configure(view, FilterMode);
        _ = view.AddNewItem(duplicate);
        await Assert.That(duplicate.Subscribers).IsEqualTo(1);
        if (commit)
        {
            view.CommitNew();
        }
        else
        {
            view.CancelNew();
        }

        await Assert.That(duplicate.Subscribers).IsEqualTo(1);
        var expectedCount = (passes, commit) switch { (true, true) => SecondValue + 1, (true, false) => SecondValue, _ => 1 };
        await Assert.That(view.Count).IsEqualTo(expectedCount);
    }

    /// <summary>Commit evaluates the final pending value and observes subsequent filter changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PendingValueAtCommitControlsLiveFilterAdmission()
    {
        var pending = new Row("c", SecondValue);
        var source = new ObservableCollection<Row> { new("a", 1) };
        var view = new ListCollectionView(source);
        Configure(view, FilterMode);
        _ = view.AddNewItem(pending);
        pending.Value = 1;
        await Assert.That(pending.Subscribers).IsEqualTo(0);
        view.CommitNew();
        await Assert.That(view.Contains(pending)).IsTrue();
        await Assert.That(pending.Subscribers).IsEqualTo(1);
        pending.Value = SecondValue;
        view.Dispatcher.Pump();
        await Assert.That(view.Contains(pending)).IsFalse();
        pending.Value = 1;
        view.Dispatcher.Pump();
        await Assert.That(view.Contains(pending)).IsTrue();
    }

    /// <summary>A rejected commit is unobserved until a refresh rebuilds the live list.</summary>
    /// <param name="view">The filtered view.</param>
    /// <param name="pending">The committed rejected item.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckRejectedFilterCommit(ListCollectionView view, Row pending)
    {
        pending.Value = 0;
        view.Dispatcher.Pump();
        await Assert.That(view.Contains(pending)).IsFalse();
        pending.Value = SecondValue;
        view.Refresh();
        await Assert.That(pending.Subscribers).IsEqualTo(1);
        pending.Value = 0;
        view.Dispatcher.Pump();
        await Assert.That(view.Contains(pending)).IsTrue();
    }

    /// <summary>Inserts an accepted row once from the add transaction's completion callback.</summary>
    /// <param name="args">The changed property.</param>
    /// <param name="source">The source collection.</param>
    /// <param name="inserted">Whether insertion occurred.</param>
    private static void InsertOnCommit(PropertyChangedEventArgs args, ObservableCollection<Row> source, ref bool inserted)
    {
        if (inserted || args.PropertyName != nameof(ListCollectionView.CurrentAddItem))
        {
            return;
        }

        inserted = true;
        source.Insert(0, new("b", 1));
    }
}
