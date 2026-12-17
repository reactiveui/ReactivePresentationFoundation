// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

using static RPF.XamlValueSerializerRegistry;

namespace RPF;

/// <summary>Preserves collection schema method and interface metadata for registered-only lookup.</summary>
/// <remarks>Register exact collection types and closed generic collection interfaces used by the XAML schema.</remarks>
public static class XamlCollectionSchemaRegistry
{
    /// <summary>The metadata required by collection classification and method discovery.</summary>
    private const DynamicallyAccessedMemberTypes Members = DynamicallyAccessedMemberTypes.PublicMethods |
        DynamicallyAccessedMemberTypes.NonPublicMethods | DynamicallyAccessedMemberTypes.Interfaces;

    /// <summary>Retains registrations without independently rooting collectible types.</summary>
    private static readonly ConditionalWeakTable<Type, Registration> Types = new();

    /// <summary>Gets whether unrestricted collection schema reflection is enabled; the general RPF.ReflectionFallbackEnabled switch must also be on.</summary>
    public static bool ReflectionFallbackEnabled => ConverterReflectionFallbackEnabled && FallbackSwitchEnabled;

    /// <summary>Gets the switch of this registry alone, which is on unless dynamic code is unsupported or the application turns it off.</summary>
    [FeatureSwitchDefinition("RPF.XamlCollectionSchemaReflectionFallbackEnabled")]
    internal static bool FallbackSwitchEnabled =>
        AppContext.TryGetSwitch("RPF.XamlCollectionSchemaReflectionFallbackEnabled", out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;

    /// <summary>Preserves methods and interfaces on an exact collection or closed collection-interface type.</summary>
    /// <param name="type">The CLR type used by the XAML schema.</param>
    public static void Register([DynamicallyAccessedMembers(Members)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = Types.TryAdd(type, new(type));
    }

    /// <summary>Gets methods using the schema's requested binding flags.</summary>
    /// <param name="type">The queried type.</param>
    /// <param name="flags">The original binding flags.</param>
    /// <returns>The matching methods.</returns>
    internal static MethodInfo[] GetMethods(Type type, BindingFlags flags) => ConverterReflectionFallbackEnabled && FallbackSwitchEnabled
        ? GetMethodsWithReflection(type, flags)
        : GetRegisteredType(type).GetMethods(flags);

    /// <summary>Gets a public method using the original reflection overload.</summary>
    /// <param name="type">The queried type.</param>
    /// <param name="name">The method name.</param>
    /// <param name="arguments">The parameter types.</param>
    /// <returns>The matching method, or null.</returns>
    internal static MethodInfo? GetPublicMethod(Type type, string name, Type[] arguments) => ConverterReflectionFallbackEnabled && FallbackSwitchEnabled
        ? GetPublicMethodWithReflection(type, name, arguments)
        : GetRegisteredType(type).GetMethod(name, arguments);

    /// <summary>Gets a method using the schema's original overload selection.</summary>
    /// <param name="type">The queried type.</param>
    /// <param name="name">The method name.</param>
    /// <param name="flags">The original binding flags.</param>
    /// <param name="arguments">The parameter types.</param>
    /// <returns>The matching method, or null.</returns>
    internal static MethodInfo? GetMethod(Type type, string name, BindingFlags flags, Type[] arguments)
    {
        if (type is null)
        {
            // Preserve the instance-call failure for a missing collection type.
            _ = type!.Name;
        }

        return ConverterReflectionFallbackEnabled && FallbackSwitchEnabled
            ? GetMethodWithReflection(type, name, flags, arguments)
            : GetRegisteredType(type).GetMethod(name, flags, null, arguments, null);
    }

    /// <summary>Gets the type's current interfaces.</summary>
    /// <param name="type">The queried type.</param>
    /// <returns>The interfaces in reflection order.</returns>
    internal static Type[] GetInterfaces(Type type) =>
        ConverterReflectionFallbackEnabled && FallbackSwitchEnabled
            ? GetInterfacesWithReflection(type)
            : GetRegisteredType(type).GetInterfaces();

    /// <summary>Gets the exact type with preserved metadata.</summary>
    /// <param name="type">The queried type.</param>
    /// <returns>The registered type.</returns>
    [return: DynamicallyAccessedMembers(Members)]
    private static Type GetRegisteredType(Type type) => Types.TryGetValue(type, out var registration)
        ? registration.Type
        : throw new InvalidOperationException($"Type '{type}' needs RPF.XamlCollectionSchemaRegistry.Register(typeof(T)) before registered-only XAML collection schema lookup.");

    /// <summary>Uses unrestricted method enumeration.</summary>
    /// <param name="type">The queried type.</param>
    /// <param name="flags">The binding flags.</param>
    /// <returns>The matching methods.</returns>
    [RequiresUnreferencedCode("Collection schema discovery requires preserved methods.")]
    private static MethodInfo[] GetMethodsWithReflection(Type type, BindingFlags flags) => type.GetMethods(flags);

    /// <summary>Uses unrestricted public overload selection.</summary>
    /// <param name="type">The queried type.</param>
    /// <param name="name">The method name.</param>
    /// <param name="arguments">The parameter types.</param>
    /// <returns>The matching method, or null.</returns>
    [RequiresUnreferencedCode("Collection schema discovery requires preserved methods.")]
    private static MethodInfo? GetPublicMethodWithReflection(Type type, string name, Type[] arguments) => type.GetMethod(name, arguments);

    /// <summary>Uses unrestricted overload selection.</summary>
    /// <param name="type">The queried type.</param>
    /// <param name="name">The method name.</param>
    /// <param name="flags">The binding flags.</param>
    /// <param name="arguments">The parameter types.</param>
    /// <returns>The matching method, or null.</returns>
    [RequiresUnreferencedCode("Collection schema discovery requires preserved methods.")]
    private static MethodInfo? GetMethodWithReflection(Type type, string name, BindingFlags flags, Type[] arguments) => type.GetMethod(name, flags, null, arguments, null);

    /// <summary>Uses unrestricted interface discovery.</summary>
    /// <param name="type">The queried type.</param>
    /// <returns>The interfaces in reflection order.</returns>
    [RequiresUnreferencedCode("Collection schema discovery requires preserved interfaces.")]
    private static Type[] GetInterfacesWithReflection(Type type) => type.GetInterfaces();

    /// <summary>Stores the annotated type with weak-key lifetime.</summary>
    /// <param name="type">The registered type.</param>
    private sealed class Registration([DynamicallyAccessedMembers(Members)] Type type)
    {
        /// <summary>Gets the preserved type.</summary>
        [DynamicallyAccessedMembers(Members)]
        internal Type Type { get; } = type;
    }
}
