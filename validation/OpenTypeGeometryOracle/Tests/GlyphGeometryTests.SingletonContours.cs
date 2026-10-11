// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks the raw-profile and resource boundaries of omitted composite contours.</summary>
public sealed partial class GlyphGeometryTests
{
    /// <summary>Includes singleton points and contours in the font profile before removing them from the geometry.</summary>
    /// <param name="offset">The byte offset of the maximum-profile word.</param>
    /// <param name="minimum">The independently known exact count for this fixture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(6, 4)]
    [Arguments(8, 2)]
    [Arguments(10, 10)]
    [Arguments(12, 4)]
    [Arguments(30, 2)]
    public async Task SingletonContourCountsTowardDeclaredProfile(int offset, int minimum)
    {
        var fixture = SingletonProfileFixture();
        var exact = CreateComposite(fixture with { MaxpOverride = (offset, minimum) });
        var shortProfile = CreateComposite(fixture with { MaxpOverride = (offset, minimum - 1) });
        var zeroProfile = CreateComposite(fixture with { MaxpOverride = (offset, 0) });

        await AssertSingletonProfileOutline(exact, 0x03);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(shortProfile, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(zeroProfile, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Accepts the greatest native-supported declaration and rejects the next value.</summary>
    /// <param name="offset">The byte offset of the maximum-profile word.</param>
    /// <param name="maximum">The greatest declaration that preserves the native figures.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(6, 65_526)]
    [Arguments(10, 65_526)]
    [Arguments(28, 65_531)]
    public async Task SingletonContourEnforcesUpperProfileBoundary(int offset, int maximum)
    {
        var fixture = SingletonProfileFixture();
        var accepted = CreateComposite(fixture with { MaxpOverride = (offset, maximum) });
        var rejected = CreateComposite(fixture with { MaxpOverride = (offset, maximum + 1) });

        await AssertSingletonProfileOutline(accepted, 0x03);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(rejected, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Applies the root point limit even when the larger count fits the declared profile and resource budgets.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SingletonContourEnforcesExpandedRootPointBoundary()
    {
        const int componentCount = 8_192;
        const int expandedPoints = short.MaxValue + 1;
        const ushort rootGlyph = 3;
        const ushort replacementGlyph = 2;
        const int storedLeafPoints = 7;
        const int singletonGlyphContours = 2;
        const int storedLeafContours = 3;
        var fixture = SingletonProfileFixture();
        var components = new CompositeComponent[componentCount];
        Array.Fill(components, new(0x03, 1, 0, 0, []));
        var glyphs = new Dictionary<int, CompositeGlyph> { [rootGlyph] = fixture.Glyphs[rootGlyph] with { Components = components } };
        fixture = fixture with { Glyphs = glyphs };

        // Glyph one has four points, including a singleton. Glyph two has three points and one visible contour.
        var rejected = CreateComposite(fixture);
        components[^1] = new(0x03, replacementGlyph, 0, 0, []);
        var accepted = CreateComposite(fixture);
        var raw = Limits with { MaximumComponents = componentCount };
        var expanded = Expansion with
        {
            MaximumStoredPoints = expandedPoints + storedLeafPoints,
            MaximumStoredContours = (componentCount * singletonGlyphContours) + storedLeafContours,
            MaximumSegments = expandedPoints,
            MaximumComponentOperations = componentCount,
        };

        var geometry = OpenTypeGlyphGeometry.Read(accepted, rootGlyph, UnitsPerEm, raw, expanded);
        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(componentCount);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(rejected, rootGlyph, UnitsPerEm, raw, expanded)).Throws<NotSupportedException>();
    }

    /// <summary>Allows low declarations of the number of immediate components, as observed in the native outline path.</summary>
    /// <param name="value">The declared count of immediate components.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    public async Task SingletonContourAllowsLowDeclaredComponentCount(int value)
    {
        var bytes = CreateComposite(SingletonProfileFixture() with { MaxpOverride = (0x1C, value) });

        await AssertSingletonProfileOutline(bytes, 0x03);
    }

    /// <summary>Counts each use of a cached subtree in flattened maxima and tracks its depth along both paths.</summary>
    /// <param name="offset">The byte offset of the maximum-profile word.</param>
    /// <param name="exact">The exact expanded root count for this fixture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(10, 14)]
    [Arguments(12, 6)]
    [Arguments(30, 3)]
    public async Task SingletonContourCountsReusedSubtreeAtEveryOccurrence(int offset, int exact)
    {
        var fixture = SingletonProfileFixture(reuseAtGreaterDepth: true);
        var accepted = CreateComposite(fixture with { MaxpOverride = (offset, exact) });
        var rejected = CreateComposite(fixture with { MaxpOverride = (offset, exact - 1) });

        await AssertSingletonProfileOutline(accepted, 0x04);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(rejected, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Charges the omitted contour to raw decoding and to each intermediate flattened copy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SingletonContourConsumesRawAndFlattenedBudgets()
    {
        var bytes = CreateComposite(SingletonProfileFixture());
        var raw = new OpenTypeGlyphGraph.ReadLimits(0x04, 0x07, 0x04, 0, 0x02);
        var expanded = new OpenTypeGlyphOutline.ExpansionLimits(0x18, 0x0A, 0x04, 0x04, 0x02);
        var geometry = OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded);

        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(0x03);
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw with { MaximumPoints = 0x06 }, expanded)).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded with { MaximumStoredPoints = 0x17 })).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded with { MaximumStoredContours = 0x09 })).Throws<InvalidDataException>();
        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, raw, expanded with { MaximumComponentOperations = 0x03 })).Throws<InvalidDataException>();
    }

    /// <summary>Validates singleton coordinates before a present zero-contour component clears the path.</summary>
    /// <param name="emptyFirst">Whether the clearing component precedes the singleton.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ZeroContourComponentDoesNotHideOverflowingSingleton(bool emptyFirst)
    {
        CompositeComponent empty = new(0x03, 0x05, 0, 0, []);
        CompositeComponent singleton = new(0x03, 1, 0x64, 0, []);
        var glyphs = new Dictionary<int, CompositeGlyph>
        {
            [0x03] = new(new(0, 0, short.MaxValue, 0), emptyFirst ? [empty, singleton] : [singleton, empty]),
        };
        var bytes = CreateComposite(new(glyphs, LeafPoints: [new(0x7FBC, 0, true)]) { EmptyGlyphHasHeader = true });

        await Assert.That(() => OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion)).Throws<NotSupportedException>();
    }

    /// <summary>Checks that the known visible contours survive at the tested profile boundary.</summary>
    /// <param name="bytes">The complete independent fixture.</param>
    /// <param name="figureCount">The expected number of visible contours.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertSingletonProfileOutline(byte[] bytes, int figureCount)
    {
        var geometry = OpenTypeGlyphGeometry.Read(bytes, 0x03, UnitsPerEm, Limits, Expansion);
        await Assert.That(geometry.IsFrozen).IsTrue();
        await Assert.That(PathGeometry.CreateFromGeometry(geometry).Figures.Count).IsEqualTo(figureCount);
    }
}
