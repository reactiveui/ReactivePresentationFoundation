// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace RPF.Presentation.Spelling;

/// <summary>Finds the words a misspelled word may have been meant to be: capitalisation variants, replacement patterns, one edit away, two words, and words two edits away.</summary>
internal sealed class HunspellSuggester
{
    /// <summary>The characters that suggestions try when the affix file has none.</summary>
    private const string DefaultTryCharacters = "esianrtolcdugmphbyfvkwzxjq'";

    /// <summary>The characters that separate the rows of a keyboard.</summary>
    private const char RowSeparator = '|';

    /// <summary>The most words that are looked up for one misspelled word.</summary>
    private const int LookupBudget = 6_000;

    /// <summary>The most related-character search states considered for one word.</summary>
    private const int MapStateBudget = 6_000;

    /// <summary>The longest input or generated candidate handled by related-character search.</summary>
    private const int MaxMappedLength = 256;

    /// <summary>The most words of the list that are compared for one misspelled word.</summary>
    private const int ScanBudget = 400_000;

    /// <summary>The largest number of edits of a word the scan accepts.</summary>
    private const int MaxDistance = 2;

    /// <summary>The number of characters two swapped letters span.</summary>
    private const int SwapSpan = 2;

    /// <summary>The number of rows the distance calculation keeps.</summary>
    private const int DistanceRows = 3;

    /// <summary>The number of numbers that fit on the stack for the distance calculation.</summary>
    private const int StackNumbers = 256;

    /// <summary>The rank of a capitalisation variant.</summary>
    private const int CaseRank = 0;

    /// <summary>The rank of the capitalised variant, which comes after the lower-case variant.</summary>
    private const int TitleRank = 1;

    /// <summary>The rank of the variant in capitals, which comes last.</summary>
    private const int UpperRank = 2;

    /// <summary>The rank of related-character suggestions.</summary>
    private const int MapRank = 500;

    /// <summary>The rank of a replacement pattern.</summary>
    private const int ReplacementRank = 1000;

    /// <summary>The rank of two letters that are swapped.</summary>
    private const int SwapRank = 2000;

    /// <summary>The rank of a letter that is replaced by a key that is next to it.</summary>
    private const int KeyRank = 2100;

    /// <summary>The rank of a letter that is removed.</summary>
    private const int DeleteRank = 2200;

    /// <summary>The rank of a letter that is replaced by another one.</summary>
    private const int ReplaceRank = 2300;

    /// <summary>The rank of a letter that is added.</summary>
    private const int InsertRank = 2400;

    /// <summary>The rank of a word that is split into two.</summary>
    private const int SplitRank = 2500;

    /// <summary>The rank of a word that sounds like the misspelled word, by the <c>PHONE</c> table.</summary>
    private const int PhoneticRank = 2800;

    /// <summary>The rank of the words found by the scan.</summary>
    private const int ScanRank = 3000;

    /// <summary>The rank of the words found by n-gram similarity, which come after those found by the scan.</summary>
    private const int NgramRank = 3500;

    /// <summary>The number of letters a word may be longer or shorter than the misspelled word, apart from half of its length, to be compared by n-gram similarity.</summary>
    private const int NgramLengthAllowance = 2;

    /// <summary>The divisor of the length of the misspelled word that gives the part of the length difference that n-gram similarity allows.</summary>
    private const int NgramLengthDivisor = 2;

    /// <summary>The rank added for each edit of a word found by the scan.</summary>
    private const int DistanceWeight = 100;

    /// <summary>The rank added for each letter a word found by the scan is longer or shorter.</summary>
    private const int LengthWeight = 10;

    /// <summary>The shortest part of a word that is split in two when the other part is longer.</summary>
    private const int MinimumSplitPart = 2;

    /// <summary>The dictionary to take words from.</summary>
    private readonly HunspellDictionary _dictionary;

    /// <summary>The settings and rules of the dictionary.</summary>
    private readonly HunspellAffixData _affixes;

    /// <summary>The misspelled word.</summary>
    private readonly string _word;

    /// <summary>The word in the capitalisation that is used to find edits.</summary>
    private readonly string _base;

    /// <summary>The capitalisation pattern of the misspelled word.</summary>
    private readonly CapitalizationKind _kind;

    /// <summary>The suggestions, with their ranks.</summary>
    private readonly List<Suggestion> _found = [];

