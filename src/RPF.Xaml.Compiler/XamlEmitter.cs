// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Emits object construction and property-element statements.</summary>
internal sealed class XamlEmitter
{
    /// <summary>The optional template target attribute.</summary>
    internal const string TargetTypeAttribute = "TargetType";

    /// <summary>The diagnostics for the source page.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>The attribute emitter sharing this page's output buffers.</summary>
    private readonly AttributeEmitter _attributes;

    /// <summary>The next generated local identifier.</summary>
    private int _nextId;

    /// <summary>Initializes a new instance of the <see cref="XamlEmitter"/> class.</summary>
    /// <param name="syntax">The source page diagnostics.</param>
    internal XamlEmitter(XamlSyntax syntax)
    {
        _syntax = syntax;
        _attributes = new(syntax, Statements, Fields);
    }

    /// <summary>Gets initialization statements in source traversal order.</summary>
    internal StringBuilder Statements { get; } = new();

    /// <summary>Gets fields for named source elements.</summary>
    internal StringBuilder Fields { get; } = new();

    /// <summary>Emits an element and its children, returning its C# variable.</summary>
    /// <param name="element">The visual element to emit.</param>
    /// <param name="existing">An existing instance name, or null to create an instance.</param>
    /// <param name="template">True when traversing a template factory.</param>
    /// <returns>The generated or existing C# variable.</returns>
    internal string Emit(XElement element, string? existing, bool template)
    {
        var type = TypeName(element);
        var variable = existing ?? NextVariable();
        if (existing is null)
        {
            _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"var {variable} = new {type}();");
        }

        foreach (var attribute in element.Attributes())
        {
            if (!attribute.IsNamespaceDeclaration)
            {
                _attributes.Emit(element, attribute, type, variable, template);
            }
        }

        EmitChildren(element, variable, template);
        ValidateText(element);
        return variable;
    }

    /// <summary>Produces a unique local identifier within the page.</summary>
    /// <returns>The generated local variable name.</returns>
    private string NextVariable()
    {
        var variable = $"rpf{_nextId.ToString(CultureInfo.InvariantCulture)}";
        _nextId++;
        return variable;
    }

    /// <summary>Resolves one supported presentation element to its C# type.</summary>
    /// <param name="element">The source visual element.</param>
    /// <returns>The qualified runtime type name.</returns>
    private string TypeName(XElement element)
    {
        if (element.Name.NamespaceName != "http://schemas.microsoft.com/winfx/2006/xaml/presentation")
        {
            throw _syntax.Error(element, "Unsupported XML namespace.");
        }

        return element.Name.LocalName switch
        {
            "Application" or "Window" => $"global::System.Windows.{element.Name.LocalName}",
            "Grid" or "StackPanel" or "Border" or "Button" or "TextBlock" or "ContentPresenter" => $"global::System.Windows.Controls.{element.Name.LocalName}",
            _ => throw _syntax.Error(element, $"Unsupported element '{element.Name.LocalName}'."),
        };
    }

    /// <summary>Emits child visuals and supported property elements.</summary>
    /// <param name="element">The containing visual.</param>
    /// <param name="variable">The containing C# variable.</param>
    /// <param name="template">True inside a template factory.</param>
    private void EmitChildren(XElement element, string variable, bool template)
    {
        foreach (var child in element.Elements())
        {
            if (child.Name.LocalName.Contains('.', StringComparison.Ordinal))
            {
                EmitProperty(element, child, variable);
                continue;
            }

            var nested = Emit(child, null, template);
            var member = element.Name.LocalName switch
            {
                "Grid" or "StackPanel" => "Children.Add",
                "Border" => "Child",
                "Window" or "Button" or "ContentPresenter" => "Content",
                _ => throw _syntax.Error(child, "This element cannot contain children."),
            };
            _ = Statements.AppendLine(member == "Children.Add" ? $"{variable}.{member}({nested});" : $"{variable}.{member} = {nested};");
        }
    }

    /// <summary>Compiles an empty resource property or one control template.</summary>
    /// <param name="element">The owning visual.</param>
    /// <param name="child">The property element.</param>
    /// <param name="variable">The owning C# variable.</param>
    private void EmitProperty(XElement element, XElement child, string variable)
    {
        const string UnsupportedProperty = "Unsupported property element.";
        var property = child.Name.LocalName.Split('.')[1];
        if (property == "Resources" && !child.HasElements)
        {
            return;
        }

        if (property != "Template")
        {
            throw _syntax.Error(child, UnsupportedProperty);
        }

        var controlTemplate = _syntax.SingleChild(child, UnsupportedProperty);
        if (controlTemplate.Name.LocalName != "ControlTemplate")
        {
            throw _syntax.Error(child, UnsupportedProperty);
        }

        var visualRoot = ValidateTemplate(element, controlTemplate);
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.Template = new global::System.Windows.Controls.ControlTemplate {{ Factory = owner => {{");
        var visual = Emit(visualRoot, null, true);
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"return {visual}; }} }};");
    }

    /// <summary>Requires a single template visual and a matching optional target.</summary>
    /// <param name="element">The owning visual.</param>
    /// <param name="controlTemplate">The template declaration.</param>
    /// <returns>The template visual root.</returns>
    private XElement ValidateTemplate(XElement element, XElement controlTemplate)
    {
        const string InvalidTemplate = "ControlTemplate requires one visual root and optional TargetType.";
        foreach (var attribute in controlTemplate.Attributes())
        {
            if (!attribute.IsNamespaceDeclaration && attribute.Name.LocalName != TargetTypeAttribute)
            {
                throw _syntax.Error(controlTemplate, InvalidTemplate);
            }
        }

        var visualRoot = _syntax.SingleChild(controlTemplate, InvalidTemplate);
        if (controlTemplate.Attribute(TargetTypeAttribute) is { } targetType && targetType.Value != element.Name.LocalName)
        {
            throw _syntax.Error(targetType, "ControlTemplate TargetType must match its control.");
        }

        return visualRoot;
    }

    /// <summary>Rejects non-whitespace text content.</summary>
    /// <param name="element">The visual being validated.</param>
    private void ValidateText(XElement element)
    {
        foreach (var node in element.Nodes())
        {
            if (node is XText text && !string.IsNullOrWhiteSpace(text.Value))
            {
                throw _syntax.Error(element, "Text nodes require an explicit Text or Content attribute.");
            }
        }
    }
}
