// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Preserves member metadata for registered-only XAML schema discovery.</summary>
/// <remarks>Register each exact CLR type before its schema members or constructors are enumerated.</remarks>
public static class XamlSchemaMemberRegistry
{
    /// <summary>The reflection metadata used by schema member discovery.</summary>
    private const DynamicallyAccessedMemberTypes Members = DynamicallyAccessedMemberTypes.PublicConstructors |
        DynamicallyAccessedMemberTypes.NonPublicConstructors | DynamicallyAccessedMemberTypes.PublicProperties |
        DynamicallyAccessedMemberTypes.NonPublicProperties | DynamicallyAccessedMemberTypes.PublicEvents |
        DynamicallyAccessedMemberTypes.NonPublicEvents | DynamicallyAccessedMemberTypes.PublicMethods |
        DynamicallyAccessedMemberTypes.NonPublicMethods;

    /// <summary>Retains registrations without independently rooting collectible types.</summary>
    private static readonly ConditionalWeakTable<Type, Registration> Types = new();

    /// <summary>Gets whether unrestricted schema member reflection is enabled.</summary>
    [FeatureSwitchDefinition("RPF.XamlSchemaMemberReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL4000",
        Justification = "WPF-compatible reflection remains enabled by default. Trimmed and Native AOT applications must set " +
            "RPF.XamlSchemaMemberReflectionFallbackEnabled to false at publish time to remove the unrestricted fallback.")]
    public static bool ReflectionFallbackEnabled =>
        !AppContext.TryGetSwitch("RPF.XamlSchemaMemberReflectionFallbackEnabled", out var enabled) || enabled;

