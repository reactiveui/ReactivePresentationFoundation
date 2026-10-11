// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows.Controls.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests that the strings of the ribbon follow the UI culture of the thread, with the neutral text of WPF as the fallback.</summary>
[NotInParallel]
public sealed class RibbonStringsTests
{
    /// <summary>The neutral text of the message of a length that is not a number.</summary>
    private const string NeutralNotANumber = "'value' parameter cannot be NaN.";

    /// <summary>The Japanese text of the message of a length that is not a number.</summary>
    private const string JapaneseNotANumber = "'value' パラメーターは NaN にできません。";

    /// <summary>The French text of the message of a length that is not a number.</summary>
    private const string FrenchNotANumber = "Le paramètre 'value' ne peut pas être NaN.";

    /// <summary>The name of the type that holds the strings.</summary>
    private const string StringsTypeName = "System.Windows.Controls.Ribbon.RibbonStrings";

    /// <summary>The cultures WPF ships translations for.</summary>
    private static readonly string[] Cultures = ["cs", "de", "es", "fr", "it", "ja", "ko", "pl", "pt-BR", "ru", "tr", "zh-Hans", "zh-Hant"];

    /// <summary>Verifies the neutral text is used for the English and invariant cultures and for a language that has no translation.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task NeutralTextIsUsedWithoutATranslation()
    {
        var english = MessageIn("en-US");
        var swedish = MessageIn("sv-SE");
        var invariant = MessageIn(string.Empty);

        await Assert.That(english).IsEqualTo(NeutralNotANumber);
        await Assert.That(swedish).IsEqualTo(NeutralNotANumber);
        await Assert.That(invariant).IsEqualTo(NeutralNotANumber);
    }

    /// <summary>Verifies a translation is used for its language, and for a region of the language through the parent culture.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TranslationsFollowTheUiCulture()
    {
        var japanese = MessageIn("ja-JP");
        var french = MessageIn("fr");
        var canadianFrench = MessageIn("fr-CA");

        await Assert.That(japanese).IsEqualTo(JapaneseNotANumber);
        await Assert.That(french).IsEqualTo(FrenchNotANumber);
        await Assert.That(canadianFrench).IsEqualTo(FrenchNotANumber);
    }

    /// <summary>Verifies every culture has a text for every string, and keeps the placeholders of the neutral text.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EveryTranslationIsCompleteAndKeepsItsPlaceholders()
    {
        var properties = typeof(RibbonControlLength).Assembly.GetType(StringsTypeName)!
            .GetProperties(BindingFlags.NonPublic | BindingFlags.Static);
        var original = CultureInfo.CurrentUICulture;
        List<string> problems = [];
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            var neutral = new string[properties.Length];
            for (var i = 0; i < properties.Length; i++)
            {
                neutral[i] = (string)properties[i].GetValue(null)!;
            }

            foreach (var name in Cultures)
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(name);
                for (var i = 0; i < properties.Length; i++)
                {
                    var text = (string)properties[i].GetValue(null)!;
                    if (string.IsNullOrEmpty(text) || neutral[i].Contains("{0}", StringComparison.Ordinal) != text.Contains("{0}", StringComparison.Ordinal))
                    {
                        problems.Add($"{name}: {properties[i].Name}");
                    }
                }
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }

        await Assert.That(properties.Length).IsGreaterThan(Cultures.Length);
        await Assert.That(problems).IsEmpty();
    }

    /// <summary>Gets the message of the exception a length that is not a number throws, in a UI culture.</summary>
    /// <param name="cultureName">The name of the UI culture.</param>
    /// <returns>The message.</returns>
    private static string MessageIn(string cultureName)
    {
        var original = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            return Assert.Throws<ArgumentException>(static () => _ = new RibbonControlLength(double.NaN, RibbonControlLengthUnitType.Pixel)).Message;
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }
    }
}
