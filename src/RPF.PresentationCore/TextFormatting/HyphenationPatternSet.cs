// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>
/// The hyphenation patterns of one language, in the format of the TeX pattern files (Liang's algorithm): a trie of patterns whose
/// digits give the hyphenation level between letters, and a list of words with their own hyphens.
/// </summary>
internal sealed class HyphenationPatternSet
{
    /// <summary>The character that marks the start and the end of a word in a pattern.</summary>
    private const char WordBoundary = '.';

    /// <summary>The character that marks a hyphen in an exception word.</summary>
    private const char ExceptionHyphen = '-';

    /// <summary>The character that starts a comment.</summary>
    private const char CommentStart = '%';

    /// <summary>The character that ends a block of patterns or exceptions.</summary>
    private const char BlockEnd = '}';

    /// <summary>The apostrophe, which is part of a word.</summary>
    private const char Apostrophe = (char)0x27;

    /// <summary>The right single quotation mark, which is part of a word.</summary>
    private const char RightQuote = (char)0x2019;

    /// <summary>The command that starts a block of patterns.</summary>
    private const string PatternsCommand = "\\patterns{";

    /// <summary>The command that starts a block of exception words.</summary>
    private const string ExceptionsCommand = "\\hyphenation{";

    /// <summary>The number of characters of a word that are analyzed on the stack.</summary>
    private const int StackLimit = 256;

    /// <summary>The characters that separate the entries of a pattern file.</summary>
    private const string Separators = " \t";

    /// <summary>The characters a pattern has besides the word it matches: the boundary marks on both sides.</summary>
    private const int BoundaryCount = 2;

    /// <summary>The root of the trie of patterns.</summary>
    private readonly Node _root = new();

    /// <summary>The exception words with the positions of their hyphens.</summary>
    private readonly Dictionary<string, int[]> _exceptions = [];

    /// <summary>The length of the longest pattern.</summary>
    private int _longest;

    /// <summary>Initializes a new instance of the <see cref="HyphenationPatternSet"/> class.</summary>
    /// <param name="minimumLeft">The fewest characters before a hyphen.</param>
    /// <param name="minimumRight">The fewest characters after a hyphen.</param>
    internal HyphenationPatternSet(int minimumLeft, int minimumRight)
    {
        MinimumLeft = Math.Max(1, minimumLeft);
        MinimumRight = Math.Max(1, minimumRight);
    }

    /// <summary>Gets the fewest characters before a hyphen.</summary>
    internal int MinimumLeft { get; }

    /// <summary>Gets the fewest characters after a hyphen.</summary>
    internal int MinimumRight { get; }

    /// <summary>Gets the number of patterns.</summary>
    internal int PatternCount { get; private set; }

    /// <summary>Gets whether a character takes part in the words the hyphenator analyzes.</summary>
    /// <param name="value">The character.</param>
    /// <returns>True for letters and apostrophes.</returns>
    internal static bool IsWordCharacter(char value) => char.IsLetter(value) || value is Apostrophe or RightQuote;

    /// <summary>
    /// Reads the patterns and exceptions of a TeX pattern file. Lines may hold <c>\patterns{...}</c> and <c>\hyphenation{...}</c> blocks;
    /// lines outside a block are patterns, and a word with hyphens is an exception.
    /// </summary>
    /// <param name="reader">The text of the file.</param>
    /// <param name="minimumLeft">The fewest characters before a hyphen.</param>
    /// <param name="minimumRight">The fewest characters after a hyphen.</param>
    /// <returns>The pattern set.</returns>
    internal static HyphenationPatternSet Parse(TextReader reader, int minimumLeft, int minimumRight)
    {
        var set = new HyphenationPatternSet(minimumLeft, minimumRight);
        var inExceptions = false;
        while (reader.ReadLine() is { } line)
        {
            var comment = line.IndexOf(CommentStart, StringComparison.Ordinal);
            inExceptions = set.ParseLine(comment >= 0 ? line[..comment] : line, inExceptions);
        }

        return set;
    }

