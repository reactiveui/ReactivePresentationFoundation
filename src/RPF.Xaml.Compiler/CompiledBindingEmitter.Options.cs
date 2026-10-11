// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Emits explicit compiled-binding options.</summary>
internal sealed partial class CompiledBindingEmitter
{
    /// <summary>Builds explicit option assignments while preserving runtime defaults.</summary>
    /// <param name="attribute">The markup location.</param>
    /// <param name="options">The parsed options.</param>
    /// <param name="resourceLookup">The resource lookup expression.</param>
    /// <returns>The checked assignments.</returns>
    private List<string> Options(XamlAttribute attribute, Dictionary<string, string> options, string resourceLookup)
    {
        var result = new List<string>();
        foreach (var (name, text) in options)
        {
            result.Add($"{name} = {Option(attribute, name, text, resourceLookup)}");
        }

        return result;
    }

    /// <summary>Converts a supported option to its C# value.</summary>
    /// <param name="attribute">The markup location.</param>
    /// <param name="name">The option name.</param>
    /// <param name="text">The option text.</param>
    /// <param name="resourceLookup">The resource lookup expression.</param>
    /// <returns>The generated expression.</returns>
    private string Option(XamlAttribute attribute, string name, string text, string resourceLookup) => name switch
    {
        "Mode" => Mode(attribute, text),
        "UpdateSourceTrigger" when text is "Default" or "PropertyChanged" or "LostFocus" or "Explicit" => $"global::System.Windows.Data.UpdateSourceTrigger.{text}",
        "Converter" => Converter(attribute, text, resourceLookup),
        "ConverterCulture" => $"global::System.Globalization.CultureInfo.GetCultureInfo({XamlSyntax.Quote(text)})",
        "Source" => ExplicitSource(attribute, text, resourceLookup),
        "ConverterParameter" or "FallbackValue" or "TargetNullValue" => Scalar(attribute, text, resourceLookup),
        "StringFormat" => XamlSyntax.QuoteEscapedMarkupString(text),
        _ => throw syntax.Error(attribute, $"Unsupported x:Bind option or value '{name}={text}'."),
    };

    /// <summary>Requires an explicit object resource or null for a source override.</summary>
    /// <param name="attribute">The markup location.</param>
    /// <param name="text">The source option.</param>
    /// <param name="resourceLookup">The lexical resource lookup.</param>
    /// <returns>The source expression.</returns>
    private string ExplicitSource(XamlAttribute attribute, string text, string resourceLookup) =>
        text.StartsWith('{') && !text.StartsWith(XamlSyntax.EscapedMarkupPrefix, StringComparison.Ordinal)
            ? Scalar(attribute, text, resourceLookup)
            : throw syntax.Error(attribute, "x:Bind Source requires StaticResource or x:Null.");

    /// <summary>Emits a literal, explicit null or lexical resource option.</summary>
    /// <param name="attribute">The markup location.</param>
    /// <param name="text">The option text.</param>
    /// <param name="resourceLookup">The resource lookup expression.</param>
    /// <returns>The value expression.</returns>
    private string Scalar(XamlAttribute attribute, string text, string resourceLookup)
    {
        if (text.StartsWith("{StaticResource ", StringComparison.Ordinal))
        {
            return Resource(attribute, text, resourceLookup);
        }

        if (text.StartsWith('{') && !text.StartsWith(XamlSyntax.EscapedMarkupPrefix, StringComparison.Ordinal))
        {
            var colon = text.IndexOf(':');
            if (colon > 1 && text.AsSpan(colon + 1).SequenceEqual("Null}") &&
                attribute.Parent?.GetNamespaceOfPrefix(text[1..colon]) == XamlSyntax.Language)
            {
                return "null";
            }

            throw syntax.Error(attribute, "x:Bind value options support literals, StaticResource and x:Null.");
        }

        return XamlSyntax.QuoteEscapedMarkupString(text);
    }

    /// <summary>Validates an explicit binding mode.</summary>
    /// <param name="attribute">The markup location.</param>
    /// <param name="text">The mode name.</param>
    /// <returns>The enum expression.</returns>
    private string Mode(XamlAttribute attribute, string text) => text is "Default" or "OneWay" or "TwoWay" or "OneTime" or "OneWayToSource"
        ? $"global::System.Windows.Data.BindingMode.{text}"
        : throw syntax.Error(attribute, $"Unsupported x:Bind Mode '{text}'.");

    /// <summary>Resolves an explicit converter resource.</summary>
    /// <param name="attribute">The markup location.</param>
    /// <param name="text">The converter markup.</param>
    /// <param name="resourceLookup">The resource lookup expression.</param>
    /// <returns>The typed converter expression.</returns>
    private string Converter(XamlAttribute attribute, string text, string resourceLookup) =>
        $"(global::System.Windows.Data.IValueConverter){Resource(attribute, text, resourceLookup)}";

    /// <summary>Resolves a lexical StaticResource value.</summary>
    /// <param name="attribute">The markup location.</param>
    /// <param name="text">The resource markup.</param>
    /// <param name="resourceLookup">The resource lookup expression.</param>
    /// <returns>The resource expression.</returns>
    private string Resource(XamlAttribute attribute, string text, string resourceLookup)
    {
        const string Prefix = "{StaticResource ";
        if (!text.StartsWith(Prefix, StringComparison.Ordinal) || !text.EndsWith('}'))
        {
            throw syntax.Error(attribute, "x:Bind Converter requires a StaticResource reference.");
        }

        var key = text[Prefix.Length..^1].Trim();
        if (key.Length == 0 || key.Contains('{', StringComparison.Ordinal) || key.Contains('}', StringComparison.Ordinal))
        {
            throw syntax.Error(attribute, "x:Bind Converter requires a nonempty resource key.");
        }

        return resourceLookup.Replace("{0}", XamlSyntax.Quote(key), StringComparison.Ordinal);
    }
}
