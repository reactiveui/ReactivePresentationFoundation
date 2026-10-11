// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks that removed source occurrences do not remain owned by pending live grouping work.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveGroupDebtLifecycleTests
{
    /// <summary>The second initial sort key and remaining row count.</summary>
    private const int SecondKey = 2;

    /// <summary>The third initial sort key.</summary>
    private const int ThirdKey = 3;

    /// <summary>The first changed sort key.</summary>
    private const int ChangedKey = 4;

    /// <summary>The callback's changed sort key.</summary>
    private const int CallbackKey = 5;

    /// <summary>Removal releases pending grouping work without publishing a later regrouping.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemovedPendingGroupChangeDoesNotRetainRow()
    {
        var (view, removed, events) = RemovePendingGroupChange();
        Collect();
        var retainedBeforePump = removed.IsAlive;
        var beforePump = string.Join('|', events);
        Pump();
        var afterPump = string.Join('|', events);

        await Assert.That(retainedBeforePump).IsFalse();
        await Assert.That(beforePump).IsEqualTo("Remove:b:1>-1");
        await Assert.That(afterPump).IsEqualTo(beforePump);
        await Assert.That(view.Count).IsEqualTo(1);
        GC.KeepAlive(view);
    }

    /// <summary>A failed reentrant sort must not retain grouping work for a later removed row.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemovedGroupChangeAfterFailedSortCallbackDoesNotRetainRow()
    {
        var (view, removed, events, failed) = RemoveAfterFailedSort();
        Collect();
        var retainedBeforePump = removed.IsAlive;
        var beforePump = string.Join('|', events);
        Pump();
        var afterPump = string.Join('|', events);

        await Assert.That(failed).IsTrue();
        await Assert.That(retainedBeforePump).IsFalse();
        await Assert.That(beforePump).IsEqualTo("Move:a:0>2|Remove:b:0>-1");
        await Assert.That(afterPump).IsEqualTo(beforePump);
        await Assert.That(view.Count).IsEqualTo(SecondKey);
        GC.KeepAlive(view);
    }

    /// <summary>Captures and removes a dirty row before the dispatcher processes it.</summary>
    /// <returns>The retained view, weak row and event log.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (ListCollectionView View, WeakReference Removed, List<string> Events) RemovePendingGroupChange()
    {
        var a = new Row("a", 1);
        var b = new Row("b", SecondKey);
        var source = new ObservableCollection<Row> { a, b };
        var view = CreateView(source, false);
        var events = RecordEvents(view);
        b.Group = "H";
        var removed = new WeakReference(b);
        _ = source.Remove(b);
        return (view, removed, events);
    }

    /// <summary>Creates sparse sort reentry, then removes the row dirtied by the callback.</summary>
    /// <returns>The retained view, weak row, event log and failure flag.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (ListCollectionView View, WeakReference Removed, List<string> Events, bool Failed) RemoveAfterFailedSort()
    {
        var a = new Row("a", 1);
        var b = new Row("b", SecondKey);
        var c = new Row("c", ThirdKey);
        var source = new ObservableCollection<Row> { a, b, c };
        var view = CreateView(source, true);
        var events = RecordEvents(view);
        var leaf = (CollectionViewGroup)view.Groups![0]!;
        var changed = false;
        NotifyCollectionChangedEventHandler handler = (_, args) =>
        {
            if (args.Action != NotifyCollectionChangedAction.Move || changed)
            {
                return;
            }

            changed = true;
            b.Key = CallbackKey;
            b.Group = "H";
        };
        ((INotifyCollectionChanged)leaf.Items).CollectionChanged += handler;
        a.Key = ChangedKey;
        var failed = false;
        try
        {
            Pump();
        }
        catch (InvalidOperationException)
        {
            failed = true;
        }
        finally
        {
            ((INotifyCollectionChanged)leaf.Items).CollectionChanged -= handler;
        }

        var removed = new WeakReference(b);
        _ = source.Remove(b);
        return (view, removed, events, failed);
    }

    /// <summary>Creates a view with observable grouping and optional sorting.</summary>
    /// <param name="source">The observable rows.</param>
    /// <param name="sorted">Whether live sorting is enabled.</param>
    /// <returns>The configured view.</returns>
    private static ListCollectionView CreateView(ObservableCollection<Row> source, bool sorted)
    {
        var view = new ListCollectionView(source);
        if (sorted)
        {
            view.SortDescriptions.Add(new(nameof(Row.Key), ListSortDirection.Ascending));
        }

        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        view.LiveGroupingProperties.Add(nameof(Row.Group));
        view.IsLiveGrouping = true;
        view.IsLiveSorting = sorted;
        return view;
    }

    /// <summary>Records only value snapshots so the event log does not keep rows alive.</summary>
    /// <param name="view">The view to observe.</param>
    /// <returns>The recorded notifications.</returns>
    private static List<string> RecordEvents(ListCollectionView view)
    {
        var events = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) =>
            events.Add($"{args.Action}:{((Row)(args.NewItems ?? args.OldItems!)![0]!).Name}:{args.OldStartingIndex}>{args.NewStartingIndex}");
        return events;
    }

    /// <summary>Forces collection after the setup stack no longer owns the removed row.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1021", Justification = "This lifetime regression must observe collection while the view remains alive.")]
    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Processes queued dispatcher work.</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>A row with observable sort and group keys.</summary>
    /// <param name="name">The stable identity.</param>
    /// <param name="key">The initial sort key.</param>
    private sealed class Row(string name, int key) : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the stable identity.</summary>
        public string Name { get; } = name;

        /// <summary>Gets or sets the sort key.</summary>
        public int Key
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Key)));
            }
        } = key;

        /// <summary>Gets or sets the group key.</summary>
        public string Group
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Group)));
            }
        } = "G";
    }
}
