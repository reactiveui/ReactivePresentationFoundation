// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Text;

namespace MS.Internal;

/// <summary>
/// Parses and validates a content-type string as RFC 2616 media-type, and compares its type and subtype, as WPF's internal content type does.
/// Linear white space is not allowed between the type and subtype, nor between a parameter name and its value.
/// </summary>
internal sealed class ContentType
{
    /// <summary>The character that delimits a quoted-string parameter value.</summary>
    private const char QuoteCharacter = '"';

    /// <summary>The number of quote characters that delimit a quoted-string parameter value.</summary>
    private const int QuotedStringDelimiterCount = 2;

    /// <summary>The separator between a type or parameter and the next parameter.</summary>
    private const char SemicolonSeparator = ';';

    /// <summary>The separator between a parameter name and its value.</summary>
    private const char EqualSeparator = '=';

    /// <summary>The symbols, other than ASCII letters and digits, that a token may contain.</summary>
    private const string AllowedCharacters = "!#$%&'*+-.^_`|~";

    /// <summary>The number of ASCII letters.</summary>
    private const int AsciiLetterCount = 26;

    /// <summary>The number of ASCII decimal digits.</summary>
    private const int DecimalDigitCount = 10;

    /// <summary>The linear white space characters: space, line feed, carriage return and horizontal tab.</summary>
    private static readonly char[] _linearWhiteSpaceChars = [' ', '\n', '\r', '\t'];

    /// <summary>The string that was passed to the constructor, kept so that OriginalString returns it.</summary>
    private readonly string _originalString;

    /// <summary>Whether the constructor has completed.</summary>
    private readonly bool _isInitialized;

    /// <summary>The normalized string, built on first use by <see cref="ToString"/>.</summary>
    private string? _contentType;

    /// <summary>The type component, such as "text" for "text/xml".</summary>
    private string _type = string.Empty;

    /// <summary>The subtype component, such as "xml" for "text/xml".</summary>
    private string _subType = string.Empty;

    /// <summary>The parameter names and values, in the order they were given. Created on first use.</summary>
    private Dictionary<string, string>? _parameterDictionary;

    /// <summary>Initializes a new instance of the <see cref="ContentType"/> class by parsing and validating the content-type string.</summary>
    /// <param name="contentType">The content-type string. An empty string is valid and means that the content type is absent.</param>
    /// <exception cref="ArgumentNullException">The content-type string is null.</exception>
    /// <exception cref="ArgumentException">The string has leading or trailing linear white space, a bare carriage return, or invalid syntax.</exception>
    internal ContentType(string contentType)
    {
        ArgumentNullException.ThrowIfNull(contentType);

        if (contentType.Length == 0)
        {
            _contentType = string.Empty;
        }
        else
        {
            if (IsLinearWhiteSpaceChar(contentType[0]) || IsLinearWhiteSpaceChar(contentType[^1]))
            {
                throw new ArgumentException(ContentTypeMessages.ContentTypeCannotHaveLeadingTrailingLWS);
            }

            ValidateCarriageReturns(contentType);

            int semiColonIndex = contentType.IndexOf(SemicolonSeparator);

            if (semiColonIndex == -1)
            {
                ParseTypeAndSubType(contentType);
            }
            else
            {
                ParseTypeAndSubType(contentType.AsSpan(0, semiColonIndex));
                ParseParameterAndValue(contentType.AsSpan(semiColonIndex));
            }
        }

        _originalString = contentType;
        _isInitialized = true;
    }

    /// <summary>Gets a content type that is empty. It stands for a missing or unknown content type.</summary>
    internal static ContentType Empty { get; } = new(string.Empty);

    /// <summary>Gets the type component, such as "text" for "text/xml".</summary>
    internal string TypeComponent => _type;

    /// <summary>Gets the subtype component, such as "xml" for "text/xml".</summary>
    internal string SubTypeComponent => _subType;

