// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Shared/MS/Internal/Xaml/Parser/SpecialBracketCharacters.cs.
using System.Text;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>The pairs of bracket characters that a property of a markup extension declares, inside which no character has a meaning except the brackets and the escape.</summary>
internal sealed class BamlBracketCharacters
{
    /// <summary>The opening characters while the pairs are added.</summary>
    private readonly StringBuilder _opening = new();

    /// <summary>The closing characters while the pairs are added.</summary>
    private readonly StringBuilder _closing = new();

    /// <summary>The opening characters.</summary>
    private string _startChars = string.Empty;

    /// <summary>The closing characters, in the order of the opening ones.</summary>
    private string _endChars = string.Empty;

    /// <summary>Adds a pair of brackets.</summary>
    /// <param name="openingBracket">The opening character.</param>
    /// <param name="closingBracket">The closing character.</param>
    internal void Add(char openingBracket, char closingBracket)
    {
        _ = _opening.Append(openingBracket);
        _ = _closing.Append(closingBracket);
    }

    /// <summary>Ends the addition of pairs.</summary>
    internal void EndInit()
    {
        _startChars = _opening.ToString();
        _endChars = _closing.ToString();
    }

    /// <summary>Determines whether a character opens a bracketed value.</summary>
    /// <param name="ch">The character.</param>
    /// <returns>Whether it is an opening bracket.</returns>
    internal bool StartsEscapeSequence(char ch) => _startChars.Contains(ch, StringComparison.Ordinal);

    /// <summary>Determines whether a character closes a bracketed value.</summary>
    /// <param name="ch">The character.</param>
    /// <returns>Whether it is a closing bracket.</returns>
    internal bool EndsEscapeSequence(char ch) => _endChars.Contains(ch, StringComparison.Ordinal);

    /// <summary>Determines whether a closing bracket belongs to an opening one.</summary>
    /// <param name="start">The opening bracket.</param>
    /// <param name="end">The closing bracket.</param>
    /// <returns>Whether they are a pair.</returns>
    internal bool Match(char start, char end) => _endChars.IndexOf(end) == _startChars.IndexOf(start);
}

#nullable restore annotations
