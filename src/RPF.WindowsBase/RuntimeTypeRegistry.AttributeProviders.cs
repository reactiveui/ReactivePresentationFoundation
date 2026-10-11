// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace RPF;

/// <summary>Registers type-name results for attached attribute-provider discovery.</summary>
public static partial class RuntimeTypeRegistry
{
    /// <summary>Members returned by the default public Type.GetMember lookup.</summary>
    private const DynamicallyAccessedMemberTypes AttributeProviderMembers =
        DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicMethods |
        DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicNestedTypes |
        DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicEvents;

    /// <summary>Retains explicit results for provider names under registered-only discovery.</summary>
    private static readonly ConcurrentDictionary<string, AttributeProviderType> AttributeProviderTypes = new(StringComparer.Ordinal);

    /// <summary>Registers the type that WPF would resolve for an exact attribute-provider name.</summary>
    /// <param name="typeName">The exact name supplied by the attribute.</param>
    /// <param name="type">The type that the name resolves to at the WindowsBase call site.</param>
    /// <remarks>
    /// The registration retains the type and its public member metadata. Replacements affect later lookups;
    /// descriptor attribute collections that have already been computed retain their cached values.
    /// </remarks>
    public static void RegisterAttributeProviderType(string typeName, [DynamicallyAccessedMembers(AttributeProviderMembers)] Type type)
    {
        ArgumentNullException.ThrowIfNull(typeName);
        ArgumentNullException.ThrowIfNull(type);
        AttributeProviderTypes[typeName] = new(type);
    }

    /// <summary>Records that an exact attribute-provider name does not resolve to a type.</summary>
    /// <param name="typeName">The exact name supplied by the attribute.</param>
    /// <remarks>
    /// Use only when WPF's Type.GetType call would return null. Replacements affect later lookups; already
    /// computed descriptor attribute collections retain their cached values.
    /// </remarks>
    public static void RegisterMissingAttributeProviderType(string typeName)
    {
        ArgumentNullException.ThrowIfNull(typeName);
        AttributeProviderTypes[typeName] = new(null);
    }

    /// <summary>Reads a provider type or its first public member using the configured discovery path.</summary>
    /// <param name="typeName">The attribute's type name.</param>
    /// <param name="memberName">The optional public member name.</param>
    /// <returns>The provider's attributes, or an empty array when the registered type or member is absent.</returns>
    internal static Attribute[] GetAttributeProviderAttributes(string typeName, string? memberName)
    {
        if (ReflectionFallbackEnabled)
        {
            return GetAttributeProviderAttributesWithReflection(typeName, memberName);
        }

        ArgumentNullException.ThrowIfNull(typeName);
        if (!AttributeProviderTypes.TryGetValue(typeName, out var registration))
        {
            throw new RuntimeTypeRegistrationException(
                $"Attribute provider '{typeName}' needs RPF.RuntimeTypeRegistry.RegisterAttributeProviderType or RegisterMissingAttributeProviderType before registered-only lookup.");
        }

        return registration.Type is { } type ? ReadAttributeProviderAttributes(type, memberName) : [];
    }

    /// <summary>Uses the original runtime type-name resolution and public member lookup.</summary>
    /// <param name="typeName">The attribute's type name.</param>
    /// <param name="memberName">The optional public member name.</param>
    /// <returns>The provider's attributes, or an empty array when the type or member is absent.</returns>
    [RequiresUnreferencedCode("Attribute-provider discovery requires the named type and its public members to be preserved.")]
    private static Attribute[] GetAttributeProviderAttributesWithReflection(string typeName, string? memberName) =>
        Type.GetType(typeName) is { } type ? ReadAttributeProviderAttributes(type, memberName) : [];

    /// <summary>Reads attributes without changing the order of the runtime's member lookup.</summary>
    /// <param name="type">The resolved provider type.</param>
    /// <param name="memberName">The optional public member name.</param>
    /// <returns>The provider's attributes, or an empty array when the member is absent.</returns>
    private static Attribute[] ReadAttributeProviderAttributes([DynamicallyAccessedMembers(AttributeProviderMembers)] Type type, string? memberName)
    {
        MemberInfo member = type;
        if (!string.IsNullOrEmpty(memberName))
        {
            var members = type.GetMember(memberName);
            if (members.Length == 0)
            {
                return [];
            }

            member = members[0];
        }

        return [.. member.GetCustomAttributes<Attribute>(true)];
    }

    /// <summary>Stores a preserved type or an explicitly unresolved name.</summary>
    /// <param name="type">The resolved type, or null if the name does not resolve.</param>
    private sealed class AttributeProviderType([DynamicallyAccessedMembers(AttributeProviderMembers)] Type? type)
    {
        /// <summary>Gets the registered resolution.</summary>
        [DynamicallyAccessedMembers(AttributeProviderMembers)]
        internal Type? Type { get; } = type;
    }
}
