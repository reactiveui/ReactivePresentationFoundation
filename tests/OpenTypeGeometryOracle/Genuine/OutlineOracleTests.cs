// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Pins native WPF scaling, origin and deliberately unsupported outline behavior.</summary>
public sealed partial class OutlineOracleTests
{
    /// <summary>The observed native cubic vertical control.</summary>
    private const double NativeControlY = -333.999969482421875;

    /// <summary>The observed native second cubic control x coordinate.</summary>
    private const double NativeSecondControlX = 317.66668701171875;

    /// <summary>Checks native polygon scaling across design scales, signs and float boundaries.</summary>
    /// <param name="units">The font units per em.</param>
    /// <param name="x">The independent polygon x translation.</param>
    /// <param name="y">The independent polygon y translation.</param>
    /// <param name="bearing">The independent left side bearing.</param>
    /// <param name="em">The rendering size before native float conversion.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1000, 0, 0, 120, 1D)]
    [Arguments(1000, 0, 0, 120, 13D)]
    [Arguments(1000, 0, 0, 120, 17.25D)]
    [Arguments(1000, 0, 0, 120, 1000D)]
    [Arguments(1000, 0, 0, 120, 16777217D)]
    [Arguments(16, -200, -123, -70, 13D)]
    [Arguments(2048, -200, 123, -70, 17.25D)]
    [Arguments(16_384, 200, -123, 70, 0.1D)]
    [Arguments(2048, 200, 123, 70, 16777215D)]
    [Arguments(16_384, -200, -123, -70, 16777217D)]
    public async Task PolygonUsesFloatScaleAndMetricOrigin(int units, int x, int y, int bearing, double em)
    {
        var font = new FixtureFont(units, x, y, bearing);
        var geometry = font.Face.GetGlyphOutline(1, em, double.NaN);
        var path = PathGeometry.CreateFromGeometry(geometry);
        await Assert.That(path.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        var figure = path.Figures[0];
        var scale = (float)em / units;
        await Assert.That(figure.StartPoint).IsEqualTo(new(bearing * scale, -y * scale));
        await Assert.That(figure.IsClosed).IsTrue();
        await Assert.That(figure.IsFilled).IsTrue();
        var points = LinePoints(figure);
        await Assert.That(points.Count).IsEqualTo(0x02);
        await Assert.That(points[0]).IsEqualTo(new((bearing + 0x190) * scale, -y * scale));
        await Assert.That(points[1]).IsEqualTo(new(bearing * scale, -(y + 0x258) * scale));
    }

    /// <summary>Records native cubic precision instead of treating an exact quadratic as identical.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QuadraticUsesNativeFloatCubicConversion()
    {
        var font = new FixtureFont();
        var path = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x02, ControlledTrueTypeFont.UnitsPerEm, 0));
        var segment = (BezierSegment)path.Figures[0].Segments[0];
        await Assert.That(segment.Point1).IsEqualTo(new(0xB8, NativeControlY));
        await Assert.That(segment.Point2).IsEqualTo(new(NativeSecondControlX, NativeControlY));
        await Assert.That(segment.Point3).IsEqualTo(new(0x1C3, 0));
    }

    /// <summary>Pins the distinction between unrounded offsets, design-unit rounding and inherited metrics.</summary>
    /// <param name="glyph">The native composite glyph.</param>
    /// <param name="x">The independently observed origin x.</param>
    /// <param name="y">The independently observed origin y.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(3, 25.5, -1.5)]
    [Arguments(4, 26D, -2D)]
    [Arguments(6, 120D, 0D)]
    public async Task CompositePoliciesRequireSeparateImplementation(int glyph, double x, double y)
    {
        var font = new FixtureFont();
        var path = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline((ushort)glyph, ControlledTrueTypeFont.UnitsPerEm, 0));
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(x, y));
    }

    /// <summary>Checks the absent loca interval produces an empty nonzero geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyGlyphHasNoFigures()
    {
        var font = new FixtureFont();
        var path = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x05, 1, 0));
        await Assert.That(path.FillRule).IsEqualTo(FillRule.Nonzero);
        await Assert.That(path.Figures.Count).IsEqualTo(0);
        await Assert.That(path.Bounds.IsEmpty).IsTrue();
    }

    /// <summary>Checks native figure retention for degenerate and multiple polygon contours.</summary>
    /// <param name="variant">The independent glyph variant.</param>
    /// <param name="figures">The expected native figure count.</param>
    /// <param name="segments">The first figure's expected explicit endpoint count.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, 0, 0)]
    [Arguments(2, 0, 0)]
    [Arguments(3, 1, 1)]
    [Arguments(4, 2, 2)]
    public async Task RetainsPolygonContourEdgeCases(int variant, int figures, int segments)
    {
        var font = new FixtureFont(variant: variant);
        var path = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(1, ControlledTrueTypeFont.UnitsPerEm, 0));
        await Assert.That(path.Figures.Count).IsEqualTo(figures);
        if (figures == 0)
        {
            return;
        }

        await Assert.That(LinePoints(path.Figures[0]).Count).IsEqualTo(segments);
    }

    /// <summary>Pins native signed-word wrapping of corrected polygon x coordinates before scaling.</summary>
    /// <param name="size">The native rendering size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1D)]
    [Arguments(13D)]
    [Arguments(1000D)]
    public async Task NativeCorrectedWordRangeWrapsBeforeScaling(double size)
    {
        var font = new FixtureFont(bearing: short.MaxValue);
        var path = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(1, size, 0));
        var scale = (float)size / ControlledTrueTypeFont.UnitsPerEm;
        await Assert.That(path.Figures[0].StartPoint.X).IsEqualTo((double)(short.MaxValue * scale));
        var endpoint = LinePoints(path.Figures[0])[0];
        await Assert.That(endpoint.X).IsEqualTo((double)(unchecked((short)(short.MaxValue + 0x190)) * scale));
    }

    /// <summary>Expands only native line segments, preserving their exact stored coordinates.</summary>
    /// <param name="figure">The native polygon figure.</param>
    /// <returns>The explicit line endpoints.</returns>
    private static List<Point> LinePoints(PathFigure figure)
    {
        var points = new List<Point>();
        foreach (var segment in figure.Segments)
        {
            if (segment is LineSegment line)
            {
                points.Add(line.Point);
            }
            else if (segment is PolyLineSegment polyline)
            {
                points.AddRange(polyline.Points);
            }
            else
            {
                throw new InvalidOperationException("A controlled polygon unexpectedly contains a curve.");
            }
        }

        return points;
    }

    /// <summary>Owns a temporary complete font for the duration of a native observation.</summary>
    private sealed class FixtureFont
    {
        /// <summary>Stores the unique on-disk font path.</summary>
        private readonly string _path;

        /// <summary>Initializes a new instance of the <see cref="FixtureFont"/> class.</summary>
        /// <param name="units">The design scale.</param>
        /// <param name="horizontal">The independent glyph x translation.</param>
        /// <param name="vertical">The independent glyph y translation.</param>
        /// <param name="bearing">The independent left bearing.</param>
        /// <param name="variant">The optional contour variant.</param>
        /// <param name="curvePoints">Optional independently specified curve points.</param>
        /// <param name="curveEnds">Optional independently specified curve contour endpoints.</param>
        internal FixtureFont(
            int units = ControlledTrueTypeFont.UnitsPerEm,
            int horizontal = 0,
            int vertical = 0,
            int bearing = 0x78,
            int variant = 0,
            ControlledTrueTypeFont.FontPoint[]? curvePoints = null,
            ushort[]? curveEnds = null)
            : this(ControlledTrueTypeFont.Create(
                units,
                horizontal,
                vertical,
                bearing,
                polygonVariant: variant,
                curve: new(Guid.NewGuid().ToString("N"), curvePoints, curveEnds)))
        {
        }

        /// <summary>Initializes a new instance of the <see cref="FixtureFont"/> class.</summary>
        /// <param name="bytes">The independently encoded complete font.</param>
        internal FixtureFont(byte[] bytes)
        {
            var directory = Path.Combine(Path.GetTempPath(), $"rpf-outline-{Guid.NewGuid():N}");
            _ = Directory.CreateDirectory(directory);
            _path = Path.Combine(directory, "fixture.ttf");
            Bytes = bytes;
            File.WriteAllBytes(_path, Bytes);
            FixtureFileLifetime.CreatedPaths.Add(_path);
            Face = new(new Uri(_path));
        }

        /// <summary>Gets the genuine WPF font face.</summary>
        internal GlyphTypeface Face { get; }

        /// <summary>Gets the same complete font bytes used by native and managed adapters.</summary>
        internal byte[] Bytes { get; }
    }
}
