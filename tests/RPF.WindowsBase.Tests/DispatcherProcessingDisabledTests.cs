// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises processing suppression without running unrelated dispatcher suites.</summary>
public sealed class DispatcherProcessingDisabledTests
{
    /// <summary>Bounds isolated owner and foreign thread completion.</summary>
    private static readonly TimeSpan ThreadTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Verifies public value behavior for default, active and disposed scopes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ValuesCompareByOwnerAndDisposeRepeatedly()
    {
        var checks = new List<bool>();
        RunOnOwner(() =>
        {
            DispatcherProcessingDisabled empty = default;
            var emptyCopy = empty;
            checks.Add(empty.Equals(emptyCopy));
            checks.Add(empty == emptyCopy);
            checks.Add(empty == emptyCopy);
            checks.Add(!empty.Equals(null!));
            checks.Add(!empty.Equals("other"));
            checks.Add(empty.GetHashCode() == emptyCopy.GetHashCode());
            empty.Dispose();
            empty.Dispose();
            var dispatcher = Dispatcher.CurrentDispatcher;
            var first = dispatcher.DisableProcessing();
            var second = dispatcher.DisableProcessing();
            var otherDispatcher = new Dispatcher();
            var third = otherDispatcher.DisableProcessing();
            checks.Add(first == second);
            checks.Add(first.Equals(second));
            checks.Add(first.GetHashCode() == second.GetHashCode());
            checks.Add(first != third);
            checks.Add(first != empty);
            checks.Add(empty != first);
            third.Dispose();
            first.Dispose();
            checks.Add(first == empty);
            checks.Add(first.GetHashCode() == empty.GetHashCode());
            first.Dispose();
            second.Dispose();
            dispatcher.Pump();
        });
        await Assert.That(checks.TrueForAll(static result => result)).IsTrue();
    }

