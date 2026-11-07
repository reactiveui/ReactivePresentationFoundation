// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks source notifications resumed after a nested reset or refresh.</summary>
public sealed partial class ListCollectionViewShadowReentrancyTests
{
    /// <summary>Names the insertion case.</summary>
    private const string InsertAction = "insert";

    /// <summary>Names the detachment callback.</summary>
    private const string DetachAction = "detach";

    /// <summary>Preserves WPF's outer notification after a nested source reset or view refresh.</summary>
    /// <param name="head">The queued source notification.</param>
    /// <param name="nested">The action run in the capability callback.</param>
    /// <param name="error">The expected exception type name, or an empty string.</param>
    /// <param name="calls">The number of capability callbacks.</param>
    /// <param name="sourceCount">The final source count.</param>
    /// <param name="items">The expected reference identities in the view.</param>
    /// <param name="events">The expected collection notifications.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("replace", "clear", "ArgumentOutOfRangeException", 2, 0, "", "Reset:-1:-1")]
    [Arguments(InsertAction, "clear", "", 2, 0, "N", "Reset:-1:-1;Add:0:-1")]
    [Arguments("append", "clear", "ArgumentOutOfRangeException", 2, 0, "", "Reset:-1:-1")]
    [Arguments("reset", "clear", "", 2, 0, "", "Reset:-1:-1;Reset:-1:-1")]
    [Arguments("replace", "refresh", "", 1, 1, "N", "Reset:-1:-1;Replace:0:0")]
    [Arguments(InsertAction, "refresh", "", 1, 2, "NNO", "Reset:-1:-1;Add:0:-1")]
    [Arguments("append", "refresh", "", 1, 2, "ONN", "Reset:-1:-1;Add:1:-1")]
    [Arguments("reset", "refresh", "", 1, 0, "", "Reset:-1:-1;Reset:-1:-1")]
    [Arguments("replace", DetachAction, "", 1, 1, "N", "Replace:0:0")]
    [Arguments(InsertAction, DetachAction, "", 1, 2, "NO", "Add:0:-1")]
    [Arguments("append", DetachAction, "", 1, 2, "ON", "Add:1:-1")]
    [Arguments("reset", DetachAction, "ArgumentNullException", 1, 0, "O", "")]
    public async Task CapabilityCallbackRetainsClaimedNotification(string head, string nested, string error, int calls, int sourceCount, string items, string events)
    {
        var scenario = new ResetScenario(head, nested);
        try
        {
            var workerFailure = RunWorker(scenario.MutateSource);
            var replayFailure = Capture(scenario.View.Dispatcher.Pump);
            await Assert.That(workerFailure).IsNull();
            await Assert.That(replayFailure?.GetType().Name ?? string.Empty).IsEqualTo(error);
            await Assert.That(scenario.Calls).IsEqualTo(calls);
            await Assert.That(scenario.Source.Count).IsEqualTo(sourceCount);
            await Assert.That(scenario.ViewItems()).IsEqualTo(items);
            await Assert.That(string.Join(';', scenario.Events)).IsEqualTo(events);
            if (nested == DetachAction)
            {
                await Assert.That((object?)scenario.View.SourceCollection).IsNull();
            }

            if (head == "replace" && nested == "refresh")
            {
                await Assert.That(scenario.OldItem).IsSameReferenceAs(scenario.Original);
            }
        }
        finally
        {
            scenario.View.DetachFromSourceCollection();
            BindingOperations.DisableCollectionSynchronization(scenario.Source);
        }
    }

    /// <summary>A nested clear discards the unprocessed tail but retains the notification already executing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedClearCancelsTheTailAndContinuesTheClaimedInsert()
    {
        const int expectedCalls = 2;
        var scenario = new ResetScenario(InsertAction, "clear", tail: true);
        try
        {
            var failure = RunWorker(scenario.MutateSource);
            scenario.View.Dispatcher.Pump();
            scenario.View.Dispatcher.Pump();
            await Assert.That(failure).IsNull();
            await Assert.That(scenario.Calls).IsEqualTo(expectedCalls);
            await Assert.That(scenario.Source.Count).IsEqualTo(0);
            await Assert.That(scenario.ViewItems()).IsEqualTo("N");
            await Assert.That(string.Join(';', scenario.Events)).IsEqualTo("Reset:-1:-1;Add:0:-1");
        }
        finally
        {
            scenario.View.DetachFromSourceCollection();
            BindingOperations.DisableCollectionSynchronization(scenario.Source);
        }
    }

    /// <summary>Detachment retains already queued changes but ignores subsequent source mutations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedDetachContinuesTheClaimedInsertAndQueuedTail()
    {
        const int expectedCalls = 2;
        var scenario = new ResetScenario(InsertAction, DetachAction, tail: true);
        try
        {
            var failure = RunWorker(scenario.MutateSource);
            scenario.View.Dispatcher.Pump();
            scenario.Source.Add(new ListCollectionViewItemConstructorParityTests.Constructible());
            scenario.View.Dispatcher.Pump();
            await Assert.That(failure).IsNull();
            await Assert.That(scenario.Calls).IsEqualTo(expectedCalls);
            await Assert.That((object?)scenario.View.SourceCollection).IsNull();
            await Assert.That(scenario.ViewItems()).IsEqualTo("NOT");
            await Assert.That(string.Join(';', scenario.Events)).IsEqualTo("Add:0:-1;Add:2:-1");
        }
        finally
        {
            scenario.View.DetachFromSourceCollection();
            BindingOperations.DisableCollectionSynchronization(scenario.Source);
        }
    }

