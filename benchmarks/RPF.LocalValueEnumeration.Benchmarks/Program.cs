// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.Windows;

namespace RPF.LocalValueEnumeration.Benchmarks;

/// <summary>Separates snapshot capture cost from traversal and validates all measured local origins.</summary>
internal static class Program
{
    /// <summary>Defines the measured operations in each independent batch.</summary>
    private const int Operations = 10_000;

    /// <summary>Defines discarded warmup operations.</summary>
    private const int WarmupOperations = 1000;

    /// <summary>Defines independent samples per workload.</summary>
    private const int Samples = 7;

    /// <summary>Converts timestamp seconds to nanoseconds.</summary>
    private const double NanosecondsPerSecond = 1_000_000_000D;

    /// <summary>Divides the integer progression checksum.</summary>
    private const int ProgressionDivisor = 2;

    /// <summary>Defines the tested local and lower-layer counts.</summary>
    private static readonly int[] Counts = [0, 1, 16, 128];

    /// <summary>Writes measurements only after completing all measured batches.</summary>
    private static void Main()
    {
        var rows = new List<Measurement>();
        foreach (var localCount in Counts)
        {
            foreach (var lowerCount in Counts)
            {
                var owner = CreateOwner(localCount, lowerCount);
                var snapshot = owner.GetLocalValueEnumerator();
                var expectedTraversal = (long)localCount * (localCount - 1) / ProgressionDivisor;
                ValidateSnapshot(owner, snapshot, localCount, expectedTraversal);

                for (var sample = 0; sample < Samples; sample++)
                {
                    rows.Add(Measure("capture", localCount, lowerCount, sample, () => owner.GetLocalValueEnumerator().Count, localCount));
                    rows.Add(Measure("traverse-captured", localCount, lowerCount, sample, () => Traverse(snapshot), expectedTraversal));
                    rows.Add(Measure("capture-and-traverse", localCount, lowerCount, sample, () => Traverse(owner.GetLocalValueEnumerator()), expectedTraversal));
                }
            }
        }

        var output = Console.Out;
        output.WriteLine("workload,local_count,style_count,sample,operations,nanoseconds_per_operation,managed_bytes_per_operation,checksum");
        foreach (var row in rows)
        {
            var identity = string.Create(CultureInfo.InvariantCulture, $"{row.Workload},{row.LocalCount},{row.StyleCount},{row.Sample},{Operations}");
            output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{identity},{row.NanosecondsPerOperation:F3},{row.ManagedBytesPerOperation:F3},{row.Checksum}"));
        }
    }

    /// <summary>Assigns the actual local and lower-layer values before measurement.</summary>
    /// <param name="localCount">The local assignment count.</param>
    /// <param name="lowerCount">The style-only assignment count.</param>
    /// <returns>The initialized owner.</returns>
    private static BenchmarkOwner CreateOwner(int localCount, int lowerCount)
    {
        var owner = new BenchmarkOwner();
        for (var index = 0; index < localCount; index++)
        {
            owner.SetValue(BenchmarkOwner.LocalProperties[index], index);
        }

        for (var index = 0; index < lowerCount; index++)
        {
            owner.AssignStyle(BenchmarkOwner.LowerProperties[index], index);
        }

        return owner;
    }

    /// <summary>Validates the actual captured identities and checksum before measurement.</summary>
    /// <param name="owner">The initialized owner.</param>
    /// <param name="snapshot">The captured snapshot.</param>
    /// <param name="localCount">The expected local assignment count.</param>
    /// <param name="expectedTraversal">The expected traversal checksum.</param>
    private static void ValidateSnapshot(BenchmarkOwner owner, LocalValueEnumerator snapshot, int localCount, long expectedTraversal)
    {
        if (snapshot.Count != localCount)
        {
            throw new InvalidOperationException("Lower-layer values leaked into the local snapshot.");
        }

        var identities = snapshot;
        while (identities.MoveNext())
        {
            var entry = identities.Current;
            if (Array.IndexOf(BenchmarkOwner.LocalProperties, entry.Property) < 0
                || !ReferenceEquals(entry.Value, owner.ReadLocalValue(entry.Property)))
            {
                throw new InvalidOperationException("A captured entry did not preserve its local property/value identity.");
            }
        }

        if (Traverse(snapshot) == expectedTraversal)
        {
            return;
        }

        throw new InvalidOperationException("Local snapshot traversal did not preserve assigned values.");
    }