    /// <summary>The suggestions that were found, to find none twice.</summary>
    private readonly HashSet<string> _seen = [with(StringComparer.Ordinal)];

    /// <summary>The number of lookups that are left.</summary>
    private int _lookups = LookupBudget;

    /// <summary>The number of related-character lookups that are left.</summary>
    private int _mapLookups = LookupBudget;

    /// <summary>Initializes a new instance of the <see cref="HunspellSuggester"/> class.</summary>
    /// <param name="dictionary">The dictionary to take words from.</param>
    /// <param name="affixes">The settings and rules of the dictionary.</param>
    /// <param name="word">The misspelled word.</param>
    internal HunspellSuggester(HunspellDictionary dictionary, HunspellAffixData affixes, string word)
    {
        _dictionary = dictionary;
        _affixes = affixes;
        _word = word.Replace('’', '\'');
        _kind = SpellingCasing.Classify(_word);
        _base = _kind == CapitalizationKind.Mixed ? _word : SpellingCasing.ToLower(_word, affixes.Culture);
    }

    /// <summary>Gets the distance between two words, as far as it is at most a limit.</summary>
    /// <param name="left">The first word.</param>
    /// <param name="right">The second word.</param>
    /// <param name="limit">The largest distance that is of interest.</param>
    /// <returns>The number of insertions, deletions, replacements and swaps of neighbours, ignoring case; or one more than the limit.</returns>
    internal static int Distance(string left, string right, int limit)
    {
        if (Math.Abs(left.Length - right.Length) > limit)
        {
            return limit + 1;
        }

        var width = right.Length + 1;
        var needed = width * DistanceRows;
        Span<int> buffer = needed <= StackNumbers ? stackalloc int[StackNumbers] : new int[needed];
        var older = buffer[..width];
        var previous = buffer.Slice(width, width);
        var current = buffer.Slice(width + width, width);
        for (var column = 0; column < width; column++)
        {
            previous[column] = column;
        }

        for (var row = 1; row <= left.Length; row++)
        {
            var best = FillRow(left, right, row, older, previous, current);
            if (best > limit)
            {
                return limit + 1;
            }

            var spare = older;
            older = previous;
            previous = current;
            current = spare;
        }

        return previous[right.Length];
    }

    /// <summary>Finds suggestions.</summary>
    /// <param name="maxCount">The most suggestions to return.</param>
    /// <returns>The suggestions, best first.</returns>
    internal IReadOnlyList<string> Suggest(int maxCount)
    {
        AddCaseVariants();
        AddRelatedCharacters();
        AddReplacements();
        AddEdits();
        AddSplits();
        AddPhonetic();
        if (_found.Count < maxCount)
        {
            AddScan();
            if (_found.Count < maxCount)
            {
                AddNgrams();
            }
        }

        _found.Sort(static (left, right) => left.Rank != right.Rank ? left.Rank.CompareTo(right.Rank) : string.CompareOrdinal(left.Text, right.Text));
        var result = new List<string>(Math.Min(maxCount, _found.Count));
        for (var index = 0; index < _found.Count && result.Count < maxCount; index++)
        {
            result.Add(_affixes.ConvertOutput(_found[index].Text));
        }

        return result;
    }

    /// <summary>Calculates one row of the distance table.</summary>
    /// <param name="left">The first word.</param>
    /// <param name="right">The second word.</param>
    /// <param name="row">The one-based row, which is a position in the first word.</param>
    /// <param name="older">The row two rows up.</param>
    /// <param name="previous">The row above.</param>
    /// <param name="current">The row to calculate.</param>
    /// <returns>The smallest number in the row.</returns>
    private static int FillRow(string left, string right, int row, ReadOnlySpan<int> older, ReadOnlySpan<int> previous, Span<int> current)
    {
        current[0] = row;
        var best = row;
        for (var column = 1; column <= right.Length; column++)
        {
            var same = char.ToLowerInvariant(left[row - 1]) == char.ToLowerInvariant(right[column - 1]);
            var cost = Math.Min(Math.Min(previous[column] + 1, current[column - 1] + 1), previous[column - 1] + (same ? 0 : 1));
            if (row > 1 && column > 1 && IsSwap(left, right, row, column))
            {
                cost = Math.Min(cost, older[column - SwapSpan] + 1);
            }

            current[column] = cost;
            best = Math.Min(best, cost);
        }

        return best;
    }

