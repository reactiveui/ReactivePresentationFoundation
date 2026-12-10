// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;

namespace RPF.Xaml.Compiler.Benchmarks;

/// <summary>Measures CLR namespace validation at the generated-type boundary.</summary>
[WarmupCount(5)]
[IterationCount(15)]
public class XamlTypesBenchmarks
{
    /// <summary>Resolves an ordinary assembly-qualified application type.</summary>
    /// <returns>The generated qualified C# type name.</returns>
    [Benchmark]
    public string ResolveClrType() =>
        XamlTypes.Resolve("clr-namespace:Benchmark.Controls;assembly=Benchmark.Controls", "DashboardView");
}
