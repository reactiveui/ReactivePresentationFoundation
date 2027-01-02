// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Compares native and managed placement of a composite with multiple singleton contours.</summary>
public sealed partial class OutlineOracleTests
{
    /// <summary>Identity, quarter-turn, reflection with stretch, and collapsed transformations.</summary>
    private static readonly short[][] SingletonMatrices = [[0x4000, 0, 0, 0x4000], [0, 0x4000, -0x4000, 0], [-0x8000, 0, 0, 0x4000], [0, 0, 0, 0]];

    /// <summary>Retains exact native figure commands when a transformed mixed leaf attaches by its omitted point.</summary>
    /// <param name="units">The independent design scale.</param>
    /// <param name="onCurve">Whether the first singleton is on-curve.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(16, true)]
    [Arguments(1000, false)]
    [Arguments(2048, true)]
    [Arguments(16_384, false)]
    public async Task MixedSingletonAttachmentsMatchNativeCommands(int units, bool onCurve)
    {
        foreach (var matrix in SingletonMatrices)
        {
            var fixture = MixedSingletonAttachmentFixture(units, onCurve, matrix);
            var font = new FixtureFont(CreateComposite(fixture));
            foreach (var size in RenderingSizes(units))
            {
                var context = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Singleton attachment with {units} units, size {size:R}, matrix [{string.Join(", ", matrix)}].");
                var native = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(0x03, size, double.NaN));
                var managed = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(font.Bytes, 0x03, size, new(0x10, 0x100, 0x10, 0, 0x10)));
                await Assert.That(native.Figures.Count).IsEqualTo(0x02).Because(context);
                await Assert.That(managed.Figures.Count).IsEqualTo(native.Figures.Count).Because(context);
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

    /// <summary>Builds an attachment to the first of two singleton points surrounding a visible contour.</summary>
    /// <param name="units">The independent design scale.</param>
    /// <param name="onCurve">Whether the first singleton is on-curve.</param>
    /// <param name="matrix">The raw exact integer matrix for the child.</param>
    /// <returns>The independently positioned font fixture.</returns>
    private static CompositeFixture MixedSingletonAttachmentFixture(int units, bool onCurve, short[] matrix)
    {
        var visible = LeafPoints(0x02);
        FontPoint[] mixed = [new(-0x96, -0x32, onCurve), .. visible, new(0x320, 0x309, !onCurve)];
        var anchor = Translate(visible, 0x12C, 0x64);
        var transformed = TransformIntegerPoints(mixed, matrix, 0, 0);
        var attached = Translate(transformed, anchor[1].X - transformed[0].X, anchor[1].Y - transformed[0].Y);
        var glyphs = new Dictionary<int, CompositeGlyph>
        {
            [0x03] = new(PointBounds([.. anchor, .. attached]), [new(0x03, 0x02, 0x12C, 0x64, []), new(0x1001, 1, 1, 0, matrix)]),
        };
        return new(glyphs, units, Identity: Guid.NewGuid().ToString("N"), LeafPoints: mixed) { LeafEnds = [0, 0x03, 0x04] };
    }
}
