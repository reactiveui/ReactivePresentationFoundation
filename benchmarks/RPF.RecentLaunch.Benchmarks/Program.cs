// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.RecentLaunch.Benchmarks;

if (args is ["--trace", var scenario, var countText] && int.TryParse(countText, out var count) && count > 0)
{
    var workload = new RecentLaunchBenchmarks { Scenario = scenario };
    workload.Setup();
    _ = workload.ForBookmarkItem();
    var totalLength = 0L;
    for (var index = 0; index < count; index++)
    {
        totalLength += workload.ForBookmarkItem().Length;
    }

    GC.KeepAlive(totalLength);
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(RecentLaunchBenchmarks).Assembly).Run(args);
}
