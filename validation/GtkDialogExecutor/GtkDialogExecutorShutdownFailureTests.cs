// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;
using Executor = Microsoft.Win32.GtkDialogExecutor;

namespace RPF.GtkDialogExecutorValidation;

/// <summary>Verifies preservation of independent shutdown failures.</summary>
public sealed class GtkDialogExecutorShutdownFailureTests
{
    /// <summary>The number of independent shutdown failure stages.</summary>
    private const int FailureCount = 2;

    /// <summary>The upper bound for cross-thread operations.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Publication and worker failures remain visible without duplicating one exception.</summary>
    /// <param name="sharedFailure">Whether both shutdown stages throw the same exception.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShutdownPreservesPublicationAndWorkerFailures(bool sharedFailure)
    {
        var publicationFailure = new InvalidOperationException("shutdown publication failure");
        var workerFailure = sharedFailure ? publicationFailure : new InvalidOperationException("shutdown worker failure");
        using var release = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var executor = Executor.Start(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            dispatcher.Hooks.OperationPosted += (_, args) =>
            {
                if (args.Operation.Priority != DispatcherPriority.Send)
                {
                    return;
                }

                throw publicationFailure;
            };
            dispatcher.ShutdownFinished += (_, _) => throw workerFailure;
        });
        var blocking = executor.InvokeAsync(() =>
        {
            entered.SetResult();
            return release.Wait(Timeout);
        });
        Task? shutdown = null;
        try
        {
            await entered.Task.WaitAsync(Timeout);
            shutdown = executor.DisposeAsync().AsTask();
            await Assert.That(shutdown.IsCompleted).IsFalse();
        }
        finally
        {
            release.Set();
        }

        var unblocked = await blocking.WaitAsync(Timeout);
        await Assert.That(unblocked).IsTrue();
        Exception? observed = null;
        try
        {
            await (shutdown ?? executor.DisposeAsync().AsTask()).WaitAsync(Timeout);
        }
        catch (Exception exception)
        {
            observed = exception;
        }

        await AssertFailuresAsync(observed, publicationFailure, workerFailure);
    }

    /// <summary>Checks that each distinct shutdown failure is reported once.</summary>
    /// <param name="observed">The reported shutdown failure.</param>
    /// <param name="publicationFailure">The expected publication failure.</param>
    /// <param name="workerFailure">The expected worker failure.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertFailuresAsync(Exception? observed, Exception publicationFailure, Exception workerFailure)
    {
        if (ReferenceEquals(publicationFailure, workerFailure))
        {
            await Assert.That(observed).IsSameReferenceAs(publicationFailure);
        }
        else
        {
            var aggregate = observed as AggregateException;
            await Assert.That(aggregate).IsNotNull();
            await Assert.That(aggregate!.InnerExceptions.Count).IsEqualTo(FailureCount);
            await Assert.That(aggregate.InnerExceptions[0]).IsSameReferenceAs(publicationFailure);
            await Assert.That(aggregate.InnerExceptions[1]).IsSameReferenceAs(workerFailure);
        }
    }
}