    /// <summary>Preserves constructors, properties, events and methods on an exact schema type.</summary>
    /// <param name="type">The CLR type inspected by the XAML schema.</param>
    public static void Register([DynamicallyAccessedMembers(Members)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = Types.TryAdd(type, new(type));
    }

    /// <summary>Enumerates constructors with the schema's original flags.</summary>
    /// <param name="type">The inspected type.</param>
    /// <param name="flags">The schema binding flags.</param>
    /// <returns>The matching constructors.</returns>
    internal static ConstructorInfo[] GetConstructors(Type type, BindingFlags flags) => ReflectionFallbackEnabled
        ? GetConstructorsWithReflection(type, flags)
        : GetRegisteredType(type).GetConstructors(flags);

    /// <summary>Enumerates public constructors using the parameterless reflection overload.</summary>
    /// <param name="type">The inspected type.</param>
    /// <returns>The public constructors.</returns>
    internal static ConstructorInfo[] GetPublicConstructors(Type type) => ReflectionFallbackEnabled
        ? GetPublicConstructorsWithReflection(type)
        : GetRegisteredType(type).GetConstructors();

    /// <summary>Finds a parameterless constructor with the caller's binding flags.</summary>
    /// <param name="type">The inspected type.</param>
    /// <param name="flags">The binding flags.</param>
    /// <returns>The matching constructor, if any.</returns>
    internal static ConstructorInfo? GetParameterlessConstructor(Type type, BindingFlags flags) => ReflectionFallbackEnabled
        ? GetParameterlessConstructorWithReflection(type, flags)
        : GetRegisteredType(type).GetConstructor(flags, null, Type.EmptyTypes, null);

    /// <summary>Creates an instance using the standard reflection binder.</summary>
    /// <param name="type">The type to construct.</param>
    /// <param name="arguments">The constructor arguments.</param>
    /// <returns>The constructed instance.</returns>
    internal static object? CreateInstance(Type type, object?[]? arguments) => ReflectionFallbackEnabled
        ? CreateInstanceWithReflection(type, arguments)
        : Activator.CreateInstance(GetRegisteredType(type), arguments);

    /// <summary>Enumerates properties with the schema's original flags.</summary>
    /// <param name="type">The inspected type.</param>
    /// <param name="flags">The schema binding flags.</param>
    /// <returns>The matching properties.</returns>
    internal static PropertyInfo[] GetProperties(Type type, BindingFlags flags) => ReflectionFallbackEnabled
        ? GetPropertiesWithReflection(type, flags)
        : GetRegisteredType(type).GetProperties(flags);

    /// <summary>Enumerates events with the schema's original flags.</summary>
    /// <param name="type">The inspected type.</param>
    /// <param name="flags">The schema binding flags.</param>
    /// <returns>The matching events.</returns>
    internal static EventInfo[] GetEvents(Type type, BindingFlags flags) => ReflectionFallbackEnabled
        ? GetEventsWithReflection(type, flags)
        : GetRegisteredType(type).GetEvents(flags);

    /// <summary>Enumerates methods with the schema's original flags.</summary>
    /// <param name="type">The inspected type.</param>
    /// <param name="flags">The schema binding flags.</param>
    /// <returns>The matching methods.</returns>
    internal static MethodInfo[] GetMethods(Type type, BindingFlags flags) => ReflectionFallbackEnabled
        ? GetMethodsWithReflection(type, flags)
        : GetRegisteredType(type).GetMethods(flags);

    /// <summary>Gets an exact registered type with preserved metadata.</summary>
    /// <param name="type">The inspected type.</param>
    /// <returns>The registered type.</returns>
    [return: DynamicallyAccessedMembers(Members)]
    private static Type GetRegisteredType(Type type) => Types.TryGetValue(type, out var registration)
        ? registration.Type
        : throw new InvalidOperationException($"Type '{type}' needs RPF.XamlSchemaMemberRegistry.Register(typeof(T)) before registered-only schema member discovery.");

    /// <summary>Uses unrestricted constructor reflection.</summary>
    /// <param name="type">The inspected type.</param>
    /// <param name="flags">The binding flags.</param>
    /// <returns>The matching constructors.</returns>
    [RequiresUnreferencedCode("Schema member discovery requires preserved constructors.")]
    private static ConstructorInfo[] GetConstructorsWithReflection(Type type, BindingFlags flags) => type.GetConstructors(flags);

    /// <summary>Uses unrestricted public constructor reflection.</summary>
    /// <param name="type">The inspected type.</param>
    /// <returns>The public constructors.</returns>
    [RequiresUnreferencedCode("Schema member discovery requires preserved constructors.")]
    private static ConstructorInfo[] GetPublicConstructorsWithReflection(Type type) => type.GetConstructors();

    /// <summary>Uses unrestricted parameterless constructor reflection.</summary>
    /// <param name="type">The inspected type.</param>
    /// <param name="flags">The binding flags.</param>
    /// <returns>The matching constructor, if any.</returns>
    [RequiresUnreferencedCode("Schema member discovery requires preserved constructors.")]
    private static ConstructorInfo? GetParameterlessConstructorWithReflection(Type type, BindingFlags flags) =>
        type.GetConstructor(flags, null, Type.EmptyTypes, null);

    /// <summary>Uses unrestricted constructor activation.</summary>
    /// <param name="type">The type to construct.</param>
    /// <param name="arguments">The constructor arguments.</param>
    /// <returns>The constructed instance.</returns>
    [RequiresUnreferencedCode("XAML construction requires preserved constructors.")]
    private static object? CreateInstanceWithReflection(Type type, object?[]? arguments) => Activator.CreateInstance(type, arguments);

    /// <summary>Uses unrestricted property reflection.</summary>
    /// <param name="type">The inspected type.</param>
    /// <param name="flags">The binding flags.</param>
    /// <returns>The matching properties.</returns>
    [RequiresUnreferencedCode("Schema member discovery requires preserved properties.")]
    private static PropertyInfo[] GetPropertiesWithReflection(Type type, BindingFlags flags) => type.GetProperties(flags);

    /// <summary>Uses unrestricted event reflection.</summary>
    /// <param name="type">The inspected type.</param>
    /// <param name="flags">The binding flags.</param>
    /// <returns>The matching events.</returns>
    [RequiresUnreferencedCode("Schema member discovery requires preserved events.")]
    private static EventInfo[] GetEventsWithReflection(Type type, BindingFlags flags) => type.GetEvents(flags);

    /// <summary>Uses unrestricted method reflection.</summary>
    /// <param name="type">The inspected type.</param>
    /// <param name="flags">The binding flags.</param>
    /// <returns>The matching methods.</returns>
    [RequiresUnreferencedCode("Schema member discovery requires preserved methods.")]
    private static MethodInfo[] GetMethodsWithReflection(Type type, BindingFlags flags) => type.GetMethods(flags);

    /// <summary>Stores the annotated type with weak-key lifetime.</summary>
    /// <param name="type">The registered type.</param>
    private sealed class Registration([DynamicallyAccessedMembers(Members)] Type type)
    {
        /// <summary>Gets the preserved type.</summary>
        [DynamicallyAccessedMembers(Members)]
        internal Type Type { get; } = type;
    }
}
