// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks glyph-run outline geometry against native WPF.</summary>
public sealed class GlyphRunGeometryContractTests
{
    /// <summary>Bounds tolerance for native single-precision outlines.</summary>
    private const double Tolerance = 0.00001;

    /// <summary>The controlled rendering size.</summary>
    private const double RenderingSize = 10;

    /// <summary>Geometry is inaccessible before and during initialization, and empty glyph lists are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuildGeometryRequiresInitializationAndNonemptyGlyphs()
    {
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        await Assert.That(run.BuildGeometry).ThrowsExactly<InvalidOperationException>();
        init.BeginInit();
        await Assert.That(run.BuildGeometry).ThrowsExactly<InvalidOperationException>();
        var error = await Assert.That(() => run.GlyphIndices = []).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsEqualTo("value");
    }

    /// <summary>Blank and missing glyphs return the shared frozen empty geometry.</summary>
    /// <param name="glyph">A blank or out-of-range glyph index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments((ushort)5)]
    [Arguments(ushort.MaxValue)]
    public async Task BuildGeometryReturnsEmptyGeometryForUndrawnGlyph(ushort glyph)
    {
        const double advance = 5;
        var run = CreateRun([glyph], [advance]);
        var first = run.BuildGeometry();
        await Assert.That(first).IsTypeOf<StreamGeometry>();
        await Assert.That(first.Bounds.IsEmpty).IsTrue();
        await Assert.That(first.IsFrozen).IsTrue();
        await Assert.That(ReferenceEquals(first, run.BuildGeometry())).IsTrue();
    }

    /// <summary>RTL placement validates an out-of-range glyph before producing outlines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuildGeometryRejectsOutOfRangeGlyphInRtlRun()
    {
        const double advance = 5;
        var run = CreateRun([ushort.MaxValue, 1], [advance, advance], bidi: 1);
        var error = await Assert.That(run.BuildGeometry).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(error!.ParamName).IsEqualTo("glyphIndex");
    }

    /// <summary>Zero size initializes successfully but cannot produce geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuildGeometryRejectsZeroRenderingSize()
    {
        const double advance = 5;
        var run = CreateRun([1], [advance], renderingSize: 0);
        var error = await Assert.That(run.BuildGeometry).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsNull();
    }

    /// <summary>Positive sizes below one millionth retain both straight and curved outlines.</summary>
    /// <param name="size">The small positive rendering size.</param>
    /// <param name="glyph">The controlled outline index.</param>
    /// <param name="left">The normalized left bound.</param>
    /// <param name="top">The normalized top bound.</param>
    /// <param name="width">The normalized width.</param>
    /// <param name="height">The normalized height.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1E-8, (ushort)1, 0.12, -0.6, 0.4, 0.6)]
    [Arguments(1E-6, (ushort)1, 0.12, -0.6, 0.4, 0.6)]
    [Arguments(1E-5, (ushort)1, 0.12, -0.6, 0.4, 0.6)]
    [Arguments(1E-3, (ushort)1, 0.12, -0.6, 0.4, 0.6)]
    [Arguments(1E-8, (ushort)2, 0.05, -0.2505, 0.401, 0.2505)]
    [Arguments(1E-6, (ushort)2, 0.05, -0.2505, 0.401, 0.2505)]
    [Arguments(1E-5, (ushort)2, 0.05, -0.2505, 0.401, 0.2505)]
    [Arguments(1E-3, (ushort)2, 0.05, -0.2505, 0.401, 0.2505)]
    public async Task BuildGeometryPreservesSmallPositiveOutlines(double size, ushort glyph, double left, double top, double width, double height)
    {
        var run = CreateRun([glyph], [size], renderingSize: size);
        var group = (GeometryGroup)run.BuildGeometry();
        await Assert.That(group.Children.Count).IsEqualTo(1);
        var bounds = group.Bounds;
        await AssertBounds(new(bounds.X / size, bounds.Y / size, bounds.Width / size, bounds.Height / size), left, top, width, height);
    }

    /// <summary>Clearing the constructor's retained offsets uses zero offsets for later geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuildGeometryTreatsClearedConstructorOffsetsAsZero()
    {
        const double advance = 5;
        const double offsetX = 2;
        const double left = 1.2;
        const double top = -6;
        const double width = 4;
        const double height = 6;
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        List<Point> offsets = [new(offsetX, 1)];
        var run = new GlyphRun(new(fixture.Uri), 0, false, RenderingSize, 1F, [1], default, [advance], offsets, null!, null!, null!, null!, null!);
        await Assert.That(ReferenceEquals(run.GlyphOffsets, offsets)).IsTrue();
        offsets.Clear();
        await AssertBounds(run.BuildGeometry().Bounds, left, top, width, height);
    }

