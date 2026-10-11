// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF;

/// <summary>Registers the type initialization and conversion contracts needed by Native AOT applications.</summary>
/// <remarks>
/// RPF generates registrations for discoverable owners and converter targets. Register additional closed
/// types explicitly when they originate in assemblies built without the RPF generator. Registration does
/// not run the registered type's static constructor. Ordinary applications retain TypeDescriptor discovery.
/// </remarks>
public static partial class RuntimeTypeRegistry
{
    /// <summary>Retains lazy initializer delegates without executing them under a registry lock.</summary>
    private static readonly ConcurrentDictionary<Type, Action> Initializers = new();

    /// <summary>Remembers for each assembly whether it is one of the core assemblies, whose types initialize in their own order.</summary>
    private static readonly ConcurrentDictionary<Assembly, bool> CoreAssemblies = new();

    /// <summary>Retains the public methods used by the default binding parser.</summary>
    private static readonly ConcurrentDictionary<Type, ConversionType> ConversionTypes = new();

    /// <summary>Retains the typed value tables of registered enums, which take no part in the parsing or public method registrations.</summary>
    private static readonly ConcurrentDictionary<Type, Func<Array>> EnumTypes = new();

    /// <summary>Retains public CLR property and field metadata for registered binding types.</summary>
    private static readonly ConcurrentDictionary<Type, PropertyLookupType> PropertyLookupTypes = new();

    /// <summary>Retains exact type-object registrations for provider-sensitive wrapper lookup.</summary>
    private static readonly ConditionalWeakTable<Type, PropertyLookupType> ExactPropertyLookupTypes = new();

    /// <summary>Retains exact type-object registrations for public accessor method lookup.</summary>
    private static readonly ConditionalWeakTable<Type, PublicMethodLookupType> PublicMethodLookupTypes = new();

    /// <summary>Retains optional custom-type readers by object identity without extending their lifetime.</summary>
    private static readonly ConditionalWeakTable<Type, CustomTypeProperties> CustomTypeReaders = new();

    /// <summary>Indexes explicitly retained type names by their defining assembly.</summary>
    private static readonly ConditionalWeakTable<Assembly, ConcurrentDictionary<string, Type>> TypeNames = new();

    /// <summary>Keeps the provider lifecycle callback alive while this assembly is loaded.</summary>
    private static readonly Func<Type, bool> ProviderRegistrationHook = EnsureRegisteredConverterProvider;

    /// <summary>Registers the bounded built-in conversion set only when reflection is unavailable.</summary>
    static RuntimeTypeRegistry()
    {
        System.Xaml.XamlRegisteredConverter.SetOwnedProviderRegistrationHook(ProviderRegistrationHook);
        if (ReflectionFallbackEnabled)
        {
            return;
        }

        RuntimeTypeRegistration<object>.RegisterConverter();
        RuntimeTypeRegistration<string>.RegisterConverter();
        RuntimeTypeRegistration<bool>.RegisterConverter();
        RuntimeTypeRegistration<byte>.RegisterConverter();
        RuntimeTypeRegistration<sbyte>.RegisterConverter();
        RuntimeTypeRegistration<char>.RegisterConverter();
        RuntimeTypeRegistration<short>.RegisterConverter();
        RuntimeTypeRegistration<ushort>.RegisterConverter();
        RuntimeTypeRegistration<int>.RegisterConverter();
        RuntimeTypeRegistration<uint>.RegisterConverter();
        RuntimeTypeRegistration<long>.RegisterConverter();
        RuntimeTypeRegistration<ulong>.RegisterConverter();
        RuntimeTypeRegistration<float>.RegisterConverter();
        RuntimeTypeRegistration<double>.RegisterConverter();
        RuntimeTypeRegistration<decimal>.RegisterConverter();
        RuntimeTypeRegistration<DateTime>.RegisterConverter();
        RuntimeTypeRegistration<DateTimeOffset>.RegisterConverter();
        RuntimeTypeRegistration<TimeSpan>.RegisterConverter();
        RuntimeTypeRegistration<Guid>.RegisterConverter();
        RuntimeTypeRegistration<Uri>.RegisterConverter();
    }

