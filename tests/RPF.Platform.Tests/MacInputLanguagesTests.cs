// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the mapping of the languages of macOS keyboard input sources to cultures, which needs no Text Input Sources API.</summary>
public sealed class MacInputLanguagesTests
{
    /// <summary>The culture name of American English.</summary>
    private const string English = "en-US";

    /// <summary>The culture name of German as spoken in Germany.</summary>
    private const string German = "de-DE";

    /// <summary>The culture name of Japanese.</summary>
    private const string Japanese = "ja-JP";

    /// <summary>A tag of a language the system does not know.</summary>
    private const string UnknownTag = "qq-ZZ-unknown";

    /// <summary>The index of the third input source in the list the tests build.</summary>
    private const int ThirdSource = 2;

    /// <summary>A language tag becomes the specific culture of its language.</summary>
    /// <param name="tag">The language tag of the input source.</param>
    /// <param name="expected">The culture name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("en", English)]
    [Arguments("de", German)]
    [Arguments("ja", Japanese)]
    [Arguments("en-US", English)]
    [Arguments("de_DE", German)]
    public async Task TagBecomesSpecificCulture(string tag, string expected) =>
        await Assert.That(MacInputLanguages.FromTags([tag])?.Name).IsEqualTo(expected);

    /// <summary>A script tag such as the one of Simplified Chinese maps to a Chinese culture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScriptTagMapsToTheLanguage() =>
        await Assert.That(MacInputLanguages.FromTags(["zh-Hans"])?.TwoLetterISOLanguageName).IsEqualTo("zh");

    /// <summary>A tag the system does not know is skipped and the next tag of the source decides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownTagFallsThroughToTheNextTag() =>
        await Assert.That(MacInputLanguages.FromTags([UnknownTag, "de"])?.Name).IsEqualTo(German);

    /// <summary>A source without a known language has no culture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceWithoutKnownLanguageHasNoCulture()
    {
        using (Assert.Multiple())
        {
            await Assert.That(MacInputLanguages.FromTags([])).IsNull();
            await Assert.That(MacInputLanguages.FromTags([UnknownTag, string.Empty])).IsNull();
        }
    }

    /// <summary>The list holds each language once, in the order of the first source of each, and skips sources without a language.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListHoldsEachLanguageOnce()
    {
        CultureInfo?[] sources = [CultureInfo.GetCultureInfo(German), null, CultureInfo.GetCultureInfo(English), CultureInfo.GetCultureInfo(German), CultureInfo.GetCultureInfo(English)];

        var list = MacInputLanguages.BuildList(sources, CultureInfo.GetCultureInfo(Japanese));

        await Assert.That(list.ConvertAll(static culture => culture.Name)).IsEquivalentTo([German, English]);
    }

    /// <summary>The list holds the fallback language when no source names a language.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyListHoldsTheFallback()
    {
        var list = MacInputLanguages.BuildList([null, null], CultureInfo.GetCultureInfo(Japanese));

        await Assert.That(list.ConvertAll(static culture => culture.Name)).IsEquivalentTo([Japanese]);
    }

    /// <summary>The input source of the exact culture is chosen before one of the same language.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExactCultureIsChosenBeforeSameLanguage()
    {
        CultureInfo?[] sources = [CultureInfo.GetCultureInfo("en-GB"), null, CultureInfo.GetCultureInfo(English)];

        await Assert.That(MacInputLanguages.IndexOf(sources, CultureInfo.GetCultureInfo(English))).IsEqualTo(ThirdSource);
    }

    /// <summary>An input source of the same language is chosen when no source has the exact culture, and none when the language is missing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SameLanguageIsChosenWhenNoSourceMatchesExactly()
    {
        CultureInfo?[] sources = [CultureInfo.GetCultureInfo(German), CultureInfo.GetCultureInfo("en-GB")];

        using (Assert.Multiple())
        {
            await Assert.That(MacInputLanguages.IndexOf(sources, CultureInfo.GetCultureInfo(English))).IsEqualTo(1);
            await Assert.That(MacInputLanguages.IndexOf(sources, CultureInfo.GetCultureInfo(Japanese))).IsEqualTo(-1);
        }
    }
}
