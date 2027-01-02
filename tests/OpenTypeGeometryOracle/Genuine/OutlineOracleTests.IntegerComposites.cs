// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Tests exact integral transforms without extrapolating fractional native quantization.</summary>
public sealed partial class OutlineOracleTests
{
    /// <summary>Compares integral affine assembly with native polygon, curve and attachment geometry.</summary>
    /// <param name="units">The independently varied design scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(16)]
    [Arguments(1000)]
    [Arguments(2048)]
    [Arguments(16_384)]
    public async Task IntegerCompositeAssemblyMatchesNative(int units)
    {
        var caseIndex = 0;
        foreach (var fixture in IntegerCompositeCases())
        {
            var font = new FixtureFont(CreateComposite(fixture with { Units = units, Identity = Guid.NewGuid().ToString("N") }));
            var graph = OpenTypeGlyphGraph.Read(font.Bytes, 0x03, new(0x10, 0x1000, 0x1000, 0, 0x10));
            var outline = OpenTypeGlyphOutline.Create(graph, new(0x10000, 0x1000, 0x10000, 0x1000, 0x10));
            var origin = fixture.Glyphs[0x03].Bounds.MinimumX - IntegerFixtureBearing(fixture);
            foreach (var size in RenderingSizes(units))
            {
                var context = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Integral fixture {caseIndex}, units {units}, size {size:R}.");
                var native = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x03, size, double.NaN));
                var managed = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(font.Bytes, 0x03, size, new(0x10, 0x1000, 0x1000, 0, 0x10), new(0x10000, 0x1000, 0x10000, 0x1000, 0x10)));
                await Assert.That(native.Figures.Count).IsEqualTo(outline.Contours.Count).Because(context);
                await Assert.That(managed.Figures.Count).IsEqualTo(native.Figures.Count).Because(context);
                for (var index = 0; index < outline.Contours.Count; index++)
                {
                    await AssertIntegerFigure(native.Figures[index], PredictAssembledContour(outline.Contours[index], origin, (float)size / units), context);
                    var expected = new List<CurveCommand> { new(false, default, default, native.Figures[index].StartPoint) };
                    expected.AddRange(NativeCommands(native.Figures[index]));
                    await AssertIntegerFigure(managed.Figures[index], expected, context);
                }
            }

            caseIndex++;
        }
    }

    /// <summary>Checks exact native command order with fixture diagnostics on every assertion.</summary>
    /// <param name="native">The native figure.</param>
    /// <param name="expected">The independent mathematical prediction.</param>
    /// <param name="context">The controlled fixture identity.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertIntegerFigure(PathFigure native, List<CurveCommand> expected, string context)
    {
        await Assert.That(native.StartPoint).IsEqualTo(expected[0].End).Because(context);
        await Assert.That(native.IsClosed).IsTrue().Because(context);
        var commands = NativeCommands(native);
        await Assert.That(commands.Count).IsEqualTo(expected.Count - 1).Because(context);
        for (var index = 0; index < commands.Count; index++)
        {
            await Assert.That(commands[index]).IsEqualTo(expected[index + 1]).Because(context);
        }
    }

    /// <summary>Enumerates every representable integer coefficient combination and selected nested arrangements.</summary>
    /// <returns>The independent complete-font controls.</returns>
    private static List<CompositeFixture> IntegerCompositeCases()
    {
        var cases = new List<CompositeFixture>();
        for (var code = 0; code < 0x100; code++)
        {
            short[] matrix =
            [
                checked((short)(((code & 0x03) - 0x02) * 0x4000)),
                checked((short)((((code >> 0x02) & 0x03) - 0x02) * 0x4000)),
                checked((short)((((code >> 0x04) & 0x03) - 0x02) * 0x4000)),
                checked((short)((((code >> 0x06) & 0x03) - 0x02) * 0x4000)),
            ];
            var horizontal = (cases.Count & 1) == 0 ? -0x11 : 0x13;
            var vertical = (cases.Count & 0x02) == 0 ? 0x17 : -0x1D;
            AddIntegerPlacement(cases, matrix, horizontal, vertical);
            if (matrix[1] == 0 && matrix[0x02] == 0)
            {
                AddIntegerPlacement(cases, [matrix[0], matrix[0x03]], horizontal, vertical);
                if (matrix[0] == matrix[0x03])
                {
                    AddIntegerPlacement(cases, [matrix[0]], horizontal, vertical);
                }
            }
        }

        AddNestedIntegerCases(cases);
        AddIntegerAttachmentCases(cases);
        AddOffCurveIntegerCases(cases);
        AddIntegerBoundaryCases(cases);
        return cases;
    }

    /// <summary>Adds inclusive product/transformed-coordinate limits on both axes.</summary>
    /// <param name="cases">The independent fixture collection.</param>
    private static void AddIntegerBoundaryCases(List<CompositeFixture> cases)
    {
        FontPoint[][] leaves =
        [
            [new(0x4000, 0, true), new(0x3FFF, 0, true), new(0x4000, 1, true)],
            [new(0, -0x7FFF, true), new(0, -0x7FFE, true), new(1, -0x7FFF, true)],
            [new(0, 0x4000, true), new(1, 0x3FFF, true), new(1, 0x4000, true)],
            [new(0x7FFF, 0, true), new(0x7FFE, 0, true), new(0x7FFF, 1, true)],
        ];
        short[][] matrices = [[short.MinValue, 0, 0, 0x4000], [0, 0x4000, -0x4000, 0], [0x4000, 0, 0, short.MinValue], [0, 0x4000, -0x4000, 0]];
        for (var index = 0; index < leaves.Length; index++)
        {
            var placed = TransformIntegerPoints(leaves[index], matrices[index], 0, 0);
            var bounds = PointBounds(placed);
            CompositeGlyph root = new(bounds, [new(0x03, 1, 0, 0, matrices[index])]);
            cases.Add(new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: leaves[index], Bearings: new Dictionary<int, short> { [0x03] = bounds.MinimumX }));
        }
    }

    /// <summary>Uses the independently assigned root bearing in boundary fixtures.</summary>
    /// <param name="fixture">The complete fixture controls.</param>
    /// <returns>The independently declared root horizontal bearing.</returns>
    private static int IntegerFixtureBearing(CompositeFixture fixture)
        => fixture.Bearings is { } bearings && bearings.TryGetValue(0x03, out var bearing) ? bearing : 0x19;

    /// <summary>Adds one independently transformed leaf using unscaled integer placement.</summary>
    /// <param name="cases">The controlled fixture collection.</param>
    /// <param name="matrix">The independent raw matrix.</param>
    /// <param name="horizontal">The unscaled x offset.</param>
    /// <param name="vertical">The unscaled y offset.</param>
    private static void AddIntegerPlacement(List<CompositeFixture> cases, short[] matrix, int horizontal, int vertical)
    {
        var leaf = (ushort)(1 + (cases.Count & 1));
        var placed = TransformIntegerPoints(LeafPoints(leaf), matrix, horizontal, vertical);
        var flags = (cases.Count & 0x03) switch { 0 => (ushort)0x02, 1 => (ushort)0x03, 0x02 => (ushort)0x1006, _ => (ushort)0x1007 };
        cases.Add(IdentityRoot(new(flags, leaf, horizontal, vertical, matrix), placed));
    }

    /// <summary>Adds nested transforms whose independent products remain well inside the signed-word domain.</summary>
    /// <param name="cases">The independent fixture collection.</param>
    private static void AddNestedIntegerCases(List<CompositeFixture> cases)
    {
        uint seed = 0x12345678;
        for (var index = 0; index < 0x40; index++)
        {
            var innerMatrix = NextIntegerMatrix(ref seed);
            var outerMatrix = NextIntegerMatrix(ref seed);
            var first = TransformIntegerPoints(LeafPoints(1), innerMatrix, 0x31, -0x39);
            var second = TransformIntegerPoints(LeafPoints(0x02), innerMatrix, -0x41, 0x49);
            FontPoint[] points = [.. first, .. second];
            CompositeGlyph inner = new(PointBounds(points), [new(0x03, 1, 0x31, -0x39, innerMatrix), new(0x03, 0x02, -0x41, 0x49, innerMatrix)]);
            cases.Add(IdentityRoot(new(0x1003, 0x04, -0x59, 0x61, outerMatrix), TransformIntegerPoints(points, outerMatrix, -0x59, 0x61), inner));
        }
    }

    /// <summary>Tests polygon and quadratic ordinary-point alignment after rotations, reflections and shears.</summary>
    /// <param name="cases">The independent fixture collection.</param>
    private static void AddIntegerAttachmentCases(List<CompositeFixture> cases)
    {
        short[][] matrices =
        [
            [0x4000, 0, 0, 0x4000], [-0x4000, 0, 0, 0x4000], [0x4000, 0, 0, -0x4000], [-0x4000, 0, 0, -0x4000],
            [0, 0x4000, 0x4000, 0], [0, -0x4000, 0x4000, 0], [0, 0x4000, -0x4000, 0], [0, -0x4000, -0x4000, 0],
            [0x4000, 0x4000, 0, 0x4000], [short.MinValue, 0, 0, short.MinValue],
        ];
        var anchor = Translate(LeafPoints(1), -0x1000, 0);
        foreach (var matrix in matrices)
        {
            for (ushort leaf = 1; leaf <= 0x02; leaf++)
            {
                var transformed = TransformIntegerPoints(LeafPoints(leaf), matrix, 0, 0);
                for (var parent = 0; parent < anchor.Length; parent++)
                {
                    for (var child = 0; child < transformed.Length; child++)
                    {
                        var horizontal = anchor[parent].X - transformed[child].X;
                        var vertical = anchor[parent].Y - transformed[child].Y;
                        var flags = ((parent + child) & 0x03) switch { 0 => (ushort)0, 1 => (ushort)1, 0x02 => (ushort)0x1004, _ => (ushort)0x1005 };
                        cases.Add(IdentityRoot(new(flags, leaf, parent, child, matrix), Translate(transformed, horizontal, vertical)));
                    }
                }
            }
        }
    }

    /// <summary>Checks implied points and closure after integer transforms of all-off-curve components.</summary>
    /// <param name="cases">The independent fixture collection.</param>
    private static void AddOffCurveIntegerCases(List<CompositeFixture> cases)
    {
        uint seed = 0x76543210;
        FontPoint[] leaf = [new(0x32, 0, false), new(0x1C2, 0, false), new(0x32, 0x258, false)];
        for (var index = 0; index < 0x10; index++)
        {
            var matrix = NextIntegerMatrix(ref seed);
            var placed = TransformIntegerPoints(leaf, matrix, -0x31, 0x39);
            var fixture = IdentityRoot(new(0x1003, 1, -0x31, 0x39, matrix), placed);
            cases.Add(fixture with { LeafPoints = leaf });
        }
    }

    /// <summary>Applies integer coefficients directly to independently declared fixture points.</summary>
    /// <param name="points">The raw fixture points.</param>
    /// <param name="matrix">The zero/one/two/four coefficient SFNT layout.</param>
    /// <param name="horizontal">The unscaled x offset.</param>
    /// <param name="vertical">The unscaled y offset.</param>
    /// <returns>The exact integer control points for fixture bounds.</returns>
    private static FontPoint[] TransformIntegerPoints(FontPoint[] points, short[] matrix, int horizontal, int vertical)
    {
        var first = matrix.Length == 0 ? 1 : matrix[0] / 0x4000;
        var second = matrix.Length == 0x04 ? matrix[1] / 0x4000 : 0;
        var third = matrix.Length == 0x04 ? matrix[0x02] / 0x4000 : 0;
        var fourth = matrix.Length switch { 0 => 1, 1 => first, 0x02 => matrix[1] / 0x4000, _ => matrix[0x03] / 0x4000 };
        var output = new FontPoint[points.Length];
        for (var index = 0; index < points.Length; index++)
        {
            var point = points[index];
            output[index] = new((point.X * first) + (point.Y * third) + horizontal, (point.X * second) + (point.Y * fourth) + vertical, point.OnCurve);
        }

        return output;
    }

    /// <summary>Selects raw coefficients from a deterministic nonsecurity sequence.</summary>
    /// <param name="seed">The fixture sequence state.</param>
    /// <returns>Four exactly integral F2DOT14 coefficients.</returns>
    private static short[] NextIntegerMatrix(ref uint seed)
    {
        var matrix = new short[0x04];
        for (var index = 0; index < matrix.Length; index++)
        {
            matrix[index] = checked((short)(((NextCoordinate(ref seed) & 0x03) - 0x02) * 0x4000));
        }

        return matrix;
    }
}
