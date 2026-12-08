// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;
using RPF.FolderLinkAot.Tests;

namespace RPF.FolderPlaces.Benchmarks;

/// <summary>Measures shared custom-place resolution for nested and trailing paths.</summary>
public class NestedPlaceBenchmarks
{
    /// <summary>The prepared source-linked resolver adapter.</summary>
    private NestedPlaceBenchmarkAdapter _adapter = null!;

    /// <summary>Gets or sets the relative custom-place input.</summary>
    [Params("parent\\child", "parent\\child\\grandchild\\leaf", "parent\\child\\", "parent\\..\\leaf")]
    public string Path { get; set; } = string.Empty;

    /// <summary>Constructs inputs outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _adapter = new(Path);
        var root = System.IO.Path.GetPathRoot(Environment.CurrentDirectory)!;
        var expected = Path.Contains("..", StringComparison.Ordinal)
            ? null
            : System.IO.Path.Combine(root, Path.TrimEnd('\\').Replace('\\', System.IO.Path.DirectorySeparatorChar));
        if (Environment.GetEnvironmentVariable("RPF_BENCHMARK_RELATIVE_EXPECTATION") == "legacy")
        {
            expected = Path;
        }

        if (_adapter.Run() != expected)
        {
            throw new InvalidOperationException("The benchmark loaded unexpected resolver behavior.");
        }
    }

    /// <summary>Resolves the custom place through the production entry point.</summary>
    /// <returns>The resolved path, or null when the place is skipped.</returns>
    [Benchmark]
    public string? Resolve() => _adapter.Run();
}