    /// <summary>Gets an enumerator over the parameter and value pairs, in the order they were given.</summary>
    internal Dictionary<string, string>.Enumerator ParameterValuePairs => EnsureParameterDictionary().GetEnumerator();

    /// <summary>Gets the string that was passed to the constructor.</summary>
    internal string OriginalString => _originalString;

    /// <summary>Returns the normalized content-type string. Each parameter is written as " ; name=value", as WPF does.</summary>
    /// <returns>The normalized string.</returns>
    public override string ToString()
    {
        if (_contentType is null)
        {
            // The constructor sets _isInitialized last, so an incomplete instance has no string form.
            if (!_isInitialized)
            {
                return string.Empty;
            }

            Debug.Assert(!string.IsNullOrEmpty(_type) || !string.IsNullOrEmpty(_subType), "A parsed content type has a type or a subtype.");

            var stringBuilder = new StringBuilder(_type).Append('/').Append(_subType);

            if (_parameterDictionary is { Count: > 0 })
            {
                foreach (string parameterKey in _parameterDictionary.Keys)
                {
                    _ = stringBuilder.Append(" ; ").Append(parameterKey).Append(EqualSeparator).Append(_parameterDictionary[parameterKey]);
                }
            }

            _contentType = stringBuilder.ToString();
        }

        return _contentType;
    }

    /// <summary>Compares the type and subtype with another content type, ignoring ASCII case. Parameters are not allowed on either one.</summary>
    /// <param name="contentType">The content type to compare with.</param>
    /// <returns><see langword="true"/> when the type and subtype are equal and neither content type has parameters; otherwise <see langword="false"/>.</returns>
    internal bool AreTypeAndSubTypeEqual(ContentType? contentType) => AreTypeAndSubTypeEqual(contentType, false);

    /// <summary>Compares the type and subtype with another content type, ignoring ASCII case. Parameters are not compared.</summary>
    /// <param name="contentType">The content type to compare with.</param>
    /// <param name="allowParameterValuePairs">When <see langword="false"/>, a content type that has parameters is never equal.</param>
    /// <returns><see langword="true"/> when the type and subtype are equal; otherwise <see langword="false"/>.</returns>
    internal bool AreTypeAndSubTypeEqual(ContentType? contentType, bool allowParameterValuePairs)
    {
        bool result = false;

        if (contentType is not null)
        {
            if (!allowParameterValuePairs)
            {
                if (_parameterDictionary is { Count: > 0 })
                {
                    return false;
                }

                var contentTypeEnumerator = contentType.ParameterValuePairs;
                if (contentTypeEnumerator.MoveNext())
                {
                    return false;
                }
            }

            // The type and subtype only contain ASCII letters, digits and the allowed symbols,
            // so the ordinal case-insensitive comparison is safe.
            result = string.Equals(_type, contentType.TypeComponent, StringComparison.OrdinalIgnoreCase) &&
                     string.Equals(_subType, contentType.SubTypeComponent, StringComparison.OrdinalIgnoreCase);
        }

        return result;
    }

    /// <summary>Checks that every carriage return is accompanied by a line feed.</summary>
    /// <param name="contentType">The content-type string, which has no leading or trailing linear white space.</param>
    /// <exception cref="ArgumentException">A carriage return has no adjacent line feed.</exception>
    private static void ValidateCarriageReturns(string contentType)
    {
        Debug.Assert(!IsLinearWhiteSpaceChar(contentType[0]) && !IsLinearWhiteSpaceChar(contentType[^1]), "The first and last characters are not linear white space.");

        // The first and last characters are not white space, so both neighbours of a carriage return exist.
        int index = contentType.IndexOf('\r');

        while (index != -1)
        {
            if (contentType[index - 1] == '\n' || contentType[index + 1] == '\n')
            {
                index = contentType.IndexOf('\r', index + 1);
            }
            else
            {
                throw new ArgumentException(ContentTypeMessages.InvalidLinearWhiteSpaceCharacter);
            }
        }
    }