    /// <summary>RTL glyph validation precedes access to a throwing offset indexer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuildGeometryChecksRtlGlyphBeforeOffsets()
    {
        const double advance = 5;
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var offsets = new ThrowingOffsets();
        var run = new GlyphRun(new(fixture.Uri), 1, false, RenderingSize, 1F, [ushort.MaxValue], default, [advance], offsets, null!, null!, null!, null!, null!);
        var error = await Assert.That(run.BuildGeometry).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(error!.ParamName).IsEqualTo("glyphIndex");
        await Assert.That(offsets.Reads).IsEqualTo(0);
    }

    /// <summary>Visible outlines form a nonzero group and blanks advance the following outline.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuildGeometryGroupsVisibleOutlinesAndAdvancesPastBlankGlyphs()
    {
        const ushort blank = 5;
        const double firstAdvance = 9;
        const double blankAdvance = 7;
        const double lastAdvance = 2;
        const double left = 1.2;
        const double top = -6;
        const double width = 4;
        const double height = 6;
        const double lastLeft = 17.2;
        const double totalWidth = 20;
        const int count = 2;
        var run = CreateRun([1, blank, 1], [firstAdvance, blankAdvance, lastAdvance]);
        var group = (GeometryGroup)run.BuildGeometry();
        await Assert.That(group.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(group.Transform.Value.IsIdentity).IsTrue();
        await Assert.That(group.IsFrozen).IsFalse();
        await Assert.That(group.Children.Count).IsEqualTo(count);
        await Assert.That(group.Children[0]).IsTypeOf<PathGeometry>();
        await Assert.That(group.Children[1]).IsTypeOf<PathGeometry>();
        await Assert.That(group.Children[0].Transform).IsNull();
        await AssertBounds(group.Children[0].Bounds, left, top, width, height);
        await AssertBounds(group.Children[1].Bounds, lastLeft, top, width, height);
        await AssertBounds(group.Bounds, left, top, totalWidth, height);
    }

    /// <summary>RTL placement subtracts the nominal glyph width before accumulated run advances.</summary>
    /// <param name="level">The bidirectional level.</param>
    /// <param name="first">The expected first left edge.</param>
    /// <param name="second">The expected second left edge.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 1.2, 10.2)]
    [Arguments(1, -4.8, -13.8)]
    public async Task BuildGeometryUsesNominalWidthForDirectionAndRunWidthsForSpacing(int level, double first, double second)
    {
        const double firstAdvance = 9;
        const double secondAdvance = 2;
        const double top = -6;
        const double width = 4;
        const double height = 6;
        const int count = 2;
        var run = CreateRun([1, 1], [firstAdvance, secondAdvance], bidi: level);
        var group = (GeometryGroup)run.BuildGeometry();
        await Assert.That(group.Children.Count).IsEqualTo(count);
        await AssertBounds(group.Children[0].Bounds, first, top, width, height);
        await AssertBounds(group.Children[1].Bounds, second, top, width, height);
    }

    /// <summary>Geometry applies the baseline and offsets, with positive offset Y moving upward.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuildGeometryAppliesBaselineAndOffset()
    {
        const double advance = 5;
        const double offsetX = 1.25;
        const double offsetY = 2.5;
        const double originX = 31;
        const double originY = -17;
        const double left = 33.45;
        const double top = -25.5;
        const double width = 4;
        const double height = 6;
        var run = CreateRun([1], [advance], [new(offsetX, offsetY)], origin: new(originX, originY));
        var group = (GeometryGroup)run.BuildGeometry();
        await AssertBounds(group.Bounds, left, top, width, height);
    }

    /// <summary>Sideways outlines rotate and retain advance-based spacing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuildGeometryRotatesSidewaysOutlines()
    {
        const double advance = 9;
        const double secondAdvance = 2;
        const double left = 2;
        const double nextLeft = 11;
        const double top = -2.2;
        const double width = 6;
        const double height = 4;
        const int count = 2;
        var run = CreateRun([1, 1], [advance, secondAdvance], sideways: true);
        var group = (GeometryGroup)run.BuildGeometry();
        await Assert.That(group.Children.Count).IsEqualTo(count);
        await AssertBounds(group.Children[0].Bounds, left, top, width, height);
        await AssertBounds(group.Children[1].Bounds, nextLeft, top, width, height);
    }

    /// <summary>Sideways glyphs reject sizes that become zero in the native outline engine.</summary>
    /// <param name="size">A zero or float-underflowing rendering size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0D)]
    [Arguments(double.Epsilon)]
    public async Task SidewaysGeometryRejectsZeroAndUnderflowingSizes(double size)
    {
        var run = CreateRun([1], [1], sideways: true, renderingSize: size);
        var error = await Assert.That(run.BuildGeometry).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsNull();
    }

    /// <summary>At a nonzero origin tiny sideways outlines can collapse to the shared empty geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SidewaysTinyGeometryAtNonzeroOriginCanCollapse()
    {
        const double size = 1E-8;
        const double originX = 31;
        const double originY = -17;
        var run = CreateRun([1], [1], sideways: true, origin: new(originX, originY), renderingSize: size);
        var geometry = run.BuildGeometry();
        await Assert.That(geometry).IsTypeOf<StreamGeometry>();
        await Assert.That(geometry.Bounds.IsEmpty).IsTrue();
        await Assert.That(geometry.IsFrozen).IsTrue();
    }

    /// <summary>Blank and out-of-range sideways glyphs produce the shared empty geometry.</summary>
    /// <param name="glyph">An undrawn glyph index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments((ushort)5)]
    [Arguments(ushort.MaxValue)]
    public async Task SidewaysGeometryReturnsEmptyForUndrawnGlyph(ushort glyph)
    {
        var run = CreateRun([glyph], [1], sideways: true);
        var geometry = run.BuildGeometry();
        await Assert.That(geometry).IsTypeOf<StreamGeometry>();
        await Assert.That(geometry.Bounds.IsEmpty).IsTrue();
        await Assert.That(geometry.IsFrozen).IsTrue();
        await Assert.That(ReferenceEquals(geometry, run.BuildGeometry())).IsTrue();
    }

    /// <summary>Each nonempty result is independent and reflects edits to exposed lists.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuildGeometryReflectsLiveListsAndCreatesIndependentResults()
    {
        const double firstAdvance = 9;
        const double secondAdvance = 2;
        const double editedAdvance = 3;
        const double offsetX = 2;
        const ushort blank = 5;
        const double editedLeft = 6.2;
        const double editedTop = -7;
        const double originalLeft = 1.2;
        const double top = -6;
        const double width = 4;
        const double height = 6;
        var run = CreateRun([1, 1], [firstAdvance, secondAdvance], [default, default]);
        var first = (GeometryGroup)run.BuildGeometry();
        var second = (GeometryGroup)run.BuildGeometry();
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ReferenceEquals(first.Children[0], second.Children[0])).IsFalse();
        run.GlyphIndices[0] = blank;
        run.AdvanceWidths[0] = editedAdvance;
        run.GlyphOffsets[1] = new(offsetX, 1);
        var edited = (GeometryGroup)run.BuildGeometry();
        await Assert.That(edited.Children.Count).IsEqualTo(1);
        await AssertBounds(edited.Bounds, editedLeft, editedTop, width, height);
        await AssertBounds(first.Children[0].Bounds, originalLeft, top, width, height);
    }

