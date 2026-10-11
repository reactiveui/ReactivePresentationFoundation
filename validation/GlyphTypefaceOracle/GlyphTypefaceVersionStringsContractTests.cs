// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Media;
using VersionName = RPF.FontOracle.ControlledTrueTypeFont.VersionName;

namespace RPF.FontOracle;

/// <summary>Checks the native localized version-string dictionary contract.</summary>
public sealed class GlyphTypefaceVersionStringsContractTests
{
    /// <summary>The culture name for English as used in the United States.</summary>
    private const string UnitedStatesEnglish = "en-US";

    /// <summary>The distinguishable Windows English record text.</summary>
    private const string WindowsVersion = "Version Windows";

    /// <summary>The distinguishable Macintosh English record text.</summary>
    private const string MacintoshVersion = "Version Macintosh";

    /// <summary>The distinguishable German record text.</summary>
    private const string GermanVersion = "Version German";

    /// <summary>The distinguishable French record text.</summary>
    private const string FrenchVersion = "Version French";

    /// <summary>The distinguishable neutral English record text.</summary>
    private const string NeutralVersion = "Version Neutral";

    /// <summary>The distinguishable unknown language record text.</summary>
    private const string UnknownVersion = "Version Unknown";

    /// <summary>The value already present in the caller's lookup output.</summary>
    private const string Sentinel = "Existing value";

