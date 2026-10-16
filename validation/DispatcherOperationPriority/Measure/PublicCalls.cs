using System.Diagnostics;
using System.Reflection;
using System.Windows.Threading;

namespace DispatcherPriorityMeasure;

/// <summary>Measures existing Abort APIs; fixture setup and heap cleanup stay outside counters.</summary>
public static partial class PublicCalls
{
    /// <summary>Provides a positive fixed attempt count for every measured sample.</summary>
    private const int SampleAttempts = 4096;
    /// <summary>Warms queue and cancellation paths without sampling the warm dispatcher.</summary>
    private const int WarmQueueSize = 16;
    /// <summary>Runs 128 attempts per warm owner or foreign configuration.</summary>
    private const int WarmRounds = 8;
    /// <summary>Bounds background participant and barrier waits.</summary>
    private const int ParticipantTimeoutSeconds = 10;

    /// <summary>Warms all measured call paths on a separate runner-owned background thread.</summary>
    /// <returns>The warmup thread identity.</returns>
    public static object Warmup()
    {
        _ = Owner(WarmQueueSize, WarmRounds, false);
        _ = Owner(WarmQueueSize, WarmRounds, true);
        foreach (var workers in new[] { 1, 2, 4 })
        {
            _ = Concurrent(WarmQueueSize, WarmRounds, workers, false);
            _ = Concurrent(WarmQueueSize, WarmRounds, workers, true);
        }

        foreach (var state in new[] { "Completed", "Executing" })
        {
            foreach (var workers in new[] { 0, 1, 2, 4 })
            {
                _ = StateFailureSample(state, workers);
            }
        }

        return new { thread = Environment.CurrentManagedThreadId, warmed = true };
    }

    /// <summary>Measures enough fresh physical queues to attempt exactly 4096 owner aborts.</summary>
    /// <param name="queueSize">The actual queue count at every timed round.</param>
    /// <param name="alreadyAborted">Whether to time unsuccessful terminal calls.</param>
    /// <returns>The unadjusted counts, clock pairs, elapsed ticks and thread bytes.</returns>
    public static object OwnerSample(int queueSize, bool alreadyAborted) =>
        Owner(queueSize, SampleAttempts / queueSize, alreadyAborted);

    /// <summary>Observes clock-pair overhead without subtracting it from operation measurements.</summary>
    /// <returns>The unadjusted calibration.</returns>
    public static object ClockPairs()
    {
        long elapsed = 0;
        for (var index = 0; index < SampleAttempts; index++)
        {
            var started = Stopwatch.GetTimestamp();
            elapsed += Stopwatch.GetTimestamp() - started;
        }

        return new { pairs = SampleAttempts, elapsed, frequency = Stopwatch.Frequency };
    }

    /// <summary>Measures owner rounds while keeping creation, checks and cleanup outside clocks.</summary>
    /// <param name="queueSize">The exact physical count per round.</param>
    /// <param name="rounds">The number of replenished rounds.</param>
    /// <param name="alreadyAborted">Whether setup creates failed-terminal controls.</param>
    /// <returns>The validated aggregate observation.</returns>
    private static object Owner(int queueSize, int rounds, bool alreadyAborted)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var queue = Queue(dispatcher);
        var operations = new DispatcherOperation[queueSize];
        var totals = new AbortSample();
        var callback = new CallbackControl();
        Action action = callback.Invoke;
        for (var round = 0; round < rounds; round++)
        {
            Fill(dispatcher, queue, operations, action, alreadyAborted);
            MeasureRound(operations, 0, 1, totals);
            Cleanup(dispatcher, queue, operations);
        }

