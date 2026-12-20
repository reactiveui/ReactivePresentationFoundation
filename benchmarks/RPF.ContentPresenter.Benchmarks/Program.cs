// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.ContentPresenter.Benchmarks;

if (args is ["--trace", var name, ..])
{
    const int Operations = 200_000;
    var swapOnly = args is [_, _, "swap"];
    var benchmark = new ContentPresenterBenchmarks { Content = Enum.Parse<PresentedContent>(name) };
    benchmark.Setup();
    var result = 0D;
    for (var i = 0; i < Operations; i++)
    {
        result += swapOnly ? 0 : benchmark.Relayout();
        result += benchmark.SwapContent();
    }

    GC.KeepAlive(result);
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(ContentPresenterBenchmarks).Assembly).Run(args);
}
