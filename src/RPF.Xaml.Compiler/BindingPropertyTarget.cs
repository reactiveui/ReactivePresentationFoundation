// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Resolves binding property owners using their declared XML namespace.</summary>
internal static class BindingPropertyTarget
{
    /// <summary>Validates a property QName and preserves custom attached dependency-property owners.</summary>
    /// <param name="property">The source owner-qualified property element.</param>
    /// <param name="frameworkTarget">The existing canonical target expression.</param>
    /// <param name="syntax">The source diagnostics.</param>
    /// <returns>The dependency-property expression or ordinary property name.</returns>
    internal static string Resolve(XamlElement property, string frameworkTarget, XamlSyntax syntax)
    {
        var ns = property.Name.NamespaceName;
        if (ns == XamlTypes.PresentationNamespace)
        {
            return frameworkTarget;
        }

        const string prefix = "clr-namespace:";
        if (!ns.StartsWith(prefix, StringComparison.Ordinal))
        {
            throw syntax.Error(property, $"Unsupported binding property namespace '{ns}'.");
        }

        ValidateClrNamespace(property, ns[prefix.Length..].Split(';')[0], syntax);
        var parts = property.Name.LocalName.Split('.');
        var owner = new XamlElement(property.Name.Namespace + parts[0]);
        if (!XamlTypes.IsCustomClrElement(owner))
        {
            return frameworkTarget;
        }

        return property.Parent is { } parent && XamlTypes.Resolve(parent) == XamlTypes.Resolve(owner)
            ? XamlSyntax.Quote(parts[1])
            : $"{XamlTypes.Resolve(owner)}.{parts[1]}Property";
    }

    /// <summary>Rejects namespace text that cannot form a qualified C# owner name.</summary>
    /// <param name="property">The source property declaration.</param>
    /// <param name="value">The namespace portion before an optional assembly clause.</param>
    /// <param name="syntax">The source diagnostics.</param>
    private static void ValidateClrNamespace(XamlElement property, string value, XamlSyntax syntax)
    {
        foreach (var part in value.Split('.'))
        {
            if (!XamlSyntax.IsIdentifier(part))
            {
                throw syntax.Error(property, "A binding property owner requires a valid CLR namespace.");
            }
        }
    }
}
