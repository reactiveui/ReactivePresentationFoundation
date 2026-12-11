// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using OperationsDashboard.App;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises the showcase worker with real caller and application dispatchers, without a chooser.</summary>
public sealed class FolderDialogCallerTests
{
    /// <summary>The bounded wait for real thread completion.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    /// <summary>Shutdown requested before readiness reaches the dispatcher once it starts.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LateDispatcherReadinessStillReceivesShutdown()
    {
        var ready = new TaskCompletionSource<Dispatcher>(TaskCreationOptions.RunContinuationsAsynchronously);
        var stopped = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var shutdown = RequestShutdownAsync(ready.Task);
        await Assert.That(shutdown.IsCompleted).IsFalse();
        var thread = new Thread(() => RunDispatcher(ready, stopped)) { IsBackground = true };
        thread.Start();
        var postError = await shutdown.WaitAsync(Deadline);
        var threadError = await stopped.Task.WaitAsync(Deadline);
        await Assert.That(thread.Join(Deadline)).IsTrue();
        var dispatcher = await ready.Task;
        await Assert.That(dispatcher.HasShutdownFinished).IsTrue();
        await Assert.That(postError).IsNull();
        await Assert.That(threadError).IsNull();
    }

    /// <summary>A missed join deadline is reported while preserving the original failure.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task JoinTimeoutRetainsPrimaryFailure()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            entered.Set();
            release.Wait();
        }) { IsBackground = true };
        thread.Start();
        var primary = new InvalidOperationException("injected primary failure");
        var errors = new List<Exception> { primary };
        try
        {
            await Assert.That(entered.Wait(Deadline)).IsTrue();
            JoinThread(thread, "Blocked", errors, TimeSpan.Zero);
        }
        finally
        {
            release.Set();
            await Assert.That(thread.Join(Deadline)).IsTrue();
        }

        const int expectedErrors = 2;
        await Assert.That(errors.Count).IsEqualTo(expectedErrors);
        await Assert.That(errors[1] is TimeoutException).IsTrue();
        AggregateException? aggregate = null;
        try
        {
            ThrowErrors(errors);
        }
        catch (AggregateException exception)
        {
            aggregate = exception;
        }

        await Assert.That(aggregate is not null).IsTrue();
        await Assert.That(ReferenceEquals(aggregate?.InnerExceptions[0], primary)).IsTrue();
        await Assert.That(ReferenceEquals(aggregate?.InnerExceptions[1], errors[1])).IsTrue();
    }

    /// <summary>A return value cannot hide an exception thrown while releasing caller resources.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisposalFailureOverridesSuccessfulWorkStatus()
    {
        var expected = new IOException("injected journal disposal failure");
        Exception? observed = null;
        var completion = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var errors = new List<Exception>();
        Thread? caller = null;
        await CaptureAsync(
            async () =>
            {
                caller = FolderDialogCaller.Start(
                    () =>
                    {
                        using var stream = new FailingFlushStream(expected);
                        using var resource = new StreamWriter(stream);
                        return 0;
                    },
                    error => observed = error,
                    completion.SetResult);
                var status = await completion.Task.WaitAsync(Deadline);
                await Assert.That(caller.Join(Deadline)).IsTrue();
                await Assert.That(status).IsEqualTo(1);
                await Assert.That(ReferenceEquals(observed, expected)).IsTrue();
            },
            errors);
        JoinThread(caller, "Caller", errors);
        ThrowErrors(errors);
    }

    /// <summary>Caller work runs without a loop and posts completion to another running dispatcher.</summary>
    /// <param name="finished">Whether shutdown must finish before the action.</param>
    /// <param name="fail">Whether work throws after observing the caller.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task RealCallerLifecyclePostsCompletionToApplicationDispatcher(bool finished, bool fail)
    {
        var ready = new TaskCompletionSource<Dispatcher>(TaskCreationOptions.RunContinuationsAsynchronously);
        var stopped = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var applicationThread = new Thread(() => RunDispatcher(ready, stopped))
        {
            IsBackground = true,
            Name = "Showcase lifecycle test app dispatcher"
        };
        Thread? caller = null;
        var started = false;
        var errors = new List<Exception>();
        await CaptureAsync(
            async () =>
            {
                applicationThread.Start();
                started = true;
                var applicationDispatcher = await ready.Task.WaitAsync(Deadline);
                var observation = new CallerObservation(applicationDispatcher, finished, fail);
                caller = FolderDialogCaller.Start(observation.Work, observation.RecordFailure, observation.Complete);
                var completed = await Task.WhenAny(observation.Completion.Task, stopped.Task).WaitAsync(Deadline);
                if (completed == stopped.Task)
                {
                    var error = await stopped.Task;
                    ExceptionDispatchInfo.Capture(error ?? new InvalidOperationException("Application dispatcher stopped before caller completion.")).Throw();
                }

                var exitCode = await observation.Completion.Task.WaitAsync(Deadline);
                await Assert.That(caller.Join(Deadline)).IsTrue();
                await observation.AssertAsync(caller, applicationThread, exitCode);
            },
            errors);

        // The async request remains registered if readiness arrives after a timeout.
        var shutdown = started ? RequestShutdownAsync(ready.Task) : null;
        JoinThread(caller, "Caller", errors);
        JoinThread(started ? applicationThread : null, "Application dispatcher", errors);
        await CollectDispatcherErrorsAsync(ready.Task, stopped.Task, shutdown, errors);
        ThrowErrors(errors);
    }

    /// <summary>Runs the application dispatcher and reports failures to the test.</summary>
    /// <param name="ready">Receives the initialized dispatcher.</param>
    /// <param name="stopped">Receives the dispatcher thread's failure, if any.</param>
    private static void RunDispatcher(TaskCompletionSource<Dispatcher> ready, TaskCompletionSource<Exception?> stopped)
    {
        Exception? error = null;
        try
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            ready.SetResult(dispatcher);
            Dispatcher.Run();
        }
        catch (Exception exception)
        {
            error = exception;
            _ = ready.TrySetException(exception);
        }
        finally
        {
            stopped.SetResult(error);
        }
    }

    /// <summary>Captures a test or cleanup failure without hiding earlier failures.</summary>
    /// <param name="action">The operation to execute.</param>
    /// <param name="errors">The collected failures.</param>
    /// <returns>A task representing the operation.</returns>
    private static async Task CaptureAsync(Func<Task> action, List<Exception> errors)
    {
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            errors.Add(exception);
        }
    }

    /// <summary>Attempts a bounded thread join and records any failure.</summary>
    /// <param name="thread">The thread to join, if started.</param>
    /// <param name="name">The thread's diagnostic name.</param>
    /// <param name="errors">The collected failures.</param>
    /// <param name="deadline">An optional deadline for the join.</param>
    private static void JoinThread(Thread? thread, string name, List<Exception> errors, TimeSpan? deadline = null)
    {
        try
        {
            if (thread?.Join(deadline ?? Deadline) == false)
            {
                errors.Add(new TimeoutException($"{name} thread did not stop during cleanup."));
            }
        }
        catch (Exception exception)
        {
            errors.Add(exception);
        }
    }

    /// <summary>Posts shutdown, including when the dispatcher becomes ready after cleanup times out.</summary>
    /// <param name="ready">The dispatcher readiness signal.</param>
    /// <returns>The posting failure, if any.</returns>
    private static async Task<Exception?> RequestShutdownAsync(Task<Dispatcher> ready)
    {
        Dispatcher dispatcher;
        try
        {
            dispatcher = await ready.ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Startup errors are collected from the stopped task.
            return null;
        }

        try
        {
            _ = dispatcher.BeginInvoke(new(dispatcher.InvokeShutdown));
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Collects shutdown and dispatcher-thread failures that have become observable.</summary>
    /// <param name="ready">The dispatcher readiness signal.</param>
    /// <param name="stopped">The dispatcher thread completion signal.</param>
    /// <param name="shutdown">The shutdown posting task, if started.</param>
    /// <param name="errors">The collected failures.</param>
    /// <returns>A task representing the collection of available failures.</returns>
    private static async Task CollectDispatcherErrorsAsync(Task<Dispatcher> ready, Task<Exception?> stopped, Task<Exception?>? shutdown, List<Exception> errors)
    {
        if (shutdown is not null && ready.IsCompleted)
        {
            await CaptureAsync(
                async () =>
                {
                    var error = await shutdown.WaitAsync(Deadline);
                    if (error is null)
                    {
                        return;
                    }

                    errors.Add(error);
                },
                errors);
        }

        if (!stopped.IsCompletedSuccessfully)
        {
            return;
        }

        var threadError = await stopped;
        if (threadError is null || errors.Contains(threadError))
        {
            return;
        }

        errors.Add(threadError);
    }

    /// <summary>Preserves a single failure's stack or reports it with cleanup failures.</summary>
    /// <param name="errors">The collected failures, with the primary failure first.</param>
    private static void ThrowErrors(List<Exception> errors)
    {
        if (errors.Count == 0)
        {
            return;
        }

        if (errors.Count == 1)
        {
            ExceptionDispatchInfo.Capture(errors[0]).Throw();
        }

        throw new AggregateException("Test or dispatcher cleanup failed.", errors);
    }

    /// <summary>Captures lifecycle observations on their owning caller and completion threads.</summary>
    /// <param name="applicationDispatcher">The running completion dispatcher.</param>
    /// <param name="finished">Whether shutdown precedes work.</param>
    /// <param name="fail">Whether work fails.</param>
    private sealed class CallerObservation(Dispatcher applicationDispatcher, bool finished, bool fail)
    {
        /// <summary>The successful caller exit status.</summary>
        private const int SuccessStatus = 7;

        /// <summary>The exception thrown by the fake work.</summary>
        private readonly InvalidOperationException _expectedFailure = new("injected caller failure");

        /// <summary>The ordered lifecycle events.</summary>
        private readonly List<string> _events = [];

        /// <summary>The dispatcher observed by caller work.</summary>
        private Dispatcher? _callerDispatcher;

        /// <summary>The failure reported by the caller.</summary>
        private Exception? _observedFailure;

        /// <summary>The shutdown-start flag during work.</summary>
        private bool _actionStarted;

        /// <summary>The shutdown-finished flag during work.</summary>
        private bool _actionFinished;

        /// <summary>The managed completion thread identifier.</summary>
        private int _completionThread;

        /// <summary>The managed callback thread identifier.</summary>
        private int _callbackThread;

        /// <summary>The number of completion notifications.</summary>
        private int _completionCount;

        /// <summary>The apartment observed during work.</summary>
        private ApartmentState _apartment = ApartmentState.Unknown;

        /// <summary>Gets the completion signal from the application dispatcher.</summary>
        internal TaskCompletionSource<int> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Observes the caller lifecycle and optionally fails its work.</summary>
        /// <returns>The successful work status.</returns>
        internal int Work()
        {
            _callerDispatcher = Dispatcher.CurrentDispatcher;
            _apartment = Thread.CurrentThread.GetApartmentState();
            _callerDispatcher.ShutdownStarted += (_, _) => _events.Add("started");
            _callerDispatcher.ShutdownFinished += (_, _) => _events.Add("finished");
            if (finished)
            {
                FolderDialogCaller.FinishDispatcher(() => _events.Add("before"), () => _events.Add("after"));
            }

            _events.Add("action");
            _actionStarted = _callerDispatcher.HasShutdownStarted;
            _actionFinished = _callerDispatcher.HasShutdownFinished;
            if (fail)
            {
                throw _expectedFailure;
            }

            return SuccessStatus;
        }

        /// <summary>Records the exact caller exception.</summary>
        /// <param name="exception">The reported exception.</param>
        internal void RecordFailure(Exception exception) => _observedFailure = exception;

        /// <summary>Posts completion from the caller to the application dispatcher.</summary>
        /// <param name="status">The final caller status.</param>
        internal void Complete(int status)
        {
            _callbackThread = Environment.CurrentManagedThreadId;
            try
            {
                _ = applicationDispatcher.BeginInvoke(new(() =>
                {
                    _completionThread = Environment.CurrentManagedThreadId;
                    _completionCount++;
                    _ = Completion.TrySetResult(status);
                }));
            }
            catch (Exception exception)
            {
                _ = Completion.TrySetException(exception);
            }
        }

        /// <summary>Checks the observations after the caller has joined.</summary>
        /// <param name="caller">The joined caller thread.</param>
        /// <param name="applicationThread">The application dispatcher thread.</param>
        /// <param name="exitCode">The reported work status.</param>
        /// <returns>The assertions.</returns>
        internal async Task AssertAsync(Thread caller, Thread applicationThread, int exitCode)
        {
            await Assert.That(exitCode).IsEqualTo(fail ? 1 : SuccessStatus);
            await Assert.That(ReferenceEquals(_callerDispatcher, applicationDispatcher)).IsFalse();
            await Assert.That(_callbackThread).IsEqualTo(caller.ManagedThreadId);
            await Assert.That(_completionThread).IsEqualTo(applicationThread.ManagedThreadId);
            await Assert.That(_completionCount).IsEqualTo(1);
            await Assert.That(applicationDispatcher.HasShutdownStarted).IsFalse();
            await Assert.That(_actionStarted).IsEqualTo(finished);
            await Assert.That(_actionFinished).IsEqualTo(finished);
            await Assert.That(string.Join("|", _events)).IsEqualTo(finished ? "before|started|finished|after|action" : "action");
            await Assert.That(ReferenceEquals(_observedFailure, _expectedFailure)).IsEqualTo(fail);
            if (!OperatingSystem.IsWindows())
            {
                return;
            }

            await Assert.That(_apartment).IsEqualTo(ApartmentState.STA);
        }
    }

    /// <summary>Injects a stream flush failure when the real writer releases its resource.</summary>
    /// <param name="failure">The exact exception to preserve.</param>
    private sealed class FailingFlushStream(Exception failure) : MemoryStream
    {
        /// <inheritdoc />
        public override void Flush() => throw failure;
    }
}
