// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <content>
/// The kinds of edits, in the order the Hunspell 1.7.2 binary was observed to try them: replacement patterns, related characters, swapped neighbours, swapped letters further apart,
/// neighbouring keys, a letter removed, a letter added, a letter moved, a letter replaced, a doubled pair of letters removed, and two words.
/// The first pass runs them for words of the list, the compound pass for compound words.
/// </content>
internal sealed partial class HunspellSuggester
{
    /// <summary>The shortest distance a letter is swapped or moved over, apart from its neighbour.</summary>
    private const int ShortestJump = 2;

    /// <summary>The longest distance a letter is swapped or moved over.</summary>
    private const int LongestJump = 4;

    /// <summary>The length of a word in which the two pairs of letters are swapped together.</summary>
    private const int FourLetters = 4;

    /// <summary>The length of a word in which the first or second pair is swapped together with the last pair.</summary>
    private const int FiveLetters = 5;

    /// <summary>The position of the third letter.</summary>
    private const int ThirdLetter = 2;

    /// <summary>The position of the fourth letter.</summary>
    private const int FourthLetter = 3;

    /// <summary>The number of letters of a pair that is written twice in a row.</summary>
    private const int PairLength = 2;

    /// <summary>The edits of each kind, in the order of <see cref="EditKind"/>.</summary>
    private static readonly Action<HunspellSuggester>[] EditsByKind =
    [
        static suggester => suggester.AddReplacements(),
        static suggester => suggester.AddRelatedCharacters(),
        static suggester => suggester.AddSwaps(),
        static suggester => suggester.AddLongSwaps(),
        static suggester => suggester.AddKeys(),
        static suggester => suggester.AddRemovals(),
        static suggester => suggester.AddInsertions(),
        static suggester => suggester.AddMoves(),
        static suggester => suggester.AddSubstitutions(),
        static suggester => suggester.AddDoubledPairs(),
        static suggester => suggester.AddSplits(),
    ];

    /// <summary>The kinds of edits, in the order they are tried.</summary>
    private enum EditKind
    {
        /// <summary>The replacement patterns of the affix file (<c>REP</c>).</summary>
        Replacements,

        /// <summary>The related characters of the affix file (<c>MAP</c>).</summary>
        RelatedCharacters,

        /// <summary>Two neighbours swapped, and both pairs of a word of four or five letters.</summary>
        Swaps,

        /// <summary>Two letters two to four places apart swapped.</summary>
        LongSwaps,

        /// <summary>A letter replaced by its capital or by a neighbouring key (<c>KEY</c>).</summary>
        Keys,

        /// <summary>A letter removed.</summary>
        Removals,

        /// <summary>A letter of <c>TRY</c> added.</summary>
        Insertions,

        /// <summary>A letter moved two to four places.</summary>
        Moves,

        /// <summary>A letter replaced by a letter of <c>TRY</c>.</summary>
        Substitutions,

        /// <summary>A pair of letters that is written twice in a row written once.</summary>
        DoubledPairs,

        /// <summary>The word split into two words.</summary>
        TwoWords,
    }

    /// <summary>Gets the characters to try, which are those of <c>TRY</c> or a default set.</summary>
    private string TryCharacters => _affixes.TryCharacters.Length > 0 ? _affixes.TryCharacters : DefaultTryCharacters;

    /// <summary>Makes a copy of a word with one letter replaced.</summary>
    /// <param name="word">The word.</param>
    /// <param name="index">The position of the letter.</param>
    /// <param name="letter">The new letter.</param>
    /// <returns>The new word.</returns>
    private static string Replaced(string word, int index, char letter) =>
        string.Create(word.Length, (word, index, letter), static (span, state) =>
        {
            state.word.CopyTo(span);
            span[state.index] = state.letter;
        });

    /// <summary>Makes a copy of a word with two letters swapped.</summary>
    /// <param name="word">The word.</param>
    /// <param name="first">The position of the first letter.</param>
    /// <param name="second">The position of the second letter.</param>
    /// <returns>The new word.</returns>
    private static string Swapped(string word, int first, int second) =>
        string.Create(word.Length, (word, first, second), static (span, state) =>
        {
            state.word.CopyTo(span);
            (span[state.first], span[state.second]) = (span[state.second], span[state.first]);
        });

    /// <summary>Makes a copy of a word with one letter moved.</summary>
    /// <param name="word">The word.</param>
    /// <param name="from">The position of the letter.</param>
    /// <param name="to">The position of the letter in the new word.</param>
    /// <returns>The new word.</returns>
    private static string Moved(string word, int from, int to) =>
        string.Create(word.Length, (word, from, to), static (span, state) =>
        {
            state.word.CopyTo(span);
            var letter = span[state.from];
            if (state.to > state.from)
            {
                span.Slice(state.from + 1, state.to - state.from).CopyTo(span[state.from..]);
            }
            else
            {
                span.Slice(state.to, state.from - state.to).CopyTo(span[(state.to + 1)..]);
            }

            span[state.to] = letter;
        });

