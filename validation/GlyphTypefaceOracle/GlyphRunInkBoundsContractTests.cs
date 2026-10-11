// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks glyph offsets and baseline-relative ink bounds against native WPF.</summary>
public sealed class GlyphRunInkBoundsContractTests
{
    /// <summary>The nominal rendering size for controlled glyph metrics.</summary>
    private const double EmSize = 10;

    /// <summary>The coordinate tolerance for expected decimal bounds.</summary>
    private const double Tolerance = 1E-12;

    /// <summary>The ordinary nominal advance for the first glyph.</summary>
    private const double FirstAdvance = 5;

    /// <summary>The ordinary nominal advance for the second glyph.</summary>
    private const double SecondAdvance = 3;

    /// <summary>The glyph with a curved outline and taller control rectangle.</summary>
    private const ushort CurvedGlyph = 2;

    /// <summary>The origin distinguishes baseline-relative bounds from translated drawing bounds.</summary>
    private static readonly Point BaselineOrigin = new(31, -17);

    /// <summary>The fractional offset used by the ink bounds fixtures.</summary>
    private static readonly Point FractionalOffset = new(0.375, 0.75);

    /// <summary>The other offsets used in the orientation fixture.</summary>
    private static readonly Point SecondOffset = new(-0.125, -0.375);

    /// <summary>The offset of the blank glyph in the orientation fixture.</summary>
    private static readonly Point BlankOffset = new(1.5, -2);

    /// <summary>The fractional point used to check lossless offset storage.</summary>
    private static readonly Point PreciseOffset = new(1.234, -2.345);

    /// <summary>Offsets and ink bounds require the corresponding initialization state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetCountMismatchLeavesInitializationOpen()
    {
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        await Assert.That(() => run.GlyphOffsets).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.GlyphOffsets = null).ThrowsExactly<InvalidOperationException>();
        await Assert.That(run.ComputeInkBoundingBox).ThrowsExactly<InvalidOperationException>();

        init.BeginInit();
        SetRequiredProperties(run, [1, CurvedGlyph], [FirstAdvance, SecondAdvance], EmSize);
        run.GlyphOffsets = [FractionalOffset];
        await Assert.That(() => run.GlyphOffsets).ThrowsExactly<InvalidOperationException>();
        await Assert.That(run.ComputeInkBoundingBox).ThrowsExactly<InvalidOperationException>();
        var error = await Assert.That(init.EndInit).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsEqualTo("glyphOffsets");

        run.GlyphOffsets = null;
        init.EndInit();
        await Assert.That(run.GlyphOffsets).IsNull();
        await Assert.That(() => run.GlyphOffsets = null).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Each coordinate uses independent compact storage and falls back independently.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetsCopyAndCompactEachCoordinateIndependently()
    {
        const double compactX = 1.234;
        const double fallbackX = 400.123;
        const double fallbackY = 2.346;
        const double finalX = 3.456;
        const double finalY = 4.567;
        const double roundedFirst = 1.23;
        const double roundedSecondY = 2.35;
        const double roundedFinalY = 4.57;
        const double roundsToZero = -0.004;
        Point[] source = [new(compactX, -compactX), new(fallbackX, fallbackY), new(finalX, finalY)];
        var run = CreateRun([1, CurvedGlyph, 1], [FirstAdvance, SecondAdvance, 1], source);
        var offsets = run.GlyphOffsets;
        source[0] = default;

        await Assert.That(ReferenceEquals(source, offsets)).IsFalse();
        await Assert.That(ReferenceEquals(run.GlyphOffsets, offsets)).IsTrue();
        await Assert.That(offsets.IsReadOnly).IsFalse();
        await Assert.That(offsets[0]).IsEqualTo(new(roundedFirst, -roundedFirst));
        await Assert.That(offsets[1]).IsEqualTo(new(fallbackX, roundedSecondY));
        await Assert.That(offsets[2]).IsEqualTo(new(finalX, roundedFinalY));

        offsets[0] = new(double.NaN, roundsToZero);
        await Assert.That(double.IsNaN(offsets[0].X)).IsTrue();
        await Assert.That(offsets[0].Y).IsEqualTo(0);
        await Assert.That(offsets.IndexOf(offsets[0])).IsEqualTo(-1);
        await Assert.That(offsets.Contains(offsets[0])).IsFalse();
        await Assert.That(offsets.IndexOf(offsets[1])).IsEqualTo(1);
        await Assert.That(offsets.Contains(offsets[1])).IsTrue();

        await Assert.That(() => offsets.Add(default)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => offsets.Insert(0, default)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => offsets.Remove(default)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => offsets.RemoveAt(0)).ThrowsExactly<NotSupportedException>();

        offsets.Clear();
        await Assert.That(offsets.Count).IsEqualTo(source.Length);
        foreach (var point in offsets)
        {
            await Assert.That(point).IsEqualTo(default(Point));
        }

        offsets[0] = new(compactX, fallbackY);
        await Assert.That(offsets[0]).IsEqualTo(new(compactX, roundedSecondY));
    }

