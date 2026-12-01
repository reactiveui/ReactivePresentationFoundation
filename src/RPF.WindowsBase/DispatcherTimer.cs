// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using TimerDispatcher = System.Windows.Threading.Dispatcher;

namespace System.Windows.Threading;

/// <summary>Raises timer callbacks on the dispatcher thread.</summary>
public class DispatcherTimer
{
    /// <summary>Stores dispatcher.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>Stores priority.</summary>
    private readonly DispatcherPriority _priority;

    /// <summary>Reuses the dispatcher callback for every queued tick.</summary>
    private readonly Action _tickAction;

    /// <summary>Stores next.</summary>
    private long _next;

    /// <summary>Stores pending.</summary>
    private DispatcherOperation? _pending;

    /// <summary>Stores enabled state without recursively invoking the public setter.</summary>
    private bool _isEnabled;

    /// <summary>Initializes a new instance of the <see cref="DispatcherTimer"/> class.</summary>
    public DispatcherTimer()
        : this(DispatcherPriority.Background)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DispatcherTimer"/> class.</summary>
    /// <param name="priority">The callback priority.</param>
    public DispatcherTimer(DispatcherPriority priority)
        : this(priority, TimerDispatcher.CurrentDispatcher)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DispatcherTimer"/> class.</summary>
    /// <param name="priority">The callback priority.</param>
    /// <param name="dispatcher">The owning dispatcher.</param>
    public DispatcherTimer(DispatcherPriority priority, Dispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        if (priority is < DispatcherPriority.Inactive or > DispatcherPriority.Send)
        {
            throw new ArgumentOutOfRangeException(nameof(priority));
        }

        _dispatcher = dispatcher;
        _priority = priority;
        _tickAction = RaiseTick;
    }

    /// <summary>Initializes a new instance of the <see cref="DispatcherTimer"/> class and starts it with the supplied callback.</summary>
    /// <param name="interval">The period between ticks, from zero through <see cref="int.MaxValue"/> milliseconds.</param>
    /// <param name="priority">The callback priority.</param>
    /// <param name="callback">The handler to invoke when the interval expires.</param>
    /// <param name="dispatcher">The owning dispatcher.</param>
    public DispatcherTimer(TimeSpan interval, DispatcherPriority priority, EventHandler callback, Dispatcher dispatcher)
        : this(priority, dispatcher)
    {
        ArgumentNullException.ThrowIfNull(callback);
        ValidateInterval(interval, nameof(interval));
        Interval = interval;
        Tick += callback;
        Start();
    }

    /// <summary>Occurs when the interval expires.</summary>
    public event EventHandler? Tick;

    /// <summary>Gets the dispatcher that owns the timer and delivers its callbacks.</summary>
    public Dispatcher Dispatcher => _dispatcher;

    /// <summary>Gets or sets user-defined data associated with the timer.</summary>
    public object? Tag { get; set; }

    /// <summary>Gets or sets the interval.</summary>
    public TimeSpan Interval
    {
        get => field;
        set
        {
            _dispatcher.VerifyAccess();
            ValidateInterval(value, nameof(value));

            field = value;
            if (!IsEnabled)
            {
                return;
            }

            var pending = _pending;
            _pending = null;
            _next = _dispatcher.Timestamp + value.Ticks;
            _ = pending?.Abort();
        }
    }

    /// <summary>Gets or sets whether the timer is running.</summary>
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (value)
            {
                Start();
            }
            else
            {
                Stop();
            }
        }
    }

    /// <summary>Gets the deadline of a timer that has not already queued its tick.</summary>
    internal long? NextPresentationTick => _isEnabled && _priority != DispatcherPriority.Inactive && !HasPendingPresentationTick ? _next : null;

    /// <summary>Gets whether a queued timer operation still owns the next tick.</summary>
    private bool HasPendingPresentationTick => _pending?.Status is DispatcherOperationStatus.Pending or DispatcherOperationStatus.Executing;

    /// <summary>Starts the timer.</summary>
    public void Start()
    {
        _dispatcher.VerifyAccess();
        if (IsEnabled)
        {
            return;
        }

        _dispatcher.Register(this);
        _next = _dispatcher.Timestamp + Interval.Ticks;
        _isEnabled = true;
    }

    /// <summary>Stops the timer and cancels its queued tick.</summary>
    public void Stop()
    {
        _dispatcher.VerifyAccess();
        _dispatcher.Unregister(this);
        Shutdown();
    }

    /// <summary>Queues a due tick.</summary>
    /// <param name="now">The monotonic timestamp.</param>
    internal void Pump(long now)
    {
        if (_pending?.Status is DispatcherOperationStatus.Aborted or DispatcherOperationStatus.Completed)
        {
            _pending = null;
        }

        if (!IsEnabled || now < _next || _pending is not null)
        {
            return;
        }

        _next = now + Interval.Ticks;
        var operation = new DispatcherOperation(_dispatcher, _tickAction, _priority, useUnhandledException: true, observeFailure: true);
        _pending = operation;
        _ = _dispatcher.PostOperation(operation);
    }

    /// <summary>Stops pending timer work.</summary>
    internal void Shutdown()
    {
        _isEnabled = false;
        var pending = _pending;
        _pending = null;
        _ = pending?.Abort();
    }

    /// <summary>Validates the documented interval range without converting ticks through floating-point milliseconds.</summary>
    /// <param name="interval">The requested timer interval.</param>
    /// <param name="parameterName">The argument name associated with the request.</param>
    private static void ValidateInterval(TimeSpan interval, string parameterName)
    {
        if (interval >= TimeSpan.Zero && interval.Ticks <= (long)int.MaxValue * TimeSpan.TicksPerMillisecond)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(parameterName);
    }

    /// <summary>Delivers one tick and schedules the next interval relative to delivery, without catching up a backlog.</summary>
    private void RaiseTick()
    {
        _pending = null;
        if (!IsEnabled)
        {
            return;
        }

        _next = _dispatcher.Timestamp + Interval.Ticks;
        Tick?.Invoke(this, EventArgs.Empty);
    }
}
