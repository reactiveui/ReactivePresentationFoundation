// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from WPF v10.0.0 TokenizerHelper's unquoted required-token path.
#nullable disable
using System.Globalization;

namespace System.Windows.Media.Animation;

/// <summary>Reads the four required unquoted spline components using WPF separator rules.</summary>
internal sealed class KeySplineTokens
{
    /// <summary>Stores the source text being tokenized.</summary>
    private readonly string _text;

    /// <summary>Stores the culture-specific numeric list separator.</summary>
    private readonly char _separator;

    /// <summary>Stores the position of the next character to inspect.</summary>
    private int _index;

    /// <summary>Initializes a new instance of the <see cref="KeySplineTokens"/> class.</summary>
    /// <param name="text">The source text to tokenize.</param>
    /// <param name="provider">The provider that determines the numeric list separator.</param>
    internal KeySplineTokens(string text, IFormatProvider provider)
    {
        _text = text ?? string.Empty;
        _separator = GetNumericListSeparator(provider);
        while (_index < _text.Length && char.IsWhiteSpace(_text[_index]))
        {
            _index++;
        }
    }

    /// <summary>Gets the numeric list separator for a format provider.</summary>
    /// <param name="provider">The provider that determines the decimal separator.</param>
    /// <returns>The separator used between numeric components.</returns>
    internal static char GetNumericListSeparator(IFormatProvider provider) =>
        NumberFormatInfo.GetInstance(provider).NumberDecimalSeparator[0] == ',' ? ';' : ',';

    /// <summary>Reads the next required component and consumes its following separators.</summary>
    /// <returns>The text of the next required component.</returns>
    internal string NextTokenRequired()
    {
        if (_index >= _text.Length)
        {
            throw new InvalidOperationException(KeySplineResources.TokenError("TokenizerHelperPrematureStringTermination", _text));
        }

        var start = _index;
        while (_index < _text.Length && !char.IsWhiteSpace(_text[_index]) && _text[_index] != _separator)
        {
            _index++;
        }

        var token = _text[start.._index];
        var separators = ConsumeSeparators();
        if (token.Length == 0 || (separators != 0 && _index == _text.Length))
        {
            throw EmptyToken();
        }

        return token;
    }

    /// <summary>Consumes whitespace and at most one numeric list separator.</summary>
    /// <returns>The number of numeric list separators consumed.</returns>
    private int ConsumeSeparators()
    {
        var separators = 0;
        while (_index < _text.Length)
        {
            if (_text[_index] == _separator)
            {
                _index++;
                separators++;
                if (separators > 1)
                {
                    throw EmptyToken();
                }
            }
            else if (char.IsWhiteSpace(_text[_index]))
            {
                _index++;
            }
            else
            {
                break;
            }
        }

        return separators;
    }

    /// <summary>Creates the diagnostic for an empty numeric component.</summary>
    /// <returns>The localized empty-component exception.</returns>
    private InvalidOperationException EmptyToken() =>
        new(KeySplineResources.TokenError("TokenizerHelperEmptyToken", _index, _text));
}
