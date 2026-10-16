// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Checks the canonical intrinsic callback and its existing dispatcher paths.</summary>
public sealed class DispatcherOperationCallbackTests
{
    /// <summary>The bounded physical-thread timeout.</summary>
    private const int ThreadTimeoutSeconds = 5;

    /// <summary>The second invocation marker.</summary>
    private const string SecondLabel = "second";

    /// <summary>Provides an ordinary compiler delegate independent of the RPF API.</summary>
    /// <param name="arg">The optional argument.</param>
    /// <returns>The optional result.</returns>
    private delegate object? StandardCallback(object? arg);

    /// <summary>Direct invocation preserves references and permits null inputs and results.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectInvocationPreservesReferenceAndNullValues()
    {
        DispatcherOperationCallback identity = Identity;
        DispatcherOperationCallback returnsNull = ReturnNull;
        var payload = new object();
        var result = identity(arg: payload);
        var nullArgument = identity(arg: null);
        var nullResult = returnsNull(arg: payload);
        await Assert.That(ReferenceEquals(result, payload)).IsTrue();
        await Assert.That(nullArgument).IsNull();
        await Assert.That(nullResult).IsNull();
    }

    /// <summary>Multicast invocation keeps CLR order and the last callback's return value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MulticastRetainsOrderLastResultAndRemoval()
    {
        var log = new List<string>();
        var payload = new object();
        DispatcherOperationCallback first = arg =>
        {
            log.Add("first");
            return null;
        };
        DispatcherOperationCallback second = arg =>
        {
            log.Add(SecondLabel);
            return arg;
        };
        var callback = first;
        callback += second;
        var result = callback(payload);
        callback -= first;
        var remaining = callback is null ? null : callback(payload);
        await Assert.That(log).IsEquivalentTo(["first", SecondLabel, SecondLabel], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(ReferenceEquals(result, payload)).IsTrue();
        await Assert.That(ReferenceEquals(remaining, payload)).IsTrue();
    }

    /// <summary>A direct multicast failure retains its identity and stops later callbacks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectFailureStopsLaterCallbacks()
    {
        var expected = new InvalidOperationException("callback failure");
        var calls = new List<string>();
        DispatcherOperationCallback first = arg => throw expected;
        DispatcherOperationCallback second = arg =>
        {
            calls.Add("later");
            return arg;
        };
        var callback = first;
        callback += second;
        Exception? observed = null;
        try
        {
            _ = callback(null);
        }
        catch (InvalidOperationException error)
        {
            observed = error;
        }

        await Assert.That(ReferenceEquals(observed, expected)).IsTrue();
        await Assert.That(calls).IsEmpty();
    }

    /// <summary>The existing delegate overload queues on the owner and preserves its actual result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueuedCallbackRunsOnOwnerAndRetainsResult()
    {
        var dispatcher = new Dispatcher();
        var owner = Environment.CurrentManagedThreadId;
        var callbackThread = 0;
        var payload = new object();
        DispatcherOperationCallback callback = arg =>
        {
            Volatile.Write(ref callbackThread, Environment.CurrentManagedThreadId);
            return arg;
        };
        var operation = dispatcher.BeginInvoke(method: callback, args: [payload]);
        var task = operation.Task;
        var pending = operation.Status;
        dispatcher.Pump();
        var result = operation.Result;
        var completed = operation.Status;
        var stableTask = ReferenceEquals(task, operation.Task);
        var successful = task.IsCompletedSuccessfully;
        dispatcher.InvokeShutdown();
        await Assert.That(pending).IsEqualTo(DispatcherOperationStatus.Pending);
        await Assert.That(completed).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(Volatile.Read(ref callbackThread)).IsEqualTo(owner);
        await Assert.That(ReferenceEquals(result, payload)).IsTrue();
        await Assert.That(stableTask).IsTrue();
        await Assert.That(successful).IsTrue();
    }

    /// <summary>A preallocated argument slot transports a real null without changing existing overloads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueuedNullArgumentAndResultRemainNull()
    {
        var dispatcher = new Dispatcher();
        DispatcherOperationCallback callback = static arg => arg;
        var operation = dispatcher.BeginInvoke(method: callback, args: new object[1]);
        dispatcher.Pump();
        var result = operation.Result;
        var successful = operation.Task.IsCompletedSuccessfully;
        dispatcher.InvokeShutdown();
        await Assert.That(result).IsNull();
        await Assert.That(successful).IsTrue();
    }

    /// <summary>Queued failures retain their original base exception through existing legacy routing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueuedFailureUsesExistingTaskAndExceptionRoute()
    {
        var dispatcher = new Dispatcher();
        var expected = new InvalidOperationException("queued callback failure");
        Exception? routed = null;
        dispatcher.UnhandledException += (sender, args) =>
        {
            Volatile.Write(ref routed, args.Exception);
            args.Handled = true;
        };
        DispatcherOperationCallback callback = arg => throw expected;
        var operation = dispatcher.BeginInvoke(method: callback, args: new object[1]);
        dispatcher.Pump();
        var taskFault = operation.Task.Exception;
        var completed = operation.Status;
        dispatcher.InvokeShutdown();
        await Assert.That(completed).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(taskFault?.InnerExceptions.Count).IsEqualTo(1);
        await Assert.That(taskFault?.InnerException is System.Reflection.TargetInvocationException).IsTrue();
        await Assert.That(ReferenceEquals(taskFault?.InnerException, Volatile.Read(ref routed))).IsTrue();
        await Assert.That(ReferenceEquals(taskFault?.InnerException?.GetBaseException(), expected)).IsTrue();
        await Assert.That(ReferenceEquals(Volatile.Read(ref routed)?.GetBaseException(), expected)).IsTrue();
    }

    /// <summary>A physical foreign abort cancels pending work without invoking the callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignAbortDoesNotInvokePendingCallback()
    {
        var dispatcher = new Dispatcher();
        var calls = 0;
        DispatcherOperationCallback callback = arg =>
        {
            _ = Interlocked.Increment(ref calls);
            return arg;
        };
        var operation = dispatcher.BeginInvoke(method: callback, args: new object[1]);
        var won = false;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                won = operation.Abort();
            }
            catch (Exception error)
            {
                Volatile.Write(ref failure, error);
            }
        })
        { IsBackground = true };
        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(ThreadTimeoutSeconds));
        dispatcher.Pump();
        var canceled = operation.Task.IsCanceled;
        dispatcher.InvokeShutdown();
        await Assert.That(joined).IsTrue();
        await Assert.That(Volatile.Read(ref failure)).IsNull();
        await Assert.That(won).IsTrue();
        await Assert.That(canceled).IsTrue();
        await Assert.That(Volatile.Read(ref calls)).IsEqualTo(0);
    }

    /// <summary>Shutdown aborts the same pending delegate operation and leaves no callback execution.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShutdownCancelsPendingCallback()
    {
        var dispatcher = new Dispatcher();
        var calls = 0;
        DispatcherOperationCallback callback = arg =>
        {
            _ = Interlocked.Increment(ref calls);
            return arg;
        };
        var operation = dispatcher.BeginInvoke(method: callback, args: new object[1]);
        dispatcher.InvokeShutdown();
        var canceled = operation.Task.IsCanceled;
        var status = operation.Status;
        await Assert.That(canceled).IsTrue();
        await Assert.That(status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(Volatile.Read(ref calls)).IsEqualTo(0);
    }

    /// <summary>Generated asynchronous delegate methods follow the available CoreCLR policy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AsyncDelegateMethodsMatchStandardRuntimeControl()
    {
        DispatcherOperationCallback callback = static arg => arg;
        StandardCallback control = static arg => arg;
        await Assert.That(() => callback.BeginInvoke(null, null, null)).Throws<PlatformNotSupportedException>();
        await Assert.That(() => callback.EndInvoke(null)).Throws<PlatformNotSupportedException>();
        await Assert.That(() => control.BeginInvoke(new(), static result => { }, new())).Throws<PlatformNotSupportedException>();
        await Assert.That(() => control.EndInvoke(Task.CompletedTask)).Throws<PlatformNotSupportedException>();
    }

    /// <summary>Returns the supplied reference through a real method-bound delegate.</summary>
    /// <param name="arg">The optional argument.</param>
    /// <returns>The supplied reference.</returns>
    private static object? Identity(object? arg) => arg;

    /// <summary>Returns null through a real method-bound delegate.</summary>
    /// <param name="arg">The unused argument.</param>
    /// <returns>A null result.</returns>
    private static object? ReturnNull(object? arg) => null;
}
