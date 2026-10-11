// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Text;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the compound options of Hunspell affix files: compound flags, affix permissions, CHECKCOMPOUND options and COMPOUNDRULE.</summary>
[NotInParallel]
public sealed class SpellCheckHunspellCompoundTests
{
    /// <summary>The start of every affix file of the tests.</summary>
    private const string Header = "SET UTF-8\nTRY abcdefghijklmnopqrstuvwxyz\n";

    /// <summary>The compound word of two words of the lists.</summary>
    private const string FooBar = "foobar";

    /// <summary>A compound word with a capital letter where its parts meet.</summary>
    private const string MixedCase = "fooBar";

    /// <summary>A word list of two words that can be parts of a compound word.</summary>
    private const string TwoCompoundWords = "2\nfoo/X\nbar/X\n";

    /// <summary>The affix file of the German compounding example of the Hunspell manual, with the decapitalizing prefixes of the letters A and C.</summary>
    private const string GermanAffix = """
        SET UTF-8
        COMPOUNDBEGIN U
        COMPOUNDMIDDLE V
        COMPOUNDEND W
        COMPOUNDPERMITFLAG P
        ONLYINCOMPOUND X
        CHECKCOMPOUNDCASE
        COMPOUNDMIN 1
        WORDCHARS -
        SFX A Y 3
        SFX A 0 s/UPX .
        SFX A 0 s/VPDX .
        SFX A 0 0/WXD .
        SFX B Y 2
        SFX B 0 0/UPX .
        SFX B 0 0/VWXDP .
        SFX C Y 1
        SFX C 0 n/WD .
        FORBIDDENWORD Z
        PFX - Y 1
        PFX - 0 -/P .
        PFX D Y 2
        PFX D A a/PX A
        PFX D C c/PX C
        """;

    /// <summary>The word list of the German compounding example.</summary>
    private const string GermanWords = "4\nArbeit/A-\nComputer/BC-\n-/W\nArbeitsnehmer/Z\n";

    /// <summary>Removes every dictionary.</summary>
    [After(Test)]
    public void AfterTest() => SpellCheckDictionaries.Clear();

    /// <summary>The manual's first compounding example: with <c>COMPOUNDFLAG</c> two flagged words make <c>foobar</c> and <c>barfoo</c>.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundFlagJoinsFlaggedWords()
    {
        Register($"{Header}COMPOUNDFLAG X\n", TwoCompoundWords);

        await Assert.That(ErrorsOf("foobar barfoo foo foobaz")).IsEquivalentTo(["foobaz"]);
    }

    /// <summary>A word with <c>COMPOUNDBEGIN</c> only starts a compound word, <c>COMPOUNDMIDDLE</c> only stands inside it, and <c>COMPOUNDEND</c> only ends it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PositionFlagsDecideWhereAWordMayStand()
    {
        Register($"{Header}COMPOUNDBEGIN B\nCOMPOUNDMIDDLE M\nCOMPOUNDEND E\n", "3\npre/B\nmid/M\nsuf/E\n");

        await Assert.That(ErrorsOf("presuf premidsuf premidmidsuf sufpre midsuf premid presufmid")).IsEquivalentTo(["sufpre", "midsuf", "premid", "presufmid"]);
    }

    /// <summary><c>COMPOUNDLAST</c> is the older name of <c>COMPOUNDEND</c>.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundLastIsTheOldNameOfCompoundEnd()
    {
        Register($"{Header}COMPOUNDBEGIN B\nCOMPOUNDLAST E\n", "2\npre/B\nsuf/E\n");

        await Assert.That(ErrorsOf("presuf sufpre")).IsEquivalentTo(["sufpre"]);
    }

    /// <summary><c>COMPOUNDWORDMAX</c> limits the number of words, and a word with the <c>COMPOUNDROOT</c> flag counts as two.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundWordMaxCountsWordsAndRoots()
    {
        Register($"{Header}COMPOUNDFLAG X\nCOMPOUNDWORDMAX 2\n", "3\nfoo/X\nbar/X\nbaz/X\n");
        var plain = ErrorsOf("foobar foobarbaz");
        Register($"{Header}COMPOUNDFLAG X\nCOMPOUNDWORDMAX 3\nCOMPOUNDROOT R\n", "2\nfoo/XR\nbar/X\n");
        var roots = ErrorsOf("foobar barfoo barbarbar foobarbar barbarfoo");

        await Assert.That(plain).IsEquivalentTo(["foobarbaz"]);
        await Assert.That(roots).IsEquivalentTo(["foobarbar", "barbarfoo"]);
    }

