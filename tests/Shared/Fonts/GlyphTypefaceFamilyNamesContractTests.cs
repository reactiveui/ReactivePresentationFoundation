// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows.Media;
using FamilyName = RPF.FontOracle.ControlledTrueTypeFont.FamilyName;

namespace RPF.FontOracle;

/// <summary>Checks the four localized family and face name dictionaries.</summary>
public sealed class GlyphTypefaceFamilyNamesContractTests
{
    /// <summary>The legacy family name ID.</summary>
    private const int LegacyFamily = 1;

    /// <summary>The legacy face name ID.</summary>
    private const int LegacyFace = 2;

    /// <summary>The preferred family name ID.</summary>
    private const int PreferredFamily = 16;

    /// <summary>The preferred face name ID.</summary>
    private const int PreferredFace = 17;

    /// <summary>The culture name for English as used in the United States.</summary>
    private const string English = "en-US";

    /// <summary>The culture name for French as used in France.</summary>
    private const string French = "fr-FR";

    /// <summary>The culture name for German as used in Germany.</summary>
    private const string German = "de-DE";

    /// <summary>The legacy family name in the fixture.</summary>
    private const string Family = "Controlled Legacy Family";

    /// <summary>The legacy face name in the fixture.</summary>
    private const string Face = "Regular";

    /// <summary>Checks that all four getters require completed initialization.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NameDictionariesRequireCompletedInitialization()
    {
        var face = new GlyphTypeface();
        await AssertNameDictionariesUninitialized(face);

        ((ISupportInitialize)face).BeginInit();
        await AssertNameDictionariesUninitialized(face);
    }

    /// <summary>Checks the four independent name IDs and complete selection of each preferred dictionary.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PreferredNamesReplaceTheEntireLegacyDictionary()
    {
        var face = CreateFace(
            new(PreferredFace, "Medium French", Language: 0x040C),
            new(LegacyFamily, "Legacy French", Language: 0x040C),
            new(PreferredFamily, "Preferred Family"),
            new(LegacyFace, Face),
            new(PreferredFace, "Medium German", Language: 0x0407),
            new(LegacyFamily, Family),
            new(LegacyFace, "Legacy Face German", Language: 0x0407));

        await AssertNames(face.Win32FamilyNames, (English, Family), (French, "Legacy French"));
        await AssertNames(face.Win32FaceNames, (German, "Legacy Face German"), (English, Face));
        await AssertNames(face.FamilyNames!, (English, "Preferred Family"));
        await AssertNames(face.FaceNames!, (German, "Medium German"), (French, "Medium French"));
        await Assert.That(face.FamilyNames![CultureInfo.GetCultureInfo(French)]).IsNull();
        await Assert.That(face.FaceNames![CultureInfo.GetCultureInfo(English)]).IsNull();
    }

    /// <summary>Checks fallback to the legacy name ID independently for family and face.</summary>
    /// <param name="family">Whether to omit the preferred family name instead of the preferred face name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MissingPreferredNamesFallBackIndependently(bool family)
    {
        const string preferred = "Preferred";
        var face = CreateFace(
            new(LegacyFamily, Family),
            new(LegacyFace, Face),
            new(family ? PreferredFace : PreferredFamily, preferred));

        await AssertNames(face.FamilyNames!, (English, family ? Family : preferred));
        await AssertNames(face.FaceNames!, (English, family ? preferred : Face));
    }

    /// <summary>Checks the dictionary contract when none of the four name IDs exists.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingNamesReturnEmptyWin32DictionariesAndNullPreferredDictionaries()
    {
        var face = CreateFace();

        await AssertNames(face.Win32FamilyNames);
        await AssertNames(face.Win32FaceNames);
        await Assert.That(face.FamilyNames).IsNull();
        await Assert.That(face.FaceNames).IsNull();
    }

    /// <summary>Checks that Win32 getters do not fall back to preferred names when legacy records are absent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PreferredNamesDoNotSupplyMissingWin32Names()
    {
        const string preferredFamily = "Preferred Family";
        const string preferredFace = "Medium";
        var face = CreateFace(new(PreferredFamily, preferredFamily), new(PreferredFace, preferredFace));

        await AssertNames(face.Win32FamilyNames);
        await AssertNames(face.Win32FaceNames);
        await AssertNames(face.FamilyNames!, (English, preferredFamily));
        await AssertNames(face.FaceNames!, (English, preferredFace));
    }

    /// <summary>Checks that empty preferred name strings are retained and suppress legacy names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptyPreferredStringsSuppressLegacyNames()
    {
        var face = CreateFace(
            new(LegacyFamily, Family),
            new(LegacyFace, Face),
            new(PreferredFamily, string.Empty, Language: 0x0407),
            new(PreferredFace, string.Empty, Language: 0x040C));

        await AssertNames(face.FamilyNames!, (German, string.Empty));
        await AssertNames(face.FaceNames!, (French, string.Empty));
    }

