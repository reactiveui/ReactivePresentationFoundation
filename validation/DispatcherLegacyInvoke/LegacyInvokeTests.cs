// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace RPF.Validation.DispatcherLegacyInvoke;

/// <summary>Exercises legacy Invoke through the actual product assembly.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1471", Justification = "Literal callback values keep independent overload and argument assembly cases explicit.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1486", Justification = "Repeated literal argument and event names make independent overload checks readable.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1021", Justification = "Block lambdas select the Action overload when assignments would also bind to Func.")]
public sealed class LegacyInvokeTests
{
    /// <summary>Bounds foreign caller synchronization.</summary>
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(10);

    /// <summary>Checks all ten public overloads and the first-argument convention.</summary>
    [Test]
    public void EveryOverloadAndArgumentAssembly()
    {
        var dispatcher = new Dispatcher();
        Delegate noArguments = (Func<int>)(static () => 17);
        Delegate oneArgument = (Func<object?, object?>)(static value => value);
        Delegate concatenate = (Func<string, string, string>)(static (first, second) => first + second);
        var timeout = TimeSpan.MaxValue;
        Check((int)dispatcher.Invoke(noArguments) == 17, "Method-only params overload.");
        Check((int)dispatcher.Invoke(noArguments, timeout) == 17, "Method/timeout overload.");
        Check((int)dispatcher.Invoke(noArguments, timeout, DispatcherPriority.Background) == 17, "Method/timeout/priority overload.");
        Check((int)dispatcher.Invoke(noArguments, DispatcherPriority.Background) == 17, "Method/priority overload.");
        Check((int)dispatcher.Invoke(DispatcherPriority.Send, noArguments) == 17, "Priority/method overload.");
        Check(dispatcher.Invoke(DispatcherPriority.Send, oneArgument, null!) is null, "A null single argument remains one argument.");
        object[] trailing = ["b"];
        Check((string)dispatcher.Invoke(DispatcherPriority.Background, concatenate, "a", trailing) == "ab", "First argument is prepended.");
        Check((string)trailing[0] == "b" && trailing.Length == 1, "Caller array is unchanged.");
        Check((int)dispatcher.Invoke(DispatcherPriority.Send, timeout, noArguments) == 17, "Priority/timeout/method overload.");
        Check((string)dispatcher.Invoke(DispatcherPriority.Send, timeout, oneArgument, "one") == "one", "Priority/timeout/single argument overload.");
        Check((string)dispatcher.Invoke(DispatcherPriority.Background, timeout, concatenate, "c", "d") == "cd", "Priority/timeout/multiple arguments overload.");
        Check((string)dispatcher.Invoke(DispatcherPriority.Send, oneArgument, "single", (object[])null!) == "single", "Null trailing array adds no arguments.");
        Check((string)dispatcher.Invoke(DispatcherPriority.Send, timeout, oneArgument, "single", []) == "single", "Empty trailing array adds no arguments.");
        Check((int)dispatcher.Invoke(noArguments, (object[])null!) == 17, "A null complete argument array means no arguments.");
        Check(dispatcher.Invoke((Delegate)(Action)(static () => { })) is null, "Void delegates return null.");
        var identity = new object();
        Check(ReferenceEquals(dispatcher.Invoke(oneArgument, identity), identity), "Reference results preserve identity.");
        object[] arrayArgument = ["nested"];
        Check(ReferenceEquals(dispatcher.Invoke(DispatcherPriority.Send, oneArgument, arrayArgument), arrayArgument), "The single-argument overload preserves an array argument.");
    }

