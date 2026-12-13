// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/MarkupExtensionParser.cs.
using System.Reflection;
using System.Text;
using System.Windows.Markup;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>
/// Splits the text of a markup extension, such as <c>{Binding Path=Name, Mode=TwoWay}</c>, into the name of the extension and the
/// tokens of its arguments, as WPF's <c>MarkupExtensionParser</c> does: a token is a text of a positional argument, a name, or a
/// value, and the delimiters are the commas and the equal signs.
/// </summary>
internal sealed class BamlMarkupExtensionScanner
{
    /// <summary>The character that escapes the character that follows it.</summary>
    private const char EscapeCharacter = '\\';

    /// <summary>The empty extension, which escapes a literal that starts with a brace.</summary>
    private const string EmptyExtension = "{}";

    /// <summary>The text that WPF appends to the message of every parse error.</summary>
    private const string PositionSuffix = " Line '0' Position '0'.";

    /// <summary>The end of the message about a delimiter that is not where it belongs.</summary>
    private const string DelimiterRules = "Markup extensions require one equal sign between name and value, and one comma between constructor parameters and name/value pairs.";

    /// <summary>The end of the message about a delimiter before the first argument.</summary>
    private const string FirstDelimiterRules =
        "Markup extensions require only spaces between the markup extension name and the first parameter. A comma or equal sign is not allowed before the first parameter.";

    /// <summary>Collects the characters of the token that is read.</summary>
    private readonly StringBuilder _token = new();

    /// <summary>What is known about the extension types that were read, so that the constructors and properties of a type are read once.</summary>
    private readonly Dictionary<Type, ExtensionTypeInfo> _typeInfo = [];

    /// <summary>The stack of the opening brackets that are not closed yet, which is reused for each bracketed value.</summary>
    private readonly Stack<char> _brackets = new();

    /// <summary>The tokens of the arguments that are read.</summary>
    private List<BamlExtensionToken> _list;

    /// <summary>The arguments that are read.</summary>
    private string _args;

    /// <summary>The characters of the properties of the extension that are read, by name.</summary>
    private Dictionary<string, BamlBracketCharacters> _cache;

    /// <summary>The parameters of the longest constructor of the extension.</summary>
    private ParameterInfo[] _constructorParameters;

    /// <summary>The number of parameters of the longest constructor.</summary>
    private int _maxConstructorParams;

    /// <summary>The index of the constructor parameter that the text is the value of.</summary>
    private int _currentConstructorParam;

    /// <summary>The characters that surround a bracketed value of the parameter or the property that is read.</summary>
    private BamlBracketCharacters _bracketCharacters;

    /// <summary>The number of braces that are open in the value that is read.</summary>
    private int _leftCurlies;

    /// <summary>The character that closes the quoted value that is read.</summary>
    private char _quoteChar;

    /// <summary>Whether the text is the value of a constructor parameter.</summary>
    private bool _inCtorParsingMode;

    /// <summary>Whether a bracketed value is read.</summary>
    private bool _inBracketCharacterMode;

    /// <summary>Whether a quoted value is read.</summary>
    private bool _inQuotes;

    /// <summary>Whether the last character was an escape.</summary>
    private bool _gotEscape;

    /// <summary>Whether a character that is not whitespace was read since the last delimiter.</summary>
    private bool _nonWhitespaceFound;

    /// <summary>Whether the brace that closes the extension was read.</summary>
    private bool _gotFinalCloseCurly;

    /// <summary>What to do with a character of the name of an extension.</summary>
    private enum NameAction
    {
        /// <summary>Ignore the character.</summary>
        Skip,

        /// <summary>The character is part of the name.</summary>
        Append,

        /// <summary>The name ends before the character.</summary>
        Stop,

        /// <summary>The value starts with the empty extension.</summary>
        Empty,
    }

    /// <summary>Creates the exception that WPF throws for a markup extension that is not valid.</summary>
    /// <param name="message">The message without the position.</param>
    /// <returns>The exception.</returns>
    internal static XamlParseException CreateParseException(string message) => new(message + PositionSuffix);

