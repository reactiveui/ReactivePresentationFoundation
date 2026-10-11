// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace Microsoft.Win32;

/// <summary>Retains one native dialog's caller work independently of dispatcher shutdown.</summary>
/// <param name="caller">The original synchronous caller.</param>
internal sealed class GtkDialogCallerMailbox(Dispatcher caller) : IDisposable
{
    /// <summary>The idle native event slice in milliseconds.</summary>
    private const int WaitMilliseconds = 10;

    /// <summary>The synchronous native waits currently active on this caller thread.</summary>
    [ThreadStatic]
    private static WaitScope? _activeWait;

    /// <summary>Protects queue admission and the wake signal's lifetime.</summary>
    private readonly Lock _gate = new();

    /// <summary>The admitted session callbacks.</summary>
    private readonly Queue<Operation> _pending = new();

    /// <summary>Wakes the native modal wait without scheduling dispatcher work.</summary>
    private readonly AutoResetEvent _wake = new(false);

    /// <summary>Whether the session has released its queue.</summary>
    private bool _disposed;

    /// <summary>The nesting of application callbacks on the caller.</summary>
    private int _invoking;

    /// <summary>Gets whether shutdown is reentering an application callback.</summary>
    internal bool IsInvoking => _invoking != 0;

    /// <summary>Gets whether this session owns the innermost native wait.</summary>
    internal bool IsInnermost => ReferenceEquals(_activeWait?.Mailbox, this);

    /// <inheritdoc />
    public void Dispose()
    {
        caller.VerifyAccess();
        lock (_gate)
        {
            _disposed = true;
            while (_pending.TryDequeue(out var operation))
            {
                operation.Cancel();
            }

            _wake.Dispose();
        }
    }

    /// <summary>Services only caller queues belonging to currently admitted native waits.</summary>
    internal static void DrainActive()
    {
        for (var scope = _activeWait; scope is not null; scope = scope.Previous)
        {
            scope.Mailbox.Drain();
        }
    }

    /// <summary>Retains a nested native wait on its original caller thread.</summary>
    internal void EnterWait()
    {
        caller.VerifyAccess();
        _activeWait = new(this, _activeWait);
    }

    /// <summary>Restores the enclosing synchronous wait after native cleanup finishes.</summary>
    internal void ExitWait()
    {
        caller.VerifyAccess();
        _activeWait = _activeWait!.Previous;
    }

    /// <summary>Admits work only for this still-running synchronous native invocation.</summary>
    /// <param name="callback">The caller-owned work.</param>
    /// <returns>The cancellable invocation.</returns>
    internal Operation Post(Action callback)
    {
        var operation = new Operation(callback);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _pending.Enqueue(operation);
            _ = _wake.Set();
        }

        return operation;
    }

    /// <summary>Runs a bounded slice on the original caller, including after dispatcher shutdown.</summary>
    internal void Drain()
    {
        const int CallbackBudget = 128;
        caller.VerifyAccess();
        for (var index = 0; index < CallbackBudget; index++)
        {
            Operation operation;
            lock (_gate)
            {
                if (!_pending.TryDequeue(out operation!))
                {
                    return;
                }
            }

            Invoke(operation.Run);
        }
    }

    /// <summary>Tracks application callback ownership through both live and finished dispatcher paths.</summary>
    /// <param name="callback">The admitted caller-owned work.</param>
    internal void Invoke(Action callback)
    {
        caller.VerifyAccess();
        _invoking++;
        var previousContext = SynchronizationContext.Current;
        try
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(caller));
            callback();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
            _invoking--;
        }
    }

    /// <summary>Yields the original caller between bounded dispatcher and native event slices.</summary>
    internal void WaitForWork() => _ = _wake.WaitOne(TimeSpan.FromMilliseconds(WaitMilliseconds));

    /// <summary>Owns callback admission and completion independently of a dispatcher operation.</summary>
    /// <param name="callback">The application callback.</param>
    internal sealed class Operation(Action callback)
    {
        /// <summary>The completion published after callback ownership is released.</summary>
        private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>The callback until it is admitted or cancelled.</summary>
        private Action? _callback = callback;

        /// <summary>Gets the callback completion.</summary>
        internal Task Task => _completion.Task;

        /// <summary>Cancels a queued callback without interrupting one already executing.</summary>
        internal void Cancel()
        {
            if (Interlocked.Exchange(ref _callback, null) is null)
            {
                return;
            }

            _ = _completion.TrySetCanceled();
        }

        /// <summary>Executes an admitted callback at most once.</summary>
        internal void Run()
        {
            var admitted = Interlocked.Exchange(ref _callback, null);
            if (admitted is null)
            {
                return;
            }

            try
            {
                admitted();
                _ = _completion.TrySetResult();
            }
            catch (Exception exception)
            {
                _ = _completion.TrySetException(exception);
            }
        }
    }

    /// <summary>Restores the enclosing native wait when a nested invocation returns.</summary>
    /// <param name="mailbox">The retained session queue.</param>
    /// <param name="previous">The enclosing synchronous wait.</param>
    private sealed class WaitScope(GtkDialogCallerMailbox mailbox, WaitScope? previous)
    {
        /// <summary>Gets the retained caller queue.</summary>
        internal GtkDialogCallerMailbox Mailbox { get; } = mailbox;

        /// <summary>Gets the enclosing native wait.</summary>
        internal WaitScope? Previous { get; } = previous;
    }
}
