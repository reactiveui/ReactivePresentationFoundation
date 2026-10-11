// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the legacy Win32 family and face names, which read only the name records one and two.</summary>
public sealed class GlyphTypefaceWin32NameTests
{
    /// <summary>The name identifier of the legacy family name.</summary>
    private const int Win32FamilyNameId = 1;

    /// <summary>The name identifier of the legacy face name.</summary>
    private const int Win32FaceNameId = 2;

    /// <summary>The name identifier of the preferred family name.</summary>
    private const int PreferredFamilyNameId = 16;

    /// <summary>The name identifier of the preferred face name.</summary>
    private const int PreferredFaceNameId = 17;

    /// <summary>The culture name of the default language of the name records.</summary>
    private const string EnglishName = "en-US";

    /// <summary>The family text of the records.</summary>
    private const string FamilyText = "Family";

    /// <summary>The preferred family text.</summary>
    private const string PreferredFamilyText = "Preferred Family";

    /// <summary>The preferred face text.</summary>
    private const string PreferredFaceText = "Preferred Face";

    /// <summary>The number of languages in the multilingual font.</summary>
    private const int LanguageCount = 2;

    /// <summary>The Windows language identifier of French (France).</summary>
    private const int FrenchLanguage = 0x040C;

    /// <summary>The Win32 family names ignore the preferred family names, which the family names prefer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Win32FamilyNamesIgnoreThePreferredFamilyNames()
    {
        var face = Open(ControlledTrueTypeFont.CreateFamilyNames(new(Win32FamilyNameId, "Legacy Family"), new(PreferredFamilyNameId, PreferredFamilyText)));

        await Assert.That(face.Win32FamilyNames.Count).IsEqualTo(1);
        await Assert.That(face.Win32FamilyNames[CultureInfo.GetCultureInfo(EnglishName)]).IsEqualTo("Legacy Family");
        await Assert.That(face.FamilyNames).IsNotNull();
        await Assert.That(face.FamilyNames![CultureInfo.GetCultureInfo(EnglishName)]).IsEqualTo(PreferredFamilyText);
    }

    /// <summary>The Win32 face names ignore the preferred face names, which the face names prefer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Win32FaceNamesIgnoreThePreferredFaceNames()
    {
        var face = Open(ControlledTrueTypeFont.CreateFamilyNames(new(Win32FaceNameId, "Legacy Face"), new(PreferredFaceNameId, PreferredFaceText)));

        await Assert.That(face.Win32FaceNames.Count).IsEqualTo(1);
        await Assert.That(face.Win32FaceNames[CultureInfo.GetCultureInfo(EnglishName)]).IsEqualTo("Legacy Face");
        await Assert.That(face.FaceNames).IsNotNull();
        await Assert.That(face.FaceNames![CultureInfo.GetCultureInfo(EnglishName)]).IsEqualTo(PreferredFaceText);
    }

    /// <summary>A font with only preferred names has empty Win32 dictionaries, not null ones, as WPF returns an empty collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Win32NamesAreEmptyWhenTheFontHasOnlyPreferredNames()
    {
        var face = Open(ControlledTrueTypeFont.CreateFamilyNames(new(PreferredFamilyNameId, PreferredFamilyText), new(PreferredFaceNameId, PreferredFaceText)));

        await Assert.That(face.Win32FamilyNames).IsNotNull();
        await Assert.That(face.Win32FamilyNames.Count).IsEqualTo(0);
        await Assert.That(face.Win32FaceNames).IsNotNull();
        await Assert.That(face.Win32FaceNames.Count).IsEqualTo(0);
        await Assert.That(face.FamilyNames).IsNotNull();
        await Assert.That(face.FaceNames).IsNotNull();
    }

    /// <summary>A font without any family or face record has empty Win32 dictionaries and null family and face names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontWithoutFamilyRecordsHasEmptyWin32NamesAndNullFamilyNames()
    {
        var face = Open(ControlledTrueTypeFont.CreateFamilyNames());

        await Assert.That(face.Win32FamilyNames.Count).IsEqualTo(0);
        await Assert.That(face.Win32FaceNames.Count).IsEqualTo(0);
        await Assert.That(face.FamilyNames).IsNull();
        await Assert.That(face.FaceNames).IsNull();
    }

    /// <summary>Records of several languages are all listed under their cultures.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Win32NamesListEveryLanguage()
    {
        var face = Open(ControlledTrueTypeFont.CreateFamilyNames(
            new(Win32FamilyNameId, FamilyText),
            new(Win32FamilyNameId, "Famille", FrenchLanguage),
            new(Win32FaceNameId, "Regular"),
            new(Win32FaceNameId, "Normal", FrenchLanguage)));

        await Assert.That(face.Win32FamilyNames.Count).IsEqualTo(LanguageCount);
        await Assert.That(face.Win32FamilyNames[CultureInfo.GetCultureInfo("fr-FR")]).IsEqualTo("Famille");
        await Assert.That(face.Win32FamilyNames[CultureInfo.GetCultureInfo(EnglishName)]).IsEqualTo(FamilyText);
        await Assert.That(face.Win32FaceNames.Count).IsEqualTo(LanguageCount);
        await Assert.That(face.Win32FaceNames[CultureInfo.GetCultureInfo("fr-FR")]).IsEqualTo("Normal");
        await Assert.That(face.Win32FaceNames[CultureInfo.GetCultureInfo(EnglishName)]).IsEqualTo("Regular");
    }

    /// <summary>The dictionaries cannot be modified and an uninitialized typeface refuses to read them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Win32NamesAreReadOnlyAndNeedAnInitializedFace()
    {
        var face = Open(ControlledTrueTypeFont.CreateFamilyNames([new(Win32FamilyNameId, FamilyText)]));

        await Assert.That(() => face.Win32FamilyNames.Add(CultureInfo.InvariantCulture, "Other")).Throws<NotSupportedException>();
        await Assert.That(() => face.Win32FaceNames.Clear()).Throws<NotSupportedException>();
        await Assert.That(static () => new GlyphTypeface().Win32FamilyNames).Throws<InvalidOperationException>();
        await Assert.That(static () => new GlyphTypeface().Win32FaceNames).Throws<InvalidOperationException>();
    }

    /// <summary>Opens a font.</summary>
    /// <param name="bytes">The font bytes.</param>
    /// <returns>The glyph typeface.</returns>
    private static GlyphTypeface Open(byte[] bytes) => new(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
}
