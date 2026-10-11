// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Tracks completion and cancellation of a queued callback.</summary>
public partial class DispatcherOperation
{
    /// <summary>Reserves a removed queue entry without exposing a new public status.</summary>
    private const int PriorityChanging = -1;

    /// <summary>Marks a queue publication that admits synchronous abort notifications.</summary>
    private const int HooksPublished = 1;

    /// <summary>Defers an early abort notification until the accepted operation has been posted.</summary>
    private const int HooksAbortedBeforePublication = 2;

    /// <summary>Determines whether callback failures also reach the dispatcher exception route.</summary>
    private readonly bool _useUnhandledException;

    /// <summary>Whether this operation owns a private task that no caller can observe.</summary>
    private readonly bool _observeFailure;

    /// <summary>Stores the original completion source or its lazy subscription carrier.</summary>
    private object _completion;

    /// <summary>Protects registration publication and cleanup only when a token can cancel.</summary>
    private Lock? _gate;

    /// <summary>Stores the callback until execution replaces it with the completed result.</summary>
    private object? _action;

    /// <summary>Stores the requested priority without adding an operation slot.</summary>
    private int _priority;

    /// <summary>Stores status.</summary>
    private int _status;

    /// <summary>Stages abortion until queue publication: zero unpublished, one published, two aborted before publication.</summary>
    private int _hookPublication;

    /// <summary>Stores registration.</summary>
    private CancellationTokenRegistration _registration;

    /// <summary>Initializes a new instance of the <see cref="DispatcherOperation"/> class.</summary>
    /// <param name="dispatcher">The dispatcher owning the operation.</param>
    /// <param name="action">The callback.</param>
    /// <param name="priority">The priority.</param>
    /// <param name="useUnhandledException">Whether failures reach the dispatcher exception route.</param>
    /// <param name="observeFailure">Whether to observe failures on an internally owned task.</param>
    internal DispatcherOperation(Dispatcher dispatcher, Action action, DispatcherPriority priority, bool useUnhandledException, bool observeFailure = false)
        : this(dispatcher, action, priority, useUnhandledException, new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously), observeFailure)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DispatcherOperation"/> class.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <param name="callback">The callback.</param>
    /// <param name="priority">The queue priority.</param>
    /// <param name="useUnhandledException">Whether callback failures use the legacy exception route.</param>
    /// <param name="completion">The operation's completion source.</param>
    /// <param name="observeFailure">Whether to observe failures on an internally owned task.</param>
    internal DispatcherOperation(Dispatcher dispatcher, Delegate callback, DispatcherPriority priority, bool useUnhandledException, object completion, bool observeFailure = false)
    {
        Dispatcher = dispatcher;
        Volatile.Write(ref _action, callback);
        _priority = (int)priority;
        _useUnhandledException = useUnhandledException;
        _observeFailure = observeFailure;
        _completion = completion;
    }

    /// <summary>Gets the callback's completion task.</summary>
    public Task Task => DispatcherOperationTasks.Track(CompletionTask, this);

    /// <summary>Gets the dispatcher to which this operation was posted.</summary>
#nullable disable annotations
    public Dispatcher Dispatcher { get; }
