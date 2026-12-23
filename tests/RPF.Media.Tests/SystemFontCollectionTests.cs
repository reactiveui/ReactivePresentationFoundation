// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using TUnit.Assertions.Enums;

namespace RPF.Media.Tests;

/// <summary>Checks the collection of installed fonts that backs <see cref="Fonts.SystemFontFamilies"/> and <see cref="Fonts.SystemTypefaces"/>.</summary>
[NotInParallel]
public sealed class SystemFontCollectionTests
{
    /// <summary>The number of fixture fonts written for the timing test.</summary>
    private const int ManyFonts = 400;

    /// <summary>The longest enumeration of the fixture fonts the timing test accepts, in milliseconds.</summary>
    private const double EnumerationBudgetMilliseconds = 5000;

    /// <summary>The number of faces of the sample family.</summary>
    private const int SampleFaces = 6;

    /// <summary>The number of families in the top level of the sample directory.</summary>
    private const int TopLevelFamilies = 5;

    /// <summary>The number of faces in the top level of the sample directory.</summary>
    private const int TopLevelFaces = 18;

    /// <summary>The number of faces of a font collection file with two faces.</summary>
    private const int PairFaces = 4;

    /// <summary>The legacy name of the typographic sample family, which must not be listed.</summary>
    private const string LegacyTypoName = "Rpf Typo Light";

    /// <summary>The families of the sample directory in the order the collection lists them, followed by the system composite fonts.</summary>
    private static readonly string[] ExpectedFamilies =
    [
        SystemFontScope.Alpha, SystemFontScope.Beta, "Rpf Localized", SystemFontScope.Pair, SystemFontScope.Sample, SystemFontScope.Typo,
        "Global User Interface", "Global Monospace", "Global Sans Serif", "Global Serif",
    ];

    /// <summary>Native explicit family collection order.</summary>
    private static readonly string[] ExplicitOrder = ["Z Family", "A Family", "B Family"];

    /// <summary>The collection lists the installed families by name and then the four system composite fonts, and skips fonts it cannot read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListsInstalledFamiliesThenTheSystemCompositeFonts()
    {
        using var scope = SystemFontScope.CreateSample();

        var sources = new List<string>();
        foreach (var family in Fonts.SystemFontFamilies)
        {
            sources.Add(family.Source);
        }

        await Assert.That(sources.ToArray()).IsEquivalentTo(ExpectedFamilies, CollectionOrdering.Matching);
        await Assert.That(sources.Contains(LegacyTypoName)).IsFalse();
        await Assert.That(sources.Contains("Rpf Truncated")).IsFalse();
    }

    /// <summary>Every face of a font collection file is listed with its own weight.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListsEveryFaceOfACollectionFile()
    {
        using var scope = SystemFontScope.CreateSample();

        var weights = new List<int>();
        foreach (var typeface in Fonts.SystemTypefaces)
        {
            if (typeface.FontFamily.Source == SystemFontScope.Pair)
            {
                weights.Add(typeface.Weight.ToOpenTypeWeight());
            }
        }

        await Assert.That(weights.ToArray()).IsEquivalentTo([SystemFontScope.Regular, SystemFontScope.Bold, SystemFontScope.Regular, SystemFontScope.Bold], CollectionOrdering.Matching);
    }

    /// <summary>Weight, style and stretch of each listed typeface come from the OS/2 and head tables.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadsWeightAndStyleFromTheFontTables()
    {
        using var scope = SystemFontScope.CreateSample();

        var found = new List<string>();
        foreach (var typeface in Fonts.SystemTypefaces)
        {
            if (typeface.FontFamily.Source == SystemFontScope.Sample)
            {
                found.Add($"{typeface.Weight.ToOpenTypeWeight()}/{typeface.Style}/{typeface.Stretch}");
            }
        }

        await Assert.That(found.ToArray()).IsEquivalentTo(
            ["400/Normal/Normal", "400/Italic/Normal", "700/Normal/Normal", "400/Oblique/Normal", "700/Oblique/Normal", "700/Italic/Normal"],
            CollectionOrdering.Matching);
    }

