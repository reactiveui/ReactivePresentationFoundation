// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.ShaderDisassembly.Benchmarks;

if (args is ["--trace-shader"])
{
    const int Operations = 250_000;
    const int TraceInstructionCount = 8;
    var fixture = new ShaderDisassemblyBenchmarks { InstructionCount = TraceInstructionCount };
    fixture.Setup();
    string? result = null;
    for (var index = 0; index < Operations; index++)
    {
        result = fixture.Disassemble();
    }

    GC.KeepAlive(result);
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(ShaderDisassemblyBenchmarks).Assembly).Run(args);
}
