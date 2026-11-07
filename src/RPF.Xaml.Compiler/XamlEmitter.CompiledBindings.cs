// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Installs compiled bindings in specialized resource and dependency-object construction paths.</summary>
internal sealed partial class XamlEmitter
{
    /// <summary>Installs compiled markup emitted by a specialized resource constructor.</summary>
    /// <param name="attribute">The binding attribute.</param>
    /// <param name="variable">The resource object local.</param>
    /// <param name="dictionary">The captured dictionary lookup.</param>
    /// <returns>Whether the attribute was compiled markup.</returns>
    internal bool EmitCompiledResourceBinding(XamlAttribute attribute, string variable, string dictionary) =>
        _attributes.EmitCompiledBinding(attribute, variable, false, $"{dictionary}[{{0}}]");

    /// <summary>Checks a property graph without evaluating semantic inputs for ordinary markup.</summary>
    /// <param name="property">The containing property element.</param>
    /// <returns>Whether the graph contains a compiled binding.</returns>
    private static bool ContainsCompiledDescendant(XamlElement property)
    {
        foreach (var child in property.DescendantsAndSelf())
        {
            if (!ReferenceEquals(child, property) && CompiledBindingEmitter.ContainsMarkup(child))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks specialized compiled and scene attributes before ordinary emission.</summary>
    /// <param name="element">The source object.</param>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="variable">The constructed object local.</param>
    /// <param name="template">Whether the object belongs to a template.</param>
    /// <returns>Whether a specialized emitter handled the attribute.</returns>
    private bool EmitSpecializedAttribute(XamlElement element, XamlAttribute attribute, string variable, bool template) =>
        (attribute.Name.NamespaceName == "http://www.w3.org/XML/1998/namespace" && attribute.Name.LocalName == "space") ||
        _attributes.EmitCompiledBinding(attribute, variable, template) ||
        new SceneEmitter(_syntax, this).EmitAttribute(element, attribute, variable, template);

    /// <summary>Constructs a checked single-object property graph when it contains compiled bindings.</summary>
    /// <param name="property">The single-object property element.</param>
    /// <param name="variable">The receiving framework object.</param>
    /// <param name="template">Whether the graph belongs to a template instance.</param>
    /// <returns>Whether this is a semantically proven dependency-object property.</returns>
    private bool EmitCompiledObjectProperty(XamlElement property, string variable, bool template)
    {
        if (property.Name.LocalName.EndsWith(".Template", StringComparison.Ordinal) || !ContainsCompiledDescendant(property) ||
            property.Parent is not { } owner ||
            _syntax.Semantics is not { } semantics || semantics.FindType(Resolve(owner)) is not { } type)
        {
            return false;
        }

        var parts = property.Name.LocalName.Split('.');
        var member = CompiledObjectProperty(property, type, parts, semantics);

        var child = _syntax.SingleChild(property, "A compiled-bound object property requires exactly one child object.");
        if (semantics.FindType(Resolve(child)) is not { } childType || !CompiledBindingSemantics.IsDependencyObject(childType) ||
            !semantics.Assignable(childType, member.Type))
        {
            throw _syntax.Error(child, "The compiled-bound child must be a DependencyObject assignable to the receiving property.");
        }

        EmitAttachedChild(child, template, nested => $"{variable}.@{parts[1]} = {nested};");
        return true;
    }

    /// <summary>Proves a writable object property and its actual declaring owner.</summary>
    /// <param name="property">The source property node.</param>
    /// <param name="type">The receiver type.</param>
    /// <param name="parts">The owner-qualified property name.</param>
    /// <param name="semantics">The checked symbol context.</param>
    /// <returns>The writable property symbol.</returns>
    private Microsoft.CodeAnalysis.IPropertySymbol CompiledObjectProperty(
        XamlElement property,
        Microsoft.CodeAnalysis.INamedTypeSymbol type,
        string[] parts,
        CompiledBindingSemantics semantics)
    {
        if (parts.Length == 2 &&
            semantics.FindType(ResolveCompiledPropertyOwner(property, parts[0])) is { } declaring && semantics.Assignable(type, declaring) &&
            CompiledBindingSemantics.IsDependencyObject(type) &&
            semantics.Member(type, parts[1]) is Microsoft.CodeAnalysis.IPropertySymbol { IsIndexer: false, SetMethod: { IsInitOnly: false } setter } member &&
            semantics.Accessible(setter))
        {
            return member;
        }

        throw _syntax.Error(property, "A compiled-bound object property requires a matching DependencyObject owner and an accessible writable property.");
    }

    /// <summary>Resolves a property owner using its actual XML namespace and retains source diagnostics.</summary>
    /// <param name="property">The source property node.</param>
    /// <param name="name">The declaring owner's local name.</param>
    /// <returns>The qualified owner type name.</returns>
    private string ResolveCompiledPropertyOwner(XamlElement property, string name)
    {
        try
        {
            return Resolve(new(property.Name.Namespace + name));
        }
        catch (InvalidDataException exception)
        {
            throw _syntax.Error(property, exception.Message);
        }
    }
}
