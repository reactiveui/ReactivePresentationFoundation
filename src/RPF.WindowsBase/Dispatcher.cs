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

    /// <summary>Captures the timer order until a timer is registered or removed.</summary>
    private DispatcherTimer[]? _timerSnapshot;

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

    /// <summary>Occurs on the owner thread before shutdown is marked as started.</summary>
    public event EventHandler? ShutdownStarted;

    /// <summary>Occurs on the owner thread before shutdown is marked as finished and pending work is reclaimed.</summary>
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

    /// <summary>Retires owner-thread resources after public shutdown notifications have completed.</summary>
    internal event EventHandler? ShutdownResources;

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

    /// <summary>Gets whether shutdown has been admitted, including while its starting handlers run.</summary>
    internal bool IsShutdownStarting
    {
        get
        {
            lock (_gate)
            {
                return _startingShutdown;
            }
        }
    }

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
#nullable disable annotations
    public DispatcherOperation BeginInvoke(Delegate method, params object[] args)
#nullable restore annotations
        => BeginLegacyDelegate(DispatcherPriority.Normal, method, args);

    /// <summary>Queues a delegate at the requested priority.</summary>
    /// <param name="priority">The queue priority.</param>
    /// <param name="method">The callback.</param>
    /// <returns>The queued operation.</returns>
