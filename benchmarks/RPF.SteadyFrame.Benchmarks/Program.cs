// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using BenchmarkDotNet.Running;

namespace RPF.SteadyFrame.Benchmarks;

/// <summary>Runs the steady-frame workloads.</summary>
internal static class Program
{
    /// <summary>Runs BenchmarkDotNet, or one workload in a loop for an EventPipe trace, printing the bytes it allocated per operation.</summary>
    /// <param name="args">BenchmarkDotNet arguments, or <c>--trace</c>, the workload name and the number of operations.</param>
    private static void Main(string[] args)
    {
        if (args is ["--trace", var workload, var count] && int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out var operations))
        {
            using var benchmark = new SteadyFrameBenchmarks();
            benchmark.Setup();
            Func<double> operation = workload switch
            {
                "layout" => benchmark.LayOut,
                "render" => benchmark.Render,
                "frame" => benchmark.Frame,
                "hover" => benchmark.Hover,
                _ => throw new ArgumentException("Unknown workload.", nameof(args)),
            };
            var result = 0D;
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var index = 0; index < operations; index++)
            {
                result += operation();
            }

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            GC.KeepAlive(result);
            Report(Console.Out, workload, (double)allocated / operations);
            return;
        }

        _ = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }

    /// <summary>Writes the bytes a traced workload allocated per operation.</summary>
    /// <param name="output">The writer of the report.</param>
    /// <param name="workload">The workload name.</param>
    /// <param name="bytesPerOperation">The bytes allocated per operation.</param>
    private static void Report(TextWriter output, string workload, double bytesPerOperation) =>
        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{workload}: {bytesPerOperation:F1} bytes per operation"));
}
