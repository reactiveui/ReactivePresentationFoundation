// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Aot.Smoke;

/// <summary>Exercises the WPF dispatcher on the owning and worker threads in the RPF Native AOT smoke application.</summary>
public sealed class DispatcherSmokeTests
{
    /// <summary>The value the delegate returns on the owning dispatcher.</summary>
    private const int InvokedValue = 42;

    /// <summary>The argument passed to the delegate overloads, whose result is one greater.</summary>
    private const int DelegateArgument = 41;

    /// <summary>Checks that synchronous invocation returns the delegate result on the owning dispatcher.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentDispatcherInvokeReturnsDelegateResult()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        await Assert.That(dispatcher.Thread).IsEqualTo(Thread.CurrentThread);
        await Assert.That(Dispatcher.FromThread(Thread.CurrentThread)).IsEqualTo(dispatcher);

        var value = dispatcher.Invoke(static () => InvokedValue);
        await Assert.That(value).IsEqualTo(InvokedValue);
    }

    /// <summary>Checks that the delegate overload of Invoke passes its arguments and returns the boxed result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelegateInvokeReturnsArgumentResult()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        Delegate method = new Func<int, int>(static value => value + 1);

        var result = dispatcher.Invoke(method, DelegateArgument);
        await Assert.That(result).IsEqualTo(DelegateArgument + 1);
    }

    /// <summary>Checks that the delegate overload of BeginInvoke completes with its result before a later queued frame exit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelegateBeginInvokeCompletesWithResultBeforeFrameExits()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var frame = new DispatcherFrame();
        Delegate method = new Func<int, int>(static value => value + 1);

        var operation = dispatcher.BeginInvoke(method, DelegateArgument);
        _ = dispatcher.BeginInvoke(() => frame.Continue = false);
        Dispatcher.PushFrame(frame);

        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(operation.Result).IsEqualTo(DelegateArgument + 1);
    }

    /// <summary>Checks that a delegate invoked from a worker thread runs on the owning dispatcher thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelegateInvokeFromWorkerThreadRunsOnOwningThread()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var owningThread = Thread.CurrentThread;
        var frame = new DispatcherFrame();
        Delegate method = new Func<Thread>(static () => Thread.CurrentThread);

        var worker = Task.Run(() =>
        {
            try
            {
                return (Thread?)dispatcher.Invoke(method);
            }
            finally
            {
                _ = dispatcher.BeginInvoke(() => frame.Continue = false);
            }
        });
        Dispatcher.PushFrame(frame);

        var executed = await worker;
        await Assert.That(executed).IsEqualTo(owningThread);
    }
}
