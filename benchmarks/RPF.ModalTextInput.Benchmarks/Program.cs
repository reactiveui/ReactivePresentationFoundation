// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.ModalTextInput.Benchmarks;

if (args is ["--trace", var mode])
{
    const int TraceOperations = 5_000_000;
    var fixture = new ModalTextInputBenchmarks { Suppressed = mode == "suppressed" };
    fixture.Setup();
    try
    {
        for (var i = 0; i < TraceOperations; i++)
        {
            fixture.PumpModeChange();
        }
    }
    finally
    {
        fixture.Cleanup();
    }
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(ModalTextInputBenchmarks).Assembly).Run(args);
}
