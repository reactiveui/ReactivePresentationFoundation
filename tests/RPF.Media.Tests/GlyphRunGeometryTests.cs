// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks vector outline extraction and glyph positioning.</summary>
public sealed class GlyphRunGeometryTests
{
    /// <summary>Sideways oblique outlines shear design points around the native integral advance displacement.</summary>
    /// <param name="bearing">The independently controlled horizontal bearing.</param>
    /// <param name="left">The native left edge.</param>
    /// <param name="top">The native top edge.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(50, 116, -150)]
    [Arguments(120, 139.796875, -220)]
    public async Task SidewaysItalicUsesNativeDesignPointShear(int bearing, double left, double top)
    {
        const double advance = 600;
        const double width = 735.9375;
        const double height = 400;
        const double uprightTop = -600;
        var fixture = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create(bearing: bearing));
        var face = new GlyphTypeface(fixture.Uri, StyleSimulations.ItalicSimulation);
        var run = new GlyphRun(face, 0, true, ControlledTrueTypeFont.UnitsPerEm, 1, [1], default, [advance], null!, null!, null!, null!, null!, null!);
        var result = run.BuildGeometry();
        await Assert.That(result.Bounds).IsEqualTo(new(left, top, width, height));

        // Reading an upright outline must not reuse the sideways entry of the face cache.
        await Assert.That(face.GetGlyphOutline(1, ControlledTrueTypeFont.UnitsPerEm, 0).Bounds).IsEqualTo(new(bearing, uprightTop, height, advance));
        await Assert.That(run.BuildGeometry().Bounds).IsEqualTo(result.Bounds);
    }

    /// <summary>Uninitialized runs reject outline access before attempting font work.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RequiresInitialization()
    {
        var run = new GlyphRun(1);
        await Assert.That(run.BuildGeometry).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Blank glyphs return the shared empty geometry.</summary>
    /// <param name="sideways">Whether the glyphs use vertical font origins.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptyOutlinesReturnGeometryEmpty(bool sideways)
    {
        const ushort blankGlyph = 5;
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
        var run = new GlyphRun(face, 0, sideways, ControlledTrueTypeFont.UnitsPerEm, 1, [0, blankGlyph], default, [1, 1], null!, null!, null!, null!, null!, null!);
        await Assert.That(run.BuildGeometry()).IsSameReferenceAs(Geometry.Empty);
    }

    /// <summary>Sideways outlines rotate around the nominal font origins and preserve run spacing.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task PlacesSidewaysVectorOutlines()
    {
        const double advance = 900;
        const double secondAdvance = -200;
        const double baselineX = 100;
        const double baselineY = 200;
        const double offsetX = 20;
        const double offsetY = 30;
        const double outlineLeft = 200;
        const double outlineTop = -220;
        const double outlineWidth = 600;
        const double outlineHeight = 400;
        const int visibleGlyphCount = 2;
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
        var run = new GlyphRun(
            face,
            0,
            true,
            ControlledTrueTypeFont.UnitsPerEm,
            1,
            [1, 0, 1],
            new(baselineX, baselineY),
            [advance, secondAdvance, 1],
            [new(offsetX, offsetY), default, default],
            null!,
            null!,
            null!,
            null!,
            null!);
        var geometry = (GeometryGroup)run.BuildGeometry();

        // The independent WPF oracle reports (2, -2.2, 6, 4) at an em size of 10.
        var firstBounds = new Rect(outlineLeft + baselineX + offsetX, outlineTop + baselineY - offsetY, outlineWidth, outlineHeight);
        var lastBounds = new Rect(outlineLeft + baselineX + advance + secondAdvance, outlineTop + baselineY, outlineWidth, outlineHeight);
        await Assert.That(geometry.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(geometry.Children.Count).IsEqualTo(visibleGlyphCount);
        await Assert.That(geometry.Children[0].Bounds).IsEqualTo(firstBounds);
        await Assert.That(geometry.Children[1].Bounds).IsEqualTo(lastBounds);
    }

    /// <summary>Each upright glyph receives the accumulated advance, signed offset and baseline translation.</summary>
    /// <param name="bidiLevel">The reading direction.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    public async Task PlacesUprightVectorOutlines(int bidiLevel)
    {
        const double advance = 900;
        const double offsetX = 20;
        const double offsetY = 30;
        const double baselineX = 100;
        const double baselineY = 200;
        const int visibleGlyphCount = 2;
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
        var run = new GlyphRun(
            face,
            bidiLevel,
            false,
            ControlledTrueTypeFont.UnitsPerEm,
            1,
            [1, 0, 1],
            new(baselineX, baselineY),
            [advance, advance, advance],
            [new(offsetX, offsetY), default, default],
            null!,
            null!,
            null!,
            null!,
            null!);
        var result = (GeometryGroup)run.BuildGeometry();
        var nominalAdvance = face.AdvanceWidths[1] * ControlledTrueTypeFont.UnitsPerEm;
        var firstOrigin = bidiLevel == 0 ? offsetX : -nominalAdvance - offsetX;
        var lastOrigin = bidiLevel == 0 ? advance + advance : -advance - advance - nominalAdvance;
        var outlineBounds = face.GetGlyphOutline(1, ControlledTrueTypeFont.UnitsPerEm, 0).Bounds;
        var firstBounds = new Rect(outlineBounds.X + firstOrigin + baselineX, outlineBounds.Y - offsetY + baselineY, outlineBounds.Width, outlineBounds.Height);
        var lastBounds = new Rect(outlineBounds.X + lastOrigin + baselineX, outlineBounds.Y + baselineY, outlineBounds.Width, outlineBounds.Height);
        await Assert.That(result.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(result.Children.Count).IsEqualTo(visibleGlyphCount);
        await Assert.That(result.Children[0].Bounds).IsEqualTo(firstBounds);
        await Assert.That(result.Children[1].Bounds).IsEqualTo(lastBounds);
        await Assert.That(result.Children[0]).IsTypeOf<PathGeometry>();
        await Assert.That(result.IsFrozen).IsFalse();
        await Assert.That(run.BuildGeometry()).IsNotSameReferenceAs(result);
    }

    /// <summary>The internal outline request preserves the zero-size argument exception.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task ZeroSizeRejectsOutlineExtraction()
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
        var run = new GlyphRun(face, 0, false, 0, 1, [1], default, [1], null!, null!, null!, null!, null!, null!);
        await Assert.That(run.BuildGeometry).ThrowsExactly<ArgumentException>();
    }

    /// <summary>LTR outlines normalize an out-of-range glyph to the empty missing glyph.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task LeftToRightMissingGlyphReturnsEmpty()
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
        var run = new GlyphRun(face, 0, false, ControlledTrueTypeFont.UnitsPerEm, 1, [ushort.MaxValue], default, [1], null!, null!, null!, null!, null!, null!);
        await Assert.That(run.BuildGeometry()).IsSameReferenceAs(Geometry.Empty);
    }

    /// <summary>RTL nominal advances validate glyph indices before decoding their outlines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightToLeftMissingGlyphThrows()
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
        var run = new GlyphRun(face, 1, false, ControlledTrueTypeFont.UnitsPerEm, 1, [ushort.MaxValue], default, [1], null!, null!, null!, null!, null!, null!);
        var error = await Assert.That(run.BuildGeometry).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(error!.ParamName).IsEqualTo("glyphIndex");
    }

    /// <summary>Clearing a retained offset list restores nominal glyph positioning.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task ClearedRetainedOffsetsUseDefaultOrigin()
    {
        const double offset = 20;
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
        List<Point> offsets = [new(offset, offset)];
        var run = new GlyphRun(face, 0, false, ControlledTrueTypeFont.UnitsPerEm, 1, [1], default, [1], offsets, null!, null!, null!, null!, null!);
        offsets.Clear();
        await Assert.That(run.BuildGeometry().Bounds).IsEqualTo(face.GetGlyphOutline(1, ControlledTrueTypeFont.UnitsPerEm, 0).Bounds);
    }

    /// <summary>The live offset indexer is queried independently for horizontal and vertical positioning.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadsOffsetsTwicePerGlyph()
    {
        const int expectedReads = 2;
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
        var offsets = new OffsetProbe();
        var run = new GlyphRun(face, 0, false, ControlledTrueTypeFont.UnitsPerEm, 1, [1], default, [1], offsets, null!, null!, null!, null!, null!);
        var initialReads = offsets.Reads;
        _ = run.BuildGeometry();
        await Assert.That(offsets.Reads - initialReads).IsEqualTo(expectedReads);
    }

    /// <summary>RTL validates nominal glyph metrics before reading the offset indexer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidatesRtlGlyphBeforeReadingOffsets()
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
        var offsets = new OffsetProbe();
        var run = new GlyphRun(face, 1, false, ControlledTrueTypeFont.UnitsPerEm, 1, [ushort.MaxValue], default, [1], offsets, null!, null!, null!, null!, null!);
        var initialReads = offsets.Reads;
        offsets.ThrowOnRead = true;
        var error = await Assert.That(run.BuildGeometry).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(error!.ParamName).IsEqualTo("glyphIndex");
        await Assert.That(offsets.Reads).IsEqualTo(initialReads);
    }

    /// <summary>Tiny convex outlines retain the nonzero dimensions observed on WPF 11.</summary>
    /// <param name="glyph">The straight or curved fixture glyph.</param>
    /// <param name="sideways">Whether the glyph is rotated.</param>
    /// <param name="width">The native width.</param>
    /// <param name="height">The native height.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments((ushort)1, false, 3.999999997894577E-09, 6.000000052353016E-09)]
    [Arguments((ushort)2, false, 4.009999943210829E-09, 2.504999780850479E-09)]
    [Arguments((ushort)1, true, 6.000000052353016E-09, 3.999999997894577E-09)]
    [Arguments((ushort)2, true, 2.5050002072646294E-09, 4.009999887699678E-09)]
    public async Task TinyConvexOutlinesSurviveNormalization(ushort glyph, bool sideways, double width, double height)
    {
        const double renderingSize = 1e-8;
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
        var run = new GlyphRun(face, 0, sideways, renderingSize, 1, [glyph], default, [1], null!, null!, null!, null!, null!, null!);
        await Assert.That(face.GetGlyphOutline(glyph, renderingSize, 0).IsEmpty()).IsFalse();
        const double tolerance = 1e-15;
        var geometry = run.BuildGeometry();
        await Assert.That(geometry.IsEmpty()).IsFalse();
        await Assert.That(Math.Abs(geometry.Bounds.Width - width)).IsLessThan(tolerance);
        await Assert.That(Math.Abs(geometry.Bounds.Height - height)).IsLessThan(tolerance);
    }

    /// <summary>Observes calls to an externally retained offset indexer.</summary>
    private sealed class OffsetProbe : IList<Point>
    {
        /// <summary>Gets the number of offset reads.</summary>
        public int Reads { get; private set; }

        /// <summary>Gets or sets a value indicating whether reads should fail.</summary>
        public bool ThrowOnRead { get; set; }

        /// <inheritdoc/>
        public int Count => 1;

        /// <inheritdoc/>
        public bool IsReadOnly => true;

        /// <inheritdoc/>
        public Point this[int index]
        {
            get
            {
                if (ThrowOnRead)
                {
                    throw new InvalidOperationException("Offset read failed.");
                }

                Reads++;
                return default;
            }

            set => throw new NotSupportedException();
        }

        /// <inheritdoc/>
        public int IndexOf(Point item) => item == default ? 0 : -1;

        /// <inheritdoc/>
        public bool Contains(Point item) => item == default;

        /// <inheritdoc/>
        public void CopyTo(Point[] array, int arrayIndex) => array[arrayIndex] = default;

        /// <inheritdoc/>
        public IEnumerator<Point> GetEnumerator() => ((IEnumerable<Point>)new Point[1]).GetEnumerator();

        /// <inheritdoc/>
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

        /// <inheritdoc/>
        public void Add(Point item) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void Clear() => throw new NotSupportedException();

        /// <inheritdoc/>
        public void Insert(int index, Point item) => throw new NotSupportedException();

        /// <inheritdoc/>
        public bool Remove(Point item) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void RemoveAt(int index) => throw new NotSupportedException();
    }
}
