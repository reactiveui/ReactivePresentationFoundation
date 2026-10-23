// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace RPF.Xaml.Compiler;

/// <summary>Emits opt-in binding delegates using checked CLR symbols.</summary>
/// <param name="syntax">The source diagnostics.</param>
internal sealed partial class CompiledBindingEmitter(XamlSyntax syntax)
{
    /// <summary>Gets the fully qualified nullable C# symbol format.</summary>
    private static SymbolDisplayFormat TypeFormat => SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(
        SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier |
        SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers |
        SymbolDisplayMiscellaneousOptions.UseSpecialTypes);

    /// <summary>Recognizes any prefix mapped to the XAML language namespace.</summary>
    /// <param name="attribute">The candidate markup.</param>
    /// <returns>Whether this is a compiled binding extension.</returns>
    internal static bool IsMarkup(XamlAttribute attribute)
    {
        var colon = attribute.Value.IndexOf(':');
        return attribute.Value.StartsWith('{') && colon > 1 &&
            attribute.Parent?.GetNamespaceOfPrefix(attribute.Value[1..colon]) == XamlSyntax.Language &&
            attribute.Value.AsSpan(colon + 1).StartsWith("Bind", StringComparison.Ordinal);
    }

    /// <summary>Checks an object declaration for compiled markup.</summary>
    /// <param name="element">The source object.</param>
    /// <returns>Whether any attribute contains compiled markup.</returns>
    internal static bool ContainsMarkup(XamlElement element)
    {
        foreach (var attribute in element.Attributes())
        {
            if (IsMarkup(attribute))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Emits direct typed binding delegates and installs their definition.</summary>
    /// <param name="attribute">The source markup.</param>
    /// <param name="variable">The target local.</param>
    /// <param name="template">Whether the target is in a template.</param>
    /// <param name="resourceLookup">The lexical resource expression.</param>
    /// <returns>The generated statements.</returns>
    internal string Emit(XamlAttribute attribute, string variable, bool template, string resourceLookup)
    {
        var context = attribute.Parent ?? throw syntax.Error(attribute, "x:Bind requires an owning element.");
        var semantic = syntax.Semantics ?? throw syntax.Error(attribute, "x:Bind requires the compiler semantic-input manifest containing Compile and ReferencePath items.");
        var source = SourceType(context, semantic, attribute);
        var options = ReadOptions(attribute);
        var parts = PathParts(attribute, options);

        var plan = new CompiledBindingPath(syntax, semantic, attribute, source, parts);
        plan.ValidateWrite(options);
        var sourceType = source.ToDisplayString(TypeFormat);
        var valueType = plan.ValueType.ToDisplayString(TypeFormat);
        var writer = plan.Writable ? $"static (source, value) => {{ {plan.Write}}}" : "null";
        var expression = $"global::RPF.CompiledBindings.CompiledBinding.Create<{sourceType}, {valueType}>("
            + $"static source => {{ {plan.Read}}}, {writer}, static (source, observer) => {{ {plan.Observe}}})";
        var properties = Options(attribute, options, resourceLookup);

        // The returned definition is initialized through a local because a factory invocation cannot have an object initializer.
        var binding = $"rpfCompiledBinding_{variable}_{attribute.Name.LocalName.Replace('.', '_')}";
        var statements = new StringBuilder($"var {binding} = {expression}; ");
        foreach (var property in properties)
        {
            _ = statements.Append(CultureInfo.InvariantCulture, $"{binding}.{property}; ");
        }

        var target = Target(attribute, context, semantic);
        var receiver = semantic.FindType(XamlTypes.Resolve(context))!;
        var assignment = CompiledBindingSemantics.IsFrameworkElement(receiver)
            ? $"{variable}.{(template ? "SetTemplateBinding" : "SetBinding")}({target}, {binding});"
            : $"global::System.Windows.Data.BindingOperations.SetBinding({variable}, {target}, {binding});";
        _ = statements.Append(assignment);
        return $"\n{syntax.LineDirective(attribute)}\n{statements}\n#line default\n";
    }

    /// <summary>Resolves framework attached members in the default presentation namespace.</summary>
    /// <param name="attribute">The attached attribute.</param>
    /// <param name="context">The namespace context.</param>
    /// <param name="owner">The owner name.</param>
    /// <returns>The qualified owner type.</returns>
    private static string AttachedOwner(XamlAttribute attribute, XamlElement context, string owner) =>
        attribute.Name.Namespace == XamlNamespace.None ? XamlTypes.ResolveType(context, owner) : XamlTypes.ResolveAttachedOwner(attribute, owner);

    /// <summary>Finds the declaration before crossing a template scope boundary.</summary>
    /// <param name="element">The binding target.</param>
    /// <returns>The lexical declaration.</returns>
    private static XamlAttribute? FindDataType(XamlElement element)
    {
        for (var ancestor = element; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (ancestor.Attribute(XamlSyntax.Language + "DataType") is { } declaration)
            {
                return declaration;
            }

            if (ancestor.Name.LocalName is "DataTemplate" or "ControlTemplate")
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>Validates and resolves the lexical source type.</summary>
    /// <param name="context">The namespace context.</param>
    /// <param name="semantic">The symbol context.</param>
    /// <param name="attribute">The binding location.</param>
    /// <returns>The checked source type.</returns>
    private INamedTypeSymbol SourceType(XamlElement context, CompiledBindingSemantics semantic, XamlAttribute attribute)
    {
        var declaration = FindDataType(context) ?? throw syntax.Error(attribute, "x:Bind requires lexical x:DataType; templates require their own declaration.");
        var sourceName = SourceTypeName(declaration);
        var source = semantic.FindType(sourceName) ?? throw syntax.Error(declaration, $"Unknown x:DataType '{declaration.Value}'.");
        if (!source.IsReferenceType || !semantic.Accessible(source))
        {
            throw syntax.Error(declaration, "x:DataType must be an accessible reference type.");
        }

        return source;
    }

    /// <summary>Resolves direct and namespace-aliased type declarations with source diagnostics.</summary>
    /// <param name="declaration">The x:DataType directive.</param>
    /// <returns>The qualified source type name.</returns>
    private string SourceTypeName(XamlAttribute declaration)
    {
        var value = declaration.Value;
        if (value.StartsWith('{'))
        {
            var colon = value.IndexOf(':');
            if (colon < 1 || !value.AsSpan(colon + 1).StartsWith("Type ", StringComparison.Ordinal) || !value.EndsWith('}') ||
                declaration.Parent!.GetNamespaceOfPrefix(value[1..colon]) != XamlSyntax.Language)
            {
                throw syntax.Error(declaration, "x:DataType requires a CLR type name or x:Type reference.");
            }

            value = value[(value.IndexOf(' ') + 1)..^1].Trim();
        }

        try
        {
            return XamlTypes.ResolveType(declaration.Parent!, value);
        }
        catch (InvalidDataException exception)
        {
            throw syntax.Error(declaration, exception.Message);
        }
    }

    /// <summary>Parses options after the namespace-qualified extension name.</summary>
    /// <param name="attribute">The binding markup.</param>
    /// <returns>The duplicate-checked option map.</returns>
    private Dictionary<string, string> ReadOptions(XamlAttribute attribute)
    {
        const int BindNameLength = 5;
        var prefixLength = attribute.Value.IndexOf(':') + BindNameLength;
        var text = attribute.Value;
        if (!text.EndsWith('}') || (text.Length > prefixLength + 1 && !char.IsWhiteSpace(text[prefixLength]) && text[prefixLength] != ','))
        {
            throw syntax.Error(attribute, "x:Bind requires a separator and closing brace.");
        }

        return new BindingMarkupParser(syntax).ReadOptions(attribute, text[prefixLength..^1].Trim().TrimStart(',').Trim());
    }

    /// <summary>Validates the supported dotted-path grammar.</summary>
    /// <param name="attribute">The source location.</param>
    /// <param name="options">The parsed options.</param>
    /// <returns>The member names.</returns>
    private string[] PathParts(XamlAttribute attribute, Dictionary<string, string> options)
    {
        if (!options.Remove("Path", out var path) || path.Length == 0)
        {
            throw syntax.Error(attribute, "x:Bind requires a dotted property or field path.");
        }

        return new CompiledBindingPathParser(syntax, attribute).Parse(path);
    }

    /// <summary>Resolves the actual declaring dependency-property field.</summary>
    /// <param name="attribute">The target attribute.</param>
    /// <param name="context">The namespace context.</param>
    /// <param name="semantic">The symbol context.</param>
    /// <returns>The field expression.</returns>
    private string Target(XamlAttribute attribute, XamlElement context, CompiledBindingSemantics semantic)
    {
        var receiver = semantic.FindType(XamlTypes.Resolve(context));
        if (receiver is null || !CompiledBindingSemantics.IsDependencyObject(receiver))
        {
            throw syntax.Error(attribute, "x:Bind requires a DependencyObject target.");
        }

        var name = attribute.Name.LocalName;
        var dot = name.IndexOf('.');
        var targetName = dot < 0 ? XamlTypes.Resolve(context) : AttachedOwner(attribute, context, name[..dot]);
        var targetType = semantic.FindType(targetName) ?? throw syntax.Error(attribute, $"Unknown x:Bind target type '{targetName}'.");
        var field = semantic.DependencyProperty(targetType, dot < 0 ? name : name[(dot + 1)..])
            ?? throw syntax.Error(attribute, $"x:Bind target '{name}' requires an accessible dependency-property field.");
        return $"{field.ContainingType.ToDisplayString(TypeFormat)}.{field.Name}";
    }
}
