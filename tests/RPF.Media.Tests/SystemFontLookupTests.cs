// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Markup;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks that font family names resolve through the installed fonts.</summary>
[NotInParallel]
public sealed class SystemFontLookupTests
{
    /// <summary>Number of upright and oblique styles for each physical face.</summary>
    private const int StyleCount = 2;

    /// <summary>The baseline of the fixture fonts that use Windows metrics, in em units.</summary>
    private const double SampleBaseline = 0.8;

    /// <summary>The line spacing of the fixture fonts that use Windows metrics, in em units.</summary>
    private const double SampleLineSpacing = 1.0;

    /// <summary>The typographic ascent of the face with a line gap.</summary>
    private const int GapAscent = 800;

    /// <summary>The typographic descent of the face with a line gap.</summary>
    private const int GapDescent = -200;

    /// <summary>The typographic line gap of the face with a line gap.</summary>
    private const int GapLineGap = 100;

    /// <summary>The baseline of the face with a line gap: the ascent and half of the gap, in em units.</summary>
    private const double GapBaseline = 0.85;

    /// <summary>The line spacing of the face with a line gap: ascent, descent and gap, in em units.</summary>
    private const double GapLineSpacing = 1.1;

    /// <summary>The number of faces of the sample family.</summary>
    private const int SampleFaces = 3;

    /// <summary>The number of typefaces of a composite family.</summary>
    private const int CompositeFaces = 2;

    /// <summary>The name of the family with a line gap.</summary>
    private const string GapFamily = "Rpf Gap";

    /// <summary>A name in another case.</summary>
    private const string OtherCaseSample = "rpf SAMPLE";

    /// <summary>The French locale name.</summary>
    private const string French = "fr-fr";

    /// <summary>The localized name of the localized sample family.</summary>
    private const string FrenchName = "Rpf Localisé";

