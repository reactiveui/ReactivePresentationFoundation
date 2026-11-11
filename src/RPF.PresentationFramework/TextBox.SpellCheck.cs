// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Spell-check surface of the plain text box.</summary>
public partial class TextBox
{
    /// <summary>The lazily created spell-check settings.</summary>
    private SpellCheck? _spellCheck;

    /// <summary>Gets the spell-check settings of the text box.</summary>
    public SpellCheck SpellCheck => _spellCheck ??= new(this);

    /// <summary>Gets the spelling error at a character index.</summary>
    /// <param name="charIndex">The zero-based character index.</param>
    /// <returns>Always null because RPF has no native spell-check engine.</returns>
    public SpellingError? GetSpellingError(int charIndex)
    {
        ValidateSpellingIndex(charIndex);
        return null;
    }

    /// <summary>Gets the length of the spelling error at a character index.</summary>
    /// <param name="charIndex">The zero-based character index.</param>
    /// <returns>Always zero because RPF has no native spell-check engine.</returns>
    public int GetSpellingErrorLength(int charIndex)
    {
        ValidateSpellingIndex(charIndex);
        return 0;
    }

    /// <summary>Gets the start of the spelling error at a character index.</summary>
    /// <param name="charIndex">The zero-based character index.</param>
    /// <returns>Always -1 because RPF has no native spell-check engine.</returns>
    public int GetSpellingErrorStart(int charIndex)
    {
        ValidateSpellingIndex(charIndex);
        return -1;
    }

    /// <summary>Gets the index of the next spelling error from a character index.</summary>
    /// <param name="charIndex">The zero-based character index to search from.</param>
    /// <param name="direction">The direction to search in.</param>
    /// <returns>Always -1 because RPF has no native spell-check engine.</returns>
    public int GetNextSpellingErrorCharacterIndex(int charIndex, LogicalDirection direction)
    {
        ValidateSpellingIndex(charIndex);
        return -1;
    }

    /// <summary>Checks that a character index lies within the text.</summary>
    /// <param name="charIndex">The index to check.</param>
    private void ValidateSpellingIndex(int charIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(charIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(charIndex, Text.Length);
    }
}
