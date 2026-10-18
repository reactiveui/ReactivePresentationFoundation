// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Emits canonical Binding object elements and their ordered validation rules.</summary>
internal sealed class BindingElementEmitter
{
    /// <summary>The canonical Binding element name.</summary>
    private static readonly XName BindingName = XName.Get("Binding", XamlTypes.PresentationNamespace);

    /// <summary>The canonical validation-rule collection property name.</summary>
    private static readonly XName ValidationRulesName = XName.Get("Binding.ValidationRules", XamlTypes.PresentationNamespace);

    /// <summary>The framework validation-rule elements that can be proven without loading application assemblies.</summary>
    private static readonly HashSet<string> FrameworkRules =
    [
        with(comparer: StringComparer.Ordinal),
        "DataErrorValidationRule", "ExceptionValidationRule",
    ];

    /// <summary>The built-in attached properties whose declared owner must be retained.</summary>
    private static readonly HashSet<string> AttachedBindingTargets =
    [
        with(comparer: StringComparer.Ordinal),
        "Canvas.Left", "Canvas.Top", "Canvas.Right", "Canvas.Bottom",
        "DockPanel.Dock", "Panel.ZIndex",
        "Grid.Row", "Grid.Column", "Grid.RowSpan", "Grid.ColumnSpan",
        "TextSearch.Text", "TextSearch.TextPath",
        "ScrollViewer.HorizontalScrollBarVisibility", "ScrollViewer.VerticalScrollBarVisibility", "ScrollViewer.CanContentScroll",
        "KeyboardNavigation.TabIndex", "KeyboardNavigation.IsTabStop", "KeyboardNavigation.TabNavigation",
        "KeyboardNavigation.ControlTabNavigation", "KeyboardNavigation.DirectionalNavigation",
        "FocusManager.IsFocusScope", "FocusManager.FocusedElement",
    ];

    /// <summary>The source diagnostics.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>The shared page emitter.</summary>
    private readonly XamlEmitter _emitter;

    /// <summary>The shared Binding option parser.</summary>
    private readonly BindingMarkupParser _parser;

    /// <summary>Initializes a new instance of the <see cref="BindingElementEmitter"/> class.</summary>
    /// <param name="syntax">The source diagnostics.</param>
    /// <param name="emitter">The shared page emitter.</param>
    internal BindingElementEmitter(XamlSyntax syntax, XamlEmitter emitter)
    {
        _syntax = syntax;
        _emitter = emitter;
        _parser = new(syntax);
    }

