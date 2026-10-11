// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Linux;

/// <summary>
/// Keeps the keys that wait for the answer of IBus and the notifications of IBus in the order they happened, so that a key that IBus did not
/// use reaches the window after the text that IBus committed before it and before the text that IBus commits after it.
/// </summary>
/// <remarks>The key path writes from the thread of the window and the D-Bus receive loop writes the answers and the notifications, so every member takes the lock.</remarks>
internal sealed class IBusEventQueue
{
    /// <summary>The capacity that the buffer starts with; typing keeps one or two entries in it.</summary>
    private const int InitialCapacity = 16;

    /// <summary>The factor by which a full buffer grows.</summary>
    private const int GrowthFactor = 2;

    /// <summary>Synchronizes the buffer.</summary>
    private readonly Lock _gate = new();

    /// <summary>The ring buffer of entries.</summary>
    private Entry[] _entries = new Entry[InitialCapacity];

    /// <summary>The index of the oldest entry.</summary>
    private int _head;

    /// <summary>The number of entries.</summary>
    private int _count;

    /// <summary>The sequence number of the next key.</summary>
    private ulong _nextSequence = 1;

    /// <summary>Names the kinds of entry.</summary>
    private enum EntryKind
    {
        /// <summary>A notification for the window.</summary>
        Text,

        /// <summary>A key that waits for the answer of IBus.</summary>
        Pending,

        /// <summary>A key that goes to the window.</summary>
        Deliver,

        /// <summary>A key that IBus used, which is dropped.</summary>
        Drop,
    }

    /// <summary>Gets a value indicating whether nothing waits.</summary>
    internal bool IsEmpty
    {
        get
        {
            lock (_gate)
            {
                return _count == 0;
            }
        }
    }

    /// <summary>Adds a key.</summary>
    /// <param name="surface">The surface that had keyboard focus.</param>
    /// <param name="key">The key.</param>
    /// <param name="deadline">The time, in <see cref="Environment.TickCount64"/> milliseconds, after which an unanswered key goes to the window;
    /// zero for a key that goes to the window without an answer.</param>
    /// <returns>The sequence number of the key.</returns>
    internal ulong AddKey(uint surface, in WaylandKeyEvent key, long deadline)
    {
        lock (_gate)
        {
            var sequence = _nextSequence++;
            ref var entry = ref Append();
            entry = new() { Kind = deadline == 0 ? EntryKind.Deliver : EntryKind.Pending, Surface = surface, Key = key, Deadline = deadline, Sequence = sequence };
            return sequence;
        }
    }

    /// <summary>
    /// Adds a notification. The engine handles the keys one after the other and sends the notifications of a key before its answer, so a
    /// notification that arrives while keys wait for their answers belongs to the oldest of them and goes after it, before the keys typed later.
    /// </summary>
    /// <param name="surface">The surface that the input method serves.</param>
    /// <param name="input">The notification.</param>
    internal void AddText(uint surface, in NativeTextInputEvent input)
    {
        lock (_gate)
        {
            ref var entry = ref Insert(TextPosition());
            entry = new() { Kind = EntryKind.Text, Surface = surface, Text = input };
        }
    }

    /// <summary>Records the call that asks IBus about a key, so that a failed call releases the key.</summary>
    /// <param name="sequence">The sequence number of the key.</param>
    /// <param name="call">The call.</param>
    internal void AttachCall(ulong sequence, Task call)
    {
        lock (_gate)
        {
            if (Find(sequence) is var index and >= 0)
            {
                _entries[index].Call = call;
            }
        }
    }

    /// <summary>Records the answer of IBus for a key.</summary>
    /// <param name="sequence">The sequence number of the key.</param>
    /// <param name="handled">Whether IBus used the key.</param>
    /// <returns>Whether the key was still waiting.</returns>
    internal bool Resolve(ulong sequence, bool handled)
    {
        lock (_gate)
        {
            if (Find(sequence) is not (var index and >= 0) || _entries[index].Kind != EntryKind.Pending)
            {
                return false;
            }

            _entries[index].Kind = handled ? EntryKind.Drop : EntryKind.Deliver;
            _entries[index].Call = null;
            return true;
        }
    }

    /// <summary>Takes the oldest key when it is answered, or when its answer is overdue or failed. Keys that IBus used are removed on the way.</summary>
    /// <param name="now">The current time in <see cref="Environment.TickCount64"/> milliseconds.</param>
    /// <param name="surface">The surface that had keyboard focus.</param>
    /// <param name="key">The key.</param>
    /// <returns>Whether a key goes to the window now.</returns>
    internal bool TryTakeKey(long now, out uint surface, out WaylandKeyEvent key)
    {
        lock (_gate)
        {
            while (_count != 0)
            {
                ref var entry = ref _entries[_head];
                if (entry.Kind == EntryKind.Text)
                {
                    break;
                }

                if (entry.Kind == EntryKind.Pending && !IsReleased(entry.Call, entry.Deadline, now))
                {
                    break;
                }

                var deliver = entry.Kind != EntryKind.Drop;
                surface = entry.Surface;
                key = entry.Key;
                RemoveHead();
                if (deliver)
                {
                    return true;
                }
            }
        }

        surface = 0;
        key = default;
        return false;
    }

