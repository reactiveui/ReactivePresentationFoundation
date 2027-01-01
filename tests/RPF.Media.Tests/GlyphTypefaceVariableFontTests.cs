// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks outlines and metrics of the named instances of a TrueType variable font: 'fvar', 'avar', 'gvar', 'HVAR' and 'MVAR'.</summary>
public sealed class GlyphTypefaceVariableFontTests
{
    /// <summary>The index of the Light instance.</summary>
    private const int Light = 0;

    /// <summary>The index of the Regular instance.</summary>
    private const int Regular = 1;

    /// <summary>The index of the Semi instance.</summary>
    private const int Semi = 2;

    /// <summary>The index of the Heavy instance.</summary>
    private const int Heavy = 3;

    /// <summary>The number of named instances.</summary>
    private const int InstanceCount = 4;

    /// <summary>The factor of one half.</summary>
    private const double Half = 2.0;

    /// <summary>The factor of three quarters.</summary>
    private const double ThreeQuarters = 0.75;

    /// <summary>The number of points of the shape that are at the interpolated height.</summary>
    private const int MinimumInterpolated = 2;

    /// <summary>The tolerance of a coordinate, in design units.</summary>
    private const double Tolerance = 0.01;

    /// <summary>The tolerance of a metric, in em units.</summary>
    private const double MetricTolerance = 1e-6;

    /// <summary>The design units per em as a double.</summary>
    private const double Em = VariableFontFixture.UnitsPerEm;

    /// <summary>The numerator of the height at the Light instance, in design units: 2000 over 3 is 666.67.</summary>
    private const double LightHeightNumerator = 2000.0;

    /// <summary>
    /// The height of the square at the Light instance: weight 300 normalizes to (300 - 400) / (400 - 100) = -1/3, so the top corners move down by 100 / 3 = 33.33 units
    /// and the height is 700 - 33.33 = 666.67, which is 2000 / 3.
    /// </summary>
    private const double LightHeight = LightHeightNumerator / Three;

    /// <summary>The width of the square at the Semi instance.</summary>
    private const double SemiWidth = VariableFontFixture.SquareWidth + (VariableFontFixture.SquareWidening / Half);

    /// <summary>The width of the square at the Semi instance when the segment map moves the instance to three quarters.</summary>
    private const double MappedSemiWidth = VariableFontFixture.SquareWidth + (VariableFontFixture.SquareWidening * ThreeQuarters);

    /// <summary>
    /// The y coordinate of the points of the shape that the tuple interpolates, unrounded. The tuple moves points 0 (y 0) and 2 (y 300) by 0 and 200.
    /// Points 1 and 3 have y 200 between them, so the interpolated delta is 0 + ((200 - 0) / (300 - 0)) * (200 - 0) = 133.333 and the new y is 200 + 133.333 = 1000 / 3.
    /// </summary>
    private const double InterpolatedY = Em / Three;

    /// <summary>The divisor of one third.</summary>
    private const double Three = 3.0;

    /// <summary>The y coordinate of the top of the shape at the Heavy instance.</summary>
    private const double HeavyShapeTop = VariableFontFixture.ShapeTopY + VariableFontFixture.ShapeTopMove;

    /// <summary>The y coordinate of the lowest point of the shape.</summary>
    private const double ShapeBottom = -100;

    /// <summary>The URI of the face the default instance of a variable font is opened from opens the default instance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UriOpensTheDefaultInstance()
    {
        var scope = new FontScope(VariableFontFixture.Create("Rpf Var Default"));
        var face = scope.Open();

        var bounds = face.GetGlyphOutline(VariableFontFixture.SquareGlyph, Em, 0).Bounds;
        await Assert.That(bounds.Width).IsEqualTo(VariableFontFixture.SquareWidth).Within(Tolerance);
        await Assert.That(face.AdvanceWidths[VariableFontFixture.SquareGlyph]).IsEqualTo(VariableFontFixture.SquareAdvance / Em);
        await Assert.That(face.Weight).IsEqualTo(FontWeights.Normal);
    }

    /// <summary>The Heavy instance applies the glyph deltas, the advance deltas of HVAR and the weight of its axis.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HeavyInstanceWidensTheSquare()
    {
        var scope = new FontScope(VariableFontFixture.Create("Rpf Var Heavy"));
        var face = scope.Open(Heavy);

        var bounds = face.GetGlyphOutline(VariableFontFixture.SquareGlyph, Em, 0).Bounds;
        await Assert.That(bounds.Width).IsEqualTo(VariableFontFixture.SquareWidth + VariableFontFixture.SquareWidening).Within(Tolerance);
        await Assert.That(bounds.Height).IsEqualTo(VariableFontFixture.SquareHeight).Within(Tolerance);
        await Assert.That(face.AdvanceWidths[VariableFontFixture.SquareGlyph]).IsEqualTo((VariableFontFixture.SquareAdvance + VariableFontFixture.SquareAdvanceChange) / Em);
        await Assert.That(face.Weight.ToOpenTypeWeight()).IsEqualTo(VariableFontFixture.HeavyWeight);
    }

