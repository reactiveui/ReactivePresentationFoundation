// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the documented boundary of localized version selection.</summary>
public sealed class GlyphTypefaceVersionUnsupportedTests
{
    /// <summary>The shared localized version text.</summary>
    private const string VersionText = "Version 2.5";

    /// <summary>The number represented by the shared version text.</summary>
    private const double ExpectedVersion = 2.5;

    /// <summary>The language ID of an unspecified custom locale, whose culture the host may not know.</summary>
    private const int CustomUnspecifiedLanguage = 0x1000;

    /// <summary>A version string with a host-dependent language takes its place in the locale order under the host locale.</summary>
    /// <param name="language">The host-dependent language identifier.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0x0000)]
    [Arguments(0x1000)]
    [Arguments(0x1400)]
    public async Task HostDependentVersionLanguageJoinsTheLocaleOrder(int language)
    {
        var bytes = ControlledTrueTypeFont.CreateVersion(
            0x00010000,
            [new(VersionText), new("Version 3.5", Language: language)]);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);

        const double otherVersion = 3.5;
        var firstIsHostLocale = string.CompareOrdinal(GlyphTypefaceHostLocale.GetLocaleName(language), "en-us") < 0;
        await Assert.That(face.Version).IsEqualTo(firstIsHostLocale ? otherVersion : ExpectedVersion);
    }

    /// <summary>Identical user-default and fixed-locale strings have the same value regardless of locale order.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task IdenticalLocalizedVersionsDoNotRequireLocaleSelection()
    {
        var bytes = ControlledTrueTypeFont.CreateVersion(
            0x00010000,
            [new(VersionText), new(VersionText, Language: 0x0000)]);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);

        await Assert.That(face.Version).IsEqualTo(ExpectedVersion);
    }

    /// <summary>Host-dependent language identifiers are reported under the host locale.</summary>
    /// <param name="language">The host-dependent language identifier.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0x0000)]
    [Arguments(0x1000)]
    [Arguments(0x1400)]
    public async Task HostDependentVersionStringLanguagesAreReportedUnderTheHostLocale(int language)
    {
        var bytes = ControlledTrueTypeFont.CreateVersion(0x00010000, [new(VersionText, Language: language)]);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);

        var strings = face.VersionStrings;
        await Assert.That(strings.Count).IsEqualTo(1);
        await Assert.That(GlyphTypefaceHostLocale.GetFirstText(strings)).IsEqualTo(VersionText);
        var enumerator = strings.Keys.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        if (language == CustomUnspecifiedLanguage)
        {
            return;
        }

        await Assert.That(enumerator.Current.Name.ToLowerInvariant()).IsEqualTo(GlyphTypefaceHostLocale.GetLocaleName(language));
    }
}
