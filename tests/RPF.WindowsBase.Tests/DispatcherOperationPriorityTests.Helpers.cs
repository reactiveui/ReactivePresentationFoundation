// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Private queue/clock controls used only by the priority behavior tests.</summary>
public sealed partial class DispatcherOperationPriorityTests
{
    /// <summary>Bounds worker coordination without leaving a foreground thread.</summary>
    private const int TimeoutSeconds = 5;

    /// <summary>Keeps the owner alive during weak-reference observations.</summary>
    private const int OwnerIdleSeconds = 20;

    /// <summary>Exercises repeated heap changes without changing admission order.</summary>
    private const int MoveCount = 64;

    /// <summary>Repeats foreign cancellation and setter competition.</summary>
    private const int RaceCount = 24;

    /// <summary>Bounds weak-reference collection observations.</summary>
    private const int CollectionAttempts = 12;

    /// <summary>Bounds a diagnostic rental control before growing its queue.</summary>
    private const int MaximumPoolLength = 4096;

    /// <summary>Forces a queue beyond the observed rental capacity.</summary>
    private const int PoolGrowth = 32;

    /// <summary>Counts the original target and the foreign queue-access post.</summary>
    private const int PoolFixedEntries = 2;

    /// <summary>Provides the generic result identity control.</summary>
    private const int ExpectedResult = 17;

    /// <summary>Identifies the first admitted callback.</summary>
    private const int FirstCallback = 1;

    /// <summary>Identifies the second admitted callback.</summary>
    private const int SecondCallback = 2;

    /// <summary>Alternates the two valid pending priority states.</summary>
    private const int PriorityCycle = 2;

    /// <summary>Reads the actual ready heap without creating an enumeration view.</summary>
    /// <param name="dispatcher">The owner being observed.</param>
    /// <returns>The existing ready queue.</returns>
    private static PriorityQueue<DispatcherOperation, (int Priority, long Sequence)> Ready(Dispatcher dispatcher) =>
        (PriorityQueue<DispatcherOperation, (int Priority, long Sequence)>)Field("_queue").GetValue(dispatcher)!;

    /// <summary>Reads the actual delayed heap.</summary>
    /// <param name="dispatcher">The owner being observed.</param>
    /// <returns>The existing delayed queue.</returns>
    private static PriorityQueue<DispatcherOperation, (long Due, long Sequence)> Delayed(Dispatcher dispatcher) =>
        (PriorityQueue<DispatcherOperation, (long Due, long Sequence)>)Field("_delayed").GetValue(dispatcher)!;

    /// <summary>Reads the admission counter without advancing it.</summary>
    /// <param name="dispatcher">The owner being observed.</param>
    /// <returns>The current admission counter.</returns>
    private static long Sequence(Dispatcher dispatcher) => (long)Field("_sequence").GetValue(dispatcher)!;

    /// <summary>Finds a named private portable-dispatcher observation field.</summary>
    /// <param name="name">The exact existing field name.</param>
    /// <returns>The selected field.</returns>
    private static System.Reflection.FieldInfo Field(string name) =>
        typeof(Dispatcher).GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;

    /// <summary>Provides explicit delayed-work time without a wall-clock sleep.</summary>
    private sealed class PriorityClock : TimeProvider
    {
        /// <summary>Stores accepted clock ticks.</summary>
        private long _ticks;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => Volatile.Read(ref _ticks);

        /// <summary>Advances the next due-work observation.</summary>
        /// <param name="ticks">The explicit elapsed ticks.</param>
        internal void Advance(long ticks) => Interlocked.Add(ref _ticks, ticks);
    }

    /// <summary>Records application equality and hashing while preserving reference identity.</summary>
    /// <param name="dispatcher">The actual owner.</param>
    private sealed class EqualityTrackingOperation(Dispatcher dispatcher)
        : DispatcherOperation(dispatcher, static () => { }, DispatcherPriority.Normal, false)
    {
        /// <summary>Records diagnostics independently from the immutable hash identity.</summary>
        private readonly EqualityObservations _observations = new();

        /// <summary>Gets the number of application equality calls.</summary>
        internal int EqualityCalls => _observations.EqualityCalls;

        /// <summary>Gets the number of application hashing calls.</summary>
        internal int HashCalls => _observations.HashCalls;

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            _observations.RecordEquality();
            return ReferenceEquals(this, obj);
        }

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            _observations.RecordHash();
            return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
        }
    }

    /// <summary>Observes callbacks without contributing to the operation's equality or hash.</summary>
    private sealed class EqualityObservations
    {
        /// <summary>Counts equality calls.</summary>
        private int _equalityCalls;

        /// <summary>Counts hash calls.</summary>
        private int _hashCalls;

        /// <summary>Gets the equality call count.</summary>
        internal int EqualityCalls => Volatile.Read(ref _equalityCalls);

        /// <summary>Gets the hash call count.</summary>
        internal int HashCalls => Volatile.Read(ref _hashCalls);

        /// <summary>Records an equality call.</summary>
        internal void RecordEquality() => _ = Interlocked.Increment(ref _equalityCalls);

        /// <summary>Records a hash call.</summary>
        internal void RecordHash() => _ = Interlocked.Increment(ref _hashCalls);
    }
}
