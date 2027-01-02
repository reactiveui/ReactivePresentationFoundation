// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.IO.Packaging;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using RPF.FontOracle;
using RPF.Media.Tests;

namespace RPF.FontsAot;

/// <summary>Checks bounded font enumeration and usage with controlled font files.</summary>
[NotInParallel]
public sealed class FontsAotTests
{
    /// <summary>Regular, oblique, bold and bold oblique from one upright regular face.</summary>
    private const int SimulatedFaceCount = 4;

    /// <summary>The controlled regular face name.</summary>
    private const string RegularFaceName = "Regular";

    /// <summary>The OpenType legacy face name identifier.</summary>
    private const int LegacyFaceNameId = 2;

    /// <summary>The OpenType weight-width-slope family name identifier.</summary>
    private const int WwsFamilyNameId = 21;

    /// <summary>The Windows Big5 name encoding identifier.</summary>
    private const int WindowsBig5Encoding = 4;

    /// <summary>The rendering size used by the run.</summary>
    private const int RenderingSize = 10;

    /// <summary>The French language identifier in the OpenType name table.</summary>
    private const int FrenchLanguageId = 0x040c;

    /// <summary>Enumerates and records a controlled standalone font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "The fixture checks related operations on the same temporary font.")]
    public async Task EnumeratesAndRecordsStandaloneFont()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-aot-font-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "fixture.ttf");
            var bytes = ControlledTrueTypeFont.CreateFamilyNames(new(1, "Aot Family"), new(LegacyFaceNameId, RegularFaceName));
            await File.WriteAllBytesAsync(path, bytes);
            var uri = new Uri(path);
            var families = Fonts.GetFontFamilies(uri.AbsoluteUri);
            var typefaces = Fonts.GetTypefaces(uri.AbsoluteUri);
            await Assert.That(families.Count).IsEqualTo(1);
            await Assert.That(typefaces.Count).IsEqualTo(SimulatedFaceCount);
            using var familyEnumerator = families.GetEnumerator();
            await Assert.That(familyEnumerator.MoveNext()).IsTrue();
            var language = XmlLanguage.GetLanguage("en-US");
            await Assert.That(familyEnumerator.Current.FamilyNames[language]).IsEqualTo("Aot Family");
            using var typefaceEnumerator = typefaces.GetEnumerator();
            await Assert.That(typefaceEnumerator.MoveNext()).IsTrue();
            await Assert.That(typefaceEnumerator.Current.TryGetGlyphTypeface(out var resolvedFace)).IsTrue();
            await Assert.That(resolvedFace.FontUri).IsEqualTo(uri);
            await Assert.That(typefaceEnumerator.Current.FaceNames[language]).IsEqualTo(RegularFaceName);
            var definitions = familyEnumerator.Current.FamilyTypefaces;
            await Assert.That(definitions.IsReadOnly).IsTrue();
            await Assert.That(definitions.Count).IsEqualTo(SimulatedFaceCount);
            await Assert.That(() => definitions[0].Style = FontStyles.Italic).ThrowsExactly<NotSupportedException>();
            await Assert.That(Fonts.GetFontFamilies(uri).Count).IsEqualTo(1);
            await Assert.That(Fonts.GetTypefaces(uri).Count).IsEqualTo(SimulatedFaceCount);
            var face = new GlyphTypeface(uri);
            var mapped = new FontFamily();
            mapped.FamilyMaps.Add(new() { Target = familyEnumerator.Current.Source });
            var mappedTypeface = new Typeface(mapped, face.Style, face.Weight, face.Stretch);
            await Assert.That(mappedTypeface.TryGetGlyphTypeface(out var mappedFace)).IsTrue();
            await Assert.That(mappedFace.FontUri).IsEqualTo(uri);
            var run = new GlyphRun(1);
            var initialization = (ISupportInitialize)run;
            initialization.BeginInit();
            run.GlyphTypeface = face;
            run.GlyphIndices = [1];
            run.AdvanceWidths = [1];
            run.FontRenderingEmSize = RenderingSize;
            initialization.EndInit();
            var manager = new FontEmbeddingManager();
            manager.RecordUsage(run);
            await Assert.That(manager.GetUsedGlyphs(uri).Contains(1)).IsTrue();
            var baseUri = new Uri(uri, "doc.xaml");
            var first = new FontFamily(baseUri, "./#Aot Family");
            var second = new FontFamily(baseUri, "./#AOT FAMILY");
            await Assert.That(first.Equals(second)).IsTrue();
            await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
            var anonymous = new FontFamily();
            await Assert.That(anonymous.Source).IsNull();
            anonymous.FamilyNames.Add(language, "Anonymous");
            await Assert.That(anonymous.FamilyNames[language]).IsEqualTo("Anonymous");
            await Assert.That(anonymous.Equals(new FontFamily())).IsFalse();
            await Assert.That(new FontFamily(string.Empty).Equals(anonymous)).IsTrue();
            anonymous.FamilyMaps.Add(new FontFamilyMap { Target = "Arial" });
            await Assert.That(anonymous.FamilyMaps.Count).IsEqualTo(1);
            const double compositeHeight = 0.6;
            anonymous.FamilyTypefaces.Add(new() { CapsHeight = compositeHeight });
            await Assert.That(anonymous.GetTypefaces().Count).IsEqualTo(1);
            var compositeTypeface = new Typeface(anonymous, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
            await Assert.That(compositeTypeface.CapsHeight).IsEqualTo(compositeHeight);
            await Assert.That(familyEnumerator.Current.GetTypefaces().Count).IsEqualTo(SimulatedFaceCount);
            const double baseline = 0.75;
            const double lineSpacing = 1.5;
            anonymous.Baseline = baseline;
            anonymous.LineSpacing = lineSpacing;
            await Assert.That(anonymous.Baseline).IsEqualTo(baseline);
            await Assert.That(anonymous.LineSpacing).IsEqualTo(lineSpacing);
            await Assert.That(() => anonymous.LineSpacing = 0).ThrowsExactly<ArgumentException>();

            await CheckLocalizedNamesAsync(directory);
            await CheckTypographicFamilyMetricsAsync(directory);

            const byte endChar = 14;
            var cffPath = Path.Combine(directory, "fixture.otf");
            await File.WriteAllBytesAsync(cffPath, ControlledTrueTypeFont.CreateCff([endChar]));
            await Assert.That(Fonts.GetFontFamilies(new Uri(cffPath).AbsoluteUri).Count).IsEqualTo(1);
            await Assert.That(Fonts.GetTypefaces(new Uri(cffPath).AbsoluteUri).Count).IsEqualTo(SimulatedFaceCount);

            var ttePath = Path.Combine(directory, "fixture.tte");
            await File.WriteAllBytesAsync(ttePath, bytes);
            await Assert.That(Fonts.GetFontFamilies(new Uri(ttePath).AbsoluteUri).Count).IsEqualTo(1);
            await Assert.That(Fonts.GetTypefaces(new Uri(ttePath).AbsoluteUri).Count).IsEqualTo(SimulatedFaceCount);

            await CheckMacNameAsync(directory);
            await CheckCollectionAsync(directory);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Reads a composite font file from a directory in the presentation assembly and uses its names, metrics, typefaces and maps.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadsCompositeFontFile()
    {
        const string text = """
            <FontFamily xmlns="http://schemas.microsoft.com/winfx/2006/xaml/composite-font" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                        xmlns:s="clr-namespace:System;assembly=mscorlib" Baseline="0.75" LineSpacing="1.4">
              <FontFamily.FamilyNames><s:String x:Key="en-US">Aot Composite</s:String></FontFamily.FamilyNames>
              <FontFamily.FamilyTypefaces><FamilyTypeface Weight="Bold" XHeight="0.45" /></FontFamily.FamilyTypefaces>
              <FontFamily.FamilyMaps><FontFamilyMap Unicode="0041-005A" Target="Aot Other" Scale="1.5" /></FontFamily.FamilyMaps>
            </FontFamily>
            """;
        const double baseline = 0.75;
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-aot-composite-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory, "aot.compositefont"), text);
            var uri = new Uri(directory + Path.DirectorySeparatorChar);
            var families = Fonts.GetFontFamilies(uri);
            await Assert.That(families.Count).IsEqualTo(1);
            var family = new FontFamily(uri, "./#Aot Composite");
            await Assert.That(family.Baseline).IsEqualTo(baseline);
            await Assert.That(family.GetTypefaces().Count).IsEqualTo(1);
            await Assert.That(Fonts.GetTypefaces(uri).Count).IsEqualTo(1);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Reads CFF outlines, a general font matrix, host-dependent name languages, bold simulation and a CFF subset in the presentation assembly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadsCffOutlinesNamesAndSubsets()
    {
        const double size = 1000;
        const double halfUnit = 0.5;
        const double horizontalScale = 0.0005;
        const double verticalScale = 0.001;
        const ushort glyph = 1;
        const string notice = "Aot Notice";
        byte[] program = [189, 139, 21, 239, 139, 139, 239, 5, 14];
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-aot-cff-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "cff.otf");
            await File.WriteAllBytesAsync(path, ControlledTrueTypeFont.CreateCff(program, topDictionary: ControlledTrueTypeFont.CffFontMatrix(horizontalScale, verticalScale)));
            var face = new GlyphTypeface(new Uri(path));
            var outline = face.GetGlyphOutline(glyph, size, size);
            var empty = outline.IsEmpty();
            var width = outline.Bounds.Width;
            await Assert.That(empty).IsFalse();
            var bold = new GlyphTypeface(new Uri(path), StyleSimulations.BoldSimulation).GetGlyphOutline(glyph, size, size);
            await Assert.That(bold.Bounds.Width).IsGreaterThan(width);
            var subsetPath = Path.Combine(directory, "subset.otf");
            await File.WriteAllBytesAsync(subsetPath, face.ComputeSubset([glyph]));
            var subset = new GlyphTypeface(new Uri(subsetPath));
            await Assert.That(subset.GetGlyphOutline(glyph, size, size).Bounds.Width).IsEqualTo(width).Within(halfUnit);
            var namesPath = Path.Combine(directory, "names.ttf");
            await File.WriteAllBytesAsync(namesPath, ControlledTrueTypeFont.CreateFamilyNames([new(0, notice, Language: 0)]));
            var copyrights = new GlyphTypeface(new Uri(namesPath)).Copyrights;
            await Assert.That(copyrights.Count).IsEqualTo(1);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Reads the named instances and outlines of a variable font, a variation sequence map and a legacy code page map in the presentation assembly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadsVariableFontsVariationSequencesAndLegacyMaps()
    {
        const double size = 1000;
        const double tolerance = 0.01;
        const int heavyInstance = 3;
        const int instanceCount = 4;
        const int stylesPerInstance = 2;
        const int hiraganaA = 0x3042;
        const ushort mappedGlyph = 1;
        const int shiftJisHiraganaA = 0x82A0;
        const int variationSelector = 0xFE00;
        const int unicodeEncoding = 1;
        const int variationEncoding = 5;
        const int shiftJisEncoding = 2;
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-aot-variable-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "variable.ttf");
            await File.WriteAllBytesAsync(path, VariableFontFixture.Create("Aot Variable"));
            var location = new Uri(path).AbsoluteUri;
            await Assert.That(Fonts.GetTypefaces(location).Count).IsEqualTo(instanceCount * stylesPerInstance);
            var heavy = new GlyphTypeface(new Uri($"{location}#{VariableFontFixture.InstanceFaceIndex(heavyInstance)}"));
            var bounds = heavy.GetGlyphOutline(VariableFontFixture.SquareGlyph, size, 0).Bounds;
            await Assert.That(bounds.Width).IsEqualTo(VariableFontFixture.SquareWidth + VariableFontFixture.SquareWidening).Within(tolerance);
            await Assert.That(heavy.Weight.ToOpenTypeWeight()).IsEqualTo(VariableFontFixture.HeavyWeight);

            var sequences = SyntheticCmap.Format14((variationSelector, [(VariableFontFixture.FirstCharacter, 0)], [(VariableFontFixture.FirstCharacter, 1)]));
            var unicode = SyntheticSfnt.CmapFormat6(VariableFontFixture.FirstCharacter, 1);
            var cmap = SyntheticSfnt.Cmap((SyntheticSfnt.WindowsPlatform, unicodeEncoding, unicode), (SyntheticSfnt.UnicodePlatform, variationEncoding, sequences));
            var variationPath = Path.Combine(directory, "variation.ttf");
            await File.WriteAllBytesAsync(variationPath, SyntheticSfnt.WithTable(VariableFontFixture.Create("Aot Sequences"), SyntheticSfnt.CmapTag, cmap));
            await Assert.That(new GlyphTypeface(new Uri(variationPath)).CharacterToGlyphMap[VariableFontFixture.FirstCharacter]).IsEqualTo(mappedGlyph);

            var legacy = SyntheticCmap.Format2(new Dictionary<int, int>(), new Dictionary<int, int> { [shiftJisHiraganaA] = 1 });
            var legacyCmap = SyntheticSfnt.Cmap((SyntheticSfnt.WindowsPlatform, shiftJisEncoding, legacy));
            var legacyPath = Path.Combine(directory, "legacy.ttf");
            await File.WriteAllBytesAsync(legacyPath, SyntheticSfnt.WithTable(VariableFontFixture.Create("Aot Legacy"), SyntheticSfnt.CmapTag, legacyCmap));
            await Assert.That(new GlyphTypeface(new Uri(legacyPath)).CharacterToGlyphMap[hiraganaA]).IsEqualTo(mappedGlyph);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Checks signed-gap typographic family metrics in the presentation assembly.</summary>
    /// <param name="directory">The fixture directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckTypographicFamilyMetricsAsync(string directory)
    {
        const double expectedBaseline = 0.601;
        const double expectedLineSpacing = 0.732;
        var path = Path.Combine(directory, "metrics.ttf");
        var bytes = ControlledTrueTypeFont.CreateLineMetrics([0x3E8, 0x2BD, -0xD3, 0, 0x259, -0x83, 0, 0x38F, 0x137, 0x80, -1, 0x04]);
        await File.WriteAllBytesAsync(path, bytes);
        using var enumerator = Fonts.GetFontFamilies(new Uri(path).AbsoluteUri).GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current.Baseline).IsEqualTo(expectedBaseline);
        await Assert.That(enumerator.Current.LineSpacing).IsEqualTo(expectedLineSpacing);
        var composite = new FontFamily();
        composite.FamilyMaps.Add(new() { Target = enumerator.Current.Source });
        await Assert.That(composite.Baseline).IsEqualTo(expectedBaseline);
        await Assert.That(composite.LineSpacing).IsEqualTo(expectedLineSpacing);
        const double positiveGapBaseline = 0.6275;
        const double positiveGapLineSpacing = 0.785;
        var positivePath = Path.Combine(directory, "metrics-gap.ttf");
        var positiveBytes = ControlledTrueTypeFont.CreateLineMetrics([0x3E8, 0x2BD, -0xD3, 0, 0x259, -0x83, 0x35, 0x38F, 0x137, 0x80, -1, 0x04]);
        await File.WriteAllBytesAsync(positivePath, positiveBytes);
        using var positiveEnumerator = Fonts.GetFontFamilies(new Uri(positivePath).AbsoluteUri).GetEnumerator();
        await Assert.That(positiveEnumerator.MoveNext()).IsTrue();
        await Assert.That(positiveEnumerator.Current.Baseline).IsEqualTo(positiveGapBaseline);
        await Assert.That(positiveEnumerator.Current.LineSpacing).IsEqualTo(positiveGapLineSpacing);
        const double negativeGapBaseline = 0.6005;
        const double negativeGapLineSpacing = 0.731;
        var negativePath = Path.Combine(directory, "metrics-negative-gap.ttf");
        var negativeBytes = ControlledTrueTypeFont.CreateLineMetrics([0x3E8, 0x2BD, -0xD3, 0, 0x259, -0x83, -1, 0x38F, 0x137, 0x80, -1, 0x04]);
        await File.WriteAllBytesAsync(negativePath, negativeBytes);
        using var negativeEnumerator = Fonts.GetFontFamilies(new Uri(negativePath).AbsoluteUri).GetEnumerator();
        await Assert.That(negativeEnumerator.MoveNext()).IsTrue();
        await Assert.That(negativeEnumerator.Current.Baseline).IsEqualTo(negativeGapBaseline);
        await Assert.That(negativeEnumerator.Current.LineSpacing).IsEqualTo(negativeGapLineSpacing);
    }

    /// <summary>Enumerates a registered application package font in the presentation assembly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Ordering", "SST1202", Justification = "The package test follows the related standalone fixture helper.")]
    public async Task EnumeratesApplicationPackageFont()
    {
        var packageUri = new Uri("application://");
        await using var storage = new MemoryStream();
        using var package = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        PackageStore.AddPackage(packageUri, package);
        try
        {
            var partUri = new Uri("/fonts/fixture.ttf", UriKind.Relative);
            await using (var stream = package.CreatePart(partUri, "application/vnd.ms-opentype").GetStream(FileMode.Create, FileAccess.Write))
            {
                var bytes = ControlledTrueTypeFont.CreateFamilyNames(new(1, "Package Family"), new(LegacyFaceNameId, RegularFaceName));
                await stream.WriteAsync(bytes);
            }

            var baseUri = PackUriHelper.Create(packageUri, new("/document.xaml", UriKind.Relative));
            var families = Fonts.GetFontFamilies(baseUri, "fonts/fixture.ttf");
            await Assert.That(families.Count).IsEqualTo(1);
            using var familyEnumerator = families.GetEnumerator();
            await Assert.That(familyEnumerator.MoveNext()).IsTrue();
            await Assert.That(familyEnumerator.Current.FamilyNames[XmlLanguage.GetLanguage("en-US")]).IsEqualTo("Package Family");
            await Assert.That(Fonts.GetTypefaces(baseUri, "fonts/fixture.ttf").Count).IsEqualTo(SimulatedFaceCount);
            await Assert.That(Fonts.GetFontFamilies(baseUri, "fonts/ignored.txt").Count).IsEqualTo(0);
            await Assert.That(Fonts.GetTypefaces(baseUri, "fonts/ignored.txt").Count).IsEqualTo(0);
            await Assert.That(Fonts.GetFontFamilies(baseUri, "fonts/").Count).IsEqualTo(1);
            await Assert.That(Fonts.GetTypefaces(baseUri, "fonts/").Count).IsEqualTo(SimulatedFaceCount);

            const byte endChar = 14;
            var cffUri = new Uri("/fonts/fixture.otf", UriKind.Relative);
            await using (var stream = package.CreatePart(cffUri, "application/vnd.ms-opentype").GetStream(FileMode.Create, FileAccess.Write))
            {
                await stream.WriteAsync(ControlledTrueTypeFont.CreateCff([endChar]));
            }

            await Assert.That(Fonts.GetFontFamilies(baseUri, "fonts/fixture.otf").Count).IsEqualTo(1);
            await Assert.That(Fonts.GetTypefaces(baseUri, "fonts/fixture.otf").Count).IsEqualTo(SimulatedFaceCount);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Checks localized Windows and Macintosh family names in the presentation assembly.</summary>
    /// <param name="directory">The fixture directory.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task CheckLocalizedNamesAsync(string directory)
    {
        const string frenchFamily = "Famille";
        const string englishFamily = "Family";
        var path = Path.Combine(directory, "french.ttf");
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, frenchFamily, FrenchLanguageId),
            new(1, englishFamily, Encoding: WindowsBig5Encoding),
            new(1, englishFamily, Language: 0, Platform: 1, Encoding: 0),
            new(WwsFamilyNameId, frenchFamily, FrenchLanguageId),
            new(WwsFamilyNameId, englishFamily),
            new(LegacyFaceNameId, "Normal", FrenchLanguageId));
        await File.WriteAllBytesAsync(path, bytes);
        await Assert.That(Fonts.GetFontFamilies(new Uri(path).AbsoluteUri).Count).IsEqualTo(1);
    }

    /// <summary>Checks matching ASCII Macintosh Roman names in the presentation assembly.</summary>
    /// <param name="directory">The fixture directory.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task CheckMacNameAsync(string directory)
    {
        const string familyName = "Mac Family";
        var path = Path.Combine(directory, "mac.ttf");
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, familyName),
            new(1, familyName, Language: 0, Platform: 1, Encoding: 0),
            new(LegacyFaceNameId, RegularFaceName));
        await File.WriteAllBytesAsync(path, bytes);
        await Assert.That(Fonts.GetFontFamilies(new Uri(path).AbsoluteUri).Count).IsEqualTo(1);

        var accentedBytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, "Café"),
            new(1, "CafX", Language: 0, Platform: 1, Encoding: 0),
            new(LegacyFaceNameId, RegularFaceName));
        var offset = accentedBytes.AsSpan().IndexOf("CafX"u8);
        await Assert.That(offset).IsGreaterThanOrEqualTo(0);
        const int accentOffset = 3;
        accentedBytes[offset + accentOffset] = 0x8e;
        var accentedPath = Path.Combine(directory, "accented.ttf");
        await File.WriteAllBytesAsync(accentedPath, accentedBytes);
        await Assert.That(Fonts.GetFontFamilies(new Uri(accentedPath).AbsoluteUri).Count).IsEqualTo(1);
    }

    /// <summary>Checks a one-face collection in the presentation assembly.</summary>
    /// <param name="directory">The fixture directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckCollectionAsync(string directory)
    {
        const int faceCountOffset = 11;
        var bytes = ControlledTrueTypeFont.CreateCollection(false, Guid.NewGuid().ToString("N"));
        bytes[faceCountOffset] = 1;
        var path = Path.Combine(directory, "collection.ttc");
        await File.WriteAllBytesAsync(path, bytes);
        await Assert.That(Fonts.GetFontFamilies(new Uri(path).AbsoluteUri).Count).IsEqualTo(1);
        await Assert.That(Fonts.GetTypefaces(new Uri(path).AbsoluteUri).Count).IsEqualTo(SimulatedFaceCount);
    }
}
