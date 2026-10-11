// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>Scores words of the list by how many short letter sequences they share with a misspelled word, and keeps the best few.</summary>
internal sealed class HunspellNgramList
{
    /// <summary>The longest letter sequence that is compared.</summary>
    private const int LongestGram = 4;

    /// <summary>The divisor of the share of the best possible score that a word needs; with a similarity factor of 5 a word needs a quarter.</summary>
    private const int ThresholdScale = 20;

    /// <summary>The words that were kept, best first.</summary>
    private readonly string[] _words;

    /// <summary>The scores of the words that were kept, in the same order.</summary>
    private readonly int[] _scores;

    /// <summary>The number of words that were kept.</summary>
    private int _count;

    /// <summary>Initializes a new instance of the <see cref="HunspellNgramList"/> class.</summary>
    /// <param name="capacity">The most words to keep.</param>
    internal HunspellNgramList(int capacity)
    {
        _words = new string[capacity];
        _scores = new int[capacity];
    }

    /// <summary>Gets the number of words that were kept.</summary>
    internal int Count => _count;

    /// <summary>Calculates the score a word has when compared with itself, which is the best score a word of that length can get.</summary>
    /// <param name="length">The length of the word.</param>
    /// <returns>The number of letter sequences of one to four letters the word has.</returns>
    internal static int BestScore(int length)
    {
        var total = 0;
        for (var size = 1; size <= LongestGram && size <= length; size++)
        {
            total += length - size + 1;
        }

        return total;
    }

    /// <summary>Counts the letter sequences of one to four letters of a misspelled word that a word of the list has too, less the length difference.</summary>
    /// <param name="word">The misspelled word.</param>
    /// <param name="root">The word of the list.</param>
    /// <returns>The score; higher is more similar.</returns>
    internal static int Score(ReadOnlySpan<char> word, ReadOnlySpan<char> root)
    {
        var common = 0;
        for (var size = 1; size <= LongestGram && size <= word.Length; size++)
        {
            for (var index = 0; index + size <= word.Length; index++)
            {
                if (root.IndexOf(word.Slice(index, size), StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    common++;
                }
            }
        }

        return common - Math.Abs(word.Length - root.Length);
    }

    /// <summary>Calculates the score a word of the list needs to count as similar.</summary>
    /// <param name="length">The length of the misspelled word.</param>
    /// <param name="maxDiff">The similarity factor from 0 to 10.</param>
    /// <returns>The smallest score of a similar word.</returns>
    internal static int Threshold(int length, int maxDiff) => BestScore(length) * (HunspellAffixData.LargestMaxDiff - maxDiff) / ThresholdScale;

    /// <summary>Offers a word; it is kept when it is among the best ones so far.</summary>
    /// <param name="root">The word of the list.</param>
    /// <param name="score">Its score.</param>
    internal void Offer(string root, int score)
    {
        var capacity = _words.Length;
        if (capacity == 0 || (_count == capacity && score <= _scores[capacity - 1]))
        {
            return;
        }

        var index = _count < capacity ? _count : capacity - 1;
        while (index > 0 && _scores[index - 1] < score)
        {
            _scores[index] = _scores[index - 1];
            _words[index] = _words[index - 1];
            index--;
        }

        _scores[index] = score;
        _words[index] = root;
        if (_count < capacity)
        {
            _count++;
        }
    }

    /// <summary>Gets a kept word.</summary>
    /// <param name="index">The position, from the best word.</param>
    /// <returns>The word.</returns>
    internal string WordAt(int index) => _words[index];

    /// <summary>Gets the score of a kept word.</summary>
    /// <param name="index">The position, from the best word.</param>
    /// <returns>The score.</returns>
    internal int ScoreAt(int index) => _scores[index];
}
