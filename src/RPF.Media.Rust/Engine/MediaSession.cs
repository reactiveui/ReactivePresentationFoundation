// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Media.Rust.FFmpeg;

namespace RPF.Media.Rust.Engine;

/// <summary>The state shared between the owner thread's calls and the decode worker for one media session.</summary>
internal sealed class MediaSession
{
    /// <summary>The most commands that may be queued.</summary>
    internal const int CommandCapacity = 16;

    /// <summary>The most lifecycle events that may be queued.</summary>
    internal const int EventCapacity = 64;

    /// <summary>The time the worker waits for event space between checks, in milliseconds.</summary>
    private const int EventWaitMilliseconds = 5;

    /// <summary>Whether the session was released.</summary>
    private int _released;

    /// <summary>Initializes a new instance of the <see cref="MediaSession"/> class.</summary>
    /// <param name="budget">The limits the session was created with.</param>
    internal MediaSession(NativeCreate budget)
    {
        Budget = budget;
        Owner = Environment.CurrentManagedThreadId;
        State = NewState();
    }

    /// <summary>Gets the limits the session was created with.</summary>
    internal NativeCreate Budget { get; }

    /// <summary>Gets the owner thread's managed identifier.</summary>
    internal int Owner { get; }

    /// <summary>Gets the epoch that interrupts blocking work when it changes.</summary>
    internal EpochCounter Epoch { get; } = new();

    /// <summary>Gets the retained picture bytes.</summary>
    internal ByteCounter Bytes { get; } = new();

    /// <summary>Gets the lock guarding the queue and the wake signal.</summary>
    internal object QueueLock { get; } = new();

    /// <summary>Gets the lock guarding the shared state.</summary>
    internal object SharedLock { get; } = new();

    /// <summary>Gets the queued work. Guard with <see cref="QueueLock"/>.</summary>
    internal List<QueuedWork> Commands { get; } = [with(capacity: CommandCapacity)];

    /// <summary>Gets the lifecycle events. Guard with <see cref="SharedLock"/>.</summary>
    internal Queue<NativeEvent> Events { get; } = new(EventCapacity);

    /// <summary>Gets or sets the serial of the last accepted command. Guard with <see cref="QueueLock"/>.</summary>
    internal ulong LastSerial { get; set; }

    /// <summary>Gets or sets the state snapshot. Guard with <see cref="SharedLock"/>.</summary>
    internal NativeState State { get; set; }

    /// <summary>Gets or sets the current picture. Guard with <see cref="SharedLock"/>.</summary>
    internal PixelBuffer? Current { get; set; }

    /// <summary>Gets the accepted source generation.</summary>
    internal GenerationCell Generation { get; } = new();

    /// <summary>Gets a value indicating whether the session was released.</summary>
    internal bool Released => Volatile.Read(ref _released) != 0;

    /// <summary>Creates an empty state snapshot with its header filled in.</summary>
    /// <returns>The state.</returns>
    internal static NativeState NewState() => new() { ByteSize = NativeState.PacketBytes, AbiVersion = NativeMethods.AbiVersion };

    /// <summary>Marks the session released.</summary>
    internal void MarkReleased() => Volatile.Write(ref _released, 1);

    /// <summary>Checks that the caller is the owner thread.</summary>
    /// <returns>Whether the current thread owns the session.</returns>
    internal bool IsOwnerThread() => Owner == Environment.CurrentManagedThreadId;

    /// <summary>Checks that a generation is the accepted one on a live session.</summary>
    /// <param name="generation">The generation.</param>
    /// <returns>Whether it is current.</returns>
    internal bool IsValid(ulong generation) => !Released && Generation.Read() == generation;

    /// <summary>Wakes the worker.</summary>
    internal void Wake()
    {
        lock (QueueLock)
        {
            Monitor.PulseAll(QueueLock);
        }
    }

    /// <summary>Releases a picture held as current and clears the events. Call under <see cref="SharedLock"/>.</summary>
    internal void ResetShared()
    {
        Current?.Release();
        Current = null;
        Events.Clear();
    }

    /// <summary>Queues a lifecycle event, waiting for space. Only the worker calls this; owner polling never waits.</summary>
    /// <param name="item">The event.</param>
    internal void Publish(NativeEvent item)
    {
        while (IsValid(item.SourceGeneration))
        {
            lock (SharedLock)
            {
                if (State.ActualState == NativeProtocol.StateClosed && item.Kind != NativeProtocol.EventClosed)
                {
                    return;
                }

                if (Events.Count < EventCapacity)
                {
                    Events.Enqueue(item);
                    return;
                }
            }

            lock (QueueLock)
            {
                _ = Monitor.Wait(QueueLock, EventWaitMilliseconds);
            }
        }
    }

    /// <summary>Applies a change to the state if the generation is still current and the session is not closed.</summary>
    /// <param name="generation">The generation the change belongs to.</param>
    /// <param name="mutate">The change.</param>
    internal void UpdateState(ulong generation, StateMutator mutate)
    {
        lock (SharedLock)
        {
            if (!IsValid(generation) || State.ActualState == NativeProtocol.StateClosed)
            {
                return;
            }

            var state = State;
            mutate(ref state);
            State = state;
        }
    }
}