    /// <summary>The Regular instance is the default instance, and the Semi instance interpolates halfway.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IntermediateInstancesInterpolate()
    {
        var scope = new FontScope(VariableFontFixture.Create("Rpf Var Semi"));
        var regular = scope.Open(Regular).GetGlyphOutline(VariableFontFixture.SquareGlyph, Em, 0).Bounds;
        var semiFace = scope.Open(Semi);
        var semi = semiFace.GetGlyphOutline(VariableFontFixture.SquareGlyph, Em, 0).Bounds;

        await Assert.That(regular.Width).IsEqualTo(VariableFontFixture.SquareWidth).Within(Tolerance);
        await Assert.That(semi.Width).IsEqualTo(SemiWidth).Within(Tolerance);
        const double expectedAdvance = (VariableFontFixture.SquareAdvance + (VariableFontFixture.SquareAdvanceChange / Half)) / Em;
        await Assert.That(semiFace.AdvanceWidths[VariableFontFixture.SquareGlyph]).IsEqualTo(expectedAdvance).Within(MetricTolerance);
    }

    /// <summary>An instance below the default uses the tuples with a negative peak.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LightInstanceUsesTheNegativeTuple()
    {
        var scope = new FontScope(VariableFontFixture.Create("Rpf Var Light"));
        var bounds = scope.Open(Light).GetGlyphOutline(VariableFontFixture.SquareGlyph, Em, 0).Bounds;

        await Assert.That(bounds.Height).IsEqualTo(LightHeight).Within(Tolerance);
        await Assert.That(bounds.Width).IsEqualTo(VariableFontFixture.SquareWidth).Within(Tolerance);
    }

    /// <summary>The points a tuple does not move are interpolated between the points it moves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UntouchedPointsAreInterpolated()
    {
        var scope = new FontScope(VariableFontFixture.Create("Rpf Var Shape"));
        var points = GetPoints(scope.Open(Heavy).GetGlyphOutline(VariableFontFixture.ShapeGlyph, Em, 0));

        var interpolated = 0;
        var top = double.MaxValue;
        var bottom = double.MinValue;
        foreach (var point in points)
        {
            interpolated += Math.Abs(point.Y + InterpolatedY) < Tolerance ? 1 : 0;
            top = Math.Min(top, point.Y);
            bottom = Math.Max(bottom, point.Y);
        }

        await Assert.That(interpolated).IsGreaterThanOrEqualTo(MinimumInterpolated);
        await Assert.That(top).IsEqualTo(-HeavyShapeTop).Within(Tolerance);
        await Assert.That(bottom).IsEqualTo(-ShapeBottom).Within(Tolerance);
    }

    /// <summary>The component of a composite glyph moves with the deltas of its tuple.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompositeComponentOffsetsVary()
    {
        var scope = new FontScope(VariableFontFixture.Create("Rpf Var Composite"));
        var regular = scope.Open(Regular).GetGlyphOutline(VariableFontFixture.CompositeGlyph, Em, 0).Bounds;
        var heavy = scope.Open(Heavy).GetGlyphOutline(VariableFontFixture.CompositeGlyph, Em, 0).Bounds;

        await Assert.That(regular.X).IsEqualTo(VariableFontFixture.ComponentOffsetX).Within(Tolerance);
        await Assert.That(regular.Y).IsEqualTo(-(VariableFontFixture.SquareHeight + VariableFontFixture.ComponentOffsetY)).Within(Tolerance);
        await Assert.That(heavy.X).IsEqualTo(VariableFontFixture.ComponentOffsetX + VariableFontFixture.ComponentMove).Within(Tolerance);
        await Assert.That(heavy.Y).IsEqualTo(-VariableFontFixture.SquareHeight).Within(Tolerance);
        await Assert.That(heavy.Width).IsEqualTo(VariableFontFixture.SquareWidth + VariableFontFixture.SquareWidening).Within(Tolerance);
    }

    /// <summary>The advance of a glyph comes from the phantom points when the font has no HVAR table.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdvanceComesFromPhantomPointsWithoutHvar()
    {
        var scope = new FontScope(VariableFontFixture.Create("Rpf Var Phantom", withHvar: false));
        var face = scope.Open(Heavy);

        await Assert.That(face.AdvanceWidths[VariableFontFixture.SquareGlyph]).IsEqualTo((VariableFontFixture.SquareAdvance + VariableFontFixture.SquareWidening) / Em);
    }

