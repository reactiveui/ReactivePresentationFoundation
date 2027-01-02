// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using BenchmarkDotNet.Running;
using RPF.DataTransfer.Benchmarks;

if (args is ["--trace", var workload, var count] && int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out var operations))
{
    // One workload in a loop, for an EventPipe trace of the real entry points.
    const int TraceItems = 1024;
    var benchmark = new DataObjectSerializationBenchmarks { Items = TraceItems };
    benchmark.Setup();
    Func<int> operation = workload switch
    {
        "drag-format" => benchmark.DragFormat,
        "set-typed" => benchmark.SetTypedData,
        "get-typed" => benchmark.GetTypedData,
        "set-json" => benchmark.SetJsonData,
        "get-json" => benchmark.GetJsonData,
        _ => throw new ArgumentException("Unknown workload.", nameof(args)),
    };
    var result = 0;
    for (var index = 0; index < operations; index++)
    {
        result += operation();
    }

    GC.KeepAlive(result);
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(DataObjectSerializationBenchmarks).Assembly).Run(args);
}
