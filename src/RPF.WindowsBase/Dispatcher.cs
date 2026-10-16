// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Threading;

/// <summary>Runs queued callbacks and timers on its owning thread.</summary>
public sealed partial class Dispatcher
{
    /// <summary>The failure reported when work requires a live dispatcher.</summary>
    private const string ShutdownMessage = "The dispatcher has shut down.";

    /// <summary>Stores current.</summary>
    [ThreadStatic]
    private static Dispatcher? _current;

    /// <summary>Stores owner.</summary>
    private readonly Thread _owner = Thread.CurrentThread;

    /// <summary>Stores gate.</summary>
    private readonly Lock _gate = new();

    /// <summary>Stores queue.</summary>
    private readonly PriorityQueue<DispatcherOperation, (int Priority, long Sequence)> _queue = new();

    /// <summary>Stores delayed.</summary>
    private readonly PriorityQueue<DispatcherOperation, (long Due, long Sequence)> _delayed = new();

    /// <summary>Stores timers.</summary>
    private readonly List<DispatcherTimer> _timers = [];

    /// <summary>Stores sequence.</summary>
    private long _sequence;

    /// <summary>Stores pumping.</summary>
    private bool _pumping;

    /// <summary>Stores shutdownStarted.</summary>
    private bool _shutdownStarted;

    /// <summary>Stores shutdownFinished.</summary>
    private bool _shutdownFinished;

    /// <summary>Counts owner-thread scopes that require a live dispatcher.</summary>
    private int _shutdownPreventionCount;

    /// <summary>Initializes a new instance of the <see cref="Dispatcher"/> class.</summary>
    public Dispatcher()
        : this(TimeProvider.System)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Dispatcher"/> class.</summary>
    /// <param name="timeProvider">The clock used by timers and delayed operations.</param>
    public Dispatcher(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        TimeProvider = timeProvider;
    }

    /// <summary>Occurs on the owner thread after new work is rejected and before pending work is reclaimed.</summary>
    public event EventHandler? ShutdownStarted;

    /// <summary>Occurs on the owner thread after pending work and timers have been reclaimed.</summary>
    public event EventHandler? ShutdownFinished;

    /// <summary>Occurs when a legacy queued callback throws on the owner thread.</summary>
    [SuppressMessage(
        "Roslynator",
        "RCS1159",
        Justification = "Verified WPF public metadata declares this event with its named dispatcher delegate; EventHandler<T> changes the event signature.")]
    [SuppressMessage(
        "StyleSharp",
        "SST2304",
        Justification = "Verified WPF public metadata declares this event with its named dispatcher delegate; EventHandler<T> changes the event signature.")]
    public event DispatcherUnhandledExceptionEventHandler? UnhandledException;

    /// <summary>Occurs before deciding whether to route a legacy callback failure.</summary>
    [SuppressMessage(
        "Roslynator",
        "RCS1159",
        Justification = "Verified WPF public metadata declares this event with its named dispatcher delegate; EventHandler<T> changes the event signature.")]
    [SuppressMessage(
        "StyleSharp",
        "SST2304",
        Justification = "Verified WPF public metadata declares this event with its named dispatcher delegate; EventHandler<T> changes the event signature.")]
    public event DispatcherUnhandledExceptionFilterEventHandler? UnhandledExceptionFilter;

    /// <summary>Gets the dispatcher for the current thread.</summary>
    public static Dispatcher CurrentDispatcher => _current ??= CreateCurrentDispatcher();

    /// <summary>Gets the clock used by this dispatcher.</summary>
    public TimeProvider TimeProvider { get; }

    /// <summary>Gets whether shutdown has started.</summary>
    public bool HasShutdownStarted
    {
        get
        {
            lock (_gate)
            {
                return _shutdownStarted;
            }
        }
    }

    /// <summary>Gets whether shutdown has completed.</summary>
    public bool HasShutdownFinished
    {
        get
        {
            lock (_gate)
            {
                return _shutdownFinished;
            }
        }
    }

    /// <summary>Gets the owning thread.</summary>
    public Thread Thread => _owner;

