// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.FontInstance.Benchmarks;

/// <summary>Measures the first installed catalog build and subsequent public reads.</summary>
public class InstalledFontBenchmarks
{
    /// <summary>The same factory used by the lazy system collection.</summary>
    private Func<object> _create = null!;

    /// <summary>Binds the factory once and warms the shared public collection.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var catalog = typeof(Fonts).Assembly.GetType("System.Windows.Media.SystemFontCatalog", throwOnError: true)!;
        _create = catalog.GetMethod("CreateSystem", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<Func<object>>();
        _ = ReadInstalledFaces();
    }

    /// <summary>Constructs a fresh catalog on the current machine.</summary>
    /// <returns>The catalog before public collections are materialized.</returns>
    [Benchmark]
    public object BuildInstalledCatalog() => _create();

    /// <summary>Reads every public installed face in order.</summary>
    /// <returns>A checksum of family and face data.</returns>
    [Benchmark]
    public int ReadInstalledFaces()
    {
        var result = Fonts.SystemFontFamilies.Count;
        foreach (var face in Fonts.SystemTypefaces)
        {
            result += face.Weight.ToOpenTypeWeight();
        }

        return result;
    }
}
