// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.FontInstance.Benchmarks;

/// <summary>Measures explicit font directory enumeration including collection construction.</summary>
public class ExplicitFontCatalogBenchmarks
{
    /// <summary>The local folder containing controlled fonts.</summary>
    private Uri _directory = null!;

    /// <summary>Locates the caller supplied controlled font workload.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var path = Environment.GetEnvironmentVariable("RPF_FONT_BENCHMARK_DIRECTORY")
            ?? throw new InvalidOperationException("Set RPF_FONT_BENCHMARK_DIRECTORY to the controlled font folder.");
        _directory = new(Path.GetFullPath(path) + Path.DirectorySeparatorChar);
    }

    /// <summary>Enumerates families using the real public entry point.</summary>
    /// <returns>The number of physical families.</returns>
    [Benchmark]
    public int EnumerateFamilies() => Fonts.GetFontFamilies(_directory).Count;

    /// <summary>Enumerates physical and synthetic typefaces through the public entry point.</summary>
    /// <returns>The number of enumerated typefaces.</returns>
    [Benchmark]
    public int EnumerateTypefaces() => Fonts.GetTypefaces(_directory).Count;

    /// <summary>Reads the localized identities after constructing the physical family collection.</summary>
    /// <returns>The total number of localized family names.</returns>
    [Benchmark]
    public int EnumerateFamilyNames()
    {
        var count = 0;
        foreach (var family in Fonts.GetFontFamilies(_directory))
        {
            count += family.FamilyNames.Count;
        }

        return count;
    }
}
