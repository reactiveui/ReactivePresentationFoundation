// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using BenchmarkDotNet.Running;
using RPF.GridDefinitions.Benchmarks;

if (args is ["--trace", var count, ..])
{
    const int Operations = 200_000;
    var only = args is [_, _, var name, ..] ? name : null;
    var benchmark = new GridDefinitionBenchmarks { Count = int.Parse(count, CultureInfo.InvariantCulture) };
    benchmark.Setup();
    var result = 0D;
    for (var i = 0; i < Operations; i++)
    {
        result += only is null or nameof(GridDefinitionBenchmarks.AddAndClear) ? benchmark.AddAndClear() : 0;
        result += only is null or nameof(GridDefinitionBenchmarks.InsertAndRemoveAtFront) ? benchmark.InsertAndRemoveAtFront() : 0;
        result += only is null or nameof(GridDefinitionBenchmarks.IndexOfEach) ? benchmark.IndexOfEach() : 0;
        result += only is null or nameof(GridDefinitionBenchmarks.Enumerate) ? benchmark.Enumerate() : 0;
        result += only is null or nameof(GridDefinitionBenchmarks.EditAndMeasure) ? benchmark.EditAndMeasure() : 0;
        result += only is null or nameof(GridDefinitionBenchmarks.LogicalChildren) ? benchmark.LogicalChildren() : 0;
    }

    GC.KeepAlive(result);
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(GridDefinitionBenchmarks).Assembly).Run(args);
}