    /// <summary>Checks how a present preferred ID whose language is ignored affects fallback.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PreferredRecordsWithIgnoredLanguagesFallBackToLegacyNames()
    {
        const int invariantLanguage = 0x007F;
        var face = CreateFace(
            new(LegacyFamily, Family),
            new(LegacyFace, Face),
            new(PreferredFamily, "Ignored", Language: invariantLanguage),
            new(PreferredFace, "Ignored", Language: invariantLanguage));

        await AssertNames(face.FamilyNames!, (English, Family));
        await AssertNames(face.FaceNames!, (English, Face));
    }

    /// <summary>Checks dictionary identity, exact lookup and the mutating collection members.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NameGettersReturnFreshReadOnlyDictionaries()
    {
        const string preferredFamily = "Preferred Family";
        const string preferredFace = "Medium";
        var face = CreateFace(
            new(LegacyFamily, Family),
            new(LegacyFace, Face),
            new(PreferredFamily, preferredFamily),
            new(PreferredFace, preferredFace));

        await AssertReadOnlyDictionary(face.Win32FamilyNames, face.Win32FamilyNames, Family);
        await AssertReadOnlyDictionary(face.Win32FaceNames, face.Win32FaceNames, Face);
        await AssertReadOnlyDictionary(face.FamilyNames!, face.FamilyNames!, preferredFamily);
        await AssertReadOnlyDictionary(face.FaceNames!, face.FaceNames!, preferredFace);
    }

    /// <summary>Checks all four getter guards.</summary>
    /// <param name="face">The face before initialization completes.</param>
    /// <returns>A task representing the asynchronous assertion.</returns>
    private static async Task AssertNameDictionariesUninitialized(GlyphTypeface face)
    {
        await Assert.That(() => face.Win32FamilyNames).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => face.Win32FaceNames).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => face.FamilyNames).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => face.FaceNames).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Checks all dictionary views against the expected localized names in enumeration order.</summary>
    /// <param name="names">The dictionary from the typeface.</param>
    /// <param name="expected">The exact expected locale and name pairs.</param>
    /// <returns>A task representing the asynchronous assertion.</returns>
    private static async Task AssertNames(IDictionary<CultureInfo, string> names, params (string Locale, string Text)[] expected)
    {
        await Assert.That(names.IsReadOnly).IsTrue();
        await Assert.That(names.Count).IsEqualTo(expected.Length);
        var pairs = new KeyValuePair<CultureInfo, string>[expected.Length];
        var keys = new CultureInfo[expected.Length];
        var values = new string[expected.Length];
        for (var index = 0; index < expected.Length; index++)
        {
            var (locale, text) = expected[index];
            keys[index] = CultureInfo.GetCultureInfo(locale);
            values[index] = text;
            pairs[index] = new(keys[index], text);
        }

        await Assert.That(names.SequenceEqual(pairs)).IsTrue();
        await Assert.That(names.Keys.SequenceEqual(keys)).IsTrue();
        await Assert.That(names.Values.SequenceEqual(values)).IsTrue();
    }

    /// <summary>Checks the localized dictionary's read-only interface and exact culture lookup.</summary>
    /// <param name="names">The dictionary from the typeface.</param>
    /// <param name="fresh">A second dictionary from the same getter.</param>
    /// <param name="expected">The expected name.</param>
    /// <returns>A task representing the asynchronous assertion.</returns>
    private static async Task AssertReadOnlyDictionary(IDictionary<CultureInfo, string> names, IDictionary<CultureInfo, string> fresh, string expected)
    {
        const string sentinel = "Existing value";
        var english = CultureInfo.GetCultureInfo(English);
        var missing = CultureInfo.GetCultureInfo("en-GB");
        var pair = new KeyValuePair<CultureInfo, string>(english, expected);
        var value = sentinel;
        var copied = new KeyValuePair<CultureInfo, string>[2];

        await Assert.That(ReferenceEquals(names, fresh)).IsFalse();
        await Assert.That(names.ContainsKey(english)).IsTrue();
        await Assert.That(names.TryGetValue(english, out var found)).IsTrue();
        await Assert.That(found).IsEqualTo(expected);
        await Assert.That(names.ContainsKey(missing)).IsFalse();
        await Assert.That(names.TryGetValue(missing, out value)).IsFalse();
        await Assert.That(value).IsEqualTo(sentinel);
        await Assert.That(names[missing]).IsNull();
        names.CopyTo(copied, 1);
        await Assert.That(copied[1]).IsEqualTo(pair);
        await Assert.That(() => names.Contains(pair)).ThrowsExactly<NotImplementedException>();
        await Assert.That(() => names[english] = sentinel).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => names.Add(english, sentinel)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => names.Add(pair)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => names.Remove(english)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => names.Remove(pair)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => names.Clear()).ThrowsExactly<NotSupportedException>();
        await Assert.That(names[english]).IsEqualTo(expected);
    }

    /// <summary>Loads a standalone font containing the requested family and face name records.</summary>
    /// <param name="names">The name records in physical table order.</param>
    /// <returns>The initialized typeface.</returns>
    private static GlyphTypeface CreateFace(params FamilyName[] names) =>
        new(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateFamilyNames(names)).Uri);
}
