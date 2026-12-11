// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;
using RPF.FolderLinkAot.Tests;

namespace RPF.FolderPlaces.Benchmarks;

/// <summary>Measures ordered rooted-drive parent checks and a valid control.</summary>
public class RootedParentBenchmarks
{
    /// <summary>The prepared production-entry adapter.</summary>
    private RootedParentBenchmarkAdapter _adapter = null!;

    /// <summary>Gets or sets the parent availability.</summary>
    [Params("missing-first", "missing-second", "existing", "control")]
    public string Input { get; set; } = string.Empty;

    /// <summary>Prepares the fixture and validates the selected source behavior.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _adapter = new(Input);
        var expectation = Environment.GetEnvironmentVariable("RPF_BENCHMARK_PARENT_EXPECTATION");
        var accepted = Input == "control" || (expectation == "ordered" && Input is "missing-first" or "missing-second");
        if (expectation is not ("eager" or "ordered") || _adapter.RunShared() != accepted || _adapter.RunGtk() != accepted)
        {
            throw new InvalidOperationException("The benchmark loaded unexpected parent-order behavior.");
        }
    }

    /// <summary>Runs shared resolution.</summary>
    /// <returns>Whether resolution did not throw.</returns>
    [Benchmark]
    public bool Shared() => _adapter.RunShared();

    /// <summary>Runs the GTK probe.</summary>
    /// <returns>Whether the probe did not throw.</returns>
    [Benchmark]
    public bool Gtk() => _adapter.RunGtk();
}
