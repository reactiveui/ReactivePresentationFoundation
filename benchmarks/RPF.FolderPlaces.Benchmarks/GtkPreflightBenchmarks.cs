// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;
using RPF.FolderLinkAot.Tests;

namespace RPF.FolderPlaces.Benchmarks;

/// <summary>Measures GTK place preparation with different filesystem lookup counts.</summary>
public class GtkPreflightBenchmarks : IDisposable
{
    /// <summary>The medium fixture size.</summary>
    private const int MediumPlaces = 4;

    /// <summary>The large fixture size.</summary>
    private const int ManyPlaces = 16;

    /// <summary>The prepared fixture.</summary>
    private GtkPreflightBenchmarkAdapter _adapter = null!;

    /// <summary>Gets or sets the lookup fixture.</summary>
    [Params("empty", "injected", "known", "one", "four", "many", "rooted-missing", "rooted-existing")]
    public string Input { get; set; } = string.Empty;

    /// <summary>Prepares and verifies the fixture.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _adapter = new(Input);
        var expected = Input switch { "empty" or "rooted-missing" => 0, "rooted-existing" => -1, "one" => 1, "four" => MediumPlaces, _ => ManyPlaces };
        if (_adapter.Run() != expected)
        {
            throw new InvalidOperationException("Unexpected preflight result.");
        }
    }

    /// <summary>Runs the production GTK probe.</summary>
    /// <returns>The number of available places.</returns>
    [Benchmark]
    public int Prepare() => _adapter.Run();

    /// <summary>Removes the fixture.</summary>
    [GlobalCleanup]
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the managed fixture.</summary>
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
