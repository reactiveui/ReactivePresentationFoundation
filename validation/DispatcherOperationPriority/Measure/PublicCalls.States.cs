using System.Diagnostics;
using System.Windows.Threading;

namespace DispatcherPriorityMeasure;

/// <summary>Measures failed Abort calls on actually completed or currently executing operations.</summary>
public static partial class PublicCalls
{
    /// <summary>Builds the actual operation state before measuring repeated unsuccessful calls.</summary>
    /// <param name="state">Either Completed or Executing.</param>
    /// <param name="workers">Zero for owner calls, otherwise one, two or four foreign participants.</param>
    /// <returns>The actual state, zero wins, physical queue count and per-thread counters.</returns>
    public static object StateFailureSample(string state, int workers)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var operations = new DispatcherOperation[SampleAttempts];
        object? result = null;
        var callbackEntries = 0;
        DispatcherOperation operation;
        if (state == "Completed")
        {
            operation = dispatcher.InvokeAsync(() => { callbackEntries++; });
            dispatcher.Pump();
            Array.Fill(operations, operation);
            result = MeasureFailedState(dispatcher, operations, DispatcherOperationStatus.Completed, workers);
        }
        else if (state == "Executing")
        {
            operation = dispatcher.InvokeAsync(() =>
            {
                callbackEntries++;
                result = MeasureFailedState(dispatcher, operations, DispatcherOperationStatus.Executing, workers);
            });
            Array.Fill(operations, operation);
            dispatcher.Pump();
        }
        else
        {
            throw new ArgumentException("Expected Completed or Executing.", nameof(state));
        }

        operation.Task.GetAwaiter().GetResult();
        Require(callbackEntries == 1, "The failed-state operation did not enter its real callback exactly once.");
        Require(operation.Status == DispatcherOperationStatus.Completed, "The failed-state operation did not finish normally.");
        return result ?? throw new InvalidOperationException("The actual failed-state callback produced no observation.");
    }

    /// <summary>Checks the real state and empty physical heap before and after the unsuccessful API intervals.</summary>
    /// <param name="dispatcher">The fresh sample owner.</param>
    /// <param name="operations">Repeated references to the one genuinely stateful operation.</param>
    /// <param name="state">The required actual state throughout sampling.</param>
    /// <param name="workers">Zero for owner calls or the foreign participant count.</param>
    /// <returns>Unadjusted participant intervals and exact failure controls.</returns>
    private static object MeasureFailedState(
        Dispatcher dispatcher,
        DispatcherOperation[] operations,
        DispatcherOperationStatus state,
        int workers)
    {
        var queue = Queue(dispatcher);
        Require(queue.Count == 0 && operations[0].Status == state, "Failed-state setup is not the required actual state/physical count.");
        var taskCompleted = state == DispatcherOperationStatus.Completed;
        Require(operations[0].Task.IsCompleted == taskCompleted, "The actual failed-state task completion differs.");
        var samples = new AbortSample[workers == 0 ? 1 : workers];
        for (var index = 0; index < samples.Length; index++)
        {
            samples[index] = new();
        }

        if (workers == 0)
        {
            MeasureRound(operations, 0, 1, samples[0]);
        }
        else
        {
            using var start = new Barrier(workers + 1);
            using var finished = new Barrier(workers + 1);
            var threads = StartWorkers(operations, 1, start, finished, samples);
            Rendezvous(start);
            Rendezvous(finished);
            foreach (var thread in threads)
            {
                Require(thread.Join(TimeSpan.FromSeconds(ParticipantTimeoutSeconds)), "A failed-state participant did not finish.");
            }
        }

        Require(samples.All(sample => sample.Failure is null), "A failed-state participant failed.");
        var attempts = samples.Sum(sample => sample.Attempts);
        var wins = samples.Sum(sample => sample.Wins);
        Require(attempts == SampleAttempts && wins == 0, "Failed-state attempts or zero-win control differs.");
        Require(queue.Count == 0 && operations[0].Status == state, "The sampled failed state or physical heap changed.");
        Require(operations[0].Task.IsCompleted == taskCompleted, "The sampled failed-state task completion changed.");
        return new
        {
            kind = "failed-state", state = state.ToString(), workers,
            ownerThread = Environment.CurrentManagedThreadId, attempts, wins, samples,
            sumRoundMaximumParticipantTicks = samples.Max(sample => sample.LastElapsed),
            clockPairs = samples.Length, frequency = Stopwatch.Frequency,
            physicalCountChecked = true, physicalQueueCount = 0, aliasesSingleOperation = true,
            taskCompletedAtMeasurement = taskCompleted,
        };
    }
}
