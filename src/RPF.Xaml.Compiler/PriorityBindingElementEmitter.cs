// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Emits canonical PriorityBinding object elements with ordered Binding children.</summary>
internal sealed class PriorityBindingElementEmitter
{
    /// <summary>The StaticResource extension prefix.</summary>
    private const string StaticResourcePrefix = "{StaticResource ";

    /// <summary>The canonical Binding element name.</summary>
    private static readonly XamlName BindingName = XamlName.Get("Binding", XamlTypes.PresentationNamespace);

    /// <summary>The canonical PriorityBinding element name.</summary>
    private static readonly XamlName PriorityBindingName = XamlName.Get("PriorityBinding", XamlTypes.PresentationNamespace);

    /// <summary>The canonical explicit child collection name.</summary>
    private static readonly XamlName BindingsName = XamlName.Get("PriorityBinding.Bindings", XamlTypes.PresentationNamespace);

    /// <summary>The built-in attached targets whose declared owner must be retained.</summary>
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

    /// <summary>The canonical child Binding emitter.</summary>
    private readonly BindingElementEmitter _bindings;

    /// <summary>Initializes a new instance of the <see cref="PriorityBindingElementEmitter"/> class.</summary>
    /// <param name="syntax">The source diagnostics.</param>
    /// <param name="emitter">The shared page emitter.</param>
    internal PriorityBindingElementEmitter(XamlSyntax syntax, XamlEmitter emitter)
    {
        _syntax = syntax;
        _emitter = emitter;
        _bindings = new(syntax, emitter);
    }