    /// <summary>Checks whether two neighbouring letters of one word are swapped in the other.</summary>
    /// <param name="left">The first word.</param>
    /// <param name="right">The second word.</param>
    /// <param name="row">The one-based position in the first word.</param>
    /// <param name="column">The one-based position in the second word.</param>
    /// <returns>Whether the letters before the positions are swapped.</returns>
    private static bool IsSwap(string left, string right, int row, int column) =>
        char.ToLowerInvariant(left[row - 1]) == char.ToLowerInvariant(right[column - SwapSpan])
        && char.ToLowerInvariant(left[row - SwapSpan]) == char.ToLowerInvariant(right[column - 1]);

    /// <summary>Gets the characters of a keyboard that are next to a character.</summary>
    /// <param name="rows">The keyboard rows, separated by <c>|</c>.</param>
    /// <param name="value">The character.</param>
    /// <returns>The characters next to it.</returns>
    private static string Neighbours(string rows, char value)
    {
        var found = new StringBuilder();
        foreach (var row in rows.Split(RowSeparator))
        {
            var index = row.IndexOf(value, StringComparison.OrdinalIgnoreCase);
            if (index > 0)
            {
                _ = found.Append(row[index - 1]);
            }

            if (index >= 0 && index + 1 < row.Length)
            {
                _ = found.Append(row[index + 1]);
            }
        }

        return found.ToString();
    }

    /// <summary>Queues the alternatives to a matching member within one group.</summary>
    /// <param name="state">The partial candidate.</param>
    /// <param name="pending">The states still to visit.</param>
    /// <param name="group">The related alternatives.</param>
    /// <param name="member">The matching input member.</param>
    private static void AddRelatedAlternatives(MapState state, Stack<MapState> pending, string[] group, string member)
    {
        for (var index = group.Length - 1; index >= 0 && pending.Count < MapStateBudget; index--)
        {
            var alternative = group[index];
            if (state.Text.Length + alternative.Length > MaxMappedLength)
            {
                continue;
            }

            pending.Push(new(
                state.Index + member.Length,
                string.Concat(state.Text, alternative),
                state.Changed || !string.Equals(member, alternative, StringComparison.Ordinal)));
        }
    }

    /// <summary>Takes one lookup from the budget.</summary>
    /// <returns>Whether there was a lookup left.</returns>
    private bool TryUseLookup()
    {
        if (_lookups <= 0)
        {
            return false;
        }

        _lookups--;
        return true;
    }

    /// <summary>Adds the capitalisation variants of the word.</summary>
    private void AddCaseVariants()
    {
        var culture = _affixes.Culture;
        Offer(SpellingCasing.ToLower(_word, culture), CaseRank);
        Offer(SpellingCasing.ToTitle(_word, culture), TitleRank);
        Offer(SpellingCasing.ToUpper(_word, culture), UpperRank);
    }

    /// <summary>Adds candidates formed from dictionary-defined related letters and sequences.</summary>
    private void AddRelatedCharacters()
    {
        if (_affixes.RelatedMaps.Count == 0 || _base.Length > MaxMappedLength)
        {
            return;
        }

        var pending = new Stack<MapState>();
        pending.Push(new(0, string.Empty, false));
        var remaining = MapStateBudget;
        while (pending.Count > 0 && remaining > 0 && _mapLookups > 0)
        {
            remaining--;
            var state = pending.Pop();
            if (state.Index == _base.Length)
            {
                if (state.Changed)
                {
                    OfferRelated(state.Text);
                }

                continue;
            }

            if (!ExpandRelated(state, pending))
            {
                var width = char.IsSurrogatePair(_base, state.Index) ? SwapSpan : 1;
                pending.Push(new(state.Index + width, string.Concat(state.Text, _base.AsSpan(state.Index, width)), state.Changed));
            }
        }
    }

    /// <summary>Expands every matching group member at one input position.</summary>
    /// <param name="state">The partial candidate.</param>
    /// <param name="pending">The states still to visit.</param>
    /// <returns>Whether any group member matched.</returns>
    private bool ExpandRelated(MapState state, Stack<MapState> pending)
    {
        var matched = false;
        foreach (var group in _affixes.RelatedMaps)
        {
            foreach (var member in group)
            {
                if (!_base.AsSpan(state.Index).StartsWith(member, StringComparison.Ordinal))
                {
                    continue;
                }

                matched = true;
                AddRelatedAlternatives(state, pending, group, member);
            }
        }

        return matched;
    }

