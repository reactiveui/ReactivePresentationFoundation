// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Windows.Markup;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks composite font files found in explicit font locations, and the maps of composite families as sources of fallback faces.</summary>
[NotInParallel]
public sealed class CompositeFontLocationTests
{
    /// <summary>The name of the composite family of the fixture file.</summary>
    private const string Composite = "Rpf Composite";

    /// <summary>The name of the physical family next to the composite font file.</summary>
    private const string Physical = "Rpf Physical";

    /// <summary>The baseline of the fixture composite font in em units.</summary>
    private const double Baseline = 0.75;

    /// <summary>The line spacing of the fixture composite font in em units.</summary>
    private const double LineSpacing = 1.4;

    /// <summary>The x-height of the fixture typeface in em units.</summary>
    private const double XHeight = 0.45;

    /// <summary>The code point of the Latin capital letter A, which the fixture fonts cover.</summary>
    private const int LatinA = 0x41;

    /// <summary>The number of families of the fixture folder: the physical family and the composite font.</summary>
    private const int FolderFamilies = 2;

    /// <summary>A directory with a font and a composite font file lists both families.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectoryListsCompositeFontFamilies()
    {
        using var folder = CompositeFolder.Create();

        var families = Fonts.GetFontFamilies(folder.Uri);

        await Assert.That(families.Count).IsEqualTo(FolderFamilies);
        await Assert.That(CountFamilies(families, Physical)).IsEqualTo(1);
        await Assert.That(CountFamilies(families, Composite)).IsEqualTo(1);
    }

    /// <summary>The typefaces of a directory include the typeface definitions of a composite font file.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectoryListsCompositeTypefaces()
    {
        using var folder = CompositeFolder.Create();

        var typefaces = Fonts.GetTypefaces(folder.Uri);
        var physicalFaces = new List<(FontWeight Weight, FontStyle Style)>();
        var weights = new List<FontWeight>();
        foreach (var typeface in typefaces)
        {
            if (typeface.FontFamily.Source!.EndsWith($"#{Composite}", StringComparison.Ordinal))
            {
                weights.Add(typeface.Weight);
            }
            else if (typeface.FontFamily.Source!.EndsWith($"#{Physical}", StringComparison.Ordinal))
            {
                physicalFaces.Add((typeface.Weight, typeface.Style));
            }
        }

        (FontWeight, FontStyle)[] expected =
        [
            (FontWeights.Normal, FontStyles.Normal),
            (FontWeights.Normal, FontStyles.Oblique),
            (FontWeights.Bold, FontStyles.Normal),
            (FontWeights.Bold, FontStyles.Oblique),
        ];
        await Assert.That(physicalFaces).IsEquivalentTo(expected);
        await Assert.That(typefaces.Count).IsEqualTo(expected.Length + weights.Count);
        await Assert.That(weights.Count).IsEqualTo(FolderFamilies);
        await Assert.That(weights[1]).IsEqualTo(FontWeights.Bold);
    }

    /// <summary>A composite font file of its own is a location.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FileLocationListsTheCompositeFont()
    {
        using var folder = CompositeFolder.Create();

        var families = Fonts.GetFontFamilies(new Uri(Path.Combine(folder.Path, "rpf.compositefont")).AbsoluteUri);

        await Assert.That(families.Count).IsEqualTo(1);
    }

    /// <summary>A family named by a composite font file reports the names, metrics and typefaces of the file.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamedFamilyReportsTheFileContent()
    {
        using var folder = CompositeFolder.Create();

        var family = new FontFamily(folder.Uri, $"./#{Composite}");

        await Assert.That(family.Baseline).IsEqualTo(Baseline);
        await Assert.That(family.LineSpacing).IsEqualTo(LineSpacing);
        await Assert.That(family.FamilyNames[XmlLanguage.GetLanguage("fr-FR")]).IsEqualTo("Rpf Composite Fr");
        await Assert.That(family.GetTypefaces().Count).IsEqualTo(FolderFamilies);
        await Assert.That(new FontFamily(folder.Uri, "./#Rpf Composite Fr").Baseline).IsEqualTo(Baseline);
    }