        Require(totals.Attempts == queueSize * rounds && totals.Wins == (alreadyAborted ? 0 : totals.Attempts), "Owner attempts/wins differ.");
        Require(callback.Calls == 0, "An inactive callback executed.");
        return new
        {
            kind = "owner", queueSize, rounds, alreadyAborted, ownerThread = Environment.CurrentManagedThreadId,
            attempts = totals.Attempts, wins = totals.Wins, elapsed = totals.Elapsed, allocated = totals.Allocated,
            clockPairs = rounds, frequency = Stopwatch.Frequency, physicalCountChecked = true,
        };
    }

    /// <summary>Creates real handles and checks physical count before sampling.</summary>
    /// <param name="dispatcher">The fresh sampling owner.</param>
    /// <param name="queue">Its existing physical ready heap.</param>
    /// <param name="operations">The outside-clock reusable handle storage.</param>
    /// <param name="action">The outside-clock callback control.</param>
    /// <param name="alreadyAborted">Whether to cancel before the measurement.</param>
    private static void Fill(
        Dispatcher dispatcher,
        PriorityQueue<DispatcherOperation, (int, long)> queue,
        DispatcherOperation[] operations,
        Action action,
        bool alreadyAborted)
    {
        Require(queue.Count == 0, "A previous sample left heap entries.");
        for (var index = 0; index < operations.Length; index++)
        {
            operations[index] = dispatcher.InvokeAsync(action, DispatcherPriority.Inactive);
            if (alreadyAborted)
            {
                Require(operations[index].Abort(), "A failed-control setup abort did not win.");
            }
        }

        Require(queue.Count == operations.Length, "Physical queue size differs before timing.");
    }

    /// <summary>Validates cancellation and purges inactive entries outside clocks.</summary>
    /// <param name="dispatcher">The sampling owner.</param>
    /// <param name="queue">Its physical heap.</param>
    /// <param name="operations">The sampled handles.</param>
    private static void Cleanup(
        Dispatcher dispatcher,
        PriorityQueue<DispatcherOperation, (int, long)> queue,
        DispatcherOperation[] operations)
    {
        Require(operations.All(operation => operation.Task.IsCanceled), "A measured handle was not canceled.");
        dispatcher.Pump(); // Existing RPF extension, deliberately outside every timed window.
        Require(queue.Count == 0, "Pump did not purge all aborted inactive entries.");
    }

    /// <summary>Times only the existing API loop and counts positive claims.</summary>
    /// <param name="operations">The already-created handles.</param>
    /// <param name="partition">The participant offset.</param>
    /// <param name="workers">The partition stride.</param>
    /// <param name="totals">The outside-window accumulator.</param>
    private static void MeasureRound(DispatcherOperation[] operations, int partition, int workers, AbortSample totals)
    {
        var attempts = 0;
        var wins = 0;
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        for (var index = partition; index < operations.Length; index += workers)
        {
            var won = operations[index].Abort();
            attempts++;
            if (won)
            {
                wins++;
            }
        }

        var elapsed = Stopwatch.GetTimestamp() - started;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
        totals.Attempts += attempts;
        totals.Wins += wins;
        totals.Elapsed += elapsed;
        totals.LastElapsed = elapsed;
        totals.Allocated += allocated;
        totals.Thread = Environment.CurrentManagedThreadId;
    }

    /// <summary>Reads an existing portable heap for outside-clock physical-count checks.</summary>
    /// <param name="dispatcher">The current owner.</param>
    /// <returns>The existing queue without a snapshot or view.</returns>
    private static PriorityQueue<DispatcherOperation, (int, long)> Queue(Dispatcher dispatcher) =>
        (PriorityQueue<DispatcherOperation, (int, long)>)typeof(Dispatcher)
            .GetField("_queue", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(dispatcher)!;

    /// <summary>Rejects setup or positive-control failures rather than emitting a passing sample.</summary>
    /// <param name="condition">The required observation.</param>
    /// <param name="message">The exact failed check.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    /// <summary>Detects any unintended execution of a measured inactive callback.</summary>
    private sealed class CallbackControl
    {
        /// <summary>Gets callback executions, expected to remain zero.</summary>
        internal int Calls { get; private set; }

        /// <summary>Counts an unintended callback.</summary>
        internal void Invoke() => Calls++;
    }
}