    /// <summary>Removes the escape characters of a text: every backslash that is not itself escaped.</summary>
    /// <param name="value">The text.</param>
    /// <returns>The text without the escapes, or the same text when it has none.</returns>
    internal static string RemoveEscapes(string value)
    {
        var first = value.IndexOf(EscapeCharacter, StringComparison.Ordinal);
        if (first < 0)
        {
            return value;
        }

        StringBuilder builder = new(value.Length);
        _ = builder.Append(value, 0, first);
        var noEscape = false;
        for (var i = first + 1; i < value.Length; i++)
        {
            if (noEscape && value[i] == EscapeCharacter)
            {
                noEscape = false;
                continue;
            }

            _ = builder.Append(value[i]);
            noEscape = true;
        }

        return builder.ToString();
    }

    /// <summary>Finds the name of the extension and the text that follows it.</summary>
    /// <param name="value">The value, which starts with a brace; a value that starts with an empty extension, <c>{}</c>, is returned without these two characters.</param>
    /// <param name="typeName">Receives the name of the extension, with its prefix, which is empty when there is none.</param>
    /// <param name="args">Receives the text from the end of the name, which includes the closing brace.</param>
    /// <returns>Whether the value is a markup extension; false for a value that does not start with a brace and for the escape <c>{}</c>.</returns>
    internal bool TryGetTypeAndArgs(ref string value, out string typeName, out string args)
    {
        var length = value.Length;
        typeName = string.Empty;
        args = string.Empty;
        if (length < 1 || value[0] != '{')
        {
            return false;
        }

        _ = _token.Clear();
        var started = false;
        var gotEscape = false;
        var i = 1;
        for (; i < length; i++)
        {
            var action = ClassifyNameCharacter(value[i], i, started, ref gotEscape);
            if (action == NameAction.Stop)
            {
                break;
            }

            if (action == NameAction.Empty)
            {
                value = value[EmptyExtension.Length..];
                return false;
            }

            if (action == NameAction.Append)
            {
                started = true;
                _ = _token.Append(value[i]);
            }
        }

        if (started)
        {
            typeName = _token.ToString();
        }

        if (i < length - 1)
        {
            args = value[i..];
        }
        else if (value[length - 1] == '}')
        {
            args = "}";
        }

        return true;
    }

    /// <summary>Splits the arguments of an extension into tokens.</summary>
    /// <param name="args">The text that follows the name of the extension, including the closing brace.</param>
    /// <param name="extensionType">The type of the extension, which tells which of its parameters and properties have bracket characters.</param>
    /// <returns>The tokens, which are none when the text has no argument.</returns>
    /// <exception cref="XamlParseException">The arguments are not valid.</exception>
    internal List<BamlExtensionToken> Tokenize(string args, Type extensionType)
    {
        Start(args, extensionType);
        var i = 0;
        for (; i < args.Length && !_gotFinalCloseCurly; i++)
        {
            if (!SkipsCharacter(args[i]))
            {
                ProcessCharacter(args[i]);
            }
        }

        if (!_gotFinalCloseCurly)
        {
            throw CreateParseException("Markup extension expressions must end with '}'.");
        }

        if (i < args.Length)
        {
            throw CreateParseException($"'{args[i..]}' text is not valid after the closing '}}' of a markup extension expression.");
        }

        var list = _list;
        _list = null;
        return list;
    }

    /// <summary>Decides what a character of the name of an extension is.</summary>
    /// <param name="c">The character.</param>
    /// <param name="index">The index of the character in the value.</param>
    /// <param name="started">Whether the name has started.</param>
    /// <param name="gotEscape">Whether the previous character was an escape, which is updated.</param>
    /// <returns>What to do with the character.</returns>
    private static NameAction ClassifyNameCharacter(char c, int index, bool started, ref bool gotEscape)
    {
        if (char.IsWhiteSpace(c))
        {
            return started ? NameAction.Stop : NameAction.Skip;
        }

        if (!gotEscape && c == EscapeCharacter)
        {
            gotEscape = true;
            return NameAction.Skip;
        }

        if (c == '}')
        {
            if (started)
            {
                return NameAction.Stop;
            }

            return index == 1 ? NameAction.Empty : NameAction.Skip;
        }

        gotEscape = false;
        return NameAction.Append;
    }

