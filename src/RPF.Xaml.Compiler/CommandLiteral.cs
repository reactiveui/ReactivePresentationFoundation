// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>Compiles command text using the runtime command converter.</summary>
internal static class CommandLiteral
{
    /// <summary>Resolves an optional command owner in the attribute's XAML namespace context.</summary>
    /// <param name="attribute">The command text and its namespace context.</param>
    /// <param name="syntax">The source diagnostics.</param>
    /// <returns>The generated command conversion expression.</returns>
    internal static string Parse(XamlAttribute attribute, XamlSyntax syntax)
    {
        if (attribute.Value.StartsWith('{'))
        {
            throw syntax.Error(attribute, "Unsupported command markup extension.");
        }

        var text = attribute.Value.Trim();
        var separator = text.LastIndexOf('.');
        var owner = "null";
        if (separator >= 0)
        {
            var typeName = text[..separator];
            var parts = typeName.Split(':');
            if (!ValidOwnerParts(parts))
            {
                throw syntax.Error(attribute, "Command owner must be a namespace-qualified type name.");
            }

            var element = attribute.Parent ?? throw syntax.Error(attribute, "Command text requires an owning element.");
            try
            {
                owner = $"typeof({XamlTypes.ResolveType(element, typeName)})";
            }
            catch (InvalidDataException error)
            {
                throw syntax.Error(attribute, error.Message);
            }
        }

        return $"global::RPF.CompiledCommandResolver.Resolve({XamlSyntax.Quote(attribute.Value)}, {owner})!";
    }

    /// <summary>Checks each part of a possibly prefixed owner type name.</summary>
    /// <param name="parts">The colon-separated type name.</param>
    /// <returns>Whether the owner uses supported identifier syntax.</returns>
    private static bool ValidOwnerParts(string[] parts)
    {
        if (parts.Length > 2)
        {
            return false;
        }

        foreach (var part in parts)
        {
            if (!XamlSyntax.IsIdentifier(part))
            {
                return false;
            }
        }

        return true;
    }
}
