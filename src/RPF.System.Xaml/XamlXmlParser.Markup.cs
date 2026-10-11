// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Xaml.Schema;

namespace System.Xaml;

#nullable disable annotations

/// <summary>Translates a bounded XML token lookahead into schema-backed XAML nodes.</summary>
internal sealed partial class XamlXmlParser
{
    /// <summary>The number of characters in the literal markup escape.</summary>
    private const int MarkupEscapeLength = 2;

    /// <summary>The grammar position expecting a markup extension type name.</summary>
    private const string MarkupTypeRule = "MarkupExtension ::= '{' @TYPENAME (Arguments)? '}'";

    /// <summary>The grammar position expecting markup extension arguments.</summary>
    private const string MarkupArgumentsRule = "MarkupExtension ::= '{' TYPENAME @(Arguments)? '}'";

    /// <summary>The grammar position expecting the final markup closing brace.</summary>
    private const string MarkupCloseRule = "MarkupExtension ::= '{' TYPENAME (Arguments)? @'}'";

    /// <summary>The grammar position expecting a named argument value.</summary>
    private const string MarkupNamedRule = "NamedArg ::= PROPERTYNAME '=' @(STRING | QUOTEDMARKUPEXTENSION | MarkupExtension)";

    /// <summary>Tests whether a source attribute requires markup expansion.</summary>
    /// <param name="attribute">The captured source attribute.</param>
    /// <returns>True if the attribute contains a markup extension.</returns>
    private static bool ShouldBufferMarkup(XmlAttributeToken attribute) => attribute.LooksLikeMarkupExtension;

    /// <summary>Splits arguments at unquoted commas outside nested markup extensions.</summary>
    /// <param name="body">The markup argument text.</param>
    /// <returns>The parsed or resolved result.</returns>
    private static List<string> SplitMarkupArguments(string body)
    {
        var result = new List<string>();
        var state = new MarkupScanState();
        var start = 0;
        for (var i = 0; i < body.Length; i++)
        {
            var outside = state.Scan(body[i]);
            if (outside && body[i] == ',')
            {
                result.Add(body[start..i].Trim());
                start = i + 1;
            }
        }

        if (start < body.Length)
        {
            result.Add(body[start..].Trim());
        }

        return result;
    }

    /// <summary>Finds a named argument separator outside quotes and nested extensions.</summary>
    /// <param name="argument">The markup argument text.</param>
    /// <returns>The parsed or resolved result.</returns>
    private static int FindTopLevelEquals(string argument)
    {
        var state = new MarkupScanState();
        for (var i = 0; i < argument.Length; i++)
        {
            if (state.Scan(argument[i]) && argument[i] == '=')
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Removes argument quotes and markup backslash escapes.</summary>
    /// <param name="value">The decoded scalar value.</param>
    /// <returns>The parsed or resolved result.</returns>
    private static string UnquoteMarkup(string value)
    {
        if (value.Length >= MarkupEscapeLength && value[0] is '\'' or '"' && value[^1] == value[0])
        {
            value = value[1..^1];
        }

        var result = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] == '\\' && i + 1 < value.Length)
            {
                i++;
            }

            _ = result.Append(value[i]);
        }

