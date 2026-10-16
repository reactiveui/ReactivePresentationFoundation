// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.ExceptionServices;

namespace RPF.Validation.DispatcherInvoke;

/// <summary>Checks the canonical synchronous callback overloads against the managed dispatcher.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1313", Justification = "These tests intentionally exercise synchronous cancellation.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1471", Justification = "Literal callback results and priority boundary values make the independent behavioral cases explicit.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1021", Justification = "Block lambdas select Action rather than the generic Invoke overload for assignments and increments.")]
public sealed class InvokeTests
{
    /// <summary>Bounds concurrent test synchronization.</summary>
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(10);

    /// <summary>Checks every overload and owner-thread priority ordering.</summary>
    [Test]
    public void OwnerOverloadsAndNestedPump()
    {
        var dispatcher = new Dispatcher();
        var calls = new List<int>();
        _ = dispatcher.BeginInvoke(() => calls.Add(1));
        dispatcher.Invoke(() => calls.Add(2));
        Check(calls.SequenceEqual([2]), "Default action Invoke must use Send without draining queued work.");
        dispatcher.Invoke(() => calls.Add(3), DispatcherPriority.Background);
        dispatcher.Invoke(() => calls.Add(4), DispatcherPriority.Send, CancellationToken.None);
        Check(calls.SequenceEqual([2, 1, 3, 4]), "Queued invocation must respect priority.");
        Check(dispatcher.Invoke(static () => 5) == 5, "Default generic result.");
        Check(dispatcher.Invoke(static () => 6, DispatcherPriority.Send) == 6, "Priority generic result.");
        Check(dispatcher.Invoke(static () => 7, DispatcherPriority.Background, CancellationToken.None) == 7, "Cancellable generic result.");
        Check(dispatcher.Invoke<string?>(static () => null, DispatcherPriority.Background, CancellationToken.None, TimeSpan.MaxValue) is null, "Null generic result.");
        _ = dispatcher.BeginInvoke(() =>
        {
            dispatcher.Invoke(() => calls.Add(8), DispatcherPriority.Background);
            Check(dispatcher.Invoke(static () => 9, DispatcherPriority.Background) == 9, "Nested generic wait.");
        });
        dispatcher.Pump();
        _ = dispatcher.BeginInvoke(() => calls.Add(10));
        dispatcher.Pump();
        Check(calls.SequenceEqual([2, 1, 3, 4, 8, 10]), "Nested wait must restore the ordinary pump guard.");
    }

    /// <summary>Validates callback, priority and owner-thread timeout normalization.</summary>
    [Test]
    public void ValidationAndOwnerTimeouts()
    {
        var dispatcher = new Dispatcher();
        Check(Throws<ArgumentNullException>(() => dispatcher.Invoke((Action)null!)).ParamName == "callback", "Action parameter name.");
        Check(Throws<ArgumentNullException>(() => dispatcher.Invoke((Func<int>)null!)).ParamName == "callback", "Function parameter name.");
        Check(Throws<InvalidEnumArgumentException>(() => dispatcher.Invoke(static () => { }, (DispatcherPriority)(-2))).ParamName == "priority", "Invalid low priority.");
        Check(Throws<InvalidEnumArgumentException>(() => dispatcher.Invoke(static () => 1, (DispatcherPriority)11)).ParamName == "priority", "Invalid high priority.");
        var calls = 0;
        dispatcher.Invoke(() => { calls++; }, DispatcherPriority.Send, CancellationToken.None, TimeSpan.Zero);
        dispatcher.Invoke(() => { calls++; }, DispatcherPriority.Background, CancellationToken.None, TimeSpan.FromMilliseconds(-2));
        Check(dispatcher.Invoke(() => calls, DispatcherPriority.Send, CancellationToken.None, TimeSpan.FromTicks(-1)) == 2, "Owner negative timeout normalization.");
        _ = Throws<TimeoutException>(() => dispatcher.Invoke(() => { calls++; }, DispatcherPriority.Background, CancellationToken.None, TimeSpan.Zero));
        _ = Throws<TimeoutException>(() => dispatcher.Invoke(() => ++calls, DispatcherPriority.Inactive, CancellationToken.None, TimeSpan.FromMilliseconds(1)));
        dispatcher.Pump();
        Check(calls == 2, "Timed-out callbacks must never run.");
    }

