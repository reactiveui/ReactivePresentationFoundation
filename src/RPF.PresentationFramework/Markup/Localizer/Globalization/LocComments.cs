// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/LocalizationComments.cs.
using System.Text;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>Parses the localization comments and localizability attributes that a localization comment document or the Localization attached properties hold.</summary>
internal static class LocComments
{
    /// <summary>The name of the element of a localization comment document that holds the directives of one element.</summary>
    internal const string LocCommentsElement = "LocalizationDirectives";

    /// <summary>The name of the attribute of a directives element that holds the Uid of the element it applies to.</summary>
    internal const string LocCommentIDAttribute = "Uid";

    /// <summary>The name of the attribute of a directives element that holds the comments.</summary>
    internal const string LocCommentsAttribute = "Comments";

    /// <summary>The name of the attribute of a directives element that holds the localizability attributes.</summary>
    internal const string LocLocalizabilityAttribute = "Attributes";

    /// <summary>The full name of the class of the Localization attached properties.</summary>
    private const string LocalizationTypeName = "System.Windows.Localization";

    /// <summary>The names of the readability values.</summary>
    private static readonly string[] s_readability = ["Unreadable", "Readable", "Inherit"];

    /// <summary>The names of the modifiability values.</summary>
    private static readonly string[] s_modifiability = ["Unmodifiable", "Modifiable", "Inherit"];

    /// <summary>The names of the localization categories.</summary>
    private static readonly string[] s_category =
    [
        "None",
        "Text",
        "Title",
        "Label",
        "Button",
        "CheckBox",
        "ComboBox",
        "ListBox",
        "Menu",
        "RadioButton",
        "ToolTip",
        "Hyperlink",
        "TextFlow",
        "XmlData",
        "Font",
        "Inherit",
        "Ignore",
        "NeverLocalize",
    ];

    /// <summary>Determines whether a property is Localization.Attributes.</summary>
    /// <param name="type">The full name of the owner type.</param>
    /// <param name="property">The name of the property.</param>
    /// <returns>Whether the property is Localization.Attributes.</returns>
    internal static bool IsLocLocalizabilityProperty(string type, string property) =>
        property == LocLocalizabilityAttribute && type == LocalizationTypeName;

    /// <summary>Determines whether a property is Localization.Comments.</summary>
    /// <param name="type">The full name of the owner type.</param>
    /// <param name="property">The name of the property.</param>
    /// <returns>Whether the property is Localization.Comments.</returns>
    internal static bool IsLocCommentsProperty(string type, string property) =>
        property == LocCommentsAttribute && type == LocalizationTypeName;

    /// <summary>Parses the localizability attributes of the properties of an element.</summary>
    /// <param name="input">The attributes, as pairs of a property name and a parenthesized list of values.</param>
    /// <returns>The attributes of each property, which is empty for a null input.</returns>
    /// <exception cref="FormatException">The input is not valid.</exception>
    internal static PropertyComment[] ParsePropertyLocalizabilityAttributes(string input)
    {
        var pairs = ParsePropertyComments(input);
        foreach (var pair in pairs)
        {
            pair.Value = LookupAndSetLocalizabilityAttribute((string)pair.Value);
        }

        return pairs;
    }

    /// <summary>Parses the comments of the properties of an element.</summary>
    /// <param name="input">The comments, as pairs of a property name and a parenthesized comment.</param>
    /// <returns>The comment of each property, which is empty for a null input.</returns>
    /// <exception cref="FormatException">The input is not valid.</exception>
    internal static PropertyComment[] ParsePropertyComments(string input) => input is null ? [] : new CommentParser(input).Parse();

