// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>One <c>COMPOUNDRULE</c> of an affix file: a sequence of flags, each of which can be repeated (<c>*</c>) or left out (<c>?</c>), that the parts of a compound word have to follow.</summary>
internal sealed class HunspellCompoundRule
{
    /// <summary>The character after a flag that lets it occur any number of times, including none.</summary>
    private const char RepeatMarker = '*';

    /// <summary>The character after a flag that lets it occur once or not at all.</summary>
    private const char OptionalMarker = '?';

    /// <summary>The character that opens a flag that is written with more than one character.</summary>
    private const char GroupStart = '(';

    /// <summary>The character that closes a flag that is written with more than one character.</summary>
    private const char GroupEnd = ')';

    /// <summary>The flags of the rule, in order.</summary>
    private readonly int[] _flags;

    /// <summary>For each flag, whether it can occur more than once.</summary>
    private readonly bool[] _repeats;

    /// <summary>For each flag, whether it can be left out.</summary>
    private readonly bool[] _optionals;

    /// <summary>Whether every flag from an index on can be left out; the length of the rule is the last index.</summary>
    private readonly bool[] _canEnd;

    /// <summary>Initializes a new instance of the <see cref="HunspellCompoundRule"/> class.</summary>
    /// <param name="flags">The flags.</param>
    /// <param name="repeats">Whether each flag can be repeated.</param>
    /// <param name="optionals">Whether each flag can be left out.</param>
    private HunspellCompoundRule(int[] flags, bool[] repeats, bool[] optionals)
    {
        _flags = flags;
        _repeats = repeats;
        _optionals = optionals;
        _canEnd = new bool[flags.Length + 1];
        _canEnd[flags.Length] = true;
        for (var index = flags.Length - 1; index >= 0; index--)
        {
            _canEnd[index] = optionals[index] && _canEnd[index + 1];
        }
    }

    /// <summary>Gets the number of flags of the rule.</summary>
    internal int Length => _flags.Length;

    /// <summary>Reads a rule.</summary>
    /// <param name="pattern">The pattern: flags, each followed by nothing, <c>*</c> or <c>?</c>. A flag of more than one character is written in parentheses.</param>
    /// <param name="data">The affix data, which reads the flags in the format of the file.</param>
    /// <returns>The rule, or null when the pattern has no flag.</returns>
    internal static HunspellCompoundRule? Parse(string pattern, HunspellAffixData data)
    {
        List<int> flags = [with(pattern.Length)];
        List<bool> repeats = [with(pattern.Length)];
        List<bool> optionals = [with(pattern.Length)];
        var index = 0;
        while (index < pattern.Length)
        {
            var character = pattern[index];
            if (character is RepeatMarker or OptionalMarker)
            {
                MarkLast(character, repeats, optionals);
                index++;
                continue;
            }

            var text = ReadFlagText(pattern, ref index);
            var parsed = data.ParseFlags(text);
            if (parsed.Length > 0)
            {
                flags.Add(parsed[0]);
                repeats.Add(false);
                optionals.Add(false);
            }
        }

        return flags.Count == 0 ? null : new([.. flags], [.. repeats], [.. optionals]);
    }

    /// <summary>Gets the flag at an index of the rule.</summary>
    /// <param name="item">The index.</param>
    /// <returns>The flag.</returns>
    internal int FlagAt(int item) => _flags[item];

    /// <summary>Checks whether the flag at an index can occur more than once.</summary>
    /// <param name="item">The index.</param>
    /// <returns>Whether the flag is followed by <c>*</c>.</returns>
    internal bool Repeats(int item) => _repeats[item];

    /// <summary>Checks whether the flag at an index can be left out.</summary>
    /// <param name="item">The index.</param>
    /// <returns>Whether the flag is followed by <c>*</c> or <c>?</c>.</returns>
    internal bool IsOptional(int item) => _optionals[item];

    /// <summary>Checks whether the rule can end before the flag at an index, because that flag and every one after it can be left out.</summary>
    /// <param name="item">The index; the length of the rule means the end.</param>
    /// <returns>Whether a word can end here.</returns>
    internal bool CanEndAt(int item) => _canEnd[item];

    /// <summary>Applies a quantifier to the last flag.</summary>
    /// <param name="marker">The quantifier.</param>
    /// <param name="repeats">The flags that can be repeated.</param>
    /// <param name="optionals">The flags that can be left out.</param>
    private static void MarkLast(char marker, List<bool> repeats, List<bool> optionals)
    {
        if (repeats.Count == 0)
        {
            return;
        }

        var last = repeats.Count - 1;
        optionals[last] = true;
        repeats[last] = marker == RepeatMarker;
    }

    /// <summary>Reads the text of one flag: a character, or the characters inside parentheses.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="index">The position, which moves behind the flag.</param>
    /// <returns>The text of the flag.</returns>
    private static string ReadFlagText(string pattern, ref int index)
    {
        if (pattern[index] != GroupStart)
        {
            index++;
            return pattern[index - 1].ToString();
        }

        var end = pattern.IndexOf(GroupEnd, index + 1);
        if (end < 0)
        {
            end = pattern.Length;
        }

        var text = pattern.Substring(index + 1, end - index - 1);
        index = Math.Min(end + 1, pattern.Length);
        return text;
    }
}