    /// <summary>Gets the monotonic time in TimeSpan ticks.</summary>
    internal long Timestamp => (long)((Int128)TimeProvider.GetTimestamp() * TimeSpan.TicksPerSecond / TimeProvider.TimestampFrequency);

    /// <summary>Requires an active or inactive dispatcher priority.</summary>
    /// <param name="priority">The priority to validate.</param>
    /// <param name="parameterName">The parameter name used for an invalid priority.</param>
    /// <exception cref="InvalidEnumArgumentException">The priority is outside the supported range.</exception>
#nullable disable annotations
    public static void ValidatePriority(DispatcherPriority priority, string parameterName)
#nullable restore annotations
    {
        if (priority is >= DispatcherPriority.Inactive and <= DispatcherPriority.Send)
        {
            return;
        }

        throw new InvalidEnumArgumentException(parameterName, (int)priority, typeof(DispatcherPriority));
    }

    /// <summary>Determines whether the caller owns this dispatcher.</summary>
    /// <returns>Whether the caller owns this dispatcher.</returns>
    public bool CheckAccess() => ReferenceEquals(_owner, Thread.CurrentThread);

    /// <summary>Requires access from the owning thread.</summary>
    public void VerifyAccess()
    {
        if (CheckAccess())
        {
            return;
        }

        throw new InvalidOperationException("Dispatcher access requires its owning thread.");
    }

    /// <summary>Queues a callback at normal priority.</summary>
    /// <param name="action">The callback.</param>
    /// <returns>The queued operation.</returns>
    public DispatcherOperation BeginInvoke(Action action) => BeginInvoke(action, DispatcherPriority.Normal);

    /// <summary>Queues a callback at the requested priority.</summary>
    /// <param name="action">The callback.</param>
    /// <param name="priority">The queue priority.</param>
    /// <returns>The queued operation.</returns>
    public DispatcherOperation BeginInvoke(Action action, DispatcherPriority priority) => Schedule(action, priority, Timestamp);

    /// <summary>Queues a delegate at normal priority.</summary>
    /// <param name="method">The callback.</param>
    /// <param name="args">The delegate arguments.</param>
    /// <returns>The queued operation.</returns>
    public DispatcherOperation BeginInvoke(Delegate method, params object[] args)
    {
        ArgumentNullException.ThrowIfNull(method);
        lock (_gate)
        {
            if (_shutdownStarted)
            {
                throw new InvalidOperationException(ShutdownMessage);
            }

            var operation = new DispatcherDelegateOperation(this, () => method.DynamicInvoke(args), DispatcherPriority.Normal);
            var sequence = _sequence++;
            _queue.Enqueue(operation, (-(int)DispatcherPriority.Normal, sequence));
            return operation;
        }
    }

    /// <summary>Queues a delegate at the requested priority.</summary>
    /// <param name="priority">The queue priority.</param>
    /// <param name="method">The callback.</param>
    /// <returns>The queued operation.</returns>
#nullable disable annotations
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Advanced)]
    public DispatcherOperation BeginInvoke(DispatcherPriority priority, Delegate method)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(method);
        ValidatePriority(priority, nameof(priority));
        lock (_gate)
        {
            if (_shutdownStarted)
            {
                throw new InvalidOperationException(ShutdownMessage);
            }

            var operation = new DispatcherDelegateOperation(this, () => method.DynamicInvoke(), priority);
            var sequence = _sequence++;
            _queue.Enqueue(operation, (-(int)priority, sequence));
            return operation;
        }
    }

    /// <summary>Queues a callback at normal priority.</summary>
    /// <param name="callback">The callback.</param>
    /// <returns>The queued operation.</returns>
    public DispatcherOperation InvokeAsync(Action callback) => InvokeAsync(callback, DispatcherPriority.Normal, CancellationToken.None);

    /// <summary>Queues a cancellable callback at normal priority.</summary>
    /// <param name="callback">The callback.</param>
    /// <param name="cancellationToken">Cancellation before execution.</param>
    /// <returns>The queued operation.</returns>
    public DispatcherOperation InvokeAsync(Action callback, CancellationToken cancellationToken) => InvokeAsync(callback, DispatcherPriority.Normal, cancellationToken);

    /// <summary>Queues a callback at the requested priority.</summary>
    /// <param name="callback">The callback.</param>
    /// <param name="priority">The queue priority.</param>
    /// <returns>The queued operation.</returns>
    public DispatcherOperation InvokeAsync(Action callback, DispatcherPriority priority) => InvokeAsync(callback, priority, CancellationToken.None);

    /// <summary>Queues an action and exposes its completion task.</summary>
    /// <param name="callback">The callback.</param>
    /// <param name="priority">The queue priority.</param>
    /// <param name="cancellationToken">Cancellation before execution.</param>
    /// <returns>The queued operation.</returns>
    public DispatcherOperation InvokeAsync(Action callback, DispatcherPriority priority, CancellationToken cancellationToken)
    {
        return Schedule(callback, priority, Timestamp, useUnhandledException: false, cancellationToken);
    }

    /// <summary>Queues a callback that produces a result at normal priority.</summary>
    /// <typeparam name="TResult">The callback result type.</typeparam>
    /// <param name="callback">The callback.</param>
    /// <returns>The queued operation.</returns>
