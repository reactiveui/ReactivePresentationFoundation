// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using BenchmarkDotNet.Attributes;
using Microsoft.Win32;

namespace RPF.UnixPath.Benchmarks;

/// <summary>Measures the final link lookup for an accepted GTK directory.</summary>
public class DirectorySelectionBenchmarks
{
    /// <summary>The owned fixture.</summary>
    private DirectoryInfo _root = null!;

    /// <summary>The selected path as entered.</summary>
    private string _path = string.Empty;

    /// <summary>Gets or sets the final component length.</summary>
    [Params(8, 200)]
    public int Length { get; set; }

    /// <summary>Gets or sets whether the selection ends with a separator.</summary>
    [Params(false, true)]
    public bool Trailing { get; set; }

    /// <summary>Creates the selected directory before measurement.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _root = Directory.CreateTempSubdirectory("rpf-selection-");
        var directory = _root.CreateSubdirectory(new('x', Length)).FullName;
        _path = Trailing ? directory + Path.DirectorySeparatorChar : directory;
    }

    /// <summary>Resolves the directory on the acceptance path.</summary>
    /// <returns>The path reported to the caller.</returns>
    [Benchmark]
    public string Resolve() => UnixFileSystemPath.ResolveDirectoryLink(_path);

    /// <summary>Removes the fixture.</summary>
    [GlobalCleanup]
    public void Cleanup() => _root.Delete(recursive: true);
}
