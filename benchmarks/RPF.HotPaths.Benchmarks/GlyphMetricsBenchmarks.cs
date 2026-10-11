// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.HotPaths.Benchmarks;

/// <summary>Measures per-glyph reads of the metric dictionaries of a glyph typeface.</summary>
public class GlyphMetricsBenchmarks
{
    /// <summary>The number of glyphs read per operation.</summary>
    private const int Glyphs = 100;

    /// <summary>The font size of the glyphs element.</summary>
    private const double EmSize = 12;

    /// <summary>The font file read by the workloads.</summary>
    private static readonly Uri FontFile = new("file:///usr/share/fonts/truetype/dejavu/DejaVuSans.ttf");

    /// <summary>The typeface whose metrics are read.</summary>
    private GlyphTypeface _typeface = null!;

    /// <summary>The glyphs element converted to a glyph run.</summary>
    private Glyphs _glyphs = null!;

    /// <summary>A value indicating whether the next conversion uses the larger font size.</summary>
    private bool _larger;

    /// <summary>Opens the font outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _typeface = new(FontFile);
        _glyphs = new() { FontUri = FontFile, FontRenderingEmSize = EmSize, UnicodeString = new('a', Glyphs) };
        _ = _glyphs.ToGlyphRun();
    }

    /// <summary>Reads one advance width per glyph through the dictionary property, as the glyphs parser does.</summary>
    /// <returns>The sum of the advance widths.</returns>
    [Benchmark]
    public double ReadAdvanceWidths()
    {
        var sum = 0D;
        for (ushort glyph = 0; glyph < Glyphs; glyph++)
        {
            sum += _typeface.AdvanceWidths[glyph];
        }

        return sum;
    }

    /// <summary>Changes the font size of a glyphs element of one hundred characters and converts it to a glyph run again.</summary>
    /// <returns>The number of glyphs of the run.</returns>
    [Benchmark]
    public double ToGlyphRun()
    {
        _larger = !_larger;
        _glyphs.FontRenderingEmSize = _larger ? EmSize + 1 : EmSize;
        return _glyphs.ToGlyphRun()?.GlyphIndices.Count ?? 0;
    }
}
