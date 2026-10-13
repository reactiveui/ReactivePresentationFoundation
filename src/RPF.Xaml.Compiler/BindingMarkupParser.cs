// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Parses the supported Binding markup into a C# expression.</summary>
internal sealed class BindingMarkupParser
{
    /// <summary>The source-located diagnostic helper.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>Initializes a new instance of the <see cref="BindingMarkupParser"/> class.</summary>
    /// <param name="syntax">The source diagnostics.</param>
    internal BindingMarkupParser(XamlSyntax syntax) => _syntax = syntax;

    /// <summary>Parses a Binding extension and returns its complete C# expression.</summary>
    /// <param name="attribute">The binding attribute.</param>
    /// <param name="resourceLookup">A C# lookup expression containing a {0} quoted-key placeholder.</param>
    /// <returns>The generated binding expression.</returns>
    internal string Parse(XAttribute attribute, string resourceLookup)
    {
        var values = ReadOptions(attribute, ExtractBody(attribute));
        var path = values.Remove("Path", out var parsedPath) ? parsedPath : string.Empty;
        var properties = new List<string>();
        AddMode(attribute, values, properties);
        AddUpdateSourceTrigger(attribute, values, properties);
        AddElementName(attribute, values, properties);
        AddRelativeSource(attribute, values, properties);
        AddConverter(attribute, values, resourceLookup, properties);
        AddConverterParameter(attribute, values, properties);
        ValidateOptionNames(attribute, values);
        return BuildExpression(path, properties);
    }

    /// <summary>Builds a binding expression while preserving the legacy compact form for simple paths.</summary>
    /// <param name="path">The binding path.</param>
    /// <param name="properties">The optional binding properties.</param>
    /// <returns>The generated C# expression.</returns>
    private static string BuildExpression(string path, List<string> properties) => properties.Count == 0
        ? $"new global::System.Windows.Data.Binding({XamlSyntax.Quote(path)})"
        : $"new global::System.Windows.Data.Binding({XamlSyntax.Quote(path)}) {{ {string.Join(", ", properties)} }}";

    /// <summary>Checks the outer markup and extracts the extension body.</summary>
    /// <param name="attribute">The binding attribute.</param>
    /// <returns>The trimmed text following the Binding name.</returns>
    private string ExtractBody(XAttribute attribute)
    {
        const string Prefix = "{Binding";
        var text = attribute.Value;
        if (!text.StartsWith(Prefix, StringComparison.Ordinal) || !text.EndsWith('}'))
        {
            throw _syntax.Error(attribute, "Binding markup requires a closing brace.");
        }

        if (text.Length > Prefix.Length + 1 && !char.IsWhiteSpace(text[Prefix.Length]) && text[Prefix.Length] != ',')
        {
            throw _syntax.Error(attribute, "Binding markup requires a separator after Binding.");
        }

        var body = text[Prefix.Length..^1].Trim();
        return body.Length > 0 && body[0] == ',' ? body[1..].TrimStart() : body;
    }