    /// <summary>Checks documented parameter validation and legacy priority restrictions.</summary>
    [Test]
    public void ValidationAndTimeoutNormalization()
    {
        var dispatcher = new Dispatcher();
        Delegate method = (Func<int>)(static () => 19);
        Check(Throws<ArgumentNullException>(() => dispatcher.Invoke((Delegate)null!)).ParamName == "method", "Null method parameter.");
        Check(Throws<InvalidEnumArgumentException>(() => dispatcher.Invoke(method, (DispatcherPriority)(-1))).ParamName == "priority", "Below-range priority.");
        Check(Throws<InvalidEnumArgumentException>(() => dispatcher.Invoke(method, (DispatcherPriority)11)).ParamName == "priority", "Above-range priority.");
        var inactive = Throws<ArgumentException>(() => dispatcher.Invoke(method, DispatcherPriority.Inactive));
        Check(inactive.GetType() == typeof(ArgumentException) && inactive.ParamName == "priority", "Legacy Inactive uses ArgumentException.");
        Check((int)dispatcher.Invoke(method, TimeSpan.FromTicks(-1)) == 19, "Owner negative timeout normalizes to infinite.");
        Check((int)dispatcher.Invoke(method, Timeout.InfiniteTimeSpan, DispatcherPriority.Background) == 19, "Explicit infinite timeout.");

        // WPF: Dispatcher.cs 1209-1211 queues at Normal, so a zero timeout returns before the callback starts.
        Check(dispatcher.Invoke(method, TimeSpan.Zero) is null, "Owner Normal with zero timeout returns null before the callback starts.");
        Check((int)dispatcher.Invoke(method, TimeSpan.Zero, DispatcherPriority.Send) == 19, "Owner Send executes even with zero timeout.");
        RunForeign(() => Check(Throws<ArgumentOutOfRangeException>(() => dispatcher.Invoke(method, TimeSpan.FromTicks(-1))).ParamName == "timeout", "Foreign negative timeout parameter."));
        _ = Throws<TargetParameterCountException>(() => dispatcher.Invoke(method, "extra"));
        _ = Throws<ArgumentException>(() => dispatcher.Invoke((Delegate)(Func<int, int>)(static value => value), "wrong type"));
    }

    /// <summary>Checks ordering and restoration of nested owner pumping.</summary>
    [Test]
    public void PriorityOrderingAndNestedInvocation()
    {
        var dispatcher = new Dispatcher();
        var calls = new List<string>();
        _ = dispatcher.BeginInvoke(() => calls.Add("queued"));
        _ = dispatcher.Invoke((Delegate)(Action)(() => calls.Add("send")), DispatcherPriority.Send);
        Check(calls.SequenceEqual(["send"]), "Send bypasses queued work on the owner.");
        _ = dispatcher.Invoke((Delegate)(Action)(() => calls.Add("background")), DispatcherPriority.Background);
        Check(calls.SequenceEqual(["send", "queued", "background"]), "Owner wait processes higher-priority queued work.");

        // WPF: Dispatcher.cs 1158-1160 queues the default overload at Normal, behind pending normal work.
        var defaults = new List<string>();
        _ = dispatcher.BeginInvoke(() => defaults.Add("queued"));
        _ = dispatcher.Invoke((Delegate)(Action)(() => defaults.Add("default")));
        Check(defaults.SequenceEqual(["queued", "default"]), "The default overload waits behind queued normal work.");
        _ = dispatcher.BeginInvoke(() =>
        {
            var result = dispatcher.Invoke((Delegate)(Func<int>)(static () => 23), DispatcherPriority.Background);
            Check((int)result == 23, "Invocation nested inside the ordinary pump.");
        });
        dispatcher.Pump();
        _ = dispatcher.BeginInvoke(() => calls.Add("restored"));
        dispatcher.Pump();
        Check(calls[^1] == "restored", "Nested Invoke restores ordinary pumping.");
    }

