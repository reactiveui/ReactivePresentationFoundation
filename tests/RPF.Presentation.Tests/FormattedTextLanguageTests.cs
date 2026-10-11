// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that formatted text derives the shaping language from its culture, for the whole text and per range.</summary>
[NotInParallel]
public sealed class FormattedTextLanguageTests
{
    /// <summary>The font size of the fixtures.</summary>
    private const double FontSize = 10;

    /// <summary>The Arabic language of Saudi Arabia.</summary>
    private const string ArabicLanguage = "ar-SA";

    /// <summary>The Japanese language.</summary>
    private const string JapaneseLanguage = "ja-JP";

    /// <summary>The number of characters the Japanese culture is set for.</summary>
    private const int JapaneseRange = 3;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>The shaper the test installed.</summary>
    private FractionalTextShaper _shaper = new();

    /// <summary>Installs a shaper that records the languages.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        _shaper = new();
        TextServices.Measurer = _shaper;
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The culture of the text selects the language the shaper is asked for.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CultureSelectsTheShapingLanguage()
    {
        var text = Create("abc", ArabicLanguage);
        _ = text.Width;
        await Assert.That(_shaper.LastLanguage).IsEqualTo(ArabicLanguage);
    }

    /// <summary>The default and the invariant culture select no language.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultCulturesSelectNoLanguage()
    {
        _ = Create("abc", "en-US").Width;
        _ = Create("abc", string.Empty).Width;
        await Assert.That(_shaper.LanguageRequests).IsEqualTo(0);
    }

    /// <summary>A culture set for a range applies to that range and the rest keeps the base culture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CultureOfARangeReachesTheShaper()
    {
        var text = Create("abcdef", "en-US");
        text.SetCulture(CultureInfo.GetCultureInfo(JapaneseLanguage), 0, JapaneseRange);
        _ = text.Width;
        await Assert.That(_shaper.LanguageRequests).IsGreaterThan(0);
        await Assert.That(_shaper.LastLanguage).IsEqualTo(JapaneseLanguage);
    }

    /// <summary>Creates formatted text with a culture.</summary>
    /// <param name="text">The text.</param>
    /// <param name="culture">The culture name.</param>
    /// <returns>The formatted text.</returns>
    private static FormattedText Create(string text, string culture) =>
        new(text, CultureInfo.GetCultureInfo(culture), FlowDirection.LeftToRight, new("Arial"), FontSize, Brushes.Black);
}