    /// <summary>Gets whether legacy reflection discovery is available in this application.</summary>
    /// <remarks>The RPF build assets disable this feature for trimming and Native AOT publication.</remarks>
    [FeatureSwitchDefinition("RPF.ReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
    public static bool ReflectionFallbackEnabled => RPF.XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled;

    /// <summary>Registers lazy CLR initialization for a closed owner type.</summary>
    /// <param name="type">The owner whose static constructor must remain available.</param>
    public static void RegisterInitializer([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        RegisterInitializer(type, () => RuntimeHelpers.RunClassConstructor(type.TypeHandle));
    }

    /// <summary>Registers lazy initialization for an owner that cannot be supplied as a generic argument.</summary>
    /// <param name="type">The exact owner type.</param>
    /// <param name="initializer">An action that calls RunClassConstructor with the concrete owner's type handle.</param>
    public static void RegisterInitializer(Type type, Action initializer)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(initializer);
        _ = Initializers.TryAdd(type, initializer);
        RegisterTypeName(type);
    }

    /// <summary>Registers a runtime type for assembly-qualified, registered-only name lookup.</summary>
    /// <param name="type">The type whose runtime name will be available.</param>
    /// <remarks>This does not preserve members, register converters, or run the type initializer.</remarks>
    public static void RegisterTypeName(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (type.FullName is not { } name)
        {
            return;
        }

        var names = TypeNames.GetValue(type.Assembly, static _ => new(StringComparer.Ordinal));
        _ = names.TryAdd(name, type);
    }

    /// <summary>Finds an explicitly registered type in its exact defining assembly.</summary>
    /// <param name="assembly">The defining assembly.</param>
    /// <param name="fullName">The case-sensitive runtime full name.</param>
    /// <param name="type">The registered type, when found.</param>
    /// <returns>Whether a matching type was registered.</returns>
    public static bool TryGetRegisteredType(Assembly assembly, string fullName, [NotNullWhen(true)] out Type? type)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(fullName);
        type = TypeNames.TryGetValue(assembly, out var names) && names.TryGetValue(fullName, out var found) ? found : null;
        return type is not null;
    }

    /// <summary>Runs an owner's static constructor at the normal WPF lookup point.</summary>
    /// <param name="type">The exact owner to initialize.</param>
    public static void EnsureInitialized(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (Initializers.TryGetValue(type, out var initialize))
        {
            initialize();
        }
        else if (ReflectionFallbackEnabled)
        {
            RuntimeHelpers.RunClassConstructor(type.TypeHandle);
        }
        else if (type != typeof(object) && type != typeof(ValueType) && type != typeof(Enum))
        {
            throw new RuntimeTypeRegistrationException($"Type '{type}' needs RPF.RuntimeTypeRegistry.RegisterInitializer(typeof(T)) before Native AOT owner lookup.");
        }
    }

    /// <summary>Gets the current TypeDescriptor converter using the application's supported discovery path.</summary>
    /// <param name="type">The conversion source or destination type.</param>
    /// <returns>The type's converter, including any registered TypeDescriptor provider.</returns>
    /// <remarks>In registered-only mode, direct TypeDescriptor registration is accepted as well as RPF registration.</remarks>
    public static TypeConverter GetConverter(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (ReflectionFallbackEnabled)
        {
            return TypeDescriptor.GetConverter(type);
        }

        if (!ConversionTypes.TryGetValue(type, out var registration))
        {
            if (!TypeDescriptor.GetProvider(type).IsRegisteredType(type))
            {
                throw MissingConverter(type);
            }

            return TypeDescriptor.GetConverterFromRegisteredType(type);
        }

        registration.EnsureProviderRegistered();
        return TypeDescriptor.GetConverterFromRegisteredType(type);
    }

    /// <summary>Gets the current TypeDescriptor converter for a particular instance.</summary>
    /// <param name="instance">The conversion source, including any instance-specific provider.</param>
    /// <returns>The instance's current converter.</returns>
    /// <remarks>In registered-only mode, a provider may supply a directly registered instance type without RPF registration.</remarks>
    public static TypeConverter GetConverterForInstance(object instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
        if (ReflectionFallbackEnabled)
        {
            return TypeDescriptor.GetConverter(instance);
        }

        var type = instance.GetType();
        if (!ConversionTypes.TryGetValue(type, out var registration))
        {
            if (!TypeDescriptor.GetProvider(instance).IsRegisteredType(type))
            {
                throw MissingConverter(type);
            }

            return TypeDescriptor.GetConverterFromRegisteredType(instance);
        }

        registration.EnsureProviderRegistered(instance);
        return TypeDescriptor.GetConverterFromRegisteredType(instance);
    }

    /// <summary>Gets current property descriptors for a type using the supported discovery path.</summary>
    /// <param name="type">The type whose properties are requested.</param>
    /// <returns>The type's current property descriptors.</returns>
    /// <remarks>Registered-only applications must register the type or provide registered-type descriptors.</remarks>
    public static PropertyDescriptorCollection GetPropertiesForType(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (ReflectionFallbackEnabled)
        {
            return TypeDescriptor.GetProperties(type);
        }

        if (ConversionTypes.TryGetValue(type, out var registration))
        {
            registration.EnsureProviderRegistered();
        }

        return TypeDescriptor.GetPropertiesFromRegisteredType(type);
    }

    /// <summary>Gets current property descriptors for an instance using the supported discovery path.</summary>
    /// <param name="instance">The object, including any instance-specific provider.</param>
    /// <returns>The instance's current property descriptors.</returns>
    /// <remarks>Registered-only applications must register the instance type or provide registered-type descriptors.</remarks>
    public static PropertyDescriptorCollection GetPropertiesForInstance(object instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
        if (ReflectionFallbackEnabled)
        {
            return TypeDescriptor.GetProperties(instance);
        }

        if (ConversionTypes.TryGetValue(instance.GetType(), out var registration))
        {
            registration.EnsureProviderRegistered(instance);
        }

        return TypeDescriptor.GetPropertiesFromRegisteredType(instance);
    }

    /// <summary>Preserves public CLR properties and dependency-property fields for registered-only binding lookup.</summary>
    /// <param name="type">The exact runtime type used as a binding source or target.</param>
    public static void RegisterPropertyLookup(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        XamlStaticMemberRegistry.Register(type);
        var registration = new PropertyLookupType(type);
        _ = PropertyLookupTypes.TryAdd(type, registration);
        _ = ExactPropertyLookupTypes.TryAdd(type, registration);
        RegisterTypeName(type);
    }

    /// <summary>Preserves public methods for registered-only discovery on an exact reflection type.</summary>
    /// <param name="type">The exact runtime or custom type whose public methods will be inspected.</param>
    /// <remarks>When a type provider projects a different reflection type, register that projected type as well.</remarks>
    public static void RegisterPublicMethodLookup([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _ = PublicMethodLookupTypes.TryAdd(type, new(type));
    }

    /// <summary>Preserves an exact input type for its current type-description provider's reflection-type lookup.</summary>
    /// <param name="type">The owner or property type passed to the provider.</param>
    /// <remarks>The provider is queried on every lookup; register types supplied dynamically by the application.</remarks>
    public static void RegisterReflectionTypeInput(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)] Type type)
        => ReflectionTypeInputRegistry.Register(type);