    /// <summary>A typographic family name replaces the legacy family name, and every language of the name table is indexed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrefersTypographicNamesAndIndexesEveryLanguage()
    {
        using var scope = SystemFontScope.CreateSample();
        var catalog = SystemFontCatalog.Instance;

        var typo = FindFamily(catalog, SystemFontScope.Typo);
        await Assert.That(typo).IsNotNull();
        var names = new HashSet<string>();
        foreach (var (_, name) in typo!.Names)
        {
            _ = names.Add(name);
        }

        await Assert.That(names).IsEquivalentTo([SystemFontScope.Typo, "Rpf Typographie"]);
        await Assert.That(FindFamily(catalog, LegacyTypoName)).IsNull();
        await Assert.That(typo.Faces[0].FaceNames[0].Text).IsEqualTo("Light");
    }

    /// <summary>Fonts in subdirectories are found, and a font in two directories is listed once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadsSubdirectoriesAndListsDuplicateFacesOnce()
    {
        using var scope = SystemFontScope.CreateSample();
        scope.WriteRegular("copy/RpfSample-Regular-Copy.ttf", SystemFontScope.Sample);
        scope.Activate();

        var count = 0;
        foreach (var typeface in Fonts.SystemTypefaces)
        {
            if (typeface.FontFamily.Source == SystemFontScope.Sample)
            {
                count++;
            }
        }

        await Assert.That(count).IsEqualTo(SampleFaces);
    }

