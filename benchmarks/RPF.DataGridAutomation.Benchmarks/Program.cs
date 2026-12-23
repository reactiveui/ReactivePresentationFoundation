// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.DataGridAutomation.Benchmarks;

const string TraceChildren = "--trace";

const string TraceFirst = "--trace-first";

if (args is [TraceChildren or TraceFirst or "--trace-search"])
{
    const int Operations = 1_000_000;
    const int SearchOperations = 50_000_000;
    const int PropertySearchOperations = 1_000_000;
    const int Columns = 18;
    var benchmark = new RowChildrenBenchmarks { Columns = Columns };
    benchmark.Setup();
    var total = 0L;
    var operationCount = args[0] switch { TraceChildren => Operations, TraceFirst => SearchOperations, _ => PropertySearchOperations };
    for (var i = 0; i < operationCount; i++)
    {
        if (args[0] == TraceChildren)
        {
            total += benchmark.Children();
        }
        else
        {
            GC.KeepAlive(args[0] == TraceFirst ? benchmark.FirstCell() : benchmark.MissingCellName());
        }
    }

    GC.KeepAlive(total);
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(RowChildrenBenchmarks).Assembly).Run(args);
}