    /// <summary>Measures one batch independently of source setup, validation and output.</summary>
    /// <param name="workload">The measured operation.</param>
    /// <param name="localCount">The number of actual local assignments.</param>
    /// <param name="styleCount">The number of style-only assignments.</param>
    /// <param name="sample">The independent batch index.</param>
    /// <param name="operation">The operation to measure.</param>
    /// <param name="expected">The expected result per operation.</param>
    /// <returns>The validated batch measurement.</returns>
    private static Measurement Measure(string workload, int localCount, int styleCount, int sample, Func<long> operation, long expected)
    {
        for (var warmup = 0; warmup < WarmupOperations; warmup++)
        {
            if (operation() != expected)
            {
                throw new InvalidOperationException("Warmup checksum mismatch.");
            }
        }

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        long checksum = 0;
        for (var index = 0; index < Operations; index++)
        {
            checksum += operation();
        }

        var elapsed = Stopwatch.GetTimestamp() - started;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        if (checksum != expected * Operations)
        {
            throw new InvalidOperationException("Measured checksum mismatch.");
        }

        return new(workload, localCount, styleCount, sample, elapsed * (NanosecondsPerSecond / Stopwatch.Frequency) / Operations, (double)allocated / Operations, checksum);
    }

    /// <summary>Traverses a cursor copy without changing the retained snapshot's position.</summary>
    /// <param name="cursor">The captured local-value cursor.</param>
    /// <returns>The checksum of assigned integer values.</returns>
    private static long Traverse(LocalValueEnumerator cursor)
    {
        long checksum = 0;
        while (cursor.MoveNext())
        {
            checksum += (int)cursor.Current.Value!;
        }

        return checksum;
    }

    /// <summary>Supplies style-only assignments that must not increase capture work or local count.</summary>
    private sealed class BenchmarkOwner : DependencyObject
    {
        /// <summary>Stores registered local identities outside all measured work.</summary>
        internal static readonly DependencyProperty[] LocalProperties = RegisterProperties("BenchmarkLocal");

        /// <summary>Stores registered lower-layer identities outside all measured work.</summary>
        internal static readonly DependencyProperty[] LowerProperties = RegisterProperties("BenchmarkStyle");

        /// <summary>Assigns a lower-layer value during unmeasured setup.</summary>
        /// <param name="property">The style property.</param>
        /// <param name="value">The style value.</param>
        internal void AssignStyle(DependencyProperty property, int value) => SetStyleValue(property, value);

        /// <summary>Registers a bounded property set before any measured batch.</summary>
        /// <param name="prefix">The distinct local or lower-layer prefix.</param>
        /// <returns>The property identities.</returns>
        private static DependencyProperty[] RegisterProperties(string prefix)
        {
            const int MaximumProperties = 128;
            var properties = new DependencyProperty[MaximumProperties];
            for (var index = 0; index < properties.Length; index++)
            {
                properties[index] = DependencyProperty.Register(prefix + index.ToString(CultureInfo.InvariantCulture), typeof(int), typeof(BenchmarkOwner), new(0));
            }

            return properties;
        }
    }

    /// <summary>Defines one measured and validated batch.</summary>
    /// <param name="Workload">The operation name.</param>
    /// <param name="LocalCount">The local assignment count.</param>
    /// <param name="StyleCount">The lower-layer assignment count.</param>
    /// <param name="Sample">The sample index.</param>
    /// <param name="NanosecondsPerOperation">The elapsed batch time divided by operation count.</param>
    /// <param name="ManagedBytesPerOperation">The calling thread's managed allocations divided by operation count.</param>
    /// <param name="Checksum">The consumed batch result.</param>
    private sealed record Measurement(string Workload, int LocalCount, int StyleCount, int Sample, double NanosecondsPerOperation, double ManagedBytesPerOperation, long Checksum);
}