    /// <summary>Copying validates destination arguments before writing and preserves list order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetsCopyToChecksDestinationAndPreservesOrder()
    {
        const double renderingSize = 49;
        var run = CreateRun([1, CurvedGlyph], [FirstAdvance, SecondAdvance], [FractionalOffset, PreciseOffset], renderingSize);
        var offsets = run.GlyphOffsets;
        var destination = new Point[offsets.Count + 1];

        var nullError = await Assert.That(() => offsets.CopyTo(null!, 0)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(nullError!.ParamName).IsEqualTo("array");
        var negativeError = await Assert.That(() => offsets.CopyTo(destination, -1)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(negativeError!.ParamName).IsEqualTo("arrayIndex");
        var boundaryError = await Assert.That(() => offsets.CopyTo(destination, destination.Length)).ThrowsExactly<ArgumentException>();
        await Assert.That(boundaryError!.ParamName).IsEqualTo("arrayIndex");
        var capacityError = await Assert.That(() => offsets.CopyTo(destination, destination.Length - 1)).ThrowsExactly<ArgumentException>();
        await Assert.That(capacityError!.ParamName).IsNull();
        await Assert.That(destination[^1]).IsEqualTo(default(Point));

        offsets.CopyTo(destination, 1);
        await Assert.That(destination[0]).IsEqualTo(default(Point));
        await Assert.That(destination[1]).IsEqualTo(FractionalOffset);
        await Assert.That(destination[^1]).IsEqualTo(PreciseOffset);
    }

    /// <summary>Non-generic enumeration returns the same points in index order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetsNongenericEnumeratorYieldsPointsInOrder()
    {
        const double renderingSize = 49;
        var run = CreateRun([1, CurvedGlyph], [FirstAdvance, SecondAdvance], [FractionalOffset, PreciseOffset], renderingSize);
        var enumerator = ((IEnumerable)run.GlyphOffsets).GetEnumerator();

        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current).IsEqualTo(FractionalOffset);
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current).IsEqualTo(PreciseOffset);
        await Assert.That(enumerator.MoveNext()).IsFalse();
    }

    /// <summary>Large rendering sizes retain full precision in both offset coordinates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetsRetainFullPrecisionAboveCompactSizeLimit()
    {
        const double renderingSize = 49;
        var run = CreateRun([1], [FirstAdvance], [PreciseOffset], renderingSize);
        await Assert.That(run.GlyphOffsets[0]).IsEqualTo(PreciseOffset);
    }

    /// <summary>Offset compaction reads X and Y separately in index order after sizing its destination.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetStorageReadsEachCoordinateSeparatelyAtTheOriginalCount()
    {
        const double renderingSize = 49;
        const int coordinatesPerPoint = 2;
        const int expectedCount = 2;
        Point[] points = [FractionalOffset, PreciseOffset];
        var reads = 0;
        var source = new GlyphRunListProbe<Point>(points);
        source.ReadAt = index =>
        {
            source.ReportedCount = 1;
            var point = points[index];
            var readX = reads % coordinatesPerPoint == 0;
            reads++;
            return readX ? new(point.X, 0) : new(0, point.Y);
        };

        var run = CreateRun([1, CurvedGlyph], [FirstAdvance, SecondAdvance], source, renderingSize);

        await Assert.That(run.GlyphOffsets.Count).IsEqualTo(expectedCount);
        await Assert.That(reads).IsEqualTo(expectedCount * coordinatesPerPoint);
        await Assert.That(run.GlyphOffsets[0]).IsEqualTo(points[0]);
        await Assert.That(run.GlyphOffsets[1]).IsEqualTo(points[1]);
    }

