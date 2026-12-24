// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.EmptyText.Benchmarks;

if (args is ["--trace"])
{
    var workload = new EmptyTextBenchmarks { Length = 0 };
    workload.Setup();
    const int TraceIterations = 10_000_000;
    double sum = 0;
    for (int iteration = 0; iteration < TraceIterations; iteration++)
    {
        sum += workload.Metrics();
    }

    GC.KeepAlive(sum);
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(EmptyTextBenchmarks).Assembly).Run(args);
}
