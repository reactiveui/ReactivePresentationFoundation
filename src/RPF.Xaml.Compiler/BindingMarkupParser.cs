// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Parses the supported Binding markup into a C# expression.</summary>
internal sealed partial class BindingMarkupParser
{
    /// <summary>The canonical ancestor mode name.</summary>
    private const string FindAncestorMode = "FindAncestor";

    /// <summary>The explicit source option name.</summary>
    private const string SourceOption = "Source";

    /// <summary>The relative-source option name.</summary>
    private const string RelativeSourceOption = "RelativeSource";

    /// <summary>The source-located diagnostic helper.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>Initializes a new instance of the <see cref="BindingMarkupParser"/> class.</summary>
    /// <param name="syntax">The source diagnostics.</param>
    internal BindingMarkupParser(XamlSyntax syntax) => _syntax = syntax;

    /// <summary>Parses a Binding extension and returns its complete C# expression.</summary>
    /// <param name="attribute">The binding attribute.</param>
    /// <param name="resourceLookup">A C# lookup expression containing a {0} quoted-key placeholder.</param>
    /// <returns>The generated binding expression.</returns>
    internal string Parse(XamlAttribute attribute, string resourceLookup)
    {
        var values = ReadOptions(attribute, ExtractBody(attribute));
        return ParseOptions(attribute, attribute.Parent ?? throw _syntax.Error(attribute, "Binding requires an owning element."), values, resourceLookup);
    }