    /// <summary>Ink bounds use glyph control metrics, direction, offsets and size-dependent inflation.</summary>
    /// <param name="size">The rendering em size.</param>
    /// <param name="bidiLevel">The bidirectional nesting level.</param>
    /// <param name="sideways">Whether the run uses vertical metrics.</param>
    /// <param name="x">The expected left edge.</param>
    /// <param name="y">The expected top edge.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(10, 0, false, 0.58, -7.75, 10.19, 9.13)]
    [Arguments(10, -1, false, -11.76, -7.75, 11.58, 9.13)]
    [Arguments(10, 2, true, 1.38, -3.95, 12.88, 7.83)]
    [Arguments(2, 0, false, 0.3302857142857143, -2.2357142857142858, 6.109428571428572, 2.8974285714285712)]
    [Arguments(2, 1, false, -6.637714285714286, -2.2357142857142858, 6.387428571428571, 2.8974285714285712)]
    [Arguments(2, 0, true, 0.4902857142857143, -1.475714285714286, 6.647428571428572, 2.6374285714285715)]
    public async Task BoundsFollowOrientationAndRemainRelativeToBaseline(double size, int bidiLevel, bool sideways, double x, double y, double width, double height)
    {
        const double first = 5.375;
        const double second = -3.125;
        const double third = 7;
        var run = CreateRun(
            [1, CurvedGlyph, 0],
            [first, second, third],
            [FractionalOffset, SecondOffset, BlankOffset],
            size,
            bidiLevel,
            sideways);
        await AssertBounds(run.ComputeInkBoundingBox(), new(x, y, width, height));
    }

    /// <summary>A blank glyph still consumes its advance, even when the run's total advance is negative.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlankGlyphAdvancesAndOffsetMutationsChangeUncachedBounds()
    {
        const double initialLeft = -4.8;
        const double initialTop = -7;
        const double width = 6;
        const double height = 8;
        const double shiftX = 2;
        const double shiftY = 3;
        const double finalLeft = 7.2;
        var run = CreateRun([0, 1], [-FirstAdvance, SecondAdvance], [default, default]);
        await AssertBounds(run.ComputeInkBoundingBox(), new(initialLeft, initialTop, width, height));

        run.AdvanceWidths[0] = FirstAdvance;
        run.GlyphOffsets[1] = new(shiftX, shiftY);
        await AssertBounds(run.ComputeInkBoundingBox(), new(finalLeft, initialTop - shiftY, width, height));

        run.GlyphIndices[1] = 0;
        await Assert.That(run.ComputeInkBoundingBox()).IsEqualTo(Rect.Empty);
    }

    /// <summary>Each uncached bounds calculation reads glyph indices through their bulk-copy contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsSnapshotGlyphIndicesThroughCopyTo()
    {
        const double left = 0.2;
        const double top = -7;
        const double width = 6;
        const double height = 8;
        const int expectedCopies = 2;
        ushort[] indices = [1];
        var source = new GlyphRunListProbe<ushort>(indices);
        var run = CreateRun(source, [FirstAdvance], null);
        source.ReadAt = static _ => throw new InvalidOperationException("Ink bounds must copy glyph indices in bulk.");

        await Assert.That(ReferenceEquals(run.GlyphIndices, source)).IsTrue();
        await AssertBounds(run.ComputeInkBoundingBox(), new(left, top, width, height));
        indices[0] = 0;
        await Assert.That(run.ComputeInkBoundingBox()).IsEqualTo(Rect.Empty);
        await Assert.That(source.CopyCount).IsEqualTo(expectedCopies);
    }

    /// <summary>Only horizontal left-to-right bounds retain their count for the whole measurement loop.</summary>
    /// <param name="bidiLevel">The bidirectional nesting level.</param>
    /// <param name="sideways">Whether the run uses vertical layout.</param>
    /// <param name="reads">The number of reads of the glyph count.</param>
    /// <param name="x">The expected left edge.</param>
    /// <param name="y">The expected top edge.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false, 2, 0.2, -7, 11, 8)]
    [Arguments(1, false, 3, -5.8, -7, 6, 8)]
    [Arguments(0, true, 3, 1, -3.2, 8, 6)]
    public async Task BoundsReadsChangingGlyphCountByOrientation(int bidiLevel, bool sideways, int reads, double x, double y, double width, double height)
    {
        const int stableReads = 2;
        var source = new GlyphRunListProbe<ushort>([1, 1]);
        var run = CreateRun(source, [FirstAdvance, SecondAdvance], null, bidiLevel: bidiLevel, sideways: sideways);
        var countReads = 0;
        source.ReadCount = () =>
        {
            countReads++;
            return countReads <= stableReads ? source.ReportedCount : 1;
        };

        await AssertBounds(run.ComputeInkBoundingBox(), new(x, y, width, height));
        await Assert.That(countReads).IsEqualTo(reads);
    }

