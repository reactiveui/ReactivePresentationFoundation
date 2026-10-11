// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;

namespace RPF.Presentation.Spelling;

/// <summary>
/// The <c>PHONE</c> table of an affix file, which turns a word into a code of its sound as Aspell's phonetic algorithm (that Hunspell uses) does: words that sound alike get the same code.
/// A rule is letters followed by optional parts: <c>(abc)</c> any of the letters, <c>-</c> that the letters before it are looked at but the last of them is not used up,
/// <c>&lt;</c> that the replacement is matched again, a digit for the priority, <c>^</c> at the start of the word or after a non-letter,
/// <c>$</c> at the end of the word. The replacement is the code; <c>_</c> means no code.
/// </summary>
internal sealed class HunspellPhoneTable
{
    /// <summary>The characters that end the letters of a rule.</summary>
    private const string RuleMarks = "(-<^$";

    /// <summary>The priority of a rule that names none.</summary>
    private const int DefaultPriority = 5;

    /// <summary>The marker of a replacement that gives no code.</summary>
    private const string EmptyReplacement = "_";

    /// <summary>The value that stands for the end of the word.</summary>
    private const char End = '\0';

    /// <summary>The first character that is not ASCII.</summary>
    private const char AsciiLimit = (char)128;

    /// <summary>The value the last matching character starts with, which no rule has.</summary>
    private const int NoMark = -333;

    /// <summary>The rules, grouped by their first letter and in the order of the file inside a group.</summary>
    private readonly string[] _rules;

    /// <summary>The replacement of each rule.</summary>
    private readonly string[] _replacements;

    /// <summary>The index of the first rule of each first letter.</summary>
    private readonly Dictionary<char, int> _first = [];

    /// <summary>Initializes a new instance of the <see cref="HunspellPhoneTable"/> class.</summary>
    /// <param name="rules">The rules and replacements in the order of the file.</param>
    internal HunspellPhoneTable(IReadOnlyList<(string Rule, string Replacement)> rules)
    {
        var grouped = new List<(string Rule, string Replacement)>(rules.Count);
        var seen = new List<char>();
        foreach (var (rule, _) in rules)
        {
            if (rule.Length > 0 && !seen.Contains(char.ToUpperInvariant(rule[0])))
            {
                seen.Add(char.ToUpperInvariant(rule[0]));
            }
        }

        foreach (var letter in seen)
        {
            _first[letter] = grouped.Count;
            foreach (var (rule, replacement) in rules)
            {
                if (rule.Length > 0 && char.ToUpperInvariant(rule[0]) == letter)
                {
                    grouped.Add((rule.ToUpperInvariant(), replacement == EmptyReplacement ? string.Empty : replacement.ToUpperInvariant()));
                }
            }
        }

        _rules = new string[grouped.Count];
        _replacements = new string[grouped.Count];
        for (var index = 0; index < grouped.Count; index++)
        {
            _rules[index] = grouped[index].Rule;
            _replacements[index] = grouped[index].Replacement;
        }
    }

    /// <summary>Gets the number of rules.</summary>
    internal int Count => _rules.Length;

    /// <summary>Calculates the code of the sound of a word.</summary>
    /// <param name="input">The word.</param>
    /// <param name="culture">The culture whose casing rules make the word upper case.</param>
    /// <returns>The code; a word whose letters no rule matches has an empty code.</returns>
    internal string Encode(string input, CultureInfo culture)
    {
        var word = new char[input.Length + 1];
        input.ToUpper(culture).CopyTo(0, word, 0, input.Length);
        var target = new StringBuilder(input.Length);
        var state = new EncodeState { Limit = input.Length };
        while (word[state.Position] != End)
        {
            Step(word, target, ref state);
        }

        return target.ToString();
    }

    /// <summary>Gets the character of a word at a position.</summary>
    /// <param name="word">The word, which ends with a <see cref="End"/> character.</param>
    /// <param name="index">The position.</param>
    /// <returns>The character, or the end of the word for a position outside it.</returns>
    private static char At(char[] word, int index) => index >= 0 && index < word.Length ? word[index] : End;

    /// <summary>Checks whether a character counts as a letter of a word: an ASCII letter, or any character outside ASCII, as in Aspell.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Whether it is a letter.</returns>
    private static bool IsAlpha(char character) => character >= AsciiLimit || char.IsAsciiLetter(character);