    /// <summary>Creates the exception for a delimiter that is not where it belongs.</summary>
    /// <param name="args">The arguments.</param>
    /// <returns>The exception.</returns>
    private static XamlParseException CreateDelimiterException(string args) =>
        CreateParseException($"Arguments '{args}' are not valid. {DelimiterRules}");

    /// <summary>Gets the characters that surround a bracketed value of a property or a constructor parameter.</summary>
    /// <param name="name">The name of the property or the parameter.</param>
    /// <param name="cache">The characters of the extension, by name.</param>
    /// <returns>The characters, or null when the name has none.</returns>
    private static BamlBracketCharacters GetBracketCharacters(string name, Dictionary<string, BamlBracketCharacters> cache) =>
        cache is not null && cache.TryGetValue(name, out var characters) ? characters : null;

    /// <summary>Finds the public constructor with the most parameters, which is the last one of those with the most.</summary>
    /// <param name="extensionType">The type of the extension.</param>
    /// <param name="maxArguments">Receives the number of parameters.</param>
    /// <returns>The parameters, or null when the type has no public constructor.</returns>
    private static ParameterInfo[] FindLongestConstructor(Type extensionType, out int maxArguments)
    {
        ParameterInfo[] longest = null;
        maxArguments = 0;
        foreach (var constructor in BamlExtensionReflection.GetConstructors(extensionType))
        {
            var parameters = constructor.GetParameters();
            if (parameters.Length >= maxArguments)
            {
                maxArguments = parameters.Length;
                longest = parameters;
            }
        }

        return longest;
    }

    /// <summary>Gets the characters that the attributes of a property declare.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The characters, or null when the property has none.</returns>
    private static BamlBracketCharacters ReadPropertyBracketCharacters(PropertyInfo property)
    {
        BamlBracketCharacters characters = null;
        foreach (var attribute in property.GetCustomAttributes<MarkupExtensionBracketCharactersAttribute>(false))
        {
            characters ??= new();
            characters.Add(attribute.OpeningBracket, attribute.ClosingBracket);
        }

        characters?.EndInit();
        return characters;
    }

    /// <summary>Reads the bracket characters that the properties of an extension declare.</summary>
    /// <param name="extensionType">The type of the extension.</param>
    /// <returns>The characters by the name of the property and of its constructor argument, or null when no property has any.</returns>
    private static Dictionary<string, BamlBracketCharacters> ReadBracketCharacters(Type extensionType)
    {
        Dictionary<string, BamlBracketCharacters> cache = null;
        foreach (var property in BamlExtensionReflection.GetProperties(extensionType))
        {
            var characters = ReadPropertyBracketCharacters(property);
            if (characters is null)
            {
                continue;
            }

            cache ??= [with(StringComparer.OrdinalIgnoreCase)];
            cache[property.Name] = characters;
            var argument = property.GetCustomAttribute<ConstructorArgumentAttribute>(false);
            if (argument is not null)
            {
                cache[argument.ArgumentName] = characters;
            }
        }

        return cache;
    }

    /// <summary>Gets the constructor and the bracket characters of an extension type.</summary>
    /// <param name="extensionType">The type of the extension.</param>
    /// <returns>What is known about the type.</returns>
    private ExtensionTypeInfo GetTypeInfo(Type extensionType)
    {
        if (_typeInfo.TryGetValue(extensionType, out var info))
        {
            return info;
        }

        var parameters = FindLongestConstructor(extensionType, out var maxParameters);
        var cache = ReadBracketCharacters(extensionType);
        info = new(parameters, maxParameters, cache);
        _typeInfo[extensionType] = info;
        return info;
    }