    /// <summary>Finds the hyphenation opportunities of a word.</summary>
    /// <param name="word">The letters of the word.</param>
    /// <param name="breaks">Receives true at index <c>c</c> when a hyphen may stand before the character <c>c</c>.</param>
    internal void Hyphenate(ReadOnlySpan<char> word, Span<bool> breaks)
    {
        breaks.Clear();
        var count = word.Length;
        if (count < MinimumLeft + MinimumRight)
        {
            return;
        }

        Span<char> lower = count + BoundaryCount <= StackLimit ? stackalloc char[count + BoundaryCount] : new char[count + BoundaryCount];
        lower[0] = WordBoundary;
        for (var index = 0; index < count; index++)
        {
            lower[index + 1] = char.ToLowerInvariant(word[index]);
        }

        lower[count + 1] = WordBoundary;
        if (_exceptions.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(lower.Slice(1, count), out var fixedBreaks))
        {
            MarkExceptionBreaks(fixedBreaks, breaks);
            return;
        }

        Span<byte> levels = lower.Length + 1 <= StackLimit ? stackalloc byte[lower.Length + 1] : new byte[lower.Length + 1];
        levels.Clear();
        ApplyPatterns(lower, levels);
        for (var position = MinimumLeft; position <= count - MinimumRight; position++)
        {
            breaks[position] = (levels[position + 1] & 1) == 1;
        }
    }

    /// <summary>Splits a pattern into its letters and the level before and after each letter.</summary>
    /// <param name="pattern">The pattern, such as <c>a1b2</c>.</param>
    /// <returns>The lower case letters and one more level than letters.</returns>
    private static (string Letters, byte[] Levels) SplitPattern(string pattern)
    {
        var letters = new char[pattern.Length];
        var levels = new byte[pattern.Length + 1];
        var count = 0;
        foreach (var character in pattern)
        {
            if (char.IsAsciiDigit(character))
            {
                levels[count] = (byte)(character - '0');
                continue;
            }

            letters[count] = char.ToLowerInvariant(character);
            count++;
        }

        return (new string(letters, 0, count), levels[..(count + 1)]);
    }

    /// <summary>Splits an exception word into its letters and the positions of its hyphens.</summary>
    /// <param name="entry">The word with hyphens, such as <c>ta-ble</c>.</param>
    /// <param name="positions">Receives the number of letters before each hyphen.</param>
    /// <returns>The lower case letters.</returns>
    private static string GetExceptionWord(string entry, out int[] positions)
    {
        List<int> found = [];
        var letters = new char[entry.Length];
        var count = 0;
        foreach (var character in entry)
        {
            if (character == ExceptionHyphen)
            {
                found.Add(count);
                continue;
            }

            letters[count] = char.ToLowerInvariant(character);
            count++;
        }

        positions = [.. found];
        return new(letters, 0, count);
    }

    /// <summary>Marks the hyphens of an exception word.</summary>
    /// <param name="positions">The number of letters before each hyphen.</param>
    /// <param name="breaks">Receives true where a hyphen stands.</param>
    private static void MarkExceptionBreaks(int[] positions, Span<bool> breaks)
    {
        foreach (var position in positions)
        {
            if (position > 0 && position < breaks.Length)
            {
                breaks[position] = true;
            }
        }
    }

    /// <summary>Raises the levels from a start position to those of a pattern.</summary>
    /// <param name="pattern">The levels of the pattern, or null.</param>
    /// <param name="levels">The levels of the word.</param>
    /// <param name="start">The index of the first letter of the pattern in the word.</param>
    private static void RaiseLevels(byte[]? pattern, Span<byte> levels, int start)
    {
        if (pattern is null)
        {
            return;
        }

        for (var offset = 0; offset < pattern.Length; offset++)
        {
            levels[start + offset] = Math.Max(levels[start + offset], pattern[offset]);
        }
    }

