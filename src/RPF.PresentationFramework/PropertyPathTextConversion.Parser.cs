// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Conversion semantics adapted from MIT-licensed .NET Foundation WPF source.
// The .NET Foundation licenses its contributions under the MIT license.
using System.Text;

#nullable disable
namespace System.Windows;

/// <summary>Parses the structurally validated text used by bounded static normalization.</summary>
internal static partial class PropertyPathTextConversion
{
    /// <summary>Identifies the optional prefix and value portions of an indexer argument.</summary>
    private enum ArgumentState
    {
        /// <summary>Whitespace or an optional prefix may follow.</summary>
        Initial,

        /// <summary>A parenthesized prefix is being read.</summary>
        Prefix,

        /// <summary>The argument value is being read.</summary>
        Value,
    }

    /// <summary>Reads path parts in their original order.</summary>
    /// <param name="text">The trimmed, structurally validated path text.</param>
    /// <returns>The parsed path parts.</returns>
    internal static List<Part> ReadParts(string text)
    {
        var result = new List<Part>();
        var position = 0;
        var separator = ReadSeparator(text, ref position);
        while (position < text.Length)
        {
            SkipWhiteSpace(text, ref position);
            result.Add(ReadPart(text, ref position, separator));
            SkipWhiteSpace(text, ref position);
            separator = ReadSeparator(text, ref position);
        }

        // A trailing slash contributes a final Direct item when normalization occurs.
        if (separator == "/")
        {
            result.Add(new Part { Separator = separator, OriginalSeparator = separator });
        }

        return result;
    }

    /// <summary>Reads a property or indexer part.</summary>
    /// <param name="text">The path text.</param>
    /// <param name="position">The current position.</param>
    /// <param name="separator">The separator preceding this part.</param>
    /// <returns>The parsed part.</returns>
    private static Part ReadPart(string text, ref int position, string separator)
    {
        var part = new Part { Separator = separator, OriginalSeparator = separator };
        if (text[position] != '[')
        {
            part.Text = ReadPropertyText(text, ref position);
            return part;
        }

        part.IsIndexer = true;
        if (part.Separator == ".")
        {
            part.Separator = string.Empty;
        }

        var start = position++;
        ReadArguments(text, ref position, part.Arguments);
        part.Text = text[start..position];
        return part;
    }

    /// <summary>Reads an optional property separator.</summary>
    /// <param name="text">The path text.</param>
    /// <param name="position">The current position.</param>
    /// <returns>The separator, or an empty string.</returns>
    private static string ReadSeparator(string text, ref int position)
    {
        if (position >= text.Length || text[position] is not ('.' or '/'))
        {
            return string.Empty;
        }

        var separator = text[position].ToString();
        position++;
        return separator;
    }

    /// <summary>Advances over whitespace between parts.</summary>
    /// <param name="text">The path text.</param>
    /// <param name="position">The current position.</param>
    private static void SkipWhiteSpace(string text, ref int position)
    {
        while (position < text.Length && char.IsWhiteSpace(text[position]))
        {
            position++;
        }
    }

    /// <summary>Reads one structurally validated property name.</summary>
    /// <param name="text">The path text.</param>
    /// <param name="position">The current position.</param>
    /// <returns>The trimmed property name.</returns>
    private static string ReadPropertyText(string text, ref int position)
    {
        var start = position;
        var depth = 0;
        while (position < text.Length && text[position] == '.')
        {
            position++;
        }

        while (position < text.Length && IsPropertyCharacter(text[position], depth))
        {
            if (text[position] == '(')
            {
                depth++;
            }
            else if (text[position] == ')')
            {
                depth--;
            }

            position++;
        }

        return text[start..position].Trim();
    }

    /// <summary>Determines whether a character continues the current property name.</summary>
    /// <param name="character">The current character.</param>
    /// <param name="depth">The parenthesis balance.</param>
    /// <returns>Whether the character belongs to the property name.</returns>
    private static bool IsPropertyCharacter(char character, int depth) => depth > 0 || character is not ('.' or '/' or '[' or ']');

    /// <summary>Reads arguments from an already structurally validated indexer.</summary>
    /// <param name="text">The path text.</param>
    /// <param name="position">The position after the opening bracket.</param>
    /// <param name="arguments">The list receiving the parsed arguments.</param>
    private static void ReadArguments(string text, ref int position, List<Argument> arguments)
    {
        var reader = new ArgumentReader(arguments);
        while (true)
        {
            var character = text[position];
            position++;
            if (reader.Read(character))
            {
                return;
            }
        }
    }

    /// <summary>Stores one property or indexer part during normalization.</summary>
    internal sealed class Part
    {
        /// <summary>Gets or sets the separator preceding the part.</summary>
        internal string Separator { get; set; } = string.Empty;

        /// <summary>Gets or sets the original separator before normalization.</summary>
        internal string OriginalSeparator { get; set; } = string.Empty;

        /// <summary>Gets or sets the original property text.</summary>
        internal string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether this part is an indexer.</summary>
        internal bool IsIndexer { get; set; }

        /// <summary>Gets or sets the resolved property accessor.</summary>
        internal object Accessor { get; set; }

        /// <summary>Gets or sets the normalized parameter index for the resolved accessor.</summary>
        internal int AccessorParameterIndex { get; set; } = -1;

