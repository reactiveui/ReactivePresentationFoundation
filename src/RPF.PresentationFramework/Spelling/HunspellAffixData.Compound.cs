// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Spelling;

/// <content>The compounding switches, the <c>CHECKCOMPOUNDPATTERN</c> table, <c>COMPLEXPREFIXES</c> and the n-gram suggestion settings.</content>
internal sealed partial class HunspellAffixData
{
    /// <summary>The number of compound word suggestions when the affix file does not say (<c>MAXCPDSUGS</c>).</summary>
    internal const int DefaultMaxCompoundSuggestions = 3;

    /// <summary>The number of n-gram suggestions when the affix file does not say.</summary>
    internal const int DefaultMaxNgramSuggestions = 4;

    /// <summary>The similarity factor of n-gram suggestions when the affix file does not say.</summary>
    internal const int DefaultMaxDiff = 5;

    /// <summary>The largest similarity factor.</summary>
    internal const int LargestMaxDiff = 10;

    /// <summary>The number of fields of a compound pattern line that has no replacement.</summary>
    private const int PatternFields = 3;

    /// <summary>The number of fields of a compound pattern line that has a replacement.</summary>
    private const int PatternFieldsWithReplacement = 4;

    /// <summary>The index of the field of a compound pattern line that holds the text the second part starts with.</summary>
    private const int PatternBeginField = 2;

    /// <summary>The index of the field of a <c>COMPOUNDSYLLABLE</c> line that holds the vowels.</summary>
    private const int SyllableVowelsField = 2;

    /// <summary>The marker of a first-part pattern that only applies to stems.</summary>
    private const string StemOnlyPattern = "0";

    /// <summary>The keyword of the option that limits the words of a compound word.</summary>
    private const string CompoundWordMaxKeyword = "COMPOUNDWORDMAX";

    /// <summary>The keyword of the option that limits the number of n-gram suggestions.</summary>
    private const string MaxNgramKeyword = "MAXNGRAMSUGS";

    /// <summary>The keyword of the option that sets the similarity factor of n-gram suggestions.</summary>
    private const string MaxDiffKeyword = "MAXDIFF";

    /// <summary>The keyword of the option that limits the compound word suggestions.</summary>
    private const string MaxCompoundKeyword = "MAXCPDSUGS";

    /// <summary>The language code of Hungarian, whose compounding rules count syllables in their own way.</summary>
    private const string HungarianLanguage = "hu";

    /// <summary>The character that separates the text of a compound pattern from its flag.</summary>
    private const char PatternFlagSeparator = '/';

    /// <summary>The switches that need no value, by the keyword.</summary>
    private static readonly string[] SwitchNames =
    [
        "COMPLEXPREFIXES",
        "CHECKCOMPOUNDDUP",
        "CHECKCOMPOUNDREP",
        "CHECKCOMPOUNDCASE",
        "CHECKCOMPOUNDTRIPLE",
        "SIMPLIFIEDTRIPLE",
        "ONLYMAXDIFF",
        "FULLSTRIP",
        "COMPOUNDMORESUFFIXES",
    ];

    /// <summary>The switches that are set, by the position of the keyword in <see cref="SwitchNames"/>.</summary>
    private readonly bool[] _switches = new bool[SwitchNames.Length];

    /// <summary>The switches, in the order of <see cref="SwitchNames"/>.</summary>
    private enum SwitchKind
    {
        /// <summary>Twofold prefixes.</summary>
        ComplexPrefixes,

        /// <summary>No word twice in a row in a compound word.</summary>
        CheckCompoundDuplicates,

        /// <summary>No compound word that a replacement turns into a word.</summary>
        CheckCompoundReplacements,

        /// <summary>No capital letter where parts meet.</summary>
        CheckCompoundCase,

        /// <summary>No three equal letters where parts meet.</summary>
        CheckCompoundTriple,

        /// <summary>Two letters instead of three are allowed.</summary>
        SimplifiedTriple,

        /// <summary>Drop n-gram suggestions that are not similar enough.</summary>
        OnlyMaxDiff,

        /// <summary>An affix may strip the whole word.</summary>
        FullStrip,

        /// <summary>A part of a compound word may have two suffixes.</summary>
        CompoundMoreSuffixes,
    }

    /// <summary>Gets the table of the <c>CHECKCOMPOUNDPATTERN</c> lines.</summary>
    internal List<HunspellCompoundPattern> CompoundPatterns { get; } = [];

