// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace RPF.Presentation.Spelling;

/// <summary>The settings and the prefix and suffix rules of a Hunspell affix file.</summary>
internal sealed class HunspellAffixData
{
    /// <summary>The value of a flag option that is not set.</summary>
    internal const int NoFlag = -1;

    /// <summary>The minimum length of the parts of a compound word when the affix file does not say.</summary>
    internal const int DefaultCompoundMin = 3;

    /// <summary>The number of bits one character takes in a flag of two characters.</summary>
    private const int LongFlagShift = 16;

    /// <summary>The number of characters of a flag in the long flag format.</summary>
    private const int LongFlagWidth = 2;

    /// <summary>The precedence of an end-of-word conversion over a start-only conversion.</summary>
    private const int EndContextRank = 2;

    /// <summary>The rules whose text is added at the start of a stem, by the text they add.</summary>
    private readonly Dictionary<string, List<AffixRule>> _prefixes = [with(StringComparer.Ordinal)];

    /// <summary>The rules whose text is added at the end of a stem, by the text they add.</summary>
    private readonly Dictionary<string, List<AffixRule>> _suffixes = [with(StringComparer.Ordinal)];

    /// <summary>The flags that the options that mark words name, by <see cref="FlagOption"/>.</summary>
    private readonly int[] _optionFlags = CreateOptionFlags();

    /// <summary>The way the flags of the word list are written.</summary>
    private FlagFormat _format;

    /// <summary>The distinct input patterns, in search order.</summary>
    private string[] _inputPatterns = [];

    /// <summary>The distinct output patterns, in search order.</summary>
    private string[] _outputPatterns = [];

    /// <summary>Initializes a new instance of the <see cref="HunspellAffixData"/> class.</summary>
    internal HunspellAffixData()
    {
        Replacements = [];
        Encoding = Encoding.Latin1;
        Culture = CultureInfo.InvariantCulture;
    }

    /// <summary>The ways the flags of a word list are written.</summary>
    internal enum FlagFormat
    {
        /// <summary>One character is one flag.</summary>
        Character,

        /// <summary>Two characters are one flag.</summary>
        Long,

        /// <summary>A flag is a decimal number and flags are separated by commas.</summary>
        Number,
    }

    /// <summary>The options that name the flag of a kind of word.</summary>
    private enum FlagOption
    {
        /// <summary>Words that are wrong even when they were derived from correct ones.</summary>
        Forbidden,

        /// <summary>Words that are only correct in their exact capitalisation.</summary>
        KeepCase,

        /// <summary>Words that are never suggested.</summary>
        NoSuggest,

        /// <summary>Stems that are only correct with an affix.</summary>
        NeedAffix,

        /// <summary>Words that only occur inside a compound word.</summary>
        OnlyInCompound,

        /// <summary>Words that can be a part of a compound word.</summary>
        Compound,
    }

    /// <summary>Gets the encoding of the word list.</summary>
    internal Encoding Encoding { get; init; }

    /// <summary>Gets or sets the culture whose casing rules apply to the words.</summary>
    internal CultureInfo Culture { get; set; }

    /// <summary>Gets or sets the characters in the order in which suggestions try them.</summary>
    internal string TryCharacters { get; set; } = string.Empty;

    /// <summary>Gets or sets the keyboard rows, separated by <c>|</c>.</summary>
    internal string KeyboardRows { get; set; } = string.Empty;

    /// <summary>Gets or sets the characters that are part of words in addition to the letters.</summary>
    internal string WordCharacters { get; set; } = string.Empty;

    /// <summary>Gets the replacement patterns of the suggestions.</summary>
    internal List<(string Pattern, string Replacement)> Replacements { get; }

    /// <summary>Gets the input conversions in file order.</summary>
    internal List<(string Pattern, string Replacement, bool AtStart, bool AtEnd)> InputConversions { get; } = [];

    /// <summary>Gets the suggestion output conversions in file order.</summary>
    internal List<(string Pattern, string Replacement, bool AtStart, bool AtEnd)> OutputConversions { get; } = [];

    /// <summary>Gets the flag of words that are wrong, even when they were derived from correct ones.</summary>
    internal int ForbiddenFlag => _optionFlags[(int)FlagOption.Forbidden];

    /// <summary>Gets the flag of words that are only correct in their exact capitalisation.</summary>
    internal int KeepCaseFlag => _optionFlags[(int)FlagOption.KeepCase];

    /// <summary>Gets the flag of words that are never suggested.</summary>
    internal int NoSuggestFlag => _optionFlags[(int)FlagOption.NoSuggest];

    /// <summary>Gets the flag of stems that are only correct with an affix.</summary>
    internal int NeedAffixFlag => _optionFlags[(int)FlagOption.NeedAffix];

    /// <summary>Gets the flag of words that only occur inside a compound word.</summary>
    internal int OnlyInCompoundFlag => _optionFlags[(int)FlagOption.OnlyInCompound];

