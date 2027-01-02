// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Observes composite placement independently before selecting a supported production subset.</summary>
public sealed partial class OutlineOracleTests
{
    /// <summary>Observes component transforms, flags, metrics and point attachment in design and rendering space.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompositeGoldenPathsMatchNative()
    {
        var goldens = await LoadCompositeGoldens();
        foreach (var (name, fixture) in CompositeCases())
        {
            var font = new FixtureFont(CreateComposite(fixture with { Identity = Guid.NewGuid().ToString("N") }));
            foreach (var size in new double[] { 1, 0x0D, UnitsPerEm })
            {
                var actual = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x03, size, double.NaN));
                var expected = goldens[name];
                await Assert.That(actual.FillRule).IsEqualTo(expected.FillRule);
                await Assert.That(actual.Figures.Count).IsEqualTo(expected.Figures.Count);
                for (var index = 0; index < expected.Figures.Count; index++)
                {
                    await AssertScaledCompositeFigure(actual.Figures[index], expected.Figures[index], (float)size / UnitsPerEm);
                }
            }
        }
    }

    /// <summary>Loads fixed native observations rather than generating expected positions from the fixture encoder.</summary>
    /// <returns>The named native design-space paths.</returns>
    private static async Task<Dictionary<string, PathGeometry>> LoadCompositeGoldens()
    {
        var paths = new Dictionary<string, PathGeometry>(StringComparer.Ordinal);
        foreach (var line in await File.ReadAllLinesAsync(Path.Combine(AppContext.BaseDirectory, "CompositeGoldens.txt")))
        {
            if (line.Length == 0 || line[0] == '#')
            {
                continue;
            }

            var separator = line.IndexOf('|');
            paths.Add(line[..separator], PathGeometry.CreateFromGeometry(Geometry.Parse(line[(separator + 1)..])));
        }

        return paths;
    }

    /// <summary>Checks every observed polygon point against a fixed native design-space golden.</summary>
    /// <param name="actual">The freshly observed native figure.</param>
    /// <param name="expected">The independently stored golden.</param>
    /// <param name="scale">The verified float em scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertScaledCompositeFigure(PathFigure actual, PathFigure expected, float scale)
    {
        await Assert.That(actual.StartPoint).IsEqualTo(ScaleCompositeGolden(expected.StartPoint, scale));
        await Assert.That(actual.IsClosed).IsEqualTo(expected.IsClosed);
        await Assert.That(actual.IsFilled).IsEqualTo(expected.IsFilled);
        var actualPoints = LinePoints(actual);
        var expectedPoints = LinePoints(expected);
        await Assert.That(actualPoints.Count).IsEqualTo(expectedPoints.Count);
        for (var point = 0; point < expectedPoints.Count; point++)
        {
            await Assert.That(actualPoints[point]).IsEqualTo(ScaleCompositeGolden(expectedPoints[point], scale));
        }
    }

    /// <summary>Scales stored native design coordinates with separately rounded float products.</summary>
    /// <param name="point">The stored coordinate.</param>
    /// <param name="scale">The em scale.</param>
    /// <returns>The expected widened native coordinate.</returns>
    private static Point ScaleCompositeGolden(Point point, float scale) => new((float)point.X * scale, (float)point.Y * scale);

    /// <summary>Declares one-change-at-a-time native component experiments.</summary>
    /// <returns>The named complete-font controls.</returns>
    private static List<(string Name, CompositeFixture Fixture)> CompositeCases()
    {
        var cases = new List<(string Name, CompositeFixture Fixture)>();
        AddCompositeCase(cases, "identity_xy", new(0x03, 1, 1, 0x03, []));
        AddCompositeCase(cases, "half_default", new(0x03, 1, 1, 0x03, [0x2000]));
        AddCompositeCase(cases, "half_scaled", new(0x0803, 1, 1, 0x03, [0x2000]));
        AddCompositeCase(cases, "half_unscaled", new(0x1003, 1, 1, 0x03, [0x2000]));
        AddCompositeCase(cases, "half_both_flags", new(0x1803, 1, 1, 0x03, [0x2000]));
        AddCompositeCase(cases, "round_half_positive", new(0x0807, 1, 1, 0x03, [0x2000]));
        AddCompositeCase(cases, "round_half_negative", new(0x0807, 1, -1, -0x03, [0x2000]));
        AddCompositeCase(cases, "round_threequarter_positive", new(0x0807, 1, 1, 0x03, [0x3000]));
        AddCompositeCase(cases, "thirdish", new(0x0803, 1, 1, 0x03, [0x1555]));
        AddCompositeCase(cases, "two_axis", new(0x0803, 1, 1, 0x03, [0x1555, 0x3555]));
        AddCompositeCase(cases, "shear", new(0x0803, 1, 1, 0x03, [0x3000, 0x1555, -0x0CCD, 0x5000]));
        AddCompositeCase(cases, "reflection", new(0x0803, 1, 1, 0x03, [-0x4000, 0, 0, 0x4000]));
        AddCompositeCase(cases, "rotation", new(0x0803, 1, 1, 0x03, [0, 0x4000, -0x4000, 0]));
        AddCompositeCase(cases, "dominant_cross", new(0x0803, 1, 1, 0x03, [0x1000, 0x6000, 0x5000, 0x2000]));
        AddCompositeCase(cases, "equal_cross", new(0x0803, 1, 1, 0x03, [0x2000, 0x2000, 0x2000, 0x2000]));
        AddCompositeCase(cases, "negative_half_scaled", new(0x0803, 1, 1, 0x03, [-0x2000]));
        AddCompositeCase(cases, "positive_transform_tie", new(0x03, 1, 0, 0, [0x0080]));
        AddCompositeCase(cases, "negative_transform_tie", new(0x03, 1, 0, 0, [-0x0080]));
        AddCompositeCase(cases, "positive_offset_tie", new(0x0803, 1, 1, 0x03, [0x0080]));
        AddCompositeCase(cases, "negative_offset_tie", new(0x0803, 1, -1, -0x03, [0x0080]));
        AddCompositeCase(cases, "use_metrics", new(0x0203, 1, 1, 0x03, []));
        AddCompositeCase(cases, "use_metrics_half", new(0x0A03, 1, 1, 0x03, [0x2000]));
        AddCompositeCase(cases, "use_metrics_thirdish", new(0x0A03, 1, 1, 0x03, [0x1555]));
        AddCompositeCase(cases, "real_attach_identity", new(1, 1, 1, 0, []));
        AddCompositeCase(cases, "real_attach_half", new(1, 1, 1, 0x02, [0x2000]));
        AddCompositeCase(cases, "real_attach_matrix", new(1, 1, 1, 0x02, [0x3000, 0x1555, -0x0CCD, 0x5000]));
        for (var phantom = 0x03; phantom <= 0x06; phantom++)
        {
            AddCompositeCase(cases, string.Create(System.Globalization.CultureInfo.InvariantCulture, $"child_phantom_{phantom}"), new(1, 1, 1, phantom, []));
        }

        AddCompositeCase(cases, "current_component_point_3", new(1, 1, 0x03, 0, []));
        AddCompositeCase(cases, "current_component_point_4", new(1, 1, 0x04, 0, []));
        for (var phantom = 0x06; phantom <= 0x09; phantom++)
        {
            AddCompositeCase(cases, string.Create(System.Globalization.CultureInfo.InvariantCulture, $"parent_final_phantom_{phantom}"), new(1, 1, phantom, 0, []));
        }

        CompositeGlyph inner = new(new(0x10, 1, 0x97, 0xC9), [new(0x0803, 1, 1, 0x03, [0x1555])]);
        CompositeGlyph outer = new(new(-0xFCE, -0x1000, 0x1000, 0x1000), [new(0x03, 1, -0x1000, 0, []), new(0x0803, 0x04, -1, -0x03, [0x1555])]);
        cases.Add(("nested_thirdish", new(new Dictionary<int, CompositeGlyph> { [0x03] = outer, [0x04] = inner }, VerticalMetrics: true)));
        AddCompositeTieCase(cases, "point_tie_positive", [0x0080]);
        AddCompositeTieCase(cases, "point_tie_negative", [-0x0080]);
        AddCompositeTieCase(cases, "combined_product_tie", [0x0080, 0x0080, 0x0080, 0x0080]);
        CompositeGlyph bothMetrics = new(new(-0xFCE, 0, 0x1C3, 0x258), [new(0x0203, 1, -0x1000, 0, []), new(0x0A03, 1, 1, 0x03, [0x2000])]);
        cases.Add(("both_use_metrics", new(new Dictionary<int, CompositeGlyph> { [0x03] = bothMetrics }, VerticalMetrics: true)));
        return cases;
    }

    /// <summary>Distinguishes point-product rounding from separately rounded products using odd coordinates.</summary>
    /// <param name="cases">The named experiment list.</param>
    /// <param name="name">The independently controlled transform case.</param>
    /// <param name="matrix">The raw coefficients.</param>
    private static void AddCompositeTieCase(List<(string Name, CompositeFixture Fixture)> cases, string name, short[] matrix)
    {
        CompositeComponent anchor = new(0x03, 1, -0x1000, 0, []);
        CompositeGlyph root = new(new(-0xFCD, -0x1000, 0x1000, 0x1000), [anchor, new(0x03, 1, 0, 0, matrix)]);
        FontPoint[] points = [new(0x33, 1, true), new(0x1C3, 0x03, true), new(0x35, 0x259, true)];
        cases.Add((name, new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, LeafPoints: points, VerticalMetrics: true)));
    }

    /// <summary>Adds a fixed left anchor so horizontal placement is observable independently from root bearing correction.</summary>
    /// <param name="cases">The named experiment list.</param>
    /// <param name="name">The independently controlled policy.</param>
    /// <param name="target">The component under observation.</param>
    private static void AddCompositeCase(List<(string Name, CompositeFixture Fixture)> cases, string name, CompositeComponent target)
    {
        CompositeComponent anchor = new(0x03, 1, -0x1000, 0, []);
        CompositeGlyph root = new(new(-0xFCE, -0x1000, 0x1000, 0x1000), [anchor, target]);
        cases.Add((name, new(new Dictionary<int, CompositeGlyph> { [0x03] = root }, VerticalMetrics: true)));
    }
}