    /// <summary>Gets the character of a rule at a position.</summary>
    /// <param name="rule">The rule.</param>
    /// <param name="index">The position.</param>
    /// <returns>The character, or the end for a position behind the rule.</returns>
    private static char RuleAt(string rule, int index) => index < rule.Length ? rule[index] : End;

    /// <summary>Checks whether a character is a plain letter of a rule: not a digit and not a mark.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Whether it is a letter to be matched.</returns>
    private static bool IsRuleLetter(char character) => character != End && !char.IsAsciiDigit(character) && RuleMarks.IndexOf(character, StringComparison.Ordinal) < 0;

    /// <summary>Matches the letters of a rule from the second one on.</summary>
    /// <param name="word">The word.</param>
    /// <param name="at">The position in the word.</param>
    /// <param name="rule">The rule.</param>
    /// <param name="matched">The number of letters matched so far, with the first.</param>
    /// <param name="index">The position in the rule behind the matched letters.</param>
    private static void MatchLetters(char[] word, int at, string rule, out int matched, out int index)
    {
        matched = 1;
        index = 1;
        while (IsRuleLetter(RuleAt(rule, index)) && At(word, at + matched) == rule[index])
        {
            matched++;
            index++;
        }

        if (RuleAt(rule, index) == '(' && TryMatchGroup(word, at + matched, rule, ref index))
        {
            matched++;
        }
    }

    /// <summary>Matches a letter of the word with the letters in the parentheses of a rule.</summary>
    /// <param name="word">The word.</param>
    /// <param name="position">The position of the letter in the word.</param>
    /// <param name="rule">The rule.</param>
    /// <param name="index">The position of the opening parenthesis in the rule; it moves behind the closing one when the letter matches.</param>
    /// <returns>Whether the letter is a letter that is one of those in the parentheses.</returns>
    private static bool TryMatchGroup(char[] word, int position, string rule, ref int index)
    {
        var next = At(word, position);
        if (!IsAlpha(next) || rule.IndexOf(next, index + 1) < 0)
        {
            return false;
        }

        var close = rule.IndexOf(')', index);
        index = close < 0 ? rule.Length : close + 1;
        return true;
    }

    /// <summary>Reads the optional <c>&lt;</c> mark and the optional priority digit of a rule.</summary>
    /// <param name="rule">The rule.</param>
    /// <param name="index">The position in the rule, which moves behind what was read.</param>
    /// <param name="priority">The priority, which a digit changes.</param>
    private static void ReadTail(string rule, ref int index, ref int priority)
    {
        if (RuleAt(rule, index) == '<')
        {
            index++;
        }

        if (char.IsAsciiDigit(RuleAt(rule, index)))
        {
            priority = RuleAt(rule, index) - '0';
            index++;
        }
    }

    /// <summary>Checks the end of a rule, which says where in the word it applies.</summary>
    /// <param name="word">The word.</param>
    /// <param name="at">The position in the word.</param>
    /// <param name="rule">The rule.</param>
    /// <param name="index">The position in the rule.</param>
    /// <param name="used">The number of letters the rule matched before its <c>-</c> marks took letters back.</param>
    /// <returns>Whether the rule applies here.</returns>
    private static bool AppliesHere(char[] word, int at, string rule, int index, int used)
    {
        var previousIsLetter = at > 0 && IsAlpha(At(word, at - 1));
        var nextIsLetter = IsAlpha(At(word, at + used));
        return RuleAt(rule, index) switch
        {
            End => true,
            '^' => !previousIsLetter && (RuleAt(rule, index + 1) != '$' || !nextIsLetter),
            '$' => previousIsLetter && !nextIsLetter,
            _ => false,
        };
    }

    /// <summary>Makes room for the code of a rule with <c>&lt;</c>: its replacement takes the place of the letters the rule matched, and the same position is looked at again.</summary>
    /// <param name="word">The word, which is changed.</param>
    /// <param name="target">The code.</param>
    /// <param name="state">The state of the scan.</param>
    /// <param name="replacement">The replacement of the rule.</param>
    /// <param name="k">The number of letters the rule takes.</param>
    /// <param name="letter">The letter at the position.</param>
    private static void Rewrite(char[] word, StringBuilder target, ref EncodeState state, string replacement, int k, char letter)
    {
        if (target.Length > 0 && replacement.Length > 0 && (target[^1] == letter || target[^1] == replacement[0]))
        {
            target.Length--;
        }

        state.AfterReplacement = true;
        var written = 0;
        while (written < replacement.Length && word[state.Position + written] != End)
        {
            word[state.Position + written] = replacement[written];
            written++;
        }

        if (k > written)
        {
            Array.Copy(word, state.Position + k, word, state.Position + written, word.Length - state.Position - k);
        }
    }

