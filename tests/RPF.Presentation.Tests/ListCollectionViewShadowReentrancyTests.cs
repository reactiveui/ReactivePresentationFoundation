// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks synchronized constructor callbacks that mutate a source during replay.</summary>
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed partial class ListCollectionViewShadowReentrancyTests
{
    /// <summary>Bounds the source worker.</summary>
    private static readonly TimeSpan WorkerTimeout = TimeSpan.FromSeconds(5);

    /// <summary>A nested add uses the live index against the current replay shadow.</summary>
    /// <param name="backlog">Whether another queued addition makes the live index invalid.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedAddUsesTheCurrentShadow(bool backlog)
    {
        const int expectedCount = 2;
        var gate = new object();
        var original = new ListCollectionViewItemConstructorParityTests.Constructible();
        var added = new ListCollectionViewItemConstructorParityTests.Constructible();
        var source = new ObservableCollection<object> { original };
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        var events = new List<string>();
        var calls = 0;
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => events.Add($"{args.Action}:{args.NewStartingIndex}:{args.OldStartingIndex}");
        ((INotifyPropertyChanged)view).PropertyChanged += (_, args) =>
        {
            if (args.PropertyName != nameof(ListCollectionView.CanAddNew))
            {
                return;
            }

            calls++;
            if (calls != 1)
            {
                return;
            }

            _ = view.AddNewItem(added);
        };
        try
        {
            var failure = RunWorker(() => MutateSource(source, gate, backlog));
            var replayFailure = Capture(view.Dispatcher.Pump);
            await Assert.That(failure).IsNull();
            if (backlog)
            {
                const int expectedSourceCount = 3;
                await Assert.That(replayFailure?.GetType()).IsEqualTo(typeof(ArgumentOutOfRangeException));
                await Assert.That(events.Count).IsEqualTo(0);
                await Assert.That(source.Count).IsEqualTo(expectedSourceCount);
                await Assert.That(view.Count).IsEqualTo(1);
                return;
            }

            await Assert.That(replayFailure).IsNull();
            await Assert.That(string.Join(';', events)).IsEqualTo("Add:1:-1;Add:0:-1;Remove:-1:0");
            await Assert.That(calls).IsEqualTo(expectedCount);
            await Assert.That(source.Count).IsEqualTo(expectedCount);
            await Assert.That(view.Count).IsEqualTo(expectedCount);
            await Assert.That(view.Contains(original)).IsTrue();
            await Assert.That(view.Contains(added)).IsTrue();
            await Assert.That(view.CurrentAddItem).IsSameReferenceAs(added);
        }
        finally
        {
            view.DetachFromSourceCollection();
            BindingOperations.DisableCollectionSynchronization(source);
        }
    }

    /// <summary>Queues an insertion and removal, optionally followed by another insertion.</summary>
    /// <param name="source">The synchronized source.</param>
    /// <param name="gate">The synchronization gate.</param>
    /// <param name="backlog">Whether to add a further item.</param>
    private static void MutateSource(ObservableCollection<object> source, object gate, bool backlog)
    {
        lock (gate)
        {
            source.Insert(0, new ListCollectionViewItemConstructorParityTests.NoDefault(0));
            source.RemoveAt(0);
            if (backlog)
            {
                source.Add(new ListCollectionViewItemConstructorParityTests.Constructible());
            }
        }
    }

    /// <summary>Runs a source mutation on a physical worker thread.</summary>
    /// <param name="action">The mutation.</param>
    /// <returns>The captured failure, if any.</returns>
    private static Exception? RunWorker(Action action)
    {
        Exception? failure = null;
        var worker = new Thread(() => failure = Capture(action)) { IsBackground = true };
        worker.Start();
        if (!worker.Join(WorkerTimeout))
        {
            throw new TimeoutException("The source worker did not finish.");
        }

        return failure;
    }

    /// <summary>Captures a callback failure without changing its type.</summary>
    /// <param name="action">The callback.</param>
    /// <returns>The failure, if any.</returns>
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
}
