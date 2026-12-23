// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.ImagingPacked.Benchmarks;

if (args is ["--trace-color"])
{
    const int TraceWidth = 1024;
    const int TraceIterations = 10_000;
    var workload = new ColorConversionBenchmarks { Width = TraceWidth };
    workload.Setup();
    for (int iteration = 0; iteration < TraceIterations; iteration++)
    {
        GC.KeepAlive(workload.Convert());
    }
}
else if (args is ["--trace"] or ["--trace-gray"])
{
    const int TraceWidth = 1024;
    const int TraceIterations = 100_000;
    var workload = new PackedConversionBenchmarks { Width = TraceWidth, Format = args[0] == "--trace-gray" ? "Gray16" : "Bgr565" };
    workload.Setup();
    for (int iteration = 0; iteration < TraceIterations; iteration++)
    {
        GC.KeepAlive(workload.Convert());
    }
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(PackedConversionBenchmarks).Assembly).Run(args);
}
