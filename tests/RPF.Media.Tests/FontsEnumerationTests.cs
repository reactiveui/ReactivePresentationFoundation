// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks bounded standalone font family enumeration.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1486", Justification = "Locale strings remain explicit in the font contract tests.")]
public sealed class FontsEnumerationTests
{
    /// <summary>Number of regular, oblique, bold and bold oblique enumerated faces.</summary>
    private const int SimulatedFaceCount = 4;

    /// <summary>The controlled family name, including characters escaped by WPF.</summary>
    private const string FamilyName = "Example,#%";

    /// <summary>The translated controlled family name.</summary>
    private const string FrenchFamilyName = "Exemple";

    /// <summary>A conflicting family name.</summary>
    private const string DifferentFamilyName = "Different";

    /// <summary>The controlled regular face name.</summary>
    private const string RegularFaceName = "Regular";

    /// <summary>The number of faces of the controlled font collection.</summary>
    private const int CollectionFaceCount = 2;

    /// <summary>The OpenType legacy face name identifier.</summary>
    private const int LegacyFaceNameId = 2;

    /// <summary>The OpenType preferred family name identifier.</summary>
    private const int PreferredFamilyNameId = 16;

    /// <summary>The OpenType weight-width-slope family name identifier.</summary>
    private const int WwsFamilyNameId = 21;

    /// <summary>The French language identifier in the OpenType name table.</summary>
    private const int FrenchLanguageId = 0x040c;

    /// <summary>The German language identifier in the OpenType name table.</summary>
    private const int GermanLanguageId = 0x0407;

    /// <summary>The Macintosh platform identifier in the OpenType name table.</summary>
    private const int MacintoshPlatformId = 1;

    /// <summary>The Unicode platform's BMP encoding identifier.</summary>
    private const int UnicodeBmpEncodingId = 3;

    /// <summary>One simple composite map resolves to a physical typeface until definitions are materialized.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResolvesSimpleCompositeTypeface()
    {
        var fixture = CreateFixture();
        var physical = new GlyphTypeface(fixture.Uri);
        using var enumerator = Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri).GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        var composite = new FontFamily();
        composite.FamilyMaps.Add(new() { Target = enumerator.Current.Source });
        var typeface = new Typeface(composite, physical.Style, physical.Weight, physical.Stretch);
        await Assert.That(typeface.TryGetGlyphTypeface(out var resolved)).IsTrue();
        await Assert.That(resolved.FontUri).IsEqualTo(physical.FontUri);
        _ = composite.FamilyTypefaces;
        await Assert.That(typeface.TryGetGlyphTypeface(out _)).IsTrue();

        var materialized = new FontFamily();
        materialized.FamilyMaps.Add(new() { Target = enumerator.Current.Source });
        _ = materialized.FamilyTypefaces;
        var compositeTypeface = new Typeface(materialized, physical.Style, physical.Weight, physical.Stretch);
        await Assert.That(compositeTypeface.TryGetGlyphTypeface(out var compositeFace)).IsFalse();
        await Assert.That(compositeFace).IsNull();

