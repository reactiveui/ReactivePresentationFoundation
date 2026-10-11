// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Compares renderer points synthesized for absent components against native WPF.</summary>
public sealed partial class OutlineOracleTests
{
    /// <summary>Compares both renderers with a materialized singleton through ordinary attachments.</summary>
    /// <param name="absentIsChild">Whether the absent component supplies the child point.</param>
    /// <param name="selectAbsentMetrics">Whether the absent component supplies the origin.</param>
    /// <param name="fractional">Whether the absent component uses an exact half-scale transform.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(true, false, false)]
    [Arguments(false, true, false)]
    [Arguments(true, true, false)]
    [Arguments(false, false, true)]
    [Arguments(true, false, true)]
    public async Task AbsentAttachmentsMatchNativeAndMaterializedSingleton(bool absentIsChild, bool selectAbsentMetrics, bool fractional)
    {
        var fixture = AbsentAttachmentFixture(absentIsChild, selectAbsentMetrics, fractional);
        var font = new FixtureFont(CreateComposite(fixture with { Identity = Guid.NewGuid().ToString("N") }));
        var control = new FixtureFont(CreateComposite(fixture with { Identity = Guid.NewGuid().ToString("N"), MaterializedAbsentGlyph = AbsentComponentLeafGlyph }));
        const int rawGlyphs = 3;
        const int rawPoints = 3;
        const int components = 2;
        const int storedPoints = 8;
        const int storedContours = 4;
        const int segments = 2;
        var limits = new OpenTypeGlyphGraph.ReadLimits(rawGlyphs, rawPoints, components, 0, 1);
        var expansion = new OpenTypeGlyphOutline.ExpansionLimits(storedPoints, storedContours, segments, components, 1);
        foreach (var size in RenderingSizes(UnitsPerEm))
        {
            var native = PathGeometry.CreateFromGeometry(font.Face.GetGlyphOutline(AbsentComponentRootGlyph, size, 0));
            var materialized = PathGeometry.CreateFromGeometry(control.Face.GetGlyphOutline(AbsentComponentRootGlyph, size, 0));
            var managed = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(font.Bytes, AbsentComponentRootGlyph, size, limits, expansion));
            var expected = materialized.ToString(CultureInfo.InvariantCulture);
            await Assert.That(native.Figures.Count).IsEqualTo(1);
            await Assert.That(native.ToString(CultureInfo.InvariantCulture)).IsEqualTo(expected);
            await Assert.That(managed.ToString(CultureInfo.InvariantCulture)).IsEqualTo(expected);
        }
    }

    /// <summary>Pins the native flattened-point boundary with the synthetic point included.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AbsentComponentNativePointBoundaryIncludesSyntheticSingleton()
    {
        const int acceptedFigures = 3;
        var accepted = new FixtureFont(CreateComposite(AbsentPointLimitFixture(overLimit: false) with { Identity = Guid.NewGuid().ToString("N") }));
        var rejected = new FixtureFont(CreateComposite(AbsentPointLimitFixture(overLimit: true) with { Identity = Guid.NewGuid().ToString("N") }));
        var acceptedPath = PathGeometry.CreateFromGeometry(accepted.Face.GetGlyphOutline(AbsentComponentRootGlyph, UnitsPerEm, 0));
        var rejectedPath = PathGeometry.CreateFromGeometry(rejected.Face.GetGlyphOutline(AbsentComponentRootGlyph, UnitsPerEm, 0));

        await Assert.That(acceptedPath.Figures.Count).IsEqualTo(acceptedFigures);
        await Assert.That(rejectedPath.Figures.Count).IsEqualTo(0);
    }
}