    /// <summary>Checks that a token is not empty and contains only ASCII letters, digits and the allowed symbols.</summary>
    /// <param name="token">The token to check.</param>
    /// <returns>The token.</returns>
    /// <exception cref="ArgumentException">The token is empty or has a character that is not allowed.</exception>
    private static string ValidateToken(string token)
    {
        if (token.Length == 0)
        {
            throw new ArgumentException(ContentTypeMessages.InvalidToken);
        }

        foreach (char character in token)
        {
            if (!IsAsciiLetterOrDigit(character) && !IsAllowedCharacter(character))
            {
                throw new ArgumentException(ContentTypeMessages.InvalidToken);
            }
        }

        return token;
    }

    /// <summary>Checks that a parameter value is either a valid token or a valid quoted string.</summary>
    /// <param name="parameterValue">The parameter value to check.</param>
    /// <returns>The parameter value.</returns>
    /// <exception cref="ArgumentException">The value is empty or is not valid.</exception>
    private static string ValidateQuotedStringOrToken(string parameterValue)
    {
        if (parameterValue.Length == 0)
        {
            throw new ArgumentException(ContentTypeMessages.InvalidParameterValue);
        }

        if (parameterValue.Length >= QuotedStringDelimiterCount &&
            parameterValue[0] == QuoteCharacter &&
            parameterValue[^1] == QuoteCharacter)
        {
            ValidateQuotedText(parameterValue.AsSpan(1, parameterValue.Length - QuotedStringDelimiterCount));
        }
        else
        {
            _ = ValidateToken(parameterValue);
        }

        return parameterValue;
    }

    /// <summary>Checks the text between the quotes of a quoted string.</summary>
    /// <param name="quotedText">The text between the quotes. It may be empty.</param>
    /// <exception cref="ArgumentException">The text has a control character, a character of 0xFF or above, or an unescaped quote.</exception>
    private static void ValidateQuotedText(ReadOnlySpan<char> quotedText)
    {
        for (int i = 0; i < quotedText.Length; i++)
        {
            char character = quotedText[i];

            if (IsLinearWhiteSpaceChar(character))
            {
                continue;
            }

            if (character <= ' ' || character >= 0xFF)
            {
                throw new ArgumentException(ContentTypeMessages.InvalidParameterValue);
            }

            if (character == QuoteCharacter && (i == 0 || quotedText[i - 1] != '\\'))
            {
                throw new ArgumentException(ContentTypeMessages.InvalidParameterValue);
            }
        }
    }

    /// <summary>Returns the length of the parameter value that starts at the given index.</summary>
    /// <param name="s">The substring that holds the parameter value.</param>
    /// <param name="startIndex">The index of the first character of the value.</param>
    /// <returns>The number of characters in the value, including its quotes if it is a quoted string.</returns>
    /// <exception cref="ArgumentException">A quoted string is not closed.</exception>
    private static int GetLengthOfParameterValue(ReadOnlySpan<char> s, int startIndex) =>
        s[startIndex] == QuoteCharacter
            ? GetLengthOfQuotedParameterValue(s, startIndex)
            : GetLengthOfTokenParameterValue(s, startIndex);

    /// <summary>Returns the length of a token value. The token ends at the next semicolon, or at linear white space before it.</summary>
    /// <param name="s">The substring that holds the parameter value.</param>
    /// <param name="startIndex">The index of the first character of the value.</param>
    /// <returns>The number of characters in the token.</returns>
    private static int GetLengthOfTokenParameterValue(ReadOnlySpan<char> s, int startIndex)
    {
        ReadOnlySpan<char> value = s.Slice(startIndex);
        int semicolonIndex = value.IndexOf(SemicolonSeparator);

        // Without a semicolon, the rest of the string is the value.
        if (semicolonIndex == -1)
        {
            return value.Length;
        }

        int lwsIndex = value.IndexOfAny(_linearWhiteSpaceChars);
        return lwsIndex != -1 && lwsIndex < semicolonIndex ? lwsIndex : semicolonIndex;
    }

