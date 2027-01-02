// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks renderer-only points for composite references to absent glyph records.</summary>
public sealed partial class GlyphGeometryTests
{
    /// <summary>Compares a synthetic point with an actual on-curve singleton through both attachment roles.</summary>
    /// <param name="absentIsChild">Whether the absent component supplies the child point.</param>
    /// <param name="selectAbsentMetrics">Whether the absent component supplies the metric origin.</param>
    /// <param name="fractional">Whether the absent component uses a half-scale matrix.</param>
    /// <param name="startX">The independently predicted horizontal polygon start.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, false, 25)]
    [Arguments(true, false, false, 25)]
    [Arguments(false, true, false, -207)]
    [Arguments(true, true, false, 223)]
    [Arguments(false, false, true, 25)]
    [Arguments(true, false, true, 25)]
    public async Task AbsentAttachmentMatchesMaterializedSingleton(bool absentIsChild, bool selectAbsentMetrics, bool fractional, int startX)
    {
        var fixture = AbsentAttachmentFixture(absentIsChild, selectAbsentMetrics, fractional);
        var bytes = CreateComposite(fixture);
        var control = CreateComposite(fixture with { MaterializedAbsentGlyph = AbsentComponentLeafGlyph });
        var path = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(bytes, AbsentComponentRootGlyph, UnitsPerEm, Limits, Expansion));
        var materialized = PathGeometry.CreateFromGeometry(OpenTypeGlyphGeometry.Read(control, AbsentComponentRootGlyph, UnitsPerEm, Limits, Expansion));

