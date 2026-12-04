// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;

namespace RPF.Xaml.Compiler;

/// <summary>Validates XML names and constructs source-located compiler diagnostics.</summary>
internal sealed class XamlSyntax
{
    /// <summary>The XAML prefix that escapes an initial opening brace.</summary>
    internal const string EscapedMarkupPrefix = "{}";

    /// <summary>The XAML language namespace.</summary>
    internal static readonly XamlNamespace Language = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The printable ASCII characters that the default JSON encoder still escapes.</summary>
    private static readonly SearchValues<char> EscapedPrintable = SearchValues.Create("\"&'+<>\\`");

    /// <summary>The source path used in diagnostics.</summary>
    private readonly string _file;

    /// <summary>Initializes a new instance of the <see cref="XamlSyntax"/> class.</summary>
    /// <param name="file">The XAML source path.</param>
    /// <param name="semantics">The optional compile-time symbol context.</param>
    internal XamlSyntax(string file, CompiledBindingSemantics? semantics = null)
    {
        _file = file;
        Semantics = semantics;
    }

    /// <summary>Gets the file name of the XAML source, without its directory, which the generated code reports in its errors.</summary>
    internal string FileName => Path.GetFileName(_file);

    /// <summary>Gets the source and reference symbol context for compiled bindings.</summary>
    internal CompiledBindingSemantics? Semantics { get; }

    /// <summary>Checks the compiler's supported identifier syntax.</summary>
    /// <param name="value">The identifier to validate.</param>
    /// <returns>True when the identifier can appear in generated C#.</returns>
    internal static bool IsIdentifier(string value)
    {
        if (value.Length == 0 || (!char.IsLetter(value[0]) && value[0] != '_'))
        {
            return false;
        }

        foreach (var character in value)
        {
            if (!char.IsLetterOrDigit(character) && character != '_')
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Escapes an attribute value as a C# string literal.</summary>
    /// <param name="value">The literal content.</param>
    /// <returns>The quoted escaped value.</returns>
    internal static string Quote(string value)
    {
        // Plain ASCII needs no escaping, so skip the serializer's buffer and encoder work for it.
        var span = value.AsSpan();
        return span.IndexOfAnyExceptInRange(' ', '~') < 0 && span.IndexOfAny(EscapedPrintable) < 0
            ? $"\"{value}\""
            : JsonSerializer.Serialize(value);
    }

    /// <summary>Removes the canonical XAML escaped-markup prefix and emits the literal string.</summary>
    /// <param name="value">The possibly escaped attribute value.</param>
    /// <returns>The quoted escaped value without the XAML escape prefix.</returns>
    internal static string QuoteEscapedMarkupString(string value) =>
        Quote(value.StartsWith(EscapedMarkupPrefix, StringComparison.Ordinal) ? value[EscapedMarkupPrefix.Length..] : value);

    /// <summary>Maps emitted binding statements back to their XAML source line.</summary>
    /// <param name="node">The source node.</param>
    /// <returns>The C# source directive.</returns>
    internal string LineDirective(XamlNode node) =>
        $"#line {Math.Max(1, node.LineNumber).ToString(CultureInfo.InvariantCulture)} {Quote(_file)}";

    /// <summary>Requires exactly one child element.</summary>
    /// <param name="element">The containing property or template element.</param>
    /// <param name="message">The diagnostic when the child count differs.</param>
    /// <returns>The sole child element.</returns>
    internal XamlElement SingleChild(XamlElement element, string message)
    {
        XamlElement? child = null;
        foreach (var candidate in element.Elements())
        {
            if (child is not null)
            {
                throw Error(element, message);
            }

            child = candidate;
        }

        return child ?? throw Error(element, message);
    }

    /// <summary>Rejects an element that carries any attribute, reporting the first at its source position.</summary>
    /// <param name="element">The element that must have no attributes.</param>
    /// <param name="message">The diagnostic for the first attribute.</param>
    internal void RejectAttributes(XamlElement element, string message)
    {
        var attributes = element.Attributes();
        if (attributes.IsEmpty)
        {
            return;
        }

        throw Error(attributes[0], message);
    }

    /// <summary>Creates the build diagnostic for an XML node.</summary>
    /// <param name="node">The source item carrying XML line information.</param>
    /// <param name="message">The validation failure.</param>
    /// <returns>The exception containing an RPF1001 diagnostic.</returns>
    internal InvalidDataException Error(XamlNode node, string message) =>
        new($"{_file}({node.LineNumber},{node.LinePosition}): error RPF1001: {message}");
}