    /// <summary>Adds the words that the replacement patterns of the affix file lead to.</summary>
    private void AddReplacements()
    {
        var order = 0;
        foreach (var (pattern, replacement) in _affixes.Replacements)
        {
            AddReplacement(pattern, replacement, ReplacementRank + order);
            order++;
        }
    }

    /// <summary>Adds the words that one replacement pattern leads to.</summary>
    /// <param name="pattern">The pattern, in which <c>^</c> and <c>$</c> anchor it to the start and the end of the word.</param>
    /// <param name="replacement">The replacement.</param>
    /// <param name="rank">The rank of the words.</param>
    private void AddReplacement(string pattern, string replacement, int rank)
    {
        var anchoredStart = pattern.StartsWith('^');
        var anchoredEnd = pattern.EndsWith('$');
        var text = pattern.Trim('^', '$');
        if (text.Length == 0)
        {
            return;
        }

        var index = _base.IndexOf(text, StringComparison.Ordinal);
        while (index >= 0)
        {
            var atStart = !anchoredStart || index == 0;
            var atEnd = !anchoredEnd || index + text.Length == _base.Length;
            if (atStart && atEnd)
            {
                Offer(string.Concat(_base.AsSpan(0, index), replacement, _base.AsSpan(index + text.Length)), rank);
            }

            index = _base.IndexOf(text, index + 1, StringComparison.Ordinal);
        }
    }

    /// <summary>Adds the words that are one edit away.</summary>
    private void AddEdits()
    {
        var tryCharacters = _affixes.TryCharacters.Length > 0 ? _affixes.TryCharacters : DefaultTryCharacters;
        for (var index = 0; index + 1 < _base.Length; index++)
        {
            Offer(string.Concat(_base.AsSpan(0, index), _base.AsSpan(index + 1, 1), _base.AsSpan(index, 1), _base.AsSpan(index + SwapSpan)), SwapRank);
        }

        for (var index = 0; index < _base.Length; index++)
        {
            AddReplacementsAt(index, tryCharacters);
            Offer(string.Concat(_base.AsSpan(0, index), _base.AsSpan(index + 1)), DeleteRank);
        }

        for (var index = 0; index <= _base.Length; index++)
        {
            for (var order = 0; order < tryCharacters.Length; order++)
            {
                Offer(string.Concat(_base.AsSpan(0, index), tryCharacters.AsSpan(order, 1), _base.AsSpan(index)), InsertRank + order);
            }
        }
    }

    /// <summary>Adds the words in which the letter at one position is replaced.</summary>
    /// <param name="index">The position.</param>
    /// <param name="tryCharacters">The characters to try.</param>
    private void AddReplacementsAt(int index, string tryCharacters)
    {
        var neighbours = Neighbours(_affixes.KeyboardRows, _base[index]);
        for (var order = 0; order < neighbours.Length; order++)
        {
            Offer(string.Concat(_base.AsSpan(0, index), neighbours.AsSpan(order, 1), _base.AsSpan(index + 1)), KeyRank + order);
        }

        for (var order = 0; order < tryCharacters.Length; order++)
        {
            Offer(string.Concat(_base.AsSpan(0, index), tryCharacters.AsSpan(order, 1), _base.AsSpan(index + 1)), ReplaceRank + order);
        }
    }

    /// <summary>Adds the words that are the misspelled word split in two.</summary>
    private void AddSplits()
    {
        for (var index = 1; index < _base.Length; index++)
        {
            var left = _base[..index];
            var right = _base[index..];
            if (Math.Max(left.Length, right.Length) <= MinimumSplitPart || !TryUseLookup())
            {
                continue;
            }

            if (_dictionary.IsCorrectConverted(left) && _dictionary.IsCorrectConverted(right))
            {
                Record(left + ' ' + right, SplitRank + index);
            }
        }
    }

    /// <summary>Adds the words of the list that have the phonetic code of the misspelled word.</summary>
    private void AddPhonetic()
    {
        var words = _dictionary.WordsSounding(_dictionary.PhoneCode(_base));
        for (var index = 0; index < words.Count; index++)
        {
            Record(words[index], PhoneticRank);
        }
    }

