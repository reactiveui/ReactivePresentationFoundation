// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace RPF;

/// <summary>Provides the CLR indexer metadata used by binding paths.</summary>
public static partial class RuntimeTypeRegistry
{
    /// <summary>Enumerates CLR candidates in the runtime's property lookup order.</summary>
    /// <param name="type">The exact binding source type.</param>
    /// <param name="name">The preceding named indexed property, or null for the default member.</param>
    /// <returns>The public properties matching the requested indexer name.</returns>
    internal static PropertyInfo[] GetBindingIndexerCandidates(Type type, string? name) =>
        ReflectionFallbackEnabled
            ? GetBindingIndexerCandidatesWithReflection(type, name)
            : GetRegisteredBindingIndexerCandidates(GetPropertyLookupType(type).Type, name);

    /// <summary>Uses unrestricted CLR metadata lookup in ordinary applications.</summary>
    /// <param name="type">The exact binding source type.</param>
    /// <param name="name">The preceding named indexed property, or null for the default member.</param>
    /// <returns>The matching CLR properties.</returns>
    [RequiresUnreferencedCode("Discovering CLR indexers requires preserved public properties.")]
    private static PropertyInfo[] GetBindingIndexerCandidatesWithReflection(Type type, string? name)
    {
        if (name is not null)
        {
            return GetNamedBindingIndexerCandidates(type, name);
        }

        var candidates = new List<PropertyInfo>();
        foreach (var member in type.GetDefaultMembers())
        {
            if (member is PropertyInfo property)
            {
                candidates.Add(property);
            }
        }

        return [.. candidates];
    }

    /// <summary>Reads registered indexers without preserving unrelated classes of CLR members.</summary>
    /// <param name="type">The binding source type with public properties preserved.</param>
    /// <param name="name">The preceding named indexed property, or null for the default member.</param>
    /// <returns>The matching CLR properties.</returns>
    private static PropertyInfo[] GetRegisteredBindingIndexerCandidates(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type,
        string? name)
    {
        if (name is not null)
        {
            return GetNamedBindingIndexerCandidates(type, name);
        }

        var defaultName = type.GetCustomAttribute<DefaultMemberAttribute>(inherit: true)?.MemberName;
        return defaultName is null ? [] : FilterBindingIndexerCandidates(type.GetProperties(), defaultName);
    }

    /// <summary>Enumerates named public instance indexers, including inherited candidates.</summary>
    /// <param name="type">The binding source type with public properties preserved.</param>
    /// <param name="name">The case-sensitive property name.</param>
    /// <returns>The matching CLR properties.</returns>
    private static PropertyInfo[] GetNamedBindingIndexerCandidates(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type,
        string name) => FilterBindingIndexerCandidates(type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.FlattenHierarchy), name);

    /// <summary>Selects exact names without changing the metadata order.</summary>
    /// <param name="properties">The public properties in reflection order.</param>
    /// <param name="name">The case-sensitive property name.</param>
    /// <returns>The matching CLR properties.</returns>
    private static PropertyInfo[] FilterBindingIndexerCandidates(PropertyInfo[] properties, string name)
    {
        var candidates = new List<PropertyInfo>();
        foreach (var property in properties)
        {
            if (property.Name == name)
            {
                candidates.Add(property);
            }
        }

        return [.. candidates];
    }
}
