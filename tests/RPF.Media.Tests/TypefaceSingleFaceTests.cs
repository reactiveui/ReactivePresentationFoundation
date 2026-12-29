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

    /// <summary>WPF enumerates only the styles missing from a standalone face, in physical, oblique, bold and bold oblique order.</summary>
    /// <param name="name">The physical face name.</param>
    /// <param name="weight">The physical face weight.</param>
    /// <param name="italic">Whether the file contains an italic face.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Regular", 400, false)]
    [Arguments("Bold", BoldWeight, false)]
    [Arguments("Italic", 400, true)]
    [Arguments("Bold Italic", BoldWeight, true)]
    public async Task EnumeratesAvailableSimulations(string name, int weight, bool italic)
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateSystemFace("Rpf Styles", name, weight, italic));
        var expected = new List<StyleSimulations> { StyleSimulations.None };
        if (!italic)
        {
            expected.Add(StyleSimulations.ItalicSimulation);
        }

        if (weight != BoldWeight)
        {
            expected.Add(StyleSimulations.BoldSimulation);
            if (!italic)
            {
                expected.Add(StyleSimulations.BoldItalicSimulation);
            }
        }

        var family = new FontFamily($"{fixture.Uri.AbsoluteUri}#Rpf Styles");
        var faces = family.GetTypefaces();
        await Assert.That(faces.Count).IsEqualTo(expected.Count);
        await Assert.That(family.FamilyTypefaces.Count).IsEqualTo(expected.Count);
        var copy = new Typeface[expected.Count];
        faces.CopyTo(copy, 0);
        var index = 0;
        foreach (var typeface in Fonts.GetTypefaces(fixture.Uri.AbsoluteUri))
        {
            await Assert.That(typeface.Equals(copy[index])).IsTrue();
            await Assert.That(faces.Contains(typeface)).IsTrue();
            await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();
            await Assert.That(face.FontUri).IsEqualTo(fixture.Uri);
            await Assert.That(face.StyleSimulations).IsEqualTo(expected[index]);
            if (typeface.IsObliqueSimulated)
            {
                await Assert.That(typeface.Style).IsEqualTo(FontStyles.Oblique);
            }

            index++;
        }

        await Assert.That(index).IsEqualTo(expected.Count);
        await Assert.That(faces.Contains(new(family, FontStyles.Normal, FontWeights.Thin, FontStretches.Normal))).IsFalse();
    }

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
