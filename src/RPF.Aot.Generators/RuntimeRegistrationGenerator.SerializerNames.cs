// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using Microsoft.CodeAnalysis;

namespace RPF.Aot.Generators;

/// <summary>Resolves the supported static serializer name form without loading assemblies.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>Finds an unambiguous type in a directly referenced assembly by simple assembly-qualified name.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="name">The attribute's constant type name.</param>
    /// <returns>The exact type, or null for names that need runtime resolution.</returns>
    private static INamedTypeSymbol? FindNamedSerializer(Compilation compilation, string name)
    {
        if (!TrySplitSerializerName(name, out var typeName, out var assemblyName))
        {
            return null;
        }

        var match = FindNamedAssembly(compilation, assemblyName);
        var result = match?.GetTypeByMetadataName(typeName);
        return result is not null && SymbolEqualityComparer.Default.Equals(result.ContainingAssembly, match) ? result : null;
    }

    /// <summary>Splits the supported non-generic name syntax.</summary>
    /// <param name="name">The attribute value.</param>
    /// <param name="typeName">The CLR type name.</param>
    /// <param name="assemblyName">The simple assembly name.</param>
    /// <returns>Whether the value uses the supported syntax.</returns>
    private static bool TrySplitSerializerName(string name, out string typeName, out string assemblyName)
    {
        typeName = string.Empty;
        assemblyName = string.Empty;
        var parts = name.Split(',');
        if (parts.Length != 2)
        {
            return false;
        }

        typeName = parts[0].Trim();
        assemblyName = parts[1].Trim();
        if (typeName.Length == 0 || assemblyName.Length == 0 || typeName.IndexOfAny(['[', ']', '\\', '*', '&', '`']) >= 0)
        {
            return false;
        }

        return IsSimpleAssemblyName(assemblyName);
    }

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
    /// <param name="assemblyName">The simple assembly name.</param>
    /// <returns>The unique matching assembly, or null.</returns>
    private static IAssemblySymbol? FindNamedAssembly(Compilation compilation, string assemblyName)
    {
        IAssemblySymbol? match = null;
        if (string.Equals(compilation.Assembly.Identity.Name, assemblyName, StringComparison.OrdinalIgnoreCase))
        {
            match = compilation.Assembly;
        }

        foreach (var reference in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            if (!string.Equals(reference.Identity.Name, assemblyName, StringComparison.OrdinalIgnoreCase))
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
}
