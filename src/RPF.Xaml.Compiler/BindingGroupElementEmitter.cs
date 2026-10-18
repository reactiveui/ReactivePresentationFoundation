// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Emits canonical BindingGroup property elements and their ordered validation rules.</summary>
internal sealed class BindingGroupElementEmitter
{
    /// <summary>The CLR and property-element member name.</summary>
    private const string BindingGroupPropertyName = "BindingGroup";

    /// <summary>The canonical BindingGroup element name.</summary>
    private static readonly XName BindingGroupName = XName.Get("BindingGroup", XamlTypes.PresentationNamespace);

    /// <summary>The canonical validation-rule collection property name.</summary>
    private static readonly XName ValidationRulesName = XName.Get("BindingGroup.ValidationRules", XamlTypes.PresentationNamespace);

    /// <summary>The supported Boolean group options.</summary>
    private static readonly HashSet<string> BooleanOptions =
    [
        with(comparer: StringComparer.Ordinal),
        "NotifyOnValidationError", "SharesProposedValues", "ValidatesOnNotifyDataError",
    ];

    /// <summary>The source diagnostics.</summary>
    private readonly XamlSyntax _syntax;

    /// <summary>The shared page emitter.</summary>
    private readonly XamlEmitter _emitter;

    /// <summary>The shared validation-rule collection emitter.</summary>
    private readonly ValidationRuleCollectionEmitter _rules;

    /// <summary>Initializes a new instance of the <see cref="BindingGroupElementEmitter"/> class.</summary>
    /// <param name="syntax">The source diagnostics.</param>
    /// <param name="emitter">The shared page emitter.</param>
    internal BindingGroupElementEmitter(XamlSyntax syntax, XamlEmitter emitter)
    {
        _syntax = syntax;
        _emitter = emitter;
        _rules = new(syntax, emitter);
    }