    /// <summary>A name is matched in any case, and the family names report every language of the font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResolvesNamesWithoutRegardToCase()
    {
        using var scope = SystemFontScope.CreateSample();

        var family = new FontFamily(OtherCaseSample);
        var typeface = new Typeface(OtherCaseSample);

        await Assert.That(family.FamilyNames[XmlLanguage.GetLanguage(SystemFontScope.English)]).IsEqualTo(SystemFontScope.Sample);
        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(face.FontUri.LocalPath.EndsWith("RpfSample-Regular.ttf", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>A name in another language of the name table finds the same family.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResolvesLocalizedFamilyNames()
    {
        using var scope = SystemFontScope.CreateSample();

        var family = new FontFamily(FrenchName.ToLowerInvariant());

        await Assert.That(family.FamilyNames[XmlLanguage.GetLanguage(SystemFontScope.English)]).IsEqualTo("Rpf Localized");
        await Assert.That(family.FamilyNames[XmlLanguage.GetLanguage(French)]).IsEqualTo(FrenchName);
        await Assert.That(new Typeface(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal).TryGetGlyphTypeface(out _)).IsTrue();
    }

    /// <summary>The typographic name of a font is its family; the legacy name only finds it as a family name followed by a face name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UsesTypographicNamesAndResolvesLegacyNamesAsFaceNames()
    {
        using var scope = SystemFontScope.CreateSample();

        var typographic = new Typeface(SystemFontScope.Typo);
        var legacy = new Typeface(new("Rpf Typo Light"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

        await Assert.That(typographic.TryGetGlyphTypeface(out var typographicFace)).IsTrue();
        await Assert.That(legacy.TryGetGlyphTypeface(out var legacyFace)).IsTrue();
        await Assert.That(typographicFace.Weight).IsEqualTo(FontWeights.Light);
        await Assert.That(legacyFace.FontUri).IsEqualTo(typographicFace.FontUri);
        await Assert.That(new FontFamily("Rpf Typographie").FamilyNames[XmlLanguage.GetLanguage(SystemFontScope.English)]).IsEqualTo(SystemFontScope.Typo);
    }

    /// <summary>A list of names resolves to the first family that exists.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UsesTheFirstListedFamilyThatExists()
    {
        using var scope = SystemFontScope.CreateSample();

        var family = new FontFamily($"{SystemFontScope.Missing}, {SystemFontScope.Beta}, {SystemFontScope.Alpha}");

        await Assert.That(family.FamilyNames[XmlLanguage.GetLanguage(SystemFontScope.English)]).IsEqualTo(SystemFontScope.Beta);
        await Assert.That(new Typeface(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal).TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(face.FontUri.LocalPath.EndsWith("beta.ttf", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>A face name appended to the family name selects that face and overrides the requested weight and style.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AppendedFaceNamesSelectTheFace()
    {
        using var scope = SystemFontScope.CreateSample();

        var bold = new Typeface($"{SystemFontScope.Sample} Bold");
        var italic = new Typeface($"{SystemFontScope.Sample} Italic");
        var unknownFace = new Typeface($"{SystemFontScope.Sample} Unknown");

        await Assert.That(bold.TryGetGlyphTypeface(out var boldFace)).IsTrue();
        await Assert.That(boldFace.Weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(bold.IsBoldSimulated).IsFalse();
        await Assert.That(italic.TryGetGlyphTypeface(out var italicFace)).IsTrue();
        await Assert.That(italicFace.Style).IsEqualTo(FontStyles.Italic);
        await Assert.That(unknownFace.TryGetGlyphTypeface(out var regularFace)).IsTrue();
        await Assert.That(regularFace.Weight).IsEqualTo(FontWeights.Normal);
    }

    /// <summary>The family typefaces and the typeface collection describe the installed faces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FamilyTypefacesDescribeTheInstalledFaces()
    {
        using var scope = SystemFontScope.CreateSample();
        var family = new FontFamily(SystemFontScope.Sample);

        var typefaces = family.GetTypefaces();
        var definitions = family.FamilyTypefaces;

        await Assert.That(typefaces.Count).IsEqualTo(SampleFaces * StyleCount);
        await Assert.That(definitions.Count).IsEqualTo(SampleFaces * StyleCount);
        await Assert.That(definitions[SampleFaces - 1].Weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(definitions[1].Style).IsEqualTo(FontStyles.Italic);
        foreach (var typeface in typefaces)
        {
            await Assert.That(typeface.FontFamily).IsEqualTo(family);
            await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();
            await Assert.That(face.Weight).IsEqualTo(typeface.Weight);
        }
    }

    /// <summary>Line spacing and baseline come from the regular face and include half of the line gap.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LineSpacingAndBaselineComeFromTheRegularFace()
    {
        using var scope = SystemFontScope.CreateSample();
        scope.Write("gap.ttf", ControlledTrueTypeFont.CreateTypographicMetricsFace(GapFamily, GapAscent, GapDescent, GapLineGap));
        scope.Activate();

        var sample = new FontFamily(SystemFontScope.Sample);
        var gap = new FontFamily(GapFamily);

        await Assert.That(sample.Baseline).IsEqualTo(SampleBaseline);
        await Assert.That(sample.LineSpacing).IsEqualTo(SampleLineSpacing);
        await Assert.That(gap.Baseline).IsEqualTo(GapBaseline);
        await Assert.That(gap.LineSpacing).IsEqualTo(GapLineSpacing);
        await Assert.That(sample.Baseline).IsEqualTo(new GlyphTypeface(new Uri(Path.Combine(scope.Folder, "sample", "RpfSample-Regular.ttf"))).Baseline);
    }

    /// <summary>Only the part of a horizontal gap beyond the Windows height increases spacing.</summary>
    /// <param name="included">The gap already counted by the Windows ascent.</param>
    /// <param name="baseline">The expected baseline.</param>
    /// <param name="spacing">The expected line spacing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 0.85, 1.1)]
    [Arguments(50, 0.875, 1.1)]
    [Arguments(100, 0.9, 1.1)]
    [Arguments(150, 0.95, 1.15)]
    public async Task WindowsHeightIncludesHorizontalGap(int included, double baseline, double spacing)
    {
        using var scope = SystemFontScope.CreateEmpty();
        scope.Write("windows-gap.ttf", ControlledTrueTypeFont.CreateWindowsGapFace(GapFamily, included));
        scope.Activate();
        var family = new FontFamily(GapFamily);
        await Assert.That(family.Baseline).IsEqualTo(baseline);
        await Assert.That(family.LineSpacing).IsEqualTo(spacing);
    }

    /// <summary>The system composite families are found by name and describe themselves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FindsTheSystemCompositeFamilies()
    {
        using var scope = SystemFontScope.CreateSample();

        var family = new FontFamily("global user interface");

        await Assert.That(family.FamilyNames[XmlLanguage.GetLanguage("en-US")]).IsEqualTo("Global User Interface");
        await Assert.That(family.Baseline).IsEqualTo(SystemFontScope.CompositeBaseline);
        await Assert.That(family.LineSpacing).IsEqualTo(SystemFontScope.CompositeLineSpacing);
        await Assert.That(family.GetTypefaces().Count).IsEqualTo(CompositeFaces);
        await Assert.That(family.FamilyTypefaces.Count).IsEqualTo(CompositeFaces);
    }

    /// <summary>Two equal named families resolve to the same installed family.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualFamiliesResolveAlike()
    {
        using var scope = SystemFontScope.CreateSample();

        var first = new FontFamily(SystemFontScope.Beta);
        var second = new FontFamily(SystemFontScope.Beta.ToUpperInvariant());

        await Assert.That(first).IsEqualTo(second);
        await Assert.That(first.GetTypefaces().Count).IsEqualTo(second.GetTypefaces().Count);
    }
}
