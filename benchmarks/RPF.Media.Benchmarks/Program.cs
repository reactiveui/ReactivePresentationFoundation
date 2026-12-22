// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.Media.Benchmarks;

if (args is ["--trace"])
{
    const int Iterations = 500_000;
    const int SegmentLength = 180;
    var source = new SourceBenchmarks { Length = SegmentLength, Network = true };
    source.Setup();
    for (var i = 0; i < Iterations; i++)
    {
        _ = source.Admit();
    }

    return;
}

_ = BenchmarkSwitcher.FromAssembly(typeof(SourceBenchmarks).Assembly).Run(args);