    /// <summary>Takes the oldest notification of a surface when no key waits before it.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="input">The notification.</param>
    /// <returns>Whether a notification was taken.</returns>
    internal bool TryTakeText(uint surface, out NativeTextInputEvent input)
    {
        lock (_gate)
        {
            while (_count != 0)
            {
                ref var entry = ref _entries[_head];
                if (entry.Kind == EntryKind.Drop)
                {
                    RemoveHead();
                    continue;
                }

                if (entry.Kind != EntryKind.Text || entry.Surface != surface)
                {
                    break;
                }

                input = entry.Text;
                RemoveHead();
                return true;
            }
        }

        input = default;
        return false;
    }

    /// <summary>Gets the time until the oldest unanswered key is overdue.</summary>
    /// <param name="now">The current time in <see cref="Environment.TickCount64"/> milliseconds.</param>
    /// <returns>The time in milliseconds, zero when a key can go now, or -1 when no key waits.</returns>
    internal int TimeUntilRelease(long now)
    {
        lock (_gate)
        {
            if (_count == 0)
            {
                return -1;
            }

            ref var entry = ref _entries[_head];
            return entry.Kind switch
            {
                EntryKind.Text => -1,
                EntryKind.Pending when !IsReleased(entry.Call, entry.Deadline, now) => (int)Math.Min(int.MaxValue, entry.Deadline - now),
                _ => 0,
            };
        }
    }

    /// <summary>Removes the keys or the notifications of a surface.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="keys">Whether its keys go.</param>
    /// <param name="notifications">Whether its notifications go.</param>
    internal void Remove(uint surface, bool keys, bool notifications)
    {
        lock (_gate)
        {
            var kept = 0;
            for (var index = 0; index < _count; index++)
            {
                var entry = _entries[(_head + index) % _entries.Length];
                var isText = entry.Kind == EntryKind.Text;
                if (entry.Surface == surface && (isText ? notifications : keys))
                {
                    continue;
                }

                _entries[(_head + kept) % _entries.Length] = entry;
                kept++;
            }

            for (var index = kept; index < _count; index++)
            {
                _entries[(_head + index) % _entries.Length] = default;
            }

            _count = kept;
        }
    }

    /// <summary>Tells whether an unanswered key goes to the window: its time is up or its call failed.</summary>
    /// <param name="call">The call that asks IBus about the key, or null.</param>
    /// <param name="deadline">The deadline of the key.</param>
    /// <param name="now">The current time.</param>
    /// <returns>Whether the key goes.</returns>
    private static bool IsReleased(Task? call, long deadline, long now)
    {
        if (call is { IsCompleted: true })
        {
            // The answer of a call that succeeded resolves the entry before the call completes, so a completed call here failed. Reading the
            // exception observes it.
            _ = call.Exception;
            return true;
        }

        return now >= deadline;
    }

    /// <summary>Finds the entry of a key.</summary>
    /// <param name="sequence">The sequence number.</param>
    /// <returns>The index in the buffer, or -1.</returns>
    private int Find(ulong sequence)
    {
        for (var index = 0; index < _count; index++)
        {
            var slot = (_head + index) % _entries.Length;
            if (_entries[slot].Sequence == sequence && _entries[slot].Kind != EntryKind.Text)
            {
                return slot;
            }
        }

        return -1;
    }

    /// <summary>Appends an entry.</summary>
    /// <returns>The new entry.</returns>
    private ref Entry Append() => ref Insert(_count);

    /// <summary>Finds where a notification goes: after the oldest unanswered key and the notifications already behind it, or at the end.</summary>
    /// <returns>The position, counted from the oldest entry.</returns>
    private int TextPosition()
    {
        var position = 0;
        while (position < _count && _entries[(_head + position) % _entries.Length].Kind != EntryKind.Pending)
        {
            position++;
        }

        if (position == _count)
        {
            return _count;
        }

        position++;
        while (position < _count && _entries[(_head + position) % _entries.Length].Kind == EntryKind.Text)
        {
            position++;
        }

        return position;
    }

    /// <summary>Inserts an entry, moving the entries after it back by one, and grows the buffer when it is full.</summary>
    /// <param name="position">The position, counted from the oldest entry.</param>
    /// <returns>The new entry.</returns>
    private ref Entry Insert(int position)
    {
        if (_count == _entries.Length)
        {
            var grown = new Entry[_entries.Length * GrowthFactor];
            for (var index = 0; index < _count; index++)
            {
                grown[index] = _entries[(_head + index) % _entries.Length];
            }

            _entries = grown;
            _head = 0;
        }

        _count++;
        for (var index = _count - 1; index > position; index--)
        {
            _entries[(_head + index) % _entries.Length] = _entries[(_head + index - 1) % _entries.Length];
        }

        return ref _entries[(_head + position) % _entries.Length];
    }

    /// <summary>Removes the oldest entry.</summary>
    private void RemoveHead()
    {
        _entries[_head] = default;
        _head = (_head + 1) % _entries.Length;
        _count--;
    }

    /// <summary>One key or notification.</summary>
    private struct Entry
    {
        /// <summary>Gets or sets the kind of entry.</summary>
        public EntryKind Kind { get; set; }

        /// <summary>Gets or sets the surface.</summary>
        public uint Surface { get; set; }

        /// <summary>Gets or sets the sequence number of a key.</summary>
        public ulong Sequence { get; set; }

        /// <summary>Gets or sets the deadline of an unanswered key.</summary>
        public long Deadline { get; set; }

        /// <summary>Gets or sets the key.</summary>
        public WaylandKeyEvent Key { get; set; }

        /// <summary>Gets or sets the notification.</summary>
        public NativeTextInputEvent Text { get; set; }

        /// <summary>Gets or sets the call that asks IBus about the key, or null.</summary>
        public Task? Call { get; set; }
    }
}
