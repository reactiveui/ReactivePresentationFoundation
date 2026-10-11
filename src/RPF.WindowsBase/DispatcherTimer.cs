// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Provides dispatcher timer behavior.</summary>
public sealed class DispatcherTimer
{
    /// <summary>Stores the dispatcher.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>Stores the next.</summary>
    private DateTime _next;

    /// <summary>Initializes a new instance of the <see cref="DispatcherTimer"/> class.</summary>
    public DispatcherTimer()
        : this(DispatcherPriority.Normal)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DispatcherTimer"/> class.</summary>
    /// <param name = "priority">The priority value.</param>
    public DispatcherTimer(DispatcherPriority priority)
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
    }

    /// <summary>Notifies subscribers when the tick changes.</summary>
    public event EventHandler? Tick;

    /// <summary>Gets or sets the interval.</summary>
    public TimeSpan Interval
    {
        get => field;
        set
        {
            if (value < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            field = value;
        }
    }

    /// <summary>Gets the is enabled.</summary>
    public bool IsEnabled { get; private set; }

    /// <summary>Performs the start operation.</summary>
    public void Start()
    {
        _dispatcher.VerifyAccess();
        IsEnabled = true;
        _next = TimeProvider.System.GetUtcNow().UtcDateTime + Interval;
        _dispatcher.Register(this);
    }

    /// <summary>Performs the stop operation.</summary>
    public void Stop()
    {
        _dispatcher.VerifyAccess();
        IsEnabled = false;
        _dispatcher.Unregister(this);
    }

    /// <summary>Performs the pump operation.</summary>
    /// <param name = "now">The now value.</param>
    internal void Pump(DateTime now)
    {
        if (!IsEnabled || now < _next)
        {
            return;
        }

        _next = now + Interval;
        Tick?.Invoke(this, EventArgs.Empty);
    }
}
