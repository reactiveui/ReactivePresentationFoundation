// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Threading;

/// <summary>Schedules Primitives work on a portable dispatcher.</summary>
public sealed class DispatcherSequencer : ISequencer
{
    /// <summary>Stores dispatcher.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>Stores priority.</summary>
    private readonly DispatcherPriority _priority;

    /// <summary>Initializes a new instance of the <see cref="DispatcherSequencer"/> class.</summary>
    /// <param name="dispatcher">The owning UI dispatcher.</param>
    public DispatcherSequencer(Dispatcher dispatcher)
        : this(dispatcher, DispatcherPriority.Normal)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DispatcherSequencer"/> class.</summary>
    /// <param name="dispatcher">The owning UI dispatcher.</param>
    /// <param name="priority">The work priority.</param>
    public DispatcherSequencer(Dispatcher dispatcher, DispatcherPriority priority)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        if (priority is < DispatcherPriority.Inactive or > DispatcherPriority.Send)
        {
            throw new ArgumentOutOfRangeException(nameof(priority));
        }

        _dispatcher = dispatcher;
        _priority = priority;
    }

    /// <inheritdoc/>
    public DateTimeOffset Now => _dispatcher.TimeProvider.GetUtcNow();

    /// <inheritdoc/>
    public long Timestamp => (long)((Int128)_dispatcher.TimeProvider.GetTimestamp() * Stopwatch.Frequency / _dispatcher.TimeProvider.TimestampFrequency);

    /// <inheritdoc/>
    public void Schedule(IWorkItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _ = _dispatcher.BeginInvoke(item.Execute, _priority);
    }

    /// <inheritdoc/>
    public void Schedule(IWorkItem item, long dueTimestamp)
    {
        ArgumentNullException.ThrowIfNull(item);
        var delta = Int128.Max(0, (Int128)dueTimestamp - Timestamp) * TimeSpan.TicksPerSecond / Stopwatch.Frequency;
        var delay = TimeSpan.FromTicks((long)Int128.Min(delta, long.MaxValue));
        var timestamp = _dispatcher.Timestamp;
        var deadline = delay.Ticks > long.MaxValue - timestamp ? long.MaxValue : timestamp + delay.Ticks;
        _ = _dispatcher.Schedule(item.Execute, _priority, deadline);
    }
}
