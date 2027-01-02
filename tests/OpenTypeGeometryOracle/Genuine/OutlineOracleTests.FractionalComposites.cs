// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Compares fractional component products with native glyph outline commands.</summary>
public sealed partial class OutlineOracleTests
{
    /// <summary>Compares visible curves after nested transforms, real-point attachment, and metric selection.</summary>
    /// <param name="units">The independent design scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(16)]
    [Arguments(1000)]
    [Arguments(2048)]
    [Arguments(16_384)]
    public async Task FractionalCompositeAssemblyMatchesNativeCommands(int units)
    {
        foreach (var (label, fixture, figureCount) in FractionalCompositeCases())
        {
            var font = new FixtureFont(CreateComposite(fixture with { Units = units, Identity = Guid.NewGuid().ToString("N") }));
            foreach (var size in RenderingSizes(units))
            {
                var context = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Fractional component {label} with {units} units at {size:R}.");
                var native = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x03, size, double.NaN));
                var managed = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(font.Bytes, 0x03, size, new(0x10, 0x100, 0x10, 0, 0x10)));
                await Assert.That(native.Figures.Count).IsEqualTo(figureCount).Because(context);
                await Assert.That(managed.Figures.Count).IsEqualTo(figureCount).Because(context);
                await Assert.That(managed.FillRule).IsEqualTo(native.FillRule).Because(context);
                for (var index = 0; index < native.Figures.Count; index++)
                {
                    var expected = new List<CurveCommand> { new(false, default, default, native.Figures[index].StartPoint) };
                    expected.AddRange(NativeCommands(native.Figures[index]));
                    await AssertIntegerFigure(managed.Figures[index], expected, context);
                    await Assert.That(managed.Figures[index].IsFilled).IsEqualTo(native.Figures[index].IsFilled).Because(context);
                }
            }
        }
    }

    /// <summary>Pins the native rounding counterexample when fractional products sum to an integer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeRoundsNonintegralProductsBeforeSumming()
    {
        const double nativeStartX = 1.015625;
        var font = new FixtureFont(CreateComposite(FractionalSumFixture(cancel: false) with { Identity = Guid.NewGuid().ToString("N") }));
        var path = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x03, UnitsPerEm, double.NaN));
        await Assert.That(path.Figures.Count).IsEqualTo(1);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(nativeStartX, -0x7F));
        var managed = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(font.Bytes, 0x03, UnitsPerEm, new(0x10, 0x100, 0x10, 0, 0x10)));
        await Assert.That(managed.Figures.Count).IsEqualTo(1);
        await Assert.That(managed.Figures[0].StartPoint).IsEqualTo(path.Figures[0].StartPoint);
    }

    /// <summary>Compares native geometry when a raw product rounds inward to either signed-word endpoint.</summary>
    /// <param name="coordinate">The leaf x coordinate producing the boundary product.</param>
    /// <param name="coefficient">The raw F2DOT14 x scale.</param>
    /// <param name="translatedEndpoint">The expected start x after the inward translation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(31_714, 0x4220, 32_766)]
    [Arguments(-32_408, 0x40B6, -32_767)]
    public async Task NativeRoundsRawProductsToSignedWordEndpoints(int coordinate, int coefficient, int translatedEndpoint)
    {
        var fixture = FractionalBoundaryFixture(coordinate, (short)coefficient) with { Identity = Guid.NewGuid().ToString("N") };
        var font = new FixtureFont(CreateComposite(fixture));
        var native = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x03, UnitsPerEm, double.NaN));
        var managed = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(font.Bytes, 0x03, UnitsPerEm, new(0x10, 0x100, 0x10, 0, 0x10)));
        await Assert.That(native.Figures.Count).IsEqualTo(1);
        await Assert.That(managed.Figures.Count).IsEqualTo(1);
        await Assert.That(native.Figures[0].StartPoint).IsEqualTo(new(translatedEndpoint, 0));
        var expected = new List<CurveCommand> { new(false, default, default, native.Figures[0].StartPoint) };
        expected.AddRange(NativeCommands(native.Figures[0]));
        await AssertIntegerFigure(managed.Figures[0], expected, string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Raw product of {coordinate} and {coefficient}."));
    }

    /// <summary>Pins the native expanded point limit for a fractional composite without metric or singleton flags.</summary>
    /// <param name="overLimit">Whether to exceed the exact point limit by one.</param>
    /// <param name="figureCount">The expected figure count.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 2)]
    [Arguments(true, 0)]
    public async Task FractionalCompositeNativeExpandedPointLimit(bool overLimit, int figureCount)
    {
        var font = new FixtureFont(CreateComposite(FractionalPointLimitFixture(overLimit) with { Identity = Guid.NewGuid().ToString("N") }));
        var path = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x03, UnitsPerEm, double.NaN));
        await Assert.That(path.Figures.Count).IsEqualTo(figureCount);
    }

    /// <summary>Pins native rendering and clearing on either side of the fractional depth boundary.</summary>
    /// <param name="depth">The number of composite edges.</param>
    /// <param name="fractionalAtRoot">Whether the first edge owns the half scale.</param>
    /// <param name="figureCount">The expected figure count.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(20, false, 1)]
    [Arguments(20, true, 1)]
    [Arguments(21, false, 0)]
    [Arguments(21, true, 0)]
    public async Task FractionalCompositeNativeDepthLimit(int depth, bool fractionalAtRoot, int figureCount)
    {
        var font = new FixtureFont(CreateFractionalDepthFont(depth, fractionalAtRoot));
        var path = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x03, UnitsPerEm, double.NaN));
        await Assert.That(path.Figures.Count).IsEqualTo(figureCount);
    }

    /// <summary>Declares native controls with independently calculated bounds.</summary>
    /// <returns>The fixtures with diagnostic labels and visible figure counts.</returns>
    private static List<(string Label, CompositeFixture Fixture, int FigureCount)> FractionalCompositeCases()
    {
        FontPoint[] points = [new(-0x100, -0x80, true), new(0x40, -0x40, false), new(0x80, 0x40, false), new(0x100, 0x140, true), new(0x80, 0x1C0, true)];
        CompositeComponent half = new(0x03, 1, 0x40, -0x40, [0x2000]);
        CompositeGlyph nested = new(new(-0x40, -0x80, 0xC0, 0xA0), [half]);
        CompositeGlyph reused = new(new(-0x5C, 0x18, 0x24, 0xD8), [new(0x1007, 0x04, -0x14, 0x28, [0, 0x1000, -0x1000, 0]), new(1, 0x04, 0x03, 1, [-0x2000, 0, 0, 0x2000])]);
        CompositeGlyph metric = new(new(-0x20, -0xB0, 0xE0, 0x70), [new(0x0203, 0x04, 0x20, -0x30, [])]);
        FontPoint[] singleton = [.. points, new(-0x80, 0xC0, true)];
        CompositeGlyph attachment = new(new(-0x40, -0x80, 0xC0, 0xC0), [half, new(1, 1, 0x05, 0x05, [0x2000, 0, 0, -0x2000])]);
        CompositeGlyph zeroContour = new(nested.Bounds, [new(0x03, 0x05, 0, 0, [0x2000]), half]);
        return
        [
            ("signed half steps at nested edges", FractionalNestedTieFixture(), 1),
            ("reused nested child and attachment", new(new Dictionary<int, CompositeGlyph> { [0x03] = reused, [0x04] = nested }, LeafPoints: points), 0x02),
            ("metric source with fractional descendant", new(new Dictionary<int, CompositeGlyph> { [0x03] = metric, [0x04] = nested }, LeafPoints: points), 1),
            ("singleton used for attachment", new(new Dictionary<int, CompositeGlyph> { [0x03] = attachment }, LeafPoints: singleton) { LeafEnds = [0x04, 0x05] }, 0x02),
            ("present zero-contour component clears the outline", new(new Dictionary<int, CompositeGlyph> { [0x03] = zeroContour }, LeafPoints: points) { EmptyGlyphHasHeader = true }, 0),
        ];
    }
}
