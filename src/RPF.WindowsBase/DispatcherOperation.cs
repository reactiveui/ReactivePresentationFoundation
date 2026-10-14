// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Tracks completion and cancellation of a queued callback.</summary>
public sealed class DispatcherOperation
{
    /// <summary>Stores completion.</summary>
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Protects registration publication and cleanup.</summary>
    private readonly Lock _gate = new();

    /// <summary>Determines whether callback failures also reach the dispatcher exception route.</summary>
    private readonly bool _useUnhandledException;

    /// <summary>Stores the callback until cancellation or execution claims it.</summary>
    private Action? _action;

    /// <summary>Stores status.</summary>
    private int _status;

    /// <summary>Stores registration.</summary>
    private CancellationTokenRegistration _registration;

    /// <summary>Initializes a new instance of the <see cref="DispatcherOperation"/> class.</summary>
    /// <param name="action">The callback.</param>
    /// <param name="priority">The priority.</param>
    /// <param name="useUnhandledException">Whether failures reach the dispatcher exception route.</param>
    internal DispatcherOperation(Action action, DispatcherPriority priority, bool useUnhandledException)
    {
        _action = action;
        Priority = priority;
        _useUnhandledException = useUnhandledException;
    }

    /// <summary>Gets the callback's completion task.</summary>
    public Task Task => _completion.Task;

    /// <summary>Gets the current operation state.</summary>
    public DispatcherOperationStatus Status => (DispatcherOperationStatus)Volatile.Read(ref _status);

    /// <summary>Gets the requested queue priority.</summary>
    public DispatcherPriority Priority { get; }

    /// <summary>Gets an awaiter for operation completion.</summary>
    /// <returns>The completion awaiter.</returns>
    public System.Runtime.CompilerServices.TaskAwaiter GetAwaiter() => Task.GetAwaiter();

    /// <summary>Cancels the callback if execution has not started.</summary>
    /// <returns>Whether cancellation succeeded.</returns>
    public bool Abort()
    {
        if (Interlocked.CompareExchange(ref _status, (int)DispatcherOperationStatus.Aborted, (int)DispatcherOperationStatus.Pending) != (int)DispatcherOperationStatus.Pending)
        {
            return false;
        }

        _ = Interlocked.Exchange(ref _action, null);
        _ = _completion.TrySetCanceled();
        lock (_gate)
        {
            _ = _registration.Unregister();
        }

        return true;
    }

    /// <summary>Registers cancellation before execution.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    internal void RegisterCancellation(CancellationToken cancellationToken)
    {
        var registration = cancellationToken.UnsafeRegister(static state => _ = ((DispatcherOperation)state!).Abort(), this);
        lock (_gate)
        {
            _registration = registration;
            if (Status == DispatcherOperationStatus.Pending)
            {
                return;
            }

            _ = _registration.Unregister();
        }
    }

    /// <summary>Executes the pending callback and completes its public task.</summary>
    /// <returns>The legacy callback failure to route, or null for success or task-only faults.</returns>
    internal Exception? Execute()
    {
        if (Interlocked.CompareExchange(ref _status, (int)DispatcherOperationStatus.Executing, (int)DispatcherOperationStatus.Pending) != (int)DispatcherOperationStatus.Pending)
        {
            return null;
        }

        var action = Interlocked.Exchange(ref _action, null);
        try
        {
            // Winning the status transition guarantees cancellation cannot claim this callback.
            action!();
            _ = _completion.TrySetResult();
            return null;
        }
        catch (Exception exception)
        {
            _ = _completion.TrySetException(exception);
            return _useUnhandledException ? exception : null;
        }
        finally
        {
            Volatile.Write(ref _status, (int)DispatcherOperationStatus.Completed);
            lock (_gate)
            {
                _ = _registration.Unregister();
            }
        }
    }
}