    /// <summary>Detached list operations observe the released WPF source reference.</summary>
    /// <param name="synchronized">Whether the source has a synchronization registration.</param>
    /// <param name="refreshError">The native refresh exception type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, nameof(NullReferenceException))]
    [Arguments(true, "ArgumentNullException")]
    public async Task DetachedListOperationsObserveReleasedSource(bool synchronized, string refreshError)
    {
        var source = new ObservableCollection<object> { new ListCollectionViewItemConstructorParityTests.Constructible() };
        var gate = new object();
        if (synchronized)
        {
            BindingOperations.EnableCollectionSynchronization(source, gate);
        }

        var view = new ListCollectionView(source);
        try
        {
            view.DetachFromSourceCollection();
            await Assert.That((object?)view.SourceCollection).IsNull();
            await Assert.That(Capture(() => _ = view.CanAddNewItem)?.GetType().Name).IsEqualTo(nameof(NullReferenceException));
            await Assert.That(Capture(() => _ = view.CanRemove)?.GetType().Name).IsEqualTo(nameof(NullReferenceException));
            await Assert.That(Capture(() => view.AddNewItem(new()))?.GetType().Name).IsEqualTo(nameof(NullReferenceException));
            var refreshFailure = Capture(view.Refresh);
            await Assert.That(refreshFailure?.GetType().Name).IsEqualTo(refreshError);
            if (synchronized)
            {
                await Assert.That(((ArgumentNullException)refreshFailure!).ParamName).IsEqualTo("c");
            }
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }
    }

    /// <summary>Runs a queued source change and a nested capability callback.</summary>
    private sealed class ResetScenario
    {
        /// <summary>The synchronization gate.</summary>
        private readonly object _gate = new();

        /// <summary>The queued source action.</summary>
        private readonly string _head;

        /// <summary>The nested callback action.</summary>
        private readonly string _nested;

        /// <summary>Whether to queue another insertion after the first change.</summary>
        private readonly bool _tail;

        /// <summary>The initial source occurrence.</summary>
        private readonly object _original = new ListCollectionViewItemConstructorParityTests.Constructible();

        /// <summary>The queued replacement or insertion.</summary>
        private readonly object _newItem = new ListCollectionViewItemConstructorParityTests.NoDefault(0);

        /// <summary>The extra queued insertion.</summary>
        private readonly object _tailItem = new ListCollectionViewItemConstructorParityTests.Constructible();

        /// <summary>Initializes a new instance of the <see cref="ResetScenario"/> class.</summary>
        /// <param name="head">The queued change.</param>
        /// <param name="nested">The nested callback action.</param>
        /// <param name="tail">Whether to queue an additional change.</param>
        internal ResetScenario(string head, string nested, bool tail = false)
        {
            _head = head;
            _nested = nested;
            _tail = tail;
            Source = [_original];
            BindingOperations.EnableCollectionSynchronization(Source, _gate);
            View = new(Source);
            ((INotifyCollectionChanged)View).CollectionChanged += OnCollectionChanged;
            ((INotifyPropertyChanged)View).PropertyChanged += OnPropertyChanged;
        }

        /// <summary>Gets the synchronized source.</summary>
        internal ObservableCollection<object> Source { get; }

        /// <summary>Gets the source view.</summary>
        internal ListCollectionView View { get; }

        /// <summary>Gets the observed collection notifications.</summary>
        internal List<string> Events { get; } = [];

        /// <summary>Gets the number of capability notifications.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the original source item.</summary>
        internal object Original => _original;

        /// <summary>Gets the last replacement's old item.</summary>
        internal object? OldItem { get; private set; }

        /// <summary>Raises the queued change on a physical worker.</summary>
        internal void MutateSource()
        {
            lock (_gate)
            {
                if (_head == "replace")
                {
                    Source[0] = _newItem;
                }
                else if (_head == InsertAction)
                {
                    Source.Insert(0, _newItem);
                }
                else if (_head == "append")
                {
                    Source.Add(_newItem);
                }
                else
                {
                    Source.Clear();
                }

                if (_tail)
                {
                    Source.Add(_tailItem);
                }
            }
        }

        /// <summary>Records the actual references visible in the view.</summary>
        /// <returns>The occurrence labels.</returns>
        internal string ViewItems()
        {
            var labels = new List<string>();
            for (var index = 0; index < View.Count; index++)
            {
                labels.Add(Label(View.GetItemAt(index)));
            }

            return string.Concat(labels);
        }

        /// <summary>Maps a source occurrence to its identity label.</summary>
        /// <param name="item">The projected item.</param>
        /// <returns>The occurrence label.</returns>
        private string Label(object item)
        {
            if (ReferenceEquals(item, _newItem))
            {
                return "N";
            }

            return ReferenceEquals(item, _tailItem) ? "T" : "O";
        }

        /// <summary>Records a collection notification and its original replacement payload.</summary>
        /// <param name="sender">The view.</param>
        /// <param name="args">The change.</param>
        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
        {
            _ = sender;
            Events.Add($"{args.Action}:{args.NewStartingIndex}:{args.OldStartingIndex}");
            if (args.Action != NotifyCollectionChangedAction.Replace)
            {
                return;
            }

            OldItem = args.OldItems?[0];
        }

        /// <summary>Performs the configured reentrant action on the first capability notification.</summary>
        /// <param name="sender">The view.</param>
        /// <param name="args">The changed property.</param>
        private void OnPropertyChanged(object? sender, PropertyChangedEventArgs args)
        {
            _ = sender;
            if (args.PropertyName != nameof(ListCollectionView.CanAddNew))
            {
                return;
            }

            Calls++;
            if (Calls != 1)
            {
                return;
            }

            if (_nested == "clear")
            {
                Source.Clear();
                return;
            }

            if (_nested == DetachAction)
            {
                View.DetachFromSourceCollection();
                return;
            }

            View.Refresh();
        }
    }
}