#nullable disable annotations
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public DispatcherOperation BeginInvoke(DispatcherPriority priority, Delegate method)
#nullable restore annotations
        => BeginLegacyDelegate(priority, method, null);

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
        ArgumentNullException.ThrowIfNull(callback);
        ValidatePriority(priority, nameof(priority));
        var operation = new DispatcherOperation(this, callback, priority, useUnhandledException: false);
        _ = PostOperation(operation, cancellationToken: cancellationToken);
        return operation;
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
        ValidatePriority(priority, nameof(priority));
        var operation = new DispatcherOperation<TResult>(this, callback, priority);
        _ = PostOperation(operation, cancellationToken: cancellationToken);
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

            while (!HasShutdownStarted && TryDequeueOperation(out var operation))
            {
                ExecuteOperation(operation);
            }
        }
        finally
        {
            _pumping = false;
        }
    }

    /// <summary>Initiates shutdown on the owner thread and cancels pending work when its frames exit.</summary>
    public void InvokeShutdown()
    {
        if (!CheckAccess())
        {
            _ = LegacyInvoke((Action)InvokeShutdown, DispatcherPriority.Send, Timeout.InfiniteTimeSpan, null);
            return;
        }

        lock (_gate)
        {
            if (_startingShutdown)
            {
                return;
            }

            if (_shutdownPreventionCount != 0)
            {
                throw new InvalidOperationException("Dispatcher shutdown is prevented by an active owner-thread operation.");
            }

            _startingShutdown = true;
        }

        // Invoke outside the queue lock. One failing owner must not skip another owner's cleanup.
        _shutdownError = RaiseShutdownHandlers(ShutdownStarted);
        lock (_gate)
        {
            _shutdownStarted = true;
        }

        if (_frameDepth == 0 && _shutdownCompletionDeferrals == 0)
        {
            CompleteShutdown();
        }
        else
        {
            _shutdownExecutionContext = ExecutionContext.Capture();
        }
    }

    /// <summary>Retains the live dispatcher until an owner-thread operation finishes.</summary>
    internal void PreventShutdown()
    {
        VerifyAccess();
        lock (_gate)
        {
            if (_startingShutdown)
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
    /// <param name="observeFailure">Whether the dispatcher should observe the internally owned task failure.</param>
    /// <param name="cancellationToken">Cancellation registered before the operation is published.</param>
    /// <returns>The queued operation.</returns>
    internal DispatcherOperation Schedule(
        Action action,
        DispatcherPriority priority,
        long dueTimestamp,
        bool useUnhandledException = true,
        bool observeFailure = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (priority is < DispatcherPriority.Inactive or > DispatcherPriority.Send)
        {
            throw new ArgumentOutOfRangeException(nameof(priority));
        }

        var operation = new DispatcherOperation(this, action, priority, useUnhandledException, observeFailure);
        if (!PostOperation(operation, dueTimestamp, cancellationToken))
        {
            var exception = new InvalidOperationException(ShutdownMessage);
            exception.Data[DispatcherShutdownMarker.DataKey] = true;
            throw exception;
        }

        return operation;
    }

    /// <summary>Registers an enabled timer from any thread; a finished dispatcher ignores the registration.</summary>
    /// <param name="timer">The timer.</param>
    internal void Register(DispatcherTimer timer)
    {
        lock (_gate)
        {
            if (!_shutdownFinished)
            {
                _timers.Add(timer);
                _timerSnapshot = null;
            }
        }
    }

    /// <summary>Removes an aborted operation from the ready queue so that it does not outlive its owner.</summary>
    /// <param name="operation">The aborted operation.</param>
    internal void RemoveAbortedOperation(DispatcherOperation operation)
    {
        lock (_gate)
        {
            _ = _queue.Remove(operation, out _, out _, ReferenceEqualityComparer.Instance);
        }
    }

    /// <summary>Removes a stopped timer; any thread may call it.</summary>
    /// <param name="timer">The timer.</param>
    internal void Unregister(DispatcherTimer timer)
    {
        lock (_gate)
        {
            for (var index = _timers.Count - 1; index >= 0; index--)
            {
                if (ReferenceEquals(_timers[index], timer))
                {
                    _timers.RemoveAt(index);
                    _timerSnapshot = null;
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

    /// <summary>Publishes a legacy callback failure or propagates the original exception.</summary>
    /// <param name="exception">The failed operation's exception.</param>
    internal void HandleUnhandledException(Exception exception)
    {
        if (RaiseUnhandledException(exception))
        {
            return;
        }

        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception).Throw();
    }

    /// <summary>Moves due timer and delayed work into the runnable priority queue.</summary>
    private void PromoteDueOperations()
    {
        var now = Timestamp;
        DispatcherTimer[] timers;
        lock (_gate)
        {
            timers = _timerSnapshot ??= _timers.ToArray();
        }

        foreach (var timer in timers)
        {
            timer.Pump(now);
        }

        lock (_gate)
        {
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

        if (exception.Data.Contains(LegacyRoutedFailureKey))
        {
            // The legacy callback already published this failure, so only the original exception propagates.
            exception.Data.Remove(LegacyRoutedFailureKey);
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception).Throw();
        }

        HandleUnhandledException(exception);
    }

    /// <summary>Publishes a failure through the dispatcher filter and handled-exception event.</summary>
    /// <param name="exception">The failure to publish.</param>
    /// <returns>Whether a handler accepted the failure.</returns>
    private bool RaiseUnhandledException(Exception exception)
    {
        var filter = new DispatcherUnhandledExceptionFilterEventArgs(this, exception);
        UnhandledExceptionFilter?.Invoke(this, filter);
        if (!filter.RequestCatch)
        {
            return false;
        }

        var args = new DispatcherUnhandledExceptionEventArgs(this, exception);
        UnhandledException?.Invoke(this, args);
        return args.Handled;
    }

    /// <summary>Removes canceled queue heads before testing whether live inactive work blocks dispatch.</summary>
    /// <param name="operation">The next runnable operation, when one is available.</param>
    /// <returns>Whether an operation is ready for execution.</returns>
    private bool TryDequeueOperation([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out DispatcherOperation? operation)
    {
        operation = null;
        while (true)
        {
            VerifyProcessingEnabled();
            lock (_gate)
            {
                if (_shutdownFinished)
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
                        break;
                    }

                    _inactive = false;
                    operation = _queue.Dequeue();
                    return true;
                }

                if (_inactive)
                {
                    return false;
                }

                _inactive = true;
            }

            ExistingHooks?.RaiseInactive();
            Interop.ComponentDispatcher.RaiseIdle();
        }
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