    /// <summary>A typeface of a composite font file has composite metrics from its typeface definition and no glyph typeface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypefaceUsesTheTypefaceDefinition()
    {
        using var scope = SystemFontScope.CreateSample();
        using var folder = CompositeFolder.Create();

        var typeface = new Typeface(new FontFamily(folder.Uri, $"./#{Composite}"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

        await Assert.That(typeface.TryGetGlyphTypeface(out _)).IsFalse();
        await Assert.That(typeface.XHeight).IsEqualTo(XHeight);
        await Assert.That(typeface.TryGetFallbackMaps(out var maps, out var key)).IsTrue();
        await Assert.That(maps.Count).IsEqualTo(FolderFamilies);
        await Assert.That(key).IsNotNull();
    }

    /// <summary>The maps of a composite font file choose the installed family of a character.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MapsChooseTheFallbackFace()
    {
        using var scope = SystemFontScope.CreateEmpty();
        scope.WriteRegular("alpha.ttf", SystemFontScope.Alpha);
        scope.WriteRegular("beta.ttf", SystemFontScope.Beta);
        scope.Activate();
        using var folder = CompositeFolder.Create();
        var typeface = new Typeface(new FontFamily(folder.Uri, $"./#{Composite}"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        await Assert.That(typeface.TryGetFallbackMaps(out var maps, out var key)).IsTrue();

        var query = new FallbackQuery(LatinA, null, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var found = SystemFontCatalog.Instance.TryResolveFallbackFace(maps, key, query, out var alpha);
        var other = SystemFontCatalog.Instance.TryResolveFallbackFace(maps, key, query with { CodePoint = 'B' }, out var beta);

        await Assert.That(found).IsTrue();
        await Assert.That(other).IsTrue();
        await Assert.That(HasFamilyName(alpha!, SystemFontScope.Alpha)).IsTrue();
        await Assert.That(HasFamilyName(beta!, SystemFontScope.Beta)).IsTrue();
    }

    /// <summary>Changing the maps of an anonymous family keeps the first resolved family and its metrics, as WPF caches them once; assigned metrics win.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingMapsKeepsTheFirstResolvedFamily()
    {
        using var scope = SystemFontScope.CreateSample();
        var composite = new FontFamily();
        composite.FamilyMaps.Add(new() { Target = SystemFontScope.Sample });
        var baseline = composite.Baseline;
        var lineSpacing = composite.LineSpacing;

        composite.FamilyMaps[0] = new() { Target = SystemFontScope.Alpha };
        composite.FamilyMaps.Add(new() { Target = SystemFontScope.Beta });

        await Assert.That(composite.Baseline).IsEqualTo(baseline);
        await Assert.That(composite.LineSpacing).IsEqualTo(lineSpacing);
        await Assert.That(composite.FindFamilyMap(LatinA, null)).IsNotNull();

        composite.Baseline = Baseline;
        composite.FamilyMaps.Clear();

        await Assert.That(composite.Baseline).IsEqualTo(Baseline);
        await Assert.That(composite.FindFamilyMap(LatinA, null)).IsNull();
    }

    /// <summary>A family with no map is described by the null font rather than failing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FamilyWithoutMapsUsesTheNullFont()
    {
        using var scope = SystemFontScope.CreateSample();

        var composite = new FontFamily();

        await Assert.That(composite.LineSpacing).IsGreaterThan(0);
        await Assert.That(composite.Baseline).IsGreaterThan(0);
    }

    /// <summary>A malformed composite font file in an explicit location is reported, not skipped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MalformedFileInTheLocationIsReported()
    {
        using var folder = CompositeFolder.Create();
        await File.WriteAllTextAsync(Path.Combine(folder.Path, "bad.compositefont"), "<FontFamily");

        await Assert.That(() => Fonts.GetFontFamilies(folder.Uri)).Throws<FileFormatException>();
    }

    /// <summary>Counts the families whose source names a family.</summary>
    /// <param name="families">The families.</param>
    /// <param name="name">The family name.</param>
    /// <returns>The number of families that name it.</returns>
    private static int CountFamilies(ICollection<FontFamily> families, string name)
    {
        var count = 0;
        foreach (var family in families)
        {
            count += family.Source!.EndsWith($"#{name}", StringComparison.Ordinal) ? 1 : 0;
        }

        return count;
    }

    /// <summary>Checks whether a face has a family name in some language.</summary>
    /// <param name="face">The face.</param>
    /// <param name="name">The family name.</param>
    /// <returns>Whether one of the family names of the face equals the name.</returns>
    private static bool HasFamilyName(GlyphTypeface face, string name)
    {
        foreach (var entry in face.FamilyNames!)
        {
            if (entry.Value == name)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A temporary directory with a physical font and a composite font file.</summary>
    private sealed class CompositeFolder : IDisposable
    {
        /// <summary>The OpenType weight of a regular face.</summary>
        private const int RegularWeight = 400;

        /// <summary>The text of the fixture composite font file.</summary>
        private const string CompositeFontText = """
            <FontFamily xmlns="http://schemas.microsoft.com/winfx/2006/xaml/composite-font" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                        xmlns:s="clr-namespace:System;assembly=mscorlib" Baseline="0.75" LineSpacing="1.4">
              <FontFamily.FamilyNames>
                <s:String x:Key="en-US">Rpf Composite</s:String>
                <s:String x:Key="fr-FR">Rpf Composite Fr</s:String>
              </FontFamily.FamilyNames>
              <FontFamily.FamilyTypefaces>
                <FamilyTypeface Weight="Normal" XHeight="0.45" CapsHeight="0.65" />
                <FamilyTypeface Weight="Bold" XHeight="0.45" CapsHeight="0.65" />
              </FontFamily.FamilyTypefaces>
              <FontFamily.FamilyMaps>
                <FontFamilyMap Unicode="0041-0041" Target="Rpf Alpha" />
                <FontFamilyMap Target="Rpf Beta" />
              </FontFamily.FamilyMaps>
            </FontFamily>
            """;

        /// <summary>Initializes a new instance of the <see cref="CompositeFolder"/> class.</summary>
        /// <param name="path">The directory.</param>
        private CompositeFolder(string path)
        {
            Path = path;
            Uri = new(path + System.IO.Path.DirectorySeparatorChar);
        }

        /// <summary>Gets the directory path.</summary>
        internal string Path { get; }

        /// <summary>Gets the directory URI, which ends with a separator.</summary>
        internal Uri Uri { get; }

        /// <summary>Deletes the directory.</summary>
        public void Dispose() => Directory.Delete(Path, recursive: true);

        /// <summary>Creates the directory with its files.</summary>
        /// <returns>The folder.</returns>
        internal static CompositeFolder Create()
        {
            var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"rpf-composite-{Guid.NewGuid():N}");
            _ = Directory.CreateDirectory(path);
            File.WriteAllBytes(System.IO.Path.Combine(path, "physical.ttf"), ControlledTrueTypeFont.CreateSystemFace(Physical, "Regular", RegularWeight, italic: false));
            File.WriteAllText(System.IO.Path.Combine(path, "rpf.compositefont"), CompositeFontText);
            return new(path);
        }
    }
}
