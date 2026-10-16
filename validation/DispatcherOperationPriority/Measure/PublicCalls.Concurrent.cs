using System.Diagnostics;
using System.Windows.Threading;

namespace DispatcherPriorityMeasure;

/// <summary>Uses persistent foreign participants across physically fresh queue rounds.</summary>
public static partial class PublicCalls
{
    /// <summary>Measures exactly 4096 total foreign attempts with barriers outside clock windows.</summary>
    /// <param name="queueSize">The actual owner queue count in every round.</param>
    /// <param name="workers">The number of concurrent foreign participants.</param>
    /// <param name="alreadyAborted">Whether to measure failed terminal calls.</param>
    /// <returns>The positive counts and separate per-thread byte/time samples.</returns>
    public static object ForeignSample(int queueSize, int workers, bool alreadyAborted) =>
        Concurrent(queueSize, SampleAttempts / queueSize, workers, alreadyAborted);

    /// <summary>Measures foreign rounds with all setup and rendezvous outside clocks.</summary>
    /// <param name="queueSize">The physical count in every round.</param>
    /// <param name="rounds">The replenished round count.</param>
    /// <param name="workers">The participant count.</param>
    /// <param name="alreadyAborted">Whether to measure failed terminal claims.</param>
    /// <returns>The aggregate and individual thread observations.</returns>
    private static object Concurrent(int queueSize, int rounds, int workers, bool alreadyAborted)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var queue = Queue(dispatcher);
        var operations = new DispatcherOperation[queueSize];
        var callback = new CallbackControl();
        Action action = callback.Invoke;
        using var start = new Barrier(workers + 1);
        using var finished = new Barrier(workers + 1);
        var samples = Enumerable.Range(0, workers).Select(_ => new AbortSample()).ToArray();
        var threads = StartWorkers(operations, rounds, start, finished, samples);
        long sumRoundMaximumParticipantTicks = 0;
        for (var round = 0; round < rounds; round++)
        {
            Fill(dispatcher, queue, operations, action, alreadyAborted);
            Rendezvous(start);
            Rendezvous(finished);
            Require(samples.All(sample => sample.Failure is null), "A foreign Abort participant failed.");
            sumRoundMaximumParticipantTicks += samples.Max(sample => sample.LastElapsed);
            Cleanup(dispatcher, queue, operations);
        }

        foreach (var thread in threads)
        {
            Require(thread.Join(TimeSpan.FromSeconds(ParticipantTimeoutSeconds)), "An Abort participant did not finish.");
        }

        var attempts = samples.Sum(sample => sample.Attempts);
        var wins = samples.Sum(sample => sample.Wins);
        Require(attempts == queueSize * rounds && wins == (alreadyAborted ? 0 : attempts), "Foreign attempts/wins differ.");
        Require(callback.Calls == 0, "An inactive callback executed.");
        return new
        {
            kind = "foreign", queueSize, rounds, workers, alreadyAborted,
            ownerThread = Environment.CurrentManagedThreadId, attempts, wins, sumRoundMaximumParticipantTicks,
            clockPairs = rounds * workers, frequency = Stopwatch.Frequency, samples, physicalCountChecked = true,
        };
    }

    /// <summary>Creates background participants before starting any measurement.</summary>
    /// <param name="operations">The reusable outside-clock handles.</param>
    /// <param name="rounds">The participant round count.</param>
    /// <param name="start">The setup-complete barrier.</param>
    /// <param name="finished">The counters-published barrier.</param>
    /// <param name="samples">The preallocated per-thread accumulators.</param>
    /// <returns>The started participant threads.</returns>
    private static Thread[] StartWorkers(
        DispatcherOperation[] operations,
        int rounds,
        Barrier start,
        Barrier finished,
        AbortSample[] samples)
    {
        var threads = new Thread[samples.Length];
        for (var index = 0; index < threads.Length; index++)
        {
            var partition = index;
            threads[index] = new Thread(() => RunWorker(operations, partition, rounds, start, finished, samples)) { IsBackground = true };
            threads[index].Start();
        }

        return threads;
    }

    /// <summary>Captures failures and keeps barrier waits outside the timed API loop.</summary>
    /// <param name="operations">The current round handles.</param>
    /// <param name="partition">The participant offset.</param>
    /// <param name="rounds">The number of rounds.</param>
    /// <param name="start">The round start barrier.</param>
    /// <param name="finished">The round completion barrier.</param>
    /// <param name="samples">The participant accumulators.</param>
    private static void RunWorker(
        DispatcherOperation[] operations,
        int partition,
        int rounds,
        Barrier start,
        Barrier finished,
        AbortSample[] samples)
    {
        try
        {
            for (var round = 0; round < rounds; round++)
            {
                Rendezvous(start);
                MeasureRound(operations, partition, samples.Length, samples[partition]);
                Rendezvous(finished);
            }
        }
        catch (Exception error)
        {
            samples[partition].Failure = error;
        }
    }

    /// <summary>Bounds a setup or completion rendezvous outside counters.</summary>
    /// <param name="barrier">The participant barrier.</param>
    private static void Rendezvous(Barrier barrier) =>
        Require(barrier.SignalAndWait(TimeSpan.FromSeconds(ParticipantTimeoutSeconds)), "An Abort barrier timed out.");

    /// <summary>Records one participant's counters without conflating thread-local allocation totals.</summary>
    public sealed class AbortSample
    {
        /// <summary>Gets or sets the actual sampling thread identity.</summary>
        public int Thread { get; set; }

        /// <summary>Gets or sets attempted existing-API calls.</summary>
        public int Attempts { get; set; }

        /// <summary>Gets or sets successful claims.</summary>
        public int Wins { get; set; }

        /// <summary>Gets or sets the sum of unadjusted elapsed ticks.</summary>
        public long Elapsed { get; set; }

        /// <summary>Gets or sets the latest round's unadjusted ticks.</summary>
        public long LastElapsed { get; set; }

        /// <summary>Gets or sets bytes observed only on this participant thread.</summary>
        public long Allocated { get; set; }

        /// <summary>Gets or sets a setup or execution failure that invalidates the sample.</summary>
        public Exception? Failure { get; set; }
    }
}
