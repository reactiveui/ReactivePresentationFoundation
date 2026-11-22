// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using RPF.Text;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the managed spelling engine through text boxes: Hunspell dictionaries built in memory, their affix rules, case rules, suggestions and custom dictionaries.</summary>
[NotInParallel]
public sealed class SpellCheckEngineTests
{
    /// <summary>The most suggestions the engine gives.</summary>
    private const int MostSuggestions = 10;

    /// <summary>The number of distinct suggestions converted to the same output in the conversion test.</summary>
    private const int DuplicateSuggestions = 2;

    /// <summary>A word of the custom dictionaries.</summary>
    private const string Word = "foobar";

    /// <summary>The language that no dictionary exists for.</summary>
    private const string UnknownLanguage = "qq-QQ";

    /// <summary>Registers the test dictionary.</summary>
    [Before(Test)]
    public void BeforeTest() => SpellCheckTestDictionaries.RegisterEnglish();

    /// <summary>Removes every dictionary.</summary>
    [After(Test)]
    public void AfterTest() => SpellCheckDictionaries.Clear();

    /// <summary>Words of the list are correct and other words are errors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainWordsAreCheckedAgainstTheList()
    {
        var box = SpellCheckTestDictionaries.CreateBox("the dgo and hello wrold");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["dgo", "and", "wrold"]);
    }

    /// <summary>Related-character groups can repair multiple letters in the same candidate.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelatedCharactersCanRepairSeveralPositions()
    {
        const string affix = "SET UTF-8\nTRY abcdefghijklmnopqrstuvwxyz\nMAP 1\nMAP oö\n";
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, "1\nööö\n");

        await Assert.That(Suggestions("ooo", 0)).Contains("ööö");
    }

    /// <summary>Parenthesized MAP members are treated as sequences and can map in either direction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelatedCharactersSupportSequences()
    {
        const string affix = "SET UTF-8\nTRY abcdefghijklmnopqrstuvwxyz\nMAP 1\nMAP (ss)ß\n";
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, "1\nmaß\n");
        await Assert.That(Suggestions("mass", 0)).Contains("maß");

        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, "1\nmass\n");
        await Assert.That(Suggestions("maß", 0)).Contains("mass");
    }

    /// <summary>Related-character suggestions respect the dictionary's no-suggest flag.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelatedCharactersRespectNoSuggest()
    {
        const string affix = "SET UTF-8\nNOSUGGEST Z\nMAP 1\nMAP oö\n";
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, "1\nööö/Z\n");

        await Assert.That(Suggestions("ooo", 0)).DoesNotContain("ööö");
    }

    /// <summary>A large related-character table does not prevent an ordinary affixed-word correction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelatedCharacterSearchLeavesBudgetForOrdinaryCorrections()
    {
        const char firstRelated = '\u00c0';
        const char lastRelated = '\u013f';
        var affix = new StringBuilder("SET UTF-8\nTRY abcdefghijklmnopqrstuvwxyz\nSFX X Y 1\nSFX X 0 z .\nMAP 1\nMAP a");
        for (var value = (int)firstRelated; value <= lastRelated; value++)
        {
            _ = affix.Append((char)value);
        }

        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix.ToString(), "1\naaaaa/X\n");

        await Assert.That(Suggestions("aaaaaa", 0)).Contains("aaaaaz");
    }

    /// <summary>Ordinary-correction capacity does not shorten the related-character search budget.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelatedCharacterSearchRetainsItsOwnBudget()
    {
        const char firstRelated = '\u00c0';
        const char lastRelated = '\u00d2';
        var affix = new StringBuilder("SET UTF-8\nTRY abcdefghijklmnopqrstuvwxyz\nMAP 1\nMAP a");
        for (var value = (int)firstRelated; value <= lastRelated; value++)
        {
            _ = affix.Append((char)value);
        }

        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix.ToString(), "1\naaaaaÂÏÒ\n");

        await Assert.That(Suggestions("aaaaaaaa", 0)).Contains("aaaaaÂÏÒ");
    }

    /// <summary>Hunspell input conversion uses the longest match without converting its own output or suggestion candidates again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InputConversionsApplyOnceBeforeLookupAndSuggestions()
    {
        const string affix = """
            SET UTF-8
            TRY abcdefghijklmnopqrstuvwxyz
            ICONV 4
            ICONV ph f
            ICONV f v
            ICONV aa x
            ICONV aab y
            """;
        const string words = """
            3
            foto
            x
            y
            """;
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, words);
        var box = SpellCheckTestDictionaries.CreateBox("photo foto aa aab ab photu PHOTO");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["foto", "ab", "photu", "PHOTO"]);
        await Assert.That(Suggestions("photu", 0)).Contains("foto");
    }

    /// <summary>For duplicate input patterns, the last dictionary rule takes precedence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LastDuplicateInputConversionWins()
    {
        const string affix = """
            SET UTF-8
            ICONV 2
            ICONV ab xx
            ICONV ab yy
            """;
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, "1\nyy\n");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(SpellCheckTestDictionaries.CreateBox("ab"))).IsEmpty();
    }

    /// <summary>The input conversion search follows the native ordered-prefix lookup for overlapping patterns.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InputConversionUsesNativeOverlappingSearch()
    {
        const string affix = """
            SET UTF-8
            ICONV 3
            ICONV a x
            ICONV ab y
            ICONV f z
            """;
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, "2\nac\ny\n");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(SpellCheckTestDictionaries.CreateBox("ac xc ab"))).IsEquivalentTo(["xc"]);
    }

    /// <summary>The output conversion search follows the native ordered-prefix lookup for overlapping patterns.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutputConversionUsesNativeOverlappingSearch()
    {
        const string affix = """
            SET UTF-8
            TRY abcdefghijklmnopqrstuvwxyz
            OCONV 3
            OCONV a x
            OCONV ab y
            OCONV f z
            """;
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, "2\ncat\nabed\n");

        await Assert.That(Suggestions("cbt", 0)).Contains("cat");
        await Assert.That(Suggestions("abee", 0)).Contains("yed");
    }

    /// <summary>UTF-8 conversion patterns sort supplementary scalars after high BMP scalars, as their bytes do.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Utf8InputConversionUsesEncodedPatternOrder()
    {
        const string affix = """
            SET UTF-8
            ICONV 3
            ICONV 𐐨 q
            ICONV 𐐨b r
            ICONV ﬀ s
            """;
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, "1\nqc\n");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(SpellCheckTestDictionaries.CreateBox("𐐨c 𐐨d"))).IsEquivalentTo(["𐐨d"]);
    }

    /// <summary>UTF-8 output conversions use the same encoded pattern order as input conversions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Utf8OutputConversionUsesEncodedPatternOrder()
    {
        const string affix = """
            SET UTF-8
            TRY abcdefghijklmnopqrstuvwxyz
            OCONV 3
            OCONV 𐐨 q
            OCONV 𐐨b r
            OCONV ﬀ s
            """;
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, "1\n𐐨c\n");

        await Assert.That(Suggestions("𐐨d", 0)).Contains("qc");
    }

    /// <summary>An unmatched supplementary character is copied as a scalar, rather than matching a replacement-character pattern at its low surrogate.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Utf8ConversionDoesNotSplitUnmatchedSupplementaryScalars()
    {
        const string affix = "SET UTF-8\nICONV 1\nICONV � x\n";
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, "1\n𐐨c\n");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(SpellCheckTestDictionaries.CreateBox("𐐨c"))).IsEmpty();
    }

    /// <summary>Input conversions select whole-word, end, start and unanchored variants at the appropriate boundaries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InputConversionContextAndFallbackFollowHunspell()
    {
        const string affix = """
            SET UTF-8
            ICONV 5
            ICONV ab xx
            ICONV _ab ss
            ICONV ab_ ee
            ICONV _ab_ ww
            ICONV _ab tt
            """;
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, "4\nww\nttcd\ncdee\ncdxxef\n");
        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(SpellCheckTestDictionaries.CreateBox("ab abcd cdab cdabef bad"))).IsEquivalentTo(["bad"]);

        const string fallback = """
            SET UTF-8
            ICONV 3
            ICONV ab xx
            ICONV _ab ss
            ICONV ab_ ee
            """;
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, fallback, "1\nee\n");
        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(SpellCheckTestDictionaries.CreateBox("ab"))).IsEmpty();

        const string longer = """
            SET UTF-8
            ICONV 2
            ICONV ab qq
            ICONV _abc zzz
            """;
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, longer, "1\nxabcx\n");
        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(SpellCheckTestDictionaries.CreateBox("xabcx"))).IsEmpty();
    }

    /// <summary>Output conversion observes the same word-boundary contexts as input conversion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutputConversionUsesWordBoundaryContext()
    {
        const string affix = """
            SET UTF-8
            TRY abcdefghijklmnopqrstuvwxyz
            OCONV 5
            OCONV ab xx
            OCONV _ab ss
            OCONV ab_ ee
            OCONV _ab_ ww
            OCONV _ab tt
            """;
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, "4\nab\nabcd\ncdab\ncdabef\n");

        await Assert.That(Suggestions("ac", 0)).Contains("ww");
        await Assert.That(Suggestions("abce", 0)).Contains("ttcd");
        await Assert.That(Suggestions("ceab", 0)).Contains("cdee");
        await Assert.That(Suggestions("ceabef", 0)).Contains("cdxxef");
    }

    /// <summary>Output conversion applies to each suggestion without altering dictionary lookup or removing duplicates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutputConversionsApplyAfterSuggestionsAreSelected()
    {
        const string affix = """
            SET UTF-8
            TRY abcdefghijklmnopqrstuvwxyz
            OCONV 2
            OCONV a x
            OCONV u x
            """;
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, "2\ncat\ncut\n");
        var errors = SpellCheckTestDictionaries.ErrorsOf(SpellCheckTestDictionaries.CreateBox("cbt cat cut cxt"));
        var suggestions = Suggestions("cbt", 0);

        await Assert.That(errors).IsEquivalentTo(["cbt", "cxt"]);
        await Assert.That(suggestions.Length).IsEqualTo(DuplicateSuggestions);
        await Assert.That(suggestions[0]).IsEqualTo("cxt");
        await Assert.That(suggestions[1]).IsEqualTo("cxt");
    }

    /// <summary>The longest output pattern is applied without converting the replacement again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutputConversionsUseLongestPatternOnce()
    {
        const string affix = """
            SET UTF-8
            TRY abcdefghijklmnopqrstuvwxyz
            OCONV 2
            OCONV a x
            OCONV ab y
            """;
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, affix, "1\nabed\n");

        await Assert.That(Suggestions("abee", 0)).Contains("yed");
        const string noRecursion = """
            SET UTF-8
            TRY abcdefghijklmnopqrstuvwxyz
            OCONV 2
            OCONV f ph
            OCONV p q
            """;
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, noRecursion, "1\nfoo\n");
        await Assert.That(Suggestions("foa", 0)).Contains("phoo");
    }

    /// <summary>A suffix rule applies to the stems that carry its flag and meet its condition, and removes the characters it strips.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuffixesFollowFlagsAndConditions()
    {
        var box = SpellCheckTestDictionaries.CreateBox("cats dogs parties partys catss walks");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["partys", "catss"]);
    }

    /// <summary>A prefix rule applies to its stems, and a prefix combines with a suffix when both allow the cross product.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrefixesAndTheCrossProduct()
    {
        var box = SpellCheckTestDictionaries.CreateBox("uncat uncats unbird birded unbirded undog unhappy");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["unbirded", "undog"]);
    }

    /// <summary>A suffix that follows another suffix is accepted when the first one allows it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContinuationFlagsAllowASecondSuffix()
    {
        var box = SpellCheckTestDictionaries.CreateBox("doing doings dos");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["dos"]);
    }

    /// <summary>A word that needs an affix is only correct with one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StemsThatNeedAnAffixAreNotWordsOnTheirOwn()
    {
        var box = SpellCheckTestDictionaries.CreateBox("walk walks");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["walk"]);
    }

    /// <summary>A word with the forbidden flag is an error although it is in the list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForbiddenWordsAreErrors()
    {
        var box = SpellCheckTestDictionaries.CreateBox("color colour Colour");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["colour", "Colour"]);
    }

    /// <summary>A capitalised or capital form of a lower-case entry is correct, and the reverse is not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapitalisedFormsOfLowerCaseEntriesAreAccepted()
    {
        var box = SpellCheckTestDictionaries.CreateBox("Cat CAT cAt Paris PARIS paris NASA nasa Nasa iPhone IPHONE");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["cAt", "paris", "nasa", "Nasa", "IPHONE"]);
    }

    /// <summary>A word that has to keep its case is only correct as it is written in the list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeepCaseWordsAcceptOnlyTheirOwnCase()
    {
        var box = SpellCheckTestDictionaries.CreateBox("kg Kg KG");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["Kg", "KG"]);
    }

    /// <summary>Parts that carry the compound flag form compound words when each part is long enough.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundWordsAreBuiltFromFlaggedParts()
    {
        var box = SpellCheckTestDictionaries.CreateBox("sunflower flowersun sunxflower sunsun");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["sunxflower"]);
    }

    /// <summary>Apostrophes inside a word belong to it, whichever apostrophe is typed; digits, single letters and addresses are not checked.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TokenisationFollowsWordRules()
    {
        var box = SpellCheckTestDictionaries.CreateBox("don't don’t dont abc123 x me@host.zzz www.qqq.zzz a/b");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["dont"]);
    }

    /// <summary>A language without a dictionary is not checked.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LanguageWithoutADictionaryIsNotChecked()
    {
        var box = SpellCheckTestDictionaries.CreateBox("xyzzy qwerty");
        box.Language = System.Windows.Markup.XmlLanguage.GetLanguage(UnknownLanguage);

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEmpty();
    }

    /// <summary>A dictionary registered for a neutral language serves its regional languages.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NeutralDictionaryServesRegionalLanguages()
    {
        SpellCheckDictionaries.Clear();
        SpellCheckTestDictionaries.Register("fr", SpellCheckTestDictionaries.EnglishAffix, SpellCheckTestDictionaries.EnglishWords);
        var box = SpellCheckTestDictionaries.CreateBox("the dgo");
        box.Language = System.Windows.Markup.XmlLanguage.GetLanguage("fr-FR");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["dgo"]);
    }

    /// <summary>A dictionary whose encoding this runtime cannot decode is skipped, so nothing is flagged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedEncodingSkipsTheDictionary()
    {
        SpellCheckDictionaries.Clear();
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, "SET NO-SUCH-ENCODING\n", "1\nword\n");
        var box = SpellCheckTestDictionaries.CreateBox("nothing is flagged");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEmpty();
    }

    /// <summary>A dictionary in the ISO 8859-1 encoding is read with that encoding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Latin1DictionariesAreDecoded()
    {
        SpellCheckDictionaries.Clear();
        var latin1 = Encoding.Latin1;
        SpellCheckTestDictionaries.Register(SpellCheckTestDictionaries.English, latin1.GetBytes("SET ISO8859-1\n"), latin1.GetBytes("1\ncafé\n"));
        var box = SpellCheckTestDictionaries.CreateBox("café cafe");

        await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["cafe"]);
    }

    /// <summary>The first suggestion for a swapped pair of letters is the word, and the capitalisation of the misspelled word is kept.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuggestionsRepairSwappedLettersAndKeepCapitalisation()
    {
        var lower = Suggestions("teh", 0);
        var title = Suggestions("Teh", 0);
        var upper = Suggestions("TEH", 0);

        await Assert.That(lower[0]).IsEqualTo("the");
        await Assert.That(title[0]).IsEqualTo("The");
        await Assert.That(upper[0]).IsEqualTo("THE");
    }

    /// <summary>Replacement patterns, capitalisation variants, a split into two words and words two edits away are suggested.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuggestionsUseReplacementsCaseVariantsSplitsAndTwoEdits()
    {
        await Assert.That(Suggestions("foto", 0)[0]).IsEqualTo("photo");
        await Assert.That(Suggestions("paris", 0)[0]).IsEqualTo("Paris");
        await Assert.That(Suggestions("alot", 0)).Contains("a lot");
        await Assert.That(Suggestions("catto", 0)).Contains("cat");
        await Assert.That(Suggestions("cato", 0)[0]).IsEqualTo("cat");
    }

    /// <summary>Words that carry the no-suggest flag are never suggested, and the number of suggestions is capped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoSuggestWordsAreLeftOutAndTheListIsCapped()
    {
        await Assert.That(Suggestions("damm", 0)).DoesNotContain("damn");
        await Assert.That(Suggestions("aaa", 0).Length).IsLessThanOrEqualTo(MostSuggestions);
    }

    /// <summary>A custom dictionary adds words, in any capitalisation rule of the lists, and a dictionary with a locale identifier only applies to its language.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomDictionariesAddWordsForTheirLanguage()
    {
        var path = Path.Combine(Path.GetTempPath(), $"spell-engine-{Guid.NewGuid():N}.lex");
        await File.WriteAllTextAsync(path, "#LID 1033\nfoobar\nBazQux\n");
        try
        {
            var box = SpellCheckTestDictionaries.CreateBox("foobar Foobar FOOBAR BazQux bazqux");
            _ = box.SpellCheck.CustomDictionaries.Add(new Uri(path));

            await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["bazqux"]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>The words of a custom dictionary for one language are still errors in another language that has a dictionary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomDictionaryWithALocaleOnlyAppliesToThatLanguage()
    {
        SpellCheckTestDictionaries.Register("de-DE", SpellCheckTestDictionaries.EnglishAffix, SpellCheckTestDictionaries.EnglishWords);
        var path = Path.Combine(Path.GetTempPath(), $"spell-engine-{Guid.NewGuid():N}.lex");
        await File.WriteAllTextAsync(path, $"#LID 1033\n{Word}\n");
        try
        {
            var english = SpellCheckTestDictionaries.CreateBox(Word);
            var german = SpellCheckTestDictionaries.CreateBox(Word);
            german.Language = System.Windows.Markup.XmlLanguage.GetLanguage("de-DE");
            _ = english.SpellCheck.CustomDictionaries.Add(new Uri(path));
            _ = german.SpellCheck.CustomDictionaries.Add(new Uri(path));

            await Assert.That(SpellCheckTestDictionaries.ErrorsOf(english)).IsEmpty();
            await Assert.That(SpellCheckTestDictionaries.ErrorsOf(german)).IsEquivalentTo([Word]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Dictionary files in a search directory are found by the language of the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DictionariesAreFoundInSearchDirectories()
    {
        SpellCheckDictionaries.Clear();
        var directory = Path.Combine(Path.GetTempPath(), $"spell-dir-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        await File.WriteAllTextAsync(Path.Combine(directory, "en_US.aff"), "SET UTF-8\n");
        await File.WriteAllTextAsync(Path.Combine(directory, "en_US.dic"), "1\nzork\n");
        try
        {
            SpellCheckDictionaries.AddSearchDirectory(directory);
            var box = SpellCheckTestDictionaries.CreateBox("zork zorc");

            await Assert.That(SpellCheckTestDictionaries.ErrorsOf(box)).IsEquivalentTo(["zorc"]);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    /// <summary>Gets the suggestions for the misspelled word of a text box that holds only that word.</summary>
    /// <param name="word">The misspelled word.</param>
    /// <param name="index">The index of a character of the word.</param>
    /// <returns>The suggestions.</returns>
    private static string[] Suggestions(string word, int index)
    {
        var box = SpellCheckTestDictionaries.CreateBox(word);
        var error = box.GetSpellingError(index) ?? throw new InvalidOperationException($"{word} is not misspelled");
        return [.. error.Suggestions];
    }
}