    /// <summary>Reads positional and named options into a duplicate-checked map.</summary>
    /// <param name="attribute">The binding attribute.</param>
    /// <param name="body">The extracted extension body.</param>
    /// <returns>The option map.</returns>
    private Dictionary<string, string> ReadOptions(XAttribute attribute, string body)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var part in SplitOptions(attribute, body))
        {
            var (name, value) = ParseOption(attribute, part);
            if (!values.TryAdd(name, value))
            {
                throw _syntax.Error(attribute, "Binding markup contains a duplicate option.");
            }
        }

        return values;
    }

    /// <summary>Parses one positional path or name-value option.</summary>
    /// <param name="attribute">The binding attribute.</param>
    /// <param name="part">One top-level option.</param>
    /// <returns>The normalized name and value.</returns>
    private (string Name, string Value) ParseOption(XAttribute attribute, string part)
    {
        var option = part.Trim();
        if (option.Length == 0)
        {
            throw _syntax.Error(attribute, "Binding markup contains an empty option.");
        }

        var equals = option.IndexOf('=');
        if (equals < 0)
        {
            return ("Path", option);
        }

        var name = option[..equals].Trim();
        var value = option[(equals + 1)..].Trim();
        if (name.Length == 0 || value.Length == 0)
        {
            throw _syntax.Error(attribute, "Binding markup contains an invalid option.");
        }

        return (name, value);
    }

    /// <summary>Adds a validated binding mode when present.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private void AddMode(XAttribute attribute, Dictionary<string, string> values, List<string> properties)
    {
        if (!values.Remove("Mode", out var mode))
        {
            return;
        }

        if (mode is not ("TwoWay" or "OneWay" or "OneTime" or "OneWayToSource" or "Default"))
        {
            throw _syntax.Error(attribute, $"Unsupported Binding Mode '{mode}'.");
        }

        properties.Add($"Mode = global::System.Windows.Data.BindingMode.{mode}");
    }

    /// <summary>Adds a validated source update trigger when present.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private void AddUpdateSourceTrigger(XAttribute attribute, Dictionary<string, string> values, List<string> properties)
    {
        if (!values.Remove("UpdateSourceTrigger", out var trigger))
        {
            return;
        }

        if (trigger is not ("PropertyChanged" or "LostFocus" or "Explicit" or "Default"))
        {
            throw _syntax.Error(attribute, $"Unsupported UpdateSourceTrigger '{trigger}'.");
        }

        properties.Add($"UpdateSourceTrigger = global::System.Windows.Data.UpdateSourceTrigger.{trigger}");
    }

    /// <summary>Adds a named element source while rejecting ambiguous source options.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private void AddElementName(XAttribute attribute, Dictionary<string, string> values, List<string> properties)
    {
        if (!values.Remove("ElementName", out var name))
        {
            return;
        }

        if (!XamlSyntax.IsIdentifier(name))
        {
            throw _syntax.Error(attribute, "ElementName requires a valid element name.");
        }

        if (values.ContainsKey("Source") || values.ContainsKey("RelativeSource"))
        {
            throw _syntax.Error(attribute, "ElementName cannot be combined with Source or RelativeSource.");
        }

        properties.Add($"ElementName = {XamlSyntax.Quote(name)}");
    }

    /// <summary>Adds the supported templated-parent source when present.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private void AddRelativeSource(XAttribute attribute, Dictionary<string, string> values, List<string> properties)
    {
        if (!values.Remove("RelativeSource", out var source))
        {
            return;
        }

        if (source != "{RelativeSource TemplatedParent}")
        {
            throw _syntax.Error(attribute, "Only RelativeSource={RelativeSource TemplatedParent} is supported.");
        }

        properties.Add("RelativeSource = new global::System.Windows.Data.RelativeSource(global::System.Windows.Data.RelativeSourceMode.TemplatedParent)");
    }

    /// <summary>Adds a converter resolved through the caller's resource lookup.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="resourceLookup">The quoted-key lookup expression format.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private void AddConverter(XAttribute attribute, Dictionary<string, string> values, string resourceLookup, List<string> properties)
    {
        if (!values.Remove("Converter", out var converter))
        {
            return;
        }

        const string ResourcePrefix = "{StaticResource ";
        if (!converter.StartsWith(ResourcePrefix, StringComparison.Ordinal) || !converter.EndsWith('}'))
        {
            throw _syntax.Error(attribute, "Converter requires a {StaticResource Key} value.");
        }

        var key = converter[ResourcePrefix.Length..^1].Trim();
        if (key.Length == 0 || key.Contains('{', StringComparison.Ordinal) || key.Contains('}', StringComparison.Ordinal) || !resourceLookup.Contains("{0}", StringComparison.Ordinal))
        {
            throw _syntax.Error(attribute, "Converter requires a resource key and an available resource lookup.");
        }

        var lookup = resourceLookup.Replace("{0}", XamlSyntax.Quote(key), StringComparison.Ordinal);
        properties.Add($"Converter = (global::System.Windows.Data.IValueConverter){lookup}");
    }

    /// <summary>Adds a string converter parameter when present.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private void AddConverterParameter(XAttribute attribute, Dictionary<string, string> values, List<string> properties)
    {
        if (!values.Remove("ConverterParameter", out var parameter))
        {
            return;
        }

        if (parameter.Contains('{', StringComparison.Ordinal) || parameter.Contains('}', StringComparison.Ordinal))
        {
            throw _syntax.Error(attribute, "ConverterParameter must be a string literal.");
        }

        properties.Add($"ConverterParameter = {XamlSyntax.Quote(parameter)}");
    }

    /// <summary>Rejects option names that were not consumed by supported parsers.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="values">The unconsumed options.</param>
    private void ValidateOptionNames(XAttribute attribute, Dictionary<string, string> values)
    {
        foreach (var name in values.Keys)
        {
            if (name != "Path")
            {
                throw _syntax.Error(attribute, $"Unsupported Binding option '{name}'.");
            }
        }
    }

    /// <summary>Splits options while preserving commas nested inside markup extensions.</summary>
    /// <param name="attribute">The binding attribute for diagnostics.</param>
    /// <param name="body">The markup text after the Binding name.</param>
    /// <returns>The top-level comma-delimited options.</returns>
    private List<string> SplitOptions(XAttribute attribute, string body)
    {
        var result = new List<string>();
        var start = 0;
        var depth = 0;
        for (var index = 0; index < body.Length; index++)
        {
            var character = body[index];
            if (character == '{')
            {
                depth++;
            }
            else if (character == '}')
            {
                depth--;
                if (depth < 0)
                {
                    throw _syntax.Error(attribute, "Binding markup contains unbalanced braces.");
                }
            }
            else if (character == ',' && depth == 0)
            {
                result.Add(body[start..index]);
                start = index + 1;
            }
        }

        if (depth != 0)
        {
            throw _syntax.Error(attribute, "Binding markup contains unbalanced braces.");
        }

        if (body.Length > 0)
        {
            result.Add(body[start..]);
        }

        return result;
    }
}
