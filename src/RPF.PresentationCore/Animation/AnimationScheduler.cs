// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace System.Windows.Media.Animation;

/// <summary>Uses one coalescing timer per dispatcher and retains clocks only during a tick.</summary>
internal sealed class AnimationScheduler
{
    /// <summary>Defines the coalesced render cadence in milliseconds.</summary>
    private const int TickMilliseconds = 16;

    /// <summary>Defines the initial amortized pruning threshold.</summary>
    private const int InitialPruneCount = 128;

    /// <summary>Defines the growth multiplier for the next pruning threshold.</summary>
    private const int PruneGrowthFactor = 2;

    /// <summary>Associates schedulers with dispatcher lifetime without a global strong root.</summary>
    private static readonly ConditionalWeakTable<Dispatcher, AnimationScheduler> Schedulers = new();

    /// <summary>Stores the single coalescing dispatcher timer.</summary>
    private readonly DispatcherTimer _timer;

    /// <summary>Stores weak running-clock entries.</summary>
    private readonly List<WeakReference<Clock>> _clocks = [];

    /// <summary>Retains a stable set of clocks only while delivering a tick.</summary>
    private readonly List<Clock> _snapshot = [];

    /// <summary>Stores the next registration threshold for amortized dead-entry pruning.</summary>
    private int _pruneAtCount = InitialPruneCount;

    /// <summary>Initializes a new instance of the <see cref="AnimationScheduler"/> class.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    private AnimationScheduler(Dispatcher dispatcher)
    {
        _timer = new(DispatcherPriority.Render, dispatcher) { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        _timer.Tick += OnTick;
    }

    /// <summary>Resolves the scheduler owned by the supplied dispatcher.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <returns>The dispatcher-owned scheduler.</returns>
    internal static AnimationScheduler Get(Dispatcher dispatcher) => Schedulers.GetValue(dispatcher, static owner => new(owner));

    /// <summary>Registers a weak clock entry and starts the shared timer.</summary>
    /// <param name="clock">The clock to operate on.</param>
    internal void Register(Clock clock)
    {
        _timer.Dispatcher.VerifyAccess();
        if (_timer.Dispatcher.HasShutdownStarted)
        {
            throw new InvalidOperationException("The dispatcher has shut down.");
        }

        if (clock.IsScheduled)
        {
            return;
        }

        if (_clocks.Count >= _pruneAtCount)
        {
            Prune();
        }

        _timer.Start();
        clock.SchedulerIndex = _clocks.Count;
        _clocks.Add(new(clock));
        clock.IsScheduled = true;
    }

    /// <summary>Removes a clock in constant time and stops an empty timer.</summary>
    /// <param name="clock">The clock to operate on.</param>
    internal void Unregister(Clock clock)
    {
        _timer.Dispatcher.VerifyAccess();
        if (clock.IsScheduled)
        {
            RemoveAt(clock.SchedulerIndex);
            clock.IsScheduled = false;
            clock.SchedulerIndex = -1;
        }

        if (_clocks.Count != 0)
        {
            return;
        }

        _timer.Stop();
    }

    /// <summary>Delivers every scheduled clock and releases the temporary strong snapshot.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The event arguments.</param>
    private void OnTick(object? sender, EventArgs args)
    {
        Prune();
        foreach (var weak in _clocks)
        {
            if (weak.TryGetTarget(out var clock))
            {
                _snapshot.Add(clock);
            }
        }

        ExceptionDispatchInfo? failure = null;
        try
        {
            foreach (var clock in _snapshot)
            {
                if (!clock.IsScheduled)
                {
                    continue;
                }

                try
                {
                    clock.Tick();
                }
                catch (Exception exception)
                {
                    failure ??= ExceptionDispatchInfo.Capture(exception);
                }
            }
        }
        finally
        {
            _snapshot.Clear();
            Prune();
            if (_clocks.Count == 0)
            {
                _timer.Stop();
            }
        }

        if (failure is null)
        {
            return;
        }

        // A dispatcher timer is started again only after its handlers return, so start it again here: a failing callback must not stop the clocks that remain.
        if (_clocks.Count != 0)
        {
            _timer.Stop();
            _timer.Start();
        }

        failure.Throw();
    }

    /// <summary>Removes dead weak entries and updates the next pruning threshold.</summary>
    private void Prune()
    {
        for (var index = _clocks.Count - 1; index >= 0; index--)
        {
            if (!_clocks[index].TryGetTarget(out var clock) || !clock.IsScheduled)
            {
                RemoveAt(index);
            }
        }

        _pruneAtCount = (int)Math.Min(int.MaxValue, Math.Max(InitialPruneCount, (long)_clocks.Count * PruneGrowthFactor));
    }

    /// <summary>Removes an entry by swapping the last weak entry into its slot.</summary>
    /// <param name="index">The entry index to remove.</param>
    private void RemoveAt(int index)
    {
        var last = _clocks.Count - 1;
        if (index != last)
        {
            var moved = _clocks[last];
            _clocks[index] = moved;
            if (moved.TryGetTarget(out var clock))
            {
                clock.SchedulerIndex = index;
            }
        }

        _clocks.RemoveAt(last);
    }
}