        await Assert.That(path.Figures.Count).IsEqualTo(1);
        await Assert.That(path.Figures[0].StartPoint).IsEqualTo(new(startX, -AbsentAttachmentBaseline));
        await Assert.That(path.ToString(CultureInfo.InvariantCulture)).IsEqualTo(materialized.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Checks that neither mathematical outline factory gains a synthetic attachment point.</summary>
    /// <param name="absentIsChild">Whether the absent slot supplies the requested child point.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MathematicalFactoriesCannotAttachToAbsentComponent(bool absentIsChild)
    {
        var bytes = CreateComposite(AbsentAttachmentFixture(absentIsChild, selectAbsentMetrics: false));
        var graph = OpenTypeGlyphGraph.Read(bytes, AbsentComponentRootGlyph, Limits);
        var absent = graph.Glyphs[AbsentComponentLeafGlyph];

        await Assert.That(absent.ContourCount).IsNull();
        await Assert.That(absent.Points.Count).IsEqualTo(0);
        await Assert.That(absent.ContourEnds.Count).IsEqualTo(0);
        await Assert.That(() => OpenTypeGlyphOutline.Create(graph, Expansion)).Throws<NotSupportedException>();
        await Assert.That(() => OpenTypeGlyphOutline.CreateWithSignedWordRange(graph, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Only point zero of the synthetic contour is eligible for an attachment.</summary>
    /// <param name="absentIsChild">Whether the absent slot supplies the requested child point.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AbsentAttachmentRejectsFirstPhantomPoint(bool absentIsChild)
    {
        var fixture = AbsentAttachmentFixture(absentIsChild, selectAbsentMetrics: false);
        var root = fixture.Glyphs[AbsentComponentRootGlyph];
        var attachment = root.Components[1];
        root.Components[1] = absentIsChild ? attachment with { SecondArgument = 1 } : attachment with { FirstArgument = 1 };
        var bytes = CreateComposite(fixture);

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, AbsentComponentRootGlyph, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Checks that an absent root stays empty even with no flattened storage available.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AbsentRootRequiresNoPointOrContourStorage()
    {
        var bytes = CreateComposite(AbsentAttachmentFixture(absentIsChild: false, selectAbsentMetrics: false));
        var noStorage = new OpenTypeGlyphOutline.ExpansionLimits(0, 0, 0, 0, 0);
        var outline = OpenTypeGlyphGeometry.Read(bytes, AbsentComponentLeafGlyph, UnitsPerEm, Limits, noStorage);

        await Assert.That(outline.IsFrozen).IsTrue();
        await Assert.That(outline.Bounds.IsEmpty).IsTrue();
        await Assert.That(PathGeometry.CreateFromGeometry(outline).Figures.Count).IsEqualTo(0);
    }

    /// <summary>Checks exact raw, cached storage, and expanded budgets for repeated use of one subtree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AbsentSubtreeConsumesFlattenedBudgetsAtEveryUse()
    {
        var fixture = AbsentAttachmentFixture(absentIsChild: false, selectAbsentMetrics: false);
        var root = fixture.Glyphs[AbsentComponentRootGlyph];
        const ushort inner = 4;
        const ushort wordOffsets = 3;
        const int siblingOffset = 600;
        const int rawPoints = 3;
        const int rawGlyphs = 4;
        const int components = 4;
        const int depth = 2;
        const int storedPoints = 16;
        const int storedContours = 8;
        const int segments = 4;
        var bounds = root.Bounds with { MaximumX = (short)(root.Bounds.MaximumX + siblingOffset) };
        var glyphs = new Dictionary<int, CompositeGlyph>(fixture.Glyphs)
        {
            [inner] = root,
            [AbsentComponentRootGlyph] = new(bounds, [new(wordOffsets, inner, 0, 0, []), new(wordOffsets, inner, siblingOffset, 0, [])]),
        };
        var bytes = CreateComposite(fixture with { Glyphs = glyphs });
        var raw = new OpenTypeGlyphGraph.ReadLimits(rawGlyphs, rawPoints, components, 0, depth);
        var expanded = new OpenTypeGlyphOutline.ExpansionLimits(storedPoints, storedContours, segments, components, depth);
        var outline = OpenTypeGlyphGeometry.Read(bytes, AbsentComponentRootGlyph, UnitsPerEm, raw, expanded);

        await Assert.That(PathGeometry.CreateFromGeometry(outline).Figures.Count).IsEqualTo(glyphs[AbsentComponentRootGlyph].Components.Length);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, AbsentComponentRootGlyph, UnitsPerEm, raw with { MaximumPoints = rawPoints - 1 }, expanded)).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, AbsentComponentRootGlyph, UnitsPerEm, raw, expanded with { MaximumStoredPoints = storedPoints - 1 })).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, AbsentComponentRootGlyph, UnitsPerEm, raw, expanded with { MaximumStoredContours = storedContours - 1 }))
            .Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, AbsentComponentRootGlyph, UnitsPerEm, raw, expanded with { MaximumSegments = segments - 1 })).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, AbsentComponentRootGlyph, UnitsPerEm, raw, expanded with { MaximumComponentOperations = components - 1 }))
            .Throws<InvalidDataException>();
    }

    /// <summary>Checks minimum declarations in a composite containing only the synthetic point.</summary>
    /// <param name="word">The maximum-profile word offset.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(6)]
    [Arguments(8)]
    [Arguments(10)]
    [Arguments(12)]
    [Arguments(30)]
    public async Task AbsentComponentCountsTowardDeclaredProfile(int word)
    {
        const ushort wordOffsets = 3;
        CompositeGlyph root = new(new(0, 0, 0, 0), [new(wordOffsets, AbsentComponentLeafGlyph, 0, 0, [])]);
        var fixture = new CompositeFixture(new Dictionary<int, CompositeGlyph> { [AbsentComponentRootGlyph] = root }) { CountAbsentComponentsInProfile = true };
        var exact = CreateComposite(fixture with { MaxpOverride = (word, 1) });
        var underdeclared = CreateComposite(fixture with { MaxpOverride = (word, 0) });

        var geometry = OpenTypeGlyphGeometry.Read(exact, AbsentComponentRootGlyph, UnitsPerEm, Limits, Expansion);
        await Assert.That(geometry.Bounds.IsEmpty).IsTrue();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(underdeclared, AbsentComponentRootGlyph, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Accepts lower component declarations in the verified two-child graph.</summary>
    /// <param name="declaredComponents">The independently supplied direct-component profile declaration.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    public async Task AbsentComponentAllowsLowDeclaredComponentCount(int declaredComponents)
    {
        const int componentElementsWord = 28;
        var fixture = AbsentAttachmentFixture(absentIsChild: true, selectAbsentMetrics: false);
        var bytes = CreateComposite(fixture with { MaxpOverride = (componentElementsWord, declaredComponents) });
        var geometry = OpenTypeGlyphGeometry.Read(bytes, AbsentComponentRootGlyph, UnitsPerEm, Limits, Expansion);

        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(1);
    }

    /// <summary>Rejects unverified widths and depths even with a complete profile.</summary>
    /// <param name="deep">Whether to exceed depth instead of width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AbsentComponentRejectsUnverifiedGraphShape(bool deep)
    {
        const ushort wordOffsets = 3;
        const ushort inner = 4;
        const ushort middle = 6;
        const ushort deepest = 0;
        CompositeBounds bounds = new(0, 0, 0, 0);
        CompositeComponent absent = new(wordOffsets, AbsentComponentLeafGlyph, 0, 0, []);
        var glyphs = new Dictionary<int, CompositeGlyph>
        {
            [AbsentComponentRootGlyph] = new(bounds, deep ? [absent with { Glyph = inner }] : [absent, absent, absent]),
            [inner] = new(bounds, [absent with { Glyph = middle }]),
            [middle] = new(bounds, [absent with { Glyph = deepest }]),
            [deepest] = new(bounds, [absent]),
        };
        var bytes = CreateComposite(new(glyphs) { CountAbsentComponentsInProfile = true });

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, AbsentComponentRootGlyph, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Checks that a synthetic point counts toward the lower native root ceiling.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AbsentComponentEnforcesExpandedRootPointBoundary()
    {
        var accepted = CreateComposite(AbsentPointLimitFixture(overLimit: false));
        var rejected = CreateComposite(AbsentPointLimitFixture(overLimit: true));
        const int rawPointBudget = 17_000;
        const int storedPointBudget = 83_000;
        const int segmentBudget = 33_000;
        const int visibleFigures = 3;
        var raw = Limits with { MaximumPoints = rawPointBudget };
        var expanded = Expansion with { MaximumStoredPoints = storedPointBudget, MaximumSegments = segmentBudget };
        var geometry = OpenTypeGlyphGeometry.Read(accepted, AbsentComponentRootGlyph, UnitsPerEm, raw, expanded);

        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(visibleFigures);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(rejected, AbsentComponentRootGlyph, UnitsPerEm, raw, expanded)).Throws<NotSupportedException>();
    }
}