    /// <summary>Returns the length of a quoted string, including its quotes. The string ends at the next quote that is not escaped by a backslash.</summary>
    /// <param name="s">The substring that holds the parameter value.</param>
    /// <param name="startIndex">The index of the opening quote.</param>
    /// <returns>The number of characters in the quoted string, including both quotes.</returns>
    /// <exception cref="ArgumentException">The quoted string is not closed.</exception>
    private static int GetLengthOfQuotedParameterValue(ReadOnlySpan<char> s, int startIndex)
    {
        int searchStart = startIndex + 1;

        while (true)
        {
            // The index from the slice is relative to searchStart.
            int closingQuote = s.Slice(searchStart).IndexOf(QuoteCharacter);

            if (closingQuote == -1)
            {
                throw new ArgumentException(ContentTypeMessages.InvalidParameterValue);
            }

            int quoteIndex = searchStart + closingQuote;

            if (s[quoteIndex - 1] != '\\')
            {
                return quoteIndex + 1 - startIndex;
            }

            searchStart = quoteIndex + 1;
        }
    }

    /// <summary>Returns whether a character is one of the symbols that a token may contain.</summary>
    /// <param name="character">The character to check.</param>
    /// <returns><see langword="true"/> when the character is allowed; otherwise <see langword="false"/>.</returns>
    private static bool IsAllowedCharacter(char character) => AllowedCharacters.Contains(character);

    /// <summary>Returns whether a character is an ASCII letter or digit.</summary>
    /// <param name="character">The character to check.</param>
    /// <returns><see langword="true"/> when the character is an ASCII letter or digit; otherwise <see langword="false"/>.</returns>
    private static bool IsAsciiLetterOrDigit(char character) =>
        ((((uint)character - 'A') & ~0x20U) < AsciiLetterCount) ||
        (((uint)character - '0') < DecimalDigitCount);

    /// <summary>Returns whether a character is space, line feed, carriage return or horizontal tab.</summary>
    /// <param name="ch">The character to check.</param>
    /// <returns><see langword="true"/> when the character is linear white space; otherwise <see langword="false"/>.</returns>
    private static bool IsLinearWhiteSpaceChar(char ch) => ch is ' ' or '\n' or '\r' or '\t';

    /// <summary>Parses and validates the type and subtype tokens.</summary>
    /// <param name="typeAndSubType">The substring that holds the type and subtype.</param>
    /// <exception cref="ArgumentException">The substring does not have exactly one slash, or a token is not valid.</exception>
    private void ParseTypeAndSubType(ReadOnlySpan<char> typeAndSubType)
    {
        // Linear white space is allowed before the semicolon, so trailing white space is removed here.
        typeAndSubType = typeAndSubType.TrimEnd(_linearWhiteSpaceChars);

        int forwardSlashPos = typeAndSubType.IndexOf('/');
        if (forwardSlashPos < 0 || typeAndSubType.Slice(forwardSlashPos + 1).IndexOf('/') >= 0)
        {
            throw new ArgumentException(ContentTypeMessages.InvalidTypeSubType);
        }

        _type = ValidateToken(typeAndSubType.Slice(0, forwardSlashPos).ToString());
        _subType = ValidateToken(typeAndSubType.Slice(forwardSlashPos + 1).ToString());
    }

