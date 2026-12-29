// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.GtkSidebar.Benchmarks;

if (args is ["--trace", var ordered])
{
    var workload = new SidebarBenchmarks { Ordered = bool.Parse(ordered) };
    workload.Setup();
    try
    {
        const int TraceMilliseconds = 12_000;
        var end = Environment.TickCount64 + TraceMilliseconds;
        while (Environment.TickCount64 < end)
        {
            workload.Populate();
        }
    }
    finally
    {
        workload.Cleanup();
    }
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(SidebarBenchmarks).Assembly).Run(args);
}
