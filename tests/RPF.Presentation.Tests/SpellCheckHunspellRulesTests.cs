// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using RPF.Text;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the <c>BREAK</c>, <c>COMPOUNDRULE</c> and <c>PHONE</c> settings of Hunspell affix files, with small dictionaries built in memory.</summary>
[NotInParallel]
public sealed class SpellCheckHunspellRulesTests
{
    /// <summary>The start of every affix file of the tests.</summary>
    private const string Header = "SET UTF-8\nTRY abcdefghijklmnopqrstuvwxyz\n";

    /// <summary>A word list of two words.</summary>
    private const string TwoWords = "2\nfoo\nbar\n";

    /// <summary>The two words of the list with a hyphen between them.</summary>
    private const string DashedWord = "foo-bar";

    /// <summary>The two words of the list in the other order, joined.</summary>
    private const string Reversed = "barfoo";

    /// <summary>Removes every dictionary.</summary>
    [After(Test)]
    public void AfterTest() => SpellCheckDictionaries.Clear();

    /// <summary>Without a <c>BREAK</c> line a hyphen breaks a word that is not in the list, so a word of two listed words is correct and a word with an unknown part is not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HyphensBreakWordsByDefault()
    {
        Register($"{Header}WORDCHARS -\n", TwoWords);

        await Assert.That(ErrorsOf("foo-bar foo-baz foo-foo-bar")).IsEquivalentTo(["foo-baz"]);
    }

    /// <summary><c>BREAK 0</c> turns the breaking off.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BreakZeroTurnsBreakingOff()
    {
        Register($"{Header}WORDCHARS -\nBREAK 0\n", TwoWords);

        await Assert.That(ErrorsOf(DashedWord)).IsEquivalentTo([DashedWord]);
    }

    /// <summary>The patterns of the file replace the default ones, and a pattern can have several characters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListedPatternsReplaceTheDefaults()
    {
        Register($"{Header}WORDCHARS -:\nBREAK 1\nBREAK ::\n", TwoWords);

        await Assert.That(ErrorsOf("foo::bar foo-bar foo:bar")).IsEquivalentTo([DashedWord, "foo:bar"]);
    }

    /// <summary>A word that is in the list is correct without breaking, and a forbidden word stays wrong.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListedAndForbiddenWordsAreNotBroken()
    {
        Register($"{Header}WORDCHARS -\nFORBIDDENWORD !\n", "3\nfoo\nbar\nfoo-bar/!\n");

        await Assert.That(ErrorsOf("foo-bar foo")).IsEquivalentTo([DashedWord]);
    }

    /// <summary>A flag pair of a <c>COMPOUNDRULE</c> accepts words made of two parts that have the flags in order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundRulesAcceptPartsInOrder()
    {
        Register($"{Header}COMPOUNDRULE 1\nCOMPOUNDRULE AB\n", "3\nfoo/A\nbar/B\nbaz/C\n");

        await Assert.That(ErrorsOf("foobar barfoo foobaz foo foofoo")).IsEquivalentTo([Reversed, "foobaz", "foofoo"]);
    }

    /// <summary><c>*</c> accepts a flag any number of times and <c>?</c> once or not at all.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundRulesRepeatAndOmitFlags()
    {
        Register($"{Header}COMPOUNDRULE 1\nCOMPOUNDRULE A*B?C\n", "3\nfoo/A\nbar/B\nbaz/C\n");

        await Assert.That(ErrorsOf("foofoobarbaz foobaz foobarbaz bazfoo foobar barbaz barbarbaz")).IsEquivalentTo(["bazfoo", "foobar", "barbarbaz"]);
    }

    /// <summary>Several rules are tried, and a part has to be at least <c>COMPOUNDMIN</c> long.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundRulesTryEveryRuleAndHonourTheMinimumLength()
    {
        Register($"{Header}COMPOUNDMIN 3\nCOMPOUNDRULE 2\nCOMPOUNDRULE AB\nCOMPOUNDRULE CA\n", "4\nfoo/AC\nbar/B\nab/B\nbaz/C\n");

        await Assert.That(ErrorsOf("foobar foofoo bazfoo fooab barfoo")).IsEquivalentTo(["fooab", Reversed]);
    }

