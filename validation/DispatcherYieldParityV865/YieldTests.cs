// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.ExceptionServices;

namespace RPF.Validation.DispatcherYieldParityV865;

/// <summary>Checks the public yield contract using bounded owner threads and real awaits.</summary>
public sealed class YieldTests
{
    /// <summary>Checks validation order and absence of dispatcher creation.</summary>
    [Test]
    public void ValidationWithoutDispatcher() => Owner(static () =>
    {
        Check(Dispatcher.FromThread(Thread.CurrentThread) is null);
        foreach (var priority in new[] { (DispatcherPriority)(-2), DispatcherPriority.Invalid, (DispatcherPriority)11 })
        {
            var error = Throws<InvalidEnumArgumentException>(() => Dispatcher.Yield(priority));
            Check(error.ParamName == "priority");
        }

        _ = Throws<InvalidOperationException>(() => Dispatcher.Yield());
        _ = Throws<InvalidOperationException>(() => Dispatcher.Yield(DispatcherPriority.Send));
        Check(Dispatcher.FromThread(Thread.CurrentThread) is null);
    });

    /// <summary>Checks uninitialized structs and their exception precedence.</summary>
    [Test]
    public void DefaultStructs()
    {
        var first = default(DispatcherPriorityAwaitable).GetAwaiter();
        var second = default(DispatcherPriorityAwaiter);
        Check(!first.IsCompleted && !second.IsCompleted);
        first.GetResult();
        second.GetResult();
        _ = Throws<InvalidOperationException>(() => first.OnCompleted(null!));
        _ = Throws<InvalidOperationException>(() => second.OnCompleted(static () => { }));
    }

    /// <summary>Checks real await, callback validation, reuse, captured ownership and priority ordering.</summary>
    [Test]
    public void AwaitAndCapturedOwner() => Owner(static () =>
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var owner = Thread.CurrentThread;
        var events = new List<string>();
        var awaitable = YieldCaller.Capture();
        Check(Throws<ArgumentNullException>(() => awaitable.GetAwaiter().OnCompleted(null!)).ParamName == "callback");
        var task = YieldCaller.Await(() =>
        {
            Check(ReferenceEquals(Thread.CurrentThread, owner));
            events.Add("await");
        });
        Check(!task.IsCompleted && events.Count == 0);
        var worker = new Thread(() =>
        {
            Check(Dispatcher.FromThread(Thread.CurrentThread) is null);
            Check(!YieldCaller.Queue(awaitable, () => events.Add("worker")));
            Check(Dispatcher.FromThread(Thread.CurrentThread) is null);
        });
        worker.Start();
        Check(worker.Join(TimeSpan.FromSeconds(10)));
        YieldCaller.Queue(YieldCaller.CapturePriority(DispatcherPriority.Send), () => events.Add("send"));
        YieldCaller.Queue(YieldCaller.CapturePriority(DispatcherPriority.Inactive), () => events.Add("inactive"));
        dispatcher.Pump();
        Check(task.IsCompletedSuccessfully);
        Check(events.SequenceEqual(new[] { "send", "await", "worker" }));
        dispatcher.InvokeShutdown();
    });

    /// <summary>Checks shutdown discards queued yields and rejects later continuations without throwing.</summary>
    [Test]
    public void Shutdown() => Owner(static () =>
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var captured = Dispatcher.Yield();
        var calls = 0;
        captured.GetAwaiter().OnCompleted(() => calls++);
        dispatcher.ShutdownStarted += (_, _) => captured.GetAwaiter().OnCompleted(() => calls++);
        dispatcher.InvokeShutdown();
        captured.GetAwaiter().OnCompleted(() => calls++);
        Dispatcher.Yield().GetAwaiter().OnCompleted(() => calls++);
        _ = Throws<ArgumentNullException>(() => captured.GetAwaiter().OnCompleted(null!));
        dispatcher.Pump();
        Check(calls == 0 && dispatcher.HasShutdownFinished);
    });

    /// <summary>Requires an expected exception.</summary>
    /// <typeparam name="T">The expected exception.</typeparam>
    /// <param name="action">The operation.</param>
    /// <returns>The expected exception.</returns>
    private static T Throws<T>(Action action) where T : Exception
    {
        try
        {
            action();
        }
        catch (T error)
        {
            return error;
        }

        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }

    /// <summary>Requires a public contract observation.</summary>
    /// <param name="condition">The observation.</param>
    private static void Check(bool condition)
    {
        if (!condition)
        {
            throw new InvalidOperationException("Yield contract observation failed.");
        }
    }

    /// <summary>Runs on a fresh owner thread and propagates failures.</summary>
    /// <param name="action">The owner operation.</param>
    private static void Owner(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception error)
            {
                failure = error;
            }
        });
        thread.Start();
        Check(thread.Join(TimeSpan.FromSeconds(10)));
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }
}
