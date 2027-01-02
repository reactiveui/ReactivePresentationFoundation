// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.HitTesting.Benchmarks;

if (args is ["--trace"])
{
    var workload = new VisualHitBenchmarks();
    workload.Setup();
    const int Iterations = 10_000;
    const int Passes = 2;
    for (var pass = 0; pass < Passes; pass++)
    {
        var start = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < Iterations; i++)
        {
            workload.GeometryMiss();
            workload.PointMiss();
            workload.GeometryEdge();
            workload.PointHit();
        }

        GC.KeepAlive((GC.GetAllocatedBytesForCurrentThread() - start) / Iterations);
    }
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(VisualHitBenchmarks).Assembly).Run(args);
}
