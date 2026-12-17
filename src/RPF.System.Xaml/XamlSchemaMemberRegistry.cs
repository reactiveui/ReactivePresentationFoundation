// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

using static RPF.XamlValueSerializerRegistry;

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

    /// <summary>Retains the broader method metadata required by the CLR delegate binder.</summary>
    private static readonly ConditionalWeakTable<Type, HandlerRegistration> HandlerTypes = new();

    /// <summary>Records types whose schema members are not enumerated, without preserving any metadata.</summary>
    private static readonly ConditionalWeakTable<Type, object> MemberlessTypes = new();

    /// <summary>Gets whether unrestricted schema member reflection is enabled; the general RPF.ReflectionFallbackEnabled switch must also be on.</summary>
    public static bool ReflectionFallbackEnabled => ConverterReflectionFallbackEnabled && FallbackSwitchEnabled;

    /// <summary>Gets the switch of this registry alone, which is on unless dynamic code is unsupported or the application turns it off.</summary>
    [FeatureSwitchDefinition("RPF.XamlSchemaMemberReflectionFallbackEnabled")]
    internal static bool FallbackSwitchEnabled =>
        AppContext.TryGetSwitch("RPF.XamlSchemaMemberReflectionFallbackEnabled", out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;

    /// <summary>Preserves constructors, properties, events and methods on an exact schema type.</summary>
    /// <param name="type">The CLR type inspected by the XAML schema.</param>
    public static void Register([DynamicallyAccessedMembers(Members)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = Types.TryAdd(type, new(type));
    }

    /// <summary>Preserves all methods on an exact CLR type used for XAML assignment handlers.</summary>
    /// <param name="type">The CLR type declaring or inheriting assignment handlers.</param>
    /// <remarks>This registration is separate from schema member registration because delegate binding requires inherited nonpublic method metadata.</remarks>
    public static void RegisterHandlerType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.AllMethods)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = HandlerTypes.TryAdd(type, new(type));
    }

    /// <summary>Records a type that has no schema members to enumerate, so that registered-only discovery returns none for it.</summary>
    /// <param name="type">The CLR type, normally a reflection type of the base class library such as <see cref="Type"/>.</param>
    /// <remarks>This keeps no member metadata. A later or earlier <see cref="Register"/> call for the same type takes precedence.</remarks>
    public static void RegisterMemberless(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = MemberlessTypes.TryAdd(type, new());
    }

    /// <summary>Creates a markup extension handler using the CLR delegate binder.</summary>
    /// <param name="type">The exact handler owner type.</param>
    /// <param name="name">The handler method name.</param>
    /// <returns>The bound handler.</returns>
    internal static EventHandler<XamlSetMarkupExtensionEventArgs> CreateMarkupExtensionHandler(Type type, string name) =>
        ConverterReflectionFallbackEnabled && FallbackSwitchEnabled
            ? CreateMarkupExtensionHandlerWithReflection(type, name)
            : (EventHandler<XamlSetMarkupExtensionEventArgs>)Delegate.CreateDelegate(typeof(EventHandler<XamlSetMarkupExtensionEventArgs>), GetRegisteredHandlerType(type), name);

    /// <summary>Creates a type converter handler using the CLR delegate binder.</summary>
    /// <param name="type">The exact handler owner type.</param>
    /// <param name="name">The handler method name.</param>
    /// <returns>The bound handler.</returns>
    internal static EventHandler<XamlSetTypeConverterEventArgs> CreateTypeConverterHandler(Type type, string name) =>
        ConverterReflectionFallbackEnabled && FallbackSwitchEnabled
            ? CreateTypeConverterHandlerWithReflection(type, name)
            : (EventHandler<XamlSetTypeConverterEventArgs>)Delegate.CreateDelegate(typeof(EventHandler<XamlSetTypeConverterEventArgs>), GetRegisteredHandlerType(type), name);

    /// <summary>Enumerates constructors with the schema's original flags.</summary>
    /// <param name="type">The inspected type.</param>
    /// <param name="flags">The schema binding flags.</param>
    /// <returns>The matching constructors.</returns>
    internal static ConstructorInfo[] GetConstructors(Type type, BindingFlags flags)
    {
        if (ConverterReflectionFallbackEnabled && FallbackSwitchEnabled)
        {
            return GetConstructorsWithReflection(type, flags);
        }

        return IsMemberless(type) ? [] : GetRegisteredType(type).GetConstructors(flags);
    }

    /// <summary>Enumerates public constructors using the parameterless reflection overload.</summary>
    /// <param name="type">The inspected type.</param>
    /// <returns>The public constructors.</returns>
    internal static ConstructorInfo[] GetPublicConstructors(Type type)
    {
        if (ConverterReflectionFallbackEnabled && FallbackSwitchEnabled)
        {
            return GetPublicConstructorsWithReflection(type);
        }

        return IsMemberless(type) ? [] : GetRegisteredType(type).GetConstructors();
    }

    /// <summary>Finds a parameterless constructor with the caller's binding flags.</summary>
    /// <param name="type">The inspected type.</param>
    /// <param name="flags">The binding flags.</param>
    /// <returns>The matching constructor, if any.</returns>
    internal static ConstructorInfo? GetParameterlessConstructor(Type type, BindingFlags flags)
    {
        if (ConverterReflectionFallbackEnabled && FallbackSwitchEnabled)
        {
            return GetParameterlessConstructorWithReflection(type, flags);
        }

        return IsMemberless(type) ? null : GetRegisteredType(type).GetConstructor(flags, null, Type.EmptyTypes, null);
    }

    /// <summary>Creates an instance using the standard reflection binder.</summary>
    /// <param name="type">The type to construct.</param>
    /// <param name="arguments">The constructor arguments.</param>
    /// <returns>The constructed instance.</returns>
    internal static object? CreateInstance(Type type, object?[]? arguments) => ConverterReflectionFallbackEnabled && FallbackSwitchEnabled
        ? CreateInstanceWithReflection(type, arguments)
        : Activator.CreateInstance(GetRegisteredType(type), arguments);

    /// <summary>Enumerates properties with the schema's original flags.</summary>
    /// <param name="type">The inspected type.</param>
    /// <param name="flags">The schema binding flags.</param>
    /// <returns>The matching properties.</returns>
    internal static PropertyInfo[] GetProperties(Type type, BindingFlags flags)
    {
        if (ConverterReflectionFallbackEnabled && FallbackSwitchEnabled)
        {
            return GetPropertiesWithReflection(type, flags);
        }

        return IsMemberless(type) ? [] : GetRegisteredType(type).GetProperties(flags);
    }

    /// <summary>Enumerates events with the schema's original flags.</summary>
    /// <param name="type">The inspected type.</param>
    /// <param name="flags">The schema binding flags.</param>
    /// <returns>The matching events.</returns>
    internal static EventInfo[] GetEvents(Type type, BindingFlags flags)
    {
        if (ConverterReflectionFallbackEnabled && FallbackSwitchEnabled)
        {
            return GetEventsWithReflection(type, flags);
        }

        return IsMemberless(type) ? [] : GetRegisteredType(type).GetEvents(flags);
    }

    /// <summary>Enumerates methods with the schema's original flags.</summary>
    /// <param name="type">The inspected type.</param>
    /// <param name="flags">The schema binding flags.</param>
    /// <returns>The matching methods.</returns>
    internal static MethodInfo[] GetMethods(Type type, BindingFlags flags)
    {
        if (ConverterReflectionFallbackEnabled && FallbackSwitchEnabled)
        {
            return GetMethodsWithReflection(type, flags);
        }

        return IsMemberless(type) ? [] : GetRegisteredType(type).GetMethods(flags);
    }

    /// <summary>Finds a parameterless method using the writer's original reflection overload.</summary>
    /// <param name="type">The inspected factory owner.</param>
    /// <param name="name">The factory method name.</param>
    /// <param name="flags">The writer's binding flags.</param>
    /// <returns>The matching method, if any.</returns>
    internal static MethodInfo? GetParameterlessMethod(Type type, string name, BindingFlags flags)
    {
        if (ConverterReflectionFallbackEnabled && FallbackSwitchEnabled)
        {
            return GetParameterlessMethodWithReflection(type, name, flags);
        }

        return IsMemberless(type) ? null : GetRegisteredType(type).GetMethod(name, flags, null, Type.EmptyTypes, null);
    }

    /// <summary>Enumerates named methods using the writer's original reflection overload.</summary>
    /// <param name="type">The inspected factory owner.</param>
    /// <param name="name">The factory method name.</param>
    /// <param name="flags">The writer's binding flags.</param>
    /// <returns>The matching members in reflection order.</returns>
    internal static MemberInfo[] GetNamedMethods(Type type, string name, BindingFlags flags) => ConverterReflectionFallbackEnabled && FallbackSwitchEnabled
        ? GetNamedMethodsWithReflection(type, name, flags)
        : GetRegisteredNamedMethods(type, name, flags);

    /// <summary>Filters preserved methods without retaining unrelated fields or nested types.</summary>
    /// <param name="type">The registered factory owner.</param>
    /// <param name="name">The factory method name.</param>
    /// <param name="flags">The binding flags.</param>
    /// <returns>The matching methods in reflection order.</returns>
    private static MemberInfo[] GetRegisteredNamedMethods(Type type, string name, BindingFlags flags)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (IsMemberless(type))
        {
            return [];
        }

        var comparison = (flags & BindingFlags.IgnoreCase) == 0 ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var methods = Array.FindAll(GetRegisteredType(type).GetMethods(flags), method => string.Equals(method.Name, name, comparison));
        return Array.ConvertAll(methods, static method => (MemberInfo)method);
    }

    /// <summary>Checks whether a type was recorded without members and was not also registered with them.</summary>
    /// <param name="type">The inspected type.</param>
    /// <returns>Whether discovery reports no members for the type.</returns>
    private static bool IsMemberless(Type type) => MemberlessTypes.TryGetValue(type, out _) && !Types.TryGetValue(type, out _);

    /// <summary>Retrieves preserved handler metadata for an exact registered type.</summary>
    /// <param name="type">The handler owner type.</param>
    /// <returns>The first registered handler type.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.AllMethods)]
    private static Type GetRegisteredHandlerType(Type type) => HandlerTypes.TryGetValue(type, out var registration)
        ? registration.Type
        : throw new InvalidOperationException($"Type '{type}' needs RPF.XamlSchemaMemberRegistry.RegisterHandlerType(typeof(T)) before registered-only XAML handler discovery.");

    /// <summary>Uses unrestricted markup extension handler binding.</summary>
    /// <param name="type">The handler owner type.</param>
    /// <param name="name">The handler method name.</param>
    /// <returns>The bound handler.</returns>
    [RequiresUnreferencedCode("XAML assignment handler binding requires preserved methods.")]
    private static EventHandler<XamlSetMarkupExtensionEventArgs> CreateMarkupExtensionHandlerWithReflection(Type type, string name) =>
        (EventHandler<XamlSetMarkupExtensionEventArgs>)Delegate.CreateDelegate(typeof(EventHandler<XamlSetMarkupExtensionEventArgs>), type, name);

    /// <summary>Uses unrestricted type converter handler binding.</summary>
    /// <param name="type">The handler owner type.</param>
    /// <param name="name">The handler method name.</param>
    /// <returns>The bound handler.</returns>
    [RequiresUnreferencedCode("XAML assignment handler binding requires preserved methods.")]
    private static EventHandler<XamlSetTypeConverterEventArgs> CreateTypeConverterHandlerWithReflection(Type type, string name) =>
        (EventHandler<XamlSetTypeConverterEventArgs>)Delegate.CreateDelegate(typeof(EventHandler<XamlSetTypeConverterEventArgs>), type, name);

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

    /// <summary>Uses unrestricted parameterless method lookup.</summary>
    /// <param name="type">The inspected factory owner.</param>
    /// <param name="name">The factory method name.</param>
    /// <param name="flags">The binding flags.</param>
    /// <returns>The matching method, if any.</returns>
    [RequiresUnreferencedCode("Factory method discovery requires preserved methods.")]
    private static MethodInfo? GetParameterlessMethodWithReflection(Type type, string name, BindingFlags flags) =>
        type.GetMethod(name, flags, null, Type.EmptyTypes, null);

    /// <summary>Uses unrestricted named method enumeration.</summary>
    /// <param name="type">The inspected factory owner.</param>
    /// <param name="name">The factory method name.</param>
    /// <param name="flags">The binding flags.</param>
    /// <returns>The matching members.</returns>
    [RequiresUnreferencedCode("Factory method discovery requires preserved methods.")]
    private static MemberInfo[] GetNamedMethodsWithReflection(Type type, string name, BindingFlags flags) =>
        type.GetMember(name, MemberTypes.Method, flags);

    /// <summary>Stores handler metadata with weak-key lifetime.</summary>
    /// <param name="type">The exact registered handler owner.</param>
    private sealed class HandlerRegistration([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.AllMethods)] Type type)
    {
        /// <summary>Gets the preserved handler type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.AllMethods)]
        internal Type Type { get; } = type;
    }

    /// <summary>Stores the annotated type with weak-key lifetime.</summary>
    /// <param name="type">The registered type.</param>
    private sealed class Registration([DynamicallyAccessedMembers(Members)] Type type)
    {
        /// <summary>Gets the preserved type.</summary>
        [DynamicallyAccessedMembers(Members)]
        internal Type Type { get; } = type;
    }
}