#nullable disable annotations
    public DispatcherOperation<TResult> InvokeAsync<TResult>(Func<TResult> callback)
#nullable restore annotations
        => InvokeAsync(callback, DispatcherPriority.Normal, CancellationToken.None);

    /// <summary>Queues a callback that produces a result at the requested priority.</summary>
    /// <typeparam name="TResult">The callback result type.</typeparam>
    /// <param name="callback">The callback.</param>
    /// <param name="priority">The queue priority.</param>
    /// <returns>The queued operation.</returns>
#nullable disable annotations
    public DispatcherOperation<TResult> InvokeAsync<TResult>(Func<TResult> callback, DispatcherPriority priority)
#nullable restore annotations
        => InvokeAsync(callback, priority, CancellationToken.None);

    /// <summary>Queues a cancellable callback that produces a result.</summary>
    /// <typeparam name="TResult">The callback result type.</typeparam>
    /// <param name="callback">The callback.</param>
    /// <param name="priority">The queue priority.</param>
    /// <param name="cancellationToken">Cancellation before execution.</param>
    /// <returns>The queued operation.</returns>
#nullable disable annotations
    public DispatcherOperation<TResult> InvokeAsync<TResult>(Func<TResult> callback, DispatcherPriority priority, CancellationToken cancellationToken)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(callback);
        if (priority is < DispatcherPriority.Inactive or > DispatcherPriority.Send)
        {
            throw new ArgumentOutOfRangeException(nameof(priority));
        }

        DispatcherOperation<TResult> operation;
        lock (_gate)
        {
            if (_shutdownStarted)
            {
                throw new InvalidOperationException(ShutdownMessage);
            }

            operation = new(this, callback, priority);
            operation.RegisterCancellation(cancellationToken);
            var sequence = _sequence++;
            _queue.Enqueue(operation, (-(int)priority, sequence));
        }

        return operation;
    }

    /// <summary>Processes due timers and queued operations without nested pumping.</summary>
    public void Pump()
    {
        VerifyAccess();
        VerifyProcessingEnabled();
        if (_pumping || HasShutdownStarted)
        {
            return;
        }

        _pumping = true;
        try
        {
            PromoteDueOperations();

            while (TryDequeueOperation(out var operation))
            {
                ExecuteOperation(operation);
            }
        }
        finally
        {
            _pumping = false;
        }
    }

    /// <summary>Rejects future work and cancels pending operations.</summary>
    public void InvokeShutdown()
    {
        VerifyAccess();
        lock (_gate)
        {
            if (_shutdownStarted)
            {
                return;
            }

            if (_shutdownPreventionCount != 0)
            {
                throw new InvalidOperationException("Dispatcher shutdown is prevented by an active owner-thread operation.");
            }

            _shutdownStarted = true;
        }

        // Invoke outside the queue lock. One failing owner must not skip another owner's cleanup.
        var firstError = RaiseShutdownHandlers(ShutdownStarted);
        DispatcherOperation[] operations;
        DispatcherTimer[] timers;
        lock (_gate)
        {
            operations = DrainShutdownOperations();
            timers = _timers.ToArray();
            _timers.Clear();
        }

        firstError = AbortShutdownOperations(operations, firstError);
        firstError = StopShutdownTimers(timers, firstError);
        lock (_gate)
        {
            _shutdownFinished = true;
        }

        var finishedError = RaiseShutdownHandlers(ShutdownFinished);
        firstError ??= finishedError;

        ShutdownStarted = null;
        ShutdownFinished = null;
        if (firstError is null)
        {
            return;
        }

        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(firstError).Throw();
    }

    /// <summary>Retains the live dispatcher until an owner-thread operation finishes.</summary>
    internal void PreventShutdown()
    {
        VerifyAccess();
        lock (_gate)
        {
            if (_shutdownStarted)
            {
                throw new InvalidOperationException(ShutdownMessage);
            }

            checked
            {
                ++_shutdownPreventionCount;
            }
        }
    }

    /// <summary>Releases one owner-thread shutdown prevention scope.</summary>
    internal void AllowShutdown()
    {
        VerifyAccess();
        lock (_gate)
        {
            --_shutdownPreventionCount;
        }
    }

    /// <summary>Queues work using an absolute monotonic deadline.</summary>
    /// <param name="action">The callback.</param>
    /// <param name="priority">The queue priority.</param>
    /// <param name="dueTimestamp">The deadline in TimeSpan ticks.</param>
    /// <param name="useUnhandledException">Whether callback failures also reach the owner-thread exception route.</param>
    /// <param name="cancellationToken">Cancellation registered before the operation is published.</param>
    /// <returns>The queued operation.</returns>
    internal DispatcherOperation Schedule(Action action, DispatcherPriority priority, long dueTimestamp, bool useUnhandledException = true, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (priority is < DispatcherPriority.Inactive or > DispatcherPriority.Send)
        {
            throw new ArgumentOutOfRangeException(nameof(priority));
        }

        lock (_gate)
        {
            if (_shutdownStarted)
            {
                throw new InvalidOperationException(ShutdownMessage);
            }

            var operation = new DispatcherOperation(this, action, priority, useUnhandledException);
            operation.RegisterCancellation(cancellationToken);
            var sequence = _sequence++;
            if (dueTimestamp <= Timestamp)
            {
                _queue.Enqueue(operation, (-(int)priority, sequence));
            }
            else
            {
                _delayed.Enqueue(operation, (dueTimestamp, sequence));
            }

            return operation;
        }
    }

    /// <summary>Registers an enabled timer.</summary>
    /// <param name="timer">The timer.</param>
    internal void Register(DispatcherTimer timer)
    {
        VerifyAccess();
        lock (_gate)
        {
            if (_shutdownStarted)
            {
                throw new InvalidOperationException(ShutdownMessage);
            }

            _timers.Add(timer);
        }
    }

    /// <summary>Removes a stopped timer.</summary>
    /// <param name="timer">The timer.</param>
    internal void Unregister(DispatcherTimer timer)
    {
        VerifyAccess();
        lock (_gate)
        {
            for (var index = _timers.Count - 1; index >= 0; index--)
            {
                if (ReferenceEquals(_timers[index], timer))
                {
                    _timers.RemoveAt(index);
                }
            }
        }
    }

    /// <summary>Runs eligible work while an owner synchronously waits, including inside a callback.</summary>
    /// <param name="operation">The operation being awaited.</param>
    /// <param name="timeout">The actual elapsed time permitted, or infinite.</param>
    /// <returns>The operation state when it finishes or the deadline expires.</returns>
    internal DispatcherOperationStatus WaitForOperation(DispatcherOperation operation, TimeSpan timeout)
    {
        VerifyAccess();
        if (operation.Status == DispatcherOperationStatus.Pending && timeout != TimeSpan.Zero)
        {
            VerifyProcessingEnabled();
        }

        if (operation.Status == DispatcherOperationStatus.Executing)
        {
            throw new InvalidOperationException("An operation cannot wait for itself while it is executing.");
        }

        var wasPumping = _pumping;
        _pumping = true;
        var started = Stopwatch.GetTimestamp();
        try
        {
            while (operation.Status == DispatcherOperationStatus.Pending)
            {
                if (timeout != Timeout.InfiniteTimeSpan && Stopwatch.GetElapsedTime(started) >= timeout)
                {
                    break;
                }

                PromoteDueOperations();
                if (timeout != Timeout.InfiniteTimeSpan && Stopwatch.GetElapsedTime(started) >= timeout)
                {
                    break;
                }

                if (TryDequeueOperation(out var next))
                {
                    ExecuteOperation(next);
                }
                else
                {
                    operation.WaitForCompletion(TimeSpan.FromMilliseconds(1));
                }
            }

            return operation.Status;
        }
        finally
        {
            _pumping = wasPumping;
        }
    }

    /// <summary>Moves due timer and delayed work into the runnable priority queue.</summary>
    private void PromoteDueOperations()
    {
        lock (_gate)
        {
            var now = Timestamp;
            foreach (var timer in _timers)
            {
                timer.Pump(now);
            }

            while (_delayed.TryPeek(out _, out var due) && due.Due <= now)
            {
                var operation = _delayed.Dequeue();
                _queue.Enqueue(operation, (-(int)operation.Priority, due.Sequence));
            }
        }
    }

    /// <summary>Executes outside the queue lock and preserves legacy callback exception routing.</summary>
    /// <param name="operation">The claimed queue entry.</param>
    private void ExecuteOperation(DispatcherOperation operation)
    {
        var exception = operation.Execute();
        if (exception is null)
        {
            return;
        }

        HandleUnhandledException(exception);
    }

    /// <summary>Publishes a legacy callback failure or propagates the original exception.</summary>
    /// <param name="exception">The failed operation's exception.</param>
    private void HandleUnhandledException(Exception exception)
    {
        var filter = new DispatcherUnhandledExceptionFilterEventArgs(this, exception);
        UnhandledExceptionFilter?.Invoke(this, filter);
        if (filter.RequestCatch)
        {
            var args = new DispatcherUnhandledExceptionEventArgs(this, exception);
            UnhandledException?.Invoke(this, args);
            if (args.Handled)
            {
                return;
            }
        }

        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception).Throw();
    }

    /// <summary>Removes canceled queue heads before testing whether live inactive work blocks dispatch.</summary>
    /// <param name="operation">The next runnable operation, when one is available.</param>
    /// <returns>Whether an operation is ready for execution.</returns>
    private bool TryDequeueOperation([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out DispatcherOperation? operation)
    {
        VerifyProcessingEnabled();
        operation = null;
        lock (_gate)
        {
            if (_shutdownStarted)
            {
                return false;
            }

            while (_queue.TryPeek(out var current, out _))
            {
                if (current.Status == DispatcherOperationStatus.Aborted)
                {
                    _ = _queue.Dequeue();
                    continue;
                }

                if (current.Priority == DispatcherPriority.Inactive)
                {
                    return false;
                }

                operation = _queue.Dequeue();
                return true;
            }
        }

        return false;
    }

    /// <summary>Runs every shutdown owner while retaining the first handler failure.</summary>
    /// <param name="handlers">The snapshotted phase handlers.</param>
    /// <returns>The first failure, or null.</returns>
    private Exception? RaiseShutdownHandlers(EventHandler? handlers)
    {
        if (handlers is null)
        {
            return null;
        }

        Exception? firstError = null;
        var callbacks = handlers.GetInvocationList();
        for (var index = 0; index < callbacks.Length; index++)
        {
            var handler = (EventHandler)callbacks[index];
            try
            {
                handler(this, EventArgs.Empty);
            }
            catch (Exception exception)
            {
                firstError ??= exception;
            }
        }

        return firstError;
    }
}
