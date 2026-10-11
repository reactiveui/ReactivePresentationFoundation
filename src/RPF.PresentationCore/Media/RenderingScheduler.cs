// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Threading;

namespace System.Windows.Media;

/// <summary>Delivers per-frame rendering notifications for one dispatcher while it has subscribers.</summary>
internal sealed class RenderingScheduler
{
    /// <summary>Defines the frame cadence in milliseconds.</summary>
    private const int TickMilliseconds = 16;

    /// <summary>Associates schedulers with dispatcher lifetime without a global strong root.</summary>
    private static readonly ConditionalWeakTable<Dispatcher, RenderingScheduler> Schedulers = [];

    /// <summary>Measures the rendering time reported to subscribers.</summary>
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    /// <summary>Stores the frame timer, which runs only while subscribers exist.</summary>
    private readonly DispatcherTimer _timer;

    /// <summary>Stores the subscribers that run before each frame renders.</summary>
    private EventHandler? _rendering;

    /// <summary>Initializes a new instance of the <see cref="RenderingScheduler"/> class.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    private RenderingScheduler(Dispatcher dispatcher)
    {
        _timer = new(DispatcherPriority.Render, dispatcher) { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        _timer.Tick += OnTick;
    }

    /// <summary>Gets the scheduler owned by the calling thread's dispatcher.</summary>
    internal static RenderingScheduler Current => Schedulers.GetValue(Dispatcher.CurrentDispatcher, static owner => new(owner));

    /// <summary>Adds a subscriber and starts frame delivery.</summary>
    /// <param name="handler">The subscriber to add.</param>
    internal void Add(EventHandler? handler)
    {
        _rendering += handler;
        if (_rendering is null)
        {
            return;
        }

        _timer.Start();
    }

    /// <summary>Removes a subscriber and stops frame delivery when none remain.</summary>
    /// <param name="handler">The subscriber to remove.</param>
    internal void Remove(EventHandler? handler)
    {
        _rendering -= handler;
        if (_rendering is not null)
        {
            return;
        }

        _timer.Stop();
    }

    /// <summary>Raises the rendering notification for one frame.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The event arguments.</param>
    private void OnTick(object? sender, EventArgs args) =>
        _rendering?.Invoke(_timer.Dispatcher, new RenderingEventArgs(_clock.Elapsed));
}
