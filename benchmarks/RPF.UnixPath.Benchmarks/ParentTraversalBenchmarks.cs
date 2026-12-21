// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Text;
using BenchmarkDotNet.Attributes;
using Microsoft.Win32;

namespace RPF.UnixPath.Benchmarks;

/// <summary>Measures real filesystem parent traversal without chooser setup in the operation.</summary>
public class ParentTraversalBenchmarks
{
    /// <summary>The owned fixture directory.</summary>
    private DirectoryInfo _root = null!;

    /// <summary>The unnormalized measured path.</summary>
    private string _path = string.Empty;

    /// <summary>Gets or sets the type of operand before parent traversal.</summary>
    [Params("directory", "file", "missing")]
    public string Operand { get; set; } = string.Empty;

    /// <summary>Gets or sets the number of parent traversals.</summary>
    [Params(1, 8)]
    public int Depth { get; set; }

    /// <summary>Creates existing operands and raw path text outside measurement.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _root = Directory.CreateTempSubdirectory("rpf-unix-path-benchmark-");
        _ = Directory.CreateDirectory(Path.Combine(_root.FullName, "directory"));
        File.WriteAllText(Path.Combine(_root.FullName, "file"), string.Empty);
        var path = new StringBuilder(_root.FullName);
        for (var index = 0; index < Depth; index++)
        {
            _ = path.Append('/').Append(Operand).Append("/..");
        }

        _path = path.Append("/result").ToString();
    }

    /// <summary>Runs the production entry resolver including native lookups.</summary>
    /// <returns>The selected spelling or null for invalid traversal.</returns>
    [Benchmark]
    public string? Resolve() => UnixFileSystemPath.ResolveEntry(_path, null);

    /// <summary>Deletes the owned fixture.</summary>
    [GlobalCleanup]
    public void Cleanup() => _root.Delete(recursive: true);
}