    /// <summary>Gets the flag of words that can be a part of a compound word.</summary>
    internal int CompoundFlag => _optionFlags[(int)FlagOption.Compound];

    /// <summary>Gets the minimum length of a part of a compound word.</summary>
    internal int CompoundMin { get; private set; } = DefaultCompoundMin;

    /// <summary>Gets the longest text a prefix rule adds.</summary>
    internal int MaxPrefixLength { get; private set; }

    /// <summary>Gets the longest text a suffix rule adds.</summary>
    internal int MaxSuffixLength { get; private set; }

    /// <summary>Converts input once using the dictionary's pattern search.</summary>
    /// <param name="word">The original input.</param>
    /// <returns>The converted input.</returns>
    internal string ConvertInput(string word) => ConvertText(word, InputConversions, _inputPatterns);

    /// <summary>Converts a suggestion after it has been selected and capitalized.</summary>
    /// <param name="word">The suggestion.</param>
    /// <returns>The converted suggestion.</returns>
    internal string ConvertOutput(string word) => ConvertText(word, OutputConversions, _outputPatterns);

    /// <summary>Prepares the pattern indexes once the affix file has been read.</summary>
    internal void PrepareConversions()
    {
        _inputPatterns = IndexPatterns(InputConversions);
        _outputPatterns = IndexPatterns(OutputConversions);
    }

    /// <summary>Reads the flags of a word of the word list.</summary>
    /// <param name="text">The flags as they are written.</param>
    /// <returns>The flags.</returns>
    internal int[] ParseFlags(string text)
    {
        if (text.Length == 0)
        {
            return [];
        }

        if (_format == FlagFormat.Number)
        {
            return ParseNumberFlags(text);
        }

        var width = _format == FlagFormat.Long ? LongFlagWidth : 1;
        var flags = new int[text.Length / width];
        for (var index = 0; index < flags.Length; index++)
        {
            flags[index] = width == 1 ? text[index] : (text[index * width] << LongFlagShift) | text[(index * width) + 1];
        }

        return flags;
    }

    /// <summary>Gets the rules that add one text at the start of a stem.</summary>
    /// <param name="added">The added text.</param>
    /// <returns>The rules, or an empty list.</returns>
    internal IReadOnlyList<AffixRule> PrefixesAdding(string added) => _prefixes.TryGetValue(added, out var rules) ? rules : [];

    /// <summary>Gets the rules that add one text at the end of a stem.</summary>
    /// <param name="added">The added text.</param>
    /// <returns>The rules, or an empty list.</returns>
    internal IReadOnlyList<AffixRule> SuffixesAdding(string added) => _suffixes.TryGetValue(added, out var rules) ? rules : [];

    /// <summary>Changes the way flags are written.</summary>
    /// <param name="format">The format.</param>
    internal void SetFlagFormat(FlagFormat format) => _format = format;

    /// <summary>Stores the flag of an option that marks words.</summary>
    /// <param name="option">The name of the option.</param>
    /// <param name="value">The flag as it is written.</param>
    /// <returns>Whether the option is a known flag option.</returns>
    internal bool SetFlagOption(string option, string value)
    {
        FlagOption? kind = option switch
        {
            "FORBIDDENWORD" => FlagOption.Forbidden,
            "KEEPCASE" => FlagOption.KeepCase,
            "NOSUGGEST" => FlagOption.NoSuggest,
            "NEEDAFFIX" or "PSEUDOROOT" => FlagOption.NeedAffix,
            "ONLYINCOMPOUND" => FlagOption.OnlyInCompound,
            "COMPOUNDFLAG" => FlagOption.Compound,
            _ => null,
        };
        if (kind is not { } known)
        {
            return false;
        }

        var flags = ParseFlags(value);
        _optionFlags[(int)known] = flags.Length > 0 ? flags[0] : NoFlag;
        return true;
    }

