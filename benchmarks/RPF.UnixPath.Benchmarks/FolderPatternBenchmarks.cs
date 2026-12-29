// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using BenchmarkDotNet.Attributes;
using Microsoft.Win32;

namespace RPF.UnixPath.Benchmarks;

/// <summary>Measures typed absolute paths against a real local filesystem.</summary>
public class FolderPatternBenchmarks
{
    /// <summary>The fixture parent.</summary>
    private DirectoryInfo _root = null!;

    /// <summary>The input spelling.</summary>
    private string _path = string.Empty;

    /// <summary>Gets or sets the typed leaf.</summary>
    [Params("folder", "literal*", "missing?", "missing*")]
    public string Leaf { get; set; } = string.Empty;

    /// <summary>Creates the literal fixtures outside measurement.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _root = Directory.CreateTempSubdirectory("rpf-entry-pattern-");
        _ = _root.CreateSubdirectory("folder");
        _ = _root.CreateSubdirectory("literal*");
        _path = Path.Combine(_root.FullName, Leaf);
    }

    /// <summary>Resolves the input on the GTK acceptance path.</summary>
    /// <returns>The selected path before final directory validation.</returns>
    [Benchmark]
    public string Resolve() => GtkFolderEntryResolver.ResolveCancellable(_path, _root.FullName, false, static () => false)[0];

    /// <summary>Removes only the benchmark fixture.</summary>
    [GlobalCleanup]
    public void Cleanup() => _root.Delete(recursive: true);
}
