// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks pending live-filter resets against native WPF.</summary>
public sealed partial class ListCollectionViewDetachedLiveShapingTests
{
    /// <summary>Compares observer and collection ordering during a pending reset.</summary>
    /// <param name="synchronized">Whether source synchronization is registered.</param>
    /// <param name="retain">Whether the pending item survives the reset.</param>
    /// <param name="action">The nested operation during the first removal.</param>
    /// <param name="expected">The native callback trace.</param>
    /// <param name="error">The native exception type, or empty.</param>
    /// <param name="hiddenSubscriptions">The filtered row's final subscription count.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, "none", "changing:a:-1:False;unhook:a:a:-1:False;Reset::-1:False", "", 1)]
    [Arguments(true, false, "none", "changing:a:-1:False;unhook:a:a:-1:False;Reset::-1:False", "", 1)]
    [Arguments(false, true, "none", "changing:ac:-1:True;unhook:a:ac:-1:True;Reset:ac:1:True", "", 1)]
    [Arguments(true, true, "none", "changing:ac:-1:True;unhook:a:ac:-1:True;Reset:ac:1:True", "", 1)]
    [Arguments(false, true, "add", "changing:ac:-1:True;unhook:a:ac:-1:True;Add:adc:-1:True;unhook:d:adc:-1:True;Reset:adc:2:True", "", 1)]
    [Arguments(true, true, "add", "changing:ac:-1:True;unhook:a:ac:-1:True;Add:adc:-1:True;unhook:d:adc:-1:True;Reset:adc:2:True", "", 1)]
    [Arguments(false, true, "remove", "changing:ac:-1:True;unhook:a:ac:-1:True;unhook:b:ac:-1:True;Reset:ac:1:True", "", 0)]
    [Arguments(true, true, "remove", "changing:ac:-1:True;unhook:a:ac:-1:True;unhook:b:ac:-1:True;Reset:ac:1:True", "", 0)]
    [Arguments(false, true, "replace", "changing:ac:-1:True;unhook:a:ac:-1:True;Replace:dc:-1:True;Reset:dc:1:True", "", 1)]
    [Arguments(true, true, "replace", "changing:ac:-1:True;unhook:a:ac:-1:True;Replace:dc:-1:True;Reset:dc:1:True", "", 1)]
    [Arguments(false, true, "detach", "changing:ac:-1:True;unhook:a:ac:-1:True", "NullReferenceException", 1)]
    [Arguments(true, true, "detach", "changing:ac:-1:True;unhook:a:ac:-1:True;Reset:ac:1:True", "", 1)]
    public async Task PendingLiveFilterResetMatchesNative(bool synchronized, bool retain, string action, string expected, string error, int hiddenSubscriptions)
    {
        var visible = new Row("a", 1);
        var hidden = new Row("b", SecondValue);
        var pending = new Row("c", 1);
        var added = new Row("d", 1);
        var source = new FilterResetRows { visible, hidden };
        var gate = new object();
        if (synchronized)
        {
            BindingOperations.EnableCollectionSynchronization(source, gate);
        }

        var view = new ListCollectionView(source);
        Configure(view, FilterMode);
        _ = view.AddNewItem(pending);
        var events = new List<string>();
        void Record(string name) => events.Add($"{name}:{Names(view)}:{view.CurrentPosition}:{view.IsAddingNew}");
        var invoked = false;
        visible.Removed = row =>
        {
            Record($"unhook:{row.Name}");
            ApplyFilterResetAction(action, source, view, hidden, added, ref invoked);
        };
        hidden.Removed = row => Record($"unhook:{row.Name}");
        added.Removed = row => Record($"unhook:{row.Name}");
        view.CurrentChanging += (_, _) => Record("changing");
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => Record(args.Action.ToString());
        try
        {
            var failure = Capture(() => ResetFilterSource(source, retain));
            await Assert.That(failure?.GetType().Name ?? string.Empty).IsEqualTo(error);
            await Assert.That(string.Join(';', events)).IsEqualTo(expected);
            await Assert.That(hidden.Subscribers).IsEqualTo(hiddenSubscriptions);
            await Assert.That(pending.Subscribers).IsEqualTo(0);
        }
        finally
        {
            visible.Removed = null;
            hidden.Removed = null;
            added.Removed = null;
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }
    }

