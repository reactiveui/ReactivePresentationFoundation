// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;
using RPF.FolderLinkAot.Tests;

namespace RPF.FolderPlaces.Benchmarks;

/// <summary>Measures normal and single-dot custom-place resolution.</summary>
public class SingleDotBenchmarks
{
    /// <summary>The prebuilt source-linked fixture.</summary>
    private SingleDotBenchmarkAdapter _adapter = null!;

    /// <summary>Gets or sets the literal place.</summary>
    [Params("fixture", ".")]
    public string Path { get; set; } = string.Empty;

    /// <summary>Creates the caller inputs outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _adapter = new(Path);
        var expected = Environment.GetEnvironmentVariable("RPF_BENCHMARK_DOT_EXPECTATION");
        if (Path == "." && expected is not null)
        {
            var shouldAccept = expected switch
            {
                "accept" => true,
                "reject" => false,
                _ => throw new InvalidOperationException("Unknown benchmark expectation."),
            };
            if (_adapter.RunGtk() != shouldAccept || _adapter.RunShared() != shouldAccept)
            {
                throw new InvalidOperationException("The benchmark loaded unexpected resolver behavior.");
            }
        }
    }

    /// <summary>Runs the GTK worker and consumes its result or rejection.</summary>
    /// <returns>Whether the place was accepted.</returns>
    [Benchmark]
    public bool Gtk() => _adapter.RunGtk();

    /// <summary>Runs shared resolution and consumes its result or rejection.</summary>
    /// <returns>Whether the place was accepted.</returns>
    [Benchmark]
    public bool Shared() => _adapter.RunShared();
}