    /// <summary>Tries every kind of edit, in order.</summary>
    /// <param name="compound">Whether this is the compound pass, which stops before a kind of edit once <c>MAXCPDSUGS</c> compound words were found.</param>
    private void AddEdits(bool compound)
    {
        for (var kind = EditKind.Replacements; kind <= EditKind.TwoWords; kind++)
        {
            if (compound && _compoundCount >= _affixes.MaxCompoundSuggestions)
            {
                return;
            }

            var before = _found.Count;
            EditsByKind[(int)kind](this);
            if (kind <= EditKind.RelatedCharacters && _found.Count > before)
            {
                _hasPatternSuggestion = true;
            }
        }
    }

    /// <summary>Adds the words in which two neighbours are swapped, then, for words of four or five letters, those in which two pairs are swapped.</summary>
    private void AddSwaps()
    {
        for (var index = 0; index + 1 < _base.Length; index++)
        {
            Offer(Swapped(_base, index, index + 1));
        }

        if (_base.Length == FourLetters)
        {
            Offer(Swapped(Swapped(_base, 0, 1), ThirdLetter, FourthLetter));
        }
        else if (_base.Length == FiveLetters)
        {
            var lastPair = Swapped(_base, FourthLetter, FourLetters);
            Offer(Swapped(lastPair, 0, 1));
            Offer(Swapped(lastPair, 1, ThirdLetter));
        }
    }

    /// <summary>Adds the words in which two letters two to four places apart are swapped.</summary>
    private void AddLongSwaps()
    {
        for (var first = 0; first < _base.Length; first++)
        {
            for (var second = first + ShortestJump; second <= first + LongestJump && second < _base.Length; second++)
            {
                Offer(Swapped(_base, first, second));
            }
        }
    }

    /// <summary>Adds the words in which a letter is replaced by its capital, then by the keys next to it.</summary>
    private void AddKeys()
    {
        var rows = _affixes.KeyboardRows;
        for (var index = 0; index < _base.Length; index++)
        {
            var letter = _base[index];
            var capital = char.ToUpper(letter, _affixes.Culture);
            if (capital != letter)
            {
                Offer(Replaced(_base, index, capital));
            }

            if (rows.Length == 0)
            {
                continue;
            }

            var neighbours = Neighbours(rows, letter);
            for (var order = 0; order < neighbours.Length; order++)
            {
                Offer(Replaced(_base, index, neighbours[order]));
            }
        }
    }

    /// <summary>Adds the words in which a letter is removed, from the last letter to the first.</summary>
    private void AddRemovals()
    {
        for (var index = _base.Length - 1; index >= 0; index--)
        {
            Offer(string.Concat(_base.AsSpan(0, index), _base.AsSpan(index + 1)));
        }
    }

    /// <summary>Adds the words in which a letter of <c>TRY</c> is added, letter by letter, from the end of the word to its start.</summary>
    private void AddInsertions()
    {
        var tryCharacters = TryCharacters;
        for (var order = 0; order < tryCharacters.Length; order++)
        {
            for (var index = _base.Length; index >= 0; index--)
            {
                Offer(string.Concat(_base.AsSpan(0, index), tryCharacters.AsSpan(order, 1), _base.AsSpan(index)));
            }
        }
    }

    /// <summary>Adds the words in which a letter is moved two to four places: forward from the first letter on, then back from the last letter on.</summary>
    private void AddMoves()
    {
        for (var from = 0; from < _base.Length; from++)
        {
            for (var to = from + ShortestJump; to <= from + LongestJump && to < _base.Length; to++)
            {
                Offer(Moved(_base, from, to));
            }
        }

        for (var from = _base.Length - 1; from >= 0; from--)
        {
            for (var to = from - ShortestJump; to >= from - LongestJump && to >= 0; to--)
            {
                Offer(Moved(_base, from, to));
            }
        }
    }

    /// <summary>Adds the words in which a letter is replaced by a letter of <c>TRY</c>, letter by letter, from the last position to the first.</summary>
    private void AddSubstitutions()
    {
        var tryCharacters = TryCharacters;
        for (var order = 0; order < tryCharacters.Length; order++)
        {
            var letter = tryCharacters[order];
            for (var index = _base.Length - 1; index >= 0; index--)
            {
                if (_base[index] != letter)
                {
                    Offer(Replaced(_base, index, letter));
                }
            }
        }
    }

    /// <summary>Adds the words in which a pair of letters that is written twice in a row, after the first letter, is written once.</summary>
    private void AddDoubledPairs()
    {
        for (var index = FourthLetter + 1; index < _base.Length; index++)
        {
            if (_base[index] == _base[index - PairLength] && _base[index - 1] == _base[index - FourthLetter])
            {
                Offer(string.Concat(_base.AsSpan(0, index - 1), _base.AsSpan(index + 1)));
            }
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

            if (_dictionary.IsCorrectConverted(left, _use) && _dictionary.IsCorrectConverted(right, _use))
            {
                var rank = _sequence;
                _sequence++;
                _ = Record(left + ' ' + right, rank);
            }
        }
    }
}