    /// <summary>Adds the words of the list that are at most two edits away.</summary>
    private void AddScan()
    {
        var scanned = 0;
        foreach (var (stem, flags) in _dictionary.Stems)
        {
            scanned++;
            if (scanned > ScanBudget)
            {
                return;
            }

            if (Math.Abs(stem.Length - _base.Length) > MaxDistance || !_dictionary.IsSuggestible(flags))
            {
                continue;
            }

            var distance = Distance(_base, stem, MaxDistance);
            if (distance <= MaxDistance)
            {
                Record(stem, ScanRank + (distance * DistanceWeight) + (Math.Abs(stem.Length - _base.Length) * LengthWeight));
            }
        }
    }

    /// <summary>Adds the words of the list that share the most short letter sequences with the misspelled word.</summary>
    private void AddNgrams()
    {
        var best = new HunspellNgramList(_affixes.MaxNgramSuggestions);
        if (_affixes.MaxNgramSuggestions <= 0 || _base.Length == 0)
        {
            return;
        }

        var window = (_base.Length / NgramLengthDivisor) + NgramLengthAllowance;
        var scanned = 0;
        foreach (var (stem, flags) in _dictionary.Stems)
        {
            scanned++;
            if (scanned > ScanBudget)
            {
                break;
            }

            if (Math.Abs(stem.Length - _base.Length) <= window && _dictionary.IsNgramSuggestible(flags))
            {
                best.Offer(stem, HunspellNgramList.Score(_base, stem));
            }
        }

        RecordNgrams(best);
    }

    /// <summary>Adds the best n-gram words that are similar enough; the best one is kept even when it is not, unless the affix file says otherwise.</summary>
    /// <param name="best">The best words.</param>
    private void RecordNgrams(HunspellNgramList best)
    {
        var threshold = HunspellNgramList.Threshold(_base.Length, _affixes.MaxDiff);
        for (var index = 0; index < best.Count; index++)
        {
            var score = best.ScoreAt(index);
            if (score <= 0 || (score < threshold && (index > 0 || _affixes.OnlyMaxDiff)))
            {
                return;
            }

            Record(best.WordAt(index), NgramRank + index);
        }
    }

    /// <summary>Adds a candidate when it is a correct word.</summary>
    /// <param name="candidate">The candidate.</param>
    /// <param name="rank">The rank of the candidate.</param>
    private void Offer(string candidate, int rank)
    {
        if (candidate.Length == 0 || !TryUseLookup())
        {
            return;
        }

        OfferChecked(candidate, rank);
    }

    /// <summary>Checks a related-character candidate against its independent budget.</summary>
    /// <param name="candidate">The candidate to check.</param>
    private void OfferRelated(string candidate)
    {
        if (candidate.Length == 0 || _mapLookups <= 0)
        {
            return;
        }

        _mapLookups--;
        OfferChecked(candidate, MapRank);
    }

    /// <summary>Offers a candidate after its lookup has been budgeted.</summary>
    /// <param name="candidate">The candidate to check.</param>
    /// <param name="rank">The rank of the candidate.</param>
    private void OfferChecked(string candidate, int rank)
    {
        if (_dictionary.IsCorrectConverted(candidate))
        {
            Record(candidate, rank);
            return;
        }

        var title = SpellingCasing.ToTitle(candidate, _affixes.Culture);
        if (string.Equals(title, candidate, StringComparison.Ordinal) || !_dictionary.IsCorrectConverted(title))
        {
            return;
        }

        Record(title, rank);
    }

    /// <summary>Stores a suggestion in the capitalisation of the misspelled word.</summary>
    /// <param name="text">The suggested word.</param>
    /// <param name="rank">The rank of the suggestion.</param>
    private void Record(string text, int rank)
    {
        var adapted = SpellingCasing.Adapt(text, _kind, _affixes.Culture);
        if (string.Equals(adapted, _word, StringComparison.Ordinal) || !_seen.Add(adapted) || _dictionary.IsNeverSuggested(adapted))
        {
            return;
        }

        _found.Add(new(adapted, rank));
    }

    /// <summary>A partial related-character candidate.</summary>
    /// <param name="Index">The next input position.</param>
    /// <param name="Text">The candidate built so far.</param>
    /// <param name="Changed">Whether a member has been replaced.</param>
    private readonly record struct MapState(int Index, string Text, bool Changed);

    /// <summary>A suggestion with its rank.</summary>
    /// <param name="Text">The suggested word.</param>
    /// <param name="Rank">The rank, which is lower for better suggestions.</param>
    private readonly record struct Suggestion(string Text, int Rank);
}
