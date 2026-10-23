// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>Emits bounded static content contracts without inspecting application assemblies.</summary>
internal sealed partial class XamlEmitter
{
    /// <summary>Recognizes an explicitly selected single-child slot without allocating an iterator delegate.</summary>
    /// <param name="element">The actual source content owner.</param>
    /// <returns>Whether its source selects a Child property.</returns>
    private static bool HasExplicitChild(XamlElement element)
    {
        foreach (var child in element.Elements())
        {
            if (child.Name.LocalName.EndsWith(".Child", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Admits only matching actual source QNames for a direct property write.</summary>
    /// <param name="property">The selected property QName.</param>
    /// <param name="parent">The actual source owner.</param>
    /// <param name="owner">The property's declaring local name.</param>
    /// <returns>Whether the source directly addresses its own supported slot.</returns>
    private static bool IsDirectChildOwner(XamlElement property, XamlElement parent, string owner) =>
        property.Name.Namespace == parent.Name.Namespace && owner == parent.Name.LocalName &&
        (XamlTypes.IsCustomClrElement(parent) || ChildTypes.Contains(owner));

    /// <summary>Preserves specialized framework property order before the bounded Child route.</summary>
    /// <param name="child">The source property element.</param>
    /// <param name="variable">Its actual owner.</param>
    /// <param name="template">Whether it belongs to a template.</param>
    /// <returns>Whether a specialized property was emitted.</returns>
    private bool EmitSpecializedProperty(XamlElement child, string variable, bool template)
    {
        if (new CommandElementEmitter(_syntax, this).EmitProperty(child, variable))
        {
            return true;
        }

        if (new BindingGroupElementEmitter(_syntax, this).EmitProperty(child, variable, template))
        {
            return true;
        }

        if (EmitBindingProperty(child, variable, template))
        {
            return true;
        }

        var customOwner = child.Parent is { } parent && XamlTypes.IsCustomClrElement(parent);
        if (!customOwner && new SceneEmitter(_syntax, this).EmitProperty(child, variable, template))
        {
            return true;
        }

        ValidateHeaderedItemsProperty(child);
        return (!customOwner && new DocumentEmitter(_syntax, this).EmitProperty(child, variable, template)) ||
            EmitChildProperty(child, variable, template) || EmitContentProperty(child, variable, template);
    }

    /// <summary>Dispatches composite and single binding property elements.</summary>
    /// <param name="child">The source property element.</param>
    /// <param name="variable">The receiving object variable.</param>
    /// <param name="template">Whether the property belongs to template content.</param>
    /// <returns>Whether a binding property element was emitted.</returns>
    private bool EmitBindingProperty(XamlElement child, string variable, bool template) =>
        new PriorityBindingElementEmitter(_syntax, this).EmitProperty(child, variable, template) ||
        new MultiBindingElementEmitter(_syntax, this).EmitProperty(child, variable, template) ||
        new BindingElementEmitter(_syntax, this).EmitProperty(child, variable, template);

    /// <summary>Emits proven markup-interface content in its original XML node order.</summary>
    /// <param name="element">The application type declaration.</param>
    /// <param name="variable">Its actual generated variable.</param>
    /// <param name="template">Whether the content belongs to a template.</param>
    /// <returns>Whether the application's content contract was selected.</returns>
    private bool EmitMarkupChildren(XamlElement element, string variable, bool template)
    {
        if (!XamlTypes.IsCustomClrElement(element) && !IsCanonicalContentMarkupOwner(element))
        {
            return false;
        }

        foreach (var node in element.Nodes())
        {
            if (node is XamlElement child)
            {
                EmitCustomChild(child, variable, template);
            }
            else if (node is XamlText text && (text.IsCData || !string.IsNullOrWhiteSpace(text.Value)))
            {
                _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"((global::System.Windows.Markup.IAddChild){variable}).AddText({XamlSyntax.Quote(text.Value)});");
            }
        }

        return true;
    }

    /// <summary>Preserves resource/property paths while delegating actual custom child admission.</summary>
    /// <param name="child">The next source child.</param>
    /// <param name="variable">The owning application object.</param>
    /// <param name="template">Whether the child belongs to a template.</param>
    private void EmitCustomChild(XamlElement child, string variable, bool template)
    {
        if (child.Name.LocalName.EndsWith(".Resources", StringComparison.Ordinal))
        {
            return;
        }

        if (child.Name.LocalName.Contains('.', StringComparison.Ordinal))
        {
            EmitProperty(child, variable, template);
            return;
        }

        var nested = Emit(child, null, template);
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"((global::System.Windows.Markup.IAddChild){variable}).AddChild({nested});");
    }

    /// <summary>Rejects repeated writes to a known or explicitly selected single visual slot.</summary>
    /// <param name="element">The actual content owner.</param>
    private void ValidateChildAssignments(XamlElement element)
    {
        if (!HasExplicitChild(element) && (XamlTypes.IsCustomClrElement(element) || !ChildTypes.Contains(element.Name.LocalName)))
        {
            return;
        }

        var count = 0;
        foreach (var child in element.Elements())
        {
            if (!child.Name.LocalName.Contains('.', StringComparison.Ordinal) || child.Name.LocalName.EndsWith(".Child", StringComparison.Ordinal))
            {
                count++;
                if (count > 1)
                {
                    throw _syntax.Error(child, "A Child property accepts only one visual child.");
                }
            }
        }
    }

    /// <summary>Emits one explicitly qualified Child with static declaring-owner validation.</summary>
    /// <param name="property">The explicit source property.</param>
    /// <param name="variable">The actual generated owner.</param>
    /// <param name="template">Whether its child belongs to a template.</param>
    /// <returns>Whether a Child property was emitted.</returns>
    private bool EmitChildProperty(XamlElement property, string variable, bool template)
    {
        var parts = property.Name.LocalName.Split('.');
        if (parts[1] != "Child")
        {
            return false;
        }

        if (parts.Length != 2)
        {
            throw _syntax.Error(property, "Unsupported Child property owner.");
        }

        foreach (var node in property.Nodes())
        {
            if (node is XamlText text && !string.IsNullOrWhiteSpace(text.Value))
            {
                throw _syntax.Error(text, "A Child property cannot contain text.");
            }
        }

        var target = ChildPropertyTarget(property, variable, parts[0]);
        var nested = Emit(_syntax.SingleChild(property, "A Child property requires exactly one visual child."), null, template);
        _ = Statements.AppendLine(CultureInfo.InvariantCulture, $"{target}.Child = {nested};");
        return true;
    }

    /// <summary>Uses exact source owners or a canonical cast that the ordinary C# compiler validates.</summary>
    /// <param name="property">The source property element.</param>
    /// <param name="variable">The actual generated variable.</param>
    /// <param name="owner">The source declaring type name.</param>
    /// <returns>The validated direct or canonical-typed property target.</returns>
    private string ChildPropertyTarget(XamlElement property, string variable, string owner)
    {
        var parent = property.Parent ?? throw _syntax.Error(property, "A Child property requires an owning element.");
        if (IsDirectChildOwner(property, parent, owner))
        {
            return variable;
        }

        if (property.Name.NamespaceName == XamlTypes.PresentationNamespace && ChildTypes.Contains(owner))
        {
            if (XamlTypes.IsCustomClrElement(parent))
            {
                var declaringType = Resolve(new(property.Name.Namespace + owner));
                return $"(({declaringType}){variable})";
            }

            var declaring = Resolve(new(property.Name.Namespace + owner));
            var parentType = Resolve(parent);
            if (parentType == declaring || (parentType == "global::System.Windows.Controls.Border" && owner == "Decorator"))
            {
                return variable;
            }
        }

        throw _syntax.Error(property, "Unsupported Child property owner.");
    }
}
