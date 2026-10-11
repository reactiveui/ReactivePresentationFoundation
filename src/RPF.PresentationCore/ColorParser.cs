// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ordinary-color parsing and unquoted token scanning adapted from .NET WPF v10.0.13.
// Licensed to the .NET Foundation under the MIT license.
using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Windows.Markup;
using System.Windows.Navigation;

namespace System.Windows.Media;

/// <summary>Parses named, numeric, and profile-backed colors.</summary>
internal static class ColorParser
{
    /// <summary>The canonical English invalid-color diagnostic.</summary>
    private const string IllegalToken = "Token is not valid.";

    /// <summary>The exact prefix identifying linear-channel text.</summary>
    private const string ScRgbPrefix = "sc#";

    /// <summary>The case-insensitive profile-color prefix, including its literal space.</summary>
    private const string ContextPrefix = "ContextColor ";

    /// <summary>The number of RGB channels.</summary>
    private const int RgbChannels = 3;

    /// <summary>The number of ARGB channels.</summary>
    private const int ArgbChannels = 4;

    /// <summary>The length of a short RGB string, including its prefix.</summary>
    private const int ShortRgbLength = 4;

    /// <summary>The length of a short ARGB string, including its prefix.</summary>
    private const int ShortArgbLength = 5;

    /// <summary>The length of a full RGB string, including its prefix.</summary>
    private const int FullRgbLength = 7;

    /// <summary>The length of a full ARGB string, including its prefix.</summary>
    private const int FullArgbLength = 9;

    /// <summary>The number of nibbles per byte.</summary>
    private const int ByteDigits = 2;

    /// <summary>The hexadecimal radix.</summary>
    private const int HexRadix = 16;

    /// <summary>The multiplier that duplicates a short hexadecimal nibble.</summary>
    private const int NibbleExpansion = 17;

    /// <summary>The value of the first alphabetic hexadecimal digit.</summary>
    private const int AlphabeticDigit = 10;

    /// <summary>The alpha of opaque linear colors.</summary>
    private const float OpaqueAlpha = 1.0F;

    /// <summary>Parses trimmed named, hexadecimal, or linear-channel text.</summary>
    /// <param name="text">Non-null input supplied by the converter.</param>
    /// <param name="provider">The numeric provider, or null for the current culture.</param>
    /// <param name="context">The converter context used to resolve a profile URI.</param>
    /// <returns>A color with the factory's synchronized byte and linear channels.</returns>
    internal static Color Parse(string text, IFormatProvider? provider, ITypeDescriptorContext? context = null)
    {
        var trimmed = text.Trim();
        if (trimmed.StartsWith('#'))
        {
            return ParseHex(trimmed);
        }

        if (trimmed.StartsWith(ContextPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return ParseContextColor(trimmed, provider, context);
        }

        if (trimmed.StartsWith(ScRgbPrefix, StringComparison.Ordinal))
        {
            return ParseScRgb(trimmed[ScRgbPrefix.Length..], provider);
        }

        return GeneratedNamedColor.TryParse(trimmed, out var named)
            ? named
            : throw new FormatException(IllegalToken);
    }

    /// <summary>Parses the profile URI, alpha, and profile channel values.</summary>
    /// <param name="text">The trimmed color text with its profile prefix.</param>
    /// <param name="provider">The numeric provider.</param>
    /// <param name="context">The converter context used for relative profile URIs.</param>
    /// <returns>The profile-backed color.</returns>
    private static Color ParseContextColor(string text, IFormatProvider? provider, ITypeDescriptorContext? context)
    {
        var remaining = text[ContextPrefix.Length..].Trim();
        var parts = remaining.Split(' ');
        if (parts.Length < 2)
        {
            throw new FormatException(IllegalToken);
        }

        var channelText = remaining[parts[0].Length..];
        var tokens = new Tokens(channelText, provider);

        // WPF counts commas and spaces even when the culture uses a comma decimal separator.
        var tokenCount = channelText.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries).Length;
        var alpha = Convert.ToSingle(tokens.NextRequired(), provider);
        var values = new float[tokenCount - 1];
        for (var index = 0; index < values.Length; index++)
        {
            values[index] = Convert.ToSingle(tokens.NextRequired(), provider);
        }

        var profileUri = new Uri(parts[0], UriKind.RelativeOrAbsolute);
        if (!profileUri.IsAbsoluteUri && context is not null && (IUriContext?)context.GetService(typeof(IUriContext)) is { } uriContext)
        {
            var baseUri = uriContext.BaseUri ?? BaseUriHelper.BaseUri;
            if (!baseUri.IsAbsoluteUri)
            {
                baseUri = new(BaseUriHelper.BaseUri, baseUri);
            }

            profileUri = new(baseUri, profileUri);
        }

        return Color.FromAValues(alpha, values, profileUri);
    }

    /// <summary>Decodes the four canonical hexadecimal lengths through the byte-origin factory.</summary>
    /// <param name="text">Text beginning with a hash.</param>
    /// <returns>The decoded color.</returns>
    private static Color ParseHex(string text)
    {
        var digits = text.Length switch
        {
            ShortRgbLength or ShortArgbLength => 1,
            FullRgbLength or FullArgbLength => ByteDigits,
            _ => throw new FormatException(IllegalToken),
        };
        var index = 1;
        var alpha = text.Length is ShortArgbLength or FullArgbLength
            ? ReadHexByte(text, ref index, digits)
            : byte.MaxValue;
        var red = ReadHexByte(text, ref index, digits);
        var green = ReadHexByte(text, ref index, digits);
        var blue = ReadHexByte(text, ref index, digits);
        return Color.FromArgb(alpha, red, green, blue);
    }

