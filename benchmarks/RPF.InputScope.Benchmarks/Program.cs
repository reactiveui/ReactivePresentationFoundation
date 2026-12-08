// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Running;
using RPF.InputScope.Benchmarks;

if (args is ["--trace", var mode])
{
    InputScopeTrace.Run(mode);
}
else
{
    _ = BenchmarkSwitcher.FromAssembly(typeof(InputScopeBenchmarks).Assembly).Run(args);
}
