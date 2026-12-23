// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.TextLayout.Benchmarks;

namespace RPF.FaceAdvance.Benchmarks;

/// <summary>Runs shared face cache timing and profiling workloads.</summary>
internal static class Program
{
    /// <summary>Runs the requested workload.</summary>
    /// <param name="args">The command line.</param>
    private static void Main(string[] args)
    {
        if (args is ["--profile"])
        {
            const int characters = 1024;
            const int workers = 8;
            const int iterations = 100_000;
            var workload = new FaceAdvanceConcurrencyBenchmarks { Characters = characters, Workers = 1 };
            workload.Setup();
            workload.Workers = workers;
            for (var iteration = 0; iteration < iterations; iteration++)
            {
                workload.Format();
            }

            return;
        }

        _ = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}