    /// <summary>Emits a PriorityBinding used as the value of a dependency-property element.</summary>
    /// <param name="property">The owner-qualified property element.</param>
    /// <param name="target">The bound element variable.</param>
    /// <param name="template">Whether the binding belongs to template content.</param>
    /// <returns>Whether the property contained a PriorityBinding object element.</returns>
    internal bool EmitProperty(XamlElement property, string target, bool template)
    {
        if (property.Name.LocalName.EndsWith(".Resources", StringComparison.Ordinal))
        {
            return false;
        }

        var binding = FindPriorityBindingChild(property);
        if (binding is null)
        {
            return false;
        }

        ValidateWhitespace(property, "A priority-binding property element cannot contain text.");
        ValidateSoleChild(property, binding);
        var parts = property.Name.LocalName.Split('.');
        if (parts.Length != 2 || !XamlSyntax.IsIdentifier(parts[0]) || !XamlSyntax.IsIdentifier(parts[1]))
        {
            throw _syntax.Error(property, "A priority-binding property element requires an owner-qualified property name.");
        }

        ValidateSingleAssignment(property, parts[1]);
        var bindingTarget = BindingPropertyTarget.Resolve(property, BindingTarget(property.Name.LocalName, parts[1]), _syntax);
        var fallback = _emitter.ResourceLookup is { } dictionary ? $"{dictionary}[{{0}}]" : $"{target}.FindResource({{0}})";
        var value = BindingResourceLookup.Emit(
            _emitter,
            binding,
            fallback,
            lookup => EmitObject(binding, lookup, allowKey: false, template),
            useScene: _emitter.ResourceLookup is null);
        var method = template ? "SetTemplateBinding" : "SetBinding";
        _ = _emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"{target}.{method}({bindingTarget}, {value});");
        return true;
    }

    /// <summary>Emits one PriorityBinding object and its ordered child Binding objects.</summary>
    /// <param name="binding">The PriorityBinding element.</param>
    /// <param name="resourceLookup">The resource lookup containing a quoted-key placeholder.</param>
    /// <param name="allowKey">Whether the object is a keyed dictionary resource.</param>
    /// <param name="template">Whether child objects belong to template content.</param>
    /// <returns>The generated PriorityBinding variable.</returns>
    internal string EmitObject(XamlElement binding, string resourceLookup, bool allowKey, bool template)
    {
        if (binding.Name != PriorityBindingName)
        {
            throw _syntax.Error(binding, "Expected a PriorityBinding object element.");
        }

        ValidateWhitespace(binding, "PriorityBinding object elements cannot contain direct text.");
        var initializer = ReadInitializer(binding, resourceLookup, allowKey);
        var variable = _emitter.NextVariable();
        _ = _emitter.Statements.AppendLine(
            CultureInfo.InvariantCulture,
            $"var {variable} = new global::System.Windows.Data.PriorityBinding(){initializer};");
        foreach (var child in GetBindingChildren(binding))
        {
            var childVariable = _bindings.EmitObject(child, resourceLookup, allowKey: false, template);
            _ = _emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"{variable}.Bindings.Add({childVariable});");
        }

        return variable;
    }

    /// <summary>Preserves the declared dependency-property owner for supported attached properties.</summary>
    /// <param name="ownerQualifiedName">The owner-qualified source property name.</param>
    /// <param name="propertyName">The unqualified target property name.</param>
    /// <returns>The dependency-property expression or quoted CLR property name.</returns>
    private static string BindingTarget(string ownerQualifiedName, string propertyName)
    {
        if (ownerQualifiedName.StartsWith("KeyboardNavigation.", StringComparison.Ordinal) || ownerQualifiedName.StartsWith("FocusManager.", StringComparison.Ordinal))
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
    private static string AssignmentTarget(XamlElement owner, string ownerQualifiedName, string propertyName)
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

    /// <summary>Reads supported scalar options into a C# object initializer.</summary>
    /// <param name="binding">The source object element.</param>
    /// <param name="resourceLookup">The lexical resource lookup.</param>
    /// <param name="allowKey">Whether x:Key is admitted.</param>
    /// <returns>The C# initializer suffix.</returns>
    private string ReadInitializer(XamlElement binding, string resourceLookup, bool allowKey)
    {
        var values = new List<string>();
        foreach (var attribute in binding.Attributes())
        {
            if (allowKey && attribute.Name == XamlSyntax.Language + "Key")
            {
                continue;
            }

            if (attribute.Name.Namespace != XamlNamespace.None)
            {
                throw _syntax.Error(attribute, "PriorityBinding object attributes must be unqualified.");
            }

            values.Add(ReadOption(attribute, resourceLookup));
        }

        return values.Count == 0 ? string.Empty : $" {{ {string.Join(", ", values)} }}";
    }

    /// <summary>Parses one supported PriorityBinding scalar option.</summary>
    /// <param name="attribute">The option attribute.</param>
    /// <param name="resourceLookup">The lexical resource lookup.</param>
    /// <returns>The generated initializer assignment.</returns>
    private string ReadOption(XamlAttribute attribute, string resourceLookup) => attribute.Name.LocalName switch
    {
        "StringFormat" => $"StringFormat = {XamlSyntax.QuoteEscapedMarkupString(attribute.Value)}",
        "FallbackValue" => $"FallbackValue = {ReadLiteral(attribute, resourceLookup)}",
        "TargetNullValue" => $"TargetNullValue = {ReadLiteral(attribute, resourceLookup)}",
        "BindingGroupName" => $"BindingGroupName = {XamlSyntax.Quote(attribute.Value)}",
        _ => throw _syntax.Error(attribute, $"Unsupported PriorityBinding option '{attribute.Name.LocalName}'."),
    };

    /// <summary>Parses a bounded literal or StaticResource target policy.</summary>
    /// <param name="attribute">The policy attribute.</param>
    /// <param name="resourceLookup">The lexical resource lookup.</param>
    /// <returns>The generated value expression.</returns>
    private string ReadLiteral(XamlAttribute attribute, string resourceLookup)
    {
        if (attribute.Value == "{x:Null}")
        {
            return "null";
        }

        return attribute.Value.StartsWith(StaticResourcePrefix, StringComparison.Ordinal)
            ? ReadStaticResource(attribute, resourceLookup)
            : XamlSyntax.QuoteEscapedMarkupString(attribute.Value);
    }

    /// <summary>Parses a string-key StaticResource lookup.</summary>
    /// <param name="attribute">The resource-bearing attribute.</param>
    /// <param name="resourceLookup">The lexical resource lookup.</param>
    /// <returns>The generated lookup expression.</returns>
    private string ReadStaticResource(XamlAttribute attribute, string resourceLookup)
    {
        if (!attribute.Value.StartsWith(StaticResourcePrefix, StringComparison.Ordinal) || !attribute.Value.EndsWith('}'))
        {
            throw _syntax.Error(attribute, $"PriorityBinding.{attribute.Name.LocalName} requires a StaticResource reference.");
        }

        var key = attribute.Value[StaticResourcePrefix.Length..^1].Trim();
        if (key.Length == 0 || key.Contains('{', StringComparison.Ordinal) || key.Contains('}', StringComparison.Ordinal) ||
            !resourceLookup.Contains("{0}", StringComparison.Ordinal))
        {
            throw _syntax.Error(attribute, $"PriorityBinding.{attribute.Name.LocalName} requires a string resource key and an available lookup.");
        }

        return resourceLookup.Replace("{0}", XamlSyntax.Quote(key), StringComparison.Ordinal);
    }

    /// <summary>Gets direct children or the explicit PriorityBinding.Bindings collection.</summary>
    /// <param name="binding">The source object element.</param>
    /// <returns>The ordered Binding children.</returns>
    private List<XamlElement> GetBindingChildren(XamlElement binding)
    {
        XamlElement? property = null;
        var direct = new List<XamlElement>();
        foreach (var child in binding.Elements())
        {
            if (child.Name == BindingName)
            {
                direct.Add(child);
            }
            else if (child.Name == BindingsName && property is null)
            {
                property = child;
            }
            else
            {
                throw _syntax.Error(child, "PriorityBinding accepts only Binding children or one PriorityBinding.Bindings property element.");
            }
        }

        if (property is not null && direct.Count != 0)
        {
            throw _syntax.Error(property, "PriorityBinding cannot mix direct Binding children with PriorityBinding.Bindings.");
        }

        if (property is null)
        {
            return direct;
        }

        _syntax.RejectAttributes(property, "PriorityBinding.Bindings cannot contain attributes.");
        ValidateWhitespace(property, "PriorityBinding.Bindings cannot contain text.");
        foreach (var child in property.Elements())
        {
            if (child.Name != BindingName)
            {
                throw _syntax.Error(child, "PriorityBinding accepts only Binding children.");
            }
        }

        return [.. property.Elements()];
    }

    /// <summary>Finds the sole PriorityBinding child without claiming unrelated property elements.</summary>
    /// <param name="property">The candidate target property element.</param>
    /// <returns>The recognized child or null.</returns>
    private XamlElement? FindPriorityBindingChild(XamlElement property)
    {
        XamlElement? binding = null;
        foreach (var candidate in property.Elements())
        {
            if (candidate.Name != PriorityBindingName)
            {
                continue;
            }

            if (binding is not null)
            {
                throw _syntax.Error(property, "A priority-binding property element requires exactly one PriorityBinding child.");
            }

            binding = candidate;
        }

        return binding;
    }

    /// <summary>Requires the recognized PriorityBinding to be the only object value.</summary>
    /// <param name="property">The target property element.</param>
    /// <param name="binding">The recognized value child.</param>
    private void ValidateSoleChild(XamlElement property, XamlElement binding)
    {
        foreach (var candidate in property.Elements())
        {
            if (!ReferenceEquals(candidate, binding))
            {
                throw _syntax.Error(property, "A priority-binding property element requires exactly one PriorityBinding child.");
            }
        }
    }

    /// <summary>Rejects non-whitespace direct text.</summary>
    /// <param name="element">The source element.</param>
    /// <param name="diagnostic">The failure message.</param>
    private void ValidateWhitespace(XamlElement element, string diagnostic)
    {
        foreach (var node in element.Nodes())
        {
            if (node is XamlText text && !string.IsNullOrWhiteSpace(text.Value))
            {
                throw _syntax.Error(text, diagnostic);
            }
        }
    }

    /// <summary>Rejects attribute and property-element writes to the same binding target.</summary>
    /// <param name="property">The binding property element.</param>
    /// <param name="name">The target property name.</param>
    private void ValidateSingleAssignment(XamlElement property, string name)
    {
        var parent = property.Parent ?? throw _syntax.Error(property, "A priority-binding property element requires an owning element.");
        var targets = new HashSet<string>(StringComparer.Ordinal) { AssignmentTarget(parent, property.Name.LocalName, name) };
        foreach (var attribute in parent.Attributes())
        {
            if (targets.Contains(AssignmentTarget(parent, attribute.Name.LocalName, attribute.Name.LocalName)))
            {
                throw _syntax.Error(property, $"Property '{name}' cannot be assigned by both an attribute and a property element.");
            }
        }

        foreach (var sibling in parent.Elements())
        {
            var separator = sibling.Name.LocalName.IndexOf('.', StringComparison.Ordinal);
            if (!ReferenceEquals(sibling, property) && separator >= 0 &&
                targets.Contains(AssignmentTarget(parent, sibling.Name.LocalName, sibling.Name.LocalName[(separator + 1)..])))
            {
                throw _syntax.Error(property, $"Property '{name}' can be assigned only once.");
            }
        }
    }
}