    /// <summary>Without <c>COMPOUNDWORDMAX</c> a compound word can have more than four parts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundWordsAreNotLimitedToFourParts()
    {
        Register($"{Header}COMPOUNDFLAG X\n", TwoCompoundWords);

        await Assert.That(ErrorsOf("foobarfoobarfoobar foobarfoobarfoobax")).IsEquivalentTo(["foobarfoobarfoobax"]);
    }

    /// <summary>Parts must be at least <c>COMPOUNDMIN</c> long.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundMinLimitsTheLengthOfParts()
    {
        Register($"{Header}COMPOUNDFLAG X\nCOMPOUNDMIN 4\n", "2\nfoo/X\nfood/X\n");

        await Assert.That(ErrorsOf("foodfood foofood fooffoo")).IsEquivalentTo(["foofood", "fooffoo"]);
    }

    /// <summary>A prefix is allowed on the first part and a suffix on the last part of a compound word, and nowhere else without the permit flag.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AffixesAreOnlyAllowedAtTheEndsOfACompound()
    {
        Register($"{Header}COMPOUNDFLAG X\nPFX U Y 1\nPFX U 0 un .\nSFX S Y 1\nSFX S 0 s .\n", "2\nfoo/XUS\nbar/XUS\n");

        await Assert.That(ErrorsOf("unfoobar foobars unfoobars foosbar foounbar unbarfoo")).IsEquivalentTo(["foosbar", "foounbar"]);
    }

    /// <summary>An affix with <c>COMPOUNDPERMITFLAG</c> may be used inside a compound word.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PermitFlagAllowsAffixesInsideACompound()
    {
        Register($"{Header}COMPOUNDFLAG X\nCOMPOUNDPERMITFLAG P\nSFX S Y 1\nSFX S 0 s/P .\n", "2\nfoo/XS\nbar/XS\n");

        await Assert.That(ErrorsOf("foosbar foosbars barsfoosbar")).IsEmpty();
    }

    /// <summary>A suffix with <c>COMPOUNDFORBIDFLAG</c> forbids compounding of the word it is on, but the suffixed word stays correct on its own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForbidFlagOnASuffixForbidsCompounding()
    {
        Register($"{Header}COMPOUNDFLAG X\nCOMPOUNDFORBIDFLAG F\nSFX T Y 1\nSFX T 0 t/F .\n", "2\nfoo/XT\nbar/XT\n");

        await Assert.That(ErrorsOf("foot bart foobar foobart")).IsEquivalentTo(["foobart"]);
    }

    /// <summary>A word with <c>COMPOUNDFORBIDFLAG</c> cannot start or stand in the middle of a compound word, but it can end one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForbidFlagOnAWordKeepsItAtTheEnd()
    {
        Register($"{Header}COMPOUNDFLAG X\nCOMPOUNDFORBIDFLAG F\n", "2\nfoo/XF\nbar/X\n");

        await Assert.That(ErrorsOf("barfoo foobar foo")).IsEquivalentTo([FooBar]);
    }

    /// <summary>An affix with <c>ONLYINCOMPOUND</c> is a linking element: it is correct inside a compound word and wrong in a word of its own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyInCompoundAffixesAreLinkingElements()
    {
        Register($"{Header}COMPOUNDFLAG X\nCOMPOUNDPERMITFLAG P\nONLYINCOMPOUND O\nSFX S Y 1\nSFX S 0 s/PO .\n", "2\nfoo/XS\nbar/X\n");

        await Assert.That(ErrorsOf("foobar foosbar foos")).IsEquivalentTo(["foos"]);
    }

    /// <summary>A word with <c>ONLYINCOMPOUND</c> is correct as a part of a compound word and wrong alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyInCompoundWordsStandInsideCompounds()
    {
        Register($"{Header}COMPOUNDFLAG X\nONLYINCOMPOUND O\n", "2\nkuk/XO\nfoo/X\n");

        await Assert.That(ErrorsOf("kuk kukfoo fookuk")).IsEquivalentTo(["kuk"]);
    }