        const double scaled = 1.5;
        var scaledFamily = new FontFamily();
        scaledFamily.FamilyMaps.Add(new() { Target = enumerator.Current.Source, Scale = scaled });
        var scaledTypeface = new Typeface(scaledFamily, physical.Style, physical.Weight, physical.Stretch);
        await Assert.That(scaledTypeface.TryGetGlyphTypeface(out _)).IsFalse();
    }

    /// <summary>Single-face typographic fonts expose physical family metrics with signed gaps.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadsTypographicPhysicalFamilyMetrics()
    {
        const double expectedBaseline = 0.601;
        const double expectedLineSpacing = 0.732;
        var bytes = ControlledTrueTypeFont.CreateLineMetrics([0x3E8, 0x2BD, -0xD3, 0, 0x259, -0x83, 0, 0x38F, 0x137, 0x80, -1, 0x04]);
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        var families = Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current.Baseline).IsEqualTo(expectedBaseline);
        await Assert.That(enumerator.Current.LineSpacing).IsEqualTo(expectedLineSpacing);
        await Assert.That(() => enumerator.Current.Baseline = 1).ThrowsExactly<NotSupportedException>();
        var nonzeroGap = ControlledTrueTypeFont.CreateLineMetrics([0x3E8, 0x2BD, -0xD3, 0, 0x259, -0x83, 0x35, 0x38F, 0x137, 0x80, -1, 0x04]);
        var other = new GlyphTypefaceContractTests.FontFixture(nonzeroGap);
        using var otherEnumerator = Fonts.GetFontFamilies(other.Uri.AbsoluteUri).GetEnumerator();
        await Assert.That(otherEnumerator.MoveNext()).IsTrue();
        const double positiveGapBaseline = 0.6275;
        const double positiveGapLineSpacing = 0.785;
        await Assert.That(otherEnumerator.Current.Baseline).IsEqualTo(positiveGapBaseline);
        await Assert.That(otherEnumerator.Current.LineSpacing).IsEqualTo(positiveGapLineSpacing);
        var composite = new FontFamily();
        composite.FamilyMaps.Add(new() { Target = enumerator.Current.Source });
        await Assert.That(composite.Baseline).IsEqualTo(expectedBaseline);
        composite.FamilyMaps[0].Target = otherEnumerator.Current.Source;
        await Assert.That(composite.LineSpacing).IsEqualTo(expectedLineSpacing);
        await Assert.That(composite.TryGetExplicitCompositeMetrics(out _, out _)).IsFalse();
        composite.Baseline = 0;
        await Assert.That(composite.Baseline).IsEqualTo(expectedBaseline);
        await Assert.That(composite.TryGetExplicitCompositeMetrics(out _, out _)).IsFalse();
        composite.Baseline = expectedBaseline;
        await Assert.That(composite.TryGetExplicitCompositeMetrics(out _, out _)).IsFalse();
        composite.LineSpacing = expectedLineSpacing;
        await Assert.That(composite.TryGetExplicitCompositeMetrics(out var explicitBaseline, out var explicitSpacing)).IsTrue();
        await Assert.That(explicitBaseline).IsEqualTo(expectedBaseline);
        await Assert.That(explicitSpacing).IsEqualTo(expectedLineSpacing);
        var negativeGap = ControlledTrueTypeFont.CreateLineMetrics([0x3E8, 0x2BD, -0xD3, 0, 0x259, -0x83, -1, 0x38F, 0x137, 0x80, -1, 0x04]);
        var negativeFixture = new GlyphTypefaceContractTests.FontFixture(negativeGap);
        using var negativeEnumerator = Fonts.GetFontFamilies(negativeFixture.Uri.AbsoluteUri).GetEnumerator();
        await Assert.That(negativeEnumerator.MoveNext()).IsTrue();
        const double negativeGapBaseline = 0.6005;
        const double negativeGapLineSpacing = 0.731;
        await Assert.That(negativeEnumerator.Current.Baseline).IsEqualTo(negativeGapBaseline);
        await Assert.That(negativeEnumerator.Current.LineSpacing).IsEqualTo(negativeGapLineSpacing);
    }

    /// <summary>Absolute file locations produce a read-only collection with an escaped family source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesStandaloneFontByAbsoluteUri()
    {
        var fixture = CreateFixture();
        var families = Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri);
        await Assert.That(families.Count).IsEqualTo(1);
        await Assert.That(families.IsReadOnly).IsTrue();
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        var family = enumerator.Current;
        var location = fixture.Uri.GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped);
        await Assert.That(family.Source).IsEqualTo($"{location}#Example,,%23%25");
        await Assert.That(family.BaseUri).IsNull();
        var language = XmlLanguage.GetLanguage("en-US");
        await Assert.That(family.FamilyNames[language]).IsEqualTo(FamilyName);
        await Assert.That(family.FamilyNames.IsReadOnly).IsFalse();
        var extraLanguage = XmlLanguage.GetLanguage("de-DE");
        family.FamilyNames.Add(extraLanguage, DifferentFamilyName);
        await Assert.That(family.FamilyNames[extraLanguage]).IsEqualTo(DifferentFamilyName);
        var equivalent = new FontFamily(family.BaseUri, family.Source);
        await Assert.That(equivalent.FamilyNames[language]).IsEqualTo(FamilyName);
        await Assert.That(equivalent.GetTypefaces().Count).IsEqualTo(SimulatedFaceCount);
        var definitions = equivalent.FamilyTypefaces;
        await Assert.That(definitions.IsReadOnly).IsTrue();
        await Assert.That(definitions.Count).IsEqualTo(SimulatedFaceCount);
        await Assert.That(() => definitions.Clear()).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => definitions.Remove(new())).ThrowsExactly<NotSupportedException>();
        var definition = definitions[0];
        await Assert.That(definition.Style).IsEqualTo(new GlyphTypeface(fixture.Uri).Style);
        await Assert.That(() => definition.Style = FontStyles.Italic).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => definition.CapsHeight = double.NaN).ThrowsExactly<ArgumentException>();
        await Assert.That(() => families.Add(family)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Filename-only locations are made relative to the supplied base URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesFontRelativeToBaseUri()
    {
        var fixture = CreateFixture();
        var baseUri = new Uri(fixture.Uri, "document.xaml");
        var families = Fonts.GetFontFamilies(baseUri, "fixture.ttf");
        await Assert.That(families.Count).IsEqualTo(1);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        var family = enumerator.Current;
        await Assert.That(family.BaseUri).IsSameReferenceAs(baseUri);
        await Assert.That(family.Source).IsEqualTo("./fixture.ttf#Example,,%23%25");
    }

    /// <summary>Argument validation precedes font source access.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidatesArguments()
    {
        await Assert.That(static () => Fonts.GetFontFamilies((string)null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => Fonts.GetFontFamilies((Uri)null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => Fonts.GetFontFamilies(null, "relative.ttf")).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => Fonts.GetFontFamilies(null, "https://example.test/font.ttf")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => Fonts.GetFontFamilies(new("relative", UriKind.Relative), "file:///font.ttf")).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => Fonts.GetTypefaces((string)null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => Fonts.GetTypefaces((Uri)null!)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => Fonts.GetTypefaces(null, "relative.ttf")).ThrowsExactly<ArgumentNullException>();
    }

    /// <summary>A standalone regular font exposes the physical face first in its read-only collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesStandaloneTypeface()
    {
        var fixture = CreateFixture();
        var physicalFace = new GlyphTypeface(fixture.Uri);
        var typefaces = Fonts.GetTypefaces(fixture.Uri.AbsoluteUri);
        await Assert.That(typefaces.Count).IsEqualTo(SimulatedFaceCount);
        await Assert.That(typefaces.IsReadOnly).IsTrue();
        using var enumerator = typefaces.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        var typeface = enumerator.Current;
        await Assert.That(typeface.Style).IsEqualTo(physicalFace.Style);
        await Assert.That(typeface.Weight).IsEqualTo(physicalFace.Weight);
        await Assert.That(typeface.Stretch).IsEqualTo(physicalFace.Stretch);
        await Assert.That(typeface.TryGetGlyphTypeface(out var resolved)).IsTrue();
        await Assert.That(resolved.FontUri).IsEqualTo(physicalFace.FontUri);
        await Assert.That(typeface.IsBoldSimulated).IsFalse();
        await Assert.That(typeface.IsObliqueSimulated).IsFalse();
        await Assert.That(typeface.CapsHeight).IsEqualTo(physicalFace.CapsHeight);
        await Assert.That(typeface.XHeight).IsEqualTo(physicalFace.XHeight);
        await Assert.That(typeface.UnderlinePosition).IsEqualTo(physicalFace.UnderlinePosition);
        await Assert.That(typeface.UnderlineThickness).IsEqualTo(physicalFace.UnderlineThickness);
        await Assert.That(typeface.StrikethroughPosition).IsEqualTo(physicalFace.StrikethroughPosition);
        await Assert.That(typeface.StrikethroughThickness).IsEqualTo(physicalFace.StrikethroughThickness);
        await Assert.That(typeface.FaceNames[XmlLanguage.GetLanguage("en-US")]).IsEqualTo(RegularFaceName);
        await Assert.That(typefaces.Contains(typeface)).IsTrue();
        await Assert.That(typefaces.Contains(new(typeface.FontFamily, typeface.Style, typeface.Weight, typeface.Stretch, null!))).IsFalse();
        await Assert.That(typefaces.Contains(null!)).IsFalse();
        var destination = new Typeface[SimulatedFaceCount];
        typefaces.CopyTo(destination, 0);
        await Assert.That(destination[0].Equals(typeface)).IsTrue();
        await Assert.That(() => typefaces.CopyTo([], 0)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => typefaces.CopyTo(null!, 0)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => typefaces.CopyTo(destination, -1)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => typefaces.Add(typeface)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Repeated count queries on a warmed picker collection do not materialize typefaces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CountingStandaloneFacesDoesNotAllocateTypefaces()
    {
        const int repetitions = 512;
        var fixture = CreateFixture();
        var faces = Fonts.GetTypefaces(fixture.Uri);
        var total = 0;
        for (var i = 0; i < repetitions; i++)
        {
            total += faces.Count;
        }

        var start = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < repetitions; i++)
        {
            total += faces.Count;
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        await Assert.That(total).IsEqualTo((repetitions + repetitions) * SimulatedFaceCount);
        await Assert.That(allocated).IsEqualTo(0L);
    }

    /// <summary>Typeface enumeration keeps the caller's base URI and location reference.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesTypefaceRelativeToBaseUri()
    {
        var fixture = CreateFixture();
        var baseUri = new Uri(fixture.Uri, "document.xaml");
        var typefaces = Fonts.GetTypefaces(baseUri, "fixture.ttf");
        using var enumerator = typefaces.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        var family = enumerator.Current.FontFamily;
        await Assert.That(family.BaseUri).IsSameReferenceAs(baseUri);
        await Assert.That(family.Source).IsEqualTo("./fixture.ttf#Example,,%23%25");
    }

    /// <summary>A directory with one supported font uses the directory reference for the family.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesSingleFontDirectory()
    {
        var fixture = CreateFixture();
        var families = Fonts.GetFontFamilies(fixture.Uri);
        await Assert.That(families.Count).IsEqualTo(1);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current.BaseUri).IsSameReferenceAs(fixture.Uri);
        await Assert.That(enumerator.Current.Source).IsEqualTo("./#Example,,%23%25");
        await Assert.That(Fonts.GetTypefaces(fixture.Uri).Count).IsEqualTo(SimulatedFaceCount);
    }

    /// <summary>Standalone TrueType and CFF outlines are accepted under either supported extension.</summary>
    /// <param name="cff">Whether the file contains CFF outlines.</param>
    /// <param name="extension">The font file extension.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, ".otf")]
    [Arguments(true, ".otf")]
    [Arguments(true, ".ttf")]
    [Arguments(true, ".OTF")]
    [Arguments(false, ".tte")]
    [Arguments(true, ".TTE")]
    public async Task EnumeratesStandaloneOpenTypeSources(bool cff, string extension)
    {
        const byte endChar = 14;
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-opentype-fonts-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, $"fixture{extension}");
            var bytes = cff
                ? ControlledTrueTypeFont.CreateCff([endChar])
                : ControlledTrueTypeFont.CreateFamilyNames(new(1, FamilyName), new(LegacyFaceNameId, RegularFaceName));
            await File.WriteAllBytesAsync(path, bytes);
            var fileUri = new Uri(path, UriKind.Absolute);
            var directoryUri = new Uri(directory + Path.DirectorySeparatorChar, UriKind.Absolute);
            await Assert.That(Fonts.GetFontFamilies(fileUri.AbsoluteUri).Count).IsEqualTo(1);
            await Assert.That(Fonts.GetTypefaces(fileUri.AbsoluteUri).Count).IsEqualTo(SimulatedFaceCount);
            await Assert.That(Fonts.GetFontFamilies(directoryUri).Count).IsEqualTo(1);
            await Assert.That(Fonts.GetTypefaces(directoryUri).Count).IsEqualTo(SimulatedFaceCount);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>A directory without font sources produces empty read-only collections.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyFontDirectoryProducesEmptyCollections()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-empty-fonts-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory, "ignored.txt"), "not a font");
            var uri = new Uri(directory + Path.DirectorySeparatorChar, UriKind.Absolute);
            var families = Fonts.GetFontFamilies(uri.AbsoluteUri);
            var typefaces = Fonts.GetTypefaces(uri.AbsoluteUri);
            await Assert.That(families.Count).IsEqualTo(0);
            await Assert.That(families.IsReadOnly).IsTrue();
            await Assert.That(typefaces.Count).IsEqualTo(0);
            await Assert.That(typefaces.IsReadOnly).IsTrue();
            Typeface[] destination = [null!];
            typefaces.CopyTo(destination, 0);
            await Assert.That(destination[0]).IsNull();
            await Assert.That(() => typefaces.CopyTo([], 0)).ThrowsExactly<ArgumentOutOfRangeException>();
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>A non-font filename is filtered without requiring the file to exist.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonFontFileLocationProducesEmptyCollections()
    {
        var path = Path.Combine(Path.GetTempPath(), $"rpf-missing-{Guid.NewGuid():N}.txt");
        var uri = new Uri(path, UriKind.Absolute);
        await Assert.That(Fonts.GetFontFamilies(uri.AbsoluteUri).Count).IsEqualTo(0);
        await Assert.That(Fonts.GetTypefaces(uri.AbsoluteUri).Count).IsEqualTo(0);
    }

    /// <summary>A directory with several font sources is read as a collection and a source that cannot be read is skipped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SkipsUnreadableFontSourceInDirectory()
    {
        var fixture = CreateFixture();
        var directory = Path.GetDirectoryName(fixture.Uri.LocalPath)!;
        var extra = Path.Combine(directory, "other.otf");
        File.WriteAllBytes(extra, []);
        try
        {
            await Assert.That(Fonts.GetFontFamilies(fixture.Uri).Count).IsEqualTo(1);
            await Assert.That(Fonts.GetTypefaces(fixture.Uri).Count).IsEqualTo(SimulatedFaceCount);
        }
        finally
        {
            File.Delete(extra);
        }
    }

    /// <summary>Collection data in a file with a TrueType name is read as a collection and not as a single standalone face.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesCollectionDataInTrueTypeNamedFile()
    {
        var bytes = ControlledTrueTypeFont.CreateCollection(false, Guid.NewGuid().ToString("N"));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        await Assert.That(Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri).Count).IsEqualTo(CollectionFaceCount);
        await Assert.That(Fonts.GetTypefaces(fixture.Uri.AbsoluteUri).Count).IsEqualTo(CollectionFaceCount * SimulatedFaceCount);
    }

    /// <summary>A one-face collection can be enumerated by file or directory.</summary>
    /// <param name="version2">Whether to build a version-two collection.</param>
    /// <param name="cff">Whether the collection uses CFF outlines.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task EnumeratesSingleFaceCollection(bool version2, bool cff)
    {
        const int faceCountOffset = 11;
        const int dsigOffset = 16;
        const int dsigLength = 12;
        var identity = Guid.NewGuid().ToString("N");
        var bytes = cff
            ? ControlledTrueTypeFont.CreateCffCollection(version2, identity)
            : ControlledTrueTypeFont.CreateCollection(version2, identity);
        bytes[faceCountOffset] = 1;
        if (version2)
        {
            Array.Clear(bytes, dsigOffset, dsigLength);
        }

        var directory = Path.Combine(Path.GetTempPath(), $"rpf-single-collection-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "fixture.ttc");
            await File.WriteAllBytesAsync(path, bytes);
            var fileUri = new Uri(path, UriKind.Absolute);
            var directoryUri = new Uri(directory + Path.DirectorySeparatorChar, UriKind.Absolute);
            await Assert.That(Fonts.GetFontFamilies(fileUri.AbsoluteUri).Count).IsEqualTo(1);
            await Assert.That(Fonts.GetTypefaces(fileUri.AbsoluteUri).Count).IsEqualTo(SimulatedFaceCount);
            await Assert.That(Fonts.GetFontFamilies(directoryUri).Count).IsEqualTo(1);
            await Assert.That(Fonts.GetTypefaces(directoryUri).Count).IsEqualTo(SimulatedFaceCount);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Matching localized legacy and preferred names use DirectWrite's first locale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesDifferentLocalizedFamilyNames()
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, FamilyName),
            new(1, FrenchFamilyName, FrenchLanguageId),
            new(1, FamilyName, Language: 0, Platform: MacintoshPlatformId, Encoding: 0),
            new(PreferredFamilyNameId, FamilyName),
            new(PreferredFamilyNameId, FrenchFamilyName, FrenchLanguageId),
            new(LegacyFaceNameId, RegularFaceName));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        var families = Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        var location = fixture.Uri.GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped);
        await Assert.That(enumerator.Current.Source).IsEqualTo($"{location}#Example,,%23%25");
        var names = enumerator.Current.FamilyNames;
        await Assert.That(names[XmlLanguage.GetLanguage("fr-FR")]).IsEqualTo(FrenchFamilyName);
        await Assert.That(names[XmlLanguage.GetLanguage("en-US")]).IsEqualTo(FamilyName);
        await Assert.That(Fonts.GetTypefaces(fixture.Uri.AbsoluteUri).Count).IsEqualTo(SimulatedFaceCount);
    }

    /// <summary>The first locale in DirectWrite order need not be English.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UsesFirstLocalizedFamilyInDirectWriteOrder()
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, FamilyName),
            new(1, "Beispiel", GermanLanguageId),
            new(LegacyFaceNameId, RegularFaceName));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        var families = Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        var location = fixture.Uri.GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped);
        await Assert.That(enumerator.Current.Source).IsEqualTo($"{location}#Beispiel");
    }

    /// <summary>Supported legacy Windows encodings use the localized family-name path.</summary>
    /// <param name="encoding">The Windows name encoding identifier.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(5)]
    public async Task EnumeratesLocalizedWindowsLegacyEncodings(int encoding)
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, FamilyName, Encoding: encoding),
            new(1, FrenchFamilyName, FrenchLanguageId),
            new(LegacyFaceNameId, RegularFaceName));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        var families = Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        var location = fixture.Uri.GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped);
        await Assert.That(enumerator.Current.Source).IsEqualTo($"{location}#Example,,%23%25");
        await Assert.That(Fonts.GetTypefaces(fixture.Uri.AbsoluteUri).Count).IsEqualTo(SimulatedFaceCount);
    }

    /// <summary>Complete localized weight-width-slope names can agree with the other family names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesLocalizedWwsFamilyNames()
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, FamilyName),
            new(1, FrenchFamilyName, FrenchLanguageId),
            new(WwsFamilyNameId, FamilyName),
            new(WwsFamilyNameId, FrenchFamilyName, FrenchLanguageId),
            new(WwsFamilyNameId, FamilyName, Language: 0, Platform: MacintoshPlatformId, Encoding: 0),
            new(LegacyFaceNameId, RegularFaceName));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        var families = Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        var location = fixture.Uri.GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped);
        await Assert.That(enumerator.Current.Source).IsEqualTo($"{location}#Example,,%23%25");
    }

    /// <summary>The family source is the first localized family name, whether or not a weight-width-slope set covers every locale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesFirstFamilyNameWhenWwsFamilyNamesAreIncomplete()
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, FamilyName),
            new(1, FrenchFamilyName, FrenchLanguageId),
            new(WwsFamilyNameId, FrenchFamilyName, FrenchLanguageId),
            new(LegacyFaceNameId, RegularFaceName));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        await AssertSingleFamilySource(fixture, "Example,,%23%25");
    }

    /// <summary>A Macintosh English record that conflicts with the Windows English name does not change the family source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConflictingMacintoshFamilyNameDoesNotChangeFamilySource()
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, FamilyName),
            new(1, FrenchFamilyName, FrenchLanguageId),
            new(1, DifferentFamilyName, Language: 0, Platform: MacintoshPlatformId, Encoding: 0),
            new(LegacyFaceNameId, RegularFaceName));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        await AssertSingleFamilySource(fixture, "Example,,%23%25");
    }

    /// <summary>A single matching family name does not need to use an English locale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesSingleNonEnglishFamilyName()
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, "Famille", FrenchLanguageId),
            new(LegacyFaceNameId, "Normal", FrenchLanguageId));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        var families = Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        var location = fixture.Uri.GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped);
        await Assert.That(enumerator.Current.Source).IsEqualTo($"{location}#Famille");
        await Assert.That(Fonts.GetTypefaces(fixture.Uri.AbsoluteUri).Count).IsEqualTo(SimulatedFaceCount);
    }

    /// <summary>Identical localized names produce the same family regardless of locale order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesMatchingNamesAcrossLocales()
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, FamilyName),
            new(1, FamilyName, FrenchLanguageId),
            new(LegacyFaceNameId, RegularFaceName));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        var families = Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri);
        await Assert.That(families.Count).IsEqualTo(1);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        var location = fixture.Uri.GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped);
        await Assert.That(enumerator.Current.Source).IsEqualTo($"{location}#Example,,%23%25");
    }

    /// <summary>The preferred family name takes the place of a different legacy name in the family source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreferredFamilyNameIsUsedWhenItDiffersFromTheLegacyName()
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, FamilyName),
            new(PreferredFamilyNameId, DifferentFamilyName),
            new(LegacyFaceNameId, RegularFaceName));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        await AssertSingleFamilySource(fixture, DifferentFamilyName);
    }

    /// <summary>A weight-width-slope family name does not change the family source, whether or not it agrees with the other family names.</summary>
    /// <param name="wwsName">The weight-width-slope family name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(FamilyName)]
    [Arguments(DifferentFamilyName)]
    public async Task WwsFamilyNameDoesNotChangeFamilySource(string wwsName)
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, FamilyName),
            new(WwsFamilyNameId, wwsName),
            new(LegacyFaceNameId, RegularFaceName));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        await AssertSingleFamilySource(fixture, "Example,,%23%25");
    }

    /// <summary>A Macintosh English family record that differs from the Windows name is a fallback for the Windows name only.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MacintoshFamilyNameDoesNotReplaceWindowsEnglishName()
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, FamilyName),
            new(1, DifferentFamilyName, Language: 0, Platform: MacintoshPlatformId, Encoding: 0),
            new(LegacyFaceNameId, RegularFaceName));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        await AssertSingleFamilySource(fixture, "Example,,%23%25");
    }

    /// <summary>Matching Unicode-platform records can accompany supported Windows names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AcceptsMatchingUnicodeFamilyNameRecord()
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, FamilyName),
            new(1, FamilyName, Language: 0, Platform: 0, Encoding: UnicodeBmpEncodingId),
            new(LegacyFaceNameId, RegularFaceName));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        await Assert.That(Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri).Count).IsEqualTo(1);
    }

    /// <summary>Matching ASCII Macintosh Roman names can accompany Windows names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AcceptsMatchingMacintoshAsciiFamilyNameRecord()
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, FamilyName),
            new(1, FamilyName, Language: 0, Platform: MacintoshPlatformId, Encoding: 0),
            new(LegacyFaceNameId, RegularFaceName));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        await Assert.That(Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri).Count).IsEqualTo(1);
        await Assert.That(Fonts.GetTypefaces(fixture.Uri.AbsoluteUri).Count).IsEqualTo(SimulatedFaceCount);
    }

    /// <summary>Matching accented Macintosh Roman records can accompany Unicode family names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AcceptsMatchingMacintoshAccentedFamilyNameRecord()
    {
        const int accentCount = 33;
        const int firstAccent = 0x80;
        const string accents = "ÄÅÇÉÑÖÜáàâäãåçéèêëíìîïñóòôöõúùûü†";
        const string placeholder = "XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX";
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, accents),
            new(1, placeholder, Language: 0, Platform: MacintoshPlatformId, Encoding: 0),
            new(LegacyFaceNameId, RegularFaceName));
        var offset = bytes.AsSpan().IndexOf("XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX"u8);
        await Assert.That(offset).IsGreaterThanOrEqualTo(0);
        for (var i = 0; i < accentCount; i++)
        {
            bytes[offset + i] = (byte)(firstAccent + i);
        }

        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        await Assert.That(Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri).Count).IsEqualTo(1);
        await Assert.That(Fonts.GetTypefaces(fixture.Uri.AbsoluteUri).Count).IsEqualTo(SimulatedFaceCount);
    }

    /// <summary>Checks that a font location holds one family whose source ends with an escaped name.</summary>
    /// <param name="fixture">The font fixture.</param>
    /// <param name="escapedName">The escaped family name after the location.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertSingleFamilySource(GlyphTypefaceContractTests.FontFixture fixture, string escapedName)
    {
        var families = Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri);
        await Assert.That(families.Count).IsEqualTo(1);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        var location = fixture.Uri.GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped);
        await Assert.That(enumerator.Current.Source).IsEqualTo($"{location}#{escapedName}");
    }

    /// <summary>Creates a font with one unambiguous English family name.</summary>
    /// <returns>The controlled font fixture.</returns>
    private static GlyphTypefaceContractTests.FontFixture CreateFixture() =>
        new(ControlledTrueTypeFont.CreateFamilyNames(new(1, FamilyName), new(LegacyFaceNameId, RegularFaceName)));
}