    /// <summary>Gets the most words a compound word may have, or 0 when there is no limit.</summary>
    internal int CompoundWordMax { get; private set; }

    /// <summary>Gets the most n-gram suggestions; 0 turns them off.</summary>
    internal int MaxNgramSuggestions { get; private set; } = DefaultMaxNgramSuggestions;

    /// <summary>Gets the similarity factor of the n-gram suggestions, from 0 to 10.</summary>
    internal int MaxDiff { get; private set; } = DefaultMaxDiff;

    /// <summary>Gets the most compound word suggestions (<c>MAXCPDSUGS</c>); the limit is checked before each kind of edit, so one kind may pass it, and 0 turns them off.</summary>
    internal int MaxCompoundSuggestions { get; private set; } = DefaultMaxCompoundSuggestions;

    /// <summary>Gets a value indicating whether the language of the file is Hungarian (<c>LANG hu</c>), whose compound words count the syllables of every part.</summary>
    internal bool HungarianCompounding { get; private set; }

    /// <summary>Gets a value indicating whether <c>SYLLABLENUM</c> is set, which makes some Hungarian suffixes count extra syllables.</summary>
    internal bool SyllableNumbering { get; private set; }

    /// <summary>Gets a value indicating whether prefixes may be stacked twice and suffixes once, instead of the other way round.</summary>
    internal bool ComplexPrefixes => _switches[(int)SwitchKind.ComplexPrefixes];

    /// <summary>Gets a value indicating whether a compound word must not have the same word twice in a row.</summary>
    internal bool CheckCompoundDuplicates => _switches[(int)SwitchKind.CheckCompoundDuplicates];

    /// <summary>Gets a value indicating whether a compound word is wrong when a replacement of the table makes it a word.</summary>
    internal bool CheckCompoundReplacements => _switches[(int)SwitchKind.CheckCompoundReplacements];

    /// <summary>Gets a value indicating whether a compound word must not have a capital letter where two parts meet.</summary>
    internal bool CheckCompoundCase => _switches[(int)SwitchKind.CheckCompoundCase];

    /// <summary>Gets a value indicating whether a compound word must not have three equal letters where two parts meet.</summary>
    internal bool CheckCompoundTriple => _switches[(int)SwitchKind.CheckCompoundTriple];

    /// <summary>Gets a value indicating whether the form with two letters instead of three is a correct compound word.</summary>
    internal bool SimplifiedTriple => _switches[(int)SwitchKind.SimplifiedTriple];

    /// <summary>Gets a value indicating whether n-gram suggestions that are not similar enough are dropped.</summary>
    internal bool OnlyMaxDiff => _switches[(int)SwitchKind.OnlyMaxDiff];

    /// <summary>Gets a value indicating whether an affix may strip the whole word it is added to, so that the stem is the text it strips (<c>FULLSTRIP</c>).</summary>
    internal bool FullStrip => _switches[(int)SwitchKind.FullStrip];

    /// <summary>Gets a value indicating whether a part of a compound word may have two suffixes (<c>COMPOUNDMORESUFFIXES</c>).</summary>
    internal bool CompoundMoreSuffixes => _switches[(int)SwitchKind.CompoundMoreSuffixes];

    /// <summary>Gets the most syllables a compound word may have when it has more words than <c>COMPOUNDWORDMAX</c> allows, or 0 when the file gives no limit (<c>COMPOUNDSYLLABLE</c>).</summary>
    internal int CompoundMaxSyllables { get; private set; }

    /// <summary>Gets the characters that count as one syllable each in a compound word (<c>COMPOUNDSYLLABLE</c>).</summary>
    internal string CompoundVowels { get; private set; } = string.Empty;

    /// <summary>Gets a value indicating whether the file names a flag that lets words be a part of a compound word, apart from <c>COMPOUNDRULE</c>.</summary>
    internal bool HasCompoundFlags =>
        CompoundFlag != NoFlag || CompoundBeginFlag != NoFlag || CompoundMiddleFlag != NoFlag || CompoundEndFlag != NoFlag;

    /// <summary>Sets a switch that has no value.</summary>
    /// <param name="keyword">The option.</param>
    /// <returns>Whether the option is such a switch.</returns>
    internal bool SetSwitch(string keyword)
    {
        var index = Array.IndexOf(SwitchNames, keyword);
        if (index < 0)
        {
            return false;
        }

        _switches[index] = true;
        return true;
    }

