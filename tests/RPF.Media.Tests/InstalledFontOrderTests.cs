// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using TUnit.Assertions.Enums;

namespace RPF.Media.Tests;

/// <summary>Checks installed family ordering independently of directory and package enumeration.</summary>
[NotInParallel]
public sealed class InstalledFontOrderTests
{
    /// <summary>The controlled family.</summary>
    private const string FamilyName = "Sample";

    /// <summary>The OpenType normal width.</summary>
    private const int NormalWidth = 5;

    /// <summary>The OpenType condensed width.</summary>
    private const int Condensed = 3;

    /// <summary>The semi-light weight.</summary>
    private const int SemiLight = 350;

    /// <summary>The DirectWrite italic style.</summary>
    private const int Italic = 2;

    /// <summary>Native style order can repeat traits and put simulated faces between physical ones.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesNativeStyleSequence()
    {
        var family = new SystemFontFamily(FamilyName);
        family.Add(new("sample.ttf", 0, new(SystemFontScope.Regular, NormalWidth, 0), [("en-us", FamilyName)], [("en-us", "Regular")]));
        var available = family.SealInstalled(
        [
            new(SystemFontScope.Regular, NormalWidth, 0),
            new(SystemFontScope.Regular, NormalWidth, 1),
            new(SemiLight, Condensed, Italic),
            new(SystemFontScope.Regular, NormalWidth, 0),
        ]);
        var styles = SystemFontCatalog.CreateTypefaces(family, new(FamilyName));

        await Assert.That(available).IsTrue();
        await Assert.That(family.Faces.Length).IsEqualTo(1);
        string[] expected = ["Sample|5|400|Normal", "Sample|5|400|Oblique", "Sample|3|350|Italic", "Sample|5|400|Normal"];
        await Assert.That(Array.ConvertAll(styles, Describe)).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    /// <summary>DirectWrite can classify a file differently and synthesize bold from a particular face.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SimulationUsesNativeFileAndClassification()
    {
        using var scope = SystemFontScope.CreateSample();
        var path = Path.Combine(scope.Folder, "alpha.ttf");
        var family = new SystemFontFamily(FamilyName);
        var source = new SystemFontFace(path, 0, new(SystemFontScope.Light, Condensed, 1), [], []) { IsInstalledFace = true };
        family.Add(source);
        family.Add(new(Path.Combine(scope.Folder, "beta.ttf"), 0, new(SystemFontScope.Bold, NormalWidth, 0), [], []));
        family.AddSimulation(new(SystemFontScope.Bold, Condensed, 1), path, 0, StyleSimulations.BoldSimulation);
        _ = family.SealInstalled([new(SystemFontScope.Light, Condensed, 1), new(SystemFontScope.Bold, NormalWidth, 0), new(SystemFontScope.Bold, Condensed, 1)]);

        var opened = family.TryOpenNearestFace(FontStyles.Oblique, FontWeights.Bold, FontStretches.Condensed, out var face, out var glyph);
        await Assert.That(opened).IsTrue();
        await Assert.That(ReferenceEquals(face, source)).IsTrue();
        await Assert.That(glyph!.StyleSimulations).IsEqualTo(StyleSimulations.BoldSimulation);
        await Assert.That(glyph.Style).IsEqualTo(FontStyles.Oblique);
        await Assert.That(glyph.Stretch).IsEqualTo(FontStretches.Condensed);
        await Assert.That(source.TryOpen(StyleSimulations.None, out var regular)).IsTrue();
        await Assert.That(regular!.Weight).IsEqualTo(FontWeights.Light);
    }

    /// <summary>Family enumeration and the flat installed list must agree across UI cultures.</summary>
    /// <param name="locale">The requested UI culture.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("en-US")]
    [Arguments("fr-FR")]
    [Arguments("ja-JP")]
    [Arguments("tr-TR")]
    public async Task InstalledFacesFollowFamilyOrder(string locale)
    {
        var original = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
            var expected = new List<string>();
            foreach (var family in Fonts.SystemFontFamilies)
            {
                foreach (var face in family.GetTypefaces())
                {
                    expected.Add(Describe(face));
                }
            }

            var actual = new List<string>();
            foreach (var face in Fonts.SystemTypefaces)
            {
                actual.Add(Describe(face));
            }

            await Assert.That(actual.ToArray()).IsEquivalentTo(expected.ToArray(), CollectionOrdering.Matching);
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }
    }

    /// <summary>Records the public modifiers in WPF comparison order.</summary>
    /// <param name="face">The installed typeface.</param>
    /// <returns>The family and its modifiers.</returns>
    private static string Describe(Typeface face) =>
        FormattableString.Invariant($"{face.FontFamily.Source}|{face.Stretch.ToOpenTypeStretch()}|{face.Weight.ToOpenTypeWeight()}|{face.Style}");
}