        return result.ToString();
    }

    /// <summary>Creates a markup diagnostic for the current public grammar position.</summary>
    /// <param name="nodeName">The encountered grammar token name.</param>
    /// <param name="rule">The grammar production and cursor position.</param>
    /// <param name="text">The original markup text.</param>
    /// <param name="position">The character position within that text.</param>
    /// <returns>The typed XAML parse error with no inner exception.</returns>
    private static XamlParseException MarkupSyntax(string nodeName, string rule, string text, int position) =>
        new($"Unexpected token '{nodeName}' in rule: '{rule}', in '{text}'.", null, 0, position);

    /// <summary>Validates a complete markup envelope and locates its closing brace.</summary>
    /// <param name="text">The original markup text.</param>
    /// <returns>The position of the matching outer closing brace.</returns>
    private static int MarkupClosingPosition(string text)
    {
        var state = new MarkupScanState();
        for (var i = 0; i < text.Length; i++)
        {
            _ = state.Scan(text[i]);
            if (state.Depth != 0)
            {
                continue;
            }

            if (i != text.Length - 1)
            {
                throw new XamlParseException("Unexpected token after end of markup extension.", null, 0, i + 1);
            }

            return i;
        }

        if (state.IsQuoted)
        {
            throw new XamlParseException("Unclosed quoted value.", null, 0, text.Length);
        }

        var rule = text.EndsWith('=') ? MarkupNamedRule : MarkupCloseRule;
        throw MarkupSyntax("None", rule, text, text.Length);
    }

    /// <summary>Emits a literal or expanded markup-extension attribute value.</summary>
    /// <param name="value">The decoded scalar value.</param>
    /// <param name="scope">The lexical namespace and compatibility scope.</param>
    /// <param name="location">The physical XML source location.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> AttributeValue(string value, XmlScope scope, XmlLocation location)
    {
        if (value.StartsWith("{}", StringComparison.Ordinal))
        {
            yield return Node(XamlNodeType.Value, value[MarkupEscapeLength..], location);
        }
        else if (value.StartsWith('{'))
        {
            foreach (var node in Markup(value, scope, location))
            {
                yield return node;
            }
        }
        else
        {
            yield return Node(XamlNodeType.Value, value, location);
        }
    }

    /// <summary>Validates the extension envelope before creating its lazy node sequence.</summary>
    /// <param name="text">The source text being parsed.</param>
    /// <param name="scope">The lexical namespace and compatibility scope.</param>
    /// <param name="location">The physical XML source location.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> Markup(string text, XmlScope scope, XmlLocation location)
    {
        var close = MarkupClosingPosition(text);
        var body = text[1..^1].Trim();
        var nameEnd = 0;
        while (nameEnd < body.Length && !char.IsWhiteSpace(body[nameEnd]) && body[nameEnd] != ',')
        {
            nameEnd++;
        }

        if (nameEnd == 0)
        {
            throw MarkupSyntax("Close", MarkupTypeRule, text, close);
        }

        var name = XamlTypeName.Parse(body[..nameEnd], scope);
        var type = ResolveType(ExpandLocalNamespace(name.Namespace), name.Name, [], true);
        return MarkupNodes(type, SplitMarkupArguments(body[nameEnd..].TrimStart()), text, scope, location);
    }

    /// <summary>Emits an extension object with its positional and named arguments.</summary>
    /// <param name="type">The schema type being read.</param>
    /// <param name="arguments">The type or markup arguments.</param>
    /// <param name="text">The source text being parsed.</param>
    /// <param name="scope">The lexical namespace and compatibility scope.</param>
    /// <param name="location">The physical XML source location.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> MarkupNodes(XamlType type, List<string> arguments, string text, XmlScope scope, XmlLocation location)
    {
        yield return Node(XamlNodeType.StartObject, type, location);
        var positional = new List<string>();
        var named = new List<string>();
        foreach (var argument in arguments)
        {
            if (FindTopLevelEquals(argument) >= 0)
            {
                named.Add(argument);
                continue;
            }

            if (named.Count != 0)
            {
                throw MarkupSyntax(nameof(String), MarkupCloseRule, text, text.LastIndexOf(argument, StringComparison.Ordinal));
            }

            positional.Add(argument);
        }

        foreach (var node in PositionalMarkup(positional, scope, location))
        {
            yield return node;
        }

        foreach (var argument in named)
        {
            foreach (var node in NamedMarkup(type, argument, text, scope, location))
            {
                yield return node;
            }
        }

        yield return Node(XamlNodeType.EndObject, null, location);
    }

    /// <summary>Emits the shared positional parameter member when arguments are present.</summary>
    /// <param name="arguments">The type or markup arguments.</param>
    /// <param name="scope">The lexical namespace and compatibility scope.</param>
    /// <param name="location">The physical XML source location.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> PositionalMarkup(List<string> arguments, XmlScope scope, XmlLocation location)
    {
        if (arguments.Count == 0)
        {
            yield break;
        }

        yield return Node(XamlNodeType.StartMember, XamlLanguage.PositionalParameters, location);
        foreach (var argument in arguments)
        {
            foreach (var node in AttributeValue(UnquoteMarkup(argument.Trim()), scope, location))
            {
                yield return node;
            }
        }

        yield return Node(XamlNodeType.EndMember, null, location);
    }

    /// <summary>Emits one named markup member and its literal or nested extension value.</summary>
    /// <param name="type">The schema type being read.</param>
    /// <param name="argument">The markup argument text.</param>
    /// <param name="text">The source text being parsed.</param>
    /// <param name="scope">The lexical namespace and compatibility scope.</param>
    /// <param name="location">The physical XML source location.</param>
    /// <returns>The parsed or resolved result.</returns>
    private IEnumerable<XamlBufferNode> NamedMarkup(XamlType type, string argument, string text, XmlScope scope, XmlLocation location)
    {
        var equals = FindTopLevelEquals(argument);
        var memberName = argument[..equals].Trim();
        var argumentValue = argument[(equals + 1)..].Trim();
        if (memberName.Length == 0)
        {
            throw MarkupSyntax("EqualSign", MarkupArgumentsRule, text, text.IndexOf('=', StringComparison.Ordinal));
        }

        var member = ResolveMember(type, string.Empty, memberName, false);
        yield return Node(XamlNodeType.StartMember, member, location);
        if (argumentValue.Length == 0)
        {
            throw MarkupSyntax("Close", MarkupNamedRule, text, text.Length - 1);
        }

        foreach (var node in AttributeValue(UnquoteMarkup(argumentValue), scope, location))
        {
            yield return node;
        }

        yield return Node(XamlNodeType.EndMember, null, location);
    }

    /// <summary>Buffers constructor-read-ahead markup without changing its schema identities.</summary>
    /// <param name="attribute">The captured source attribute.</param>
    /// <param name="scope">The lexical namespace and compatibility scope.</param>
    /// <param name="text">The normalized attribute text.</param>
    /// <returns>The parsed or resolved result.</returns>
    private List<XamlBufferNode> BufferMarkup(XmlAttributeToken attribute, XmlScope scope, string text) =>
        new(Markup(text, scope, attribute.Location));

    /// <summary>Buffers a child's markup before exposing the child's opening node.</summary>
    /// <param name="start">The captured child opening token.</param>
    /// <param name="type">The resolved child type.</param>
    /// <returns>Recoverable attribute grammar errors in source order.</returns>
    private IEnumerable<XamlParseException> PrepareChildAttributes(XmlToken start, XamlType type)
    {
        foreach (var attribute in start.Attributes)
        {
            if (SkipObjectAttribute(attribute, start.Scope))
            {
                continue;
            }

            var member = ResolveAttributeMember(start, type, attribute, false);
            var text = GetAttributeText(attribute, member);
            if (!ShouldBufferMarkup(attribute))
            {
                continue;
            }

            var error = TryBufferChildMarkup(attribute, start.Scope, text);
            if (error is not null)
            {
                yield return error;
            }
        }
    }

    /// <summary>Retains an attribute error separately from the still-readable XML node sequence.</summary>
    /// <param name="attribute">The captured child attribute.</param>
    /// <param name="scope">The lexical namespace scope.</param>
    /// <param name="text">The normalized attribute text.</param>
    /// <returns>The markup parse error, or null if the attribute is valid.</returns>
    private XamlParseException TryBufferChildMarkup(XmlAttributeToken attribute, XmlScope scope, string text)
    {
        var nodes = new List<XamlBufferNode>();
        attribute.ExpandedValue = nodes;
        try
        {
            nodes.AddRange(Markup(text, scope, attribute.Location));
            return null;
        }
        catch (XamlParseException error)
        {
            attribute.BufferError = error;
            return error;
        }
    }

    /// <summary>Tracks quote, escape and nested-extension boundaries while scanning markup.</summary>
    private sealed class MarkupScanState
    {
        /// <summary>The active quote character, or zero outside quotes.</summary>
        private char _quote;

        /// <summary>Whether the next character is escaped.</summary>
        private bool _escaped;

        /// <summary>Gets the current nested-extension depth.</summary>
        internal int Depth { get; private set; }

        /// <summary>Gets a value indicating whether a quoted value remains open.</summary>
        internal bool IsQuoted => _quote != '\0';

        /// <summary>Consumes a character and identifies unquoted outer argument syntax.</summary>
        /// <param name="character">The next markup character.</param>
        /// <returns>True if the character is outside quotes and nested extensions.</returns>
        internal bool Scan(char character)
        {
            if (_escaped)
            {
                _escaped = false;
                return false;
            }

            if (character == '\\')
            {
                _escaped = true;
                return false;
            }

            if (_quote != '\0')
            {
                if (character == _quote)
                {
                    _quote = '\0';
                }

                return false;
            }

            return ScanUnquoted(character);
        }

        /// <summary>Updates unquoted brace and quote boundaries.</summary>
        /// <param name="character">The next unquoted markup character.</param>
        /// <returns>True if the character occurs outside nested extensions.</returns>
        private bool ScanUnquoted(char character)
        {
            if (character is '\'' or '"')
            {
                _quote = character;
                return false;
            }

            if (character == '{')
            {
                Depth++;
                return false;
            }

            if (character == '}')
            {
                Depth--;
                return false;
            }

            return Depth == 0;
        }
    }
}
