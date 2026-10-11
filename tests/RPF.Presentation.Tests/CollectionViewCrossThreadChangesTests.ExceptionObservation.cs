// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Checks exception ownership during cross-thread collection replay.</summary>
public sealed partial class CollectionViewCrossThreadChangesTests
{
    /// <summary>A failed private replay is routed once and its task failure is observed.</summary>
    /// <param name="handled">Whether the dispatcher handles the replay failure.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReplayFailureIsRoutedWithoutAnUnobservedTaskException(bool handled)
    {
        var expected = new InvalidOperationException("replay failure");
        var result = RunFailingReplay(expected, handled);
        var observed = TaskFailureObservation.IsObserved(result.Task!);
        var failure = result.Task!.Exception?.InnerException;
        await Assert.That(result.WorkerFailure).IsNull();
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(observed).IsTrue();
        await Assert.That(result.Routed).IsEqualTo(1);
        await Assert.That(result.Propagated).IsSameReferenceAs(handled ? null : expected);
    }

    /// <summary>Runs a failing worker notification without consuming the private replay task.</summary>
    /// <param name="expected">The replay failure.</param>
    /// <param name="handled">Whether the dispatcher handles the failure.</param>
    /// <returns>The task reference, route count, propagated failure and worker failure.</returns>
    private static (Task? Task, int Routed, Exception? Propagated, Exception? WorkerFailure) RunFailingReplay(Exception expected, bool handled)
    {
        var source = new ObservableCollection<object>();
        var gate = new object();
        BindingOperations.EnableCollectionSynchronization(source, gate);
        var view = new ListCollectionView(source);
        var dispatcher = view.Dispatcher;
        Task? task = null;
        var routed = 0;
        void Posted(object? _, DispatcherHookEventArgs args) => task = args.Operation.Task;
        void Unhandled(object _, DispatcherUnhandledExceptionEventArgs args)
        {
            if (!ReferenceEquals(args.Exception, expected))
            {
                return;
            }

            routed++;
            args.Handled = handled;
        }

        dispatcher.Hooks.OperationPosted += Posted;
        dispatcher.UnhandledException += Unhandled;
        ((INotifyCollectionChanged)view).CollectionChanged += (_, _) => throw expected;
        try
        {
            var workerFailure = RunWorker(() =>
            {
                lock (gate)
                {
                    source.Add(WorkerItem);
                }
            });
            var propagated = Capture(dispatcher.Pump);
            return (task, routed, propagated, workerFailure);
        }
        finally
        {
            dispatcher.Hooks.OperationPosted -= Posted;
            dispatcher.UnhandledException -= Unhandled;
            view.DetachFromSourceCollection();
            BindingOperations.DisableCollectionSynchronization(source);
        }
    }
}
