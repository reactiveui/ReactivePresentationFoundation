// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Engines;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Toolchains.InProcess.Emit;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures the first access to a dispatcher preference in a fresh process.</summary>
[Config(typeof(FirstReadConfig))]
public class CompatibilityPreferenceBenchmarks
{
    /// <summary>Reads the public preference without using package signing.</summary>
    /// <returns>The current preference value.</returns>
    [Benchmark]
    public bool ReadDispatcherPreference() => BaseCompatibilityPreferences.ReuseDispatcherSynchronizationContextInstance;

    /// <summary>Keeps the benchmark in the app that carries RPF's runtime assembly identities.</summary>
    public sealed class FirstReadConfig : ManualConfig
    {
        /// <summary>Initializes a new instance of the <see cref="FirstReadConfig"/> class.</summary>
        public FirstReadConfig() => AddJob(Job.Dry.WithToolchain(InProcessEmitToolchain.Instance).WithStrategy(RunStrategy.ColdStart).WithWarmupCount(0));
    }
}
