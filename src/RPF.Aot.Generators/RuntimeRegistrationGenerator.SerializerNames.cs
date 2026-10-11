// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.CodeAnalysis;

namespace RPF.Aot.Generators;

/// <summary>Resolves the supported static serializer name form without loading assemblies.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>Finds an unambiguous type in a directly referenced assembly by assembly-qualified name.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="name">The attribute's constant type name.</param>
    /// <returns>The exact type, or null for names that need runtime resolution.</returns>
    private static INamedTypeSymbol? FindNamedSerializer(Compilation compilation, string name)
    {
        if (!TrySplitSerializerName(name, out var typeName, out var assemblyName) || ParseAssemblyName(assemblyName) is not { } identity)
        {
            return null;
        }

        var match = FindNamedAssembly(compilation, identity);
        var result = match?.GetTypeByMetadataName(typeName);
        return result is not null && SymbolEqualityComparer.Default.Equals(result.ContainingAssembly, match) ? result : null;
    }

    /// <summary>Splits the supported non-generic name syntax.</summary>
    /// <param name="name">The attribute value.</param>
    /// <param name="typeName">The CLR type name.</param>
    /// <param name="assemblyName">The assembly display name.</param>
    /// <returns>Whether the value uses the supported syntax.</returns>
    private static bool TrySplitSerializerName(string name, out string typeName, out string assemblyName)
    {
        typeName = string.Empty;
        assemblyName = string.Empty;
        const int componentCount = 2;
        var parts = name.Split([','], componentCount);
        if (parts.Length != componentCount)
        {
            return false;
        }

        typeName = parts[0].Trim();
        assemblyName = parts[1].Trim();
        return typeName.Length != 0 && assemblyName.Length != 0 && typeName.IndexOfAny(['[', ']', '\\', '*', '&', '`']) < 0;
    }

    /// <summary>Parses an assembly display name without loading the named assembly.</summary>
    /// <param name="name">The requested display name.</param>
    /// <returns>The parsed identity when its simple name is supported.</returns>
    private static AssemblyName? ParseAssemblyName(string name)
    {
        if (!HasSupportedIdentityParts(name))
        {
            return null;
        }

        try
        {
            var identity = new AssemblyName(name);
            return identity.Name is { Length: > 0 } simple && IsSimpleAssemblyName(simple) ? identity : null;
        }
        catch (Exception exception) when (exception is ArgumentException or FileLoadException)
        {
            return null;
        }
    }

    /// <summary>Accepts only unambiguous identity components understood by the matching logic.</summary>
    /// <param name="name">The assembly display name.</param>
    /// <returns>Whether all supplied components are supported and unique.</returns>
    private static bool HasSupportedIdentityParts(string name)
    {
        var parts = name.Split(',');
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var index = 1; index < parts.Length; index++)
        {
            var pair = parts[index].Split('=');
            if (pair.Length != 2 || string.IsNullOrWhiteSpace(pair[1]))
            {
                return false;
            }

            var key = pair[0].Trim();
            if (!seen.Add(key) || !IsSupportedIdentityPart(key))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks a supported assembly identity component name.</summary>
    /// <param name="name">The component name.</param>
    /// <returns>Whether it is supported.</returns>
    private static bool IsSupportedIdentityPart(string name) =>
        string.Equals(name, "Version", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "Culture", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "PublicKeyToken", StringComparison.OrdinalIgnoreCase);

    /// <summary>Rejects assembly display names and names requiring escaping.</summary>
    /// <param name="assemblyName">The proposed assembly name.</param>
    /// <returns>Whether the name uses the supported characters.</returns>
    private static bool IsSimpleAssemblyName(string assemblyName)
    {
        foreach (var character in assemblyName)
        {
            if (!char.IsLetterOrDigit(character) && character is not ('.' or '_' or '-'))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds a uniquely referenced assembly with the specified simple name.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="identity">The requested assembly identity.</param>
    /// <returns>The unique matching assembly, or null.</returns>
    private static IAssemblySymbol? FindNamedAssembly(Compilation compilation, AssemblyName identity)
    {
        IAssemblySymbol? match = null;
        if (MatchesAssembly(identity, compilation.Assembly.Identity))
        {
            match = compilation.Assembly;
        }

        foreach (var reference in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            if (!MatchesAssembly(identity, reference.Identity))
            {
                continue;
            }

            if (match is not null && !SymbolEqualityComparer.Default.Equals(match, reference))
            {
                return null;
            }

            match = reference;
        }

        return match;
    }

    /// <summary>Matches only the identity components specified by the attribute.</summary>
    /// <param name="requested">The parsed requested identity.</param>
    /// <param name="candidate">The compiler's assembly identity.</param>
    /// <returns>Whether the candidate matches every specified component.</returns>
    private static bool MatchesAssembly(AssemblyName requested, AssemblyIdentity candidate)
    {
        if (!string.Equals(requested.Name, candidate.Name, StringComparison.OrdinalIgnoreCase) ||
            (requested.Version is not null && requested.Version != candidate.Version) ||
            (requested.CultureName is not null && !string.Equals(requested.CultureName, candidate.CultureName ?? string.Empty, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        return MatchesToken(requested, candidate);
    }

    /// <summary>Matches a requested public key token when one was specified.</summary>
    /// <param name="requested">The parsed requested identity.</param>
    /// <param name="candidate">The compiler's assembly identity.</param>
    /// <returns>Whether the public key token matches.</returns>
    private static bool MatchesToken(AssemblyName requested, AssemblyIdentity candidate)
    {
        var token = requested.GetPublicKeyToken();
        if (token is null)
        {
            return true;
        }

        var candidateToken = candidate.PublicKeyToken;
        if (token.Length != candidateToken.Length)
        {
            return false;
        }

        for (var index = 0; index < token.Length; index++)
        {
            if (token[index] != candidateToken[index])
            {
                return false;
            }
        }

        return true;
    }
}