    /// <summary>Emits a Binding used as the value of a dependency-property element.</summary>
    /// <param name="property">The owner-qualified property element.</param>
    /// <param name="target">The bound element variable.</param>
    /// <param name="template">Whether the binding belongs to template content.</param>
    /// <returns>Whether the property contained a Binding object element.</returns>
    internal bool EmitProperty(XElement property, string target, bool template)
    {
        if (property.Name.LocalName.EndsWith(".Resources", StringComparison.Ordinal))
        {
            return false;
        }

        var binding = FindBindingChild(property);
        if (binding is null)
        {
            return false;
        }

        ValidateWhitespace(property, "A binding property element cannot contain text.");
        ValidateSoleChild(property, binding);

        var parts = property.Name.LocalName.Split('.');
        if (parts.Length != 2 || !XamlSyntax.IsIdentifier(parts[0]) || !XamlSyntax.IsIdentifier(parts[1]))
        {
            throw _syntax.Error(property, "A binding property element requires an owner-qualified property name.");
        }

        ValidateSingleAssignment(property, parts[1]);
        var lookup = _emitter.ResourceLookup is { } dictionary
            ? $"{dictionary}[{{0}}]"
            : _emitter.SceneLookup(binding, "{0}") ?? $"{target}.FindResource({{0}})";
        var value = EmitObject(binding, lookup, allowKey: false, template);
        var method = template ? "SetTemplateBinding" : "SetBinding";
        var bindingTarget = BindingTarget(property.Name.LocalName, parts[1]);
        _ = _emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"{target}.{method}({bindingTarget}, {value});");
        return true;
    }

    /// <summary>Emits one Binding object and populates its read-only validation-rule collection.</summary>
    /// <param name="binding">The Binding element.</param>
    /// <param name="resourceLookup">The resource lookup used by Binding options.</param>
    /// <param name="allowKey">Whether the Binding is a keyed dictionary resource.</param>
    /// <param name="template">Whether rule objects belong to template content.</param>
    /// <returns>The generated Binding variable.</returns>
    internal string EmitObject(XElement binding, string resourceLookup, bool allowKey, bool template)
    {
        if (binding.Name != BindingName)
        {
            throw _syntax.Error(binding, "Expected a Binding object element.");
        }

        ValidateWhitespace(binding, "Binding object elements cannot contain direct text.");
        XElement? validationRules = null;
        foreach (var child in binding.Elements())
        {
            if (child.Name != ValidationRulesName)
            {
                throw _syntax.Error(child, "Binding supports only the Binding.ValidationRules property element.");
            }

            if (validationRules is not null)
            {
                throw _syntax.Error(child, "Binding.ValidationRules can be specified only once.");
            }

            validationRules = child;
        }

        var variable = _emitter.NextVariable();
        var expression = _parser.Parse(binding, resourceLookup, allowKey);
        _ = _emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"var {variable} = {expression};");
        if (validationRules is not null)
        {
            EmitRules(validationRules, variable, template);
        }

        return variable;
    }

    /// <summary>Preserves the declared dependency-property owner for supported attached properties.</summary>
    /// <param name="ownerQualifiedName">The owner-qualified source property name.</param>
    /// <param name="propertyName">The unqualified target property name.</param>
    /// <returns>The dependency-property expression or quoted CLR property name.</returns>
    private static string BindingTarget(string ownerQualifiedName, string propertyName)
    {
        if (ownerQualifiedName.StartsWith("KeyboardNavigation.", StringComparison.Ordinal))
        {
            return $"global::System.Windows.Input.{ownerQualifiedName}Property";
        }

        if (ownerQualifiedName.StartsWith("FocusManager.", StringComparison.Ordinal))
        {
            return $"global::System.Windows.Input.{ownerQualifiedName}Property";
        }

        return AttachedBindingTargets.Contains(ownerQualifiedName) || ownerQualifiedName.StartsWith("ToolTipService.", StringComparison.Ordinal)
            ? $"global::System.Windows.Controls.{ownerQualifiedName}Property"
            : XamlSyntax.Quote(propertyName);
    }

    /// <summary>Normalizes supported assignment spellings to the same dependency-property identity.</summary>
    /// <param name="owner">The element receiving the assignment.</param>
    /// <param name="ownerQualifiedName">The source name, including an attached owner when present.</param>
    /// <param name="propertyName">The instance property name or original attribute name.</param>
    /// <returns>The canonical target used only for duplicate-assignment validation.</returns>
    private static string AssignmentTarget(XElement owner, string ownerQualifiedName, string propertyName)
    {
        if (propertyName == "ToolTip" && !XamlTypes.IsCustomClrElement(owner))
        {
            return BindingTarget("ToolTipService.ToolTip", propertyName);
        }

        return propertyName is "HorizontalScrollBarVisibility" or "VerticalScrollBarVisibility" or "CanContentScroll" &&
            XamlTypes.Resolve(owner) == "global::System.Windows.Controls.ScrollViewer"
            ? BindingTarget($"ScrollViewer.{propertyName}", propertyName)
            : BindingTarget(ownerQualifiedName, propertyName);
    }

    /// <summary>Finds the sole Binding child without claiming unrelated property elements.</summary>
    /// <param name="property">The candidate property element.</param>
    /// <returns>The Binding child, or null when this emitter does not apply.</returns>
    private XElement? FindBindingChild(XElement property)
    {
        XElement? binding = null;
        foreach (var candidate in property.Elements())
        {
            if (candidate.Name != BindingName)
            {
                continue;
            }

            if (binding is not null)
            {
                throw _syntax.Error(property, "A binding property element requires exactly one Binding child.");
            }

            binding = candidate;
        }

        return binding;
    }

    /// <summary>Requires the recognized Binding to be the only object value.</summary>
    /// <param name="property">The binding property element.</param>
    /// <param name="binding">The recognized Binding child.</param>
    private void ValidateSoleChild(XElement property, XElement binding)
    {
        foreach (var candidate in property.Elements())
        {
            if (!ReferenceEquals(candidate, binding))
            {
                throw _syntax.Error(property, "A binding property element requires exactly one Binding child.");
            }
        }
    }

    /// <summary>Populates the existing read-only ValidationRules collection in source order.</summary>
    /// <param name="property">The ValidationRules property element.</param>
    /// <param name="binding">The generated Binding variable.</param>
    /// <param name="template">Whether rule objects belong to template content.</param>
    private void EmitRules(XElement property, string binding, bool template)
    {
        foreach (var attribute in property.Attributes())
        {
            if (!attribute.IsNamespaceDeclaration)
            {
                throw _syntax.Error(attribute, "Binding.ValidationRules does not support attributes.");
            }
        }

        ValidateWhitespace(property, "Binding.ValidationRules cannot contain text.");
        foreach (var rule in property.Elements())
        {
            var frameworkRule = rule.Name.NamespaceName == XamlTypes.PresentationNamespace && FrameworkRules.Contains(rule.Name.LocalName);
            if (!frameworkRule && !XamlTypes.IsCustomClrElement(rule))
            {
                throw _syntax.Error(rule, "Binding.ValidationRules requires ValidationRule objects.");
            }

            var value = _emitter.Emit(rule, null, template);
            _ = _emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"{binding}.ValidationRules.Add({value});");
        }
    }

    /// <summary>Rejects attribute and property-element writes to the same binding target.</summary>
    /// <param name="property">The binding property element.</param>
    /// <param name="name">The target property name.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Security",
        "SES1005",
        Justification = "These comparisons check public XAML dependency-property names rather than secret authentication material.")]
    private void ValidateSingleAssignment(XElement property, string name)
    {
        var parent = property.Parent ?? throw _syntax.Error(property, "A binding property element requires an owning element.");
        var bindingTarget = AssignmentTarget(parent, property.Name.LocalName, name);
        foreach (var attribute in parent.Attributes())
        {
            if (!attribute.IsNamespaceDeclaration && AssignmentTarget(parent, attribute.Name.LocalName, attribute.Name.LocalName) == bindingTarget)
            {
                throw _syntax.Error(property, $"Property '{name}' cannot be assigned by both an attribute and a property element.");
            }
        }

        foreach (var sibling in parent.Elements())
        {
            var separator = sibling.Name.LocalName.IndexOf('.', StringComparison.Ordinal);
            if (!ReferenceEquals(sibling, property) && separator >= 0 &&
                AssignmentTarget(parent, sibling.Name.LocalName, sibling.Name.LocalName[(separator + 1)..]) == bindingTarget)
            {
                throw _syntax.Error(property, $"Property '{name}' can be assigned only once.");
            }
        }
    }

    /// <summary>Rejects significant text while retaining ordinary indentation.</summary>
    /// <param name="element">The containing element.</param>
    /// <param name="message">The source diagnostic.</param>
    private void ValidateWhitespace(XElement element, string message)
    {
        foreach (var node in element.Nodes())
        {
            if (node is XText text && !string.IsNullOrWhiteSpace(text.Value))
            {
                throw _syntax.Error(text, message);
            }
        }
    }
}
