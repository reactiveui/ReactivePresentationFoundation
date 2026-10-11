// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Text;

namespace RPF.Presentation.Tests;

/// <summary>Verifies stacked affixes (two suffixes, prefix and suffix dependencies, COMPLEXPREFIXES, CIRCUMFIX, NEEDAFFIX) and BREAK in Hunspell affix files.</summary>
[NotInParallel]
public sealed class SpellCheckHunspellAffixTests
{
    /// <summary>The start of every affix file of the tests.</summary>
    private const string Header = "SET UTF-8\nTRY abcdefghijklmnopqrstuvwxyz\n";

    /// <summary>The word that the stacking examples start from.</summary>
    private const string Drinkable = "drinkable";

    /// <summary>The plural of the word that the stacking examples start from.</summary>
    private const string Drinkables = "drinkables";

    /// <summary>The word list of the break examples.</summary>
    private const string TwoWords = "2\nfoo\nbar\n";

    /// <summary>The number of words that are joined with nine hyphens, which still lets a word be broken.</summary>
    private const int WordsWithNineBreaks = 10;

    /// <summary>The number of words that are joined with ten hyphens, which do not.</summary>
    private const int WordsWithTenBreaks = 11;

    /// <summary>The length of a stem that does not fit the stack buffer of the affix matcher.</summary>
    private const int LongStemLength = 300;

    /// <summary>The pieces of the Hungarian superlative example of the manual.</summary>
    private const string CircumfixAffix = "CIRCUMFIX X\nPFX A Y 1\nPFX A 0 leg/X .\nPFX B Y 1\nPFX B 0 legesleg/X .\n"
        + "SFX C Y 3\nSFX C 0 obb .\nSFX C 0 obb/AX .\nSFX C 0 obb/BX .\n";

    /// <summary>Removes every dictionary.</summary>
    [After(Test)]
    public void AfterTest() => SpellCheckDictionaries.Clear();

    /// <summary>The manual's twofold suffix example: <c>able</c> has the continuation class of the plural, so <c>drinkables</c> is correct and <c>drinks</c> is not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TwoSuffixesCanFollowEachOther()
    {
        Register($"{Header}SFX Y Y 1\nSFX Y 0 s .\nSFX X Y 1\nSFX X 0 able/Y .\n", "1\ndrink/X\n");

        await Assert.That(ErrorsOf($"drink {Drinkable} {Drinkables} drinks drinkabless")).IsEquivalentTo(["drinks", "drinkabless"]);
    }

    /// <summary>A word that is longer than the stack buffer of the affix matcher is stripped and checked like a short one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AVeryLongWordTakesItsSuffixes()
    {
        var stem = new string('a', LongStemLength);
        Register($"{Header}SFX Y Y 1\nSFX Y 0 s .\nSFX X Y 1\nSFX X 0 able/Y .\n", $"1\n{stem}/X\n");

        await Assert.That(ErrorsOf($"{stem} {stem}able {stem}ables {stem}abless")).IsEquivalentTo([$"{stem}abless"]);
    }

    /// <summary>The manual's prefix and suffix dependency example: the prefix <c>un</c> is only allowed on a word that has the suffix <c>able</c>.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task APrefixCanDependOnASuffix()
    {
        Register(
            $"{Header}PFX P Y 1\nPFX P 0 un .\nSFX S Y 1\nSFX S 0 s .\nSFX Q Y 1\nSFX Q 0 s .\nSFX R Y 1\nSFX R 0 able/PS .\n",
            "2\ndrink/RQ\ndrink/S\n");

        await Assert.That(ErrorsOf($"drink drinks {Drinkable} {Drinkables} undrinkable undrinkables undrink undrinks")).IsEquivalentTo(["undrink", "undrinks"]);
    }

    /// <summary>A suffix with a continuation flag that is no suffix of the word is not accepted: the second suffix has to be allowed by the first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASecondSuffixNeedsTheContinuationFlag()
    {
        Register($"{Header}SFX Y Y 1\nSFX Y 0 s .\nSFX X Y 1\nSFX X 0 able .\n", "1\ndrink/XY\n");

        await Assert.That(ErrorsOf($"drinks {Drinkable} {Drinkables}")).IsEquivalentTo([Drinkables]);
    }

    /// <summary>Only two suffixes are stacked.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoMoreThanTwoSuffixesAreStacked()
    {
        Register($"{Header}SFX Z Y 1\nSFX Z 0 ing .\nSFX Y Y 1\nSFX Y 0 s/Z .\nSFX X Y 1\nSFX X 0 able/Y .\n", "1\ndrink/X\n");

        await Assert.That(ErrorsOf($"{Drinkable} {Drinkables} drinkablesing")).IsEquivalentTo(["drinkablesing"]);
    }

    /// <summary>The manual's circumfix example: <c>leg</c> and <c>obb</c> only occur together.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CircumfixNeedsBothAffixes()
    {
        Register($"{Header}{CircumfixAffix}", "1\nnagy/C\n");

        await Assert.That(ErrorsOf("nagy nagyobb legnagyobb legeslegnagyobb legnagy legeslegnagy")).IsEquivalentTo(["legnagy", "legeslegnagy"]);
    }