    /// <summary>Preserves original callback exceptions through both execution paths.</summary>
    [Test]
    public void ExceptionsAndCancellation()
    {
        var dispatcher = new Dispatcher();
        var failure = new InvalidOperationException("original callback failure");
        var routed = false;
        dispatcher.UnhandledException += (_, _) => routed = true;
        Check(ReferenceEquals(Throws<InvalidOperationException>(() => dispatcher.Invoke((Action)(() => throw failure))), failure), "Direct action exception identity.");
        var queuedFailure = Throws<InvalidOperationException>(() => dispatcher.Invoke((Action)(() => throw failure), DispatcherPriority.Normal));
        Check(ReferenceEquals(queuedFailure, failure), "Queued action exception identity.");
        Check(ReferenceEquals(Throws<InvalidOperationException>(() => dispatcher.Invoke<int>(() => throw failure)), failure), "Direct generic exception identity.");
        Check(ReferenceEquals(Throws<InvalidOperationException>(() => dispatcher.Invoke<int>(() => throw failure, DispatcherPriority.Normal)), failure), "Queued generic exception identity.");
        Check(!routed, "Synchronous invocation faults must return to the invoking caller.");
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var called = false;
        var actionCanceled = Throws<OperationCanceledException>(() => dispatcher.Invoke(() => { called = true; }, DispatcherPriority.Send, cancellation.Token));
        Check(actionCanceled.CancellationToken == cancellation.Token, "Action cancellation token.");
        var functionCanceled = Throws<OperationCanceledException>(() => dispatcher.Invoke(static () => 1, DispatcherPriority.Send, cancellation.Token));
        Check(functionCanceled.CancellationToken == cancellation.Token, "Generic cancellation token.");
        Check(!called, "Pre-canceled callbacks must never run.");
        using var pending = new CancellationTokenSource();
        _ = dispatcher.BeginInvoke(pending.Cancel, DispatcherPriority.Send);
        _ = Throws<OperationCanceledException>(() => dispatcher.Invoke(() => { called = true; }, DispatcherPriority.Background, pending.Token));
        Check(!called, "Queued cancellation must prevent execution.");
    }

    /// <summary>Checks owner fast-path behavior and pending reclamation around shutdown.</summary>
    [Test]
    public void Shutdown()
    {
        var dispatcher = new Dispatcher();
        _ = dispatcher.BeginInvoke(dispatcher.InvokeShutdown, DispatcherPriority.Send);
        var called = false;
        _ = Throws<OperationCanceledException>(() => dispatcher.Invoke(() => { called = true; }, DispatcherPriority.Background));
        Check(!called && dispatcher.HasShutdownFinished, "Shutdown must reclaim pending synchronous work.");
        _ = Throws<OperationCanceledException>(() => dispatcher.Invoke(static () => 1, DispatcherPriority.Normal));
        dispatcher.Invoke(() => { called = true; });
        Check(called && dispatcher.Invoke(static () => 2) == 2, "Owner Send invokes directly after shutdown.");
    }

    /// <summary>Aborts unpublished results when a nested wait cannot continue.</summary>
    [Test]
    public void FailedNestedWaitReclaimsCallback()
    {
        var dispatcher = new Dispatcher();
        var called = false;
        using var cancellation = new CancellationTokenSource();
        using (dispatcher.DisableProcessing())
        {
            dispatcher.Invoke(() => { called = true; });
            Check(called, "Send remains available during disabled processing.");
            called = false;
            _ = Throws<InvalidOperationException>(() => dispatcher.Invoke(() => { called = true; }, DispatcherPriority.Normal, cancellation.Token));
            _ = Throws<InvalidOperationException>(() => dispatcher.Invoke(static () => 1, DispatcherPriority.Normal));
        }

        dispatcher.Pump();
        Check(!called, "Failed suppressed invocation must not leave executable work queued.");
        var failure = new InvalidOperationException("nested legacy failure");
        _ = dispatcher.BeginInvoke((Action)(() => throw failure), DispatcherPriority.Send);
        var observed = Throws<InvalidOperationException>(() => dispatcher.Invoke(() => { called = true; }, DispatcherPriority.Background));
        Check(ReferenceEquals(observed, failure), "Nested pump must preserve the unrelated failure.");
        dispatcher.Pump();
        cancellation.Cancel();
        Check(!called, "An interrupted nested invocation must reclaim its callback.");
    }