    /// <summary>Stores the minimum length of a part of a compound word.</summary>
    /// <param name="value">The length as it is written.</param>
    internal void SetCompoundMin(string value)
    {
        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var length) || length <= 0)
        {
            return;
        }

        CompoundMin = length;
    }

    /// <summary>Adds a rule.</summary>
    /// <param name="rule">The rule.</param>
    internal void AddRule(AffixRule rule)
    {
        var index = rule.IsPrefix ? _prefixes : _suffixes;
        ref var rules = ref CollectionsMarshal.GetValueRefOrAddDefault(index, rule.Add, out _);
        rules ??= [];
        rules.Add(rule);
        if (rule.IsPrefix)
        {
            MaxPrefixLength = Math.Max(MaxPrefixLength, rule.Add.Length);
            return;
        }

        MaxSuffixLength = Math.Max(MaxSuffixLength, rule.Add.Length);
    }

    /// <summary>Converts text once using the indexed rules at each position.</summary>
    /// <param name="word">The original text.</param>
    /// <param name="rules">The conversion rules.</param>
    /// <param name="patterns">The sorted distinct patterns.</param>
    /// <returns>The converted text.</returns>
    private static string ConvertText(string word, List<(string Pattern, string Replacement, bool AtStart, bool AtEnd)> rules, string[] patterns)
    {
        if (rules.Count == 0 || word.Length == 0)
        {
            return word;
        }

        var result = new StringBuilder(word.Length);
        for (var index = 0; index < word.Length;)
        {
            var replacement = FindConversion(word, index, rules, patterns, out var length);
            if (replacement is null)
            {
                _ = result.Append(word[index]);
                index++;
                continue;
            }

            _ = result.Append(replacement);
            index += length;
        }

        return result.ToString();
    }

    /// <summary>Finds the applicable variant of the selected pattern.</summary>
    /// <param name="word">The original text.</param>
    /// <param name="index">The current character index.</param>
    /// <param name="rules">The conversion rules.</param>
    /// <param name="patterns">The sorted distinct patterns.</param>
    /// <param name="length">The length of the selected pattern.</param>
    /// <returns>The selected replacement, or null when no variant applies.</returns>
    private static string? FindConversion(string word, int index, List<(string Pattern, string Replacement, bool AtStart, bool AtEnd)> rules, string[] patterns, out int length)
    {
        var pattern = FindPattern(word.AsSpan(index), patterns);
        length = pattern?.Length ?? 0;
        if (pattern is null)
        {
            return null;
        }

        var specificity = -1;
        string? replacement = null;
        foreach (var rule in rules)
        {
            if (!string.Equals(rule.Pattern, pattern, StringComparison.Ordinal))
            {
                continue;
            }

            var rank = (rule.AtStart ? 1 : 0) + (rule.AtEnd ? EndContextRank : 0);
            if (rank >= specificity && AppliesAtBoundary(rule.AtStart, rule.AtEnd, index, index + length, word.Length))
            {
                specificity = rank;
                replacement = rule.Replacement;
            }
        }

        return replacement;
    }

    /// <summary>Builds an ordinal-sorted set of conversion patterns.</summary>
    /// <param name="rules">The conversion rules.</param>
    /// <returns>The sorted patterns without duplicates.</returns>
    private static string[] IndexPatterns(List<(string Pattern, string Replacement, bool AtStart, bool AtEnd)> rules)
    {
        var unique = new HashSet<string>(StringComparer.Ordinal);
        foreach (var rule in rules)
        {
            _ = unique.Add(rule.Pattern);
        }

        var patterns = new string[unique.Count];
        unique.CopyTo(patterns);
        Array.Sort(patterns, StringComparer.Ordinal);
        return patterns;
    }

    /// <summary>Searches like Hunspell's ordered prefix lookup, retaining the last matching midpoint.</summary>
    /// <param name="word">The remaining text.</param>
    /// <param name="patterns">The sorted distinct patterns.</param>
    /// <returns>The selected pattern, or null if none was found.</returns>
    private static string? FindPattern(ReadOnlySpan<char> word, string[] patterns)
    {
        var low = 0;
        var high = patterns.Length - 1;
        string? found = null;
        while (low <= high)
        {
            var middle = (low + high) >>> 1;
            var pattern = patterns[middle];
            var comparison = word.StartsWith(pattern, StringComparison.Ordinal) ? 0 : word.CompareTo(pattern, StringComparison.Ordinal);
            if (comparison < 0)
            {
                high = middle - 1;
            }
            else
            {
                if (comparison == 0)
                {
                    found = pattern;
                }

                low = middle + 1;
            }
        }

        return found;
    }

    /// <summary>Checks the word-boundary requirements of a conversion variant.</summary>
    /// <param name="atStart">Whether the pattern requires the start.</param>
    /// <param name="atEnd">Whether the pattern requires the end.</param>
    /// <param name="start">The pattern start.</param>
    /// <param name="end">The pattern end.</param>
    /// <param name="wordLength">The length of the word.</param>
    /// <returns>Whether the requirements are satisfied.</returns>
    private static bool AppliesAtBoundary(bool atStart, bool atEnd, int start, int end, int wordLength) =>
        (!atStart || start == 0) && (!atEnd || end == wordLength);

    /// <summary>Creates the flags of the options, none of which is set.</summary>
    /// <returns>The flags.</returns>
    private static int[] CreateOptionFlags()
    {
        var flags = new int[Enum.GetValues<FlagOption>().Length];
        Array.Fill(flags, NoFlag);
        return flags;
    }

    /// <summary>Reads flags that are decimal numbers separated by commas.</summary>
    /// <param name="text">The flags as they are written.</param>
    /// <returns>The flags.</returns>
    private static int[] ParseNumberFlags(string text)
    {
        var flags = new List<int>();
        foreach (var part in text.Split(','))
        {
            if (int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var flag))
            {
                flags.Add(flag);
            }
        }

        return [.. flags];
    }
}
