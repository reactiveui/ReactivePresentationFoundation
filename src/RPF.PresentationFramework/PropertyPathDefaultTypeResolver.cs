// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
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
            var type = FindType(assembly, fullName);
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

    /// <summary>Uses the enabled runtime type discovery strategy.</summary>
    /// <param name="assembly">The mapped assembly.</param>
    /// <param name="name">The exact full CLR name.</param>
    /// <returns>The matching type, or null.</returns>
    private static Type? FindType(Assembly assembly, string name) =>
        RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled
            ? FindWithReflection(assembly, name)
            : FindRegisteredType(assembly, name);

    /// <summary>Finds a retained name in the specified assembly.</summary>
    /// <param name="assembly">The mapped assembly.</param>
    /// <param name="name">The exact full CLR name.</param>
    /// <returns>The registered type, or null.</returns>
    private static Type? FindRegisteredType(Assembly assembly, string name) =>
        RPF.RuntimeTypeRegistry.TryGetRegisteredType(assembly, name, out var type) ? type : null;

    /// <summary>Resolves a runtime name in an untrimmed assembly.</summary>
    /// <param name="assembly">The mapped assembly.</param>
    /// <param name="name">The exact full CLR name.</param>
    /// <returns>The reflected type, or null.</returns>
    [RequiresUnreferencedCode("Unregistered type names require preserved runtime metadata.")]
    private static Type? FindWithReflection(Assembly assembly, string name) => assembly.GetType(name);
}