    /// <summary>Parses a Binding object element and returns its complete C# expression.</summary>
    /// <param name="element">The binding object element.</param>
    /// <param name="resourceLookup">A C# lookup expression containing a {0} quoted-key placeholder.</param>
    /// <param name="allowKey">Whether a resource declaration may carry x:Key.</param>
    /// <returns>The generated binding expression.</returns>
    internal string Parse(XamlElement element, string resourceLookup, bool allowKey)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var attribute in element.Attributes())
        {
            if (allowKey && attribute.Name == XamlSyntax.Language + "Key")
            {
                continue;
            }

            if (attribute.Name.Namespace != XamlNamespace.None)
            {
                throw _syntax.Error(attribute, "Binding object attributes must be unqualified.");
            }

            values.Add(attribute.Name.LocalName, attribute.Value);
        }

        return ParseOptions(element, element, values, resourceLookup);
    }

    /// <summary>Reads positional and named options into a duplicate-checked map.</summary>
    /// <param name="attribute">The binding attribute.</param>
    /// <param name="body">The extracted extension body.</param>
    /// <returns>The option map.</returns>
    internal Dictionary<string, string> ReadOptions(XamlNode attribute, string body)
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

    /// <summary>Builds a binding expression while preserving the legacy compact form for simple paths.</summary>
    /// <param name="path">The binding path, or null for an omitted XPath path.</param>
    /// <param name="properties">The optional binding properties.</param>
    /// <returns>The generated C# expression.</returns>
    private static string BuildExpression(string? path, List<string> properties)
    {
        var argument = path is null ? string.Empty : XamlSyntax.Quote(path);
        var constructor = $"new global::System.Windows.Data.Binding({argument})";
        return properties.Count == 0 ? constructor : $"{constructor} {{ {string.Join(", ", properties)} }}";
    }

    /// <summary>Checks each component without allocating an enumeration pipeline.</summary>
    /// <param name="parts">The identifier components.</param>
    /// <returns>Whether every component is a supported identifier.</returns>
    private static bool AreIdentifiers(string[] parts)
    {
        foreach (var part in parts)
        {
            if (!XamlSyntax.IsIdentifier(part))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Adds the WPF string format without interpreting its composite-format braces.</summary>
    /// <param name="values">The remaining options.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private static void AddStringFormat(Dictionary<string, string> values, List<string> properties)
    {
        if (!values.Remove("StringFormat", out var format))
        {
            return;
        }

        properties.Add($"StringFormat = {XamlSyntax.Quote(format)}");
    }

    /// <summary>Adds the XPath expression used to select XML source nodes.</summary>
    /// <param name="values">The remaining binding options.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private static void AddXPath(Dictionary<string, string> values, List<string> properties)
    {
        if (!values.Remove("XPath", out var xpath))
        {
            return;
        }

        properties.Add($"XPath = {XamlSyntax.Quote(xpath)}");
    }

    /// <summary>Validates normalized Binding options and builds their shared initializer.</summary>
    /// <param name="source">The source node used for diagnostics.</param>
    /// <param name="context">The namespace context used for nested type references.</param>
    /// <param name="values">The normalized option values.</param>
    /// <param name="resourceLookup">A C# lookup expression containing a {0} quoted-key placeholder.</param>
    /// <returns>The generated binding expression.</returns>
    private string ParseOptions(XamlNode source, XamlElement context, Dictionary<string, string> values, string resourceLookup)
    {
        var hasPath = values.Remove("Path", out var parsedPath);
        var path = parsedPath;
        if (!hasPath && !values.ContainsKey("XPath"))
        {
            path = string.Empty;
        }

        if (values.ContainsKey(SourceOption) && (values.ContainsKey("ElementName") || values.ContainsKey(RelativeSourceOption)))
        {
            throw _syntax.Error(source, "Source cannot be combined with ElementName or RelativeSource.");
        }

        var properties = new List<string>();
        AddMode(source, values, properties);
        AddUpdateSourceTrigger(source, values, properties);
        AddDelay(source, values, properties);
        AddXPath(values, properties);
        AddBooleanOption(source, values, properties, "IsAsync");
        AddBooleanOption(source, values, properties, "NotifyOnSourceUpdated");
        AddBooleanOption(source, values, properties, "NotifyOnTargetUpdated");
        AddValidationOptions(source, values, properties);
        AddBooleanOption(source, values, properties, "BindsDirectlyToSource");
        AddBindingGroupName(source, values, properties);
        AddElementName(source, values, properties);
        AddRelativeSource(source, context, values, properties);
        AddSource(source, values, resourceLookup, properties);
        AddConverter(source, values, resourceLookup, properties);
        AddConverterParameter(source, values, properties);
        AddValuePolicy(source, context, values, resourceLookup, properties, "FallbackValue");
        AddValuePolicy(source, context, values, resourceLookup, properties, "TargetNullValue");
        AddStringFormat(values, properties);
        ValidateOptionNames(source, values);
        return BuildExpression(path, properties);
    }

    /// <summary>Resolves an explicit resource source while retaining the declared binding path.</summary>
    /// <param name="source">The source location.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="resourceLookup">The lexical lookup format.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private void AddSource(XamlNode source, Dictionary<string, string> values, string resourceLookup, List<string> properties)
    {
        if (!values.Remove(SourceOption, out var text))
        {
            return;
        }

        const string prefix = "{StaticResource ";
        if (!text.StartsWith(prefix, StringComparison.Ordinal) || !text.EndsWith('}'))
        {
            throw _syntax.Error(source, "Binding.Source currently requires a StaticResource reference.");
        }

        var key = text[prefix.Length..^1].Trim();
        if (key.Length == 0 || key.Contains('{', StringComparison.Ordinal) || key.Contains('}', StringComparison.Ordinal) ||
            !resourceLookup.Contains("{0}", StringComparison.Ordinal))
        {
            throw _syntax.Error(source, "Binding.Source requires a string resource key and an available lookup.");
        }

        var lookup = resourceLookup.Replace("{0}", XamlSyntax.Quote(key), StringComparison.Ordinal);
        properties.Add($"Source = {lookup}");
    }

    /// <summary>Checks the outer markup and extracts the extension body.</summary>
    /// <param name="attribute">The binding attribute.</param>
    /// <returns>The trimmed text following the Binding name.</returns>
    private string ExtractBody(XamlAttribute attribute)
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

    /// <summary>Parses one positional path or name-value option.</summary>
    /// <param name="attribute">The binding attribute.</param>
    /// <param name="part">One top-level option.</param>
    /// <returns>The normalized name and value.</returns>
    private (string Name, string Value) ParseOption(XamlNode attribute, string part)
    {
        var option = part.Trim();
        if (option.Length == 0)
        {
            throw _syntax.Error(attribute, "Binding markup contains an empty option.");
        }

        var equals = FindSeparator(attribute, option, '=');
        if (equals < 0)
        {
            return ("Path", Unquote(option));
        }

        var name = option[..equals].Trim();
        var value = option[(equals + 1)..].Trim();
        if (name.Length == 0 || value.Length == 0)
        {
            throw _syntax.Error(attribute, "Binding markup contains an invalid option.");
        }

        return (name, Unquote(value));
    }

    /// <summary>Adds a validated binding mode when present.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private void AddMode(XamlNode attribute, Dictionary<string, string> values, List<string> properties)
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
    private void AddUpdateSourceTrigger(XamlNode attribute, Dictionary<string, string> values, List<string> properties)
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

    /// <summary>Adds supported Boolean validation options.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private void AddValidationOptions(XamlNode attribute, Dictionary<string, string> values, List<string> properties)
    {
        AddBooleanOption(attribute, values, properties, "ValidatesOnExceptions");
        AddBooleanOption(attribute, values, properties, "ValidatesOnDataErrors");
        AddBooleanOption(attribute, values, properties, "ValidatesOnNotifyDataErrors");
        AddBooleanOption(attribute, values, properties, "NotifyOnValidationError");
    }

    /// <summary>Adds the non-negative source-update delay shared by markup and object Binding forms.</summary>
    /// <param name="source">The diagnostic source node.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private void AddDelay(XamlNode source, Dictionary<string, string> values, List<string> properties)
    {
        if (!values.Remove("Delay", out var text))
        {
            return;
        }

        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var delay) || delay < 0)
        {
            throw _syntax.Error(source, "Binding option 'Delay' requires a non-negative integer.");
        }

        properties.Add($"Delay = {delay.ToString(CultureInfo.InvariantCulture)}");
    }

    /// <summary>Adds the optional BindingGroup selector shared by markup and object Binding forms.</summary>
    /// <param name="attribute">The source node.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private void AddBindingGroupName(XamlNode attribute, Dictionary<string, string> values, List<string> properties)
    {
        if (!values.Remove("BindingGroupName", out var name))
        {
            return;
        }

        if (name.Contains('{', StringComparison.Ordinal) || name.Contains('}', StringComparison.Ordinal))
        {
            throw _syntax.Error(attribute, "BindingGroupName must be a string literal.");
        }

        properties.Add($"BindingGroupName = {XamlSyntax.Quote(name)}");
    }

    /// <summary>Adds one Boolean binding option with a source-located diagnostic.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="properties">The generated initializer properties.</param>
    /// <param name="name">The option name.</param>
    private void AddBooleanOption(XamlNode attribute, Dictionary<string, string> values, List<string> properties, string name)
    {
        if (!values.Remove(name, out var text))
        {
            return;
        }

        if (!bool.TryParse(text, out var value))
        {
            throw _syntax.Error(attribute, $"Binding option '{name}' requires True or False.");
        }

        properties.Add($"{name} = {value.ToString().ToLowerInvariant()}");
    }

    /// <summary>Adds a named element source while rejecting ambiguous source options.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private void AddElementName(XamlNode attribute, Dictionary<string, string> values, List<string> properties)
    {
        if (!values.Remove("ElementName", out var name))
        {
            return;
        }

        if (!XamlSyntax.IsIdentifier(name))
        {
            throw _syntax.Error(attribute, "ElementName requires a valid element name.");
        }

        if (values.ContainsKey(SourceOption) || values.ContainsKey(RelativeSourceOption))
        {
            throw _syntax.Error(attribute, "ElementName cannot be combined with Source or RelativeSource.");
        }

        properties.Add($"ElementName = {XamlSyntax.Quote(name)}");
    }

    /// <summary>Adds a shared relative-source mode when present.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="context">The namespace context used for ancestor type references.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private void AddRelativeSource(XamlNode attribute, XamlElement context, Dictionary<string, string> values, List<string> properties)
    {
        if (!values.Remove(RelativeSourceOption, out var source))
        {
            return;
        }

        var options = ReadOptions(attribute, ExtractRelativeBody(attribute, source));
        var mode = ReadRelativeMode(attribute, options);
        var expression = mode == FindAncestorMode
            ? BuildAncestorSource(attribute, context, options)
            : $"new global::System.Windows.Data.RelativeSource(global::System.Windows.Data.RelativeSourceMode.{mode})";
        if (options.Count != 0)
        {
            throw _syntax.Error(attribute, "Unsupported RelativeSource option.");
        }

        properties.Add($"RelativeSource = {expression}");
    }

    /// <summary>Accepts whitespace or comma separators without accepting extension-name prefixes.</summary>
    /// <param name="attribute">The source binding attribute.</param>
    /// <param name="source">The complete relative-source extension.</param>
    /// <returns>The trimmed extension body.</returns>
    private string ExtractRelativeBody(XamlNode attribute, string source)
    {
        const string prefix = "{RelativeSource";
        if (!source.StartsWith(prefix, StringComparison.Ordinal) || !source.EndsWith('}'))
        {
            throw _syntax.Error(attribute, "RelativeSource requires a relative-source markup extension.");
        }

        if (source.Length > prefix.Length + 1 && !char.IsWhiteSpace(source[prefix.Length]) && source[prefix.Length] != ',')
        {
            throw _syntax.Error(attribute, "RelativeSource markup requires a separator after RelativeSource.");
        }

        var body = source[prefix.Length..^1].Trim();
        return body.Length > 0 && body[0] == ',' ? body[1..].TrimStart() : body;
    }

    /// <summary>Selects a positional, named or ancestor-implied relative mode.</summary>
    /// <param name="attribute">The source binding attribute.</param>
    /// <param name="options">The remaining relative-source options.</param>
    /// <returns>The supported relative mode name.</returns>
    private string ReadRelativeMode(XamlNode attribute, Dictionary<string, string> options)
    {
        var positional = options.Remove("Path", out var mode);
        if (options.Remove("Mode", out var named))
        {
            if (positional)
            {
                throw _syntax.Error(attribute, "RelativeSource markup contains a duplicate Mode.");
            }

            mode = named;
        }

        mode ??= options.ContainsKey("AncestorType") || options.ContainsKey("AncestorLevel") ? FindAncestorMode : string.Empty;
        if (mode is not ("Self" or "TemplatedParent" or "PreviousData" or FindAncestorMode))
        {
            throw _syntax.Error(attribute, "Unsupported RelativeSource Mode.");
        }

        return mode;
    }

    /// <summary>Resolves ancestor qualifiers using the owning XAML namespace context.</summary>
    /// <param name="attribute">The source binding attribute.</param>
    /// <param name="context">The namespace context used for ancestor type references.</param>
    /// <param name="options">The remaining relative-source options.</param>
    /// <returns>The ancestor constructor expression.</returns>
    private string BuildAncestorSource(XamlNode attribute, XamlElement context, Dictionary<string, string> options)
    {
        if (!options.Remove("AncestorType", out var ancestorType))
        {
            throw _syntax.Error(attribute, "FindAncestor requires an AncestorType.");
        }

        var level = 1;
        if (options.Remove("AncestorLevel", out var text) &&
            (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out level) || level < 1))
        {
            throw _syntax.Error(attribute, "AncestorLevel must be a positive integer.");
        }

        var type = ResolveAncestorType(attribute, context, ancestorType);
        return $"new global::System.Windows.Data.RelativeSource(global::System.Windows.Data.RelativeSourceMode.FindAncestor, typeof({type}), {level.ToString(CultureInfo.InvariantCulture)})";
    }

    /// <summary>Validates the bounded type-name grammar before resolving its actual XML namespace.</summary>
    /// <param name="attribute">The source binding attribute.</param>
    /// <param name="parent">The owning XAML element.</param>
    /// <param name="value">The plain or x:Type ancestor name.</param>
    /// <returns>The qualified ancestor type.</returns>
    private string ResolveAncestorType(XamlNode attribute, XamlElement parent, string value)
    {
        var name = ExtractAncestorType(attribute, parent, value);
        var parts = name.Split(':');
        if (parts.Length > 2 || !AreIdentifiers(parts))
        {
            throw _syntax.Error(attribute, "AncestorType requires a valid XML type name.");
        }

        var ns = parts.Length == 1 ? parent.GetDefaultNamespace() : parent.GetNamespaceOfPrefix(parts[0]);
        if (ns is not { NamespaceName.Length: > 0 } declared)
        {
            throw _syntax.Error(attribute, "AncestorType uses an unknown XML namespace prefix.");
        }

        ValidateAncestorNamespace(attribute, declared.NamespaceName);
        try
        {
            return XamlTypes.ResolveType(parent, name);
        }
        catch (InvalidDataException failure)
        {
            throw _syntax.Error(attribute, failure.Message);
        }
    }

    /// <summary>Unwraps the supported x:Type extension while rejecting malformed nested markup.</summary>
    /// <param name="attribute">The source binding attribute.</param>
    /// <param name="context">The namespace context used for the x:Type prefix.</param>
    /// <param name="value">The ancestor type option.</param>
    /// <returns>The type's XML qualified name.</returns>
    private string ExtractAncestorType(XamlNode attribute, XamlElement context, string value)
    {
        if (!value.StartsWith('{'))
        {
            return value.Trim();
        }

        if (!value.EndsWith('}'))
        {
            throw _syntax.Error(attribute, "AncestorType requires a valid x:Type extension.");
        }

        var body = value[1..^1].Trim();
        var separator = 0;
        while (separator < body.Length && !char.IsWhiteSpace(body[separator]))
        {
            separator++;
        }

        var extension = body[..separator].Split(':');
        if (extension.Length != 2 || !XamlSyntax.IsIdentifier(extension[0]) || extension[1] != "Type" ||
            context.GetNamespaceOfPrefix(extension[0]) != XamlSyntax.Language)
        {
            throw _syntax.Error(attribute, "AncestorType requires a valid x:Type extension.");
        }

        return body[separator..].Trim();
    }

    /// <summary>Rejects malformed CLR namespace text before it can become generated C#.</summary>
    /// <param name="attribute">The source binding attribute.</param>
    /// <param name="value">The declared XML namespace.</param>
    private void ValidateAncestorNamespace(XamlNode attribute, string value)
    {
        const string prefix = "clr-namespace:";
        if (!value.StartsWith(prefix, StringComparison.Ordinal))
        {
            return;
        }

        if (AreIdentifiers(value[prefix.Length..].Split(';')[0].Split('.')))
        {
            return;
        }

        throw _syntax.Error(attribute, "AncestorType uses an invalid CLR namespace.");
    }

    /// <summary>Adds a converter resolved through the caller's resource lookup.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="resourceLookup">The quoted-key lookup expression format.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private void AddConverter(XamlNode attribute, Dictionary<string, string> values, string resourceLookup, List<string> properties)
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
        properties.Add($"Converter = (global::System.Windows.Data.IValueConverter)({lookup})");
    }

    /// <summary>Adds a string converter parameter when present.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="values">The remaining options.</param>
    /// <param name="properties">The generated initializer properties.</param>
    private void AddConverterParameter(XamlNode attribute, Dictionary<string, string> values, List<string> properties)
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
    private void ValidateOptionNames(XamlNode attribute, Dictionary<string, string> values)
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
    private List<string> SplitOptions(XamlNode attribute, string body)
    {
        var result = new List<string>();
        var start = 0;
        while (start < body.Length)
        {
            var separator = FindSeparator(attribute, body[start..], ',');
            if (separator < 0)
            {
                result.Add(body[start..]);
                return result;
            }

            result.Add(body[start..(start + separator)]);
            start += separator + 1;
            if (start == body.Length)
            {
                throw _syntax.Error(attribute, "Binding markup contains an empty option.");
            }
        }

        return result;
    }
}