    /// <summary>Reads a full byte or expands one short-form nibble.</summary>
    /// <param name="text">The validated-length hexadecimal text.</param>
    /// <param name="index">The next digit position, advanced on return.</param>
    /// <param name="digits">One or two digits per channel.</param>
    /// <returns>The channel byte.</returns>
    private static byte ReadHexByte(string text, ref int index, int digits)
    {
        var firstIndex = index;
        index++;
        var first = ReadHexDigit(text[firstIndex]);
        if (digits == 1)
        {
            return (byte)(first * NibbleExpansion);
        }

        var secondIndex = index;
        index++;
        var second = ReadHexDigit(text[secondIndex]);
        return (byte)((first * HexRadix) + second);
    }

    /// <summary>Accepts only ASCII hexadecimal digits.</summary>
    /// <param name="value">The digit character.</param>
    /// <returns>The nibble value.</returns>
    private static int ReadHexDigit(char value) => value switch
    {
        >= '0' and <= '9' => value - '0',
        >= 'a' and <= 'f' => value - 'a' + AlphabeticDigit,
        >= 'A' and <= 'F' => value - 'A' + AlphabeticDigit,
        _ => throw new FormatException(IllegalToken),
    };

    /// <summary>Parses three RGB or four ARGB single-precision channels.</summary>
    /// <param name="text">The original substring after the linear prefix.</param>
    /// <param name="provider">The numeric provider.</param>
    /// <returns>A linear-origin color, preserving factory precision and clamping.</returns>
    private static Color ParseScRgb(string text, IFormatProvider? provider)
    {
        var tokens = new Tokens(text, provider);
        var values = new float[ArgbChannels];
        for (var index = 0; index < RgbChannels; index++)
        {
            values[index] = Convert.ToSingle(tokens.NextRequired(), provider);
        }

        if (!tokens.Next())
        {
            return Color.FromScRgb(OpaqueAlpha, values[0], values[1], values[2]);
        }

        values[RgbChannels] = Convert.ToSingle(tokens.Current, provider);
        if (tokens.Next())
        {
            throw new FormatException(IllegalToken);
        }

        return Color.FromScRgb(values[0], values[1], values[2], values[3]);
    }

    /// <summary>Implements only the canonical unquoted numeric-token path.</summary>
    private sealed class Tokens
    {
        /// <summary>The canonical English empty-token diagnostic format.</summary>
        private static readonly CompositeFormat EmptyToken = CompositeFormat.Parse("Empty token encountered at position {0} while parsing '{1}'.");

        /// <summary>The canonical English required-token diagnostic format.</summary>
        private static readonly CompositeFormat PrematureEnd = CompositeFormat.Parse("Premature string termination encountered while parsing '{0}'.");

        /// <summary>The original substring retained for exception diagnostics.</summary>
        private readonly string _text;

        /// <summary>The separator chosen from the provider's decimal separator.</summary>
        private readonly char _separator;

        /// <summary>The next unread character position.</summary>
        private int _position;

        /// <summary>The start of the last scanned token.</summary>
        private int _start;

        /// <summary>The length of the last scanned token.</summary>
        private int _length;

        /// <summary>Initializes a new instance of the <see cref="Tokens"/> class.</summary>
        /// <param name="text">The original channel substring.</param>
        /// <param name="provider">The numeric provider.</param>
        internal Tokens(string text, IFormatProvider? provider)
        {
            _text = text;
            var decimalSeparator = NumberFormatInfo.GetInstance(provider).NumberDecimalSeparator;
            _separator = decimalSeparator.Length > 0 && decimalSeparator[0] == ',' ? ';' : ',';
            SkipWhitespace();
        }

        /// <summary>Gets the exact current numeric token.</summary>
        internal string Current => _text.Substring(_start, _length);

        /// <summary>Requires another token, retaining canonical exhaustion behavior.</summary>
        /// <returns>The exact next token.</returns>
        internal string NextRequired() => Next()
            ? Current
            : throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture, PrematureEnd, _text));

        /// <summary>Scans a token and its following separators before returning.</summary>
        /// <returns>Whether a token was found.</returns>
        internal bool Next()
        {
            if (_position >= _text.Length)
            {
                return false;
            }

            _start = _position;
            while (_position < _text.Length && !char.IsWhiteSpace(_text[_position]) && _text[_position] != _separator)
            {
                _position++;
            }

            _length = _position - _start;
            ScanSeparators();
            if (_length != 0)
            {
                return true;
            }

            throw CreateEmptyException();
        }

        /// <summary>Skips initial Unicode whitespace without consuming numeric separators.</summary>
        private void SkipWhitespace()
        {
            while (_position < _text.Length && char.IsWhiteSpace(_text[_position]))
            {
                _position++;
            }
        }

        /// <summary>Consumes whitespace and at most one separator, rejecting empty trailing tokens.</summary>
        private void ScanSeparators()
        {
            var separators = 0;
            while (_position < _text.Length)
            {
                if (_text[_position] == _separator)
                {
                    _position++;
                    separators++;
                    if (separators > 1)
                    {
                        throw CreateEmptyException();
                    }
                }
                else if (char.IsWhiteSpace(_text[_position]))
                {
                    _position++;
                }
                else
                {
                    break;
                }
            }

            if (separators == 0 || _position < _text.Length)
            {
                return;
            }

            throw CreateEmptyException();
        }

        /// <summary>Creates the canonical position-bearing empty-token diagnostic.</summary>
        /// <returns>The exception for the current empty-token position.</returns>
        private InvalidOperationException CreateEmptyException() =>
            new(string.Format(CultureInfo.CurrentCulture, EmptyToken, _position, _text));
    }
}
