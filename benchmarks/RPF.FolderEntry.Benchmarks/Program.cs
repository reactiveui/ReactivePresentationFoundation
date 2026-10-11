// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;

if (args is ["--trace", var lengthText, var iterationsText] &&
    int.TryParse(lengthText, out var length) && int.TryParse(iterationsText, out var iterations) && iterations > 0)
{
    var workload = new RPF.FolderEntry.Benchmarks.FolderEntryReturnBenchmarks { NameLength = length };
    workload.Setup();
    try
    {
        string? result = null;
        for (var index = 0; index < iterations; index++)
        {
            result = workload.ReturnOnChild();
        }

        GC.KeepAlive(result);
    }
    finally
    {
        workload.Cleanup();
    }
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(RPF.FolderEntry.Benchmarks.FolderEntryReturnBenchmarks).Assembly).Run(args);
}
