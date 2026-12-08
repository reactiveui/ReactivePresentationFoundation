// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.Wayland.Configure.Benchmarks;
using RPF.Wayland.Tests;

if (args is ["--trace", var mode])
{
    const int repetitions = 100_000;
    const int batchSize = 8;
    var proposal = mode switch
    {
        "surface" => false,
        "proposal" => true,
        _ => throw new ArgumentException("Use surface or proposal for trace mode."),
    };
    using var adapter = new SeatCapabilityLifecycleTests.ConfigureBenchmarkAdapter();
    for (var index = 0; index < repetitions; index++)
    {
        adapter.Run(batchSize, proposal);
    }
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(ConfigureBenchmarks).Assembly).Run(args);
}
