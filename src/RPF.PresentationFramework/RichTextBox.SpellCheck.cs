// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Spell-check surface of the rich text box.</summary>
public partial class RichTextBox
{
    /// <summary>The lazily created spell-check settings.</summary>
    private SpellCheck? _spellCheck;

    /// <summary>Gets the spell-check settings of the rich text box.</summary>
    public SpellCheck SpellCheck => _spellCheck ??= new(this);

    /// <summary>Gets the spelling error at a position.</summary>
    /// <param name="position">The position to inspect.</param>
    /// <returns>Always null because RPF has no native spell-check engine.</returns>
    public SpellingError? GetSpellingError(TextPointer position)
    {
        ArgumentNullException.ThrowIfNull(position);
        return null;
    }

    /// <summary>Gets the range of the spelling error at a position.</summary>
    /// <param name="position">The position to inspect.</param>
    /// <returns>Always null because RPF has no native spell-check engine.</returns>
    public TextRange? GetSpellingErrorRange(TextPointer position) => GetSpellingError(position) is null ? null : new TextRange(position, position);

    /// <summary>Gets the position of the next spelling error from a position.</summary>
    /// <param name="position">The position to search from.</param>
    /// <param name="direction">The direction to search in.</param>
    /// <returns>Always null because RPF has no native spell-check engine.</returns>
    public TextPointer? GetNextSpellingErrorPosition(TextPointer position, LogicalDirection direction)
    {
        ArgumentNullException.ThrowIfNull(position);
        return null;
    }
}
