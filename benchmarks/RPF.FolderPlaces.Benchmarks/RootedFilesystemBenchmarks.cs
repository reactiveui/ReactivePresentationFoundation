// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;
using RPF.FolderLinkAot.Tests;

namespace RPF.FolderPlaces.Benchmarks;

/// <summary>Measures rooted parent checks through the real filesystem resolver.</summary>
public class RootedFilesystemBenchmarks : IDisposable
{
    /// <summary>The prepared fixture.</summary>
    private RootedFilesystemBenchmarkAdapter _adapter = null!;

    /// <summary>Gets or sets the parent availability.</summary>
    [Params("missing-first", "missing-second", "existing", "control")]
    public string Input { get; set; } = string.Empty;

    /// <summary>Prepares the fixture and checks the actual resolved paths.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _adapter = new(Input);
        var expected = Input switch { "existing" => -1, "control" => 1, _ => 0 };
        if (_adapter.RunShared() != expected || _adapter.RunGtk() != expected)
        {
            throw new InvalidOperationException("The benchmark loaded unexpected filesystem behavior.");
        }
    }

    /// <summary>Runs shared resolution.</summary>
    /// <returns>The observed result category.</returns>
    [Benchmark]
    public int Shared() => _adapter.RunShared();

    /// <summary>Runs the GTK probe.</summary>
    /// <returns>The observed result category.</returns>
    [Benchmark]
    public int Gtk() => _adapter.RunGtk();

    /// <summary>Removes the fixture directory.</summary>
    [GlobalCleanup]
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the benchmark fixture.</summary>
    /// <param name="disposing">Whether managed resources should be released.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _adapter?.Dispose();
            _adapter = null!;
        }
    }
}
