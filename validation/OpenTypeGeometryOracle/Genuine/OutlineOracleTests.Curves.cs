// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Tests an empirical float quadratic predictor independently from production geometry code.</summary>
public sealed partial class OutlineOracleTests
{
    /// <summary>The fixed randomized fixture count per design scale.</summary>
    private const int RandomCurveCount = 64;

    /// <summary>The independently rounded float third.</summary>
    private const float CubicThird = 1F / 0x03;

    /// <summary>The complementary float coefficient rather than rounded two divided by three.</summary>
    private const float CubicComplement = 1F - CubicThird;

    /// <summary>The midpoint divisor.</summary>
    private const float MidpointDivisor = 2F;

    /// <summary>The nonbinary fractional rendering size.</summary>
    private const double SmallRenderingSize = 0.1;

    /// <summary>The exactly representable fractional rendering size.</summary>
    private const double FractionalRenderingSize = 17.25;

    /// <summary>Checks explicit and implied curve commands across signs, closures and float scales.</summary>
    /// <param name="units">The independently varied font design scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(16)]
    [Arguments(1000)]
    [Arguments(2048)]
    [Arguments(16_384)]
    public async Task EmpiricalFloatCurvePredictionMatchesNative(int units)
    {
        uint seed = 0x5F3759DF;
        var cases = CurveCases();
        for (var index = 0; index < RandomCurveCount; index++)
        {
            cases.Add([
                new(NextCoordinate(ref seed), NextCoordinate(ref seed), true),
                new(NextCoordinate(ref seed), NextCoordinate(ref seed), false),
                new(NextCoordinate(ref seed), NextCoordinate(ref seed), true),
            ]);
        }

        double[] sizes = [0.1, 1, 0x0D, 17.25, units, 16_777_215, 16_777_217];
        foreach (var points in cases)
        {
            var font = new FixtureFont(units: units, curvePoints: points);
            var origin = CurveOrigin(points);
            foreach (var size in sizes)
            {
                var actual = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x02, size, double.NaN));
                await AssertManagedGeometry(font.Bytes, actual, size, origin, points);
                var expected = PredictCurve(points, (float)size / units, origin);
                await Assert.That(actual.Figures.Count).IsEqualTo(expected.Count == 0 ? 0 : 1);
                if (expected.Count == 0)
                {
                    continue;
                }

                var figure = actual.Figures[0];
                await Assert.That(figure.StartPoint).IsEqualTo(expected[0].End);
                await Assert.That(figure.IsClosed).IsTrue();
                var commands = NativeCommands(figure);
                await Assert.That(commands.Count).IsEqualTo(expected.Count - 1);
                for (var command = 0; command < commands.Count; command++)
                {
                    await Assert.That(commands[command]).IsEqualTo(expected[command + 1]);
                }
            }
        }
    }

    /// <summary>Checks a single glyph origin across mixed retained and omitted contours.</summary>
    /// <param name="units">The independently varied font design scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(16)]
    [Arguments(1000)]
    [Arguments(2048)]
    [Arguments(16_384)]
    public async Task EmpiricalMultiContourPredictionMatchesNative(int units)
    {
        foreach (var contours in MultiContourCases())
        {
            var points = new List<FontPoint>();
            var ends = new List<ushort>();
            foreach (var contour in contours)
            {
                points.AddRange(contour);
                ends.Add(checked((ushort)(points.Count - 1)));
            }

            var raw = points.ToArray();
            var font = new FixtureFont(units: units, curvePoints: raw, curveEnds: ends.ToArray());
            var origin = CurveOrigin(raw);
            foreach (var size in RenderingSizes(units))
            {
                var path = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x02, size, 0));
                await AssertManagedGeometry(font.Bytes, path, size, origin, raw);
                var expected = new List<List<CurveCommand>>();
                foreach (var contour in contours)
                {
                    var prediction = PredictCurve(contour, (float)size / units, origin);
                    if (prediction.Count != 0)
                    {
                        expected.Add(prediction);
                    }
                }

                await Assert.That(path.Figures.Count).IsEqualTo(expected.Count);
                for (var figure = 0; figure < expected.Count; figure++)
                {
                    await AssertPredictedFigure(path.Figures[figure], expected[figure]);
                }
            }
        }
    }

    /// <summary>Pins the native distinction between overflowed initial and intermediate implied points.</summary>
    /// <param name="lastOnCurve">Whether the last raw point is explicit on-curve.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task NativeWrappedInitialAndIntermediateMidpointsDiffer(bool lastOnCurve)
    {
        FontPoint[] points = [new(short.MinValue, 0, false), new(-1, 0x101, false), new(0x7FFE, 0x201, lastOnCurve)];
        var font = new FixtureFont(curvePoints: points);
        var path = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x02, UnitsPerEm, 0));
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        var figure = path.Figures[0];
        await Assert.That(figure.StartPoint.X).IsEqualTo(lastOnCurve ? 0x30 : -0x7FCF);
        var commands = NativeCommands(figure);
        const double intermediateHorizontal = -16334.5;
        const double intermediateVertical = -128.5;
        await Assert.That(commands[0].End.X).IsEqualTo(intermediateHorizontal);
        await Assert.That(commands[0].End.Y).IsEqualTo(intermediateVertical);
    }

    /// <summary>Declares independent signed, degenerate and implied-point contour arrangements.</summary>
    /// <returns>The self-authored contour arrays.</returns>
    private static List<FontPoint[]> CurveCases() =>
    [
        [new(0x32, 0, true), new(0xFB, 0x1F5, false), new(0x1C3, 0, true)],
        [new(-0x32, -0x11, true), new(-0xFB, -0x1F5, false), new(-0x1C3, -0x39, true)],
        [new(0x11, -0x39, true), new(-0xFB, 0x1F5, false), new(0x1C3, -0x11, true)],
        [new(0x32, 0x11, false), new(0xFB, 0x1F5, false), new(0x1C3, 0x39, true)],
        [new(0x32, 0x11, true), new(0xFB, 0x1F5, false), new(0x1C3, 0x39, false)],
        [new(-0x32, -0x11, false), new(0xFB, 0x1F5, false), new(0x1C3, 0x39, false)],
        [new(-0x32, -0x11, false)],
        [new(-0x32, -0x11, false), new(0xFB, 0x1F5, false)],
        [new(0, 0, true), new(0, 0, false), new(0, 0, true)],
        [new(0x4000, -0x4000, true), new(0x4001, -0x4001, false), new(0x4002, -0x4002, true)],
        [new(-0x4000, 0x4000, true), new(-0x4001, 0x4001, false), new(-0x4002, 0x4002, true)],
        [new(1, 1, false), new(0xFF, 0x1FF, true), new(-0x101, -0x201, false), new(0x101, -0x201, false)],
        [new(short.MinValue, short.MinValue, true), new(-1, -1, false), new(0x7FFE, 0x7FFE, true)],
        [new(short.MaxValue, short.MaxValue, true), new(0, 0, false), new(-0x7FFF, -0x7FFF, true)],
        [new(short.MaxValue, short.MinValue, true), new(0, -1, false), new(-0x7FFF, 0x7FFE, true)],
    ];

    /// <summary>Predicts native float-scaled contour commands without invoking production readers.</summary>
    /// <param name="source">The independently declared raw contour.</param>
    /// <param name="scale">The native float em scale.</param>
    /// <param name="origin">The independently computed glyph-wide horizontal origin.</param>
    /// <returns>A begin record followed by explicit line/cubic commands.</returns>
    private static List<CurveCommand> PredictCurve(FontPoint[] source, float scale, int origin)
    {
        if (source.Length == 1)
        {
            return [];
        }

        var points = DesignCurve(source);

        var start = points[0];
        var index = 1;
        var end = points.Length;
        if (!source[0].OnCurve)
        {
            start = source[^1].OnCurve ? points[^1] : Average(points[^1], points[0]);
            index = 0;
            end = source[^1].OnCurve ? points.Length - 1 : points.Length;
        }

        var commands = new List<CurveCommand> { new(false, default, default, Widen(ScalePoint(start, origin, scale))) };
        var previous = start;
        FloatPoint? control = null;
        for (; index < end; index++)
        {
            if (source[index].OnCurve)
            {
                AddPredicted(commands, previous, control, points[index], origin, scale);
                previous = points[index];
                control = null;
            }
            else
            {
                if (control.HasValue)
                {
                    var midpoint = Average(control.Value, points[index]);
                    AddPredicted(commands, previous, control, midpoint, origin, scale);
                    previous = midpoint;
                }

                control = points[index];
            }
        }

        if (control.HasValue)
        {
            AddPredicted(commands, previous, control, start, origin, scale);
        }

        return commands;
    }

    /// <summary>Computes the independent glyph-wide horizontal origin.</summary>
    /// <param name="points">Every raw point in the glyph.</param>
    /// <returns>The raw minimum minus the glyph-two side bearing.</returns>
    private static int CurveOrigin(FontPoint[] points)
    {
        var minimum = points[0].X;
        foreach (var point in points)
        {
            minimum = Math.Min(minimum, point.X);
        }

        return minimum - 0x32;
    }

    /// <summary>Compares every native figure command against the independent prediction.</summary>
    /// <param name="figure">The native figure.</param>
    /// <param name="expected">The predicted begin and segment commands.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertPredictedFigure(PathFigure figure, List<CurveCommand> expected)
    {
        await Assert.That(figure.StartPoint).IsEqualTo(expected[0].End);
        await Assert.That(figure.IsClosed).IsTrue();
        var commands = NativeCommands(figure);
        await Assert.That(commands.Count).IsEqualTo(expected.Count - 1);
        for (var command = 0; command < commands.Count; command++)
        {
            await Assert.That(commands[command]).IsEqualTo(expected[command + 1]);
        }
    }

    /// <summary>Compares actual production adapter coordinates with native output, including explicit range rejection.</summary>
    /// <param name="bytes">The identical complete font used by the native face.</param>
    /// <param name="native">The observed native path.</param>
    /// <param name="size">The native rendering size.</param>
    /// <param name="origin">The independently computed metric origin.</param>
    /// <param name="points">All raw glyph points.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertManagedGeometry(byte[] bytes, PathGeometry native, double size, int origin, FontPoint[] points)
    {
        var limits = new OpenTypeGlyphGraph.ReadLimits(1, points.Length, 0, 0, 0);
        foreach (var point in points)
        {
            var corrected = point.X - origin;
            if (corrected is < short.MinValue or > short.MaxValue)
            {
                await Assert.That(() => OpenTypeSimpleGlyphGeometry.Read(bytes, 0x02, size, limits)).Throws<NotSupportedException>();
                return;
            }
        }

        var geometry = OpenTypeSimpleGlyphGeometry.Read(bytes, 0x02, size, limits);
        await Assert.That(geometry.IsFrozen).IsTrue();
        var managed = PathGeometry.CreateFromGeometry(geometry);
        await Assert.That(managed.FillRule).IsEqualTo(native.FillRule);
        await Assert.That(managed.Figures.Count).IsEqualTo(native.Figures.Count);
        for (var index = 0; index < native.Figures.Count; index++)
        {
            var expected = native.Figures[index];
            var actual = managed.Figures[index];
            await Assert.That(actual.StartPoint).IsEqualTo(expected.StartPoint);
            await Assert.That(actual.IsClosed).IsEqualTo(expected.IsClosed);
            await Assert.That(actual.IsFilled).IsEqualTo(expected.IsFilled);
            var expectedCommands = NativeCommands(expected);
            var actualCommands = NativeCommands(actual);
            await Assert.That(actualCommands.Count).IsEqualTo(expectedCommands.Count);
            for (var command = 0; command < expectedCommands.Count; command++)
            {
                await Assert.That(actualCommands[command]).IsEqualTo(expectedCommands[command]);
            }
        }
    }

    /// <summary>Declares mixed contours with a global minimum outside the first retained figure.</summary>
    /// <returns>The independent multi-contour raw point arrays.</returns>
    private static FontPoint[][][] MultiContourCases() =>
    [
        [
            [new(0x32, 0, true), new(0xFB, 0x1F5, false), new(0x1C3, 0, true)],
            [new(-0x401, -0x101, false), new(-0x201, 0x301, false), new(-0x101, -0x301, false)],
        ],
        [
            [new(-0x801, 0x101, true)],
            [new(0x32, 0, false), new(0xFB, 0x1F5, true), new(0x1C3, 0, false)],
            [new(-0x401, -0x101, false)],
        ],
        [
            [new(-0x401, -0x101, false), new(-0x201, 0x301, false)],
            [new(0x32, 0, false), new(0xFB, 0x1F5, true), new(0x1C3, 0, false), new(0x1FF, -0x101, true)],
        ],
    ];

    /// <summary>Varies fractional rendering sizes and adjacent float integer boundaries.</summary>
    /// <param name="units">The independently varied design scale.</param>
    /// <returns>The rendering sizes.</returns>
    private static double[] RenderingSizes(int units) => [SmallRenderingSize, 1, 0x0D, FractionalRenderingSize, units, 0xFFFFFF, 0x1000001];

    /// <summary>Tests separately rounded weighted products using complementary float thirds.</summary>
    /// <param name="commands">The predicted commands.</param>
    /// <param name="previous">The previous on-curve point.</param>
    /// <param name="control">The optional quadratic control.</param>
    /// <param name="end">The segment endpoint.</param>
    /// <param name="origin">The horizontal origin applied after implied-point creation.</param>
    /// <param name="scale">The em scale applied after implied-point creation.</param>
    private static void AddPredicted(List<CurveCommand> commands, FloatPoint previous, FloatPoint? control, FloatPoint end, int origin, float scale)
    {
        previous = ScalePoint(previous, origin, scale);
        end = ScalePoint(end, origin, scale);
        if (control is not { } quadratic)
        {
            commands.Add(new(false, default, default, Widen(end)));
            return;
        }

        quadratic = ScalePoint(quadratic, origin, scale);
        var first = new FloatPoint((previous.X * CubicThird) + (quadratic.X * CubicComplement), (previous.Y * CubicThird) + (quadratic.Y * CubicComplement));
        var second = new FloatPoint((end.X * CubicThird) + (quadratic.X * CubicComplement), (end.Y * CubicThird) + (quadratic.Y * CubicComplement));
        commands.Add(new(true, Widen(first), Widen(second), Widen(end)));
    }

    /// <summary>Computes an exact half-unit midpoint before coordinate scaling.</summary>
    /// <param name="first">The first control.</param>
    /// <param name="second">The second control.</param>
    /// <returns>The predicted implied point.</returns>
    private static FloatPoint Average(FloatPoint first, FloatPoint second) => new((first.X + second.X) / MidpointDivisor, (first.Y + second.Y) / MidpointDivisor);

    /// <summary>Widens stored floats without further arithmetic.</summary>
    /// <param name="point">The predicted float point.</param>
    /// <returns>The geometry coordinate.</returns>
    private static Point Widen(FloatPoint point) => new(point.X, point.Y);

    /// <summary>Expands native line and cubic batches without approximation.</summary>
    /// <param name="figure">The native figure.</param>
    /// <returns>The exact native command records.</returns>
    private static List<CurveCommand> NativeCommands(PathFigure figure)
    {
        var commands = new List<CurveCommand>();
        foreach (var segment in figure.Segments)
        {
            if (segment is LineSegment line)
            {
                commands.Add(new(false, default, default, line.Point));
            }
            else if (segment is PolyLineSegment lines)
            {
                foreach (var point in lines.Points)
                {
                    commands.Add(new(false, default, default, point));
                }
            }
            else if (segment is BezierSegment cubic)
            {
                commands.Add(new(true, cubic.Point1, cubic.Point2, cubic.Point3));
            }
            else if (segment is PolyBezierSegment cubics)
            {
                for (var index = 0; index < cubics.Points.Count; index += 0x03)
                {
                    commands.Add(new(true, cubics.Points[index], cubics.Points[index + 1], cubics.Points[index + 0x02]));
                }
            }
            else
            {
                throw new InvalidOperationException("Native outline emitted an unexpected segment type.");
            }
        }

        return commands;
    }

    /// <summary>Stores exact raw design points before contour interpretation and origin correction.</summary>
    /// <param name="source">The raw points.</param>
    /// <returns>The raw design points with baseline y orientation.</returns>
    private static FloatPoint[] DesignCurve(FontPoint[] source)
    {
        var points = new FloatPoint[source.Length];
        for (var position = 0; position < points.Length; position++)
        {
            points[position] = new(source[position].X, -source[position].Y);
        }

        return points;
    }

    /// <summary>Scales raw and implied design points before weighted cubic conversion.</summary>
    /// <param name="point">The design point.</param>
    /// <param name="origin">The horizontal metric origin.</param>
    /// <param name="scale">The em scale.</param>
    /// <returns>The float rendering coordinate.</returns>
    private static FloatPoint ScalePoint(FloatPoint point, int origin, float scale)
    {
        var horizontal = point.X - origin;
        if (horizontal >= 0x8000)
        {
            horizontal -= 0x10000;
        }

        return new(horizontal * scale, point.Y * scale);
    }

    /// <summary>Generates deterministic nonsecurity fixture coordinates without platform RNG dependencies.</summary>
    /// <param name="seed">The current linear-congruential sequence state.</param>
    /// <returns>A coordinate in the independently bounded test domain.</returns>
    private static int NextCoordinate(ref uint seed)
    {
        seed = unchecked((seed * 0x0019660D) + 0x3C6EF35F);
        return (int)((seed >> 0x10) & 0x1FFF) - 0x1000;
    }

    /// <summary>Stores independent prediction arithmetic in native precision.</summary>
    /// <param name="X">The horizontal float coordinate.</param>
    /// <param name="Y">The vertical float coordinate.</param>
    private readonly record struct FloatPoint(float X, float Y);

    /// <summary>Canonicalizes native and predicted commands for exact comparisons.</summary>
    /// <param name="Cubic">Whether this is a cubic rather than begin/line.</param>
    /// <param name="First">The first cubic control.</param>
    /// <param name="Second">The second cubic control.</param>
    /// <param name="End">The explicit endpoint.</param>
    private readonly record struct CurveCommand(bool Cubic, Point First, Point Second, Point End);
}
