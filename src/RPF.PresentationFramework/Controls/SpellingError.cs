// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
namespace System.Windows.Controls;

/// <summary>Represents a spelling error in the text of a text editing control.</summary>
/// <remarks>RPF has no native spell-check engine, so instances are never produced by the text controls.</remarks>
public class SpellingError
{
    /// <summary>The suggestions that were supplied when the error was created.</summary>
    private readonly IReadOnlyList<string> _suggestions;

    /// <summary>The action that replaces the misspelled text.</summary>
    private readonly Action<string>? _correct;

    /// <summary>The action that ignores every occurrence of the misspelled text.</summary>
    private readonly Action? _ignoreAll;

    /// <summary>Initializes a new instance of the <see cref="SpellingError"/> class.</summary>
    /// <param name="suggestions">The suggested corrections.</param>
    /// <param name="correct">The action that replaces the misspelled text.</param>
    /// <param name="ignoreAll">The action that ignores every occurrence of the misspelled text.</param>
    internal SpellingError(IReadOnlyList<string> suggestions, Action<string>? correct, Action? ignoreAll)
    {
        _suggestions = suggestions;
        _correct = correct;
        _ignoreAll = ignoreAll;
    }

    /// <summary>Gets a list of suggested spelling corrections.</summary>
    public IEnumerable<string> Suggestions => _suggestions;

    /// <summary>Replaces the misspelled text with a correction.</summary>
    /// <param name="correctedText">The replacement text.</param>
    public void Correct(string correctedText) => _correct?.Invoke(correctedText);

    /// <summary>Ignores every occurrence of the misspelled text.</summary>
    public void IgnoreAll() => _ignoreAll?.Invoke();
}
