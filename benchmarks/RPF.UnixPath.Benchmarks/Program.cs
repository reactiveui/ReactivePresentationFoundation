// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;

if (args is ["--trace-pattern"])
{
    const int PatternIterations = 100_000;
    foreach (var leaf in new[] { "folder", "literal*", "missing?", "missing*" })
    {
        var workload = new RPF.UnixPath.Benchmarks.FolderPatternBenchmarks { Leaf = leaf };
        workload.Setup();
        try
        {
            for (var index = 0; index < PatternIterations; index++)
            {
                _ = workload.Resolve();
            }
        }
        finally
        {
            workload.Cleanup();
        }
    }

    return;
}

if (args is ["--trace-selection"])
{
    const int ComponentLength = 200;
    const int Iterations = 500_000;
    foreach (var trailing in new[] { false, true })
    {
        var workload = new RPF.UnixPath.Benchmarks.DirectorySelectionBenchmarks { Length = ComponentLength, Trailing = trailing };
        workload.Setup();
        try
        {
            for (var index = 0; index < Iterations; index++)
            {
                _ = workload.Resolve();
            }
        }
        finally
        {
            workload.Cleanup();
        }
    }

    return;
}

_ = BenchmarkSwitcher.FromAssembly(typeof(RPF.UnixPath.Benchmarks.ParentTraversalBenchmarks).Assembly).Run(args);
