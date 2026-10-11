// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Reactive;

/// <summary>Schedules Primitives work using the native WPF dispatcher.</summary>
internal sealed class NativeDispatcherSequencer : ISequencer
{
    /// <summary>The largest interval accepted by WPF timers.</summary>
    private static readonly TimeSpan MaximumTimerInterval = TimeSpan.FromMilliseconds(int.MaxValue);

    /// <summary>The target dispatcher.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>The scheduling priority.</summary>
    private readonly DispatcherPriority _priority;

    /// <summary>The scheduling clock.</summary>
    private readonly TimeProvider _clock;

    /// <summary>Initializes a new instance of the <see cref="NativeDispatcherSequencer"/> class.</summary>
    /// <param name="dispatcher">The UI dispatcher.</param>
    /// <param name="priority">The work priority.</param>
    public NativeDispatcherSequencer(Dispatcher dispatcher, DispatcherPriority priority)
        : this(dispatcher, priority, TimeProvider.System)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="NativeDispatcherSequencer"/> class.</summary>
    /// <param name="dispatcher">The UI dispatcher.</param>
    /// <param name="priority">The work priority.</param>
    /// <param name="clock">The monotonic scheduling clock in stopwatch units.</param>
    internal NativeDispatcherSequencer(Dispatcher dispatcher, DispatcherPriority priority, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(clock);
        if (!Enum.IsDefined(priority) || priority == DispatcherPriority.Invalid)
        {
            throw new ArgumentOutOfRangeException(nameof(priority));
        }

        _dispatcher = dispatcher;
        _priority = priority;
        _clock = clock;
    }

    /// <inheritdoc/>
    public DateTimeOffset Now => _clock.GetUtcNow();

    /// <inheritdoc/>
    public long Timestamp => _clock.GetTimestamp();

    /// <inheritdoc/>
    public void Schedule(IWorkItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (_dispatcher.HasShutdownStarted)
        {
            return;
        }

        _ = _dispatcher.BeginInvoke(_priority, item.Execute);
    }

    /// <inheritdoc/>
    public void Schedule(IWorkItem item, long dueTimestamp)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (_dispatcher.HasShutdownStarted)
        {
            return;
        }

        _ = _dispatcher.BeginInvoke(_priority, () => StartTimer(item, dueTimestamp));
    }

    /// <summary>Limits a timer interval while retaining the absolute deadline.</summary>
    /// <param name="delay">The remaining delay.</param>
    /// <returns>The next timer interval.</returns>
    private static TimeSpan TimerInterval(TimeSpan delay) => delay > MaximumTimerInterval ? MaximumTimerInterval : delay;

    /// <summary>Arms a dispatcher-bound timer for delayed work.</summary>
    /// <param name="item">The scheduled work.</param>
    /// <param name="dueTimestamp">The monotonic deadline.</param>
    private void StartTimer(IWorkItem item, long dueTimestamp)
    {
        var remaining = TimeUntil(dueTimestamp);
        if (remaining == TimeSpan.Zero)
        {
            item.Execute();
            return;
        }

        var timer = new DispatcherTimer(_priority, _dispatcher) { Interval = TimerInterval(remaining) };
        timer.Tick += OnTick;
        _dispatcher.ShutdownStarted += OnShutdown;
        timer.Start();

        void Detach()
        {
            timer.Stop();
            timer.Tick -= OnTick;
            _dispatcher.ShutdownStarted -= OnShutdown;
        }

        void OnTick(object? _, EventArgs __)
        {
            _ = __;
            var delay = TimeUntil(dueTimestamp);
            if (delay > TimeSpan.Zero)
            {
                timer.Interval = TimerInterval(delay);
                return;
            }

            Detach();
            item.Execute();
        }

        void OnShutdown(object? _, EventArgs __)
        {
            _ = __;
            timer.Stop();
            timer.Tick -= OnTick;
            _dispatcher.ShutdownStarted -= OnShutdown;
        }
    }

    /// <summary>Gets the nonnegative delay to a stopwatch deadline.</summary>
    /// <param name="deadline">The monotonic timestamp.</param>
    /// <returns>The remaining delay.</returns>
    private TimeSpan TimeUntil(long deadline)
    {
        var now = Timestamp;
        return deadline <= now ? TimeSpan.Zero : _clock.GetElapsedTime(now, deadline);
    }
}
