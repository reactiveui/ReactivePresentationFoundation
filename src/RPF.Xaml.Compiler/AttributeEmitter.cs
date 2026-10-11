// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Emits named fields, event adapters, bindings, and scalar assignments.</summary>
internal sealed class AttributeEmitter
{
    /// <summary>The dynamic resource markup prefix.</summary>
    private const string DynamicResourcePrefix = "{DynamicResource ";

    /// <summary>The static resource markup prefix.</summary>
    private const string StaticResourcePrefix = "{StaticResource ";

    /// <summary>The source page diagnostics.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>The emitted initialization statements.</summary>
    private readonly StringBuilder _statements;

    /// <summary>The named-element fields.</summary>
    private readonly StringBuilder _fields;

    /// <summary>The assignments evaluated after parent resources become available.</summary>
    private readonly StringBuilder _deferredStatements;

    /// <summary>The scalar value parser.</summary>
    private readonly AttributeValues _values;

    /// <summary>Initializes a new instance of the <see cref="AttributeEmitter"/> class.</summary>
    /// <param name="syntax">The source page diagnostics.</param>
    /// <param name="statements">The initialization statement buffer.</param>
    /// <param name="fields">The named-element field buffer.</param>
    /// <param name="deferredStatements">The assignments requiring a completed visual tree.</param>
    internal AttributeEmitter(XamlSyntax syntax, StringBuilder statements, StringBuilder fields, StringBuilder deferredStatements)
    {
        _syntax = syntax;
        _statements = statements;
        _fields = fields;
        _deferredStatements = deferredStatements;
        _values = new(syntax);
    }

    /// <summary>Gets or sets the dictionary captured by a resource template factory.</summary>
    internal string? ResourceLookup { get; set; }

    /// <summary>Emits one non-namespace attribute.</summary>
    /// <param name="element">The owning visual.</param>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="type">The qualified runtime type.</param>
    /// <param name="variable">The owning C# variable.</param>
    /// <param name="template">True inside a template factory.</param>
    internal void Emit(XElement element, XAttribute attribute, string type, string variable, bool template)
    {
        var name = attribute.Name.LocalName;
        if (attribute.Name.Namespace == XamlSyntax.Language)
        {
            EmitLanguage(attribute, type, variable, template);
            return;
        }

        if (attribute.Name.Namespace != XNamespace.None)
        {
            throw _syntax.Error(attribute, "Namespaced attributes are not supported.");
        }

        if (name == "Click")
        {
            EmitClick(attribute, variable);
            return;
        }

        if (name == XamlEmitter.TargetTypeAttribute && element.Name.LocalName == "ControlTemplate")
        {
            return;
        }

        if (attribute.Value.StartsWith("{Binding", StringComparison.Ordinal))
        {
            EmitBinding(attribute, variable);
            return;
        }

        const string TemplateBindingPrefix = "{TemplateBinding ";
        if (attribute.Value.StartsWith(TemplateBindingPrefix, StringComparison.Ordinal))
        {
            EmitTemplateBinding(attribute, variable, template);
            return;
        }

        if (attribute.Value.StartsWith(StaticResourcePrefix, StringComparison.Ordinal) || attribute.Value.StartsWith(DynamicResourcePrefix, StringComparison.Ordinal))
        {
            EmitResource(attribute, type, variable, template);
            return;
        }

        _ = _statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.{name} = {_values.Parse(attribute)};");
    }

    /// <summary>Emits a property binding to a template owner.</summary>
    /// <param name="attribute">The binding attribute.</param>
    /// <param name="variable">The target variable.</param>
    /// <param name="template">Whether the attribute belongs to a template.</param>
    private void EmitTemplateBinding(XAttribute attribute, string variable, bool template)
    {
        const string TemplateBindingPrefix = "{TemplateBinding ";
        if (!template || !attribute.Value.EndsWith('}'))
        {
            throw _syntax.Error(attribute, "TemplateBinding requires a template and a closing brace.");
        }

        var path = attribute.Value[TemplateBindingPrefix.Length..^1].Trim();
        if (!XamlSyntax.IsIdentifier(path))
        {
            throw _syntax.Error(attribute, "TemplateBinding requires a property name.");
        }

        _ = _statements.Append(
            CultureInfo.InvariantCulture,
            $"{variable}.SetBinding({XamlSyntax.Quote(attribute.Name.LocalName)}, new global::System.Windows.Data.Binding({XamlSyntax.Quote(path)}) ");
        _ = _statements.AppendLine("{ RelativeSource = new global::System.Windows.Data.RelativeSource(global::System.Windows.Data.RelativeSourceMode.TemplatedParent) });");
    }

    /// <summary>Emits an x:Name field or ignores the page's x:Class.</summary>
    /// <param name="attribute">The source language attribute.</param>
    /// <param name="type">The element's runtime type.</param>
    /// <param name="variable">The element's C# variable.</param>
    /// <param name="template">True inside a template factory.</param>
    private void EmitLanguage(XAttribute attribute, string type, string variable, bool template)
    {
        var name = attribute.Name.LocalName;
        if (name is "Class" or "Key")
        {
            return;
        }

        if (name != "Name")
        {
            throw _syntax.Error(attribute, $"Unsupported x:{name}.");
        }

        if (template)
        {
            throw _syntax.Error(attribute, "x:Name inside templates is not supported yet.");
        }

        if (!XamlSyntax.IsIdentifier(attribute.Value))
        {
            throw _syntax.Error(attribute, "x:Name must be a valid identifier.");
        }

        _ = _fields.AppendLine(CultureInfo.InvariantCulture, $"internal {type} {attribute.Value} = null!;");
        _ = _statements.AppendLine(CultureInfo.InvariantCulture, $"{attribute.Value} = {variable}; {variable}.Name = {XamlSyntax.Quote(attribute.Value)};");
    }

