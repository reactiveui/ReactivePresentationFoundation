// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace Microsoft.Win32;

/// <summary>Runs application-owned dialog work on its caller while the GTK dispatcher remains responsive.</summary>
/// <param name="caller">The dispatcher owning the managed dialog.</param>
/// <param name="cancelled">Checks whether the dialog has been cancelled.</param>
/// <param name="wait">Pumps the worker until the predicate is true or the dialog is cancelled.</param>
/// <param name="drain">Pumps until the predicate is true, including after dialog cancellation or worker shutdown.</param>
/// <param name="mailbox">An optional native session queue that survives caller dispatcher shutdown.</param>
internal sealed class GtkDialogCallerBridge(
    Dispatcher caller,
    Func<bool> cancelled,
    Func<Func<bool>, bool> wait,
    Action<Func<bool>> drain,
    GtkDialogCallerMailbox? mailbox = null)
{
    /// <summary>Runs a callback on the caller and waits until it no longer owns dialog state.</summary>
    /// <typeparam name="T">The callback result type.</typeparam>
    /// <param name="callback">The caller-owned work.</param>
    /// <param name="result">The result when the callback completed without cancellation.</param>
    /// <returns>Whether the callback completed and the dialog remains active.</returns>
    internal bool TryInvoke<T>(Func<T> callback, out T? result)
    {
        ArgumentNullException.ThrowIfNull(callback);
        result = default;
        if (cancelled())
        {
            return false;
        }

        if (caller.CheckAccess())
        {
            result = callback();
            return !cancelled();
        }

        var invocation = new Invocation<T>(callback, cancelled);
        if (UseMailbox())
        {
            return TryInvokeMailbox(invocation, out result);
        }

        var operation = Post(invocation);
        var completed = WaitForInvocation(operation, invocation);
        ThrowOperationFailure(operation.Task);
        invocation.ThrowIfFailed();
        if (!invocation.Ran && UseMailbox() && !cancelled())
        {
            return TryInvokeMailbox(invocation, out result);
        }

        if (!completed || !invocation.Ran || cancelled())
        {
            return false;
        }

        result = invocation.Result;
        return true;
    }

    /// <summary>Preserves failures raised by dispatcher operation hooks.</summary>
    /// <param name="completion">The completed dispatcher task.</param>
    private static void ThrowOperationFailure(Task completion)
    {
        if (completion.Exception is not { } operationFailure)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(operationFailure.InnerExceptions.Count == 1 ? operationFailure.InnerExceptions[0] : operationFailure).Throw();
    }

    /// <summary>Retains both a wait failure and any failure encountered while draining.</summary>
    /// <param name="waitFailure">The initial wait failure, if any.</param>
    /// <param name="cleanupFailure">The drain failure, if any.</param>
    private static void ThrowFailures(Exception? waitFailure, Exception? cleanupFailure)
    {
        if (waitFailure is not null && cleanupFailure is not null)
        {
            throw new AggregateException(waitFailure, cleanupFailure);
        }

        if (waitFailure is not null)
        {
            ExceptionDispatchInfo.Capture(waitFailure).Throw();
        }

        if (cleanupFailure is null)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(cleanupFailure).Throw();
    }

    /// <summary>Checks whether the native session must deliver work independently of the dispatcher.</summary>
    /// <returns>Whether shutdown requires the session mailbox.</returns>
    private bool UseMailbox() => mailbox is not null && caller.IsShutdownStarting;

    /// <summary>Completes caller work through the admitted native session queue.</summary>
    /// <typeparam name="T">The callback result.</typeparam>
    /// <param name="invocation">The caller-owned action retained across dispatcher shutdown.</param>
    /// <param name="result">The completed callback result.</param>
    /// <returns>Whether the callback completed before cancellation.</returns>
    private bool TryInvokeMailbox<T>(Invocation<T> invocation, out T? result)
    {
        result = default;
        var posted = mailbox!.Post(invocation.Run);
        var completedInMailbox = false;
        Exception? waitFailure = null;
        try
        {
            completedInMailbox = wait(() => posted.Task.IsCompleted);
        }
        catch (Exception exception)
        {
            waitFailure = exception;
        }

        Exception? cleanupFailure = null;
        try
        {
            posted.Cancel();
            if (!posted.Task.IsCompleted)
            {
                drain(() => posted.Task.IsCompleted);
            }
        }
        catch (Exception exception)
        {
            cleanupFailure = exception;
        }

        try
        {
            ThrowOperationFailure(posted.Task);
            invocation.ThrowIfFailed();
        }
        catch (Exception callbackFailure)
        {
            cleanupFailure = cleanupFailure is null ? callbackFailure : new AggregateException(cleanupFailure, callbackFailure);
        }

        ThrowFailures(waitFailure, cleanupFailure);
        if (!completedInMailbox || !invocation.Ran || cancelled())
        {
            return false;
        }

        result = invocation.Result;
        return true;
    }

    /// <summary>Posts caller work while retaining ownership if an observer throws during publication.</summary>
    /// <typeparam name="T">The callback result type.</typeparam>
    /// <param name="invocation">The callback admission state.</param>
    /// <returns>The published operation.</returns>
    private DispatcherOperation Post<T>(Invocation<T> invocation)
    {
        DispatcherOperation operation;
        try
        {
            operation = caller.InvokeAsync(() => RunCallerInvocation(invocation));
        }
        catch (Exception publicationFailure)
        {
            Exception? cleanupFailure = null;
            if (invocation.Abandon())
            {
                try
                {
                    drain(() => invocation.Finished);
                }
                catch (Exception drainFailure)
                {
                    cleanupFailure = drainFailure;
                }
            }

            if (invocation.Failure is { } callbackFailure)
            {
                cleanupFailure = cleanupFailure is null ? callbackFailure : new AggregateException(cleanupFailure, callbackFailure);
            }

            ThrowFailures(publicationFailure, cleanupFailure);
            throw;
        }

        return operation;
    }

    /// <summary>Tracks the callback stack before application code can reenter native shutdown.</summary>
    /// <typeparam name="T">The callback result.</typeparam>
    /// <param name="invocation">The admitted caller operation.</param>
    private void RunCallerInvocation<T>(Invocation<T> invocation)
    {
        if (mailbox is null)
        {
            invocation.Run();
            return;
        }

        mailbox.Invoke(invocation.Run);
    }

    /// <summary>Retains an application callback failure when the worker wait also fails during ownership drain.</summary>
    /// <typeparam name="T">The callback result.</typeparam>
    /// <param name="operation">The published caller operation.</param>
    /// <param name="invocation">The separately captured callback outcome.</param>
    /// <returns>Whether the ordinary wait completed.</returns>
    private bool WaitForInvocation<T>(DispatcherOperation operation, Invocation<T> invocation)
    {
        try
        {
            return WaitForCompletion(operation);
        }
        catch (Exception exchangeFailure) when (invocation.Failure is { } callbackFailure)
        {
            throw new AggregateException(exchangeFailure, callbackFailure);
        }
    }

    /// <summary>Waits for completion and drains an already executing callback after interruption.</summary>
    /// <param name="operation">The caller operation.</param>
    /// <returns>Whether the ordinary wait completed.</returns>
    private bool WaitForCompletion(DispatcherOperation operation)
    {
        var completion = operation.Task;
        var completed = false;
        Exception? waitFailure = null;
        try
        {
            completed = wait(() => completion.IsCompleted || (UseMailbox() && operation.Status == DispatcherOperationStatus.Pending));
        }
        catch (Exception exception)
        {
            waitFailure = exception;
        }

        Exception? cleanupFailure = null;
        try
        {
            DrainOperation(operation, completion);
        }
        catch (Exception exception)
        {
            cleanupFailure = exception;
        }

        if ((waitFailure is not null || cleanupFailure is not null) && completion.Exception is { } operationFailure)
        {
            cleanupFailure = cleanupFailure is null ? operationFailure : new AggregateException(cleanupFailure, operationFailure);
        }

        ThrowFailures(waitFailure, cleanupFailure);
        return completed;
    }

    /// <summary>Aborts queued work or drains a callback that is already executing.</summary>
    /// <param name="operation">The caller operation.</param>
    /// <param name="completion">The operation completion task.</param>
    private void DrainOperation(DispatcherOperation operation, Task completion)
    {
        if (completion.IsCompleted)
        {
            return;
        }

        _ = operation.Abort();
        if (completion.IsCompleted)
        {
            return;
        }

        drain(() => completion.IsCompleted);
    }

    /// <summary>Captures an application callback outcome without throwing through the dispatcher.</summary>
    /// <typeparam name="T">The callback result type.</typeparam>
    /// <param name="callback">The caller-owned operation.</param>
    /// <param name="cancelled">Checks whether it may start.</param>
    private sealed class Invocation<T>(Func<T> callback, Func<bool> cancelled)
    {
        /// <summary>Serializes callback admission with failed queue publication.</summary>
        private readonly Lock _gate = new();

        /// <summary>The exception captured on the caller, if any.</summary>
        private ExceptionDispatchInfo? _failure;

        /// <summary>The callback while it is waiting for admission.</summary>
        private Func<T>? _callback = callback;

        /// <summary>The cancellation check while the callback is waiting for admission.</summary>
        private Func<bool>? _cancelled = cancelled;

        /// <summary>Whether failed publication prevents the callback from starting.</summary>
        private bool _abandoned;

        /// <summary>Whether an admitted callback has finished.</summary>
        private bool _finished;

        /// <summary>Gets whether the callback started.</summary>
        internal bool Ran { get; private set; }

        /// <summary>Gets whether the admitted callback has completed.</summary>
        internal bool Finished => Volatile.Read(ref _finished);

        /// <summary>Gets the callback result.</summary>
        internal T? Result { get; private set; }

        /// <summary>Gets an application failure after callback ownership has been drained.</summary>
        internal Exception? Failure => _failure?.SourceException;

        /// <summary>Executes on the application caller dispatcher.</summary>
        internal void Run()
        {
            Func<T> admittedCallback;
            Func<bool> admittedCancellation;
            lock (_gate)
            {
                if (_abandoned)
                {
                    return;
                }

                Ran = true;
                admittedCallback = _callback!;
                admittedCancellation = _cancelled!;
                _callback = null;
                _cancelled = null;
            }

            try
            {
                if (!admittedCancellation())
                {
                    Result = admittedCallback();
                }
            }
            catch (Exception exception)
            {
                _failure = ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                Volatile.Write(ref _finished, true);
            }
        }

        /// <summary>Prevents a not-yet-started callback and reports whether one needs draining.</summary>
        /// <returns>Whether a callback was admitted and has not yet finished.</returns>
        internal bool Abandon()
        {
            lock (_gate)
            {
                _abandoned = true;
                _callback = null;
                _cancelled = null;
                return Ran && !Finished;
            }
        }

        /// <summary>Rethrows a caller failure on the worker after callback completion.</summary>
        internal void ThrowIfFailed() => _failure?.Throw();
    }
}