    /// <summary>Stores an option that is a number.</summary>
    /// <param name="keyword">The option.</param>
    /// <param name="value">The number as it is written.</param>
    /// <returns>Whether the option is such a number option.</returns>
    internal bool SetNumber(string keyword, string value)
    {
        if (keyword is not (CompoundWordMaxKeyword or MaxNgramKeyword or MaxDiffKeyword or MaxCompoundKeyword))
        {
            return false;
        }

        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            return true;
        }

        if (keyword == CompoundWordMaxKeyword)
        {
            CompoundWordMax = number;
        }
        else if (keyword == MaxNgramKeyword)
        {
            MaxNgramSuggestions = number;
        }
        else if (keyword == MaxCompoundKeyword)
        {
            MaxCompoundSuggestions = number;
        }
        else
        {
            MaxDiff = Math.Min(number, LargestMaxDiff);
        }

        return true;
    }

    /// <summary>Notes the language code of the <c>LANG</c> line, for the Hungarian compounding rules.</summary>
    /// <param name="code">The language code, such as <c>hu_HU</c>.</param>
    internal void SetLanguageCode(string code) =>
        HungarianCompounding = code.StartsWith(HungarianLanguage, StringComparison.Ordinal) && (code.Length == HungarianLanguage.Length || code[HungarianLanguage.Length] is '_' or '-');

    /// <summary>Notes a <c>SYLLABLENUM</c> line; the flags it lists do not matter, it switches the Hungarian syllable rules of suffixes on.</summary>
    internal void SetSyllableNumbering() => SyllableNumbering = true;

    /// <summary>Stores the limit and the vowels of a <c>COMPOUNDSYLLABLE</c> line.</summary>
    /// <param name="fields">The fields of the line, with the keyword first: the number of syllables and the vowels.</param>
    internal void SetCompoundSyllable(string[] fields)
    {
        if (fields.Length <= SyllableVowelsField || !int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out var syllables))
        {
            return;
        }

        CompoundMaxSyllables = syllables;
        CompoundVowels = fields[SyllableVowelsField];
    }

    /// <summary>Checks whether a number of syllables is within the limit of <c>COMPOUNDSYLLABLE</c>.</summary>
    /// <param name="syllables">The syllables of the compound word that count.</param>
    /// <returns>Whether the file gives a limit and the syllables stay within it.</returns>
    internal bool IsWithinSyllableLimit(int syllables) => CompoundMaxSyllables > 0 && syllables <= CompoundMaxSyllables;

    /// <summary>Counts the vowels of <c>COMPOUNDSYLLABLE</c> in a text; each vowel is a syllable.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The number of vowels.</returns>
    internal int CountVowels(ReadOnlySpan<char> text)
    {
        var count = 0;
        for (var index = 0; index < text.Length; index++)
        {
            if (CompoundVowels.Contains(text[index], StringComparison.Ordinal))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Adds a <c>CHECKCOMPOUNDPATTERN</c> line; the line that only gives the number of patterns is skipped.</summary>
    /// <param name="fields">The fields of the line, with the keyword first.</param>
    internal void AddCompoundPattern(string[] fields)
    {
        if (fields.Length < PatternFields)
        {
            return;
        }

        SplitPatternFlag(fields[1], out var endText, out var endFlag);
        SplitPatternFlag(fields[PatternBeginField], out var beginText, out var beginFlag);
        var onlyStems = endText == StemOnlyPattern;
        var replacement = fields.Length >= PatternFieldsWithReplacement ? fields[PatternFieldsWithReplacement - 1] : string.Empty;
        CompoundPatterns.Add(new(onlyStems ? string.Empty : endText, endFlag, onlyStems, beginText == StemOnlyPattern ? string.Empty : beginText, beginFlag, replacement));
    }

    /// <summary>Splits the text of a compound pattern from the flag after a slash.</summary>
    /// <param name="field">The field.</param>
    /// <param name="text">The text.</param>
    /// <param name="flag">The flag, or <see cref="NoFlag"/>.</param>
    private void SplitPatternFlag(string field, out string text, out int flag)
    {
        var slash = field.IndexOf(PatternFlagSeparator, StringComparison.Ordinal);
        text = slash < 0 ? field : field[..slash];
        var flags = slash < 0 ? [] : ParseFlags(field[(slash + 1)..]);
        flag = flags.Length > 0 ? flags[0] : NoFlag;
    }
}