#nullable restore annotations

    /// <summary>Gets the current operation state.</summary>
    public DispatcherOperationStatus Status
    {
        get
        {
            var status = Volatile.Read(ref _status);
            return status == PriorityChanging ? DispatcherOperationStatus.Pending : (DispatcherOperationStatus)status;
        }
    }

    /// <summary>Gets or sets the requested queue priority while the operation remains queued.</summary>
    public DispatcherPriority Priority
    {
        get => (DispatcherPriority)Volatile.Read(ref _priority);
        set
        {
            Dispatcher.ValidatePriority(value, nameof(value));
            Dispatcher.SetOperationPriority(this, value);
        }
    }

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
    public System.Runtime.CompilerServices.TaskAwaiter GetAwaiter() => CompletionTask.GetAwaiter();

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

    /// <summary>Publishes a priority after queue ownership has admitted its change.</summary>
    /// <param name="priority">The accepted priority.</param>
    internal void SetPriorityCore(DispatcherPriority priority) => Volatile.Write(ref _priority, (int)priority);

    /// <summary>Reserves only an exact queue entry already removed under its dispatcher gate.</summary>
    /// <returns>Whether this queue mutation owns the pending status.</returns>
    internal bool TryBeginPriorityChange() =>
        Interlocked.CompareExchange(ref _status, PriorityChanging, (int)DispatcherOperationStatus.Pending) == (int)DispatcherOperationStatus.Pending;

    /// <summary>Releases the reservation before any callback or dispatcher gate release.</summary>
    internal void EndPriorityChange() => Volatile.Write(ref _status, (int)DispatcherOperationStatus.Pending);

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

    /// <summary>Admits synchronous abort notifications as part of accepted queue publication.</summary>
    /// <returns>Whether a completed early abortion still needs its hook notification.</returns>
    internal bool PublishHookState() => Interlocked.Exchange(ref _hookPublication, HooksPublished) == HooksAbortedBeforePublication;

    /// <summary>Publishes posting before releasing an early cancellation's terminal notification.</summary>
    /// <param name="abortedBeforePublication">Whether cancellation finished before queue publication.</param>
    internal void PublishHooks(bool abortedBeforePublication)
    {
        Exception? failure = null;
        try
        {
            Dispatcher.ExistingHooks?.RaisePosted(this);
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        if (abortedBeforePublication)
        {
            try
            {
                Dispatcher.ExistingHooks?.RaiseAborted(this);
            }
            catch (Exception exception)
            {
                failure ??= exception;
            }
        }

        ThrowHookFailure(failure);
    }

    /// <summary>Executes the pending callback and completes its public task.</summary>
    /// <returns>The legacy callback failure to route, or null for success or task-only faults.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "StyleSharp",
        "SST2490",
        Justification = "Separate catches attempt both terminal notifications while preserving the earlier failure.")]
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
            Dispatcher.ExistingHooks?.RaiseStarted(this);
            result = InvokeInOperationContext();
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
            CompleteFailure(failure);
        }

        var notificationFailure = _useUnhandledException ? failure : null;
        try
        {
            completed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            notificationFailure ??= exception;
        }

        try
        {
            Dispatcher.ExistingHooks?.RaiseCompleted(this);
        }
        catch (Exception exception)
        {
            notificationFailure ??= exception;
        }

        return notificationFailure;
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

    /// <summary>Propagates the earliest notification failure after all required notifications were attempted.</summary>
    /// <param name="failure">The first failure, or null after successful notification.</param>
    private static void ThrowHookFailure(Exception? failure)
    {
        if (failure is null)
        {
            return;
        }

        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>Runs the callback with the dispatcher synchronization context that the compatibility switches select.</summary>
    /// <returns>The callback result.</returns>
    private object? InvokeInOperationContext()
    {
        var previous = Dispatcher.EnterOperationSynchronizationContext(Priority);
        try
        {
            return InvokeDelegateCore();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    /// <summary>Completes a failure and observes internally owned tasks without changing their outcome.</summary>
    /// <param name="exception">The callback failure.</param>
    private void CompleteFailure(Exception exception)
    {
        CompleteException(exception);
        if (!_observeFailure)
        {
            return;
        }

        // Internally owned operations have no task consumer; the dispatcher still routes the original failure.
        _ = CompletionTask.Exception;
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

        // An inactive operation never runs, so abandoning it leaves no work for the loop to find.
        if (Priority != DispatcherPriority.Inactive)
        {
            Dispatcher.WakePresentationLoop();
        }

        CompleteCanceled(cancellationToken);
        Exception? failure = null;
        try
        {
            aborted?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        if (Interlocked.CompareExchange(ref _hookPublication, HooksAbortedBeforePublication, 0) == HooksPublished)
        {
            try
            {
                Dispatcher.ExistingHooks?.RaiseAborted(this);
            }
            catch (Exception exception)
            {
                failure ??= exception;
            }
        }

        ThrowHookFailure(failure);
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