    /// <summary>Checks direct and wrapped callback failures and the legacy event route on both owner paths.</summary>
    [Test]
    public void WrappedFailuresAndHandledEvents()
    {
        var dispatcher = new Dispatcher();
        var failure = new InvalidOperationException("delegate failure");
        Delegate method = (Action)(() => throw failure);

        // WPF: ExceptionWrapper.cs 67-69 calls a parameterless Action directly, so the original exception surfaces.
        var observed = Throws<InvalidOperationException>(() => dispatcher.Invoke(method));
        Check(ReferenceEquals(observed, failure), "Action failures surface the original exception.");

        // WPF: ExceptionWrapper.cs 80 and 118 invoke other delegates with DynamicInvoke, which wraps the failure.
        Delegate function = (Func<int>)(() => throw failure);
        var wrapped = Throws<TargetInvocationException>(() => dispatcher.Invoke(function));
        Check(ReferenceEquals(wrapped.InnerException, failure), "Other delegates keep the DynamicInvoke wrapper.");

        // WPF: DispatcherOperation.cs 534-536 lets an unhandled failure flow out of the owner's wait, so the raw exception surfaces there.
        var foreignFailure = Throws<InvalidOperationException>(() => RunPumping(dispatcher, () => dispatcher.Invoke((Delegate)(Action)(() => throw failure))));
        Check(ReferenceEquals(foreignFailure, failure), "An unhandled foreign Action failure surfaces raw from the owner's queued operation.");
        var events = new List<string>();
        dispatcher.UnhandledExceptionFilter += (_, args) =>
        {
            Check(ReferenceEquals(args.Exception, failure), "Legacy filter observes the original Action failure.");
            events.Add("filter");
        };
        dispatcher.UnhandledException += (_, args) =>
        {
            Check(ReferenceEquals(args.Exception, failure), "Legacy event preserves failure identity.");
            events.Add("handled");
            args.Handled = true;
        };
        Check(dispatcher.Invoke(method) is null, "Handled owner Normal failure returns null.");
        Check(dispatcher.Invoke(method, DispatcherPriority.Background) is null, "Handled queued failure returns null.");
        Check(events.SequenceEqual(["filter", "handled", "filter", "handled"]), "Filter precedes handled event on both paths.");
        var modernFailure = Throws<InvalidOperationException>(() => dispatcher.Invoke((Action)(() => throw failure)));
        Check(ReferenceEquals(modernFailure, failure) && events.Count == 4, "Action Invoke keeps its direct exception route.");
        var filtered = new Dispatcher();
        filtered.UnhandledExceptionFilter += static (_, args) => args.RequestCatch = false;
        filtered.UnhandledException += static (_, _) => throw new InvalidOperationException("Filter should suppress this handler.");
        var queuedFailure = Throws<InvalidOperationException>(() => filtered.Invoke(method, DispatcherPriority.Background));
        Check(ReferenceEquals(queuedFailure, failure), "Unhandled queued failure propagates through the owner wait.");
    }

    /// <summary>Checks foreign ownership, actual results, zero timeout, and shutdown abort.</summary>
    [Test]
    public void ForeignInvocationTimeoutAndShutdown()
    {
        var dispatcher = new Dispatcher();
        var result = RunPumping(dispatcher, () => dispatcher.Invoke((Delegate)(Func<int>)(() => dispatcher.CheckAccess() ? 29 : -1), DispatcherPriority.Send));
        Check((int)result! == 29, "A foreign Send callback executes on the owner.");
        var called = false;
        RunForeign(() => Check(dispatcher.Invoke((Delegate)(Action)(() => called = true), TimeSpan.Zero, DispatcherPriority.Normal) is null, "Timed-out legacy invocation returns null."));
        dispatcher.Pump();
        Check(!called, "A timeout aborts the pending callback.");
        dispatcher.InvokeShutdown();
        RunForeign(() => Check(dispatcher.Invoke((Delegate)(Func<int>)(static () => 31)) is null, "Shutdown abort returns null."));
        Check((int)dispatcher.Invoke((Delegate)(Func<int>)(static () => 37), DispatcherPriority.Send) == 37, "Owner Send remains inline after shutdown, matching the shared core.");
    }

    /// <summary>Checks cleanup when unrelated queued work interrupts the nested wait.</summary>
    [Test]
    public void InterruptedWaitDoesNotSwallowUnrelatedTimeout()
    {
        var dispatcher = new Dispatcher();
        var failure = new TimeoutException("unrelated callback");
        _ = dispatcher.BeginInvoke((Action)(() => throw failure), DispatcherPriority.Send);
        var called = false;
        var observed = Throws<TimeoutException>(() => dispatcher.Invoke((Delegate)(Action)(() => called = true), DispatcherPriority.Background));
        Check(ReferenceEquals(observed, failure), "Only the invocation's own timeout may return null.");
        dispatcher.Pump();
        Check(!called, "Interrupted wait reclaims its pending callback.");
        using var scope = dispatcher.DisableProcessing();
        _ = Throws<InvalidOperationException>(() => dispatcher.Invoke((Delegate)(Func<int>)(static () => 41), DispatcherPriority.Background));

        // WPF: Dispatcher.cs 312-314 rejects a processing-disabled wait, and the default overload queues at Normal (Dispatcher.cs 1158-1160).
        _ = Throws<InvalidOperationException>(() => dispatcher.Invoke((Delegate)(Func<int>)(static () => 42)));
    }