    /// <summary>A filtered item retained weakly after clear can rejoin the active live view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearedFilteredObservationIsReusedWhenItemReturns()
    {
        var hidden = new Row("b", SecondValue);
        var source = new FilterResetRows { new("a", 1), hidden };
        var view = new ListCollectionView(source);
        Configure(view, FilterMode);
        _ = view.AddNewItem(new Row("c", 1));
        source.Clear();
        hidden.Value = 1;
        view.Dispatcher.Pump();
        await Assert.That(Names(view)).IsEqualTo(string.Empty);
        await Assert.That(hidden.Subscribers).IsEqualTo(1);
        hidden.Value = SecondValue;
        source.Add(hidden);
        await Assert.That(hidden.Subscribers).IsEqualTo(1);
        hidden.Value = 1;
        view.Dispatcher.Pump();
        await Assert.That(Names(view)).IsEqualTo("b");
        hidden.Value = SecondValue;
        view.Dispatcher.Pump();
        _ = source.Remove(hidden);
        await Assert.That(hidden.Subscribers).IsEqualTo(1);
    }

    /// <summary>Neither side of a cleared filtered observation roots the other.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "The WPF weak-observation contract requires bounded forced collection in this lifetime test.")]
    public async Task ClearedFilteredObservationDoesNotRootItemOrView()
    {
        var (view, weakItem) = CreateClearedFilterView();
        var hidden = new Row("b", SecondValue);
        var weakView = CreateAbandonedFilterView(hidden);
        for (var pass = 0; pass < MaximumCollections && (weakItem.IsAlive || weakView.IsAlive); pass++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        await Assert.That(weakItem.IsAlive).IsFalse();
        await Assert.That(weakView.IsAlive).IsFalse();
        GC.KeepAlive(view);
        GC.KeepAlive(hidden);
    }

    /// <summary>Creates a live view with only a weak reference to its cleared item.</summary>
    /// <returns>The retained view and weak item.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (ListCollectionView View, WeakReference Item) CreateClearedFilterView()
    {
        var hidden = new Row("b", SecondValue);
        var source = new FilterResetRows { hidden };
        var view = new ListCollectionView(source);
        Configure(view, FilterMode);
        _ = view.AddNewItem(new Row("c", 1));
        source.Clear();
        return (view, new(hidden));
    }

    /// <summary>Creates an abandoned view while the caller retains its cleared item.</summary>
    /// <param name="hidden">The item retained by the caller.</param>
    /// <returns>The weak view reference.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateAbandonedFilterView(Row hidden)
    {
        var source = new FilterResetRows { hidden };
        var view = new ListCollectionView(source);
        Configure(view, FilterMode);
        _ = view.AddNewItem(new Row("c", 1));
        source.Clear();
        return new(view);
    }

    /// <summary>Applies the requested reentrant action once.</summary>
    /// <param name="action">The operation name.</param>
    /// <param name="source">The source collection.</param>
    /// <param name="view">The view.</param>
    /// <param name="hidden">The filtered row.</param>
    /// <param name="added">The new visible row.</param>
    /// <param name="invoked">Whether the callback has already acted.</param>
    private static void ApplyFilterResetAction(string action, FilterResetRows source, ListCollectionView view, Row hidden, Row added, ref bool invoked)
    {
        if (invoked)
        {
            return;
        }

        invoked = true;
        if (action == "add")
        {
            source.Add(added);
        }
        else if (action == "remove")
        {
            _ = source.Remove(hidden);
        }
        else if (action == "replace")
        {
            source[0] = added;
        }
        else if (action == "detach")
        {
            view.DetachFromSourceCollection();
        }
    }

    /// <summary>Raises a reset after optionally clearing the source.</summary>
    /// <param name="source">The source collection.</param>
    /// <param name="retain">Whether to retain its contents.</param>
    private static void ResetFilterSource(FilterResetRows source, bool retain)
    {
        if (retain)
        {
            source.SignalReset();
        }
        else
        {
            source.Clear();
        }
    }

    /// <summary>A source that can raise reset without changing its items.</summary>
    private sealed class FilterResetRows : ObservableCollection<Row>
    {
        /// <summary>Raises a reset for the current contents.</summary>
        public void SignalReset() => OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
    }
}