    /// <summary>A compound word that ends with a <c>FORCEUCASE</c> word is only correct when the word starts with a capital letter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForceUpperCaseNeedsACapitalLetter()
    {
        Register($"{Header}COMPOUNDFLAG X\nFORCEUCASE U\n", "2\nfoo/X\nstraat/XU\n");

        await Assert.That(ErrorsOf("foostraat Foostraat FOOSTRAAT straat")).IsEquivalentTo(["foostraat"]);
    }

    /// <summary><c>CHECKCOMPOUNDDUP</c> forbids the same word twice in a row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CheckCompoundDuplicatesForbidsRepeatedWords()
    {
        Register($"{Header}COMPOUNDFLAG X\nCHECKCOMPOUNDDUP\n", TwoCompoundWords);

        await Assert.That(ErrorsOf("foofoo foobar foobarfoo foobarbar")).IsEquivalentTo(["foofoo", "foobarbar"]);
    }

    /// <summary><c>CHECKCOMPOUNDREP</c> forbids a compound word that a replacement of the <c>REP</c> table turns into a word of the list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CheckCompoundReplacementsForbidsNearWords()
    {
        const string words = "3\nfoo/X\nbar/X\nfuubar\n";
        Register($"{Header}COMPOUNDFLAG X\nREP 1\nREP oo uu\n", words);
        var allowed = ErrorsOf("foobar fuubar barfoo");
        Register($"{Header}COMPOUNDFLAG X\nCHECKCOMPOUNDREP\nREP 1\nREP oo uu\n", words);
        var forbidden = ErrorsOf("foobar fuubar barfoo");

        await Assert.That(allowed).IsEmpty();
        await Assert.That(forbidden).IsEquivalentTo([FooBar]);
    }

    /// <summary><c>CHECKCOMPOUNDCASE</c> forbids a capital letter where two parts meet.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CheckCompoundCaseForbidsCapitalsAtBoundaries()
    {
        const string words = "2\nfoo/X\nBar/X\n";
        Register($"{Header}COMPOUNDFLAG X\n", words);
        var allowed = ErrorsOf(MixedCase);
        Register($"{Header}COMPOUNDFLAG X\nCHECKCOMPOUNDCASE\n", words);
        var forbidden = ErrorsOf(MixedCase);

        await Assert.That(allowed).IsEmpty();
        await Assert.That(forbidden).IsEquivalentTo([MixedCase]);
    }

    /// <summary><c>CHECKCOMPOUNDTRIPLE</c> forbids three equal letters where two parts meet, whichever part has two of them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CheckCompoundTripleForbidsThreeEqualLetters()
    {
        const string words = "4\nfoo/X\nox/X\nxo/X\noof/X\n";
        Register($"{Header}COMPOUNDFLAG X\nCOMPOUNDMIN 2\n", words);
        var allowed = ErrorsOf("fooox xooof");
        Register($"{Header}COMPOUNDFLAG X\nCOMPOUNDMIN 2\nCHECKCOMPOUNDTRIPLE\n", words);
        var forbidden = ErrorsOf("fooox xooof");

        await Assert.That(allowed).IsEmpty();
        await Assert.That(forbidden).IsEquivalentTo(["fooox", "xooof"]);
    }

    /// <summary><c>SIMPLIFIEDTRIPLE</c> allows the form that writes the letter twice instead of three times, such as <c>Schiffahrt</c>.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SimplifiedTripleAllowsTwoLetters()
    {
        const string words = "2\nSchiff/X\nfahrt/X\n";
        Register($"{Header}COMPOUNDFLAG X\nCHECKCOMPOUNDTRIPLE\n", words);
        var plain = ErrorsOf("Schifffahrt Schiffahrt");
        Register($"{Header}COMPOUNDFLAG X\nCHECKCOMPOUNDTRIPLE\nSIMPLIFIEDTRIPLE\n", words);
        var simplified = ErrorsOf("Schifffahrt Schiffahrt");

        await Assert.That(plain).IsEquivalentTo(["Schifffahrt", "Schiffahrt"]);
        await Assert.That(simplified).IsEquivalentTo(["Schifffahrt"]);
    }

    /// <summary><c>CHECKCOMPOUNDPATTERN</c> forbids a first part that ends with some text and a next part that starts with some text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CheckCompoundPatternForbidsTheTwoTexts()
    {
        Register($"{Header}COMPOUNDFLAG X\nCHECKCOMPOUNDPATTERN 1\nCHECKCOMPOUNDPATTERN o b\n", TwoCompoundWords);

        await Assert.That(ErrorsOf("foobar barfoo foofoo")).IsEquivalentTo([FooBar]);
    }

