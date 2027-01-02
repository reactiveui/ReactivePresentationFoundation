// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows.Media;
using InformationNameId = RPF.FontOracle.ControlledTrueTypeFont.InformationNameId;

namespace RPF.FontOracle;

/// <summary>Checks the nine independent localized informational name dictionaries.</summary>
public sealed class GlyphTypefaceInformationNamesContractTests
{
    /// <summary>Gets the informational getters and their OpenType name IDs.</summary>
    /// <returns>The property names, OpenType name IDs, and strongly typed getters.</returns>
    public static IEnumerable<(string Property, int Id, Func<GlyphTypeface, IDictionary<CultureInfo, string>> GetNames)> Cases() =>
    [
        (nameof(GlyphTypeface.Copyrights), (int)InformationNameId.Copyright, static face => face.Copyrights),
        (nameof(GlyphTypeface.Trademarks), (int)InformationNameId.Trademark, static face => face.Trademarks),
        (nameof(GlyphTypeface.ManufacturerNames), (int)InformationNameId.Manufacturer, static face => face.ManufacturerNames),
        (nameof(GlyphTypeface.DesignerNames), (int)InformationNameId.Designer, static face => face.DesignerNames),
        (nameof(GlyphTypeface.Descriptions), (int)InformationNameId.Description, static face => face.Descriptions),
        (nameof(GlyphTypeface.VendorUrls), (int)InformationNameId.VendorUrl, static face => face.VendorUrls),
        (nameof(GlyphTypeface.DesignerUrls), (int)InformationNameId.DesignerUrl, static face => face.DesignerUrls),
        (nameof(GlyphTypeface.LicenseDescriptions), (int)InformationNameId.LicenseDescription, static face => face.LicenseDescriptions),
        (nameof(GlyphTypeface.SampleTexts), (int)InformationNameId.SampleText, static face => face.SampleTexts),
    ];

    /// <summary>Checks that all nine getters require completed initialization.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InformationNamesRequireCompletedInitialization()
    {
        var face = new GlyphTypeface();
        foreach (var (property, _, getNames) in Cases())
        {
            await Assert.That(() => getNames(face)).ThrowsExactly<InvalidOperationException>().Because(property);
        }

        ((ISupportInitialize)face).BeginInit();
        foreach (var (property, _, getNames) in Cases())
        {
            await Assert.That(() => getNames(face)).ThrowsExactly<InvalidOperationException>().Because(property);
        }
    }

    /// <summary>Checks that every getter reads its own localized records and returns a fresh read-only dictionary.</summary>
    /// <param name="property">The informational property name.</param>
    /// <param name="id">The corresponding OpenType name ID.</param>
    /// <param name="getNames">Gets the localized information from a typeface.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task InformationNamesReadTheirOwnLocalizedRecords(
        string property,
        int id,
        Func<GlyphTypeface, IDictionary<CultureInfo, string>> getNames)
    {
        var face = CreateFace(includeInformation: true);
        var names = getNames(face);
        var german = CultureInfo.GetCultureInfo("de-DE");
        var english = CultureInfo.GetCultureInfo("en-US");
        var french = CultureInfo.GetCultureInfo("fr-FR");
        var englishText = $"https://example.test/en/{id}";
        var frenchText = $"https://example.test/fr/{id}";
        KeyValuePair<CultureInfo, string>[] expected = [new(german, string.Empty), new(english, englishText), new(french, frenchText)];

        await Assert.That(ReferenceEquals(names, getNames(face))).IsFalse().Because(property);
        await Assert.That(names.Count).IsEqualTo(expected.Length);
        await Assert.That(names.SequenceEqual(expected)).IsTrue().Because(property);
        await Assert.That(names.Keys.SequenceEqual([german, english, french])).IsTrue();
        await Assert.That(names.Values.SequenceEqual([string.Empty, englishText, frenchText])).IsTrue();
        await Assert.That(names.ContainsKey(german)).IsTrue();
        await Assert.That(names.TryGetValue(english, out var found)).IsTrue();
        await Assert.That(found).IsEqualTo(englishText);
        await Assert.That(names[CultureInfo.GetCultureInfo("en-GB")]).IsNull();
        await Assert.That(names.ContainsKey(CultureInfo.InvariantCulture)).IsFalse();
        var copy = new KeyValuePair<CultureInfo, string>[expected.Length + 1];
        names.CopyTo(copy, 1);
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(copy[index + 1]).IsEqualTo(expected[index]);
        }

        await Assert.That(() => names.Contains(expected[0])).ThrowsExactly<NotImplementedException>();
        await AssertReadOnly(names, expected[1]);
    }

    /// <summary>Checks that absent informational names still return fresh read-only dictionaries.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingInformationNamesReturnFreshEmptyDictionaries()
    {
        var face = CreateFace(includeInformation: false);
        var english = CultureInfo.GetCultureInfo("en-US");
        foreach (var (property, _, getNames) in Cases())
        {
            var names = getNames(face);
            await Assert.That(ReferenceEquals(names, getNames(face))).IsFalse().Because(property);
            await Assert.That(names.Count).IsEqualTo(0).Because(property);
            using var enumerator = names.GetEnumerator();
            await Assert.That(enumerator.MoveNext()).IsFalse();
            await Assert.That(names.Keys.Count).IsEqualTo(0);
            await Assert.That(names.Values.Count).IsEqualTo(0);
            await Assert.That(names[english]).IsNull();
            await AssertReadOnly(names, new(english, "Unused"));
        }
    }

    /// <summary>Checks the mutating members of the localized dictionary.</summary>
    /// <param name="names">The dictionary from the typeface.</param>
    /// <param name="pair">A localized entry used to attempt mutation.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task AssertReadOnly(IDictionary<CultureInfo, string> names, KeyValuePair<CultureInfo, string> pair)
    {
        await Assert.That(names.IsReadOnly).IsTrue();
        await Assert.That(() => names[pair.Key] = pair.Value).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => names.Add(pair.Key, pair.Value)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => names.Add(pair)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => names.Remove(pair.Key)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => names.Remove(pair)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => names.Clear()).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Loads a standalone font with the requested informational name records.</summary>
    /// <param name="includeInformation">Whether to include optional information records.</param>
    /// <returns>The initialized typeface.</returns>
    private static GlyphTypeface CreateFace(bool includeInformation) =>
        new(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateInformationNames(includeInformation)).Uri);
}