    /// <summary>Retains queued work across nested scopes and copied token disposal.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CopiesReleaseOnceAndNestedScopesRetainQueue()
    {
        var calls = new List<string>();
        RunOnOwner(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var outer = dispatcher.DisableProcessing();
            var copy = outer;
            var inner = dispatcher.DisableProcessing();
            var operation = dispatcher.InvokeAsync(() => calls.Add("queued"));
            ExpectInvalid(dispatcher.Pump);
            ExpectInvalid(static () => Dispatcher.PushFrame(new DispatcherFrame { Continue = false }));
            ExpectInvalid(() => operation.Wait(TimeSpan.FromMilliseconds(1)));
            Require(operation.Wait(TimeSpan.Zero) == DispatcherOperationStatus.Pending);
            Require(operation.Status == DispatcherOperationStatus.Pending);
            outer.Dispose();
            copy.Dispose();
            copy.Dispose();
            ExpectInvalid(dispatcher.Pump);
            inner.Dispose();
            dispatcher.Pump();
            Require(operation.Status == DispatcherOperationStatus.Completed);
            using var after = dispatcher.DisableProcessing();
            Require(operation.Wait() == DispatcherOperationStatus.Completed);
            var aborted = dispatcher.InvokeAsync(() => calls.Add("aborted"));
            Require(aborted.Abort());
            Require(aborted.Wait() == DispatcherOperationStatus.Aborted);
            after.Dispose();
            var frame = new DispatcherFrame { Continue = false };
            Dispatcher.PushFrame(frame);
        });
        await Assert.That(calls).IsEquivalentTo(["queued"]);
    }

    /// <summary>Requires the owner for scope acquisition and disposal without consuming failed releases.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ForeignThreadCannotAcquireOrRelease()
    {
        var rejected = 0;
        RunOnOwner(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var scope = dispatcher.DisableProcessing();
            var foreignCopy = scope;
            Exception? workerError = null;
            var worker = new Thread(() =>
            {
                try
                {
                    ExpectInvalid(() => dispatcher.DisableProcessing());
                    _ = Interlocked.Increment(ref rejected);
                    ExpectInvalid(foreignCopy.Dispose);
                    _ = Interlocked.Increment(ref rejected);
                    DispatcherProcessingDisabled empty = default;
                    empty.Dispose();
                }
                catch (Exception exception)
                {
                    workerError = exception;
                }
            }) { IsBackground = true };
            worker.Start();
            Require(worker.Join(ThreadTimeout));
            if (workerError is not null)
            {
                ExceptionDispatchInfo.Capture(workerError).Throw();
            }

            ExpectInvalid(dispatcher.Pump);
            scope.Dispose();
            foreignCopy.Dispose();
            dispatcher.Pump();
        });
        const int expectedRejections = 2;
        await Assert.That(rejected).IsEqualTo(expectedRejections);
    }

    /// <summary>Allows enqueue and shutdown cleanup during suppression and restores reentrant pumping.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SuppressionPreservesShutdownAndPumpReentry()
    {
        var calls = 0;
        RunOnOwner(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            _ = dispatcher.BeginInvoke(() =>
            {
                using (dispatcher.DisableProcessing())
                {
                    _ = dispatcher.BeginInvoke(() => calls++);
                    ExpectInvalid(dispatcher.Pump);
                }

                dispatcher.Pump();
            });
            dispatcher.Pump();
            Require(calls == 1);
            using var scope = dispatcher.DisableProcessing();
            var pending = dispatcher.InvokeAsync(() => calls++);
            dispatcher.InvokeShutdown();
            Require(dispatcher.HasShutdownFinished);
            Require(pending.Status == DispatcherOperationStatus.Aborted);
            Require(pending.Wait() == DispatcherOperationStatus.Aborted);
            scope.Dispose();
            dispatcher.Pump();
            using var afterShutdown = dispatcher.DisableProcessing();
            ExpectInvalid(dispatcher.Pump);
            afterShutdown.Dispose();
        });
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Stops an active processing loop when a callback retains a suppression scope.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RetainedCallbackScopeStopsSubsequentDispatch()
    {
        var calls = 0;
        RunOnOwner(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            DispatcherProcessingDisabled retained = default;
            _ = dispatcher.BeginInvoke(() => retained = dispatcher.DisableProcessing());
            var pending = dispatcher.BeginInvoke(() => calls++);
            ExpectInvalid(dispatcher.Pump);
            Require(pending.Status == DispatcherOperationStatus.Pending);
            retained.Dispose();
            dispatcher.Pump();
            Require(calls == 1);

            var frame = new DispatcherFrame();
            _ = dispatcher.BeginInvoke(() => retained = dispatcher.DisableProcessing());
            pending = dispatcher.BeginInvoke(() =>
            {
                calls++;
                frame.Continue = false;
            });
            ExpectInvalid(() => Dispatcher.PushFrame(frame));
            Require(pending.Status == DispatcherOperationStatus.Pending);
            retained.Dispose();
            Dispatcher.PushFrame(frame);
            const int afterFrame = 2;
            Require(calls == afterFrame);

            _ = dispatcher.BeginInvoke(() => retained = dispatcher.DisableProcessing());
            pending = dispatcher.BeginInvoke(() => calls++);
            ExpectInvalid(() => pending.Wait());
            Require(pending.Status == DispatcherOperationStatus.Pending);
            retained.Dispose();
            Require(pending.Wait() == DispatcherOperationStatus.Completed);
        });
        const int expectedCalls = 3;
        await Assert.That(calls).IsEqualTo(expectedCalls);
    }

    /// <summary>Checks an invariant inside an isolated owner-thread callback.</summary>
    /// <param name="result">Whether the invariant holds.</param>
    private static void Require(bool result)
    {
        if (result)
        {
            return;
        }

        throw new InvalidOperationException("A processing suppression assertion failed.");
    }

    /// <summary>Requires a processing or access rejection from an action.</summary>
    /// <param name="action">The action expected to throw.</param>
    private static void ExpectInvalid(Action action)
    {
        try
        {
            action();
        }
        catch (InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException("Expected a processing suppression rejection.");
    }

    /// <summary>Runs dispatcher work on a fresh owner thread and propagates failures.</summary>
    /// <param name="action">The isolated owner-thread scenario.</param>
    private static void RunOnOwner(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                error = exception;
            }
        }) { IsBackground = true };
        thread.Start();
        Require(thread.Join(ThreadTimeout));
        if (error is null)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(error).Throw();
    }
}
