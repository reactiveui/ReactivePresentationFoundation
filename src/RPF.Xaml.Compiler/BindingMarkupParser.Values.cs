// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Parses scalar policies and delimited Binding options.</summary>
internal sealed partial class BindingMarkupParser
{
    /// <summary>Removes markup quotation delimiters without changing quoted indexer keys.</summary>
    /// <param name="value">The complete option value.</param>
    /// <returns>The unquoted scalar or unchanged path.</returns>
    private static string Unquote(string value) => value.Length >= 2 && value[0] is '\'' or '"' && value[^1] == value[0]
        ? value[1..^1]
        : value;

    /// <summary>Skips quoted content and escaped quote characters.</summary>
    /// <param name="text">The complete text.</param>
    /// <param name="index">The character offset, advanced over an escape when necessary.</param>
    /// <param name="quote">The active quotation delimiter.</param>
    /// <returns>Whether the current character belongs to quoted content.</returns>
    private static bool SkipQuoted(string text, ref int index, ref char quote)
    {
        var character = text[index];
        if (quote == '\0')
        {
            if (character is not ('\'' or '"') || !StartsQuotedValue(text, index))
            {
                return false;
            }

            quote = character;
            return true;
        }

        if (character == '\\' && index + 1 < text.Length)
        {
            index++;
        }
        else if (character == quote)
        {
            quote = '\0';
        }

        return true;
    }

    /// <summary>Distinguishes a quote delimiter from an apostrophe in an unquoted value.</summary>
    /// <param name="text">The option or path text.</param>
    /// <param name="index">The candidate quote position.</param>
    /// <returns>Whether the quote begins a scalar or an indexer key.</returns>
    private static bool StartsQuotedValue(string text, int index)
    {
        while (index > 0 && char.IsWhiteSpace(text[index - 1]))
        {
            index--;
        }

        return index == 0 || text[index - 1] is '=' or '[';
    }

    /// <summary>Finds an outer delimiter while retaining nested markup and constant string indexers.</summary>
    /// <param name="source">The diagnostic location.</param>
    /// <param name="text">The option text.</param>
    /// <param name="separator">The requested outer delimiter.</param>
    /// <returns>The delimiter offset or minus one.</returns>
    private int FindSeparator(XamlNode source, string text, char separator)
    {
        var braces = 0;
        var brackets = 0;
        var quote = '\0';
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (SkipQuoted(text, ref index, ref quote))
            {
                continue;
            }

            UpdateDepth(source, character, ref braces, ref brackets);
            if (character == separator && braces == 0 && brackets == 0)
            {
                return index;
            }
        }

        if (braces != 0 || brackets != 0 || quote != '\0')
        {
            throw _syntax.Error(source, "Binding markup contains unbalanced braces, brackets or quotes.");
        }

        return -1;
    }

    /// <summary>Tracks nested extension and indexer boundaries.</summary>
    /// <param name="source">The diagnostic location.</param>
    /// <param name="character">The unquoted character.</param>
    /// <param name="braces">The extension nesting depth.</param>
    /// <param name="brackets">The indexer nesting depth.</param>
    private void UpdateDepth(XamlNode source, char character, ref int braces, ref int brackets)
    {
        braces += character switch { '{' => 1, '}' => -1, _ => 0 };
        brackets += character switch { '[' => 1, ']' => -1, _ => 0 };

        if (braces >= 0 && brackets >= 0)
        {
            return;
        }

        throw _syntax.Error(source, "Binding markup contains unbalanced braces or brackets.");
    }

    /// <summary>Adds an object-valued target policy, retaining runtime target-type conversion.</summary>
    /// <param name="source">The diagnostic location.</param>
    /// <param name="context">The namespace context.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="resourceLookup">The lexical resource lookup.</param>
    /// <param name="properties">The generated initializer assignments.</param>
    /// <param name="name">The policy property name.</param>
    private void AddValuePolicy(XamlNode source, XamlElement context, Dictionary<string, string> values, string resourceLookup, List<string> properties, string name)
    {
        if (!values.Remove(name, out var text))
        {
            return;
        }

        properties.Add($"{name} = {ValuePolicy(source, context, text, resourceLookup)}");
    }

    /// <summary>Emits literals, explicit null values and lexical resource references.</summary>
    /// <param name="source">The diagnostic location.</param>
    /// <param name="context">The namespace context.</param>
    /// <param name="text">The policy value text.</param>
    /// <param name="resourceLookup">The lexical resource lookup.</param>
    /// <returns>The generated object expression.</returns>
    private string ValuePolicy(XamlNode source, XamlElement context, string text, string resourceLookup)
    {
        const string prefix = "{StaticResource ";
        if (text.StartsWith(prefix, StringComparison.Ordinal) && text.EndsWith('}'))
        {
            return ValueResource(source, text[prefix.Length..^1].Trim(), resourceLookup);
        }

        if (text.StartsWith('{') && !text.StartsWith(XamlSyntax.EscapedMarkupPrefix, StringComparison.Ordinal))
        {
            var colon = text.IndexOf(':');
            if (colon > 1 && text.AsSpan(colon + 1).SequenceEqual("Null}") &&
                context.GetNamespaceOfPrefix(text[1..colon]) == XamlSyntax.Language)
            {
                return "null!";
            }

            throw _syntax.Error(source, "Binding value policies support literals, StaticResource and x:Null.");
        }

        return XamlSyntax.QuoteEscapedMarkupString(text);
    }

    /// <summary>Resolves a bounded string-key resource policy.</summary>
    /// <param name="source">The diagnostic location.</param>
    /// <param name="key">The trimmed resource key.</param>
    /// <param name="resourceLookup">The lexical resource lookup.</param>
    /// <returns>The generated resource expression.</returns>
    private string ValueResource(XamlNode source, string key, string resourceLookup)
    {
        if (key.Length == 0 || key.Contains('{', StringComparison.Ordinal) || key.Contains('}', StringComparison.Ordinal) ||
            !resourceLookup.Contains("{0}", StringComparison.Ordinal))
        {
            throw _syntax.Error(source, "Binding value policies require a string resource key and an available lookup.");
        }

        return resourceLookup.Replace("{0}", XamlSyntax.Quote(key), StringComparison.Ordinal);
    }
}