    /// <summary>Flags that are written with several characters or numbers are written in parentheses in the rules.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundRulesReadLongAndNumericFlags()
    {
        Register($"{Header}FLAG long\nCOMPOUNDRULE 1\nCOMPOUNDRULE (aa)(bb)*\n", "3\nfoo/aa\nbar/bb\nbaz/cc\n");
        var longFlags = ErrorsOf("foobar foobarbar barfoo");
        Register($"{Header}FLAG num\nCOMPOUNDRULE 1\nCOMPOUNDRULE (10)(20)\n", "3\nfoo/10\nbar/20\nbaz/30\n");
        var numericFlags = ErrorsOf("foobar barfoo foobaz");

        await Assert.That(longFlags).IsEquivalentTo([Reversed]);
        await Assert.That(numericFlags).IsEquivalentTo([Reversed, "foobaz"]);
    }

    /// <summary>A word that only occurs in compound words is correct inside a compound word of a rule, and wrong on its own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundRulesAcceptWordsThatOnlyOccurInCompounds()
    {
        Register($"{Header}ONLYINCOMPOUND O\nCOMPOUNDRULE 1\nCOMPOUNDRULE AB\n", "2\nfoo/A\nbar/BO\n");

        await Assert.That(ErrorsOf("foobar bar")).IsEquivalentTo(["bar"]);
    }

    /// <summary>A word that sounds like a word of the list is suggested although it is more than two edits away.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PhoneticRulesSuggestWordsThatSoundAlike()
    {
        Register($"{Header}PHONE 7\nPHONE PH F\nPHONE F F\nPHONE N N\nPHONE O O\nPHONE G G\nPHONE R R\nPHONE A A\n", "2\nphonograph\nbook\n");
        var box = SpellCheckTestDictionaries.CreateBox("fonograf");

        var suggestions = SuggestionsOf(box);

        await Assert.That(suggestions).Contains("phonograph");
        await Assert.That(suggestions).DoesNotContain("book");
    }

    /// <summary>Without a phonetic table, and with the n-gram suggestions off, the same word gets no suggestion, so the suggestion comes from the table.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutPhoneRulesTheSoundIsNotUsed()
    {
        Register($"{Header}MAXNGRAMSUGS 0\n", "2\nphonograph\nbook\n");
        var box = SpellCheckTestDictionaries.CreateBox("fonograf");

        await Assert.That(SuggestionsOf(box)).DoesNotContain("phonograph");
    }

    /// <summary>A rule with a replacement of <c>_</c> gives no code, and a context mark limits a rule to the start of the word.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PhoneticRulesHonourMarksAndEmptyReplacements()
    {
        Register($"{Header}PHONE 8\nPHONE K^ _\nPHONE K K\nPHONE N N\nPHONE I I\nPHONE G _\nPHONE H _\nPHONE T T\nPHONE E$ _\n", "2\nnight\nknight\n");
        var box = SpellCheckTestDictionaries.CreateBox("knite");

        var suggestions = SuggestionsOf(box);

        await Assert.That(suggestions).Contains("night");
        await Assert.That(suggestions).Contains("knight");
    }

    /// <summary>Registers a dictionary for the language of the text boxes.</summary>
    /// <param name="affix">The affix file.</param>
    /// <param name="words">The word list.</param>
    private static void Register(string affix, string words) => SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, words);

    /// <summary>Finds the misspelled words of a text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The misspelled words.</returns>
    private static string[] ErrorsOf(string text) => SpellCheckTestDictionaries.ErrorsOf(SpellCheckTestDictionaries.CreateBox(text));

    /// <summary>Gets the suggestions for the first error of a text box.</summary>
    /// <param name="box">The text box.</param>
    /// <returns>The suggestions.</returns>
    private static string[] SuggestionsOf(TextBox box)
    {
        var error = box.GetSpellingError(0);
        return error is null ? [] : [.. error.Suggestions];
    }
}