    /// <summary>Reads one line of a pattern file.</summary>
    /// <param name="content">The line without its comment.</param>
    /// <param name="inExceptions">Whether the line is inside a block of exception words.</param>
    /// <returns>Whether the next line is inside a block of exception words.</returns>
    private bool ParseLine(string content, bool inExceptions)
    {
        var text = content.AsSpan().Trim();
        var exceptions = inExceptions;
        if (text.StartsWith(PatternsCommand, StringComparison.Ordinal))
        {
            exceptions = false;
            text = text[PatternsCommand.Length..];
        }
        else if (text.StartsWith(ExceptionsCommand, StringComparison.Ordinal))
        {
            exceptions = true;
            text = text[ExceptionsCommand.Length..];
        }
        else if (text.StartsWith('\\'))
        {
            return exceptions;
        }

        var ended = text.EndsWith(BlockEnd);
        foreach (var range in text.SplitAny(Separators))
        {
            AddToken(text[range].Trim(BlockEnd).Trim(), exceptions);
        }

        return !ended && exceptions;
    }

    /// <summary>Adds a pattern or an exception word.</summary>
    /// <param name="token">The entry.</param>
    /// <param name="exception">Whether the entry is an exception word.</param>
    private void AddToken(ReadOnlySpan<char> token, bool exception)
    {
        if (token.IsEmpty)
        {
            return;
        }

        if (!exception)
        {
            AddPattern(token.ToString());
            return;
        }

        var word = GetExceptionWord(token.ToString(), out var positions);
        _exceptions[word] = positions;
    }

    /// <summary>Adds a pattern to the trie.</summary>
    /// <param name="pattern">The pattern.</param>
    private void AddPattern(string pattern)
    {
        var (letters, levels) = SplitPattern(pattern);
        if (letters.Length == 0)
        {
            return;
        }

        var node = _root;
        foreach (var character in letters)
        {
            node = node.GetOrAdd(character);
        }

        node.Levels = levels;
        _longest = Math.Max(_longest, letters.Length);
        PatternCount++;
    }

    /// <summary>Raises the levels between the letters of a word to those of every pattern that matches it.</summary>
    /// <param name="text">The word with a boundary mark on both sides.</param>
    /// <param name="levels">The levels, one more than characters.</param>
    private void ApplyPatterns(ReadOnlySpan<char> text, Span<byte> levels)
    {
        for (var start = 0; start < text.Length; start++)
        {
            var node = _root;
            var limit = Math.Min(text.Length, start + _longest);
            for (var index = start; index < limit && node.Find(text[index]) is { } next; index++)
            {
                node = next;
                RaiseLevels(node.Levels, levels, start);
            }
        }
    }

    /// <summary>One node of the trie of patterns.</summary>
    private sealed class Node
    {
        /// <summary>The characters of the children, in order.</summary>
        private char[] _keys = [];

        /// <summary>The children, in the order of their characters.</summary>
        private Node[] _children = [];

        /// <summary>Gets or sets the levels of the pattern that ends at this node, one more than its letters.</summary>
        internal byte[]? Levels { get; set; }

        /// <summary>Finds the child for a character.</summary>
        /// <param name="key">The character.</param>
        /// <returns>The child, or null.</returns>
        internal Node? Find(char key)
        {
            var index = Array.BinarySearch(_keys, key);
            return index >= 0 ? _children[index] : null;
        }

        /// <summary>Finds or adds the child for a character.</summary>
        /// <param name="key">The character.</param>
        /// <returns>The child.</returns>
        internal Node GetOrAdd(char key)
        {
            var index = Array.BinarySearch(_keys, key);
            if (index >= 0)
            {
                return _children[index];
            }

            index = ~index;
            Node child = new();
            var keys = new char[_keys.Length + 1];
            var children = new Node[_children.Length + 1];
            Array.Copy(_keys, keys, index);
            Array.Copy(_children, children, index);
            keys[index] = key;
            children[index] = child;
            Array.Copy(_keys, index, keys, index + 1, _keys.Length - index);
            Array.Copy(_children, index, children, index + 1, _children.Length - index);
            _keys = keys;
            _children = children;
            return child;
        }
    }
}
