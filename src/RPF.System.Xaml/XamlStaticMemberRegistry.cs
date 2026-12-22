// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Preserves public static member metadata for registered-only XAML static lookup.</summary>
/// <remarks>This additive RPF API does not initialize the registered type or cache member values.</remarks>
public static class XamlStaticMemberRegistry
{
    /// <summary>Retains metadata while allowing a collectible type and its assembly to unload.</summary>
    private static readonly ConditionalWeakTable<Type, RegisteredType> Types = new();

    /// <summary>Gets whether ordinary reflection discovery is available.</summary>
    [FeatureSwitchDefinition("RPF.ReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
    private static bool ReflectionFallbackEnabled => RPF.XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled;

    /// <summary>Preserves a type's public field and property metadata for XAML static member lookup.</summary>
    /// <param name="type">The exact type used by the static extension.</param>
    public static void Register(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = Types.TryAdd(type, new(type));
    }

    /// <summary>Finds a public static field, including inherited fields.</summary>
    /// <param name="type">The requested owner.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The field, or null when absent.</returns>
    internal static FieldInfo? GetField(Type type, string name) =>
        ReflectionFallbackEnabled ? GetFieldWithReflection(type, name) : FindField(GetRegisteredType(type), name);

    /// <summary>Finds a public static property, including inherited properties.</summary>
    /// <param name="type">The requested owner.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The property, or null when absent.</returns>
    internal static PropertyInfo? GetProperty(Type type, string name) =>
        ReflectionFallbackEnabled ? GetPropertyWithReflection(type, name) : FindProperty(GetRegisteredType(type), name);

    /// <summary>Finds a static property on exactly the requested command owner.</summary>
    /// <param name="type">The requested command owner.</param>
    /// <param name="name">The command member name.</param>
    /// <returns>The property, or null when absent.</returns>
    internal static PropertyInfo? GetCommandProperty(Type type, string name) => ReflectionFallbackEnabled
        ? GetCommandPropertyWithReflection(type, name)
        : GetCommandOwner(type).GetProperty(name, BindingFlags.Public | BindingFlags.Static);

    /// <summary>Finds a static field on exactly the requested command owner.</summary>
    /// <param name="type">The requested command owner.</param>
    /// <param name="name">The command member name.</param>
    /// <returns>The field, or null when absent.</returns>
    internal static FieldInfo? GetCommandField(Type type, string name) => ReflectionFallbackEnabled
        ? GetCommandFieldWithReflection(type, name)
        : GetCommandOwner(type).GetField(name, BindingFlags.Public | BindingFlags.Static);

    /// <summary>Lets the command converter report unsupported input when an owner has no preserved metadata.</summary>
    /// <param name="type">The requested owner.</param>
    /// <returns>The registered command owner.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties)]
    private static Type GetCommandOwner(Type type) =>
        Types.TryGetValue(type, out var registration)
            ? registration.Type
            : throw new NotSupportedException($"Type '{type}' needs RPF.XamlStaticMemberRegistry.Register(typeof(T)) before registered-only command lookup.");

    /// <summary>Finds an exact command property using unrestricted metadata.</summary>
    /// <param name="type">The requested command owner.</param>
    /// <param name="name">The command member name.</param>
    /// <returns>The property, or null when absent.</returns>
    [RequiresUnreferencedCode("Command property lookup requires preserved public properties.")]
    private static PropertyInfo? GetCommandPropertyWithReflection(Type type, string name) =>
        type.GetProperty(name, BindingFlags.Public | BindingFlags.Static);

    /// <summary>Finds an exact command field using unrestricted metadata.</summary>
    /// <param name="type">The requested command owner.</param>
    /// <param name="name">The command member name.</param>
    /// <returns>The field, or null when absent.</returns>
    [RequiresUnreferencedCode("Command field lookup requires preserved public fields.")]
    private static FieldInfo? GetCommandFieldWithReflection(Type type, string name) =>
        type.GetField(name, BindingFlags.Public | BindingFlags.Static);

    /// <summary>Finds the type carrying the required preserved metadata.</summary>
    /// <param name="type">The exact requested owner.</param>
    /// <returns>The registered owner.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties)]
    private static Type GetRegisteredType(Type type) =>
        Types.TryGetValue(type, out var registration)
            ? registration.Type
            : throw new InvalidOperationException($"Type '{type}' needs RPF.XamlStaticMemberRegistry.Register(typeof(T)) before registered-only XAML static lookup.");

    /// <summary>Uses unrestricted field discovery in an ordinary application.</summary>
    /// <param name="type">The requested owner.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The matching field.</returns>
    [RequiresUnreferencedCode("Static field lookup requires preserved public fields.")]
    private static FieldInfo? GetFieldWithReflection(Type type, string name) =>
        FindField(type, name);

    /// <summary>Uses unrestricted property discovery in an ordinary application.</summary>
    /// <param name="type">The requested owner.</param>
    /// <param name="name">The member name.</param>
    /// <returns>The matching property.</returns>
    [RequiresUnreferencedCode("Static property lookup requires preserved public properties.")]
    private static PropertyInfo? GetPropertyWithReflection(Type type, string name) =>
        FindProperty(type, name);

    /// <summary>Searches each type in the hierarchy in WPF order.</summary>
    /// <param name="type">The owner with public fields preserved.</param>
    /// <param name="name">The requested field name.</param>
    /// <returns>The first matching field.</returns>
    private static FieldInfo? FindField([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] Type type, string name)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.GetField(name, BindingFlags.Public | BindingFlags.Static) is { } field)
            {
                return field;
            }
        }

        return null;
    }

    /// <summary>Searches each type in the hierarchy after the complete field pass.</summary>
    /// <param name="type">The owner with public properties preserved.</param>
    /// <param name="name">The requested property name.</param>
    /// <returns>The first matching property.</returns>
    private static PropertyInfo? FindProperty([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type, string name)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.GetProperty(name, BindingFlags.Public | BindingFlags.Static) is { } property)
            {
                return property;
            }
        }

        return null;
    }

    /// <summary>Stores the annotated type without strongly retaining the weak table key independently.</summary>
    /// <param name="type">The owner with public member metadata preserved.</param>
    private sealed class RegisteredType(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties)] Type type)
    {
        /// <summary>Gets the preserved owner.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields | DynamicallyAccessedMemberTypes.PublicProperties)]
        internal Type Type { get; } = type;
    }
}
