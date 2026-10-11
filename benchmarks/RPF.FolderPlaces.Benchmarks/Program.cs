// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;

if (args is ["--trace", var mode])
{
    RPF.FolderPlaces.Benchmarks.TraceWorkload.Run(mode);
}
else if (args is ["--allocation", var allocationMode, var outputPath])
{
    File.WriteAllText(outputPath, RPF.FolderPlaces.Benchmarks.TraceWorkload.MeasureAllocation(allocationMode));
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(RPF.FolderPlaces.Benchmarks.FolderPlacesBenchmarks).Assembly).Run(args);
}
