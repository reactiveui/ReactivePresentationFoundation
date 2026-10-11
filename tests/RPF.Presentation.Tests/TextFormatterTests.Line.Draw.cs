// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks the drawing of lines that hold text.</summary>
public sealed partial class TextFormatterTests
{
    /// <summary>Drawing a line produces one glyph run for each segment, on the baseline at the offset of the segment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingProducesGlyphRunsOnTheBaseline()
    {
        var source = new ScriptSource().Add("AB", new LineRun()).Add("A", new LineRun { Size = ModifiedEm, Foreground = Brushes.Blue }).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        var glyphs = RecordGeometries(line);
        await Assert.That(glyphs.Count).IsEqualTo(PairLength);
        var baselineY = OriginY + line.Baseline;
        var first = glyphs[0].Geometry.Bounds;
        var second = glyphs[1].Geometry.Bounds;
        await Assert.That(first.Left).IsGreaterThanOrEqualTo(OriginX);
        await Assert.That(first.Right).IsLessThanOrEqualTo(OriginX + LineAdvance("AB"));
        await Assert.That(second.Left).IsGreaterThanOrEqualTo(OriginX + LineAdvance("AB"));
        await Assert.That(second.Right).IsLessThanOrEqualTo(OriginX + LineAdvance("AB") + LineAdvance("A", ModifiedEm));
        await Assert.That(first.Bottom).IsLessThanOrEqualTo(baselineY + GeometryTolerance);
        await Assert.That(first.Top).IsLessThan(baselineY);
        await Assert.That(ReferenceEquals(glyphs[1].Brush, Brushes.Blue)).IsTrue();
        await Assert.That(ReferenceEquals(glyphs[0].Brush, Brushes.Black)).IsTrue();
        var runs = new List<IndexedGlyphRun>(line.GetIndexedGlyphRuns());
        await Assert.That(runs[0].GlyphRun.AdvanceWidths[0]).IsEqualTo(LineAdvance("A")).Within(LineTolerance);
    }

    /// <summary>A background brush is drawn behind the run and an underline is drawn below the baseline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingProducesBackgroundsAndDecorations()
    {
        var run = new LineRun { Background = Brushes.Yellow, Decorations = TextDecorations.Underline };
        var source = new ScriptSource().Add("AB", run).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        var geometries = new List<GeometryDrawing>();
        Collect(DrawLine(line), geometries);
        var rectangle = geometries.Find(static drawing => ReferenceEquals(drawing.Brush, Brushes.Yellow));
        await Assert.That(rectangle).IsNotNull();
        await Assert.That(rectangle!.Geometry!.Bounds.X).IsEqualTo(OriginX).Within(LineTolerance);
        await Assert.That(rectangle.Geometry!.Bounds.Width).IsEqualTo(LineAdvance("AB")).Within(LineTolerance);
        var lines = geometries.FindAll(static drawing => drawing.Pen is not null);
        await Assert.That(lines.Count).IsEqualTo(1);
        await Assert.That(lines[0].Geometry!.Bounds.Width).IsEqualTo(LineAdvance("AB")).Within(LineTolerance);
        await Assert.That(lines[0].Geometry!.Bounds.Y).IsGreaterThan(OriginY + line.Baseline - 1);
    }

    /// <summary>Inverting the horizontal axis mirrors the line around the paragraph width.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingAppliesAxisInversion()
    {
        var source = new ScriptSource().Add("AB", new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        var drawing = DrawLine(line, InvertAxes.Horizontal);
        var group = await Assert.That(drawing.Children[0]).IsTypeOf<DrawingGroup>();
        var transform = await Assert.That(group!.Transform).IsTypeOf<MatrixTransform>();
        await Assert.That(transform!.Matrix).IsEqualTo(new(-1, 0, 0, 1, WideParagraph, 0));
    }

    /// <summary>An embedded object is drawn once with its top left at the baseline minus its baseline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingDrawsEmbeddedObjects()
    {
        const double Width = 12;
        const double Height = 14;
        const double Baseline = 11;
        var box = new BoxObject(Width, Height, Baseline);
        var source = new ScriptSource().Add("A", new LineRun()).Add(box).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        var geometries = new List<GeometryDrawing>();
        Collect(DrawLine(line), geometries);
        var rectangle = geometries.Find(static drawing => ReferenceEquals(drawing.Brush, Brushes.Red));
        await Assert.That(box.DrawCalls).IsEqualTo(1);
        await Assert.That(rectangle!.Geometry!.Bounds.X).IsEqualTo(OriginX + LineAdvance("A")).Within(LineTolerance);
        await Assert.That(rectangle.Geometry!.Bounds.Y).IsEqualTo(OriginY + line.Baseline - Baseline).Within(LineTolerance);
    }

    /// <summary>The overhangs and extent of a line come from the ink of its glyphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExtentAndOverhangsComeFromGlyphInk()
    {
        var source = new ScriptSource().Add("AB", new LineRun()).End();
        using var line = FormatTextLine(source, 0, WideParagraph, new());
        await Assert.That(line.Extent).IsGreaterThan(0.0);
        await Assert.That(line.OverhangLeading).IsGreaterThanOrEqualTo(0.0);
        await Assert.That(line.OverhangLeading + line.OverhangTrailing).IsLessThan(line.Width);
    }
}