    /// <summary>Resets the state for the arguments of an extension.</summary>
    /// <param name="args">The arguments.</param>
    /// <param name="extensionType">The type of the extension.</param>
    private void Start(string args, Type extensionType)
    {
        _args = args;
        var info = GetTypeInfo(extensionType);
        _constructorParameters = info.Parameters;
        _maxConstructorParams = info.MaxParameters;
        _cache = info.BracketCharacters;
        _currentConstructorParam = 0;
        _inCtorParsingMode = _constructorParameters is not null && _maxConstructorParams > 0;
        _inBracketCharacterMode = false;
        _inQuotes = false;
        _gotEscape = false;
        _nonWhitespaceFound = false;
        _gotFinalCloseCurly = false;
        _quoteChar = '\'';
        _leftCurlies = 0;
        _list = [with(1)];
        _bracketCharacters = null;
        if (_inCtorParsingMode)
        {
            LoadConstructorBracketCharacters();
        }

        _ = _token.Clear();
        _brackets.Clear();
    }

    /// <summary>Handles the escape marker and the whitespace before the first character of a token.</summary>
    /// <param name="c">The character.</param>
    /// <returns>Whether the character is not part of a token.</returns>
    private bool SkipsCharacter(char c)
    {
        if (!_gotEscape && c == EscapeCharacter)
        {
            _gotEscape = true;
            return true;
        }

        if (!_nonWhitespaceFound && !char.IsWhiteSpace(c))
        {
            _nonWhitespaceFound = true;
        }

        return !_inQuotes && _leftCurlies <= 0 && !_nonWhitespaceFound;
    }

    /// <summary>Reads a character that is part of the arguments.</summary>
    /// <param name="c">The character.</param>
    private void ProcessCharacter(char c)
    {
        // An escaped character is part of the token, whatever it is; the escape stays for the processing of the token.
        if (_gotEscape)
        {
            _ = _token.Append(EscapeCharacter).Append(c);
            _gotEscape = false;
        }
        else if (_inQuotes || _leftCurlies > 0)
        {
            ProcessQuotedCharacter(c);
        }
        else if (_inBracketCharacterMode)
        {
            ProcessBracketedCharacter(c);
        }
        else
        {
            ProcessPlainCharacter(c);
        }
    }

    /// <summary>Reads a character of a quoted value or of a braced value.</summary>
    /// <param name="c">The character.</param>
    private void ProcessQuotedCharacter(char c)
    {
        if (_inQuotes && c == _quoteChar)
        {
            _inQuotes = false;
            _nonWhitespaceFound = false;
            AddToken(false);
            return;
        }

        if (_leftCurlies > 0 && c == '}')
        {
            _leftCurlies--;
        }
        else if (c == '{')
        {
            _leftCurlies++;
        }

        _ = _token.Append(c);
    }

    /// <summary>Reads a character of a value that the bracket characters of its property surround.</summary>
    /// <param name="c">The character.</param>
    private void ProcessBracketedCharacter(char c)
    {
        _ = _token.Append(c);
        if (_bracketCharacters.StartsEscapeSequence(c))
        {
            _brackets.Push(c);
        }
        else if (_bracketCharacters.EndsEscapeSequence(c))
        {
            if (!_bracketCharacters.Match(_brackets.Peek(), c))
            {
                throw CreateParseException(
                    $"Encountered a closing BracketCharacter '{c}' at Line Number '0' and Line Position '0' without a corresponding opening BracketCharacter.");
            }

            _ = _brackets.Pop();
        }

        if (_brackets.Count == 0)
        {
            _inBracketCharacterMode = false;
        }
    }

    /// <summary>Reads a character that is not in quotes, braces or brackets.</summary>
    /// <param name="c">The character.</param>
    private void ProcessPlainCharacter(char c)
    {
        if (c is '"' or '\'')
        {
            StartQuotedValue(c);
        }
        else if (c is ',' or '=')
        {
            ProcessDelimiter(c);
        }
        else if (c == '}')
        {
            ProcessClosingBrace();
        }
        else
        {
            ProcessOtherCharacter(c);
        }
    }