    /// <summary>Writes the characters of a replacement but the last one to the code, leaving out a character that repeats the one before it.</summary>
    /// <param name="target">The code.</param>
    /// <param name="replacement">The replacement.</param>
    /// <param name="limit">The most characters the code can have.</param>
    private static void AppendBeforeLast(StringBuilder target, string replacement, int limit)
    {
        for (var index = 0; index < replacement.Length - 1 && target.Length < limit; index++)
        {
            if (target.Length == 0 || target[^1] != replacement[index])
            {
                _ = target.Append(replacement[index]);
            }
        }
    }

    /// <summary>Writes the replacement of a rule to the code.</summary>
    /// <param name="word">The word, which a rule with <c>^^</c> shortens.</param>
    /// <param name="target">The code.</param>
    /// <param name="state">The state of the scan.</param>
    /// <param name="rule">The rule.</param>
    /// <param name="replacement">The replacement of the rule.</param>
    /// <param name="k">The number of letters the rule takes.</param>
    /// <returns>Whether the word was shortened and the scan starts again at its start.</returns>
    private static bool Emit(char[] word, StringBuilder target, ref EncodeState state, string rule, string replacement, int k)
    {
        state.Position += k - 1;
        state.AfterReplacement = false;
        AppendBeforeLast(target, replacement, state.Limit);
        var last = replacement.Length > 0 ? replacement[^1] : End;
        if (rule.Contains("^^", StringComparison.Ordinal))
        {
            if (last != End)
            {
                _ = target.Append(last);
            }

            Array.Copy(word, state.Position + 1, word, 0, word.Length - state.Position - 1);
            state.Position = 0;
            return true;
        }

        // The last character of the replacement of a rule with a left mark that was used a second time in a row is not written.
        if (last != End && rule.IndexOf('<', 1) < 0 && target.Length < state.Limit)
        {
            _ = target.Append(last);
        }

        return false;
    }

    /// <summary>Handles the letter at the current position: finds the first rule that applies and writes its code, or copies or drops the letter.</summary>
    /// <param name="word">The word, which rules with <c>&lt;</c> change.</param>
    /// <param name="target">The code.</param>
    /// <param name="state">The state of the scan.</param>
    private void Step(char[] word, StringBuilder target, ref EncodeState state)
    {
        var letter = word[state.Position];
        var n = FindRule(word, state.Position, out var k, out var lastMark);
        if (n >= 0)
        {
            if (Apply(word, target, ref state, n, k, letter))
            {
                return;
            }
        }
        else if (k != 0 && lastMark == 0 && letter != End)
        {
            // A letter that no rule applied to is copied when the last rule it was tried with ended right behind its letters.
            _ = target.Append(letter);
        }

        state.Position++;
        state.AfterReplacement = false;
    }

    /// <summary>Finds the first rule that applies at a position.</summary>
    /// <param name="word">The word.</param>
    /// <param name="at">The position.</param>
    /// <param name="k">Receives the number of letters of the last rule that was tried.</param>
    /// <param name="lastMark">Receives what the last rule that was tried left behind.</param>
    /// <returns>The index of the rule, or -1 when none applies.</returns>
    private int FindRule(char[] word, int at, out int k, out int lastMark)
    {
        k = 0;
        lastMark = NoMark;
        var letter = word[at];
        if (!_first.TryGetValue(letter, out var n))
        {
            return -1;
        }

        while (n < _rules.Length && _rules[n][0] == letter)
        {
            var followUp = NoMark;
            if (TryRule(word, at, n, out k, out lastMark, out var priority) && !IsDeferred(word, at, k, priority, lastMark, out followUp))
            {
                return n;
            }

            // A follow-up rule that was tried leaves its priority behind, which decides whether the letter is copied.
            lastMark = followUp != NoMark ? followUp : lastMark;
            n++;
        }

        return -1;
    }

