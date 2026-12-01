// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures the first access to a dispatcher preference in a fresh process.</summary>
[SimpleJob(RunStrategy.ColdStart, launchCount: 10, warmupCount: 0, iterationCount: 1)]
public class CompatibilityPreferenceBenchmarks
{
    /// <summary>Reads the public preference without using package signing.</summary>
    /// <returns>The current preference value.</returns>
    [Benchmark]
    public bool ReadDispatcherPreference() => BaseCompatibilityPreferences.ReuseDispatcherSynchronizationContextInstance;
}