    /// <summary>Checks the shared helper's explicit modern timeout policy and both modern call sites.</summary>
    [Test]
    public void SharedHelperRetainsModernTimeouts()
    {
        var dispatcher = new Dispatcher();
        var called = false;
        dispatcher.Invoke(() => { called = true; }, DispatcherPriority.Background);
        Check(called && dispatcher.Invoke(static () => 43, DispatcherPriority.Background) == 43, "Both modern queued call sites still complete.");
        RunForeign(() => _ = Throws<TimeoutException>(() => dispatcher.Invoke(static () => { }, DispatcherPriority.Normal, CancellationToken.None, TimeSpan.Zero)));
        RunForeign(() => _ = Throws<TimeoutException>(() => dispatcher.Invoke(static () => 47, DispatcherPriority.Normal, CancellationToken.None, TimeSpan.Zero)));
        dispatcher.Pump();
    }

    /// <summary>Checks the documented requirement that a started callback finishes before Invoke returns.</summary>
    [Test]
    public void StartedCallbackOutlivesTimeout()
    {
        var dispatcher = new Dispatcher();
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        Exception? workerFailure = null;
        Exception? observerFailure = null;
        object? result = null;
        var worker = new Thread(() =>
        {
            try
            {
                result = dispatcher.Invoke(
                    (Delegate)(Func<int>)(() =>
                    {
                        entered.Set();
                        Check(release.Wait(Bound), "Release the executing legacy delegate.");
                        return 53;
                    }),
                    TimeSpan.FromMilliseconds(100),
                    DispatcherPriority.Normal);
            }
            catch (Exception exception)
            {
                workerFailure = exception;
            }
        }) { IsBackground = true };
        var observer = new Thread(() =>
        {
            try
            {
                Check(entered.Wait(Bound), "The legacy delegate must start.");
                Check(!worker.Join(TimeSpan.FromMilliseconds(200)), "An expired timeout must not release a caller while its delegate executes.");
            }
            catch (Exception exception)
            {
                observerFailure = exception;
            }
            finally
            {
                release.Set();
            }
        }) { IsBackground = true };
        worker.Start();
        observer.Start();
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        while (worker.IsAlive)
        {
            Check(System.Diagnostics.Stopwatch.GetElapsedTime(started) < Bound, "Bounded started callback wait.");
            dispatcher.Pump();
            _ = Thread.Yield();
        }

        Check(worker.Join(Bound) && observer.Join(Bound), "Both started callback observers finish.");
        Rethrow(workerFailure);
        Rethrow(observerFailure);
        Check(result is 53, "The caller receives the started callback's actual result.");
    }

    /// <summary>Runs an invocation concurrently while pumping only on its owner.</summary>
    /// <param name="dispatcher">The owner dispatcher.</param>
    /// <param name="callback">The foreign invocation.</param>
    /// <returns>The invocation's result.</returns>
    private static object? RunPumping(Dispatcher dispatcher, Func<object?> callback)
    {
        Exception? failure = null;
        object? result = null;
        var worker = new Thread(() =>
        {
            try
            {
                result = callback();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        worker.Start();
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        while (worker.IsAlive)
        {
            Check(System.Diagnostics.Stopwatch.GetElapsedTime(started) < Bound, "Bounded foreign invocation.");
            dispatcher.Pump();
            _ = Thread.Yield();
        }

        Check(worker.Join(Bound), "Foreign invocation completion.");
        Rethrow(failure);
        return result;
    }

    /// <summary>Runs a foreign caller without pumping, propagating any failure.</summary>
    /// <param name="callback">The foreign check.</param>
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
        Check(worker.Join(Bound), "Bounded foreign caller.");
        Rethrow(failure);
    }

    /// <summary>Propagates a captured worker failure.</summary>
    /// <param name="failure">The captured failure.</param>
    private static void Rethrow(Exception? failure)
    {
        if (failure is null)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>Captures an expected exception.</summary>
    /// <typeparam name="TException">The exception type.</typeparam>
    /// <param name="callback">The tested operation.</param>
    /// <returns>The observed exception.</returns>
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

    /// <summary>Reports an assertion failure.</summary>
    /// <param name="condition">The expected condition.</param>
    /// <param name="message">The failure context.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}
