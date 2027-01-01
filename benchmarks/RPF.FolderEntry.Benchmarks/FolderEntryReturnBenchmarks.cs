// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using BenchmarkDotNet.Attributes;
using RPF.Presentation.Tests;

namespace RPF.FolderEntry.Benchmarks;

/// <summary>Measures public GTK folder selection after a real entry Return.</summary>
public class FolderEntryReturnBenchmarks
{
    /// <summary>The owned parent directory.</summary>
    private DirectoryInfo _root = null!;

    /// <summary>The existing child typed into the chooser.</summary>
    private string _child = null!;

    /// <summary>Whether the measured implementation must navigate before selection.</summary>
    private bool _expectNavigation;

    /// <summary>Gets or sets the child name length.</summary>
    [Params(5, 64, 200)]
    public int NameLength { get; set; }

    /// <summary>Gets or sets whether GTK must force hidden entries visible.</summary>
    [Params(false, true)]
    public bool ShowHiddenItems { get; set; }

    /// <summary>Creates stable fixture paths outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _root = Directory.CreateTempSubdirectory("rpf-folder-return-benchmark-");
        string name = new('x', NameLength);
        _child = Directory.CreateDirectory(Path.Combine(_root.FullName, name)).FullName;
        _expectNavigation = Environment.GetEnvironmentVariable("RPF_BENCH_EXPECT_NAVIGATION") == "1";
    }

    /// <summary>Deletes only the directory created by this benchmark fixture.</summary>
    [GlobalCleanup]
    public void Cleanup() => _root.Delete(recursive: true);

    /// <summary>Opens the public chooser, enters a child, sends Return and finishes selection.</summary>
    /// <returns>The observed selected path.</returns>
    [Benchmark]
    public string ReturnOnChild()
    {
        var observed = FileDialogNativeTests.ObserveEntryReturn(_root.FullName, _child, validateNames: false, absolute: false, showHiddenItems: ShowHiddenItems);
        if (!observed.Sent || observed.Navigated != _expectNavigation || observed.Result != true || observed.Events != 1 ||
            !string.Equals(observed.Actual, _child, StringComparison.Ordinal) || (_expectNavigation && observed.EventsAtNavigation != 0))
        {
            throw new InvalidOperationException("The native Return workload did not produce the expected selection and navigation observations.");
        }

        return observed.Actual;
    }
}