    /// <summary>Registers an uncached property reader for an exact custom type object.</summary>
    /// <param name="type">The exact custom type returned by an item provider.</param>
    /// <param name="getProperties">Reads the properties that the custom type would return at that moment.</param>
    /// <remarks>The reader is used only when reflection fallback is disabled and must preserve the custom type's ordering, failures and metadata.</remarks>
    public static void RegisterCustomTypeProperties(Type type, Func<PropertyInfo[]?> getProperties)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(getProperties);
        CustomTypeReaders.GetValue(type, _ => new(getProperties)).Set(getProperties);
    }

    /// <summary>Reads public properties from the exact type supplied by a custom-type provider.</summary>
    /// <param name="type">The type returned by the provider.</param>
    /// <returns>The current reflection properties, or null if the custom type returns null.</returns>
    public static PropertyInfo[]? GetCustomTypeProperties(Type type)
    {
        // Match the dereference performed by WPF when a provider returns null.
        _ = ((object)type).GetType();
        if (ReflectionFallbackEnabled)
        {
            return type.GetProperties();
        }

        if (CustomTypeReaders.TryGetValue(type, out var reader))
        {
            return reader.Read();
        }

        if (PropertyLookupTypes.TryGetValue(type, out var registration) && ReferenceEquals(type, registration.Type))
        {
            return registration.Type.GetProperties();
        }

        throw new RuntimeTypeRegistrationException("Register the exact custom type with RPF.RuntimeTypeRegistry.RegisterCustomTypeProperties before Native AOT property discovery.");
    }

    /// <summary>Looks up a public CLR property using the supported discovery path.</summary>
    /// <param name="type">The exact runtime type.</param>
    /// <param name="name">The case-sensitive property name.</param>
    /// <returns>The reflected property, or null if it is absent.</returns>
    public static PropertyInfo? GetPublicProperty(Type type, string name)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(name);
        return ReflectionFallbackEnabled
            ? GetPublicPropertyWithReflection(type, name)
            : GetPropertyLookupType(type).Type.GetProperty(name);
    }

    /// <summary>Gets the preserved type metadata needed to find public Parse overloads.</summary>
    /// <param name="type">The parsing target type.</param>
    /// <returns>The registered type, with public methods preserved.</returns>
    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)]
    public static Type GetParsingType(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (ConversionTypes.TryGetValue(type, out var registration))
        {
            return registration.Type;
        }

        // An enum has no public Parse method to find, so object stands in as its parsing type.
        return EnumTypes.ContainsKey(type) ? typeof(object) : throw MissingConverter(type);
    }

    /// <summary>Looks up the preserved public methods for a registered conversion type.</summary>
    /// <param name="type">The requested type.</param>
    /// <param name="parsingType">The registered type when available.</param>
    /// <returns>Whether the type has an RPF converter registration.</returns>
    public static bool TryGetRegisteredParsingType(Type type, [NotNullWhen(true)][DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] out Type? parsingType)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (ConversionTypes.TryGetValue(type, out var registration))
        {
            parsingType = registration.Type;
            return true;
        }

        // An enum has no public Parse method to find, so object stands in as its parsing type.
        parsingType = EnumTypes.ContainsKey(type) ? typeof(object) : null;
        return parsingType is not null;
    }

    /// <summary>Gets the current type-level attributes of an instance using the supported discovery path.</summary>
    /// <param name="instance">The object, including any instance-specific provider.</param>
    /// <returns>The instance's current attributes.</returns>
    /// <remarks>Registered-only applications must register the instance type or provide registered-type descriptors.</remarks>
    internal static AttributeCollection GetAttributesForInstance(object instance)
    {
        if (ReflectionFallbackEnabled)
        {
            return GetAttributesForInstanceWithReflection(instance);
        }

        var type = instance.GetType();
        _ = EnsureRegisteredConverterProvider(type);
        return TypeDescriptor.GetProvider(instance).GetTypeDescriptorFromRegisteredType(type, instance)!.GetAttributes();
    }

    /// <summary>
    /// Runs the static constructors of the base types of an owner before the owner overrides metadata, as WPF does: the override merges
    /// with the metadata of the base type, which the base type supplies in its own static constructor. The runtime runs the static
    /// constructor of a derived type first, so without this an override would miss what its base types override. The types of the core
    /// assemblies are left to the order they were written for, because their static constructors refer to each other. A base type that
    /// is neither registered nor reachable by reflection is left as it is.
    /// </summary>
    /// <param name="type">The owner that is about to override metadata.</param>
    internal static void InitializeBaseTypes(Type type)
    {
        if (CoreAssemblies.GetOrAdd(type.Assembly, static assembly => assembly.GetName().Name is "WindowsBase" or "PresentationCore" or "PresentationFramework"))
        {
            return;
        }

        for (var baseType = type.BaseType; baseType is not null && baseType != typeof(object); baseType = baseType.BaseType)
        {
            if (Initializers.TryGetValue(baseType, out var initialize))
            {
                initialize();
            }
            else if (ReflectionFallbackEnabled)
            {
                RuntimeHelpers.RunClassConstructor(baseType.TypeHandle);
            }
        }
    }

    /// <summary>Finds a public CLR property with the exact requested property type.</summary>
    /// <param name="type">The exact runtime type.</param>
    /// <param name="name">The case-sensitive property name.</param>
    /// <param name="propertyType">The required property type.</param>
    /// <returns>The matching property, or null if it is absent.</returns>
    internal static PropertyInfo? GetPublicPropertyOfType(Type type, string name, Type propertyType) =>
        ReflectionFallbackEnabled
            ? GetPublicPropertyWithReflection(type, name, propertyType)
            : GetExactPropertyLookupType(type).Type.GetProperty(name, propertyType);

    /// <summary>Resolves the current provider's reflection type using the configured discovery path.</summary>
    /// <param name="type">The original provider input.</param>
    /// <returns>The type returned by the current provider.</returns>
    internal static Type GetProviderReflectionType(Type type) => ReflectionFallbackEnabled
        ? GetProviderReflectionTypeWithReflection(type)
        : TypeDescriptor.GetReflectionType(ReflectionTypeInputRegistry.Get(type));

    /// <summary>Gets declared public static methods in the order supplied by the exact reflection type.</summary>
    /// <param name="type">The exact reflection type.</param>
    /// <returns>The methods supplied by the type.</returns>
    internal static MethodInfo[] GetDeclaredPublicStaticMethods(Type type)
    {
        if (ReflectionFallbackEnabled)
        {
            return GetDeclaredPublicStaticMethodsWithReflection(type);
        }

        return EnumTypes.ContainsKey(type)
            ? []
            : GetPublicMethodLookupType(type).Type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
    }

    /// <summary>Looks up a public static field, including fields inherited from base types.</summary>
    /// <param name="type">The exact runtime type.</param>
    /// <param name="name">The case-sensitive field name.</param>
    /// <returns>The reflected field, or null if it is absent.</returns>
    internal static FieldInfo? GetPublicStaticField(Type type, string name) =>
        ReflectionFallbackEnabled
            ? GetPublicStaticFieldWithReflection(type, name)
            : GetPropertyLookupType(type).Type.GetField(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);

    /// <summary>Looks up a public static property, including inherited properties.</summary>
    /// <param name="type">The exact runtime type.</param>
    /// <param name="name">The case-sensitive property name.</param>
    /// <returns>The reflected property, or null if it is absent.</returns>
    internal static PropertyInfo? GetPublicStaticProperty(Type type, string name) =>
        ReflectionFallbackEnabled
            ? GetPublicStaticPropertyWithReflection(type, name)
            : GetPropertyLookupType(type).Type.GetProperty(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);

    /// <summary>Resolves a CLR property using WPF property-path lookup rules.</summary>
    /// <param name="type">The property owner.</param>
    /// <param name="name">The case-sensitive property name.</param>
    /// <returns>The matching property, or null.</returns>
    internal static PropertyInfo? GetPropertyPathProperty(Type type, string name) =>
        ReflectionFallbackEnabled
            ? GetPropertyPathPropertyWithReflection(type, name)
            : FindPropertyPathProperty(GetPropertyLookupType(type).Type, name);

    /// <summary>Retains the registered conversion type's public parsing methods.</summary>
    /// <param name="type">The type with preserved public methods.</param>
    /// <param name="registerProvider">Registers the type with the current TypeDescriptor provider.</param>
    internal static void RegisterParsingType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] Type type, Action<TypeDescriptionProvider> registerProvider)
    {
        _ = ConversionTypes.TryAdd(type, new(type, registerProvider));
    }

    /// <summary>Registers an enum with a typed table of its values.</summary>
    /// <param name="type">The exact enum type.</param>
    /// <param name="createValues">Creates a fresh array of the values in the order of <c>Enum.GetValues</c>.</param>
    /// <remarks>
    /// The registration replaces the conversion registration for an enum: TypeDescriptor supplies the converter of an enum without
    /// registration, an enum has no <c>Parse</c> method and declares no public static method.
    /// </remarks>
    internal static void RegisterEnumType(Type type, Func<Array> createValues) => _ = EnumTypes.TryAdd(type, createValues);

    /// <summary>Creates the values of a registered enum.</summary>
    /// <param name="type">The enum type.</param>
    /// <param name="values">A fresh array of the values, when the enum was registered.</param>
    /// <returns>Whether the enum was registered with a value table.</returns>
    internal static bool TryGetEnumValues(Type type, [NotNullWhen(true)] out Array? values)
    {
        if (EnumTypes.TryGetValue(type, out var create))
        {
            values = create();
            return true;
        }

        values = null;
        return false;
    }

    /// <summary>Restores an RPF-registered type's current provider without requiring RPF registration for other types.</summary>
    /// <param name="type">The type whose current provider is about to supply a converter.</param>
    /// <returns>Whether WindowsBase owns this type's registration.</returns>
    internal static bool EnsureRegisteredConverterProvider(Type type)
    {
        _ = ConversionTypes.TryGetValue(type, out var registration);
        registration?.EnsureProviderRegistered();
        return registration is not null;
    }

    /// <summary>Uses ordinary TypeDescriptor discovery for the reflection type.</summary>
    /// <param name="type">The provider input.</param>
    /// <returns>The type returned by the current provider.</returns>
    [RequiresUnreferencedCode("Reflection-type discovery requires the input type's preserved public fields and constructor.")]
    private static Type GetProviderReflectionTypeWithReflection(Type type) => TypeDescriptor.GetReflectionType(type);

    /// <summary>Reads instance attributes through ordinary TypeDescriptor discovery.</summary>
    /// <param name="instance">The object whose attributes are requested.</param>
    /// <returns>The current attributes.</returns>
    [RequiresUnreferencedCode("TypeDescriptor attribute discovery requires the instance type's preserved members and interfaces.")]
    private static AttributeCollection GetAttributesForInstanceWithReflection(object instance) => TypeDescriptor.GetAttributes(instance);

    /// <summary>Performs legacy CLR property discovery when reflection fallback is enabled.</summary>
    /// <param name="type">The runtime type.</param>
    /// <param name="name">The property name.</param>
    /// <returns>The property, or null.</returns>
    [RequiresUnreferencedCode("CLR property lookup requires preserved public properties.")]
    private static PropertyInfo? GetPublicPropertyWithReflection(Type type, string name) => type.GetProperty(name);

    /// <summary>Performs legacy CLR property lookup with the specified property type.</summary>
    /// <param name="type">The runtime type.</param>
    /// <param name="name">The property name.</param>
    /// <param name="propertyType">The required property type.</param>
    /// <returns>The matching property, or null if absent.</returns>
    [RequiresUnreferencedCode("CLR property lookup requires preserved public properties.")]
    private static PropertyInfo? GetPublicPropertyWithReflection(Type type, string name, Type propertyType) => type.GetProperty(name, propertyType);

    /// <summary>Uses reflection to enumerate declared public static methods.</summary>
    /// <param name="type">The exact reflection type.</param>
    /// <returns>The matching methods.</returns>
    [RequiresUnreferencedCode("Method lookup requires preserved public methods.")]
    private static MethodInfo[] GetDeclaredPublicStaticMethodsWithReflection(Type type) =>
        type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);

    /// <summary>Performs legacy CLR field discovery when reflection fallback is enabled.</summary>
    /// <param name="type">The runtime type.</param>
    /// <param name="name">The field name.</param>
    /// <returns>The field, or null.</returns>
    [RequiresUnreferencedCode("CLR field lookup requires preserved public fields.")]
    private static FieldInfo? GetPublicStaticFieldWithReflection(Type type, string name) =>
        type.GetField(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);

    /// <summary>Performs legacy CLR static property discovery when reflection fallback is enabled.</summary>
    /// <param name="type">The runtime type.</param>
    /// <param name="name">The property name.</param>
    /// <returns>The property, or null.</returns>
    [RequiresUnreferencedCode("CLR property lookup requires preserved public properties.")]
    private static PropertyInfo? GetPublicStaticPropertyWithReflection(Type type, string name) =>
        type.GetProperty(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);

    /// <summary>Performs property-path lookup through unrestricted reflection.</summary>
    /// <param name="type">The property owner.</param>
    /// <param name="name">The case-sensitive property name.</param>
    /// <returns>The matching property, or null.</returns>
    [RequiresUnreferencedCode("Property-path CLR lookup requires preserved public properties.")]
    private static PropertyInfo? GetPropertyPathPropertyWithReflection(Type type, string name) => FindPropertyPathProperty(type, name);

    /// <summary>Finds a property, choosing the nearest instance declaration when lookup is ambiguous.</summary>
    /// <param name="type">The property owner with preserved public properties.</param>
    /// <param name="name">The case-sensitive property name.</param>
    /// <returns>The matching property, or null.</returns>
    private static PropertyInfo? FindPropertyPathProperty([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type, string name)
    {
        try
        {
            return type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        }
        catch (AmbiguousMatchException)
        {
            for (var current = type; current is not null; current = current.BaseType)
            {
                var candidate = current.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                if (candidate is not null)
                {
                    return candidate;
                }
            }

            return null;
        }
    }

    /// <summary>Gets the metadata preserved for CLR binding property lookup.</summary>
    /// <param name="type">The exact runtime type.</param>
    /// <returns>The registered metadata.</returns>
    private static PropertyLookupType GetPropertyLookupType(Type type) =>
        PropertyLookupTypes.TryGetValue(type, out var registration)
            ? registration
            : throw new RuntimeTypeRegistrationException($"Type '{type}' needs RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(T)) before Native AOT CLR property lookup.");

    /// <summary>Gets metadata for the exact type object used for CLR-wrapper lookup.</summary>
    /// <param name="type">The exact runtime or custom type object.</param>
    /// <returns>The registered metadata.</returns>
    private static PropertyLookupType GetExactPropertyLookupType(Type type) =>
        ExactPropertyLookupTypes.TryGetValue(type, out var registration)
            ? registration
            : throw new RuntimeTypeRegistrationException($"Type '{type}' needs RPF.RuntimeTypeRegistry.RegisterPropertyLookup(type) for this exact type before Native AOT CLR property lookup.");

    /// <summary>Gets public method metadata for the exact type object supplied by a provider.</summary>
    /// <param name="type">The exact reflection type.</param>
    /// <returns>The registered metadata.</returns>
    private static PublicMethodLookupType GetPublicMethodLookupType(Type type) =>
        PublicMethodLookupTypes.TryGetValue(type, out var registration)
            ? registration
            : throw new RuntimeTypeRegistrationException(
                $"Type '{type}' needs RPF.RuntimeTypeRegistry.RegisterPublicMethodLookup(type) for this exact reflection type before Native AOT method lookup.");

    /// <summary>Creates an actionable error for a missing conversion registration.</summary>
    /// <param name="type">The missing type.</param>
    /// <returns>The registration exception.</returns>
    private static RuntimeTypeRegistrationException MissingConverter(Type type) =>
        new($"Type '{type}' needs RPF.RuntimeTypeRegistration<T>.RegisterConverter() before Native AOT conversion.");

    /// <summary>Stores the latest reader without caching any returned metadata.</summary>
    /// <param name="read">The initial reader.</param>
    private sealed class CustomTypeProperties(Func<PropertyInfo[]?> read)
    {
        /// <summary>The current reader.</summary>
        private Func<PropertyInfo[]?> _read = read;

        /// <summary>Updates the reader for subsequent lookups.</summary>
        /// <param name="read">The new reader.</param>
        internal void Set(Func<PropertyInfo[]?> read) => Volatile.Write(ref _read, read);

        /// <summary>Runs the current reader.</summary>
        /// <returns>The current properties.</returns>
        internal PropertyInfo[]? Read() => Volatile.Read(ref _read)();
    }

    /// <summary>Retains the public property and field metadata required for binding lookup.</summary>
    /// <param name="type">The exact preserved type.</param>
    private sealed class PropertyLookupType(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)] Type type)
    {
        /// <summary>Gets the preserved type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicFields)]
        internal Type Type { get; } = type;
    }

    /// <summary>Retains the exact type and its public method preservation contract.</summary>
    /// <param name="type">The preserved reflection type.</param>
    private sealed class PublicMethodLookupType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] Type type)
    {
        /// <summary>Gets the preserved type.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)]
        internal Type Type { get; } = type;
    }

    /// <summary>Stores annotated type metadata without losing the public-method preservation contract.</summary>
    /// <param name="type">The preserved conversion type.</param>
    /// <param name="registerProvider">Registers with the current type provider.</param>
    private sealed class ConversionType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] Type type, Action<TypeDescriptionProvider> registerProvider)
    {
        /// <summary>Tracks registrations currently being checked on this thread.</summary>
        [ThreadStatic]
        private static HashSet<ConversionType>? _registering;

        /// <summary>Gets the exact conversion type with public methods preserved.</summary>
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)]
        internal Type Type { get; } = type;

        /// <summary>Restores registration after a provider change exposes an unregistered provider.</summary>
        /// <param name="instance">The object whose provider will be queried, or null for type-level lookup.</param>
        internal void EnsureProviderRegistered(object? instance = null)
        {
            var registering = _registering ??= [];
            if (!registering.Add(this))
            {
                return;
            }

            try
            {
                var provider = instance is null ? TypeDescriptor.GetProvider(Type) : TypeDescriptor.GetProvider(instance);
                if (!provider.IsRegisteredType(Type))
                {
                    registerProvider(provider);
                }
            }
            finally
            {
                _ = registering.Remove(this);
            }
        }
    }
}
