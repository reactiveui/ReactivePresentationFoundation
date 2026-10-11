// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace System.Xaml.Schema;

/// <summary>Describes a qualified XAML type name and its generic arguments.</summary>
#nullable disable annotations
public class XamlTypeName
{
    /// <summary>Stores the mutable generic arguments when first supplied or requested.</summary>
    private List<XamlTypeName> _typeArguments;

    /// <summary>Stores the type name, including array suffixes.</summary>
    private string _name;

    /// <summary>Stores the XAML namespace identifier.</summary>
    private string _namespace;

    /// <summary>Initializes a new instance of the <see cref="XamlTypeName"/> class.</summary>
    public XamlTypeName()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlTypeName"/> class with a namespace and name.</summary>
    /// <param name="xamlNamespace">The XAML namespace.</param>
    /// <param name="name">The type name.</param>
    public XamlTypeName(string xamlNamespace, string name)
        : this(xamlNamespace, name, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlTypeName"/> class with generic arguments.</summary>
    /// <param name="xamlNamespace">The XAML namespace.</param>
    /// <param name="name">The type name.</param>
    /// <param name="typeArguments">The generic type arguments to copy.</param>
    public XamlTypeName(string xamlNamespace, string name, IEnumerable<XamlTypeName> typeArguments)
    {
        Namespace = xamlNamespace;
        Name = name;
        if (typeArguments is null)
        {
            return;
        }

        _typeArguments = new(typeArguments);
    }

    /// <summary>Initializes a new instance of the <see cref="XamlTypeName"/> class from a descriptor.</summary>
    /// <param name="xamlType">The XAML type descriptor.</param>
    public XamlTypeName(XamlType xamlType)
    {
        ArgumentNullException.ThrowIfNull(xamlType);
        Namespace = xamlType.GetXamlNamespaces()[0];
        Name = xamlType.Name;
        if (xamlType.TypeArguments is null)
        {
            return;
        }

        foreach (var argument in xamlType.TypeArguments)
        {
            TypeArguments.Add(new(argument));
        }
    }

    /// <summary>Gets or sets the type name, including any array suffixes.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public string Name
    {
        get => _name;
        set => _name = value;
    }

    /// <summary>Gets or sets the XAML namespace.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public string Namespace
    {
        get => _namespace;
        set => _namespace = value;
    }

    /// <summary>Gets the mutable generic argument collection.</summary>
    public IList<XamlTypeName> TypeArguments => _typeArguments ??= [];

    /// <summary>Formats a comma-separated list of type names.</summary>
    /// <param name="typeNameList">The type names.</param>
    /// <param name="prefixLookup">The prefix provider.</param>
    /// <returns>The formatted list.</returns>
    public static string ToString(IList<XamlTypeName> typeNameList, INamespacePrefixLookup prefixLookup)
    {
        ArgumentNullException.ThrowIfNull(typeNameList);
        ArgumentNullException.ThrowIfNull(prefixLookup);
        var builder = new StringBuilder();
        AppendList(builder, typeNameList, prefixLookup);
        return builder.ToString();
    }

    /// <summary>Parses a qualified type name.</summary>
    /// <param name="typeName">The name to parse.</param>
    /// <param name="namespaceResolver">The namespace resolver.</param>
    /// <returns>The parsed type name.</returns>
    public static XamlTypeName Parse(string typeName, IXamlNamespaceResolver namespaceResolver)
    {
        ArgumentNullException.ThrowIfNull(typeName);
        ArgumentNullException.ThrowIfNull(namespaceResolver);
        return ParseSingle(typeName, namespaceResolver, out var error) ?? throw new FormatException(error);
    }

    /// <summary>Parses a comma-separated list of qualified type names.</summary>
    /// <param name="typeNameList">The list to parse.</param>
    /// <param name="namespaceResolver">The namespace resolver.</param>
    /// <returns>The parsed list.</returns>
    public static IList<XamlTypeName> ParseList(string typeNameList, IXamlNamespaceResolver namespaceResolver)
    {
        ArgumentNullException.ThrowIfNull(typeNameList);
        ArgumentNullException.ThrowIfNull(namespaceResolver);
        var parser = new Parser(typeNameList, namespaceResolver);
        var result = parser.ReadList();
        if (result is null || !parser.AtEnd)
        {
            throw new FormatException(parser.Error);
        }

        return result;
    }

    /// <summary>Attempts to parse a qualified type name.</summary>
    /// <param name="typeName">The name to parse.</param>
    /// <param name="namespaceResolver">The namespace resolver.</param>
    /// <param name="result">The parsed name, or null if parsing fails.</param>
    /// <returns>Whether parsing succeeded.</returns>
    public static bool TryParse(string typeName, IXamlNamespaceResolver namespaceResolver, out XamlTypeName result)
    {
        ArgumentNullException.ThrowIfNull(typeName);
        ArgumentNullException.ThrowIfNull(namespaceResolver);
        result = ParseSingle(typeName, namespaceResolver, out _);
        return result is not null;
    }

    /// <summary>Attempts to parse a comma-separated list of type names.</summary>
    /// <param name="typeNameList">The list to parse.</param>
    /// <param name="namespaceResolver">The namespace resolver.</param>
    /// <param name="result">The parsed list, or null if parsing fails.</param>
    /// <returns>Whether parsing succeeded.</returns>
    public static bool TryParseList(string typeNameList, IXamlNamespaceResolver namespaceResolver, out IList<XamlTypeName> result)
    {
        ArgumentNullException.ThrowIfNull(typeNameList);
        ArgumentNullException.ThrowIfNull(namespaceResolver);
        var parser = new Parser(typeNameList, namespaceResolver);
        result = parser.ReadList();
        if (!parser.AtEnd)
        {
            result = null;
        }

        return result is not null;
    }

    /// <inheritdoc/>
    public override string ToString() => ToString(null);

    /// <summary>Formats this name with the supplied namespace prefixes.</summary>
    /// <param name="prefixLookup">The prefix provider, or null to use namespace braces.</param>
    /// <returns>The formatted name.</returns>
    public string ToString(INamespacePrefixLookup prefixLookup)
    {
        var builder = new StringBuilder();
        Append(builder, prefixLookup);
        return builder.ToString();
    }

    /// <summary>Parses one name, preserving the historical simple-name support for nested CLR names.</summary>
    /// <param name="text">The text to parse.</param>
    /// <param name="resolver">The namespace resolver.</param>
    /// <param name="error">The parser error, or null after success.</param>
    /// <returns>The parsed name, or null on failure.</returns>
    private static XamlTypeName ParseSingle(string text, IXamlNamespaceResolver resolver, out string error)
    {
        error = null;
        var simple = TrySimpleName(text, resolver);
        if (simple is not null)
        {
            return simple;
        }

        var parser = new Parser(text, resolver);
        var result = parser.ReadName();
        if (result is null || !parser.AtEnd)
        {
            error = parser.Error;
            return null;
        }

        return result;
    }

    /// <summary>Attempts the whitespace-free legacy name grammar, which alone permits plus signs.</summary>
    /// <param name="text">The text to parse.</param>
    /// <param name="resolver">The namespace resolver.</param>
    /// <returns>The resolved simple name, or null to use the recursive grammar.</returns>
    private static XamlTypeName TrySimpleName(string text, IXamlNamespaceResolver resolver)
    {
        var colon = text.IndexOf(':', StringComparison.Ordinal);
        var prefix = string.Empty;
        var name = text;
        if (colon >= 0)
        {
            prefix = text[..colon];
            if (!IsSimpleIdentifier(prefix, false))
            {
                return null;
            }

            name = text[(colon + 1)..];
        }

        if (!IsSimpleIdentifier(name, true))
        {
            return null;
        }

        var ns = resolver.GetNamespace(prefix);
        return string.IsNullOrEmpty(ns) ? null : new(ns, name);
    }

    /// <summary>Validates an identifier in the whitespace-free legacy grammar.</summary>
    /// <param name="text">The identifier.</param>
    /// <param name="allowPlus">Whether nested CLR name separators are permitted.</param>
    /// <returns>Whether the entire identifier is valid.</returns>
    private static bool IsSimpleIdentifier(string text, bool allowPlus)
    {
        if (text.Length == 0 || !(text[0] == '_' || char.IsLetter(text[0])))
        {
            return false;
        }

        for (var i = 1; i < text.Length; ++i)
        {
            if (!Parser.IsNameCharacter(text[i]) && !(allowPlus && text[i] == '+'))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Appends a comma-separated sequence using the supplied prefix lookup.</summary>
    /// <param name="builder">The destination buffer.</param>
    /// <param name="names">The names to append.</param>
    /// <param name="lookup">The prefix lookup, or null for namespace braces.</param>
    private static void AppendList(StringBuilder builder, IList<XamlTypeName> names, INamespacePrefixLookup lookup)
    {
        var first = true;
        foreach (var name in names)
        {
            if (!first)
            {
                _ = builder.Append(", ");
            }

            first = false;
            name.Append(builder, lookup);
        }
    }

    /// <summary>Appends this name, its recursive arguments, and its array suffixes.</summary>
    /// <param name="builder">The destination buffer.</param>
    /// <param name="lookup">The prefix lookup, or null for namespace braces.</param>
    private void Append(StringBuilder builder, INamespacePrefixLookup lookup)
    {
        if (Namespace is null)
        {
            throw new InvalidOperationException(
                "Cannot convert this XamlTypeName instance to a string because the Namespace property is null. Set the Namespace property before calling XamlTypeName.ToString.");
        }

        if (string.IsNullOrEmpty(Name))
        {
            throw new InvalidOperationException(
                "Cannot convert this XamlTypeName instance to a string because the Name property is null or empty. Set the Name property before calling XamlTypeName.ToString.");
        }

        if (lookup is null)
        {
            _ = builder.Append('{').Append(Namespace).Append('}');
        }
        else
        {
            var prefix = lookup.LookupPrefix(Namespace) ?? throw new InvalidOperationException(
                $"Cannot convert this XamlTypeName instance to a string because the provided INamespacePrefixLookup could not generate a prefix for the namespace '{Namespace}'.");
            if (prefix.Length > 0)
            {
                _ = builder.Append(prefix).Append(':');
            }
        }

        if (_typeArguments is { Count: > 0 })
        {
            var bracket = Name.IndexOf('[', StringComparison.Ordinal);
            var nameLength = bracket < 0 ? Name.Length : bracket;
            _ = builder.Append(Name.AsSpan(0, nameLength)).Append('(');
            AppendList(builder, _typeArguments, lookup);
            _ = builder.Append(')').Append(Name.AsSpan(nameLength));
        }
        else
        {
            _ = builder.Append(Name);
        }
    }

    /// <summary>Reads qualified names, recursive generic argument lists, and array ranks.</summary>
    /// <param name="text">The text to parse.</param>
    /// <param name="resolver">The resolver for prefixes encountered while parsing.</param>
    private sealed class Parser(string text, IXamlNamespaceResolver resolver)
    {
        /// <summary>Stores the next unread character offset.</summary>
        private int _position;

        /// <summary>Stores the last consumed non-whitespace character for incomplete input diagnostics.</summary>
        private char _lastCharacter;

        /// <summary>Stores an unresolved prefix when namespace resolution fails.</summary>
        private string _missingPrefix;

        /// <summary>Stores the exact failing array-rank character, whose lexer stops before a complete name token.</summary>
        private char? _rankErrorCharacter;

        /// <summary>Gets a value indicating whether the input has been fully consumed.</summary>
        internal bool AtEnd => _position == text.Length;

        /// <summary>Gets the public parser error description for the first failing location.</summary>
        internal string Error => _missingPrefix is not null
            ? $"Prefix '{_missingPrefix}' does not map to a namespace."
            : $"Character '{_rankErrorCharacter ?? GetErrorCharacter()}' was unexpected in string '{text}'.  Invalid XAML type name.";

        /// <summary>Determines whether a character may follow the first character in a qualified name.</summary>
        /// <param name="value">The character to examine.</param>
        /// <returns>Whether the character is a qualified name character.</returns>
        internal static bool IsNameCharacter(char value) => value is '_' or '.' || char.IsLetterOrDigit(value)
            || char.GetUnicodeCategory(value) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;

        /// <summary>Reads one or more comma-separated names, returning null on malformed input.</summary>
        /// <returns>The parsed names, or null to distinguish failure from a valid list.</returns>
        [SuppressMessage("Style", "SST2306", Justification = "A null list denotes parser failure; an empty list would incorrectly report valid empty type arguments.")]
        internal List<XamlTypeName> ReadList()
        {
            var names = new List<XamlTypeName>();
            do
            {
                var name = ReadName();
                if (name is null)
                {
                    return null;
                }

                names.Add(name);
            }
            while (Take(','));

            return names;
        }

        /// <summary>Reads one qualified name, its optional type arguments, and any array suffixes.</summary>
        /// <returns>The parsed name, or null on malformed input or an unresolved prefix.</returns>
        internal XamlTypeName ReadName()
        {
            var first = ReadIdentifier();
            if (first is null)
            {
                return null;
            }

            var prefix = string.Empty;
            if (Take(':'))
            {
                prefix = first;
                first = ReadIdentifier();
                if (first is null)
                {
                    return null;
                }
            }

            var ns = resolver.GetNamespace(prefix);
            if (ns is null)
            {
                _missingPrefix = prefix;
                return null;
            }

            List<XamlTypeName> arguments = null;
            if (Take('('))
            {
                arguments = ReadList();
                if (arguments is null || !Take(')'))
                {
                    return null;
                }
            }

            var name = ReadArraySuffixes(first);
            return name is null ? null : new(ns, name, arguments);
        }

        /// <summary>Determines whether a character is one of the five XAML grammar whitespace characters.</summary>
        /// <param name="value">The character to examine.</param>
        /// <returns>Whether the character is grammar whitespace.</returns>
        private static bool IsWhitespace(char value) => value is ' ' or '\t' or '\r' or '\n' or '\f';

        /// <summary>Gets the last character consumed by the unexpected lexical token.</summary>
        /// <returns>The unexpected token's final character, or the last character before incomplete input.</returns>
        private char GetErrorCharacter()
        {
            if (AtEnd)
            {
                return _lastCharacter;
            }

            var position = _position;
            var value = text[position];
            if (!(value == '_' || char.IsLetter(value)))
            {
                return value;
            }

            ++position;
            while (position < text.Length && IsNameCharacter(text[position]))
            {
                value = text[position];
                ++position;
            }

            return position < text.Length && !IsWhitespace(text[position]) && text[position] != '[' ? text[position] : value;
        }

        /// <summary>Reads consecutive array rank suffixes while preserving whitespace within each rank.</summary>
        /// <param name="name">The simple type name.</param>
        /// <returns>The name with suffixes, or null if a rank is malformed.</returns>
        private string ReadArraySuffixes(string name)
        {
            var builder = new StringBuilder(name);
            while (!AtEnd && text[_position] == '[')
            {
                var start = _position++;
                _lastCharacter = '[';
                SkipWhitespace();
                while (Take(','))
                {
                    SkipWhitespace();
                }

                if (AtEnd || text[_position] != ']')
                {
                    _rankErrorCharacter = AtEnd ? text[^1] : text[_position];
                    return null;
                }

                ++_position;
                _lastCharacter = ']';
                _ = builder.Append(text.AsSpan(start, _position - start));
                SkipWhitespace();
            }

            return builder.ToString();
        }

        /// <summary>Reads an identifier and advances over subsequent grammar whitespace.</summary>
        /// <returns>The identifier, or null if no valid identifier begins at the current position.</returns>
        private string ReadIdentifier()
        {
            SkipWhitespace();
            if (AtEnd || !(text[_position] == '_' || char.IsLetter(text[_position])))
            {
                return null;
            }

            var start = _position++;
            while (!AtEnd && IsNameCharacter(text[_position]))
            {
                ++_position;
            }

            var name = text[start.._position];
            _lastCharacter = text[_position - 1];
            SkipWhitespace();
            return name;
        }

        /// <summary>Consumes an expected punctuation character and following grammar whitespace.</summary>
        /// <param name="value">The punctuation character to consume.</param>
        /// <returns>Whether the expected character was present.</returns>
        private bool Take(char value)
        {
            if (AtEnd || text[_position] != value)
            {
                return false;
            }

            ++_position;
            _lastCharacter = value;
            SkipWhitespace();
            return true;
        }

        /// <summary>Advances past the five supported XAML whitespace characters.</summary>
        private void SkipWhitespace()
        {
            while (!AtEnd && IsWhitespace(text[_position]))
            {
                ++_position;
            }
        }
    }
}
#nullable restore annotations
