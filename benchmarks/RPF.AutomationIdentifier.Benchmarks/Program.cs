// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Running;
using RPF.AutomationIdentifier.Benchmarks;

if (args is ["--trace"])
{
    const int iterations = 20_000_000;
    var workload = new IdentifierBenchmarks();
    var result = 0;
    for (var i = 0; i < iterations; i++)
    {
        result ^= workload.Registered();
        result ^= workload.Unregistered();
    }

    GC.KeepAlive(result);
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(IdentifierBenchmarks).Assembly).Run(args);
}
