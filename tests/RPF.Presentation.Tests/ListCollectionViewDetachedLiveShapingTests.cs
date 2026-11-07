// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks live item changes after a collection view is detached from its source.</summary>
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed partial class ListCollectionViewDetachedLiveShapingTests
{
    /// <summary>The second value and filtering threshold.</summary>
    private const int SecondValue = 2;

    /// <summary>The maximum number of collection attempts in the lifetime test.</summary>
    private const int MaximumCollections = 3;

    /// <summary>Names the live-sorting mode.</summary>
    private const string SortMode = "sort";

    /// <summary>Bounds the source worker.</summary>
    private static readonly TimeSpan WorkerTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Matches native item observation and restoration after detachment.</summary>
    /// <param name="mode">The enabled live-shaping mode.</param>
    /// <param name="synchronized">Whether the source has a synchronization registration.</param>
    /// <param name="error">The expected exception type name, or an empty string.</param>
    /// <param name="items">The expected projected item order.</param>
    /// <param name="events">The expected collection notifications.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(SortMode, false, "", "ba", "Move:0:1")]
    [Arguments(SortMode, true, "", "ba", "Move:0:1")]
    [Arguments("filter", false, "NullReferenceException", "a", "")]
    [Arguments("filter", true, "", "ab", "Add:1:-1")]
    [Arguments("group", false, "", "ab", "Add:2:-1;Remove:-1:1")]
    [Arguments("group", true, "", "ab", "Add:2:-1;Remove:-1:1")]
    public async Task DetachedViewRetainsLiveItemBehavior(string mode, bool synchronized, string error, string items, string events)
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
        Configure(view, mode);
        var changes = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => changes.Add($"{args.Action}:{args.NewStartingIndex}:{args.OldStartingIndex}");
        try
        {
            await Assert.That(first.Subscribers).IsEqualTo(1);
            await Assert.That(second.Subscribers).IsEqualTo(1);
            view.DetachFromSourceCollection();
            var failure = Capture(() =>
            {
                second.Value = 0;
                view.Dispatcher.Pump();
            });
            await Assert.That(failure?.GetType().Name ?? string.Empty).IsEqualTo(error);
            await Assert.That(first.Subscribers).IsEqualTo(1);
            await Assert.That(second.Subscribers).IsEqualTo(1);
            await Assert.That(Names(view)).IsEqualTo(items);
            await Assert.That(string.Join(';', changes)).IsEqualTo(events);
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }
    }

    /// <summary>A live-sort change already queued at detach is still restored.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PendingLiveSortIsRestoredAfterDetach()
    {
        var first = new Row("a", 1);
        var second = new Row("b", SecondValue);
        var source = new ObservableCollection<Row> { first, second };
        var view = new ListCollectionView(source);
        Configure(view, SortMode);
        var changes = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => changes.Add($"{args.Action}:{args.NewStartingIndex}:{args.OldStartingIndex}");
        second.Value = 0;
        view.DetachFromSourceCollection();
        view.Dispatcher.Pump();
        await Assert.That(first.Subscribers).IsEqualTo(1);
        await Assert.That(second.Subscribers).IsEqualTo(1);
        await Assert.That(Names(view)).IsEqualTo("ba");
        await Assert.That(string.Join(';', changes)).IsEqualTo("Move:0:1");
    }

    /// <summary>An accepted insertion continues to participate in live sorting after callback detachment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QueuedInsertionRetainsLiveObservationAfterDetach()
    {
        var first = new Row("a", 1);
        var second = new Row("b", SecondValue);
        var source = new ObservableCollection<Row> { first };
        var gate = new object();
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        Configure(view, SortMode);
        var changes = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => changes.Add($"{args.Action}:{args.NewStartingIndex}:{args.OldStartingIndex}");
        ((INotifyPropertyChanged)view).PropertyChanged += (_, args) =>
        {
            if (args.PropertyName != nameof(ListCollectionView.CanAddNew))
            {
                return;
            }

            view.DetachFromSourceCollection();
        };
        try
        {
            Exception? failure = null;
            var worker = new Thread(() => failure = Capture(() =>
            {
                lock (gate)
                {
                    source.Add(second);
                }
            })) { IsBackground = true };
            worker.Start();
            if (!worker.Join(WorkerTimeout))
            {
                throw new TimeoutException("The source worker did not finish.");
            }

            view.Dispatcher.Pump();
            second.Value = 0;
            view.Dispatcher.Pump();
            await Assert.That(failure).IsNull();
            await Assert.That(first.Subscribers).IsEqualTo(1);
            await Assert.That(second.Subscribers).IsEqualTo(1);
            await Assert.That(Names(view)).IsEqualTo("ba");
            await Assert.That(string.Join(';', changes)).IsEqualTo("Add:1:-1;Move:0:1");
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }
    }

    /// <summary>Retained item observations do not keep an abandoned detached view alive.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "WPF detachment must permit collection of the view; this lifetime test requires bounded forced collection.")]
    public async Task DetachedLiveObservationsDoNotRootTheView()
    {
        var row = new Row("a", 1);
        var source = new ObservableCollection<Row> { row };
        var weakView = CreateDetachedLiveView(source);
        for (var pass = 0; pass < MaximumCollections && weakView.IsAlive; pass++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        var alive = weakView.IsAlive;
        row.Value = SecondValue;
        GC.KeepAlive(source);
        await Assert.That(alive).IsFalse();
        await Assert.That(row.Subscribers).IsEqualTo(0);
    }

    /// <summary>Creates a weakly held detached live view without retaining it on the caller's stack.</summary>
    /// <param name="source">The source held by the caller.</param>
    /// <returns>The weak view reference.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateDetachedLiveView(ObservableCollection<Row> source)
    {
        var view = new ListCollectionView(source);
        Configure(view, SortMode);
        view.DetachFromSourceCollection();
        return new(view);
    }

    /// <summary>Configures one native live-shaping mode.</summary>
    /// <param name="view">The collection view.</param>
    /// <param name="mode">The mode name.</param>
    private static void Configure(ListCollectionView view, string mode)
    {
        if (mode == SortMode)
        {
            view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
            view.IsLiveSorting = true;
        }
        else if (mode == "filter")
        {
            view.Filter = static item => ((Row)item).Value < SecondValue;
            view.LiveFilteringProperties.Add(nameof(Row.Value));
            view.IsLiveFiltering = true;
        }
        else
        {
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Value)));
            view.IsLiveGrouping = true;
        }
    }

    /// <summary>Captures a callback exception.</summary>
    /// <param name="action">The callback.</param>
    /// <returns>The exception or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Reads the projected row names.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The names in order.</returns>
    private static string Names(ListCollectionView view)
    {
        var names = new List<string>();
        for (var index = 0; index < view.Count; index++)
        {
            names.Add(((Row)view.GetItemAt(index)).Name);
        }

        return string.Concat(names);
    }

    /// <summary>A row that reports its active notification subscribers.</summary>
    /// <param name="name">The row name.</param>
    /// <param name="value">The initial sort value.</param>
    private sealed class Row(string name, int value) : INotifyPropertyChanged
    {
        /// <summary>The active event handlers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add => _handlers += value;
            remove
            {
                _handlers -= value;
                Removed?.Invoke(this);
            }
        }

        /// <summary>Gets or sets the observer-removal callback.</summary>
        public Action<Row>? Removed { get; set; }

        /// <summary>Gets the row name.</summary>
        public string Name { get; } = name;

        /// <summary>Gets or sets the live value.</summary>
        public int Value
        {
            get => field;
            set
            {
                field = value;
                _handlers?.Invoke(this, new(nameof(Value)));
            }
        } = value;

        /// <summary>Gets the active handler count.</summary>
        public int Subscribers => _handlers?.GetInvocationList().Length ?? 0;
    }
}
