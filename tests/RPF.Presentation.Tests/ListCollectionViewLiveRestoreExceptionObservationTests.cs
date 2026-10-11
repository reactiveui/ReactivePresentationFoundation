// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Checks exception ownership for queued live-shaping restoration.</summary>
[NotInParallel]
public sealed class ListCollectionViewLiveRestoreExceptionObservationTests
{
    /// <summary>A failing private restore keeps dispatcher routing and exposes its fault without leaking it.</summary>
    /// <param name="handled">Whether the dispatcher handles the failure.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RestoreFailureIsObservedAndRetainsItsPublicTask(bool handled)
    {
        var expected = new InvalidOperationException("live restoration failure");
        const int SecondKey = 2;
        const int MovedKey = 3;
        var first = new Row(1);
        var view = new ListCollectionView(new ObservableCollection<Row> { first, new(SecondKey) }) { CustomSort = new RowComparer() };
        view.LiveSortingProperties.Add(nameof(Row.Key));
        view.IsLiveSorting = true;
        var dispatcher = view.Dispatcher;
        Task? task = null;
        Exception? routed = null;
        Exception? propagated = null;
        var routeCount = 0;
        void Posted(object? _, DispatcherHookEventArgs args) => task = args.Operation.Task;
        void Unhandled(object _, DispatcherUnhandledExceptionEventArgs args)
        {
            routed = args.Exception;
            routeCount++;
            args.Handled = handled;
        }

        dispatcher.Hooks.OperationPosted += Posted;
        dispatcher.UnhandledException += Unhandled;
        ((INotifyCollectionChanged)view).CollectionChanged += (_, _) => throw expected;
        try
        {
            first.Key = MovedKey;
            try
            {
                dispatcher.Pump();
            }
            catch (Exception error)
            {
                propagated = error;
            }
        }
        finally
        {
            dispatcher.Hooks.OperationPosted -= Posted;
            dispatcher.UnhandledException -= Unhandled;
        }

        await Assert.That(task).IsNotNull();
        var observed = TaskFailureObservation.IsObserved(task!);
        var taskFailure = task!.Exception;
        await Assert.That(observed).IsTrue();
        await Assert.That(task.IsFaulted).IsTrue();
        await Assert.That(taskFailure!.InnerException).IsSameReferenceAs(expected);
        await Assert.That(routed).IsSameReferenceAs(expected);
        await Assert.That(routeCount).IsEqualTo(1);
        await Assert.That(propagated).IsSameReferenceAs(handled ? null : expected);
    }

    /// <summary>Compares rows by their current keys.</summary>
    private sealed class RowComparer : IComparer
    {
        /// <inheritdoc/>
        public int Compare(object? x, object? y) => ((Row)x!).Key.CompareTo(((Row)y!).Key);
    }

    /// <summary>Provides a live sorting key.</summary>
    /// <param name="key">The initial key.</param>
    private sealed class Row(int key) : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the sorting key.</summary>
        public int Key
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Key)));
            }
        } = key;
    }
}