    /// <summary>Initializes a run with the controlled TrueType fixture.</summary>
    /// <param name="glyphs">The glyph indices.</param>
    /// <param name="advances">The advance widths.</param>
    /// <param name="offsets">The optional glyph offsets.</param>
    /// <param name="bidi">The bidirectional level.</param>
    /// <param name="sideways">Whether glyphs are sideways.</param>
    /// <param name="origin">The baseline origin.</param>
    /// <param name="renderingSize">The rendering em size.</param>
    /// <returns>The initialized run.</returns>
    private static GlyphRun CreateRun(
        IList<ushort> glyphs,
        IList<double> advances,
        IList<Point>? offsets = null,
        int bidi = 0,
        bool sideways = false,
        Point origin = default,
        double renderingSize = RenderingSize)
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        init.BeginInit();
        run.GlyphTypeface = new(fixture.Uri);

        run.FontRenderingEmSize = renderingSize;
        run.GlyphIndices = glyphs;
        run.AdvanceWidths = advances;
        run.GlyphOffsets = offsets;
        run.BidiLevel = bidi;
        run.IsSideways = sideways;
        run.BaselineOrigin = origin;
        init.EndInit();
        return run;
    }

    /// <summary>Compares the coordinates of a native geometry's bounds.</summary>
    /// <param name="actual">The observed bounds.</param>
    /// <param name="x">The expected left edge.</param>
    /// <param name="y">The expected top edge.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertBounds(Rect actual, double x, double y, double width, double height)
    {
        await Assert.That(Math.Abs(actual.X - x)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(actual.Y - y)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(actual.Width - width)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(actual.Height - height)).IsLessThan(Tolerance);
    }

    /// <summary>Provides a valid offset count and a throwing indexer to observe access order.</summary>
    private sealed class ThrowingOffsets : IList<Point>
    {
        /// <summary>Gets the number of index reads.</summary>
        public int Reads { get; private set; }

        /// <inheritdoc/>
        public int Count => 1;

        /// <inheritdoc/>
        public bool IsReadOnly => true;

        /// <inheritdoc/>
        public Point this[int index]
        {
            get
            {
                Reads++;
                throw new InvalidOperationException("Offset index was read.");
            }

            set => throw new NotSupportedException();
        }

        /// <inheritdoc/>
        public void Add(Point item) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void Clear() => throw new NotSupportedException();

        /// <inheritdoc/>
        public bool Contains(Point item) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void CopyTo(Point[] array, int arrayIndex) => throw new NotSupportedException();

        /// <inheritdoc/>
        public IEnumerator<Point> GetEnumerator() => throw new NotSupportedException();

        /// <inheritdoc/>
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

        /// <inheritdoc/>
        public int IndexOf(Point item) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void Insert(int index, Point item) => throw new NotSupportedException();

        /// <inheritdoc/>
        public bool Remove(Point item) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void RemoveAt(int index) => throw new NotSupportedException();
    }
}
