// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Records native profile boundaries for a visible composite containing an omitted contour.</summary>
public sealed class GlyphTypefaceNativeSingletonContourTests
{
    /// <summary>The fixture composite containing both singleton and visible contours.</summary>
    private const ushort RootGlyph = 3;

    /// <summary>WPF clears the outline for observed invalid maximum-profile declarations.</summary>
    /// <param name="offset">The byte offset of the maximum-profile word.</param>
    /// <param name="value">The independently declared count.</param>
    /// <param name="visible">Whether WPF retains the three visible figures.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(6, 3, false)]
    [Arguments(8, 1, false)]
    [Arguments(10, 9, false)]
    [Arguments(12, 3, false)]
    [Arguments(30, 1, false)]
    [Arguments(28, 0, true)]
    [Arguments(6, 65_526, true)]
    [Arguments(6, 65_527, false)]
    [Arguments(10, 65_526, true)]
    [Arguments(10, 65_527, false)]
    [Arguments(28, 65_531, true)]
    [Arguments(28, 65_532, false)]
    public async Task GetGlyphOutlineUsesNativeMaximumProfile(int offset, int value, bool visible)
    {
        const int visibleFigures = 3;
        var fixture = SingletonProfileFixture() with { Identity = Guid.NewGuid().ToString("N"), MaxpOverride = (offset, value) };
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(CreateComposite(fixture)).Uri);
        var path = PathGeometry.CreateFromGeometry(face.GetGlyphOutline(RootGlyph, UnitsPerEm, double.NaN));

        await Assert.That(path.Figures.Count).IsEqualTo(visible ? visibleFigures : 0);
        if (!visible)
        {
            return;
        }

        var baseline = SingletonProfileFixture() with { Identity = Guid.NewGuid().ToString("N") };
        var baselineFace = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(CreateComposite(baseline)).Uri);
        var baselinePath = PathGeometry.CreateFromGeometry(baselineFace.GetGlyphOutline(RootGlyph, UnitsPerEm, double.NaN));

        await Assert.That(baselinePath.Figures.Count).IsEqualTo(visibleFigures);
        await Assert.That(path.ToString(CultureInfo.InvariantCulture)).IsEqualTo(baselinePath.ToString(CultureInfo.InvariantCulture));
    }
}
