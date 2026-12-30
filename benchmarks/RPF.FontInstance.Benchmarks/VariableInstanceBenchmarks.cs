// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using BenchmarkDotNet.Attributes;
using RPF.Media.Tests;

namespace RPF.FontInstance.Benchmarks;

/// <summary>
/// Opens a named instance of a TrueType and of a CFF2 variable font, reads the horizontal metrics of every glyph with and without italic simulation and
/// computes subsets of the instances. The static font of the same TrueType glyphs, which is no variation instance, gives the cost without one. The font
/// files are dated in the future, so the font data cache never keeps them and every construction builds the static font of the instance afresh.
/// </summary>
public class VariableInstanceBenchmarks
{
    /// <summary>The URI of a font that the setup has not written yet.</summary>
    private static readonly Uri Unwritten = new("file:///");

    /// <summary>The files written by the setup.</summary>
    private readonly List<string> _files = [];

    /// <summary>The URI of the TrueType instance.</summary>
    private Uri _trueTypeUri = Unwritten;

    /// <summary>The family location without an explicit instance selector.</summary>
    private Uri _familyUri = Unwritten;

    /// <summary>The URI of the static TrueType font.</summary>
    private Uri _staticUri = Unwritten;

    /// <summary>The URI of a static face with a high-bit fragment.</summary>
    private Uri _invalidUri = Unwritten;

    /// <summary>A face with metrics but no TrueType outline source.</summary>
    private GlyphTypeface? _noOutlines;

    /// <summary>Cycles through sizes beyond the two outline cache generations.</summary>
    private int _size;

    /// <summary>The URI of the CFF2 instance.</summary>
    private Uri _cff2Uri = Unwritten;

    /// <summary>The TrueType instance.</summary>
    private GlyphTypeface? _trueType;

    /// <summary>The static TrueType font.</summary>
    private GlyphTypeface? _static;

    /// <summary>The TrueType instance with italic simulation.</summary>
    private GlyphTypeface? _italicTrueType;

    /// <summary>The CFF2 instance.</summary>
    private GlyphTypeface? _cff2;

    /// <summary>The CFF2 instance with italic simulation.</summary>
    private GlyphTypeface? _italicCff2;

    /// <summary>Every glyph of the TrueType instance.</summary>
    private ushort[] _trueTypeGlyphs = [];

    /// <summary>Every glyph of the CFF2 instance.</summary>
    private ushort[] _cff2Glyphs = [];

    /// <summary>Gets or sets the number of simple glyphs of the TrueType font, which is also its number of composite glyphs and the number of CFF2 glyphs.</summary>
    [Params(16, 512)]
    public int Pairs { get; set; }