    /// <summary>A flag in a pattern limits it to parts that have the flag.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CheckCompoundPatternFlagsLimitThePattern()
    {
        Register($"{Header}COMPOUNDFLAG X\nCHECKCOMPOUNDPATTERN 1\nCHECKCOMPOUNDPATTERN o/A b/B\n", "3\nfoo/XA\nbar/XB\nboo/X\n");

        await Assert.That(ErrorsOf("foobar fooboo")).IsEquivalentTo([FooBar]);
    }

    /// <summary>A pattern with a replacement forbids the plain compound word and allows the simplified form that has the replacement where the two texts meet.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CheckCompoundPatternReplacementAllowsTheSimplifiedForm()
    {
        Register($"{Header}COMPOUNDFLAG X\nCHECKCOMPOUNDPATTERN 1\nCHECKCOMPOUNDPATTERN o b z\n", TwoCompoundWords);

        await Assert.That(ErrorsOf("foobar fozar barfoo")).IsEquivalentTo([FooBar]);
    }

    /// <summary>The pattern <c>0</c> as the end text limits a pattern to first parts that have no affix.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CheckCompoundPatternZeroLimitsThePatternToStems()
    {
        Register(
            $"{Header}COMPOUNDFLAG X\nCOMPOUNDPERMITFLAG P\nSFX S Y 1\nSFX S 0 s/P .\nCHECKCOMPOUNDPATTERN 1\nCHECKCOMPOUNDPATTERN 0/x /y\n",
            "2\nfoo/XxS\nbar/Xy\n");

        await Assert.That(ErrorsOf("foobar foosbar")).IsEquivalentTo([FooBar]);
    }

    /// <summary>A suffix on the last part of a <c>COMPOUNDRULE</c> word is allowed; the other parts and prefixes are not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundRuleAllowsASuffixOnTheLastPart()
    {
        Register($"{Header}COMPOUNDRULE 1\nCOMPOUNDRULE A*B\nPFX U Y 1\nPFX U 0 un .\nSFX S Y 1\nSFX S 0 s .\n", "2\nfoo/AS\nbar/BSU\n");

        await Assert.That(ErrorsOf("foobar foobars foofoobars foosbar barsfoo foounbar unfoobar")).IsEquivalentTo(["foosbar", "barsfoo", "foounbar", "unfoobar"]);
    }

    /// <summary>The ordinal numbers of the manual example, with letters for numerals: 1st, 2nd, 11th, 22nd and 1000122nd are correct; 11st and 22th are not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompoundRulesRecogniseOrdinalNumbers()
    {
        const string affix = "COMPOUNDMIN 1\nONLYINCOMPOUND c\nCOMPOUNDRULE 2\nCOMPOUNDRULE n*1t\nCOMPOUNDRULE n*mp\n";
        const string words = "13\nz/nm\na/n1\nb/nm\nc/nm\nd/nm\nzth/pt\nast/p\nbnd/p\ncrd/p\ndth/pt\nath/tc\nbth/tc\ncth/tc\n";
        Register($"{Header}{affix}", words);

        await Assert.That(ErrorsOf("ast bnd aath abth bbnd aabth azzzabbnd aast bbth ath")).IsEquivalentTo(["aast", "bbth", "ath"]);
    }

    /// <summary>The German compounding example of the manual, reduced to the letters A and C: the listed compound words are correct and the listed wrong ones are not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GermanCompoundingExampleOfTheManual()
    {
        Register(GermanAffix, GermanWords);
        const string accepted = "Computer Computern Arbeit Computerarbeit Arbeitscomputer Arbeitscomputern Computerarbeitscomputer Computerarbeitscomputern "
            + "Arbeitscomputerarbeit Computerarbeits-Computer Computerarbeits-Computern";
        const string rejected = "computer arbeit Arbeits arbeits ComputerArbeit ComputerArbeits Arbeitcomputer ArbeitsComputer Computerarbeitcomputer "
            + "ComputerArbeitcomputer ComputerArbeitscomputer Arbeitscomputerarbeits Computerarbeits-computer Arbeitsnehmer";

        await Assert.That(ErrorsOf(accepted)).IsEmpty();
        await Assert.That(ErrorsOf(rejected)).IsEquivalentTo(rejected.Split(' '));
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
