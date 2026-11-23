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
internal sealed class GtkDialogCallerBridge(
    Dispatcher caller,
    Func<bool> cancelled,
    Func<Func<bool>, bool> wait,
    Action<Func<bool>> drain)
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
        var operation = Post(invocation);
        var completed = WaitForCompletion(operation);
        ThrowOperationFailure(operation.Task);
        invocation.ThrowIfFailed();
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

    /// <summary>Posts caller work while retaining ownership if an observer throws during publication.</summary>
    /// <typeparam name="T">The callback result type.</typeparam>
    /// <param name="invocation">The callback admission state.</param>
    /// <returns>The published operation.</returns>
    private DispatcherOperation Post<T>(Invocation<T> invocation)
    {
        DispatcherOperation operation;
        try
        {
            operation = caller.InvokeAsync(invocation.Run);
        }
        catch (Exception publicationFailure)
        {
            if (invocation.Abandon())
            {
                try
                {
                    drain(() => invocation.Finished);
                }
                catch (Exception drainFailure)
                {
                    throw new AggregateException(publicationFailure, drainFailure);
                }
            }

            throw;
        }

        return operation;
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
            completed = wait(() => completion.IsCompleted);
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
