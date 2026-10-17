// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Media.Converters;

/// <summary>Implements the unquoted, ASCII-space-separated WPF list tokenizer.</summary>
internal sealed class IListConverterTokens
{
    /// <summary>The complete source used in diagnostics.</summary>
    private readonly string _source;

    /// <summary>The index of the next unread character.</summary>
    private int _index;

    /// <summary>Initializes a new instance of the <see cref="IListConverterTokens"/> class.</summary>
    /// <param name="source">The list text.</param>
    internal IListConverterTokens(string source)
    {
        _source = source;
        while (_index < _source.Length && char.IsWhiteSpace(_source[_index]))
        {
            _index++;
        }
    }

    /// <summary>Reads a token and validates the following separators before returning it.</summary>
    /// <param name="token">The next token, or an empty string at the end.</param>
    /// <returns>Whether a token was present.</returns>
    internal bool Next(out string token)
    {
        token = string.Empty;
        if (_index >= _source.Length)
        {
            return false;
        }

        var start = _index;
        while (_index < _source.Length && !char.IsWhiteSpace(_source[_index]))
        {
            _index++;
        }

        token = _source.Substring(start, _index - start);
        var separators = 0;
        while (_index < _source.Length)
        {
            var current = _source[_index];
            if (current == ' ')
            {
                _index++;
                separators++;
                if (separators > 1)
                {
                    throw EmptyToken();
                }
            }
            else if (char.IsWhiteSpace(current))
            {
                _index++;
            }
            else
            {
                break;
            }
        }

        return separators > 0 && _index >= _source.Length ? throw EmptyToken() : true;
    }

    /// <summary>Creates the canonical localized error at the current scan position.</summary>
    /// <returns>The empty-token error.</returns>
    private InvalidOperationException EmptyToken() => new(string.Format(
        CultureInfo.CurrentCulture,
        BaseIListConverter.Resources.GetString("TokenizerHelperEmptyToken", CultureInfo.CurrentUICulture)!,
        _index,
        _source));
}
