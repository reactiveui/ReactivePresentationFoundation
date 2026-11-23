// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;
using Executor = Microsoft.Win32.GtkDialogExecutor;

namespace RPF.GtkDialogExecutorValidation;

/// <summary>Checks the production GTK caller bridge in the isolated native child.</summary>
public sealed partial class GtkDialogExecutorNativeTests
{
    /// <summary>Checks that GTK keeps pumping after cancellation until an active caller returns.</summary>
    /// <param name="executor">The process's GTK dispatcher.</param>
    /// <returns>The asynchronous test.</returns>
    private static async Task VerifyNativeCallerDrain(Executor executor)
    {
        var ready = new TaskCompletionSource<Dispatcher>(TaskCreationOptions.RunContinuationsAsynchronously);
        var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource<DispatcherFrame>(TaskCreationOptions.RunContinuationsAsynchronously);
        var workerBarrier = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var nativeAfterCancel = new TaskCompletionSource<Thread>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cancellation = new CancellationTokenSource();
        using var callbackStop = new CancellationTokenSource();
        using var callerStop = new CancellationTokenSource();
        var callerThread = new Thread(() => RunCaller(ready, stopped, callerStop.Token)) { IsBackground = true };
        callerThread.Start();
        Exception? failure = null;
        Exception? cleanup = null;
        try
        {
            var caller = await ready.Task.WaitAsync(Timeout);
            var operation = executor.InvokeAsync(() => RunNativeCallerExchange(
                caller,
                entered,
                workerBarrier.Task,
                nativeAfterCancel,
                callbackStop.Token,
                cancellation.Token));
            await WaitForSignal(entered.Task, operation);
            var callbackFrame = await entered.Task;
            await cancellation.CancelAsync();
            _ = await executor.InvokeAsync(() => workerBarrier.TrySetResult()).WaitAsync(Timeout);
            await WaitForSignal(nativeAfterCancel.Task, operation);
            var gtkThread = await nativeAfterCancel.Task;
            await Assert.That(operation.IsCompleted).IsFalse();
            callbackFrame.Continue = false;
            var result = await operation.WaitAsync(Timeout);
            await Assert.That(result.Completed).IsFalse();
            await Assert.That(result.Worker).IsSameReferenceAs(gtkThread);
            await Assert.That(result.Callback).IsSameReferenceAs(callerThread);
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        finally
        {
            try
            {
                await callbackStop.CancelAsync();
                await callerStop.CancelAsync();
                await stopped.Task.WaitAsync(Timeout);
            }
            catch (Exception exception)
            {
                cleanup = exception;
            }
        }

        ThrowFailures(failure, cleanup);
    }

    /// <summary>Runs an independent caller dispatcher.</summary>
    /// <param name="ready">Receives the dispatcher.</param>
    /// <param name="stopped">Receives its termination.</param>
    /// <param name="stop">Requests dispatcher shutdown, including before startup.</param>
    private static void RunCaller(TaskCompletionSource<Dispatcher> ready, TaskCompletionSource stopped, CancellationToken stop)
    {
        try
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            using var registration = stop.UnsafeRegister(static state => ((Dispatcher)state!).BeginInvokeShutdown(DispatcherPriority.Send), dispatcher);
            _ = ready.TrySetResult(dispatcher);
            Dispatcher.Run();
            _ = stopped.TrySetResult();
        }
        catch (Exception exception)
        {
            _ = ready.TrySetException(exception);
            _ = stopped.TrySetException(exception);
        }
    }

    /// <summary>Uses the actual presentation assembly's caller bridge and GTK drain.</summary>
    /// <param name="caller">The managed caller dispatcher.</param>
    /// <param name="entered">Receives the caller callback frame.</param>
    /// <param name="workerBarrier">Signals worker-dispatcher work that ran after cancellation.</param>
    /// <param name="nativeAfterCancel">Receives a GLib callback after cancellation.</param>
    /// <param name="callbackStop">Ends the test callback even if startup races cleanup.</param>
    /// <param name="token">The GTK lifetime cancellation.</param>
    /// <returns>The bridge result and thread observations.</returns>
    private static (bool Completed, Thread Worker, Thread? Callback) RunNativeCallerExchange(
        Dispatcher caller,
        TaskCompletionSource<DispatcherFrame> entered,
        Task workerBarrier,
        TaskCompletionSource<Thread> nativeAfterCancel,
        CancellationToken callbackStop,
        CancellationToken token)
    {
        var assembly = typeof(OpenFolderDialog).Assembly;
        var lifetimeType = assembly.GetType("Microsoft.Win32.GtkDialogOwnerLifetime", throwOnError: true)!;
        using var lifetime = (IDisposable)Activator.CreateInstance(
            lifetimeType,
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [null, token],
            null)!;
        var isCancelled = lifetimeType.GetProperty("IsCancelled", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var loop = assembly.GetType("Microsoft.Win32.GtkDialogLoop", throwOnError: true)!;
        var bridge = loop.GetMethod("CreateCallerBridge", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [caller, lifetime])!;
        var invoke = bridge.GetType().GetMethod("TryInvoke", BindingFlags.Instance | BindingFlags.NonPublic)!.MakeGenericMethod(typeof(bool));
        Thread? callbackThread = null;
        Func<bool> callback = () =>
        {
            callbackThread = Thread.CurrentThread;
            var frame = new DispatcherFrame(exitWhenRequested: false);
            using var registration = callbackStop.UnsafeRegister(static state => ((DispatcherFrame)state!).Continue = false, frame);
            _ = entered.TrySetResult(frame);
            Dispatcher.PushFrame(frame);
            return true;
        };
        var fired = false;
        TimeoutCallback tick = data =>
        {
            GC.KeepAlive(data);
            if (!workerBarrier.IsCompleted || !(bool)isCancelled.GetValue(lifetime)!)
            {
                return 1;
            }

            fired = true;
            _ = nativeAfterCancel.TrySetResult(Thread.CurrentThread);
            return 0;
        };
        var source = NativeMethods.AddTimeout(Interval, Marshal.GetFunctionPointerForDelegate(tick), 0);
        try
        {
            object?[] args = [callback, null];
            var completed = (bool)invoke.Invoke(bridge, args)!;
            return (completed, Thread.CurrentThread, callbackThread);
        }
        finally
        {
            if (!fired && source != 0)
            {
                _ = NativeMethods.RemoveSource(source);
            }

            GC.KeepAlive(tick);
        }
    }

    /// <summary>Reports an early worker failure without waiting for a signal that cannot arrive.</summary>
    /// <param name="signal">The expected observation.</param>
    /// <param name="operation">The worker operation being observed.</param>
    /// <returns>The asynchronous wait.</returns>
    private static async Task WaitForSignal(Task signal, Task operation)
    {
        var winner = await Task.WhenAny(signal, operation).WaitAsync(Timeout);
        if (!ReferenceEquals(winner, operation))
        {
            return;
        }

        await operation;
        throw new InvalidOperationException("The GTK caller exchange ended before the expected observation.");
    }
}
