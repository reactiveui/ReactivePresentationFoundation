// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Resolves canonical x:Static member references without loading application assemblies.</summary>
internal static class StaticMemberMarkup
{
    /// <summary>Recognizes and resolves a XAML-language Static extension.</summary>
    /// <param name="attribute">The value and its namespace context.</param>
    /// <param name="syntax">The source diagnostics.</param>
    /// <param name="expression">The qualified static member expression.</param>
    /// <returns>Whether the attribute selects a Static extension.</returns>
    internal static bool TryParse(XamlAttribute attribute, XamlSyntax syntax, out string expression)
        => TryParse(attribute, syntax, attribute.Value, out expression);

    /// <summary>Resolves a nested Static extension using its containing attribute's namespace context.</summary>
    /// <param name="attribute">The containing source attribute.</param>
    /// <param name="syntax">The source diagnostics.</param>
    /// <param name="value">The nested markup value.</param>
    /// <param name="expression">The qualified static member expression.</param>
    /// <returns>Whether the value selects a Static extension.</returns>
    internal static bool TryParse(XamlAttribute attribute, XamlSyntax syntax, string value, out string expression)
    {
        expression = string.Empty;
        if (!TryGetExtension(value, out var extension, out var end) || !IsStaticExtension(extension))
        {
            return false;
        }

        expression = ResolveExpression(attribute, syntax, value, extension, end);
        return true;
    }

    /// <summary>Reads a markup extension token and its position in the original value.</summary>
    /// <param name="source">The source attribute value.</param>
    /// <param name="extension">The parsed extension token.</param>
    /// <param name="end">The end position of the extension token.</param>
    /// <returns>Whether a markup extension token was found.</returns>
    private static bool TryGetExtension(string source, out string extension, out int end)
    {
        if (!source.StartsWith('{'))
        {
            extension = string.Empty;
            end = -1;
            return false;
        }

        end = source.IndexOfAny([' ', '\t', '\r', '\n', '}'], 1);
        extension = end < 0 ? source[1..] : source[1..end];
        return true;
    }

    /// <summary>Determines whether the extension token names the XAML Static extension.</summary>
    /// <param name="extension">The parsed extension token.</param>
    /// <returns>Whether the token selects Static or StaticExtension.</returns>
    private static bool IsStaticExtension(string extension)
    {
        var separator = extension.IndexOf(':', StringComparison.Ordinal);
        return separator >= 1 && extension[(separator + 1)..] is "Static" or "StaticExtension";
    }

    /// <summary>Resolves a validated Static extension against its namespace context.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="syntax">The source diagnostics.</param>
    /// <param name="source">The markup value.</param>
    /// <param name="extension">The parsed extension token.</param>
    /// <param name="end">The end position of the extension token.</param>
    /// <returns>The generated static member expression.</returns>
    private static string ResolveExpression(XamlAttribute attribute, XamlSyntax syntax, string source, string extension, int end)
    {
        var element = attribute.Parent ?? throw syntax.Error(attribute, "x:Static requires an owning element.");
        var separator = extension.IndexOf(':', StringComparison.Ordinal);
        if (element.GetNamespaceOfPrefix(extension[..separator]) != XamlSyntax.Language)
        {
            throw syntax.Error(attribute, "x:Static must use the XAML language namespace.");
        }

        if (end < 0 || !source.EndsWith('}'))
        {
            throw syntax.Error(attribute, "x:Static requires a type member and a closing brace.");
        }

        var member = source[end..^1].Trim();
        member = RemoveMemberOption(member);
        var dot = member.LastIndexOf('.');
        if (dot <= 0 || !XamlSyntax.IsIdentifier(member[(dot + 1)..]))
        {
            throw syntax.Error(attribute, "x:Static requires a Type.Member reference.");
        }

        var typeName = member[..dot];
        var parts = typeName.Split(':');
        if (!AreQualifiedTypePartsValid(parts))
        {
            throw syntax.Error(attribute, "x:Static requires a Type.Member reference.");
        }

        try
        {
            return $"{XamlTypes.ResolveType(element, typeName)}.{member[(dot + 1)..]}";
        }
        catch (InvalidDataException error)
        {
            throw syntax.Error(attribute, error.Message);
        }
    }

    /// <summary>Removes the optional Member= argument prefix.</summary>
    /// <param name="member">The static member argument.</param>
    /// <returns>The member argument without its optional named prefix.</returns>
    private static string RemoveMemberOption(string member)
    {
        const string MemberOption = "Member=";
        return member.StartsWith(MemberOption, StringComparison.Ordinal)
            ? member[MemberOption.Length..].Trim()
            : member;
    }

    /// <summary>Checks the namespace-qualified type name components.</summary>
    /// <param name="parts">The candidate type-name components.</param>
    /// <returns>Whether every component is a valid identifier.</returns>
    private static bool AreQualifiedTypePartsValid(string[] parts)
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