    /// <summary>The 'MVAR' deltas change the x-height, the capital height and the underline of an instance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontWideMetricsVary()
    {
        var scope = new FontScope(VariableFontFixture.Create("Rpf Var Metrics"));
        var regular = scope.Open(Regular);
        var heavy = scope.Open(Heavy);

        await Assert.That(regular.XHeight).IsEqualTo(VariableFontFixture.XHeight / Em).Within(MetricTolerance);
        await Assert.That(heavy.XHeight).IsEqualTo((VariableFontFixture.XHeight + VariableFontFixture.XHeightChange) / Em).Within(MetricTolerance);
        await Assert.That(regular.UnderlinePosition).IsEqualTo(VariableFontFixture.UnderlinePosition / Em).Within(MetricTolerance);
        await Assert.That(heavy.UnderlinePosition).IsEqualTo((VariableFontFixture.UnderlinePosition + VariableFontFixture.UnderlineChange) / Em).Within(MetricTolerance);
    }

    /// <summary>The segment maps of 'avar' change where an instance lies between the master positions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SegmentMapMovesTheInstance()
    {
        var scope = new FontScope(VariableFontFixture.Create("Rpf Var Avar", withAvar: true));
        var bounds = scope.Open(Semi).GetGlyphOutline(VariableFontFixture.SquareGlyph, Em, 0).Bounds;

        await Assert.That(bounds.Width).IsEqualTo(MappedSemiWidth).Within(Tolerance);
    }

    /// <summary>A subset of an instance is a static font with the outlines of the instance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubsetOfAnInstanceIsStatic()
    {
        var scope = new FontScope(VariableFontFixture.Create("Rpf Var Subset"));
        var subset = scope.Open(Heavy).ComputeSubset([VariableFontFixture.SquareGlyph]);
        var tables = SyntheticSfnt.ReadTables(subset);
        var reopened = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(subset).Uri);

        await Assert.That(tables.Exists(static table => table.Tag == SyntheticVariations.FvarTag)).IsFalse();
        var width = reopened.GetGlyphOutline(VariableFontFixture.SquareGlyph, Em, 0).Bounds.Width;
        await Assert.That(width).IsEqualTo(VariableFontFixture.SquareWidth + VariableFontFixture.SquareWidening).Within(Tolerance);
    }

    /// <summary>An instance that the font does not have is refused, and a font without axes has no instances.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownInstanceIsRefused()
    {
        var scope = new FontScope(VariableFontFixture.Create("Rpf Var Refused"));
        var tables = SyntheticSfnt.ReadTables(VariableFontFixture.Create("Rpf Var Static"));
        _ = tables.RemoveAll(static table => table.Tag == SyntheticVariations.FvarTag);
        var staticFont = new FontScope(SyntheticSfnt.Build(SyntheticSfnt.TrueTypeVersion, tables));

        var variableError = await Assert.That(() => scope.Open(InstanceCount)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(variableError!.ParamName).IsEqualTo("faceIndex");
        await Assert.That(variableError.ActualValue).IsEqualTo((object)(uint)VariableFontFixture.InstanceFaceIndex(InstanceCount));
        var staticError = await Assert.That(() => staticFont.Open(0)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(staticError!.ParamName).IsEqualTo("faceIndex");
        await Assert.That(staticError.ActualValue).IsEqualTo((object)(uint)VariableFontFixture.InstanceFaceIndex(0));
    }

    /// <summary>Collects the points of the figures of an outline.</summary>
    /// <param name="outline">The outline, a path geometry.</param>
    /// <returns>The start points and the end points of the line segments.</returns>
    private static List<Point> GetPoints(Geometry outline)
    {
        var points = new List<Point>();
        foreach (var figure in ((PathGeometry)outline).Figures)
        {
            points.Add(figure.StartPoint);
            foreach (var segment in figure.Segments)
            {
                if (segment is LineSegment line)
                {
                    points.Add(line.Point);
                }
                else if (segment is PolyLineSegment poly)
                {
                    points.AddRange(poly.Points);
                }
            }
        }

        return points;
    }

    /// <summary>Keeps a font file alive and opens its instances.</summary>
    /// <param name="font">The font bytes.</param>
    private sealed class FontScope(byte[] font)
    {
        /// <summary>The fixture that owns the file.</summary>
        private readonly GlyphTypefaceContractTests.FontFixture _fixture = new(font);

        /// <summary>Opens the default instance or a named instance.</summary>
        /// <param name="instance">The index of the named instance, or minus one for the default instance.</param>
        /// <returns>The glyph typeface.</returns>
        public GlyphTypeface Open(int instance = -1) => new(instance < 0 ? _fixture.Uri : new Uri($"{_fixture.Uri.AbsoluteUri}#{VariableFontFixture.InstanceFaceIndex(instance)}"));
    }
}