    /// <summary>Native WPF synthesizes bold only within the inclusive 350 through 550 weight range.</summary>
    /// <param name="weight">The physical weight.</param>
    /// <param name="expectedCount">The enumerated face count.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(349, 2)]
    [Arguments(350, 4)]
    [Arguments(550, 4)]
    [Arguments(551, 2)]
    public async Task SyntheticBoldUsesNativeWeightThreshold(int weight, int expectedCount)
    {
        using var scope = SystemFontScope.CreateEmpty();
        scope.Write("face.ttf", RPF.FontOracle.ControlledTrueTypeFont.CreateSystemFace("Threshold Family", "Regular", weight, italic: false));
        scope.Activate();
        var faces = new FontFamily("Threshold Family").GetTypefaces();
        await Assert.That(faces.Count).IsEqualTo(expectedCount);
        var actual = new List<string>();
        foreach (var face in faces)
        {
            actual.Add($"{face.Weight.ToOpenTypeWeight()}/{face.Style}");
        }

        var expected = expectedCount == PairFaces
            ? new[] { $"{weight}/Normal", $"{weight}/Oblique", "700/Normal", "700/Oblique" }
            : new[] { $"{weight}/Normal", $"{weight}/Oblique" };
        await Assert.That(actual.ToArray()).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    /// <summary>Exact allocation counts preserve italic-only families at simulation boundaries.</summary>
    /// <param name="weight">The physical weight.</param>
    /// <param name="expectedCount">The physical and simulated face count.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(349, 1)]
    [Arguments(350, 2)]
    [Arguments(550, 2)]
    [Arguments(551, 1)]
    public async Task ItalicSyntheticCountsMatchWeightBoundaries(int weight, int expectedCount)
    {
        using var scope = SystemFontScope.CreateEmpty();
        scope.Write("italic.ttf", RPF.FontOracle.ControlledTrueTypeFont.CreateSystemFace("Boundary Family", "Italic", weight, italic: true));
        scope.Activate();
        var faces = new FontFamily("Boundary Family").GetTypefaces();
        await Assert.That(faces.Count).IsEqualTo(expectedCount);
        var index = 0;
        foreach (var face in faces)
        {
            await Assert.That(face.Style).IsEqualTo(FontStyles.Italic);
            await Assert.That(face.Weight.ToOpenTypeWeight()).IsEqualTo(index == 0 ? weight : FontWeights.Bold.ToOpenTypeWeight());
            index++;
        }
    }

    /// <summary>Explicit collections retain the file collection order observed in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitFamiliesFollowSourceOrder()
    {
        using var scope = SystemFontScope.CreateEmpty();
        scope.WriteRegular("a.ttf", "Z Family");
        scope.WriteRegular("b.ttf", "A Family");
        scope.WriteRegular("c.ttf", "B Family");
        var actual = new List<string>();
        foreach (var family in Fonts.GetFontFamilies(new Uri(scope.Folder + Path.DirectorySeparatorChar)))
        {
            actual.Add(family.Source.Split('#')[^1]);
        }

        await Assert.That(actual.ToArray()).IsEquivalentTo(ExplicitOrder, CollectionOrdering.Matching);
    }

    /// <summary>A directory with several fonts yields every family, and a collection file yields all of its faces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesDirectoriesWithSeveralFontsAndCollectionFiles()
    {
        using var scope = SystemFontScope.CreateSample();
        var directory = new Uri(scope.Folder + Path.DirectorySeparatorChar).AbsoluteUri;
        var collection = new Uri(Path.Combine(scope.Folder, "pair.ttc")).AbsoluteUri;

        var families = Fonts.GetFontFamilies(directory);
        var typefaces = Fonts.GetTypefaces(directory);
        var collectionFamilies = Fonts.GetFontFamilies(collection);
        var collectionTypefaces = Fonts.GetTypefaces(collection);

        await Assert.That(families.Count).IsEqualTo(TopLevelFamilies);
        await Assert.That(typefaces.Count).IsEqualTo(TopLevelFaces);
        await Assert.That(collectionFamilies.Count).IsEqualTo(1);
        await Assert.That(collectionTypefaces.Count).IsEqualTo(PairFaces);
        await Assert.That(typefaces.IsReadOnly).IsTrue();
    }

    /// <summary>A family listed from a directory resolves to the face with the requested index in a collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocatedFamiliesResolveFacesOfACollection()
    {
        using var scope = SystemFontScope.CreateSample();
        var directory = new Uri(scope.Folder + Path.DirectorySeparatorChar).AbsoluteUri;
        FontFamily? pair = null;
        foreach (var family in Fonts.GetFontFamilies(directory))
        {
            if (family.Source.EndsWith($"#{SystemFontScope.Pair}", StringComparison.Ordinal))
            {
                pair = family;
            }
        }

        await Assert.That(pair).IsNotNull();
        var bold = new Typeface(pair!, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        await Assert.That(bold.TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(face.Weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(face.FontUri.Fragment).IsEqualTo("#1");
        await Assert.That(pair!.GetTypefaces().Count).IsEqualTo(PairFaces);
    }

    /// <summary>Enumerating hundreds of fonts reads only the headers and stays well inside the time budget.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesHundredsOfFontsQuickly()
    {
        using var scope = SystemFontScope.CreateEmpty();
        for (var i = 0; i < ManyFonts; i++)
        {
            scope.WriteRegular($"font{i}.ttf", $"Rpf Many {i}");
        }

        var start = Stopwatch.GetTimestamp();
        var catalog = SystemFontCatalog.FromDirectories([scope.Folder], recurse: true, includesComposites: true);
        var elapsed = Stopwatch.GetElapsedTime(start);

        await TestContext.Current!.OutputWriter.WriteLineAsync($"Enumerated {catalog.PhysicalFamilies.Length} fixture fonts in {elapsed.TotalMilliseconds:F0} ms.");
        await Assert.That(catalog.PhysicalFamilies.Length).IsEqualTo(ManyFonts);
        await Assert.That(elapsed.TotalMilliseconds < EnumerationBudgetMilliseconds).IsTrue();
    }

    /// <summary>On the machine's own fonts every enumerated family lists its faces and resolves without throwing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryFamilyOfTheMachineCollectionResolves()
    {
        var start = Stopwatch.GetTimestamp();
        var families = Fonts.SystemFontFamilies;
        var elapsed = Stopwatch.GetElapsedTime(start);
        await TestContext.Current!.OutputWriter.WriteLineAsync($"Enumerated {families.Count} system families in {elapsed.TotalMilliseconds:F0} ms.");

        await Assert.That(families.Count > 0).IsTrue();
        foreach (var family in families)
        {
            await Assert.That(family.GetTypefaces().Count > 0).IsTrue();
            _ = new Typeface(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal).TryGetGlyphTypeface(out _);
        }
    }

    /// <summary>Finds a family by its primary name.</summary>
    /// <param name="catalog">The collection.</param>
    /// <param name="name">The family name.</param>
    /// <returns>The family, or null.</returns>
    private static SystemFontFamily? FindFamily(SystemFontCatalog catalog, string name)
    {
        foreach (var family in catalog.PhysicalFamilies)
        {
            if (family.Name == name)
            {
                return family;
            }
        }

        return null;
    }
}
