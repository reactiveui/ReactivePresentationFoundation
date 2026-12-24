// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.ArcBounds.Benchmarks;

const int TraceArcs = 32;

const int TraceOperations = 1_000_000;

if (args is ["--trace"])
{
    var benchmark = new ArcBoundsBenchmarks { Arcs = TraceArcs };
    benchmark.Setup();
    for (var index = 0; index < TraceOperations; index++)
    {
        _ = benchmark.Bounds();
    }
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(ArcBoundsBenchmarks).Assembly).Run(args);
}