    /// <summary>Matches one rule at a position.</summary>
    /// <param name="word">The word.</param>
    /// <param name="at">The position.</param>
    /// <param name="n">The index of the rule.</param>
    /// <param name="k">Receives the number of letters the rule takes from the word.</param>
    /// <param name="lastMark">Receives the character that ended the letters of the rule.</param>
    /// <param name="priority">Receives the priority of the rule.</param>
    /// <returns>Whether the rule applies.</returns>
    private bool TryRule(char[] word, int at, int n, out int k, out int lastMark, out int priority)
    {
        var rule = _rules[n];
        MatchLetters(word, at, rule, out k, out var index);
        lastMark = RuleAt(rule, index);
        var used = k;
        priority = DefaultPriority;
        while (RuleAt(rule, index) == '-' && k > 1)
        {
            k--;
            index++;
        }

        ReadTail(rule, ref index, ref priority);
        if (RuleAt(rule, index) == '^' && RuleAt(rule, index + 1) == '^')
        {
            index++;
        }

        return AppliesHere(word, at, rule, index, used);
    }

    /// <summary>Checks whether a better rule that starts with the last letter of the match takes precedence, so that this match has to wait.</summary>
    /// <param name="word">The word.</param>
    /// <param name="at">The position.</param>
    /// <param name="k">The number of letters of the match.</param>
    /// <param name="priority">The priority of the match.</param>
    /// <param name="lastMark">The character that ended the letters of the rule that matched.</param>
    /// <param name="followUpPriority">Receives the priority of the last follow-up rule that was tried, or <see cref="NoMark"/> when none was.</param>
    /// <returns>Whether a follow-up rule defers the match.</returns>
    private bool IsDeferred(char[] word, int at, int k, int priority, int lastMark, out int followUpPriority)
    {
        var last = At(word, at + k - 1);
        followUpPriority = NoMark;
        if (k <= 1 || lastMark == '-' || At(word, at + k) == End || !_first.TryGetValue(last, out var n))
        {
            return false;
        }

        while (n < _rules.Length && _rules[n][0] == last)
        {
            var fits = FollowUpFits(word, at, k, n, out var length, out followUpPriority);
            if (fits && length != k && followUpPriority >= priority)
            {
                return true;
            }

            n++;
        }

        return false;
    }

    /// <summary>Matches a rule that starts with the last letter of a match against the letters from there on.</summary>
    /// <param name="word">The word.</param>
    /// <param name="at">The position of the first letter of the match.</param>
    /// <param name="k">The number of letters of the match.</param>
    /// <param name="n">The index of the follow-up rule.</param>
    /// <param name="length">Receives the number of letters the rule reaches.</param>
    /// <param name="priority">Receives the priority of the rule.</param>
    /// <returns>Whether the rule fits.</returns>
    private bool FollowUpFits(char[] word, int at, int k, int n, out int length, out int priority)
    {
        var rule = _rules[n];
        length = k;
        priority = DefaultPriority;
        var index = 1;
        while (IsRuleLetter(RuleAt(rule, index)) && At(word, at + length) == rule[index])
        {
            length++;
            index++;
        }

        if (RuleAt(rule, index) == '(' && TryMatchGroup(word, at + length, rule, ref index))
        {
            length++;
        }

        while (RuleAt(rule, index) == '-')
        {
            index++;
        }

        ReadTail(rule, ref index, ref priority);
        var mark = RuleAt(rule, index);
        return mark == End || (mark == '$' && !IsAlpha(At(word, at + length)));
    }

    /// <summary>Applies a rule that matched: writes its replacement, or rewrites the word for a rule with <c>&lt;</c>.</summary>
    /// <param name="word">The word.</param>
    /// <param name="target">The code.</param>
    /// <param name="state">The state of the scan.</param>
    /// <param name="n">The index of the rule.</param>
    /// <param name="k">The number of letters the rule takes.</param>
    /// <param name="letter">The letter at the current position.</param>
    /// <returns>Whether the word was rewritten and the scan has to look at the same position again.</returns>
    private bool Apply(char[] word, StringBuilder target, ref EncodeState state, int n, int k, char letter)
    {
        var rule = _rules[n];
        if (rule.IndexOf('<', 1) >= 0 && !state.AfterReplacement)
        {
            Rewrite(word, target, ref state, _replacements[n], k, letter);
            return true;
        }

        return Emit(word, target, ref state, rule, _replacements[n], k);
    }

    /// <summary>The state of the scan over a word.</summary>
    private struct EncodeState
    {
        /// <summary>Gets or sets the position in the word that the scan is at.</summary>
        internal int Position { get; set; }

        /// <summary>Gets or sets a value indicating whether the previous step was a rule with <c>&lt;</c>.</summary>
        internal bool AfterReplacement { get; set; }

        /// <summary>Gets the most characters the code can have: the length of the word.</summary>
        internal int Limit { get; init; }
    }
}