    /// <summary>Reads an opening brace, or a character that is part of a name or a value.</summary>
    /// <param name="c">The character.</param>
    private void ProcessOtherCharacter(char c)
    {
        if (c == '{')
        {
            _leftCurlies++;
        }
        else if (_bracketCharacters is not null && _bracketCharacters.StartsEscapeSequence(c))
        {
            _brackets.Clear();
            _brackets.Push(c);
            _inBracketCharacterMode = true;
        }

        _ = _token.Append(c);
    }

    /// <summary>Starts a quoted value.</summary>
    /// <param name="quote">The quote character.</param>
    private void StartQuotedValue(char quote)
    {
        // A quote may only start a name or a value.
        if (_token.Length != 0)
        {
            throw CreateParseException($"Names and Values in a markup extension cannot contain quotes. '{_args}' markup extension arguments are not valid.");
        }

        _inQuotes = true;
        _quoteChar = quote;
    }

    /// <summary>Reads a comma or an equal sign.</summary>
    /// <param name="c">The delimiter.</param>
    private void ProcessDelimiter(char c)
    {
        if (_inCtorParsingMode && c == ',')
        {
            AdvanceConstructorParameter();
        }

        if (_token.Length > 0)
        {
            AddToken(true);
            if (_brackets.Count != 0)
            {
                throw CreateParseException(
                    $"BracketCharacter '{_brackets.Peek()}' at Line Number '0' and Line Position '0' does not have a corresponding opening/closing BracketCharacter.");
            }
        }
        else if (_list.Count == 0)
        {
            throw CreateParseException($"Arguments '{_args}' are not valid. {FirstDelimiterRules}");
        }
        else if (_list[^1].IsDelimiter)
        {
            throw CreateDelimiterException(_args);
        }

        if (c == '=')
        {
            _inCtorParsingMode = false;
            _bracketCharacters = GetBracketCharacters(_list[^1].Text, _cache);
        }

        _list.Add(new(null, c));
        _nonWhitespaceFound = false;
    }

    /// <summary>Moves to the next parameter of the constructor, whose bracket characters are used for the next value.</summary>
    private void AdvanceConstructorParameter()
    {
        _currentConstructorParam++;
        _inCtorParsingMode = _currentConstructorParam < _maxConstructorParams;
        if (_inCtorParsingMode)
        {
            LoadConstructorBracketCharacters();
        }
    }

    /// <summary>Takes the bracket characters of the constructor parameter that is read.</summary>
    private void LoadConstructorBracketCharacters() =>
        _bracketCharacters = GetBracketCharacters(_constructorParameters[_currentConstructorParam].Name, _cache);

    /// <summary>Reads the brace that closes the extension.</summary>
    private void ProcessClosingBrace()
    {
        _gotFinalCloseCurly = true;
        if (_token.Length > 0)
        {
            AddToken(true);
        }
        else if (_list.Count > 0 && _list[^1].IsDelimiter)
        {
            throw CreateDelimiterException(_args);
        }
    }

    /// <summary>Adds the token that was collected to the list.</summary>
    /// <param name="trim">Whether to remove the whitespace at the end, which is kept for a text in quotes.</param>
    private void AddToken(bool trim)
    {
        var end = _token.Length;
        if (trim)
        {
            while (end > 1 && char.IsWhiteSpace(_token[end - 1]))
            {
                end--;
            }

            _token.Length = end;
        }

        _list.Add(new(_token.ToString(), '\0'));
        _ = _token.Clear();
    }

    /// <summary>The constructor and the bracket characters of an extension type.</summary>
    /// <param name="Parameters">The parameters of the longest public constructor, or null when there is none.</param>
    /// <param name="MaxParameters">The number of parameters.</param>
    /// <param name="BracketCharacters">The characters by the name of the property and of its constructor argument, or null when no property has any.</param>
    private sealed record ExtensionTypeInfo(ParameterInfo[] Parameters, int MaxParameters, Dictionary<string, BamlBracketCharacters> BracketCharacters);
}

#nullable restore annotations