    /// <summary>Parses a list of localizability values into a group.</summary>
    /// <param name="input">The values separated by white space.</param>
    /// <returns>The group.</returns>
    private static LocalizabilityGroup LookupAndSetLocalizabilityAttribute(string input)
    {
        LocalizabilityGroup attributeGroup = new();
        foreach (var value in input.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
        {
            ParseLocalizabilityString(value, attributeGroup);
        }

        return attributeGroup;
    }

    /// <summary>Applies one localizability value to a group.</summary>
    /// <param name="value">The value.</param>
    /// <param name="attributeGroup">The group.</param>
    /// <exception cref="FormatException">The value is not a localizability value.</exception>
    private static void ParseLocalizabilityString(string value, LocalizabilityGroup attributeGroup)
    {
        if (TryGetIndex("Readability.", s_readability, value, out var enumValue))
        {
            attributeGroup.Readability = (Readability)enumValue;
        }
        else if (TryGetIndex("Modifiability.", s_modifiability, value, out enumValue))
        {
            attributeGroup.Modifiability = (Modifiability)enumValue;
        }
        else if (TryGetIndex("LocalizationCategory.", s_category, value, out enumValue))
        {
            attributeGroup.Category = (LocalizationCategory)enumValue;
        }
        else
        {
            throw new FormatException($"'{value}' is not a valid localizability value.");
        }
    }

    /// <summary>Finds the index of an enumeration name, which may be qualified with the name of the enumeration.</summary>
    /// <param name="prefix">The qualification that the name may start with.</param>
    /// <param name="names">The names of the enumeration.</param>
    /// <param name="enumName">The name to find.</param>
    /// <param name="enumIndex">The index of the name.</param>
    /// <returns>Whether the name was found.</returns>
    private static bool TryGetIndex(string prefix, string[] names, string enumName, out int enumIndex)
    {
        enumIndex = 0;
        var name = enumName.StartsWith(prefix, StringComparison.Ordinal) ? enumName[prefix.Length..] : enumName;
        for (var i = 0; i < names.Length; i++)
        {
            if (string.Equals(name, names[i], StringComparison.Ordinal))
            {
                enumIndex = i;
                return true;
            }
        }

        return false;
    }

    /// <summary>The state machine that splits comments into pairs of a property name and a comment.</summary>
    private sealed class CommentParser
    {
        /// <summary>The character that opens a comment.</summary>
        private const char CommentStart = '(';

        /// <summary>The character that closes a comment.</summary>
        private const char CommentEnd = ')';

        /// <summary>The character that escapes the characters that have a meaning in a comment.</summary>
        private const char EscapeChar = '\\';

        /// <summary>The input.</summary>
        private readonly string _input;

        /// <summary>The pairs read so far.</summary>
        private readonly List<PropertyComment> _tokens = [];

        /// <summary>The characters of the name or comment being read.</summary>
        private readonly StringBuilder _tokenBuffer = new();

        /// <summary>The pair being read.</summary>
        private PropertyComment _currentPair = new();

        /// <summary>Whether the previous character was an escape character.</summary>
        private bool _escaped;

        /// <summary>Initializes a new instance of the <see cref="CommentParser"/> class.</summary>
        /// <param name="input">The input.</param>
        internal CommentParser(string input) => _input = input;

        /// <summary>Reads the pairs.</summary>
        /// <returns>The pairs.</returns>
        internal PropertyComment[] Parse()
        {
            for (var i = 0; i < _input.Length; i++)
            {
                i = _currentPair.PropertyName is null ? ReadTargetCharacter(i) : ReadValueCharacter(i);
            }

            if (_currentPair.PropertyName is not null || _tokenBuffer.Length != 0)
            {
                throw new FormatException($"The localization comment '{_input}' has a property name or a comment that is not complete.");
            }

            return [.. _tokens];
        }

        /// <summary>Reads a character of the name of a property.</summary>
        /// <param name="i">The index of the character.</param>
        /// <returns>The index of the character that was processed, which is one before the character when it must be read again.</returns>
        private int ReadTargetCharacter(int i)
        {
            var c = _input[i];
            if (char.IsWhiteSpace(c) && !_escaped)
            {
                if (_tokenBuffer.Length > 0)
                {
                    CompleteName();
                }

                return i;
            }

            if (c == CommentStart && !_escaped)
            {
                if (i == 0)
                {
                    throw new FormatException($"The localization comment '{_input}' does not name the property it applies to.");
                }

                CompleteName();
                return i - 1;
            }

            if (c == EscapeChar && !_escaped)
            {
                _escaped = true;
                return i;
            }

            _ = _tokenBuffer.Append(c);
            _escaped = false;
            return i;
        }

        /// <summary>Takes the collected characters as the name of the property of the current pair.</summary>
        private void CompleteName()
        {
            _currentPair.PropertyName = _tokenBuffer.ToString();
            _ = _tokenBuffer.Clear();
        }

        /// <summary>Reads a character of the comment of a property.</summary>
        /// <param name="i">The index of the character.</param>
        /// <returns>The index of the character that was processed.</returns>
        private int ReadValueCharacter(int i)
        {
            var c = _input[i];
            if (_tokenBuffer.Length == 0)
            {
                ReadCommentStart(c);
                return i;
            }

            if (c == CommentEnd && !_escaped)
            {
                _currentPair.Value = _tokenBuffer.ToString(1, _tokenBuffer.Length - 1);
                _tokens.Add(_currentPair);
                _ = _tokenBuffer.Clear();
                _currentPair = new();
            }
            else if (c == CommentStart && !_escaped)
            {
                throw InvalidValue();
            }
            else if (c == EscapeChar && !_escaped)
            {
                _escaped = true;
            }
            else
            {
                _ = _tokenBuffer.Append(c);
                _escaped = false;
            }

            return i;
        }

        /// <summary>Reads the character that follows the name of a property, which must open the comment unless it is white space.</summary>
        /// <param name="c">The character.</param>
        private void ReadCommentStart(char c)
        {
            if (c == CommentStart && !_escaped)
            {
                _ = _tokenBuffer.Append(c);
                _escaped = false;
            }
            else if (!char.IsWhiteSpace(c))
            {
                throw InvalidValue();
            }
        }

        /// <summary>Creates the exception for a comment that is not in parentheses.</summary>
        /// <returns>The exception.</returns>
        private FormatException InvalidValue() =>
            new($"The localization comment of the property '{_currentPair.PropertyName}' in '{_input}' is not in parentheses.");
    }
}

#nullable restore annotations
