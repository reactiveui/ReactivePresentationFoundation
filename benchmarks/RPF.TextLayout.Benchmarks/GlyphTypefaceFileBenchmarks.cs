// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Creates typefaces from a font file that was loaded before, as each <c>Glyphs</c> element of a fixed page does.</summary>
[MemoryDiagnoser]
public class GlyphTypefaceFileBenchmarks
{
    /// <summary>The text of the glyph run.</summary>
    private const string RunText = "Line 1 of page 1";

    /// <summary>The size of the glyph run, in device independent pixels.</summary>
    private const double RunEmSize = 12;

    /// <summary>The paths of the font files, the first one that exists is used.</summary>
    private static readonly string[] FontPaths =
    [
        "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/TTF/DejaVuSans.ttf",
        "/Library/Fonts/Arial.ttf",
        @"C:\Windows\Fonts\arial.ttf",
    ];

    /// <summary>The URI of the font file.</summary>
    private Uri _font = new("file:///");

    /// <summary>Finds the font file and loads it once.</summary>
    [GlobalSetup]
    public void Setup()
    {
        for (var index = 0; index < FontPaths.Length; index++)
        {
            if (File.Exists(FontPaths[index]))
            {
                _font = new(FontPaths[index]);
                _ = new GlyphTypeface(_font).GlyphCount;
                return;
            }
        }

        throw new FileNotFoundException("No font file was found.");
    }

    /// <summary>Creates a typeface from the font file and reads its glyph count, which needs the parsed font.</summary>
    /// <returns>The number of glyphs.</returns>
    [Benchmark]
    public int CreateTypeface() => new GlyphTypeface(_font).GlyphCount;

    /// <summary>Creates the glyph run of a <c>Glyphs</c> element that names the font file, as every glyph run of a fixed page does.</summary>
    /// <returns>The number of glyphs.</returns>
    [Benchmark]
    public int GlyphsToGlyphRun()
    {
        var glyphs = new Glyphs { FontUri = _font, UnicodeString = RunText, FontRenderingEmSize = RunEmSize };
        return glyphs.ToGlyphRun().GlyphIndices.Count;
    }
}