    /// <summary>Writes the fonts and opens their instances.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _trueTypeUri = Write(InstanceFonts.CreateTrueType(Pairs));
        _familyUri = new(_trueTypeUri.LocalPath);
        _cff2Uri = Write(InstanceFonts.CreateCff2(Pairs, Convert.FromHexString("8B8B158C8C058D8C0CFF8C8B05")));
        var font = InstanceFonts.CreateStaticTrueType(Pairs);
        _staticUri = Write(font, instance: false);
        _invalidUri = new($"{_staticUri.AbsoluteUri}#{InstanceFonts.SemiFaceIndex}");
        var tables = SyntheticSfnt.ReadTables(font);
        _ = tables.RemoveAll(static item => item.Tag is SyntheticVariations.GlyfTag or SyntheticVariations.LocaTag);
        _noOutlines = new(Write(SyntheticSfnt.Build(SyntheticSfnt.TrueTypeVersion, tables), instance: false));
        _trueType = new(_trueTypeUri);
        _italicTrueType = new(_trueTypeUri, StyleSimulations.ItalicSimulation);
        _static = new(_staticUri);
        _cff2 = new(_cff2Uri);
        _italicCff2 = new(_cff2Uri, StyleSimulations.ItalicSimulation);
        _trueTypeGlyphs = CreateGlyphs(_trueType.GlyphCount);
        _cff2Glyphs = CreateGlyphs(_cff2.GlyphCount);
    }

    /// <summary>Deletes the font files.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        foreach (var file in _files)
        {
            File.Delete(file);
        }

        _files.Clear();
    }

    /// <summary>Opens a static face using an unavailable instance index.</summary>
    /// <returns>The exception type for the rejected index.</returns>
    [Benchmark]
    public Type RejectStaticInstance()
    {
        try
        {
            return new GlyphTypeface(_invalidUri).GetType();
        }
        catch (Exception error) when (error is FileFormatException or ArgumentOutOfRangeException)
        {
            return error.GetType();
        }
    }

    /// <summary>Requests an outline from a face with no outline tables.</summary>
    /// <returns>Whether the face returns an empty outline.</returns>
    [Benchmark]
    public bool ReadAbsentOutline()
    {
        const int size = 16;
        try
        {
            return _noOutlines!.GetGlyphOutline(1, size, 0).IsEmpty();
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    /// <summary>Decodes a CFF2 contour across a reserved escaped instruction at a fresh size.</summary>
    /// <returns>The bounds of the resumed contour.</returns>
    [Benchmark]
    public double ReadCff2Control()
    {
        const int sizes = 2048;
        const int minimum = 12;
        const double steps = 64;
        _size = (_size + 1) % sizes;
        return _cff2!.GetGlyphOutline(0, minimum + (_size / steps), 0).Bounds.Width;
    }

    /// <summary>Resolves the family instance and reads an attached composite and its horizontal metrics.</summary>
    /// <returns>A checksum of the bounds and metrics.</returns>
    [Benchmark]
    public double ReadFamilyComposite()
    {
        const int weight = 650;
        const int size = 1000;
        var selected = SyntheticVariations.SelectFace(_familyUri, weight);
        if (!selected.TryGetGlyphTypeface(out var face))
        {
            throw new InvalidOperationException("Missing benchmark typeface.");
        }

        var glyph = (ushort)(Pairs + 1);
        return face.GetGlyphOutline(glyph, size, 0).Bounds.Width + face.RightSideBearings[glyph] + face.AdvanceWidths[glyph];
    }

    /// <summary>Opens the TrueType instance, which builds its static font, its exact values and its varied control values.</summary>
    /// <returns>The number of glyphs.</returns>
    [Benchmark]
    public int CreateTrueTypeInstance() => new GlyphTypeface(_trueTypeUri).GlyphCount;

    /// <summary>Opens the CFF2 instance.</summary>
    /// <returns>The number of glyphs.</returns>
    [Benchmark]
    public int CreateCff2Instance() => new GlyphTypeface(_cff2Uri).GlyphCount;

    /// <summary>Reads the advance and both side bearings of every glyph of the TrueType instance.</summary>
    /// <returns>The sum of the metrics.</returns>
    [Benchmark]
    public double TrueTypeMetrics() => SumMetrics(_trueType!);

    /// <summary>Reads the advance and both side bearings of every glyph of the TrueType instance with italic simulation.</summary>
    /// <returns>The sum of the metrics.</returns>
    [Benchmark]
    public double ItalicTrueTypeMetrics() => SumMetrics(_italicTrueType!);

    /// <summary>Reads the advance and both side bearings of every glyph of the static TrueType font.</summary>
    /// <returns>The sum of the metrics.</returns>
    [Benchmark]
    public double StaticTrueTypeMetrics() => SumMetrics(_static!);

    /// <summary>Reads the advance and both side bearings of every glyph of the CFF2 instance.</summary>
    /// <returns>The sum of the metrics.</returns>
    [Benchmark]
    public double Cff2Metrics() => SumMetrics(_cff2!);

    /// <summary>Reads the advance and both side bearings of every glyph of the CFF2 instance with italic simulation.</summary>
    /// <returns>The sum of the metrics.</returns>
    [Benchmark]
    public double ItalicCff2Metrics() => SumMetrics(_italicCff2!);

    /// <summary>Computes the subset of the TrueType instance that keeps every glyph.</summary>
    /// <returns>The size of the subset.</returns>
    [Benchmark]
    public int TrueTypeSubset() => _trueType!.ComputeSubset(_trueTypeGlyphs).Length;

    /// <summary>Computes the subset of the static TrueType font that keeps every glyph.</summary>
    /// <returns>The size of the subset.</returns>
    [Benchmark]
    public int StaticTrueTypeSubset() => _static!.ComputeSubset(_trueTypeGlyphs).Length;

    /// <summary>Computes the subset of the CFF2 instance that keeps every glyph.</summary>
    /// <returns>The size of the subset.</returns>
    [Benchmark]
    public int Cff2Subset() => _cff2!.ComputeSubset(_cff2Glyphs).Length;

    /// <summary>Sums the advance and side bearings of every glyph.</summary>
    /// <param name="typeface">The typeface.</param>
    /// <returns>The sum.</returns>
    private static double SumMetrics(GlyphTypeface typeface)
    {
        var advances = typeface.AdvanceWidths;
        var left = typeface.LeftSideBearings;
        var right = typeface.RightSideBearings;
        var sum = 0.0;
        for (var glyph = 0; glyph < typeface.GlyphCount; glyph++)
        {
            sum += advances[(ushort)glyph] + left[(ushort)glyph] + right[(ushort)glyph];
        }

        return sum;
    }

    /// <summary>Lists every glyph index.</summary>
    /// <param name="count">The number of glyphs.</param>
    /// <returns>The indices.</returns>
    private static ushort[] CreateGlyphs(int count)
    {
        var glyphs = new ushort[count];
        for (var glyph = 0; glyph < count; glyph++)
        {
            glyphs[glyph] = (ushort)glyph;
        }

        return glyphs;
    }

    /// <summary>Writes a font to a file dated a year ahead and returns its URI, or that of its instance halfway to the heaviest weight.</summary>
    /// <param name="font">The font bytes.</param>
    /// <param name="instance">Whether the URI names the instance halfway to the heaviest weight rather than the font itself.</param>
    /// <returns>The URI.</returns>
    private Uri Write(byte[] font, bool instance = true)
    {
        var path = Path.Combine(Path.GetTempPath(), $"rpf-instance-{Guid.NewGuid():N}.ttf");
        File.WriteAllBytes(path, font);
        File.SetLastWriteTimeUtc(path, TimeProvider.System.GetUtcNow().UtcDateTime.AddYears(1));
        _files.Add(path);
        var uri = new Uri(path);
        return instance ? new($"{uri.AbsoluteUri}#{InstanceFonts.SemiFaceIndex}") : uri;
    }
}
