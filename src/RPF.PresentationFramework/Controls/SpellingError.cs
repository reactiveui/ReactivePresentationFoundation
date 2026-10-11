// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Windows.Controls.Primitives;
using RPF.Presentation.Spelling;

namespace System.Windows.Controls;

/// <summary>Represents a spelling error in the text of a text editing control.</summary>
public class SpellingError
{
    /// <summary>The control that holds the misspelled text.</summary>
    private readonly TextBoxBase _owner;

    /// <summary>The session that found the error.</summary>
    private readonly SpellCheckSession _session;

    /// <summary>The misspelled word.</summary>
    private readonly string _word;

    /// <summary>Initializes a new instance of the <see cref="SpellingError"/> class.</summary>
    /// <param name="owner">The control that holds the misspelled text.</param>
    /// <param name="session">The session that found the error.</param>
    /// <param name="span">The place of the misspelled word.</param>
    internal SpellingError(TextBoxBase owner, SpellCheckSession session, SpellingErrorSpan span)
    {
        _owner = owner;
        _session = session;
        Start = span.Start;
        Length = span.Length;
        _word = session.Text.Substring(span.Start, span.Length);
    }

    /// <summary>Gets a list of suggested spelling corrections.</summary>
    public IEnumerable<string> Suggestions => _session.Engine.Suggest(_session.LanguageAt(Start), _word);

    /// <summary>Gets the UTF-16 offset of the first character of the misspelled word when the error was created.</summary>
    internal int Start { get; }

    /// <summary>Gets the length of the misspelled word.</summary>
    internal int Length { get; }

    /// <summary>Replaces the misspelled text with a correction.</summary>
    /// <param name="correctedText">The replacement text; null is taken as an empty text, as <c>TextBox.Text</c> does.</param>
    public void Correct(string correctedText)
    {
        if (Resolve() is not { } current)
        {
            return;
        }

        _owner.ReplaceSpellText(current.Start, current.Length, correctedText ?? string.Empty);
    }

    /// <summary>Ignores every occurrence of the misspelled text.</summary>
    public void IgnoreAll() => _session.IgnoreWord(_word);

    /// <summary>Finds the place of the misspelled word in the text as it is now.</summary>
    /// <returns>The place, or null when the word is not misspelled any more.</returns>
    private SpellingErrorSpan? Resolve() =>
        _session.GetErrorAt(Start) is { } span && string.Equals(_session.Text.Substring(span.Start, span.Length), _word, StringComparison.Ordinal) ? span : null;
}