    /// <summary>Checks foreign validation, queued ownership and timeouts after execution starts.</summary>
    [Test]
    public void ForeignQueueCancellationAndTimeout()
    {
        var dispatcher = new Dispatcher();
        using var firstEntered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var result = 0;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                var actionTimeout = Throws<ArgumentOutOfRangeException>(() => dispatcher.Invoke(static () => { }, DispatcherPriority.Send, CancellationToken.None, TimeSpan.FromMilliseconds(-2)));
                Check(actionTimeout.ParamName == "timeout", "Foreign timeout parameter.");
                var functionTimeout = Throws<ArgumentOutOfRangeException>(() => dispatcher.Invoke(static () => 1, DispatcherPriority.Normal, CancellationToken.None, TimeSpan.FromTicks(-1)));
                Check(functionTimeout.ParamName == "timeout", "Foreign generic timeout parameter.");
                firstEntered.Set();
                dispatcher.Invoke(
                    () =>
                    {
                        Check(dispatcher.CheckAccess(), "Foreign action callback ownership.");
                        release.Set();
                    },
                    DispatcherPriority.Send,
                    CancellationToken.None,
                    TimeSpan.FromSeconds(1));
                result = dispatcher.Invoke(() => dispatcher.CheckAccess() ? 42 : -1, DispatcherPriority.Normal);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        worker.Start();
        Check(firstEntered.Wait(Bound), "Worker entry.");
        PumpUntil(dispatcher, () => !worker.IsAlive);
        Check(worker.Join(Bound), "Worker completion.");
        Rethrow(failure);
        Check(result == 42 && release.IsSet, "Foreign callbacks must run on the owner and complete.");
        RunForeign(() => _ = Throws<TimeoutException>(() => dispatcher.Invoke(static () => { }, DispatcherPriority.Normal, CancellationToken.None, TimeSpan.Zero)));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        RunForeign(() => _ = Throws<OperationCanceledException>(() => dispatcher.Invoke(static () => 1, DispatcherPriority.Normal, cancellation.Token)));
        dispatcher.InvokeShutdown();
        RunForeign(() => _ = Throws<OperationCanceledException>(() => dispatcher.Invoke(static () => { })));
    }

    /// <summary>Checks that finite timeouts cannot release a caller while its callback is executing.</summary>
    [Test]
    public void ExecutingCallbackOutlivesItsTimeout()
    {
        var dispatcher = new Dispatcher();
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        Exception? failure = null;
        var completed = false;
        var worker = new Thread(() =>
        {
            try
            {
                dispatcher.Invoke(
                    () =>
                    {
                        entered.Set();
                        Check(release.Wait(Bound), "Release executing callback.");
                    },
                    DispatcherPriority.Normal,
                    CancellationToken.None,
                    TimeSpan.FromMilliseconds(50));
                completed = true;
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        var observer = new Thread(() =>
        {
            Check(entered.Wait(Bound), "Callback started.");
            Check(!worker.Join(TimeSpan.FromMilliseconds(100)), "Timeout must not return while callback executes.");
            release.Set();
        }) { IsBackground = true };
        worker.Start();
        observer.Start();
        PumpUntil(dispatcher, () => !worker.IsAlive);
        Check(worker.Join(Bound) && observer.Join(Bound), "Executing test completion.");
        Rethrow(failure);
        Check(completed, "Started work must complete normally despite expired timeout.");
    }

    /// <summary>Checks timeout arbitration when the owner concurrently claims pending callbacks.</summary>
    [Test]
    public void TimeoutAndExecutionRace()
    {
        const int attempts = 1_000;
        var dispatcher = new Dispatcher();
        var calls = 0;
        var successful = 0;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                for (var index = 0; index < attempts; index++)
                {
                    try
                    {
                        dispatcher.Invoke(() => { calls++; }, DispatcherPriority.Normal, CancellationToken.None, TimeSpan.Zero);
                        successful++;
                    }
                    catch (TimeoutException)
                    {
                        // A timeout wins only while its callback is still pending.
                    }
                }
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        worker.Start();
        PumpUntil(dispatcher, () => !worker.IsAlive);
        Check(worker.Join(Bound), "Race worker completion.");
        Rethrow(failure);
        dispatcher.Pump();
        Check(calls == successful, "Every claimed callback must finish before its caller returns successfully.");
    }

    /// <summary>Runs a foreign caller and propagates its assertion failures.</summary>
    /// <param name="callback">The foreign test.</param>
    private static void RunForeign(Action callback)
    {
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                callback();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        worker.Start();
        Check(worker.Join(Bound), "Foreign caller must finish.");
        Rethrow(failure);
    }

    /// <summary>Pumps only until a bounded concurrent operation finishes.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <param name="finished">The completion predicate.</param>
    private static void PumpUntil(Dispatcher dispatcher, Func<bool> finished)
    {
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        while (!finished())
        {
            Check(System.Diagnostics.Stopwatch.GetElapsedTime(started) < Bound, "Bounded dispatcher pumping.");
            dispatcher.Pump();
            _ = Thread.Yield();
        }
    }

    /// <summary>Propagates a worker failure with its original stack.</summary>
    /// <param name="failure">The worker failure.</param>
    private static void Rethrow(Exception? failure)
    {
        if (failure is null)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>Captures an expected public exception.</summary>
    /// <typeparam name="TException">The expected exception.</typeparam>
    /// <param name="callback">The operation.</param>
    /// <returns>The exception.</returns>
    private static TException Throws<TException>(Action callback)
        where TException : Exception
    {
        try
        {
            callback();
        }
        catch (TException exception)
        {
            return exception;
        }

        throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
    }

    /// <summary>Reports a failed behavioral check.</summary>
    /// <param name="condition">The expected condition.</param>
    /// <param name="message">The assertion context.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}