    /// <summary>Checks the getter before initialization has completed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VersionStringsRequiresCompletedInitialization()
    {
        var face = new GlyphTypeface();
        await Assert.That(() => face.VersionStrings).ThrowsExactly<InvalidOperationException>();

        ((ISupportInitialize)face).BeginInit();
        await Assert.That(() => face.VersionStrings).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Checks the dictionary returned when there are no version records.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingVersionNamesYieldEmptyReadOnlyDictionaries()
    {
        var face = CreateFace();
        var strings = face.VersionStrings;

        await Assert.That(strings.IsReadOnly).IsTrue();
        await Assert.That(strings.Count).IsEqualTo(0);
        await Assert.That(strings.Keys).IsEmpty();
        await Assert.That(strings.Values).IsEmpty();
        await Assert.That(strings).IsEmpty();
        await Assert.That(ReferenceEquals(strings, face.VersionStrings)).IsFalse();
        strings.CopyTo([], -1);
        strings.CopyTo([], 1);
    }

    /// <summary>Checks a single Windows or Macintosh English record.</summary>
    /// <param name="macintosh">Whether the source record uses the Macintosh platform.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EnglishVersionNameUsesUnitedStatesCulture(bool macintosh)
    {
        var expected = macintosh ? MacintoshVersion : WindowsVersion;
        var name = macintosh ? new VersionName(expected, Platform: 1, Encoding: 0, Language: 0) : new VersionName(expected);
        var strings = CreateFace(name).VersionStrings;
        var english = new CultureInfo(UnitedStatesEnglish);

        await Assert.That(strings.Count).IsEqualTo(1);
        await Assert.That(strings.Keys.SequenceEqual(new CultureInfo[] { english })).IsTrue();
        await Assert.That(strings.Values.SequenceEqual(new string[] { expected })).IsTrue();
        await Assert.That(strings.ContainsKey(english)).IsTrue();
        await Assert.That(strings.TryGetValue(english, out var value)).IsTrue();
        await Assert.That(value).IsEqualTo(expected);
        await Assert.That(strings[english]).IsEqualTo(expected);
    }

    /// <summary>Checks sorted enumeration and language precedence in both physical orders.</summary>
    /// <param name="reverse">Whether to reverse the physical records.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MultipleVersionNamesSortByLocaleAndKeepFirstWindowsDuplicate(bool reverse)
    {
        const string duplicate = "Version Windows Duplicate";
        VersionName[] names =
        [
            new(FrenchVersion, Language: 0x040C),
            new(MacintoshVersion, Platform: 1, Encoding: 0, Language: 0),
            new(WindowsVersion),
            new(duplicate),
            new(GermanVersion, Language: 0x0407),
        ];
        if (reverse)
        {
            Array.Reverse(names);
        }

        var strings = CreateFace(names).VersionStrings;
        var expected = OrderedPairs(reverse ? duplicate : WindowsVersion);
        await Assert.That(strings.Count).IsEqualTo(expected.Length);
        await Assert.That(strings.SequenceEqual(expected)).IsTrue();

        var nonGenericPairs = new List<KeyValuePair<CultureInfo, string>>();
        foreach (KeyValuePair<CultureInfo, string> pair in (IEnumerable)strings)
        {
            nonGenericPairs.Add(pair);
        }

        await Assert.That(nonGenericPairs.SequenceEqual(expected)).IsTrue();
        await Assert.That(strings.Keys.SequenceEqual(new CultureInfo[] { expected[0].Key, expected[1].Key, expected[2].Key })).IsTrue();
        await Assert.That(strings.Values.SequenceEqual(new string[] { expected[0].Value, expected[1].Value, expected[2].Value })).IsTrue();
    }

    /// <summary>Checks neutral English expansion and regional override.</summary>
    /// <param name="regionalName">Whether a separate regional name is present.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NeutralEnglishSuppliesRegionalAliasUnlessOverridden(bool regionalName)
    {
        var neutral = new VersionName(NeutralVersion, Language: 0x0009);
        var face = regionalName ? CreateFace(new VersionName(WindowsVersion), neutral) : CreateFace(neutral);
        var strings = face.VersionStrings;
        KeyValuePair<CultureInfo, string>[] expected =
        [
            new(new CultureInfo("en"), NeutralVersion),
            new(new CultureInfo(UnitedStatesEnglish), regionalName ? WindowsVersion : NeutralVersion),
        ];

        await Assert.That(strings.SequenceEqual(expected)).IsTrue();
        foreach (var pair in expected)
        {
            await Assert.That(strings.ContainsKey(pair.Key)).IsTrue();
            await Assert.That(strings[pair.Key]).IsEqualTo(pair.Value);
        }
    }

    /// <summary>Checks that the undetermined language enumerates with an invariant key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UndeterminedLanguageEnumeratesAsInvariantCultureButCannotBeLookedUp()
    {
        var strings = CreateFace(new VersionName(UnknownVersion, Language: 0xFFFF)).VersionStrings;
        var invariant = new CultureInfo(string.Empty);
        var value = Sentinel;

        await Assert.That(strings.Count).IsEqualTo(1);
        await Assert.That(strings.Keys.SequenceEqual(new CultureInfo[] { invariant })).IsTrue();
        await Assert.That(((string[])strings.Values)[0]).IsEqualTo(UnknownVersion);
        await Assert.That(strings.SequenceEqual(new KeyValuePair<CultureInfo, string>[] { new(invariant, UnknownVersion) })).IsTrue();
        await Assert.That(strings.ContainsKey(invariant)).IsFalse();
        await Assert.That(strings.TryGetValue(invariant, out value)).IsFalse();
        await Assert.That(value).IsEqualTo(Sentinel);
        await Assert.That(strings[invariant]).IsNull();
    }

    /// <summary>Checks that an explicit invariant Windows language record is ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExplicitInvariantWindowsLanguageIsIgnored()
    {
        var strings = CreateFace(new VersionName(UnknownVersion, Language: 0x007F)).VersionStrings;
        await Assert.That(strings.Count).IsEqualTo(0);
    }

    /// <summary>Checks that an empty version record still supplies a localized value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptyVersionRecordRetainsItsLocale()
    {
        var strings = CreateFace(new VersionName(string.Empty), new VersionName(WindowsVersion)).VersionStrings;
        var english = CultureInfo.GetCultureInfo(UnitedStatesEnglish);

        await Assert.That(strings.Count).IsEqualTo(1);
        await Assert.That(strings[english]).IsEqualTo(string.Empty);
        await Assert.That(strings.Values.SequenceEqual(new string[] { string.Empty })).IsTrue();
    }

    /// <summary>Checks that version strings preserve the raw Windows UTF-16 code units.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VersionStringPreservesUnpairedSurrogate()
    {
        const string marker = "X raw version 2.5";
        const byte surrogateHighByte = 0xD8;
        var bytes = ControlledTrueTypeFont.CreateVersion(0x00010000, new VersionName(marker));
        var offset = bytes.AsSpan().IndexOf(Encoding.BigEndianUnicode.GetBytes(marker));
        await Assert.That(offset).IsGreaterThanOrEqualTo(0);

        // Replace the leading X with an unpaired U+D800 after the fixture encoder has run.
        bytes[offset] = surrogateHighByte;
        bytes[offset + 1] = 0;
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);

        await Assert.That(face.VersionStrings[CultureInfo.GetCultureInfo(UnitedStatesEnglish)]).IsEqualTo("\uD800 raw version 2.5");
    }

    /// <summary>Checks exact lookup and the output value when no locale matches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingCultureReturnsNullFromIndexerAndPreservesTryGetValueOutput()
    {
        var strings = CreateFace(new VersionName(WindowsVersion)).VersionStrings;
        var missing = CultureInfo.GetCultureInfo("en-GB");
        var value = Sentinel;

        await Assert.That(strings.ContainsKey(missing)).IsFalse();
        await Assert.That(strings.TryGetValue(missing, out value)).IsFalse();
        await Assert.That(value).IsEqualTo(Sentinel);
        await Assert.That(strings[missing]).IsNull();
    }

