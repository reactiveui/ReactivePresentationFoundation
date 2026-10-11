// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Native WPF synchronized source cancellation reentry observations.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveGroupingCancellationReentryTests
{
    /// <summary>Tests cancellation during a direct add or during replay of one queued add.</summary>
    /// <param name="queued">Whether the add is made by a worker thread.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CancelNewFromAddNotificationMatchesNative(bool queued)
    {
        var scenario = new Scenario();
        BindingOperations.EnableCollectionSynchronization(scenario.Source, scenario.Gate);
        try
        {
            scenario.Prepare();
            scenario.Add(queued);
            var beforePump = Names(scenario.View);
            Pump();
            await scenario.AssertResults(queued, beforePump);
        }
        finally
        {
            BindingOperations.DisableCollectionSynchronization(scenario.Source);
        }
    }

    /// <summary>Gets the ordered row names.</summary>
    /// <param name="items">The items to inspect.</param>
    /// <returns>A comma-separated snapshot.</returns>
    private static string Names(System.Collections.IEnumerable items)
    {
        var names = new List<string>();
        foreach (Row row in items)
        {
            names.Add(row.Name);
        }

        return string.Join(",", names);
    }

    /// <summary>Drains dispatcher work posted before application idle.</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>A constructible row for the add transaction.</summary>
    public sealed class Row
    {
        /// <summary>Gets or sets the row identity.</summary>
        public string Name { get; set; } = "new";
    }

    /// <summary>Tracks the transaction and its notifications.</summary>
    private sealed class Scenario
    {
        /// <summary>Records the notifications in order.</summary>
        private readonly List<string> _events = [];

        /// <summary>The collection synchronization lock.</summary>
        private readonly object _gate = new();

        /// <summary>Indicates whether notification handling is enabled.</summary>
        private bool _armed;

        /// <summary>Indicates whether cancellation was attempted.</summary>
        private bool _attempted;

        /// <summary>The exception from cancellation, if any.</summary>
        private Exception? _cancellationError;

        /// <summary>The exception from the worker, if any.</summary>
        private Exception? _workerError;

        /// <summary>Gets the synchronized source.</summary>
        public ObservableCollection<Row> Source { get; } = [new() { Name = "A" }];

        /// <summary>Gets the synchronization gate.</summary>
        public object Gate => _gate;

        /// <summary>Gets the view under test.</summary>
        public ListCollectionView View { get; private set; } = null!;

        /// <summary>Starts an add transaction and observes subsequent notifications.</summary>
        public void Prepare()
        {
            View = (ListCollectionView)CollectionViewSource.GetDefaultView(Source);
            Source.CollectionChanged += (_, args) => _events.Add($"source:{args.Action}:{ItemName(args)}");
            ((INotifyCollectionChanged)View).CollectionChanged += OnViewChanged;
            View.CurrentChanging += (_, _) => _events.Add("current:changing");
            View.CurrentChanged += (_, _) => _events.Add("current:changed");
            var pending = (Row)View.AddNew();
            pending.Name = "N";
            _events.Clear();
            _armed = true;
        }

        /// <summary>Adds a row directly or from a worker thread.</summary>
        /// <param name="queued">Whether to add on a worker thread.</param>
        public void Add(bool queued)
        {
            if (!queued)
            {
                AddRow();
                return;
            }

            var worker = new Thread(() =>
            {
                try
                {
                    AddRow();
                }
                catch (Exception error)
                {
                    _workerError = error;
                }
            });
            worker.Start();
            worker.Join();
        }

        /// <summary>Checks the transaction outcome and notification ordering.</summary>
        /// <param name="queued">Whether the row was added on a worker thread.</param>
        /// <param name="beforePump">The view snapshot before dispatching.</param>
        /// <returns>The assertion task.</returns>
        public async Task AssertResults(bool queued, string beforePump)
        {
            var afterPump = Names(View);
            var sourceItems = Names(Source);
            var notifications = string.Join(";", _events);
            var adding = View.IsAddingNew;
            var current = (View.CurrentItem as Row)?.Name;
            var currentPosition = View.CurrentPosition;

            await Assert.That(_workerError).IsNull();
            await Assert.That(_attempted).IsTrue();
            await Assert.That(_cancellationError is InvalidOperationException).IsEqualTo(!queued);
            await Assert.That(beforePump).IsEqualTo(queued ? "A,N" : "A,B,N");
            await Assert.That(afterPump).IsEqualTo(queued ? "A,B" : "A,B,N");
            await Assert.That(sourceItems).IsEqualTo(queued ? "A,B" : "A,N,B");
            await Assert.That(adding).IsEqualTo(!queued);
            await Assert.That(current).IsEqualTo(queued ? "B" : "N");
            await Assert.That(currentPosition).IsEqualTo(1);
            await Assert.That(notifications).IsEqualTo(queued
                ? "source:Add:B;view:Add:B;view:Remove:N;current:changing;current:changed;source:Remove:N"
                : "view:Add:B;source:Add:B");
        }

        /// <summary>Gets the row name in a collection notification.</summary>
        /// <param name="args">The collection notification.</param>
        /// <returns>The added or removed row name.</returns>
        private static string? ItemName(NotifyCollectionChangedEventArgs args) =>
            ((args.NewItems?[0] ?? args.OldItems?[0]) as Row)?.Name;

        /// <summary>Adds a row under the synchronization gate.</summary>
        private void AddRow()
        {
            lock (_gate)
            {
                Source.Add(new Row { Name = "B" });
            }
        }

        /// <summary>Attempts cancellation on the first armed notification.</summary>
        /// <param name="sender">The notification sender.</param>
        /// <param name="args">The notification details.</param>
        private void OnViewChanged(object? sender, NotifyCollectionChangedEventArgs args)
        {
            _events.Add($"view:{args.Action}:{ItemName(args)}");
            if (!_armed || _attempted)
            {
                return;
            }

            _attempted = true;
            try
            {
                View.CancelNew();
            }
            catch (Exception error)
            {
                _cancellationError = error;
            }
        }
    }
}
