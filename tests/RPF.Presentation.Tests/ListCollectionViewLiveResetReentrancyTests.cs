// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks native reset behavior during live observer removal.</summary>
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class ListCollectionViewLiveResetReentrancyTests
{
    /// <summary>The second row's value and the original item count.</summary>
    private const int SecondValue = 2;

    /// <summary>The nested row's sort value.</summary>
    private const int ThirdValue = 3;

    /// <summary>The reset-only row's sort value.</summary>
    private const int FourthValue = 4;

    /// <summary>The nested detach action.</summary>
    private const string DetachAction = "detach";

    /// <summary>The nested cancel action.</summary>
    private const string CancelAction = "cancel";

    /// <summary>The current-changing event label.</summary>
    private const string ChangingEvent = "changing";

    /// <summary>The equality key shared by distinct rows.</summary>
    private const string EqualName = "equal";

    /// <summary>Checks the old live list, currency, and nested source changes during reset.</summary>
    /// <param name="synchronized">Whether the source has a synchronization registration.</param>
    /// <param name="action">The action taken by the first removal callback.</param>
    /// <param name="expected">The native sequence of callback and collection states.</param>
    /// <param name="error">The native exception type, if any.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, "none", "a:2:-1:0:1;b:2:-1:0:0;Reset:0:-1", "")]
    [Arguments(true, "none", "a:2:-1:0:1;b:2:-1:0:0;Reset:0:-1", "")]
    [Arguments(false, DetachAction, "a:2:-1:0:1;b:2:-1:0:0", "NullReferenceException")]
    [Arguments(true, DetachAction, "a:2:-1:0:1;b:2:-1:0:0;Reset:0:-1", "")]
    [Arguments(false, "refresh", "a:2:-1:0:1;b:2:-1:0:0;Reset:0:-1;Reset:0:-1", "")]
    [Arguments(true, "refresh", "a:2:-1:0:1;b:2:-1:0:0;Reset:0:-1;Reset:0:-1", "")]
    [Arguments(false, "add", "a:2:-1:0:1;Add:3:-1;b:3:-1:0:0;Reset:1:0", "")]
    [Arguments(true, "add", "a:2:-1:0:1;Add:3:-1;b:3:-1:0:0;Reset:1:0", "")]
    [Arguments(false, "throw", "a:2:-1:0:1", "InvalidOperationException")]
    [Arguments(true, "throw", "a:2:-1:0:1", "InvalidOperationException")]
    public async Task ResetRetiresObserversInNativeOrder(bool synchronized, string action, string expected, string error)
    {
        var first = new Row("a", 1);
        var second = new Row("b", SecondValue);
        var source = new ObservableCollection<Row> { first, second };
        var gate = new object();
        if (synchronized)
        {
            BindingOperations.EnableCollectionSynchronization(source, gate);
        }

        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        var log = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => log.Add($"{args.Action}:{view.Count}:{view.CurrentPosition}");
        var calls = 0;
        void Removed(Row row)
        {
            log.Add($"{row.Name}:{view.Count}:{view.CurrentPosition}:{first.Subscribers}:{second.Subscribers}");
            calls++;
            if (calls != 1)
            {
                return;
            }

            PerformNestedAction(action, view, source);
        }

        first.Removed = Removed;
        second.Removed = Removed;
        Exception? failure = null;
        try
        {
            source.Clear();
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        finally
        {
            first.Removed = null;
            second.Removed = null;
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }

        await Assert.That(failure?.GetType().Name ?? string.Empty).IsEqualTo(error);
        await Assert.That(string.Join(';', log)).IsEqualTo(expected);
        await Assert.That(view.Count).IsEqualTo(ExpectedCount(action));
        await Assert.That(second.Subscribers).IsEqualTo(action == "throw" ? 1 : 0);
    }

    /// <summary>A refresh keeps the old current reference when an equal replacement is found.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResetKeepsEqualCurrentItemReference()
    {
        var original = new Row("a", 1);
        var replacement = new Row("a", 1);
        var source = new ResettableRows { original };
        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        source.ReplaceAndReset(replacement);
        await Assert.That(ReferenceEquals(view.CurrentItem, original)).IsTrue();
        await Assert.That(ReferenceEquals(view.GetItemAt(0), replacement)).IsTrue();
        await Assert.That(view.CurrentPosition).IsEqualTo(0);
    }

    /// <summary>An empty live list still publishes the refresh currency cycle on reset.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyResetPublishesCurrencyCycle()
    {
        var source = new ObservableCollection<Row>();
        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        var events = new List<string>();
        view.CurrentChanging += (_, _) => events.Add(ChangingEvent);
        view.CurrentChanged += (_, _) => events.Add("changed");
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => events.Add(args.Action.ToString());
        source.Clear();
        await Assert.That(string.Join(';', events)).IsEqualTo("changing;Reset;changed");
    }

    /// <summary>Reset cancels an edit before invalidating currency and retiring live observers.</summary>
    /// <param name="synchronized">Whether the source is registered for synchronization.</param>
    /// <param name="detach">Whether the first removal callback detaches the view.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task ResetCancelsEditBeforeRetiringObservers(bool synchronized, bool detach)
    {
        var first = new Row("a", 1);
        var second = new Row("b", SecondValue);
        var source = new ObservableCollection<Row> { first, second };
        var gate = new object();
        if (synchronized)
        {
            BindingOperations.EnableCollectionSynchronization(source, gate);
        }

        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        view.EditItem(second);
        var log = new List<string>();
        second.Canceled = () => log.Add($"cancel:{view.Count}:{view.CurrentPosition}:{view.IsEditingItem}");
        view.CurrentChanging += (_, _) => log.Add($"changing:{view.Count}:{view.CurrentPosition}:{view.IsEditingItem}");
        first.Removed = row => LogEditRemoval(row, view, log, detach);
        second.Removed = row => log.Add($"{row.Name}:{view.Count}:{view.CurrentPosition}:{view.IsEditingItem}");
        Exception? failure = null;
        try
        {
            source.Clear();
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        finally
        {
            first.Removed = null;
            second.Removed = null;
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }

        var error = detach && !synchronized ? nameof(NullReferenceException) : string.Empty;
        await Assert.That(failure?.GetType().Name ?? string.Empty).IsEqualTo(error);
        await Assert.That(string.Join(';', log)).IsEqualTo("cancel:2:0:False;changing:2:-1:False;a:2:-1:False;b:2:-1:False");
        await Assert.That(view.Count).IsEqualTo(0);
        await Assert.That(view.IsEditingItem).IsFalse();
        await Assert.That(first.Subscribers + second.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks reentry from the edited item's cancellation callback.</summary>
    /// <param name="synchronized">Whether source synchronization is registered.</param>
    /// <param name="action">The nested action.</param>
    /// <param name="expected">The expected refresh and removal sequence.</param>
    /// <param name="error">The expected exception type name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, "refresh", "changing;a;b;Reset;changing;Reset", "")]
    [Arguments(true, "refresh", "changing;a;b;Reset;changing;Reset", "")]
    [Arguments(false, DetachAction, "changing;a;b", "NullReferenceException")]
    [Arguments(true, DetachAction, "", "ArgumentNullException")]
    public async Task EditCancellationCanReenterReset(bool synchronized, string action, string expected, string error)
    {
        var first = new Row("a", 1);
        var second = new Row("b", SecondValue);
        var source = new ObservableCollection<Row> { first, second };
        var gate = new object();
        if (synchronized)
        {
            BindingOperations.EnableCollectionSynchronization(source, gate);
        }

        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        view.EditItem(second);
        var log = new List<string>();
        first.Removed = row => log.Add(row.Name);
        second.Removed = row => log.Add(row.Name);
        second.Canceled = () => PerformNestedAction(action, view, source);
        view.CurrentChanging += (_, _) => log.Add(ChangingEvent);
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => log.Add(args.Action.ToString());
        Exception? failure = null;
        try
        {
            source.Clear();
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        finally
        {
            first.Removed = null;
            second.Removed = null;
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }

        await Assert.That(failure?.GetType().Name ?? string.Empty).IsEqualTo(error);
        await Assert.That(string.Join(';', log)).IsEqualTo(expected);
        await Assert.That(view.IsEditingItem).IsFalse();
        await Assert.That(view.Count).IsEqualTo(synchronized && action == DetachAction ? SecondValue : 0);
    }

    /// <summary>An add started during edit cancellation remains a pending transaction after reset.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EditCancellationCanStartAnAdd()
    {
        var first = new Row("a", 1);
        var pending = new Row("c", ThirdValue);
        var source = new ObservableCollection<Row> { first };
        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        view.EditItem(first);
        first.Canceled = () => view.AddNewItem(pending);
        source.Clear();
        await Assert.That(view.IsEditingItem).IsFalse();
        await Assert.That(view.IsAddingNew).IsTrue();
        await Assert.That(ReferenceEquals(view.CurrentAddItem, pending)).IsTrue();
        await Assert.That(view.Count).IsEqualTo(1);
    }

    /// <summary>Checks pending-item retirement and reentry during a live reset.</summary>
    /// <param name="synchronized">Whether synchronization is registered.</param>
    /// <param name="retain">Whether the pending item survives the reset.</param>
    /// <param name="action">The action from the first observer removal.</param>
    /// <param name="expected">The native callback sequence.</param>
    /// <param name="error">The expected exception type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, "none", "cancel:2:2:False;changing:2:-1:False;a:2:-1:False;b:2:-1:False;Reset:0:-1:False", "")]
    [Arguments(true, false, "none", "cancel:2:2:False;changing:2:-1:False;a:2:-1:False;b:2:-1:False;Reset:0:-1:False", "")]
    [Arguments(false, false, DetachAction, "cancel:2:2:False;changing:2:-1:False;a:2:-1:False;b:2:-1:False", "NullReferenceException")]
    [Arguments(true, false, DetachAction, "cancel:2:2:False;changing:2:-1:False;a:2:-1:False;b:2:-1:False;Reset:0:-1:False", "")]
    [Arguments(false, true, "none", "changing:3:-1:True;a:3:-1:True;b:3:-1:True;Reset:3:2:True", "")]
    [Arguments(true, true, "none", "changing:3:-1:True;a:3:-1:True;b:3:-1:True;Reset:3:2:True", "")]
    [Arguments(false, true, DetachAction, "changing:3:-1:True;a:3:-1:True;b:3:-1:True", "NullReferenceException")]
    [Arguments(true, true, DetachAction, "changing:3:-1:True;a:3:-1:True;b:3:-1:True;Reset:3:2:True", "")]
    [Arguments(false, true, CancelAction, "changing:3:-1:True;a:3:-1:True;cancel:2:-1:False;Remove:2:-1:False;b:2:-1:False;Reset:2:0:False", "")]
    [Arguments(true, true, CancelAction, "changing:3:-1:True;a:3:-1:True;cancel:2:-1:False;Remove:2:-1:False;b:2:-1:False;Reset:2:0:False", "")]
    public async Task PendingAddResetMatchesNative(bool synchronized, bool retain, string action, string expected, string error)
    {
        var first = new Row("a", 1);
        var second = new Row("b", SecondValue);
        var pending = new Row("c", 0);
        var source = new ResettableRows { first, second };
        var gate = new object();
        if (synchronized)
        {
            BindingOperations.EnableCollectionSynchronization(source, gate);
        }

        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        _ = view.AddNewItem(pending);
        await Assert.That(pending.Subscribers).IsEqualTo(0);
        var log = new List<string>();
        void Record(string name) => log.Add($"{name}:{view.Count}:{view.CurrentPosition}:{view.IsAddingNew}");
        pending.Canceled = () => Record(CancelAction);
        first.Removed = row =>
        {
            Record(row.Name);
            PerformPendingAction(action, view);
        };
        second.Removed = row => Record(row.Name);
        view.CurrentChanging += (_, _) => Record(ChangingEvent);
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => Record(args.Action.ToString());
        Exception? failure;
        try
        {
            failure = CapturePendingReset(source, retain);
        }
        finally
        {
            first.Removed = null;
            second.Removed = null;
            pending.Canceled = null;
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }

        await Assert.That(failure?.GetType().Name ?? string.Empty).IsEqualTo(error);
        await Assert.That(string.Join(';', log)).IsEqualTo(expected);
        await Assert.That(view.IsAddingNew).IsEqualTo(retain && action != CancelAction);
        var observed = retain && !(action == DetachAction && !synchronized) ? 1 : 0;
        await Assert.That(first.Subscribers).IsEqualTo(observed);
        await Assert.That(second.Subscribers).IsEqualTo(observed);
        await Assert.That(pending.Subscribers).IsEqualTo(0);
    }

    /// <summary>Cancels a pending item at its reset source position during observer retirement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReorderedPendingItemCanBeCancelledDuringReset()
    {
        var first = new Row("a", 1);
        var second = new Row("b", SecondValue);
        var pending = new Row("c", 0);
        var source = new ResettableRows { first, second };
        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        _ = view.AddNewItem(pending);
        first.Removed = _ => view.CancelNew();
        source.ReorderAndReset(pending, first, second);
        first.Removed = null;
        await Assert.That(view.IsAddingNew).IsFalse();
        await Assert.That(source.Count).IsEqualTo(SecondValue);
        await Assert.That(ReferenceEquals(view.GetItemAt(0), first)).IsTrue();
        await Assert.That(ReferenceEquals(view.GetItemAt(1), second)).IsTrue();
    }

    /// <summary>An insertion during retirement preserves the reordered pending source position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReorderedPendingItemSurvivesNestedSourceInsertion()
    {
        var first = new Row("a", 1);
        var second = new Row("b", SecondValue);
        var pending = new Row("c", 1);
        var inserted = new Row("d", ThirdValue);
        var source = new ResettableRows { first, second };
        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        _ = view.AddNewItem(pending);
        first.Removed = _ => source.Insert(0, inserted);
        source.ReorderAndReset(pending, first, second);
        first.Removed = null;
        await Assert.That(view.Count).IsEqualTo(ThirdValue + 1);
        await Assert.That(ReferenceEquals(view.GetItemAt(0), first)).IsTrue();
        await Assert.That(ReferenceEquals(view.GetItemAt(1), second)).IsTrue();
        await Assert.That(ReferenceEquals(view.GetItemAt(SecondValue), inserted)).IsTrue();
        await Assert.That(ReferenceEquals(view.GetItemAt(ThirdValue), pending)).IsTrue();
        await Assert.That(ReferenceEquals(view.CurrentItem, pending)).IsTrue();
        view.CancelNew();
        await Assert.That(source.Contains(pending)).IsFalse();
        await Assert.That(source.Count).IsEqualTo(ThirdValue);
    }

    /// <summary>Nested insertion shifts the source slot used by a subsequent cancellation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedInsertionShiftsPendingCancellationSlot()
    {
        var first = new Row("a", 1);
        var second = new Row("b", SecondValue);
        var pending = new Row("c", 1);
        var inserted = new Row("d", ThirdValue);
        var source = new ResettableRows { first, second };
        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        _ = view.AddNewItem(pending);
        first.Removed = _ =>
        {
            source.Insert(0, inserted);
            view.CancelNew();
        };
        source.ReorderAndReset(pending, first, second);
        first.Removed = null;
        await Assert.That(view.IsAddingNew).IsFalse();
        await Assert.That(source.Contains(pending)).IsFalse();
        await Assert.That(view.Count).IsEqualTo(ThirdValue);
        await Assert.That(ReferenceEquals(view.GetItemAt(0), first)).IsTrue();
        await Assert.That(ReferenceEquals(view.GetItemAt(1), second)).IsTrue();
        await Assert.That(ReferenceEquals(view.GetItemAt(SecondValue), inserted)).IsTrue();
        await Assert.That(ReferenceEquals(view.CurrentItem, first)).IsTrue();
    }

    /// <summary>A new add begun during cancellation survives the outer source reset.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PendingCancellationCanStartANewAddDuringReset()
    {
        var first = new Row("a", 1);
        var oldPending = new Row("c", 0);
        var newPending = new Row("d", ThirdValue);
        var source = new ResettableRows { first };
        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        _ = view.AddNewItem(oldPending);
        oldPending.Canceled = () => view.AddNewItem(newPending);
        source.Clear();
        await Assert.That(view.IsAddingNew).IsTrue();
        await Assert.That(ReferenceEquals(view.CurrentAddItem, newPending)).IsTrue();
        await Assert.That(view.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(view.GetItemAt(0), newPending)).IsTrue();
        await Assert.That(ReferenceEquals(view.CurrentItem, newPending)).IsTrue();
        view.CancelNew();
        await Assert.That(view.IsAddingNew).IsFalse();
        await Assert.That(source.Count).IsEqualTo(0);
    }

    /// <summary>WPF selects the first equal source slot when a pending item is reset and cancelled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PendingResetCancellationUsesFirstEqualSourceSlot()
    {
        var first = new Row(EqualName, 1);
        var second = new Row("b", SecondValue);
        var pending = new Row(EqualName, 1);
        var source = new ResettableRows { first, second };
        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        _ = view.AddNewItem(pending);
        var removals = new List<Row>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) =>
        {
            if (args.Action != NotifyCollectionChangedAction.Remove)
            {
                return;
            }

            removals.Add((Row)args.OldItems![0]!);
        };
        first.Removed = _ => view.CancelNew();
        source.ReorderAndReset(first, pending, second);
        first.Removed = null;
        await Assert.That(view.IsAddingNew).IsFalse();
        await Assert.That(source.Count).IsEqualTo(SecondValue);
        await Assert.That(ReferenceEquals(source[0], pending)).IsTrue();
        await Assert.That(ReferenceEquals(view.GetItemAt(0), pending)).IsTrue();
        await Assert.That(ReferenceEquals(view.CurrentItem, first)).IsTrue();
        await Assert.That(removals.Count).IsEqualTo(SecondValue);
        await Assert.That(ReferenceEquals(removals[0], first)).IsTrue();
        await Assert.That(ReferenceEquals(removals[1], pending)).IsTrue();
    }

    /// <summary>Cancellation from Reset publishes the ordinary currency transition.</summary>
    /// <param name="synchronized">Whether synchronization is registered.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ResetCallbackCanCancelPendingItem(bool synchronized)
    {
        var first = new Row("a", 1);
        var second = new Row("b", SecondValue);
        var pending = new Row("c", 0);
        var source = new ResettableRows { first, second };
        var gate = new object();
        if (synchronized)
        {
            BindingOperations.EnableCollectionSynchronization(source, gate);
        }

        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        _ = view.AddNewItem(pending);
        var events = new List<string>();
        view.CurrentChanging += (_, _) => events.Add(ChangingEvent);
        view.CurrentChanged += (_, _) => events.Add("changed");
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) =>
        {
            events.Add(args.Action.ToString());
            if (args.Action != NotifyCollectionChangedAction.Reset)
            {
                return;
            }

            view.CancelNew();
        };
        try
        {
            source.SignalReset();
            await Assert.That(string.Join(';', events)).IsEqualTo("changing;Reset;Remove;changing;changed;changed");
            await Assert.That(ReferenceEquals(view.CurrentItem, second)).IsTrue();
            await Assert.That(view.CurrentPosition).IsEqualTo(1);
            await Assert.That(view.IsAddingNew).IsFalse();
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }
    }

    /// <summary>A nested removal of repeated references publishes removals for the correct occurrences.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EqualPendingResetRemovesRepeatedReferencesInOrder()
    {
        var repeated = new Row(EqualName, 1);
        var pending = new Row(EqualName, 1);
        var source = new ResettableRows { repeated, repeated };
        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        _ = view.AddNewItem(pending);
        var changes = new List<string>();
        var nested = false;
        var cancelled = false;
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) =>
        {
            changes.Add($"{args.Action}:{args.OldStartingIndex}");
            if (args.Action != NotifyCollectionChangedAction.Remove || nested)
            {
                return;
            }

            nested = true;
            source.RemoveAt(0);
        };
        repeated.Removed = _ =>
        {
            if (cancelled)
            {
                return;
            }

            cancelled = true;
            view.CancelNew();
        };
        _ = CapturePendingReset(source, true);
        repeated.Removed = null;
        await Assert.That(changes.Count).IsGreaterThanOrEqualTo(ThirdValue);
        await Assert.That(string.Join(';', changes[0], changes[1], changes[SecondValue])).IsEqualTo("Remove:0;Remove:0;Remove:0");
        await Assert.That(ReferenceEquals(source[0], pending)).IsTrue();
    }

    /// <summary>Nested source changes update the retained old view before reset installs the new source.</summary>
    /// <param name="synchronized">Whether synchronization is registered.</param>
    /// <param name="insert">Whether to insert a new row instead of removing an old one.</param>
    /// <param name="expected">The native collection notification states.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, true, "Add:xabc;Reset:xbdc")]
    [Arguments(true, true, "Add:xabc;Reset:xbdc")]
    [Arguments(false, false, "Remove:ac;Reset:dc")]
    [Arguments(true, false, "Remove:ac;Reset:dc")]
    public async Task NestedChangeUsesRetainedListAfterSilentSourceReplacement(bool synchronized, bool insert, string expected)
    {
        var first = new Row("a", 1);
        var second = new Row("b", SecondValue);
        var pending = new Row("c", ThirdValue);
        var resetOnly = new Row("d", FourthValue);
        var inserted = new Row("x", 0);
        var source = new ResettableRows { first, second };
        var gate = new object();
        if (synchronized)
        {
            BindingOperations.EnableCollectionSynchronization(source, gate);
        }

        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        _ = view.AddNewItem(pending);
        var changes = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => changes.Add($"{args.Action}:{ViewNames(view)}");
        first.Removed = _ => MutateDuringReset(source, second, inserted, insert);
        try
        {
            source.ReorderAndReset(resetOnly, second, pending);
            await Assert.That(string.Join(';', changes)).IsEqualTo(expected);
            await Assert.That(ReferenceEquals(view.CurrentItem, pending)).IsTrue();
            await Assert.That(view.IsAddingNew).IsTrue();
        }
        finally
        {
            first.Removed = null;
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }
    }

    /// <summary>CurrentChanging can mutate the old live list before its observers are retired.</summary>
    /// <param name="synchronized">Whether synchronization is registered.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CurrentChangingInsertionPreservesRetainedObservers(bool synchronized)
    {
        var first = new Row("a", 1);
        var second = new Row("b", SecondValue);
        var pending = new Row("c", ThirdValue);
        var resetOnly = new Row("d", FourthValue);
        var inserted = new Row("x", 0);
        var source = new ResettableRows { first, second };
        var gate = new object();
        if (synchronized)
        {
            BindingOperations.EnableCollectionSynchronization(source, gate);
        }

        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        _ = view.AddNewItem(pending);
        var changes = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => changes.Add($"{args.Action}:{ViewNames(view)}:{view.CurrentPosition}");
        first.Removed = row => changes.Add($"unhook:{row.Name}:{view.CurrentPosition}");
        second.Removed = row => changes.Add($"unhook:{row.Name}:{view.CurrentPosition}");
        inserted.Removed = row => changes.Add($"unhook:{row.Name}:{view.CurrentPosition}");
        var insertedOnce = false;
        view.CurrentChanging += (_, _) => InsertOnceDuringChanging(source, inserted, ref insertedOnce);
        try
        {
            source.ReorderAndReset(resetOnly, second, pending);
            await Assert.That(string.Join(';', changes)).IsEqualTo("unhook:x:-1;Add:xabc:-1;unhook:x:-1;unhook:a:-1;unhook:b:-1;Reset:xbdc:3");
            await Assert.That(ReferenceEquals(view.CurrentItem, pending)).IsTrue();
        }
        finally
        {
            first.Removed = null;
            second.Removed = null;
            inserted.Removed = null;
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }
    }

    /// <summary>New source observers attach after the old live list is cleared.</summary>
    /// <param name="synchronized">Whether source synchronization is registered.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RebuiltObserverCallbacksSeeOnlyPendingDecoration(bool synchronized)
    {
        var first = new Row("a", 1);
        var second = new Row("b", SecondValue);
        var pending = new Row("c", ThirdValue);
        var resetOnly = new Row("d", FourthValue);
        var source = new ResettableRows { first, second };
        var gate = new object();
        if (synchronized)
        {
            BindingOperations.EnableCollectionSynchronization(source, gate);
        }

        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        _ = view.AddNewItem(pending);
        var changes = new List<string>();
        second.Added = row => changes.Add($"hook:{row.Name}:{ViewNames(view)}:{view.CurrentPosition}");
        resetOnly.Added = row => changes.Add($"hook:{row.Name}:{ViewNames(view)}:{view.CurrentPosition}");
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => changes.Add($"{args.Action}:{ViewNames(view)}:{view.CurrentPosition}");
        try
        {
            source.ReorderAndReset(resetOnly, second, pending);
            await Assert.That(string.Join(';', changes)).IsEqualTo("hook:d:c:-1;hook:b:c:-1;Reset:bdc:2");
        }
        finally
        {
            second.Added = null;
            resetOnly.Added = null;
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }
    }

    /// <summary>A nested replacement uses native observer and collection notification ordering.</summary>
    /// <param name="synchronized">Whether synchronization is registered.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CurrentChangingReplacementPreservesNativeObserverSequence(bool synchronized)
    {
        var first = new Row("a", 1);
        var second = new Row("b", SecondValue);
        var pending = new Row("c", ThirdValue);
        var resetOnly = new Row("d", FourthValue);
        var replacement = new Row("x", 0);
        var source = new ResettableRows { first, second };
        var gate = new object();
        if (synchronized)
        {
            BindingOperations.EnableCollectionSynchronization(source, gate);
        }

        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
        view.IsLiveSorting = true;
        _ = view.AddNewItem(pending);
        var changes = new List<string>();
        replacement.Added = row => changes.Add($"hook:{row.Name}:{ViewNames(view)}");
        replacement.Removed = row => changes.Add($"unhook:{row.Name}:{ViewNames(view)}");
        first.Removed = row => changes.Add($"unhook:{row.Name}:{ViewNames(view)}");
        second.Removed = row => changes.Add($"unhook:{row.Name}:{ViewNames(view)}");
        resetOnly.Added = row => changes.Add($"hook:{row.Name}:{ViewNames(view)}");
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => changes.Add($"{args.Action}:{ViewNames(view)}");
        var replaced = false;
        view.CurrentChanging += (_, _) => ReplaceOnceDuringChanging(source, replacement, ref replaced);
        try
        {
            source.ReorderAndReset(resetOnly, second, pending);
            await Assert.That(string.Join(';', changes)).IsEqualTo("hook:x:abc;unhook:x:abc;unhook:b:bac;hook:x:bac;Remove:xac;Add:xac;unhook:x:xac;unhook:a:xac;hook:d:c;hook:x:c;Reset:xdc");
        }
        finally
        {
            first.Removed = null;
            second.Removed = null;
            replacement.Added = null;
            replacement.Removed = null;
            resetOnly.Added = null;
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }
    }

    /// <summary>Returns the names currently exposed by a collection view.</summary>
    /// <param name="view">The view to inspect.</param>
    /// <returns>The concatenated names.</returns>
    private static string ViewNames(ListCollectionView view)
    {
        var names = new List<string>();
        for (var index = 0; index < view.Count; index++)
        {
            names.Add(((Row)view.GetItemAt(index)).Name);
        }

        return string.Concat(names);
    }

    /// <summary>Inserts one row from a potentially reentrant currency callback.</summary>
    /// <param name="source">The source collection.</param>
    /// <param name="row">The row to insert.</param>
    /// <param name="inserted">Whether insertion has already occurred.</param>
    private static void InsertOnceDuringChanging(ResettableRows source, Row row, ref bool inserted)
    {
        if (inserted)
        {
            return;
        }

        inserted = true;
        source.Insert(0, row);
    }

    /// <summary>Replaces the second source row once during a currency callback.</summary>
    /// <param name="source">The source collection.</param>
    /// <param name="row">The replacement row.</param>
    /// <param name="replaced">Whether replacement has already occurred.</param>
    private static void ReplaceOnceDuringChanging(ResettableRows source, Row row, ref bool replaced)
    {
        if (replaced)
        {
            return;
        }

        replaced = true;
        source[1] = row;
    }

    /// <summary>Applies the source operation requested during retirement.</summary>
    /// <param name="source">The source collection.</param>
    /// <param name="second">The old row to remove.</param>
    /// <param name="inserted">The new row to insert.</param>
    /// <param name="insert">Whether insertion is requested.</param>
    private static void MutateDuringReset(ResettableRows source, Row second, Row inserted, bool insert)
    {
        if (insert)
        {
            source.Insert(0, inserted);
        }
        else
        {
            _ = source.Remove(second);
        }
    }

    /// <summary>Raises the requested reset and captures its exception.</summary>
    /// <param name="source">The source collection.</param>
    /// <param name="retain">Whether to retain the source items.</param>
    /// <returns>The exception, if any.</returns>
    private static Exception? CapturePendingReset(ResettableRows source, bool retain)
    {
        try
        {
            if (retain)
            {
                source.SignalReset();
            }
            else
            {
                source.Clear();
            }

            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Invokes a nested operation during pending observer retirement.</summary>
    /// <param name="action">The nested operation.</param>
    /// <param name="view">The view being refreshed.</param>
    private static void PerformPendingAction(string action, ListCollectionView view)
    {
        if (action == DetachAction)
        {
            view.DetachFromSourceCollection();
        }
        else if (action == CancelAction)
        {
            view.CancelNew();
        }
    }

    /// <summary>Records an edit-reset removal and optionally detaches the view.</summary>
    /// <param name="row">The retired item.</param>
    /// <param name="view">The live view.</param>
    /// <param name="log">The observed events.</param>
    /// <param name="detach">Whether to detach.</param>
    private static void LogEditRemoval(Row row, ListCollectionView view, List<string> log, bool detach)
    {
        log.Add($"{row.Name}:{view.Count}:{view.CurrentPosition}:{view.IsEditingItem}");
        if (!detach)
        {
            return;
        }

        view.DetachFromSourceCollection();
    }

    /// <summary>Runs the operation requested by the first removal callback.</summary>
    /// <param name="action">The operation name.</param>
    /// <param name="view">The view being refreshed.</param>
    /// <param name="source">The source collection.</param>
    private static void PerformNestedAction(string action, ListCollectionView view, ObservableCollection<Row> source)
    {
        if (action == DetachAction)
        {
            view.DetachFromSourceCollection();
        }
        else if (action == "refresh")
        {
            view.Refresh();
        }
        else if (action == "add")
        {
            source.Add(new("c", ThirdValue));
        }
        else if (action == "throw")
        {
            throw new InvalidOperationException("callback");
        }
    }

    /// <summary>Gets the native final view size for a nested operation.</summary>
    /// <param name="action">The operation name.</param>
    /// <returns>The expected size.</returns>
    private static int ExpectedCount(string action) => action switch { "throw" => SecondValue, "add" => 1, _ => 0 };

    /// <summary>Replaces one item and raises a source reset.</summary>
    private sealed class ResettableRows : ObservableCollection<Row>
    {
        /// <summary>Raises a reset without changing the source.</summary>
        public void SignalReset() => OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));

        /// <summary>Reorders the items without incremental notifications and raises reset.</summary>
        /// <param name="rows">The replacement order.</param>
        public void ReorderAndReset(params Row[] rows)
        {
            Items.Clear();
            foreach (var row in rows)
            {
                Items.Add(row);
            }

            SignalReset();
        }

        /// <summary>Replaces the first item before notifying listeners of a reset.</summary>
        /// <param name="row">The replacement.</param>
        public void ReplaceAndReset(Row row)
        {
            Items[0] = row;
            OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
        }
    }

    /// <summary>Reports property observer removal to the test.</summary>
    /// <param name="name">The row identifier.</param>
    /// <param name="value">The sorting value.</param>
    private sealed class Row(string name, int value) : INotifyPropertyChanged, IEditableObject
    {
        /// <summary>The installed handlers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                _handlers += value;
                Added?.Invoke(this);
            }
            remove
            {
                _handlers -= value;
                Removed?.Invoke(this);
            }
        }

        /// <summary>Gets the row identifier.</summary>
        public string Name { get; } = name;

        /// <summary>Gets the sorting value.</summary>
        public int Value { get; } = value;

        /// <summary>Gets the number of installed handlers.</summary>
        public int Subscribers => _handlers?.GetInvocationList().Length ?? 0;

        /// <summary>Gets or sets the removal callback.</summary>
        public Action<Row>? Removed { get; set; }

        /// <summary>Gets or sets the subscription callback.</summary>
        public Action<Row>? Added { get; set; }

        /// <summary>Gets or sets the edit-cancellation callback.</summary>
        public Action? Canceled { get; set; }

        /// <inheritdoc/>
        public void BeginEdit()
        {
        }

        /// <inheritdoc/>
        public void CancelEdit() => Canceled?.Invoke();

        /// <inheritdoc/>
        public void EndEdit()
        {
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is Row row && Name == row.Name;

        /// <inheritdoc/>
        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Name);
    }
}
