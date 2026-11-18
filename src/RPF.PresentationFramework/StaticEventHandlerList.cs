// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;
using System.Runtime.InteropServices;

namespace System.Windows;

/// <summary>
/// Holds the handlers of a static event that every resource reference and element subscribes to. A multicast delegate copies all of its
/// handlers on each subscription and removal, which makes thousands of subscribers quadratic; this list adds and removes in amortized
/// constant time and calls the handlers in the order they subscribed, as a multicast delegate does.
/// </summary>
internal sealed class StaticEventHandlerList
{
    /// <summary>The number of removed entries below which the list is never compacted.</summary>
    private const int MinimumCompaction = 32;

    /// <summary>The list is compacted once removed entries are at least one in this many.</summary>
    private const int CompactionRatio = 2;

    /// <summary>Guards the entries.</summary>
    private readonly Lock _gate = new();

    /// <summary>The subscriptions in order; a removed one keeps its slot with a null handler until the list is compacted.</summary>
    private readonly List<Entry> _entries = [];

    /// <summary>The live subscriptions of each handler, the latest last.</summary>
    private readonly Dictionary<EventHandler, Stack<Entry>> _byHandler = [];

    /// <summary>The number of removed entries still in <see cref="_entries"/>.</summary>
    private int _removed;

    /// <summary>Gets the number of subscriptions.</summary>
    internal int Count
    {
        get
        {
            lock (_gate)
            {
                return _entries.Count - _removed;
            }
        }
    }

    /// <summary>Adds a handler; a handler added twice is called twice, as with a multicast delegate.</summary>
    /// <param name="handler">The handler, or null to do nothing.</param>
    internal void Add(EventHandler? handler)
    {
        if (handler is null)
        {
            return;
        }

        var entry = new Entry(handler);
        lock (_gate)
        {
            _entries.Add(entry);
            ref var subscriptions = ref CollectionsMarshal.GetValueRefOrAddDefault(_byHandler, handler, out _);
            subscriptions ??= new();
            subscriptions.Push(entry);
        }
    }

    /// <summary>Removes the latest subscription of a handler, as a multicast delegate does; does nothing when it is not subscribed.</summary>
    /// <param name="handler">The handler, or null to do nothing.</param>
    internal void Remove(EventHandler? handler)
    {
        if (handler is null)
        {
            return;
        }

        lock (_gate)
        {
            if (!_byHandler.TryGetValue(handler, out var subscriptions))
            {
                return;
            }

            subscriptions.Pop().Handler = null;
            if (subscriptions.Count == 0)
            {
                _ = _byHandler.Remove(handler);
            }

            _removed++;
            if (_removed >= MinimumCompaction && _removed * CompactionRatio >= _entries.Count)
            {
                _ = _entries.RemoveAll(static entry => entry.Handler is null);
                _removed = 0;
            }
        }
    }

    /// <summary>
    /// Calls the handlers subscribed when the call starts, in order, outside the lock. As with a multicast delegate, a handler removed by an
    /// earlier one during the call is still called, and one added during the call is not.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="arguments">The arguments.</param>
    internal void Raise(object? sender, EventArgs arguments)
    {
        EventHandler?[] snapshot;
        var count = 0;
        lock (_gate)
        {
            if (_entries.Count == _removed)
            {
                return;
            }

            snapshot = ArrayPool<EventHandler?>.Shared.Rent(_entries.Count - _removed);
            foreach (var entry in _entries)
            {
                if (entry.Handler is { } handler)
                {
                    snapshot[count] = handler;
                    count++;
                }
            }
        }

        try
        {
            for (var index = 0; index < count; index++)
            {
                snapshot[index]!.Invoke(sender, arguments);
            }
        }
        finally
        {
            ArrayPool<EventHandler?>.Shared.Return(snapshot, clearArray: true);
        }
    }

    /// <summary>One subscription of a handler.</summary>
    /// <param name="handler">The handler.</param>
    private sealed class Entry(EventHandler handler)
    {
        /// <summary>Gets or sets the handler; null once the subscription is removed.</summary>
        public EventHandler? Handler { get; set; } = handler;
    }
}
