// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>
/// Reads the outlines of the glyphs of a run of a font file that was loaded before: the outline of each glyph through
/// <see cref="GlyphTypeface.GetGlyphOutline"/>, the geometry of the whole run and the drawing of the run into a drawing group,
/// which records the geometry of the run. The same glyphs are read on every operation, as when a page is drawn again.
/// </summary>
public class GlyphRunOutlineBenchmarks
{
    /// <summary>The text that the glyphs are taken from, repeated to the number of glyphs.</summary>
    private const string Text = "The quick brown fox jumps over the lazy dog, 0123456789. ";

    /// <summary>The rendering em size of the run, in device independent pixels.</summary>
    private const double EmSize = 12;

    /// <summary>The paths of the font files, the first one that exists is used.</summary>
    private static readonly string[] FontPaths =
    [
        "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/TTF/DejaVuSans.ttf",
        "/Library/Fonts/Arial.ttf",
        @"C:\Windows\Fonts\arial.ttf",
    ];

    /// <summary>The typeface of the run.</summary>
    private GlyphTypeface? _typeface;

    /// <summary>The glyph indices of the run.</summary>
    private ushort[] _indices = [];

    /// <summary>The run.</summary>
    private GlyphRun? _run;

    /// <summary>The drawing that the run is drawn into.</summary>
    private DrawingGroup? _drawing;

    /// <summary>Gets or sets the number of glyphs of the run.</summary>
    [Params(16, 64)]
    public int Glyphs { get; set; }

    /// <summary>Gets or sets whether the run uses sideways oblique outlines.</summary>
    [Params(false, true)]
    public bool SidewaysItalic { get; set; }

    /// <summary>Loads the font, maps the text to glyphs and creates the run.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _typeface = new(FindFont(), SidewaysItalic ? StyleSimulations.ItalicSimulation : StyleSimulations.None);
        var map = _typeface.CharacterToGlyphMap;
        _indices = new ushort[Glyphs];
        var advances = new double[Glyphs];
        for (var index = 0; index < Glyphs; index++)
        {
            _indices[index] = map.TryGetValue(Text[index % Text.Length], out var glyph) ? glyph : (ushort)0;
            advances[index] = _typeface.AdvanceWidths[_indices[index]] * EmSize;
        }

        _run = new(_typeface, 0, SidewaysItalic, EmSize, 1F, _indices, new Point(0, EmSize), advances, null, null, null, null, null, null);
        _drawing = new();
    }

    /// <summary>Reads the outline of every glyph of the run.</summary>
    /// <returns>The number of outlines that are not empty.</returns>
    [Benchmark]
    public int GlyphOutlines()
    {
        var shapes = 0;
        for (var index = 0; index < _indices.Length; index++)
        {
            shapes += _typeface!.GetGlyphOutline(_indices[index], EmSize, EmSize).IsEmpty() ? 0 : 1;
        }

        return shapes;
    }

    /// <summary>Builds the geometry of the whole run.</summary>
    /// <returns>Whether the geometry is empty, one when it is not.</returns>
    [Benchmark]
    public int RunGeometry() => _run!.BuildGeometry().IsEmpty() ? 0 : 1;

    /// <summary>Draws the run into a drawing group.</summary>
    /// <returns>The number of children of the drawing group.</returns>
    [Benchmark]
    public int DrawRun()
    {
        using (var context = _drawing!.Open())
        {
            context.DrawGlyphRun(Brushes.Black, _run!);
        }

        return _drawing.Children.Count;
    }

    /// <summary>Finds the font file.</summary>
    /// <returns>The URI of the font file.</returns>
    private static Uri FindFont()
    {
        for (var index = 0; index < FontPaths.Length; index++)
        {
            if (File.Exists(FontPaths[index]))
            {
                return new(FontPaths[index]);
            }
        }

        throw new FileNotFoundException("No font file was found.");
    }
}
