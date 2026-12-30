// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.FontOracle;
using RPF.Presentation;

namespace RPF.Media.Tests;

/// <summary>Checks that the glyph tables of a face are parsed once and that outlines that were read or drawn before are not decoded again.</summary>
public sealed class GlyphOutlineCacheTests
{
    /// <summary>The glyph whose outline the tests read: a simple glyph with a curve.</summary>
    private const ushort CurveGlyph = 2;

    /// <summary>The rendering size of the outlines.</summary>
    private const double EmSize = 12;

    /// <summary>Another rendering size, whose outlines are kept apart.</summary>
    private const double OtherEmSize = 24;

    /// <summary>The number of warm-up reads before a measurement.</summary>
    private const int WarmUps = 3;

    /// <summary>The number of reads that a measurement averages.</summary>
    private const int Reads = 20;

    /// <summary>
    /// The bytes that a repeated outline read may allocate beyond the copy of the kept outline into the fresh path geometry of the public contract.
    /// Parsing the font tables again costs far more: the expanded character map of the fixture alone is 128 KiB.
    /// </summary>
    private const int RepeatedOutlineSlack = 1024;

    /// <summary>The bytes that drawing a run again may allocate: the recorded command, without outlining the run again.</summary>
    private const int RepeatedDrawBound = 1024;

    /// <summary>The number of generations of the outline cache.</summary>
    private const int Generations = 2;

    /// <summary>The hours before now at which the font files were written, so that they count as settled and are shared.</summary>
    private const int SettledHours = 1;

    /// <summary>The largest coordinate difference between equal figures whose bounds are measured by different geometry kinds.</summary>
    private const double Precision = 1e-6;

    /// <summary>Two typefaces of one face share the parsed font, its glyph tables and the outline of a glyph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypefacesOfOneFaceShareTheParsedFace()
    {
        var uri = WriteSettledFont();
        var first = new GlyphTypeface(uri);
        var second = new GlyphTypeface(uri);

        await Assert.That(second.FontData).IsSameReferenceAs(first.FontData);
        await Assert.That(second.FontData.GlyphTables).IsSameReferenceAs(first.FontData.GlyphTables);
        var outline = first.FontData.ReadGlyphGeometry(CurveGlyph, (float)EmSize);
        await Assert.That(second.FontData.ReadGlyphGeometry(CurveGlyph, (float)EmSize)).IsSameReferenceAs(outline);
        await Assert.That(outline.IsFrozen).IsTrue();
        await Assert.That(first.FontData.ReadGlyphGeometry(CurveGlyph, (float)EmSize, italicSimulation: true)).IsNotSameReferenceAs(outline);
        await Assert.That(first.FontData.ReadGlyphGeometry(CurveGlyph, (float)OtherEmSize)).IsNotSameReferenceAs(outline);
    }

    /// <summary>Reading the outline of a glyph again returns an equal fresh geometry and allocates only the copy of the kept outline, not the parsing of the font tables.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadingAnOutlineAgainDoesNotParseTheFont()
    {
        var typeface = new GlyphTypeface(WriteSettledFont());
        var first = typeface.GetGlyphOutline(CurveGlyph, EmSize, EmSize);
        for (var index = 0; index < WarmUps; index++)
        {
            _ = typeface.GetGlyphOutline(CurveGlyph, EmSize, EmSize);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Reads; index++)
        {
            _ = typeface.GetGlyphOutline(CurveGlyph, EmSize, EmSize);
        }

        var perRead = (GC.GetAllocatedBytesForCurrentThread() - before) / Reads;
        var kept = typeface.FontData.ReadGlyphGeometry(CurveGlyph, (float)EmSize);
        _ = PathGeometry.CreateFromGeometry(kept);
        before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Reads; index++)
        {
            _ = PathGeometry.CreateFromGeometry(kept);
        }

        var perCopy = (GC.GetAllocatedBytesForCurrentThread() - before) / Reads;
        var again = typeface.GetGlyphOutline(CurveGlyph, EmSize, EmSize);