        /// <summary>Gets the mutable arguments used while normalizing this private part.</summary>
        internal List<Argument> Arguments { get; } = [];
    }

    /// <summary>Stores one indexer argument during normalization.</summary>
    internal sealed class Argument
    {
        /// <summary>Gets or sets the optional parenthesized type or parameter prefix.</summary>
        internal string Prefix { get; set; }

        /// <summary>Gets or sets the unescaped argument text.</summary>
        internal string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets the resolved typed argument value.</summary>
        internal object TypedValue { get; set; }

        /// <summary>Gets or sets the explicit type used to resolve the argument.</summary>
        internal Type ResolvedType { get; set; }

        /// <summary>Gets or sets whether converter early resolution has processed the argument.</summary>
        internal bool IsResolved { get; set; }
    }

    /// <summary>Reads escaped indexer arguments without reparsing their structural syntax.</summary>
    private sealed class ArgumentReader
    {
        /// <summary>Stores the parsed argument destination.</summary>
        private readonly List<Argument> _arguments;

        /// <summary>Collects the current argument value.</summary>
        private readonly StringBuilder _builder = new();

        /// <summary>Collects the current optional prefix.</summary>
        private readonly StringBuilder _prefix = new();

        /// <summary>Stores the argument currently being read.</summary>
        private Argument _argument = new();

        /// <summary>Stores the current prefix/value state.</summary>
        private ArgumentState _state;

        /// <summary>Stores the bracket depth within the argument value.</summary>
        private int _depth = 1;

        /// <summary>Records whether the preceding character began an escape.</summary>
        private bool _escaped;

        /// <summary>Records whether trailing unescaped whitespace should be trimmed.</summary>
        private bool _trimRight;

        /// <summary>Initializes a new instance of the <see cref="ArgumentReader"/> class.</summary>
        /// <param name="arguments">The destination for parsed arguments.</param>
        internal ArgumentReader(List<Argument> arguments) => _arguments = arguments;

        /// <summary>Consumes one indexer character.</summary>
        /// <param name="character">The next character.</param>
        /// <returns>Whether the outer indexer has closed.</returns>
        internal bool Read(char character)
        {
            if (!_escaped && character == '^')
            {
                _escaped = true;
                return false;
            }

            if (ReadInitial(character))
            {
                return false;
            }

            var finished = false;
            if (_state == ArgumentState.Prefix)
            {
                ReadPrefix(character);
            }
            else if (IsDelimiter(character))
            {
                finished = CompleteArgument(character);
            }
            else
            {
                AppendValue(character);
            }

            _escaped = false;
            return finished;
        }

        /// <summary>Consumes leading whitespace or an optional prefix's opening parenthesis.</summary>
        /// <param name="character">The current character.</param>
        /// <returns>Whether the character has been consumed.</returns>
        private bool ReadInitial(char character)
        {
            if (_state != ArgumentState.Initial || _escaped)
            {
                return false;
            }

            if (char.IsWhiteSpace(character))
            {
                return true;
            }

            _state = character == '(' ? ArgumentState.Prefix : ArgumentState.Value;
            return _state == ArgumentState.Prefix;
        }

        /// <summary>Consumes a character from the optional prefix.</summary>
        /// <param name="character">The current character.</param>
        private void ReadPrefix(char character)
        {
            if (!_escaped && character == ')')
            {
                _argument.Prefix = _prefix.ToString();
                _state = ArgumentState.Value;
                return;
            }

            _ = _prefix.Append(character);
        }

        /// <summary>Identifies an unescaped comma or outer closing bracket.</summary>
        /// <param name="character">The current character.</param>
        /// <returns>Whether the character completes an argument.</returns>
        private bool IsDelimiter(char character) => !_escaped && _depth == 1 && character is ',' or ']';

        /// <summary>Stores the completed argument and prepares for another argument if needed.</summary>
        /// <param name="character">The argument delimiter.</param>
        /// <returns>Whether the outer indexer has closed.</returns>
        private bool CompleteArgument(char character)
        {
            _argument.Text = _trimRight ? _builder.ToString().TrimEnd() : _builder.ToString();
            _arguments.Add(_argument);
            if (character == ']')
            {
                return true;
            }

            _argument = new();
            _ = _builder.Clear();
            _ = _prefix.Clear();
            _state = ArgumentState.Initial;
            _trimRight = false;
            return false;
        }

        /// <summary>Appends an argument value character and updates bracket and whitespace state.</summary>
        /// <param name="character">The current character.</param>
        private void AppendValue(char character)
        {
            UpdateDepth(character);
            _ = _builder.Append(character);
            _trimRight = !_escaped && _depth == 1 && char.IsWhiteSpace(character);
            if (_state != ArgumentState.Initial)
            {
                return;
            }

            _state = ArgumentState.Value;
        }

        /// <summary>Updates the bounded nested bracket depth for an unescaped value character.</summary>
        /// <param name="character">The current character.</param>
        private void UpdateDepth(char character)
        {
            if (_escaped)
            {
                return;
            }

            if (character == '[' && _depth == 1)
            {
                _depth++;
            }
            else if (character == ']' && _depth > 1)
            {
                _depth--;
            }
        }
    }
}
