// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NET9_0_OR_GREATER
using System.Diagnostics.Tracing;

namespace RPF.WindowsBase.Tests;

/// <summary>Requires real net8 pool diagnostics before accepting the fallback reentry controls.</summary>
public sealed partial class DispatcherOperationPriorityTests
{
    /// <summary>Observes an armed one-shot runtime event from the calibrated tuple pool on its owner thread.</summary>
    private sealed class PriorityPoolListener : EventListener
    {
        /// <summary>Stores the selected runtime event name.</summary>
        private readonly string _eventName;

        /// <summary>Stores the intended direct-setter thread.</summary>
        private readonly int _owner;

        /// <summary>Stores a callback only after constructor/enabling completes.</summary>
        private Action? _action;

        /// <summary>Counts actually delivered armed events.</summary>
        private int _observed;

        /// <summary>Stores the actual tuple pool's calibrated diagnostic identifier.</summary>
        private int? _poolId;

        /// <summary>Captures unarmed diagnostic candidates while explicitly renting the intended tuple type.</summary>
        private List<PoolObservation>? _calibration;

        /// <summary>Initializes a new instance of the <see cref="PriorityPoolListener"/> class.</summary>
        /// <param name="eventName">The actual event to observe.</param>
        internal PriorityPoolListener(string eventName)
        {
            _eventName = eventName;
            _owner = Environment.CurrentManagedThreadId;
        }

        /// <summary>Gets the actual reported rental length.</summary>
        internal int RentalLength { get; private set; }

        /// <summary>Gets the actual runtime's reported buffer identifier, not a collision-free reference identity.</summary>
        internal int BufferId { get; private set; }

        /// <summary>Gets the positive event delivery count.</summary>
        internal int Observed => Volatile.Read(ref _observed);

        /// <summary>Gets any diagnostic action failure.</summary>
        internal Exception? Failure { get; private set; }

        /// <summary>Correlates the intended typed pool with a positively observed explicit calibration rental.</summary>
        internal void CalibrateTypedPool()
        {
            var observations = new List<PoolObservation>();
            _calibration = observations;
            var pool = System.Buffers.ArrayPool<(DispatcherOperation, long, long)>.Shared;
            (DispatcherOperation, long, long)[]? buffer = null;
            try
            {
                buffer = pool.Rent(1);
                var bufferId = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(buffer);
                PoolObservation matching = default;
                var matches = 0;
                foreach (var observation in observations)
                {
                    if (observation.BufferId == bufferId && observation.Length == buffer.Length)
                    {
                        matching = observation;
                        matches++;
                    }
                }

                if (matches != 1)
                {
                    throw new InvalidOperationException("The intended tuple-pool calibration rental was not positively observed.");
                }

                _poolId = matching.PoolId;
            }
            finally
            {
                _calibration = null;
                if (buffer is not null)
                {
                    pool.Return(buffer, clearArray: true);
                }
            }
        }

        /// <summary>Arms the callback after event-listener construction completes.</summary>
        /// <param name="action">The one-shot nested action.</param>
        internal void Arm(Action action) => Volatile.Write(ref _action, action);

        /// <inheritdoc/>
        protected override void OnEventSourceCreated(EventSource eventSource)
        {
            if (eventSource.Name != "System.Buffers.ArrayPoolEventSource")
            {
                return;
            }

            EnableEvents(eventSource, EventLevel.Verbose);
        }

        /// <inheritdoc/>
        protected override void OnEventWritten(EventWrittenEventArgs eventData)
        {
            if (Environment.CurrentManagedThreadId != _owner || !TryReadPoolObservation(eventData, out var observation))
            {
                return;
            }

            if (_calibration is { } calibration && eventData.EventName == BufferRentedEvent)
            {
                calibration.Add(observation);
                return;
            }

            if (eventData.EventName != _eventName || _poolId != observation.PoolId)
            {
                return;
            }

            var callback = Interlocked.Exchange(ref _action, null);
            if (callback is null)
            {
                return;
            }

            RentalLength = observation.Length;
            BufferId = observation.BufferId;
            _ = Interlocked.Increment(ref _observed);
            try
            {
                callback();
            }
            catch (Exception error)
            {
                Failure = error;
            }
        }

        /// <summary>Requires the runtime's three positive pool diagnostic payloads.</summary>
        /// <param name="eventData">The actual delivered event.</param>
        /// <param name="observation">The parsed identifiers and length.</param>
        /// <returns>Whether all required payloads were present.</returns>
        private static bool TryReadPoolObservation(EventWrittenEventArgs eventData, out PoolObservation observation)
        {
            int? poolId = null;
            int? bufferId = null;
            int? length = null;
            if (eventData.PayloadNames is { } names && eventData.Payload is { } payload)
            {
                for (var index = 0; index < names.Count; index++)
                {
                    if (payload[index] is not int value)
                    {
                        continue;
                    }

                    if (string.Equals(names[index], "poolId", StringComparison.OrdinalIgnoreCase))
                    {
                        poolId = value;
                    }
                    else if (string.Equals(names[index], "bufferId", StringComparison.OrdinalIgnoreCase))
                    {
                        bufferId = value;
                    }
                    else if (string.Equals(names[index], "bufferSize", StringComparison.OrdinalIgnoreCase))
                    {
                        length = value;
                    }
                }
            }

            observation = new(poolId.GetValueOrDefault(), bufferId.GetValueOrDefault(), length.GetValueOrDefault());
            return poolId.HasValue && bufferId.HasValue && length.HasValue;
        }

        /// <summary>Contains diagnostic identifiers, whose meaning is qualified to the observed runtime implementation.</summary>
        /// <param name="PoolId">The observed typed pool identifier.</param>
        /// <param name="BufferId">The observed buffer identifier.</param>
        /// <param name="Length">The actual rental length.</param>
        private readonly record struct PoolObservation(int PoolId, int BufferId, int Length);
    }
}
#endif
