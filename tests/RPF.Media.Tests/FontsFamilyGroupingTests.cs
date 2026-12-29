// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks native legacy subfamily words retained in physical family identities.</summary>
public sealed class FontsFamilyGroupingTests
{
    /// <summary>The controlled physical family name.</summary>
    private const string FamilyName = "A Family";

    /// <summary>The controlled regular weight.</summary>
    private const int RegularWeight = 400;

    /// <summary>The native family order.</summary>
    private static readonly string[] ExpectedNames = [FamilyName, "A Family Duplicate"];

    /// <summary>Unknown style words distinguish families rather than losing a face to trait deduplication.</summary>
    /// <param name="subfamily">The legacy subfamily.</param>
    /// <param name="suffix">The native family suffix.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Duplicate", "Duplicate")]
    [Arguments("Display", "Display")]
    [Arguments("Bold Display", "Display")]
    [Arguments("Display Bold", "Display")]
    [Arguments("Duplicate Italic", "Duplicate")]
    [Arguments("Foo-Bold", "Foo")]
    [Arguments("FooBold", "FooBold")]
    [Arguments("Foo  Bar", "Foo  Bar")]
    [Arguments("Semi Display", "Semi Display")]
    [Arguments("Extra Display", "Extra Display")]
    [Arguments("Regular", "")]
    [Arguments("Book", "")]
    [Arguments("Ultra", "")]
    [Arguments("Semi Bold", "")]
    [Arguments("Extra Light", "")]
    public async Task KeepsNonStyleWordsInFamilyIdentity(string subfamily, string suffix)
    {
        var bytes = ControlledTrueTypeFont.CreateSystemFace(FamilyName, subfamily, RegularWeight, false);
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        var catalog = SystemFontCatalog.FromSources([fixture.Uri.LocalPath], []);
        await Assert.That(catalog.PhysicalFamilies.Length).IsEqualTo(1);
        foreach (var family in catalog.PhysicalFamilies)
        {
            await Assert.That(family.Name).IsEqualTo(suffix.Length == 0 ? FamilyName : $"A Family {suffix}");
        }
    }

    /// <summary>WPF groups duplicate files under one family and lists the styles of each file.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitFolderKeepsRepeatedStylesFromDistinctFiles()
    {
        using var scope = SystemFontScope.CreateEmpty();
        var bytes = ControlledTrueTypeFont.CreateSystemFace(FamilyName, "Regular", RegularWeight, false);
        await File.WriteAllBytesAsync(Path.Combine(scope.Folder, "first.ttf"), bytes);
        await File.WriteAllBytesAsync(Path.Combine(scope.Folder, "second.otf"), bytes);
        var location = new Uri(scope.Folder + Path.DirectorySeparatorChar);
        var families = Fonts.GetFontFamilies(location);
        await Assert.That(families.Count).IsEqualTo(1);
        var expected = new[]
        {
            StyleSimulations.None, StyleSimulations.None,
            StyleSimulations.ItalicSimulation, StyleSimulations.ItalicSimulation,
            StyleSimulations.BoldSimulation, StyleSimulations.BoldSimulation,
            StyleSimulations.BoldItalicSimulation, StyleSimulations.BoldItalicSimulation,
        };
        var index = 0;
        foreach (var typeface in Fonts.GetTypefaces(location))
        {
            await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();
            await Assert.That(face.StyleSimulations).IsEqualTo(expected[index]);
            index++;
            await Assert.That(Path.GetFileName(face.FontUri.LocalPath)).IsEqualTo("first.ttf");
        }

        await Assert.That(index).IsEqualTo(expected.Length);
    }

    /// <summary>Distinctive subfamilies remain visible in first-file order through the public folder API.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DoesNotDiscardDistinctiveSubfamily()
    {
        using var scope = SystemFontScope.CreateEmpty();
        scope.WriteRegular("a.ttf", FamilyName);
        await File.WriteAllBytesAsync(Path.Combine(scope.Folder, "b.ttf"), ControlledTrueTypeFont.CreateSystemFace(FamilyName, "Duplicate", RegularWeight, false));
        var names = new List<string>();
        foreach (var family in Fonts.GetFontFamilies(new Uri(scope.Folder + Path.DirectorySeparatorChar)))
        {
            names.Add(family.Source.Split('#')[^1]);
        }

        await Assert.That(names.ToArray()).IsEquivalentTo(ExpectedNames, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }
}
