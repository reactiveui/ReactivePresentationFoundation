// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Raises timer callbacks on the dispatcher thread.</summary>
public sealed class DispatcherTimer
{
    /// <summary>Stores dispatcher.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>Stores priority.</summary>
    private readonly DispatcherPriority _priority;

    /// <summary>Stores next.</summary>
    private long _next;

    /// <summary>Stores pending.</summary>
    private DispatcherOperation? _pending;

    /// <summary>Initializes a new instance of the <see cref="DispatcherTimer"/> class.</summary>
    public DispatcherTimer()
        : this(DispatcherPriority.Normal)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DispatcherTimer"/> class.</summary>
    /// <param name="priority">The callback priority.</param>
    public DispatcherTimer(DispatcherPriority priority)
        : this(priority, Dispatcher.CurrentDispatcher)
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
    }

    /// <summary>Occurs when the interval expires.</summary>
    public event EventHandler? Tick;

    /// <summary>Gets or sets the interval.</summary>
    public TimeSpan Interval
    {
        get => field;
        set
        {
            _dispatcher.VerifyAccess();
            if (value < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            field = value;
            if (!IsEnabled)
            {
                return;
            }

            _next = _dispatcher.Timestamp + value.Ticks;
        }
    }

    /// <summary>Gets whether the timer is running.</summary>
    public bool IsEnabled { get; private set; }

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
        IsEnabled = true;
    }

    /// <summary>Stops the timer and cancels its queued tick.</summary>
    public void Stop()
    {
        _dispatcher.VerifyAccess();
        Shutdown();
        _dispatcher.Unregister(this);
    }

    /// <summary>Queues a due tick.</summary>
    /// <param name="now">The monotonic timestamp.</param>
    internal void Pump(long now)
    {
        if (now < _next)
        {
            return;
        }

        _next = now + Interval.Ticks;
        _pending = _dispatcher.BeginInvoke(() => Tick?.Invoke(this, EventArgs.Empty), _priority);
    }

    /// <summary>Stops pending timer work.</summary>
    internal void Shutdown()
    {
        IsEnabled = false;
        _ = _pending?.Abort();
        _pending = null;
    }
}
