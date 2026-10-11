// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.BorderRendering.Benchmarks;

if (args is ["--trace-snapping"])
{
    const int Operations = 100_000;
    const int Children = 16;
    var benchmark = new SnappingInheritanceBenchmarks { Children = Children };
    benchmark.Setup();
    var result = false;
    for (var i = 0; i < Operations; i++)
    {
        result = benchmark.Toggle();
    }

    GC.KeepAlive(result);
}
else if (args is ["--trace"])
{
    const int Operations = 2_000_000;
    const int TraceWidth = 100;
    var benchmark = new BorderRenderingBenchmarks { Width = TraceWidth, Rounded = false };
    benchmark.Setup();
    var result = 0;
    for (var i = 0; i < Operations; i++)
    {
        result = benchmark.Record();
    }

    GC.KeepAlive(result);
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(BorderRenderingBenchmarks).Assembly).Run(args);
}