    /// <summary>Checks mutating dictionary members and key-value pair containment.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VersionStringsRejectsDictionaryMutations()
    {
        var strings = CreateFace(new VersionName(WindowsVersion)).VersionStrings;
        var english = CultureInfo.GetCultureInfo(UnitedStatesEnglish);
        var pair = new KeyValuePair<CultureInfo, string>(english, WindowsVersion);

        await Assert.That(strings.IsReadOnly).IsTrue();
        await Assert.That(() => strings.Contains(pair)).ThrowsExactly<NotImplementedException>();
        await Assert.That(() => strings[english] = FrenchVersion).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => strings.Add(english, FrenchVersion)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => strings.Add(pair)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => strings.Remove(english)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => strings.Remove(pair)).ThrowsExactly<NotSupportedException>();
        await Assert.That(strings.Clear).ThrowsExactly<NotSupportedException>();
        await Assert.That(strings[english]).IsEqualTo(WindowsVersion);
    }

    /// <summary>Checks key and value snapshots and the identity of dictionary wrappers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeysAndValuesAreCachedArraysForEachDictionary()
    {
        var face = CreateFace(new VersionName(WindowsVersion));
        var strings = face.VersionStrings;
        var keys = (CultureInfo[])strings.Keys;
        var values = (string[])strings.Values;
        var english = new CultureInfo(UnitedStatesEnglish);
        var french = new CultureInfo("fr-FR");
        var mutatedPair = new KeyValuePair<CultureInfo, string>(french, FrenchVersion);

        keys[0] = french;
        values[0] = FrenchVersion;

        await Assert.That(ReferenceEquals(keys, strings.Keys)).IsTrue();
        await Assert.That(ReferenceEquals(values, strings.Values)).IsTrue();
        await Assert.That(strings.Keys.SequenceEqual(new CultureInfo[] { french })).IsTrue();
        await Assert.That(((string[])strings.Values)[0]).IsEqualTo(FrenchVersion);
        await Assert.That(strings[english]).IsEqualTo(WindowsVersion);
        await Assert.That(strings.SequenceEqual(new KeyValuePair<CultureInfo, string>[] { mutatedPair })).IsTrue();
        var copied = new KeyValuePair<CultureInfo, string>[1];
        strings.CopyTo(copied, 0);
        await Assert.That(copied[0]).IsEqualTo(mutatedPair);

        var fresh = face.VersionStrings;
        await Assert.That(ReferenceEquals(strings, fresh)).IsFalse();
        await Assert.That(fresh.Keys.SequenceEqual(new CultureInfo[] { english })).IsTrue();
        await Assert.That(((string[])fresh.Values)[0]).IsEqualTo(WindowsVersion);
    }

    /// <summary>Checks copying at an offset and boundary errors for a nonempty dictionary.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CopyToWritesInLocaleOrderAndCanPartiallyCopyBeforeAnIndexError()
    {
        var strings = CreateFace(new VersionName(FrenchVersion, Language: 0x040C), new VersionName(WindowsVersion), new VersionName(GermanVersion, Language: 0x0407)).VersionStrings;
        var expected = OrderedPairs(WindowsVersion);
        var copied = new KeyValuePair<CultureInfo, string>[expected.Length + 1];
        var tooShort = new KeyValuePair<CultureInfo, string>[1];

        strings.CopyTo(copied, 1);

        await Assert.That(copied.SequenceEqual((KeyValuePair<CultureInfo, string>[])[default, .. expected])).IsTrue();
        await Assert.That(() => strings.CopyTo(copied, -1)).ThrowsExactly<IndexOutOfRangeException>();
        await Assert.That(() => strings.CopyTo(copied, copied.Length)).ThrowsExactly<IndexOutOfRangeException>();
        await Assert.That(() => strings.CopyTo(tooShort, 0)).ThrowsExactly<IndexOutOfRangeException>();
        await Assert.That(tooShort[0]).IsEqualTo(expected[0]);
    }

    /// <summary>Creates a typeface from a complete font with the supplied version records.</summary>
    /// <param name="names">The records in physical table order.</param>
    /// <returns>The initialized typeface.</returns>
    private static GlyphTypeface CreateFace(params VersionName[] names) =>
        new(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateVersion(0x00010000, names)).Uri);

    /// <summary>Gets the expected sorted contents of the three-locale fixture.</summary>
    /// <param name="englishVersion">The English text selected from the duplicate records.</param>
    /// <returns>The localized versions in native enumeration order.</returns>
    private static KeyValuePair<CultureInfo, string>[] OrderedPairs(string englishVersion) =>
    [
        new(new CultureInfo("de-DE"), GermanVersion),
        new(new CultureInfo(UnitedStatesEnglish), englishVersion),
        new(new CultureInfo("fr-FR"), FrenchVersion),
    ];
}
