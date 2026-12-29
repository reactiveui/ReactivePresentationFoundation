// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;
using RPF.FontOracle;

namespace RPF.FontInstance.Benchmarks;

/// <summary>Measures mixed line and cubic glyph outlines at two run lengths.</summary>
public class RunContourBenchmarks
{
    /// <summary>Rendered size of a glyph.</summary>
    private const double Size = 12.5;

    /// <summary>Path of the controlled TrueType font.</summary>
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.ttf");

    /// <summary>The prepared input.</summary>
    private GlyphRun _run = null!;

    /// <summary>Gets or sets the number of glyphs.</summary>
    [Params(2, 32)]
    public int Count { get; set; }

    /// <summary>Gets or sets a value indicating whether to rotate the oblique outlines.</summary>
    [Params(false, true)]
    public bool Sideways { get; set; }

    /// <summary>Builds the font and run outside the measurement.</summary>
    [GlobalSetup]
    public void Setup()
    {
        File.WriteAllBytes(_path, ControlledTrueTypeFont.Create());
        var face = new GlyphTypeface(new(_path), StyleSimulations.ItalicSimulation);
        var indices = new ushort[Count];
        var advances = new double[Count];
        for (var i = 0; i < Count; i++)
        {
            indices[i] = (ushort)(1 + (i & 1));
            advances[i] = face.AdvanceWidths[indices[i]] * Size;
        }

        _run = new(face, 0, Sideways, Size, 1, indices, default, advances, null!, null!, null!, null!, null!, null!);
    }

    /// <summary>Builds a fresh normalized run.</summary>
    /// <returns>The public geometry.</returns>
    [Benchmark]
    public Geometry Build() => _run.BuildGeometry();

    /// <summary>Builds the run and computes bounds including transformed curve extrema.</summary>
    /// <returns>The measured rectangle.</returns>
    [Benchmark]
    public Rect BuildAndMeasure() => _run.BuildGeometry().Bounds;

    /// <summary>Removes the temporary fixture.</summary>
    [GlobalCleanup]
    public void Cleanup() => File.Delete(_path);
}
