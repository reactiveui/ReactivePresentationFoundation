// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Markup;

namespace System.Windows;

/// <summary>Resolves unprefixed property-path names through presentation namespace mappings.</summary>
internal static class PropertyPathDefaultTypeResolver
{
    /// <summary>The default WPF presentation namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>Searches exact mapped names before markup-extension suffix names.</summary>
    /// <param name="name">The unprefixed XAML type name.</param>
    /// <param name="assemblies">The current loaded assembly snapshot, in lookup order.</param>
    /// <returns>The matching type, or null.</returns>
    internal static Type? Resolve(string name, IEnumerable<Assembly> assemblies)
    {
        if (name.Contains(':', StringComparison.Ordinal))
        {
            return null;
        }

        var mappings = new List<(Assembly Assembly, string Namespace)>();
        foreach (var assembly in assemblies)
        {
            foreach (var definition in assembly.GetCustomAttributes<XmlnsDefinitionAttribute>())
            {
                if (definition.XmlNamespace == PresentationNamespace)
                {
                    mappings.Add((assembly, definition.ClrNamespace));
                }
            }
        }

        return Find(mappings, name) ?? Find(mappings, $"{name}Extension");
    }

    /// <summary>Finds the first matching CLR name in the ordered mapping snapshot.</summary>
    /// <param name="mappings">The ordered assembly and CLR namespace pairs.</param>
    /// <param name="name">The exact local CLR type name.</param>
    /// <returns>The matching type, or null.</returns>
    private static Type? Find(List<(Assembly Assembly, string Namespace)> mappings, string name)
    {
        foreach (var (assembly, clrNamespace) in mappings)
        {
            var fullName = string.IsNullOrEmpty(clrNamespace) ? name : $"{clrNamespace}.{name}";
            var type = RPF.RegisteredTypeLookup.Find(assembly, fullName);
            if (type is not null)
            {
                return IsAdmitted(type) ? type : null;
            }
        }

        return null;
    }

    /// <summary>Rejects a type inside any private nested declaring type.</summary>
    /// <param name="type">The first matching type.</param>
    /// <returns>Whether the WPF schema admits the type.</returns>
    private static bool IsAdmitted(Type type)
    {
        for (var current = type; current is { IsNested: true }; current = current.DeclaringType)
        {
            if (current.IsNestedPrivate)
            {
                return false;
            }
        }

        return true;
    }
}