    /// <summary>Converting the design scale first preserves WPF's exact rounding at fractional sizes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsScaleDesignUnitsBeforeRounding()
    {
        const int unitsPerEm = 1001;
        const double renderingSize = 8.125;
        const double expectedLeft = -0.025974025974026094;
        const double expectedTop = -5.870129870129869;
        var font = CreateTrueTypeFace(ControlledTrueTypeFont.Create(unitsPerEm: unitsPerEm, curve: new(Guid.NewGuid().ToString("N"), null, null)));
        var run = CreateRun([1], [FirstAdvance], null, renderingSize, font: font);

        var bounds = run.ComputeInkBoundingBox();
        await Assert.That(BitConverter.DoubleToInt64Bits(bounds.X)).IsEqualTo(BitConverter.DoubleToInt64Bits(expectedLeft));
        await Assert.That(BitConverter.DoubleToInt64Bits(bounds.Y)).IsEqualTo(BitConverter.DoubleToInt64Bits(expectedTop));
    }

    /// <summary>Blank, zero-sized and sub-epsilon control boxes produce the empty rectangle.</summary>
    /// <param name="size">The rendering em size.</param>
    /// <param name="glyph">The glyph index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(10, 0)]
    [Arguments(0, 1)]
    [Arguments(1E-8, 1)]
    public async Task BoundsSkipEmptyAndSubEpsilonInk(double size, int glyph)
    {
        var run = CreateRun([(ushort)glyph], [0], null, size);
        await Assert.That(run.ComputeInkBoundingBox()).IsEqualTo(Rect.Empty);
    }

    /// <summary>Ink uses vertical table metrics even when the font supplies no drawable contour.</summary>
    /// <param name="sideways">Whether the run uses vertical layout.</param>
    /// <param name="x">The expected left edge.</param>
    /// <param name="y">The expected top edge.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 0.58, -7.75, 6, 9)]
    [Arguments(true, 0.13, -3.95, 9, 6)]
    public async Task BoundsIncludeHeaderOnlyGlyphWithExplicitVerticalMetrics(bool sideways, double x, double y, double width, double height)
    {
        const int headerOnly = 2;
        var font = CreateTrueTypeFace(ControlledTrueTypeFont.CreateVerticalMetrics(variant: headerOnly));
        var run = CreateRun([1], [FirstAdvance], [FractionalOffset], sideways: sideways, font: font);
        await AssertBounds(run.ComputeInkBoundingBox(), new(x, y, width, height));
    }

    /// <summary>An out-of-range glyph is measured using the font's drawable missing glyph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsUseMissingGlyphMetricsForOutOfRangeGlyph()
    {
        const int drawnMissingGlyph = 8;
        const double left = -0.62;
        const double top = -6.19;
        const double width = 3;
        const double height = 6.44;
        var font = CreateTrueTypeFace(ControlledTrueTypeFont.CreateLetterHeights(variant: drawnMissingGlyph));
        var run = CreateRun([ushort.MaxValue], [FirstAdvance], [FractionalOffset], font: font);
        await AssertBounds(run.ComputeInkBoundingBox(), new(left, top, width, height));
    }

    /// <summary>CFF ink uses the complete Type 2 control envelope and its advance for directional placement.</summary>
    /// <param name="bidiLevel">The bidirectional nesting level.</param>
    /// <param name="sideways">Whether the run uses vertical layout.</param>
    /// <param name="x">The expected left edge.</param>
    /// <param name="y">The expected top edge.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false, -0.5, -2.11, 3.02, 3.22)]
    [Arguments(1, false, -5, -2.11, 3.02, 3.22)]
    [Arguments(0, true, 0, -0.27, 3.22, 3.02)]
    public async Task BoundsUseCffCharstringAdvanceAndControlEnvelope(int bidiLevel, bool sideways, double x, double y, double width, double height)
    {
        // Glyph one has a charstring advance of 450 rather than the hmtx advance of 600.
        // Its cubic control points extend above the geometric bounds of the curve.
        var data = ControlledTrueTypeFont.CreateCff(GlyphTypefaceCffContractTests.MixedOutline(), verticalMetrics: true);
        var font = GlyphTypefaceCffContractTests.CreateFace(data);
        var run = CreateRun([1], [FirstAdvance], null, bidiLevel: bidiLevel, sideways: sideways, font: font);
        await AssertBounds(run.ComputeInkBoundingBox(), new(x, y, width, height));
    }

