// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks typefaces and family metrics of a font location with exactly one face whose style differs from the request.</summary>
public sealed class TypefaceSingleFaceTests
{
    /// <summary>The OpenType weight of bold faces.</summary>
    private const int BoldWeight = 700;

    /// <summary>The name identifier of the family name.</summary>
    private const int FamilyNameId = 1;

    /// <summary>The name identifier of the face name.</summary>
    private const int FaceNameId = 2;

    /// <summary>The only face of a location is simulated bold and oblique when a bold italic typeface is requested of a regular face.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyFaceIsSimulatedWhenTheRequestedStyleDiffers()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateFamilyNames(new(FamilyNameId, "Example"), new(FaceNameId, "Regular")));
        using var families = Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri).GetEnumerator();
        await Assert.That(families.MoveNext()).IsTrue();

        var typeface = new Typeface(families.Current, FontStyles.Italic, FontWeights.Bold, FontStretches.Normal);

        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(face.StyleSimulations).IsEqualTo(StyleSimulations.BoldItalicSimulation);
        await Assert.That(typeface.IsBoldSimulated).IsTrue();
        await Assert.That(typeface.IsObliqueSimulated).IsTrue();
    }

    /// <summary>The only face of a location is used as it is when its style is the requested one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyFaceIsNotSimulatedWhenTheRequestedStyleMatches()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateFamilyNames(new(FamilyNameId, "Example"), new(FaceNameId, "Regular")));
        using var families = Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri).GetEnumerator();
        await Assert.That(families.MoveNext()).IsTrue();

        var typeface = new Typeface(families.Current, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(face.StyleSimulations).IsEqualTo(StyleSimulations.None);
    }

    /// <summary>A family whose only face is bold has the metrics of that face.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FamilyOfABoldFaceHasMetrics()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateFaceTraits(weight: BoldWeight));
        using var families = Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri).GetEnumerator();
        await Assert.That(families.MoveNext()).IsTrue();

        await Assert.That(families.Current.Baseline).IsGreaterThan(0);
        await Assert.That(families.Current.LineSpacing).IsGreaterThan(0);
    }
}
