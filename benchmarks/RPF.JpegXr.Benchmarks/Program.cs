// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;

namespace RPF.JpegXr.Benchmarks;

/// <summary>Runs the JPEG XR decoding benchmarks.</summary>
internal static class Program
{
    /// <summary>Runs the selected benchmarks.</summary>
    /// <param name="args">BenchmarkDotNet arguments.</param>
    private static void Main(string[] args)
    {
        const int ProfileArgumentCount = 2;
        if (args.Length == ProfileArgumentCount && args[0] == "--cache-profile" && int.TryParse(args[1], out int count) && count > 0)
        {
            ProfileCache(count, false);
            ProfileCache(count, true);
            return;
        }

        _ = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }

    /// <summary>Repeats one URI cache workload for sampling outside BenchmarkDotNet.</summary>
    /// <param name="count">Number of reopens.</param>
    /// <param name="preserve">Whether to request ink samples first.</param>
    private static void ProfileCache(int count, bool preserve)
    {
        var benchmark = new JpegXrCacheBenchmarks { PreserveFirst = preserve };
        benchmark.Setup();
        for (int i = 0; i < count; i++)
        {
            _ = benchmark.Reopen();
        }
    }
}
