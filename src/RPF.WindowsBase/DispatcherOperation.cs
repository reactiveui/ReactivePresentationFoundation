// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Tracks completion and cancellation of a queued callback.</summary>
public partial class DispatcherOperation
{
    /// <summary>Determines whether callback failures also reach the dispatcher exception route.</summary>
    private readonly bool _useUnhandledException;

    /// <summary>Stores the original completion source or its lazy subscription carrier.</summary>
    private object _completion;

    /// <summary>Protects registration publication and cleanup only when a token can cancel.</summary>
    private Lock? _gate;

    /// <summary>Stores the callback until execution replaces it with the completed result.</summary>
    private object? _action;

    /// <summary>Stores status.</summary>
    private int _status;

    /// <summary>Stores registration.</summary>
    private CancellationTokenRegistration _registration;

    /// <summary>Initializes a new instance of the <see cref="DispatcherOperation"/> class.</summary>
    /// <param name="dispatcher">The dispatcher owning the operation.</param>
    /// <param name="action">The callback.</param>
    /// <param name="priority">The priority.</param>
    /// <param name="useUnhandledException">Whether failures reach the dispatcher exception route.</param>
    internal DispatcherOperation(Dispatcher dispatcher, Action action, DispatcherPriority priority, bool useUnhandledException)
        : this(dispatcher, action, priority, useUnhandledException, new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DispatcherOperation"/> class.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <param name="callback">The callback.</param>
    /// <param name="priority">The queue priority.</param>
    /// <param name="useUnhandledException">Whether callback failures use the legacy exception route.</param>
    /// <param name="completion">The operation's completion source.</param>
    internal DispatcherOperation(Dispatcher dispatcher, Delegate callback, DispatcherPriority priority, bool useUnhandledException, object completion)
    {
        Dispatcher = dispatcher;
        Volatile.Write(ref _action, callback);
        Priority = priority;
        _useUnhandledException = useUnhandledException;
        _completion = completion;
    }

    /// <summary>Gets the callback's completion task.</summary>
    public Task Task => CompletionTask;

    /// <summary>Gets the dispatcher to which this operation was posted.</summary>
#nullable disable annotations
    public Dispatcher Dispatcher { get; }
#nullable restore annotations

    /// <summary>Gets the current operation state.</summary>
    public DispatcherOperationStatus Status => (DispatcherOperationStatus)Volatile.Read(ref _status);

    /// <summary>Gets the requested queue priority.</summary>
    public DispatcherPriority Priority { get; }

    /// <summary>Gets the retained callback result after completion, or null while incomplete.</summary>
#nullable disable annotations
    public object Result
#nullable restore annotations
        => Status == DispatcherOperationStatus.Completed ? Volatile.Read(ref _action) : null;

    /// <summary>Gets the callback claimed by the executing operation.</summary>
    internal Delegate Callback => Status == DispatcherOperationStatus.Executing
        ? (Delegate)Volatile.Read(ref _action)!
        : throw new InvalidOperationException("Callback access requires an executing operation.");

    /// <summary>Gets the single completion source.</summary>
    internal object CompletionSource
    {
        get
        {
            var completion = Volatile.Read(ref _completion);
            return completion is EventState state ? state.Completion : completion;
        }
    }

    /// <summary>Gets the task without allocating an adapter for typed operations.</summary>
    internal virtual Task CompletionTask => ((TaskCompletionSource)CompletionSource).Task;

    /// <summary>Gets an awaiter for operation completion.</summary>
    /// <returns>The completion awaiter.</returns>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
    public System.Runtime.CompilerServices.TaskAwaiter GetAwaiter() => Task.GetAwaiter();

    /// <summary>Cancels the callback if execution has not started.</summary>
    /// <returns>Whether cancellation succeeded.</returns>
    public bool Abort() => Abort(CancellationToken.None);

    /// <summary>Waits for completion, processing eligible work when called by the owner.</summary>
    /// <returns>The terminal operation status.</returns>
    public DispatcherOperationStatus Wait() => Wait(Timeout.InfiniteTimeSpan);

    /// <summary>Waits for completion for at most the requested actual elapsed time.</summary>
    /// <param name="timeout">The maximum wait, or <see cref="Timeout.InfiniteTimeSpan"/>.</param>
    /// <returns>The operation status when it finishes or the timeout expires.</returns>
    public DispatcherOperationStatus Wait(TimeSpan timeout)
    {
        if (timeout < TimeSpan.Zero && timeout != Timeout.InfiniteTimeSpan)
        {
            throw new ArgumentOutOfRangeException(nameof(timeout));
        }

        if (Dispatcher.CheckAccess())
        {
            return Dispatcher.WaitForOperation(this, timeout);
        }

        WaitForCompletion(timeout);
        return Status;
    }

    /// <summary>Waits without running callbacks or rethrowing a completed task outcome.</summary>
    /// <param name="timeout">The maximum actual elapsed time, or infinite.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1315", Justification = "The canonical synchronous Wait API must block foreign callers; owner waits pump separately.")]
    internal void WaitForCompletion(TimeSpan timeout)
    {
        var started = Stopwatch.GetTimestamp();
        while (!Task.IsCompleted)
        {
            var remaining = timeout == Timeout.InfiniteTimeSpan ? Timeout.InfiniteTimeSpan : timeout - Stopwatch.GetElapsedTime(started);
            if (remaining != Timeout.InfiniteTimeSpan && remaining <= TimeSpan.Zero)
            {
                return;
            }

            var milliseconds = remaining == Timeout.InfiniteTimeSpan ? Timeout.Infinite : (int)Math.Min(int.MaxValue, Math.Ceiling(remaining.TotalMilliseconds));
            try
            {
                _ = Task.Wait(milliseconds);
            }
            catch (AggregateException) when (Task.IsCompleted)
            {
                // Wait reports status; typed Result and await preserve cancellation and the original failure.
                return;
            }
        }
    }

    /// <summary>Registers cancellation before execution.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    internal void RegisterCancellation(CancellationToken cancellationToken)
    {
        if (!cancellationToken.CanBeCanceled)
        {
            return;
        }

        // Registration has one producer before queue publication. Publish its gate before a token
        // can synchronously invoke Abort, including when it was canceled before this call.
        var gate = new Lock();
        Volatile.Write(ref _gate, gate);
        var registration = cancellationToken.UnsafeRegister(static (state, token) => _ = ((DispatcherOperation)state!).Abort(token), this);
        lock (gate)
        {
            _registration = registration;
            if (Status == DispatcherOperationStatus.Pending)
            {
                return;
            }

            _registration = default;
            _ = registration.Unregister();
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

        object? result = null;
        Exception? failure = null;
        EventHandler? completed = null;
        try
        {
            // Winning the status transition guarantees cancellation cannot claim this callback.
            result = InvokeDelegateCore();
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        finally
        {
            // Reuse the callback slot, preserving the original result object and value-type box.
            Volatile.Write(ref _action, failure is null ? result : null);
            UnregisterCancellation();

            // A task continuation must never observe an operation that still reports Executing.
            completed = CompleteStatus();
        }

        if (failure is null)
        {
            CompleteResult(result);
        }
        else
        {
            CompleteException(failure);
        }

        try
        {
            completed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            return _useUnhandledException && failure is not null ? failure : exception;
        }

        return _useUnhandledException ? failure : null;
    }

    /// <summary>Completes the operation successfully.</summary>
    /// <param name="result">The callback result.</param>
    internal virtual void CompleteResult(object? result) => ((TaskCompletionSource)CompletionSource).TrySetResult();

    /// <summary>Completes the operation with a callback failure.</summary>
    /// <param name="exception">The callback failure.</param>
    internal virtual void CompleteException(Exception exception) => ((TaskCompletionSource)CompletionSource).TrySetException(exception);

    /// <summary>Completes the operation after cancellation wins.</summary>
    /// <param name="cancellationToken">The token that won cancellation, or none for explicit abort.</param>
    internal virtual void CompleteCanceled(CancellationToken cancellationToken) => ((TaskCompletionSource)CompletionSource).TrySetCanceled(cancellationToken);

    /// <summary>Invokes the action associated with this operation.</summary>
    /// <returns>Null for an action callback.</returns>
#nullable disable annotations
    protected virtual object InvokeDelegateCore()
#nullable restore annotations
    {
        ((Action)Callback)();
        return null;
    }

    /// <summary>Claims cancellation while preserving the supplied token without storing it on every operation.</summary>
    /// <param name="cancellationToken">The token that canceled the operation.</param>
    /// <returns>Whether cancellation claimed the callback.</returns>
    private bool Abort(CancellationToken cancellationToken)
    {
        if (!TryAbortStatus(out var aborted))
        {
            return false;
        }

        _ = Interlocked.Exchange(ref _action, null);
        UnregisterCancellation();

        CompleteCanceled(cancellationToken);
        aborted?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Releases both directions of registration ownership before publishing task completion.</summary>
    private void UnregisterCancellation()
    {
        var gate = Volatile.Read(ref _gate);
        if (gate is null)
        {
            return;
        }

        lock (gate)
        {
            var registration = _registration;
            _registration = default;
            _ = registration.Unregister();
        }
    }
}
