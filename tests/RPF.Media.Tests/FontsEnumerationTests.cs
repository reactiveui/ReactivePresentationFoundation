// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks bounded standalone font family enumeration.</summary>
public sealed class FontsEnumerationTests
{
    /// <summary>The controlled family name, including characters escaped by WPF.</summary>
    private const string FamilyName = "Example,#%";

    /// <summary>The OpenType legacy face name identifier.</summary>
    private const int LegacyFaceNameId = 2;

    /// <summary>The French language identifier in the OpenType name table.</summary>
    private const int FrenchLanguageId = 0x040c;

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

    /// <summary>A standalone font exposes one read-only typeface with its physical traits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesStandaloneTypeface()
    {
        var fixture = CreateFixture();
        var physicalFace = new GlyphTypeface(fixture.Uri);
        var typefaces = Fonts.GetTypefaces(fixture.Uri.AbsoluteUri);
        await Assert.That(typefaces.Count).IsEqualTo(1);
        await Assert.That(typefaces.IsReadOnly).IsTrue();
        using var enumerator = typefaces.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        var typeface = enumerator.Current;
        await Assert.That(typeface.Style).IsEqualTo(physicalFace.Style);
        await Assert.That(typeface.Weight).IsEqualTo(physicalFace.Weight);
        await Assert.That(typeface.Stretch).IsEqualTo(physicalFace.Stretch);
        await Assert.That(typefaces.Contains(typeface)).IsTrue();
        await Assert.That(typefaces.Contains(null!)).IsFalse();
        Typeface[] destination = [null!];
        typefaces.CopyTo(destination, 0);
        await Assert.That(destination[0].Equals(typeface)).IsTrue();
        await Assert.That(() => typefaces.CopyTo([], 0)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => typefaces.CopyTo(null!, 0)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => typefaces.CopyTo(destination, -1)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => typefaces.Add(typeface)).ThrowsExactly<NotSupportedException>();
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

    /// <summary>Collection data is not silently treated as a single standalone face.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsCollectionDataInTrueTypeNamedFile()
    {
        var bytes = ControlledTrueTypeFont.CreateCollection(false, Guid.NewGuid().ToString("N"));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        await Assert.That(() => Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Fonts with multiple localized names remain outside the supported subset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsAmbiguousFamilyNames()
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, FamilyName),
            new(1, "Exemple", FrenchLanguageId),
            new(LegacyFaceNameId, "Regular"));
        var fixture = new GlyphTypefaceContractTests.FontFixture(bytes);
        await Assert.That(() => Fonts.GetFontFamilies(fixture.Uri.AbsoluteUri)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Creates a font with one unambiguous English family name.</summary>
    /// <returns>The controlled font fixture.</returns>
    private static GlyphTypefaceContractTests.FontFixture CreateFixture() =>
        new(ControlledTrueTypeFont.CreateFamilyNames(new(1, FamilyName), new(LegacyFaceNameId, "Regular")));
}
