// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using BenchmarkDotNet.Running;

namespace RPF.Tiff.Benchmarks;

/// <summary>Runs the TIFF decoding and encoding benchmarks, or a decode loop for a profiler.</summary>
internal static class Program
{
    /// <summary>The argument that selects the profiler loop.</summary>
    private const string TraceArgument = "--trace";

    /// <summary>The number of arguments of the profiler loop: the switch, the image and the count.</summary>
    private const int TraceArgumentCount = 3;

    /// <summary>Runs the selected benchmarks, or with <c>--trace image count</c> decodes one input that many times.</summary>
    /// <param name="args">BenchmarkDotNet arguments, or the profiler loop arguments.</param>
    private static void Main(string[] args)
    {
        if (args.Length == TraceArgumentCount && args[0] == "--trace-metadata")
        {
            TiffMetadataBenchmarks metadata = new() { Side = int.Parse(args[1], CultureInfo.InvariantCulture) };
            metadata.Setup();
            var iterations = int.Parse(args[TraceArgumentCount - 1], CultureInfo.InvariantCulture);
            for (var i = 0; i < iterations; i++)
            {
                _ = metadata.RoundTrip() ?? throw new InvalidOperationException("Missing TIFF subdirectory.");
            }

            return;
        }

        if (args.Length == TraceArgumentCount && args[0] == TraceArgument)
        {
            TiffDecodeBenchmarks benchmark = new() { Image = args[1] };
            benchmark.Setup();
            var count = int.Parse(args[TraceArgumentCount - 1], CultureInfo.InvariantCulture);
            for (var i = 0; i < count; i++)
            {
                _ = benchmark.Decode();
            }

            return;
        }

        _ = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}