    /// <summary>Parses the parameter=value pairs, each of which starts with a semicolon.</summary>
    /// <param name="parameterAndValue">The substring that starts at the first semicolon.</param>
    /// <exception cref="ArgumentException">A pair is malformed, is not separated by a semicolon, or has an invalid name or value.</exception>
    private void ParseParameterAndValue(ReadOnlySpan<char> parameterAndValue)
    {
        while (!parameterAndValue.IsEmpty)
        {
            // The first character is a semicolon, and later pairs must also start with one.
            if (parameterAndValue[0] != SemicolonSeparator)
            {
                throw new ArgumentException(ContentTypeMessages.ExpectingSemicolon);
            }

            // A lone semicolon has no pair. Trailing linear white space was rejected by the constructor.
            if (parameterAndValue.Length == 1)
            {
                throw new ArgumentException(ContentTypeMessages.ExpectingParameterValuePairs);
            }

            // Leading white space before the parameter name is allowed.
            parameterAndValue = parameterAndValue.Slice(1).TrimStart(_linearWhiteSpaceChars);

            int equalSignIndex = parameterAndValue.IndexOf(EqualSeparator);

            if (equalSignIndex <= 0 || equalSignIndex == parameterAndValue.Length - 1)
            {
                throw new ArgumentException(ContentTypeMessages.InvalidParameterValuePair);
            }

            int parameterStartIndex = equalSignIndex + 1;
            int parameterValueLength = GetLengthOfParameterValue(parameterAndValue, parameterStartIndex);

            // A duplicate parameter name throws ArgumentException from Dictionary.Add, as in WPF.
            EnsureParameterDictionary().Add(
                ValidateToken(parameterAndValue.Slice(0, equalSignIndex).ToString()),
                ValidateQuotedStringOrToken(parameterAndValue.Slice(parameterStartIndex, parameterValueLength).ToString()));

            parameterAndValue = parameterAndValue.Slice(parameterStartIndex + parameterValueLength).TrimStart(_linearWhiteSpaceChars);
        }
    }

    /// <summary>Creates the parameter dictionary on first use, and returns it.</summary>
    /// <returns>The parameter dictionary.</returns>
    private Dictionary<string, string> EnsureParameterDictionary() => _parameterDictionary ??= new Dictionary<string, string>();

    /// <summary>Compares content types by type and subtype, ignoring ASCII case. A content type with parameters is never equal to one without them.</summary>
    internal class StrongComparer : IEqualityComparer<ContentType>
    {
        /// <summary>Returns whether two content types have the same type and subtype, and neither has parameters.</summary>
        /// <param name="x">The first content type.</param>
        /// <param name="y">The second content type.</param>
        /// <returns><see langword="true"/> when they are equal; otherwise <see langword="false"/>.</returns>
        public bool Equals(ContentType? x, ContentType? y) => x is null ? y is null : x.AreTypeAndSubTypeEqual(y);

        /// <summary>Returns a hash code that is the same for content types that compare equal ignoring case.</summary>
        /// <param name="obj">The content type to hash.</param>
        /// <returns>The hash code.</returns>
        public int GetHashCode(ContentType obj) => StringComparer.OrdinalIgnoreCase.GetHashCode(obj.ToString());
    }

    /// <summary>Compares content types by type and subtype, ignoring ASCII case and parameters.</summary>
    internal class WeakComparer : IEqualityComparer<ContentType>
    {
        /// <summary>Returns whether two content types have the same type and subtype. Parameters are ignored.</summary>
        /// <param name="x">The first content type.</param>
        /// <param name="y">The second content type.</param>
        /// <returns><see langword="true"/> when they are equal; otherwise <see langword="false"/>.</returns>
        public bool Equals(ContentType? x, ContentType? y) => x is null ? y is null : x.AreTypeAndSubTypeEqual(y, true);

        /// <summary>Returns a hash code that is the same for content types that compare equal ignoring case and parameters.</summary>
        /// <param name="obj">The content type to hash.</param>
        /// <returns>The hash code.</returns>
        public int GetHashCode(ContentType obj) =>
            StringComparer.OrdinalIgnoreCase.GetHashCode(obj._type) ^ StringComparer.OrdinalIgnoreCase.GetHashCode(obj._subType);
    }
}