    /// <summary>Emits the nullable-sender adapter for a named click method.</summary>
    /// <param name="attribute">The click handler attribute.</param>
    /// <param name="variable">The sender visual's variable.</param>
    private void EmitClick(XAttribute attribute, string variable)
    {
        if (!XamlSyntax.IsIdentifier(attribute.Value))
        {
            throw _syntax.Error(attribute, "Click requires a method name.");
        }

        _ = _statements.AppendLine(
            CultureInfo.InvariantCulture,
            $"{variable}.Click += (rpfSender, rpfEventArgs) => this.{attribute.Value}(rpfSender ?? {variable}, rpfEventArgs);");
    }

    /// <summary>Emits a resource lookup or a live property reference.</summary>
    /// <param name="attribute">The resource attribute.</param>
    /// <param name="type">The owning type.</param>
    /// <param name="variable">The owning variable.</param>
    /// <param name="template">Whether the variable belongs to a template factory.</param>
    private void EmitResource(XAttribute attribute, string type, string variable, bool template)
    {
        var dynamic = attribute.Value.StartsWith(DynamicResourcePrefix, StringComparison.Ordinal);
        var prefix = dynamic ? DynamicResourcePrefix : StaticResourcePrefix;
        if (!attribute.Value.EndsWith('}'))
        {
            throw _syntax.Error(attribute, "Resource markup requires a closing brace.");
        }

        var key = attribute.Value[prefix.Length..^1].Trim();
        if (key.Length == 0 || key.Contains('{', StringComparison.Ordinal))
        {
            throw _syntax.Error(attribute, "Resource markup requires a string key.");
        }

        var property = attribute.Name.LocalName;
        if (dynamic)
        {
            _ = _statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.SetResourceReference({type}.{property}Property, {XamlSyntax.Quote(key)});");
            return;
        }

        var valueType = ResourceValueType(attribute);
        var statements = template ? _statements : _deferredStatements;
        var lookup = ResourceLookup is { } dictionary
            ? $"{dictionary}[{XamlSyntax.Quote(key)}]"
            : $"{variable}.FindResource({XamlSyntax.Quote(key)})";
        _ = statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.{property} = ({valueType}){lookup};");
    }

    /// <summary>Maps resource assignments to their CLR types.</summary>
    /// <param name="attribute">The resource attribute.</param>
    /// <returns>The fully qualified cast type.</returns>
    private string ResourceValueType(XAttribute attribute) => attribute.Name.LocalName switch
    {
        "Background" or "Foreground" or "BorderBrush" => "global::System.Windows.Media.Brush",
        "Style" => "global::System.Windows.Style",
        "Template" => "global::System.Windows.Controls.ControlTemplate",
        "ContentTemplate" or "ItemTemplate" => "global::System.Windows.DataTemplate",
        "Content" or "DataContext" => "object",
        "Text" or "Title" => "string",
        "Width" or "Height" or "FontSize" => "double",
        "Margin" or "Padding" => "global::System.Windows.Thickness",
        _ => throw _syntax.Error(attribute, "Unsupported resource property."),
    };

    /// <summary>Emits a supported binding and optional templated-parent source.</summary>
    /// <param name="attribute">The binding attribute.</param>
    /// <param name="variable">The bound visual's variable.</param>
    private void EmitBinding(XAttribute attribute, string variable)
    {
        const string BindingPrefix = "{Binding";
        const string PathPrefix = "Path=";
        var path = attribute.Value[BindingPrefix.Length..].Trim().TrimEnd('}').Trim();
        var relative = path.Contains("RelativeSource", StringComparison.Ordinal);
        if (relative)
        {
            path = ParseRelativePath(attribute, path);
        }

        if (path.StartsWith(PathPrefix, StringComparison.Ordinal))
        {
            path = path[PathPrefix.Length..];
        }

        if (path.Contains(',', StringComparison.Ordinal) || path.Contains('{', StringComparison.Ordinal) || path.Length == 0 || !attribute.Value.EndsWith('}'))
        {
            throw _syntax.Error(attribute, "Unsupported Binding syntax.");
        }

        _ = _statements.Append(
            CultureInfo.InvariantCulture,
            $"{variable}.SetBinding({XamlSyntax.Quote(attribute.Name.LocalName)}, new global::System.Windows.Data.Binding({XamlSyntax.Quote(path)})");
        if (relative)
        {
            _ = _statements.Append(" { RelativeSource = new global::System.Windows.Data.RelativeSource(global::System.Windows.Data.RelativeSourceMode.TemplatedParent) }");
        }

        _ = _statements.AppendLine(");");
    }

    /// <summary>Accepts only the supported templated-parent relative source.</summary>
    /// <param name="attribute">The source binding attribute.</param>
    /// <param name="path">The binding text after its opening prefix.</param>
    /// <returns>The binding path before the relative-source clause.</returns>
    private string ParseRelativePath(XAttribute attribute, string path)
    {
        const int RelativeParts = 2;
        var parts = path.Split(',');
        if (parts.Length != RelativeParts || parts[1].Trim() != "RelativeSource={RelativeSource TemplatedParent")
        {
            throw _syntax.Error(attribute, "Only RelativeSource={RelativeSource TemplatedParent} is supported.");
        }

        return parts[0].Trim();
    }
}