    /// <summary>Emits a BindingGroup used as a FrameworkElement property value.</summary>
    /// <param name="property">The owner-qualified BindingGroup property element.</param>
    /// <param name="target">The owning element variable.</param>
    /// <param name="template">Whether the group belongs to template content.</param>
    /// <returns>Whether the property contained a canonical BindingGroup object.</returns>
    internal bool EmitProperty(XElement property, string target, bool template)
    {
        var group = FindBindingGroupChild(property);
        if (group is null)
        {
            return false;
        }

        if (!HasSupportedOwner(property))
        {
            throw _syntax.Error(property, "A BindingGroup property element requires its owning element or FrameworkElement as the declared owner.");
        }

        _rules.ValidateWhitespace(property, "A BindingGroup property element cannot contain text.");
        ValidateSoleChild(property, group);
        ValidateSingleAssignment(property);
        var value = EmitObject(group, template);
        var assignmentTarget = property.Name.LocalName == "FrameworkElement.BindingGroup"
            ? $"((global::System.Windows.FrameworkElement){target})"
            : target;
        _ = _emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"{assignmentTarget}.BindingGroup = {value};");
        return true;
    }

    /// <summary>Emits one BindingGroup and populates its read-only validation-rule collection.</summary>
    /// <param name="group">The BindingGroup object element.</param>
    /// <param name="template">Whether the rules belong to template content.</param>
    /// <returns>The generated BindingGroup variable.</returns>
    private string EmitObject(XElement group, bool template)
    {
        _rules.ValidateWhitespace(group, "BindingGroup object elements cannot contain direct text.");
        XElement? validationRules = null;
        foreach (var child in group.Elements())
        {
            if (child.Name != ValidationRulesName)
            {
                throw _syntax.Error(child, "BindingGroup supports only the BindingGroup.ValidationRules property element.");
            }

            if (validationRules is not null)
            {
                throw _syntax.Error(child, "BindingGroup.ValidationRules can be specified only once.");
            }

            validationRules = child;
        }

        var initializers = ReadInitializers(group);
        var variable = _emitter.NextVariable();
        var initializer = initializers.Count == 0 ? string.Empty : $" {{ {string.Join(", ", initializers)} }}";
        _ = _emitter.Statements.AppendLine(
            CultureInfo.InvariantCulture,
            $"var {variable} = new global::System.Windows.Data.BindingGroup(){initializer};");
        if (validationRules is not null)
        {
            _rules.Emit(validationRules, variable, "BindingGroup.ValidationRules", template);
        }

        return variable;
    }

    /// <summary>Reads the bounded scalar BindingGroup options without treating Name as x:Name.</summary>
    /// <param name="group">The BindingGroup declaration.</param>
    /// <returns>The generated object-initializer assignments.</returns>
    private List<string> ReadInitializers(XElement group)
    {
        var initializers = new List<string>();
        foreach (var attribute in group.Attributes())
        {
            if (attribute.IsNamespaceDeclaration)
            {
                continue;
            }

            if (attribute.Name.Namespace != XNamespace.None)
            {
                throw _syntax.Error(attribute, "BindingGroup object attributes must be unqualified.");
            }

            var name = attribute.Name.LocalName;
            if (name == "Name")
            {
                if (attribute.Value.StartsWith('{'))
                {
                    throw _syntax.Error(attribute, "BindingGroup Name must be a string literal.");
                }

                initializers.Add($"Name = {XamlSyntax.Quote(attribute.Value)}");
                continue;
            }

            if (!BooleanOptions.Contains(name))
            {
                throw _syntax.Error(attribute, $"Unsupported BindingGroup option '{name}'.");
            }

            if (!bool.TryParse(attribute.Value, out var value))
            {
                throw _syntax.Error(attribute, $"BindingGroup option '{name}' requires True or False.");
            }

            initializers.Add($"{name} = {value.ToString().ToLowerInvariant()}");
        }

        return initializers;
    }

    /// <summary>Finds the sole canonical BindingGroup child without claiming unrelated properties.</summary>
    /// <param name="property">The candidate property element.</param>
    /// <returns>The BindingGroup child, or null when this emitter does not apply.</returns>
    private XElement? FindBindingGroupChild(XElement property)
    {
        XElement? group = null;
        foreach (var candidate in property.Elements())
        {
            if (candidate.Name != BindingGroupName)
            {
                continue;
            }

            if (group is not null)
            {
                throw _syntax.Error(property, "A BindingGroup property element requires exactly one BindingGroup child.");
            }

            group = candidate;
        }

        return group;
    }

    /// <summary>Requires the recognized BindingGroup to be the only object value.</summary>
    /// <param name="property">The BindingGroup property element.</param>
    /// <param name="group">The recognized BindingGroup child.</param>
    private void ValidateSoleChild(XElement property, XElement group)
    {
        foreach (var candidate in property.Elements())
        {
            if (!ReferenceEquals(candidate, group))
            {
                throw _syntax.Error(property, "A BindingGroup property element requires exactly one BindingGroup child.");
            }
        }
    }

    /// <summary>Rejects repeated writes to one BindingGroup property.</summary>
    /// <param name="property">The BindingGroup property element.</param>
    private void ValidateSingleAssignment(XElement property)
    {
        var parent = property.Parent ?? throw _syntax.Error(property, "A BindingGroup property element requires an owning element.");
        foreach (var attribute in parent.Attributes())
        {
            if (!attribute.IsNamespaceDeclaration && attribute.Name.LocalName == BindingGroupPropertyName)
            {
                throw _syntax.Error(property, "BindingGroup cannot be assigned by both an attribute and a property element.");
            }
        }

        foreach (var sibling in parent.Elements())
        {
            var parts = sibling.Name.LocalName.Split('.');
            if (!ReferenceEquals(sibling, property) && parts.Length == 2 && parts[1] == BindingGroupPropertyName)
            {
                throw _syntax.Error(property, "BindingGroup can be assigned only once.");
            }
        }
    }

    /// <summary>Checks a direct owner-qualified or canonical FrameworkElement property spelling.</summary>
    /// <param name="property">The BindingGroup property element.</param>
    /// <returns>Whether the declared property owner is supported.</returns>
    private bool HasSupportedOwner(XElement property)
    {
        var parent = property.Parent ?? throw _syntax.Error(property, "A BindingGroup property element requires an owning element.");
        var parts = property.Name.LocalName.Split('.');
        if (parts.Length != 2 || parts[1] != BindingGroupPropertyName)
        {
            return false;
        }

        return (property.Name.Namespace == parent.Name.Namespace && parts[0] == parent.Name.LocalName) ||
            (property.Name.NamespaceName == XamlTypes.PresentationNamespace && parts[0] == "FrameworkElement");
    }
}
