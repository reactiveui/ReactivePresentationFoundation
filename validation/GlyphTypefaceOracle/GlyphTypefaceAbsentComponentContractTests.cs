// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks public outlines for composites with absent component records.</summary>
public sealed class GlyphTypefaceAbsentComponentContractTests
{
    /// <summary>Checks that the absent slot behaves as an omitted singleton only in a composite.</summary>
    /// <param name="absentIsChild">Whether the absent component supplies the child point.</param>
    /// <param name="selectAbsentMetrics">Whether the absent component supplies the metric origin.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task GetGlyphOutlineAttachesAbsentComponentAndLeavesAbsentRootEmpty(bool absentIsChild, bool selectAbsentMetrics)
    {
        var fixture = AbsentAttachmentFixture(absentIsChild, selectAbsentMetrics);
        var absentFace = CreateFace(fixture);
        var controlFace = CreateFace(fixture with { MaterializedAbsentGlyph = AbsentComponentLeafGlyph });
        var path = PathGeometry.CreateFromGeometry(absentFace.GetGlyphOutline(AbsentComponentRootGlyph, UnitsPerEm, 0));
        var control = PathGeometry.CreateFromGeometry(controlFace.GetGlyphOutline(AbsentComponentRootGlyph, UnitsPerEm, 0));
        var root = PathGeometry.CreateFromGeometry(absentFace.GetGlyphOutline(AbsentComponentLeafGlyph, UnitsPerEm, 0));

        await Assert.That(path.Figures.Count).IsEqualTo(1);
        await Assert.That(path.ToString(CultureInfo.InvariantCulture)).IsEqualTo(control.ToString(CultureInfo.InvariantCulture));
        await Assert.That(root.Figures.Count).IsEqualTo(0);
        await Assert.That(root.Bounds.IsEmpty).IsTrue();
    }

    /// <summary>Checks that a present zero-contour glyph clears the output with either form of singleton.</summary>
    /// <param name="materialize">Whether to encode the synthetic singleton explicitly.</param>
    /// <param name="zeroFirst">Whether the zero-contour glyph comes first in its subtree.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task GetGlyphOutlineClearsVisibleSiblingWhenAbsentOrSingletonSharesZeroContourSubtree(bool materialize, bool zeroFirst)
    {
        const ushort emptyBranch = 4;
        const ushort wordOffsets = 3;
        const int polygonMaxX = 450;
        const int polygonMaxY = 600;
        CompositeBounds bounds = new(0, 0, polygonMaxX, polygonMaxY);
        CompositeComponent zero = new(wordOffsets, AbsentComponentLeafGlyph, 0, 0, []);
        CompositeComponent absent = new(wordOffsets, 0, 0, 0, []);
        var fixture = new CompositeFixture(new Dictionary<int, CompositeGlyph>
        {
            [AbsentComponentRootGlyph] = new(bounds, [new(wordOffsets, emptyBranch, 0, 0, []), new(wordOffsets, 1, 0, 0, [])]),
            [emptyBranch] = new(bounds, zeroFirst ? [zero, absent] : [absent, zero]),
        })
        {
            EmptyGlyphHasHeader = true,
            CountAbsentComponentsInProfile = true,
            MaterializedAbsentGlyph = materialize ? (ushort)0 : null,
        };
        var path = PathGeometry.CreateFromGeometry(CreateFace(fixture).GetGlyphOutline(AbsentComponentRootGlyph, UnitsPerEm, 0));

        await Assert.That(path.Figures.Count).IsEqualTo(0);
        await Assert.That(path.Bounds.IsEmpty).IsTrue();
    }

    /// <summary>Creates an independent face with a unique native font-cache identity.</summary>
    /// <param name="fixture">The complete font declarations.</param>
    /// <returns>The face loaded through the public API.</returns>
    private static GlyphTypeface CreateFace(CompositeFixture fixture)
        => new(new GlyphTypefaceContractTests.FontFixture(CreateComposite(fixture with { Identity = Guid.NewGuid().ToString("N") })).Uri);
}