    /// <summary>Without <c>CIRCUMFIX</c> a prefix and a suffix that carry the circumfix flag stand alone, and with it each needs the other.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheCircumfixFlagMakesAffixesDependOnEachOther()
    {
        const string rules = "PFX A Y 1\nPFX A 0 leg/X .\nSFX C Y 1\nSFX C 0 obb/X .\n";
        Register($"{Header}{rules}", "1\nnagy/AC\n");
        var free = ErrorsOf("legnagy nagyobb legnagyobb");
        Register($"{Header}CIRCUMFIX X\n{rules}", "1\nnagy/AC\n");
        var bound = ErrorsOf("legnagy nagyobb legnagyobb");

        await Assert.That(free).IsEmpty();
        await Assert.That(bound).IsEquivalentTo(["legnagy", "nagyobb"]);
    }

    /// <summary>A stem with <c>NEEDAFFIX</c> is only correct with an affix.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NeedAffixStemsNeedAnAffix()
    {
        Register($"{Header}NEEDAFFIX N\nSFX S Y 1\nSFX S 0 s .\n", "1\nfoo/NS\n");

        await Assert.That(ErrorsOf("foo foos")).IsEquivalentTo(["foo"]);
    }

    /// <summary>An affix with <c>NEEDAFFIX</c> is only correct with another affix.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NeedAffixAffixesNeedAnotherAffix()
    {
        Register($"{Header}NEEDAFFIX N\nSFX I Y 1\nSFX I 0 ing/SN .\nSFX S Y 1\nSFX S 0 s .\n", "1\nwalk/I\n");

        await Assert.That(ErrorsOf("walk walking walkings")).IsEquivalentTo(["walking"]);
    }

    /// <summary>With <c>COMPLEXPREFIXES</c> two prefixes are stacked, and only one suffix.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComplexPrefixesStackTwoPrefixes()
    {
        const string rules = "PFX A Y 1\nPFX A 0 re/B .\nPFX B Y 1\nPFX B 0 un .\nSFX Y Y 1\nSFX Y 0 s .\nSFX X Y 1\nSFX X 0 able/Y .\n";
        Register($"{Header}{rules}", "2\nfoo/A\ndrink/X\n");
        var simple = ErrorsOf($"refoo unrefoo reunfoo {Drinkable} {Drinkables}");
        Register($"{Header}COMPLEXPREFIXES\n{rules}", "2\nfoo/A\ndrink/X\n");
        var complex = ErrorsOf($"refoo unrefoo reunfoo {Drinkable} {Drinkables}");

        await Assert.That(simple).IsEquivalentTo(["unrefoo", "reunfoo"]);
        await Assert.That(complex).IsEquivalentTo(["reunfoo", Drinkables]);
    }

    /// <summary>The manual's note on <c>BREAK</c>: the breaks are recursive, so a word with several breaks is correct when every part is.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BreaksAreRecursive()
    {
        Register($"{Header}WORDCHARS -–\nBREAK 2\nBREAK -\nBREAK –\n", TwoWords);

        await Assert.That(ErrorsOf("foo-bar bar-foo foo-foo–bar-bar foo-baz")).IsEquivalentTo(["foo-baz"]);
    }

    /// <summary>A pattern that starts with <c>^</c> cuts its text from the start of a word and a pattern that ends with <c>$</c> cuts it from the end; the rest is checked as a word.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnchoredBreaksCutAtTheEdges()
    {
        Register($"{Header}BREAK 2\nBREAK ^un\nBREAK ly$\n", TwoWords);

        await Assert.That(ErrorsOf("unfoo barly unbarly fooun lybar unly foo")).IsEquivalentTo(["fooun", "lybar", "unly"]);
    }

    /// <summary>A word with ten places where a break pattern occurs is not broken; one with nine is.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WordsWithTenBreakPointsAreNotBroken()
    {
        Register($"{Header}WORDCHARS -\n", TwoWords);
        var nine = Hyphenated(WordsWithNineBreaks);
        var ten = Hyphenated(WordsWithTenBreaks);

        await Assert.That(ErrorsOf($"{nine} {ten}")).IsEquivalentTo([ten]);
    }

    /// <summary>Joins a number of the word <c>foo</c> with hyphens.</summary>
    /// <param name="count">The number of words.</param>
    /// <returns>The text.</returns>
    private static string Hyphenated(int count)
    {
        var builder = new System.Text.StringBuilder();
        for (var index = 0; index < count; index++)
        {
            _ = builder.Append(index == 0 ? "foo" : "-foo");
        }

        return builder.ToString();
    }

    /// <summary>Registers a dictionary for the language of the text boxes.</summary>
    /// <param name="affix">The affix file.</param>
    /// <param name="words">The word list.</param>
    private static void Register(string affix, string words) => SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, words);

    /// <summary>Finds the misspelled words of a text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The misspelled words.</returns>
    private static string[] ErrorsOf(string text) => SpellCheckTestDictionaries.ErrorsOfText(text);
}