    /// <summary>Opens a controlled TrueType font through the oracle's fixture lifetime.</summary>
    /// <param name="font">Optional independent TrueType source bytes.</param>
    /// <returns>The initialized glyph face.</returns>
    private static GlyphTypeface CreateTrueTypeFace(byte[]? font = null) => new(new GlyphTypefaceContractTests.FontFixture(font).Uri);

    /// <summary>Creates a run via the initialization interface, which leaves ink bounds uncached.</summary>
    /// <param name="glyphs">The glyph indices.</param>
    /// <param name="advances">The run's glyph advances.</param>
    /// <param name="offsets">The optional glyph offsets.</param>
    /// <param name="size">The rendering em size.</param>
    /// <param name="bidiLevel">The bidirectional nesting level.</param>
    /// <param name="sideways">Whether the run uses vertical layout.</param>
    /// <param name="font">An optional initialized face with controlled metrics.</param>
    /// <returns>The initialized run.</returns>
    private static GlyphRun CreateRun(IList<ushort> glyphs, double[] advances, IList<Point>? offsets, double size = EmSize, int bidiLevel = 0, bool sideways = false, GlyphTypeface? font = null)
    {
        const float pixelsPerDip = 1.5F;
        var run = new GlyphRun(pixelsPerDip);
        var init = (ISupportInitialize)run;
        init.BeginInit();
        run.BaselineOrigin = BaselineOrigin;
        run.BidiLevel = bidiLevel;
        run.IsSideways = sideways;
        run.GlyphOffsets = offsets;
        SetRequiredProperties(run, glyphs, advances, size, font);
        init.EndInit();
        return run;
    }

    /// <summary>Sets the required glyph-run properties.</summary>
    /// <param name="run">The run being initialized.</param>
    /// <param name="glyphs">The glyph indices.</param>
    /// <param name="advances">The run's glyph advances.</param>
    /// <param name="size">The rendering em size.</param>
    /// <param name="font">An optional initialized face with controlled metrics.</param>
    private static void SetRequiredProperties(GlyphRun run, IList<ushort> glyphs, double[] advances, double size, GlyphTypeface? font = null)
    {
        run.GlyphTypeface = font ?? CreateTrueTypeFace();
        run.GlyphIndices = glyphs;
        run.AdvanceWidths = advances;
        run.FontRenderingEmSize = size;
    }

    /// <summary>Compares all four coordinates with independently observed native results.</summary>
    /// <param name="actual">The measured bounds.</param>
    /// <param name="expected">The expected bounds.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertBounds(Rect actual, Rect expected)
    {
        await Assert.That(Math.Abs(actual.X - expected.X)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(actual.Y - expected.Y)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(actual.Width - expected.Width)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(actual.Height - expected.Height)).IsLessThan(Tolerance);
    }

    /// <summary>Exposes independent indexer and bulk-copy behaviors for an externally supplied list.</summary>
    /// <typeparam name="T">The glyph or offset element type.</typeparam>
    /// <param name="items">The values exposed by bulk copies.</param>
    private sealed class GlyphRunListProbe<T>(T[] items) : IList<T>
    {
        /// <inheritdoc/>
        public int Count => ReadCount?.Invoke() ?? ReportedCount;

        /// <summary>Gets or sets the default list size reported to callers.</summary>
        public int ReportedCount { get; set; } = items.Length;

        /// <summary>Gets or sets the optional replacement for count reads.</summary>
        public Func<int>? ReadCount { get; set; }

        /// <summary>Gets the number of completed bulk copies.</summary>
        public int CopyCount { get; private set; }

        /// <inheritdoc/>
        public bool IsReadOnly => true;

        /// <summary>Gets or sets the optional replacement for indexed reads.</summary>
        public Func<int, T>? ReadAt { get; set; }

        /// <inheritdoc/>
        public T this[int index]
        {
            get => ReadAt is { } read ? read(index) : items[index];
            set => throw new NotSupportedException();
        }

        /// <inheritdoc/>
        public void CopyTo(T[] array, int arrayIndex)
        {
            items.CopyTo(array, arrayIndex);
            CopyCount++;
        }

        /// <inheritdoc/>
        public void Add(T item) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void Clear() => throw new NotSupportedException();

        /// <inheritdoc/>
        public bool Contains(T item) => throw new NotSupportedException();

        /// <inheritdoc/>
        public IEnumerator<T> GetEnumerator() => throw new NotSupportedException();

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <inheritdoc/>
        public int IndexOf(T item) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void Insert(int index, T item) => throw new NotSupportedException();

        /// <inheritdoc/>
        public bool Remove(T item) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void RemoveAt(int index) => throw new NotSupportedException();
    }
}
