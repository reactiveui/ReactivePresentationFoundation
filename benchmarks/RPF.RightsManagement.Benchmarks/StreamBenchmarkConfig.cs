// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Engines;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Toolchains.InProcess.Emit;

namespace RPF.RightsManagement.Benchmarks;

/// <summary>Runs each workload in the process of the selected target framework, with one invocation per iteration.</summary>
public sealed class StreamBenchmarkConfig : ManualConfig
{
    /// <summary>The number of warmup iterations.</summary>
    private const int Warmups = 5;

    /// <summary>The number of measured iterations.</summary>
    private const int Iterations = 30;

    /// <summary>Initializes a new instance of the <see cref="StreamBenchmarkConfig"/> class.</summary>
    public StreamBenchmarkConfig() => AddJob(Job.Default
        .WithToolchain(InProcessEmitToolchain.Instance)
        .WithStrategy(RunStrategy.Throughput)
        .WithWarmupCount(Warmups)
        .WithIterationCount(Iterations)
        .WithInvocationCount(1)
        .WithUnrollFactor(1));
}
