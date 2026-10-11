// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/Threading/DispatcherTimer.cs.
using MS.Internal.WindowsBase;
using TimerDispatcher = System.Windows.Threading.Dispatcher;

namespace System.Windows.Threading;

/// <summary>
/// A timer that is integrated into the dispatcher queues and is processed after a given amount of time at a specified priority.
/// The timer may be created, started, stopped and reconfigured from any thread.
/// </summary>
public class DispatcherTimer
{
    /// <summary>Serializes access to the timer state, which any thread may change.</summary>
    private readonly Lock _instanceLock = new();

    /// <summary>The dispatcher that owns the queued tick.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>The priority the queued tick is promoted to once the interval has elapsed.</summary>
    private readonly DispatcherPriority _priority;

    /// <summary>Reuses the dispatcher callback for every queued tick.</summary>
    private readonly Action _tickAction;

    /// <summary>The time between ticks.</summary>
    private TimeSpan _interval;

    /// <summary>The dispatcher timestamp, in TimeSpan ticks, at which the queued tick becomes due.</summary>
    private long _dueTimeInTicks;

    /// <summary>The queued tick; it waits at inactive priority until it is due and is then promoted.</summary>
    private DispatcherOperation? _pending;

    /// <summary>Whether the queued tick has already been promoted to the timer priority.</summary>
    private bool _promoted;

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
        ValidateTimerPriority(priority);
        _dispatcher = dispatcher;
        _priority = priority;
        _tickAction = FireTick;
    }

    /// <summary>Initializes a new instance of the <see cref="DispatcherTimer"/> class and starts it with the supplied callback.</summary>
    /// <param name="interval">The period between ticks, from zero through <see cref="int.MaxValue"/> milliseconds.</param>
    /// <param name="priority">The callback priority.</param>
    /// <param name="callback">The handler to invoke when the interval expires.</param>
    /// <param name="dispatcher">The owning dispatcher.</param>
    public DispatcherTimer(TimeSpan interval, DispatcherPriority priority, EventHandler callback, Dispatcher dispatcher)
        : this(ValidateConstruction(interval, priority, callback, dispatcher), dispatcher)
    {
        _interval = interval;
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
        get => _interval;
        set
        {
            ValidateInterval(value, nameof(value));
            lock (_instanceLock)
            {
                _interval = value;
                if (_isEnabled)
                {
                    _dueTimeInTicks = _dispatcher.Timestamp + value.Ticks;
                    WakeLoopFromOtherThread();
                }
            }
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

    /// <summary>Gets the deadline of a timer whose tick has not yet been promoted into the ready queue, read without the timer lock.</summary>
    internal long? NextPresentationTick => _isEnabled && !_promoted && _pending is not null ? _dueTimeInTicks : null;

    /// <summary>Starts the timer.</summary>
    public void Start()
    {
        lock (_instanceLock)
        {
            if (_isEnabled)
            {
                return;
            }

            _isEnabled = true;
            _dispatcher.Register(this);
            Restart();
            WakeLoopFromOtherThread();
        }
    }

    /// <summary>Stops the timer and cancels its queued tick.</summary>
    public void Stop()
    {
        lock (_instanceLock)
        {
            if (!_isEnabled)
            {
                return;
            }

            _isEnabled = false;

            // Forget the tick and the registration before the abort notification can run, so a handler that restarts the timer wins.
            var pending = _pending;
            _pending = null;
            _dispatcher.Unregister(this);
            if (pending is null)
            {
                return;
            }

            try
            {
                _ = pending.Abort();
            }
            finally
            {
                _dispatcher.RemoveAbortedOperation(pending);
            }
        }
    }

    /// <summary>Promotes the queued tick once its due time has been reached.</summary>
    /// <param name="now">The dispatcher timestamp.</param>
    internal void Pump(long now)
    {
        lock (_instanceLock)
        {
            if (!_isEnabled || _promoted || _pending is null || now < _dueTimeInTicks)
            {
                return;
            }

            Promote();
        }
    }

    /// <summary>Stops pending timer work after the dispatcher has shut down.</summary>
    internal void Shutdown()
    {
        lock (_instanceLock)
        {
            _isEnabled = false;
            var pending = _pending;
            _pending = null;
            _ = pending?.Abort();
        }
    }

    /// <summary>Promotes the queued tick from inactive to the timer priority.</summary>
    internal void Promote()
    {
        lock (_instanceLock)
        {
            if (_promoted || _pending is null)
            {
                return;
            }

            _promoted = true;
            _pending.Priority = _priority;
        }
    }

    /// <summary>Requires a priority that a timer may use.</summary>
    /// <param name="priority">The requested priority.</param>
    private static void ValidateTimerPriority(DispatcherPriority priority)
    {
        TimerDispatcher.ValidatePriority(priority, nameof(priority));
        if (priority != DispatcherPriority.Inactive)
        {
            return;
        }

        throw new ArgumentException(SR.InvalidPriority, nameof(priority));
    }

    /// <summary>Validates the callback constructor arguments in the order the framework checks them.</summary>
    /// <param name="interval">The requested interval.</param>
    /// <param name="priority">The requested priority.</param>
    /// <param name="callback">The tick handler.</param>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <returns>The validated priority.</returns>
    private static DispatcherPriority ValidateConstruction(TimeSpan interval, DispatcherPriority priority, EventHandler callback, Dispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(callback);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ValidateInterval(interval, nameof(interval));
        return priority;
    }

    /// <summary>Validates the documented interval range without converting ticks through floating-point milliseconds.</summary>
    /// <param name="interval">The requested timer interval.</param>
    /// <param name="parameterName">The argument name associated with the request.</param>
    private static void ValidateInterval(TimeSpan interval, string parameterName)
    {
        if (interval < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(parameterName, SR.TimeSpanPeriodOutOfRange_TooSmall);
        }

        if (interval.Ticks <= (long)int.MaxValue * TimeSpan.TicksPerMillisecond)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(parameterName, SR.TimeSpanPeriodOutOfRange_TooLarge);
    }

    /// <summary>Wakes the presentation loop when a deadline changed on another thread, so that it does not sleep past it.</summary>
    private void WakeLoopFromOtherThread()
    {
        if (_dispatcher.CheckAccess())
        {
            return;
        }

        _dispatcher.WakePresentationLoop();
    }

    /// <summary>Queues a new inactive tick for the registered timer.</summary>
    private void Restart()
    {
        lock (_instanceLock)
        {
            if (_pending is not null)
            {
                // The timer has already been restarted, for example by Start called from the Tick handler.
                return;
            }

            var operation = new DispatcherOperation(_dispatcher, _tickAction, DispatcherPriority.Inactive, useUnhandledException: true, observeFailure: true);
            _pending = operation;
            _promoted = false;
            _dueTimeInTicks = _dispatcher.Timestamp + _interval.Ticks;
            _ = _dispatcher.PostOperation(operation);
        }
    }

    /// <summary>Delivers one tick, then arms the timer again when it is still enabled.</summary>
    private void FireTick()
    {
        // The operation has been invoked, so forget about it.
        lock (_instanceLock)
        {
            _pending = null;
            _promoted = false;
        }

        Tick?.Invoke(this, EventArgs.Empty);

        // If the timer is still enabled, start it again.
        if (!_isEnabled)
        {
            return;
        }

        Restart();
    }
}