        await Assert.That(perRead).IsLessThan(perCopy + RepeatedOutlineSlack);
        await Assert.That(again).IsNotSameReferenceAs(first);
        await Assert.That(again.IsFrozen).IsFalse();
        await Assert.That(again.Bounds).IsEqualTo(first.Bounds);
        await Assert.That(again.GetArea()).IsEqualTo(first.GetArea());
    }

    /// <summary>A run drawn again records its earlier outlines, frozen, with adjacent segments packed by kind, without outlining again; its first drawing keeps nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingARunAgainSharesItsOutlines()
    {
        var typeface = new GlyphTypeface(WriteSettledFont());
        var run = new GlyphRun(typeface, 0, false, EmSize, 1, [CurveGlyph, 1, CurveGlyph], new(0, EmSize), [EmSize, EmSize, EmSize], null!, null!, null!, null!, null!, null!);
        var built = run.BuildGeometry();

        var first = Draw(run);
        var second = Draw(run);
        var third = Draw(run);
        using var recorder = new DrawingRecorder();
        recorder.DrawGlyphRun(Brushes.Black, run);
        var before = GC.GetAllocatedBytesForCurrentThread();
        recorder.DrawGlyphRun(Brushes.Black, run);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(first.IsFrozen).IsFalse();
        await Assert.That(second.IsFrozen).IsTrue();
        await Assert.That(third).IsSameReferenceAs(second);
        await Assert.That(Distance(second.Bounds, first.Bounds)).IsLessThan(Precision);
        await Assert.That(Distance(second.Bounds, built.Bounds)).IsLessThan(Precision);
        await Assert.That(Math.Abs(second.GetArea() - built.GetArea())).IsLessThan(Precision);
        await Assert.That(HasPackedCurvesAndLines(second)).IsTrue();
        await Assert.That(allocated).IsLessThan(RepeatedDrawBound);
        await Assert.That(run.BuildGeometry()).IsNotSameReferenceAs(second);
        await Assert.That(run.BuildGeometry().IsFrozen).IsFalse();
    }

    /// <summary>The outline cache of a face holds at most two generations, keeps the outlines in use and moves an outline that is used again to the current generation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheOutlineCacheIsBounded()
    {
        var cache = new OpenTypeGlyphGeometryCache();
        var kept = Frozen();
        _ = cache.Add(0, (float)EmSize, false, kept);
        const int total = OpenTypeGlyphGeometryCache.GenerationCapacity * (Generations + 1);
        var used = 0;
        for (var glyph = 1; glyph < total; glyph++)
        {
            _ = cache.Add(glyph, (float)EmSize, false, Frozen());
            if (glyph % (OpenTypeGlyphGeometryCache.GenerationCapacity / Generations) == 0)
            {
                used += cache.TryGet(0, (float)EmSize, false, out var found) && ReferenceEquals(found, kept) ? 1 : 0;
            }
        }

        await Assert.That(cache.Count).IsLessThanOrEqualTo(OpenTypeGlyphGeometryCache.GenerationCapacity * Generations);
        await Assert.That(used).IsEqualTo((total - 1) / (OpenTypeGlyphGeometryCache.GenerationCapacity / Generations));
        await Assert.That(cache.TryGet(0, (float)EmSize, false, out var last)).IsTrue();
        await Assert.That(last).IsSameReferenceAs(kept);
        await Assert.That(cache.TryGet(1, (float)EmSize, false, out _)).IsFalse();
        await Assert.That(cache.TryGet(total - 1, (float)EmSize, false, out _)).IsTrue();
        await Assert.That(cache.TryGet(total - 1, (float)EmSize, true, out _)).IsFalse();

        var other = Frozen();
        await Assert.That(cache.Add(total - 1, (float)EmSize, false, other)).IsNotSameReferenceAs(other);
    }

    /// <summary>Measures the largest difference between the edges of two rectangles.</summary>
    /// <param name="left">The first rectangle.</param>
    /// <param name="right">The second rectangle.</param>
    /// <returns>The largest difference of position or size.</returns>
    private static double Distance(Rect left, Rect right) =>
        Math.Max(Math.Max(Math.Abs(left.X - right.X), Math.Abs(left.Y - right.Y)), Math.Max(Math.Abs(left.Width - right.Width), Math.Abs(left.Height - right.Height)));

    /// <summary>Checks that the two curves retain their upper split and the triangle uses a single polyline.</summary>
    /// <param name="geometry">The shared geometry.</param>
    /// <returns>Whether the three figures have the expected segment types.</returns>
    private static bool HasPackedCurvesAndLines(Geometry geometry)
    {
        if (geometry is not StreamGeometry stream)
        {
            return false;
        }

        var figures = stream.GetPathGeometry().Figures;
        return figures is
        [
            { Segments: [BezierSegment, LineSegment, BezierSegment] },
            { Segments: [PolyLineSegment] },
            { Segments: [BezierSegment, LineSegment, BezierSegment] },
        ];
    }

    /// <summary>Records the drawing of a run.</summary>
    /// <param name="run">The run.</param>
    /// <returns>The recorded outlines.</returns>
    private static Geometry Draw(GlyphRun run)
    {
        using var recorder = new DrawingRecorder();
        recorder.DrawGlyphRun(Brushes.Black, run);
        return ((GeometryDrawCommand)recorder.Commands[0]).Geometry;
    }

    /// <summary>Creates an empty frozen outline.</summary>
    /// <returns>The outline.</returns>
    private static StreamGeometry Frozen()
    {
        var geometry = new StreamGeometry();
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Writes a new font file whose write time lies in the past, so that the typefaces of the file share its parsed data.</summary>
    /// <returns>The file URI.</returns>
    private static Uri WriteSettledFont()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        File.SetLastWriteTimeUtc(fixture.Uri.LocalPath, TimeProvider.System.GetUtcNow().UtcDateTime.AddHours(-SettledHours));
        return fixture.Uri;
    }
}
