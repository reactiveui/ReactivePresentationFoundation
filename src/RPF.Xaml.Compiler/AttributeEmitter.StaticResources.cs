// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>Chooses where a static resource lookup of an attribute starts.</summary>
internal sealed partial class AttributeEmitter
{
    /// <summary>Emits a framework lookup that cannot see resources declared after the attribute.</summary>
    /// <param name="attribute">The attribute with the static resource markup.</param>
    /// <param name="variable">The element that owns the attribute.</param>
    /// <param name="key">The resource key expression or a key placeholder.</param>
    /// <returns>The lookup expression.</returns>
    /// <remarks>
    /// XAML applies the attributes of an element before its Resources property element. The generated lookup runs later,
    /// so a key that the element itself declares must be searched from its parent, or from the application for a page root.
    /// </remarks>
    private static string StaticResourceLookup(XamlAttribute attribute, string variable, string key) => UsesOwnResource(attribute)
        ? $"global::RPF.CompiledBindings.CompiledBinding.FindResource(global::System.Windows.LogicalTreeHelper.GetParent({variable}) ?? new global::System.Windows.FrameworkElement(), {key})!"
        : $"{variable}.FindResource({key})";

    /// <summary>Checks whether static resource markup names a key that its own element declares.</summary>
    /// <param name="attribute">The attribute with the static resource markup.</param>
    /// <returns>Whether the key is declared only after the attribute.</returns>
    private static bool UsesOwnResource(XamlAttribute attribute)
    {
        if (attribute.Parent is not { } owner)
        {
            return false;
        }

        foreach (var child in owner.Elements())
        {
            if (child.Name.LocalName.EndsWith(".Resources", StringComparison.Ordinal) && UsesDeclaredKey(attribute.Value, child))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks the direct entries of a resource property and of an explicit dictionary inside it.</summary>
    /// <param name="markup">The attribute markup.</param>
    /// <param name="resources">The resource property or dictionary element.</param>
    /// <returns>Whether the markup refers to one of the entries.</returns>
    private static bool UsesDeclaredKey(string markup, XamlElement resources)
    {
        foreach (var entry in resources.Elements())
        {
            if (entry.Attribute(XamlSyntax.Language + "Key") is { } key)
            {
                if (UsesKey(markup, key.Value.AsSpan().Trim()))
                {
                    return true;
                }
            }
            else if (entry.Name.LocalName == "ResourceDictionary" && UsesDeclaredKey(markup, entry))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Scans markup, including nested extensions, for a static reference to a key.</summary>
    /// <param name="markup">The attribute markup.</param>
    /// <param name="key">The declared key.</param>
    /// <returns>Whether the markup refers to the key.</returns>
    private static bool UsesKey(string markup, ReadOnlySpan<char> key)
    {
        const string KeyProperty = "ResourceKey";
        for (var index = markup.IndexOf(StaticResourcePrefix, StringComparison.Ordinal); index >= 0; index = markup.IndexOf(StaticResourcePrefix, index + 1, StringComparison.Ordinal))
        {
            var reference = markup.AsSpan(index + StaticResourcePrefix.Length).TrimStart();
            if (reference.StartsWith(KeyProperty, StringComparison.Ordinal))
            {
                var named = reference[KeyProperty.Length..].TrimStart();
                reference = named.StartsWith('=') ? named[1..].TrimStart() : reference;
            }

            if (reference.StartsWith(key, StringComparison.Ordinal) && reference[key.Length..].TrimStart().StartsWith('}'))
            {
                return true;
            }
        }

        return false;
    }
}
