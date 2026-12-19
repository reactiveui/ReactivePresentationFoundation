// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

/// <summary>Identifies a typed local value with a default and synchronous change callback.</summary>
[System.ComponentModel.TypeConverter("System.Windows.Markup.DependencyPropertyConverter, PresentationFramework, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null")]
[System.Windows.Markup.ValueSerializer(typeof(DependencyPropertyValueSerializer))]
public sealed partial class DependencyProperty
{
    /// <summary>Represents an unavailable dependency-property value.</summary>
#nullable disable annotations
    public static readonly object UnsetValue
#nullable restore annotations
        = new UnsetValueSentinel();

    /// <summary>Retains successful registrations for immutable metadata-default snapshots.</summary>
    private static readonly List<DependencyProperty> RegisteredProperties = [];

    /// <summary>Serializes the registration inventory and exact owner-name index.</summary>
    private static readonly Lock RegistrationGate = new();

    /// <summary>Caches the applicable metadata defaults of the runtime owner types that were frozen.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Type, ApplicableDefaults> ApplicableDefaultsByType = new();

    /// <summary>Caches the immutable registration inventory until another successful registration.</summary>
    private static DependencyProperty[]? _registeredSnapshot;

    /// <summary>Counts changes of the registrations, owners and metadata that decide which defaults apply to a type.</summary>
    private static int _applicableDefaultsVersion;

    /// <summary>Reserves never-reused property identities.</summary>
    private static int _nextGlobalIndex;

    /// <summary>Stores metadata for additional owners and derived types.</summary>
    private readonly Dictionary<Type, PropertyMetadata> _metadata = [];

    /// <summary>Retains resolved metadata for frequently queried runtime owner types.</summary>
    private readonly ConcurrentDictionary<Type, PropertyMetadata> _resolvedMetadata = new();

    /// <summary>Serializes static metadata registration and lookup across owner types.</summary>
    private readonly Lock _metadataGate = new();

    /// <summary>Stores the authorization key for a read-only property.</summary>
    private DependencyPropertyKey? _readOnlyKey;

    /// <summary>Initializes a new instance of the <see cref="DependencyProperty"/> class.</summary>
    /// <param name = "name">The name value.</param>
    /// <param name = "propertyType">The propertyType value.</param>
    /// <param name = "ownerType">The ownerType value.</param>
    /// <param name = "metadata">The metadata value.</param>
    /// <param name="validateValueCallback">The requested-value validator.</param>
    private DependencyProperty(string name, Type propertyType, Type ownerType, PropertyMetadata metadata, ValidateValueCallback? validateValueCallback)
    {
        Name = name;
        PropertyType = propertyType;
        OwnerType = ownerType;
        DefaultMetadata = metadata;
        ValidateValueCallback = validateValueCallback;
        GlobalIndex = ReserveGlobalIndex();
    }

    /// <summary>Gets the name.</summary>
#nullable disable annotations
    public string Name { get; }
#nullable restore annotations

    /// <summary>Gets the unique numeric identity assigned to this dependency property.</summary>
    public int GlobalIndex { get; }

    /// <summary>Gets the property type.</summary>
#nullable disable annotations
    public Type PropertyType { get; }
#nullable restore annotations

    /// <summary>Gets the owner type.</summary>
#nullable disable annotations
    public Type OwnerType { get; }
#nullable restore annotations

    /// <summary>Gets the default metadata.</summary>
#nullable disable annotations
    public PropertyMetadata DefaultMetadata { get; }
#nullable restore annotations

    /// <summary>Gets whether assignments require the property's authorization key.</summary>
    public bool ReadOnly => _readOnlyKey is not null;

    /// <summary>Gets the validation callback applied to requested values.</summary>
#nullable disable annotations
    public ValidateValueCallback ValidateValueCallback { get; }
#nullable restore annotations

    /// <summary>Gets the storage.</summary>
    internal ReactiveProperty<object?> Storage { get; private set; } = null!;

    /// <summary>Gets or sets the optional design-time coercion applied after ordinary metadata coercion.</summary>
    internal CoerceValueCallback? DesignerCoerceValueCallback { get; set; }

    /// <summary>Performs the register operation.</summary>
    /// <param name = "name">The name value.</param>
    /// <param name = "propertyType">The propertyType value.</param>
    /// <param name = "ownerType">The ownerType value.</param>
    /// <returns>The operation result.</returns>
#nullable disable annotations
    public static DependencyProperty Register(string name, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type propertyType, Type ownerType)
#nullable restore annotations
        => Register(name, propertyType, ownerType, null);

    /// <summary>Registers a property identity and its metadata.</summary>
    /// <param name="name">The name value.</param>
    /// <param name="propertyType">The propertyType value.</param>
    /// <param name="ownerType">The ownerType value.</param>
    /// <param name="typeMetadata">The typeMetadata value.</param>
    /// <returns>The operation result.</returns>
#nullable disable annotations
    public static DependencyProperty Register(
        string name,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type propertyType,
        Type ownerType,
        PropertyMetadata typeMetadata)
#nullable restore annotations
        => Register(name, propertyType, ownerType, typeMetadata, null);

    /// <summary>Registers a property with metadata and requested-value validation.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="propertyType">The value type.</param>
    /// <param name="ownerType">The owner type.</param>
    /// <param name="typeMetadata">The property metadata.</param>
    /// <param name="validateValueCallback">The value validator.</param>
    /// <returns>The registered identity.</returns>
#nullable disable annotations
    public static DependencyProperty Register(
        string name,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type propertyType,
        Type ownerType,
        PropertyMetadata typeMetadata,
        ValidateValueCallback validateValueCallback)
#nullable restore annotations
        => RegisterCore(name, propertyType, ownerType, typeMetadata, validateValueCallback, false, false);

    /// <summary>Performs the register attached operation.</summary>
    /// <param name = "name">The name value.</param>
    /// <param name = "propertyType">The propertyType value.</param>
    /// <param name = "ownerType">The ownerType value.</param>
    /// <returns>The operation result.</returns>
#nullable disable annotations
    public static DependencyProperty RegisterAttached(string name, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type propertyType, Type ownerType)
#nullable restore annotations
        => RegisterAttached(name, propertyType, ownerType, null);

    /// <summary>Registers a property identity and its metadata.</summary>
    /// <param name="name">The name value.</param>
    /// <param name="propertyType">The propertyType value.</param>
    /// <param name="ownerType">The ownerType value.</param>
    /// <param name="defaultMetadata">The defaultMetadata value.</param>
    /// <returns>The operation result.</returns>
#nullable disable annotations
    public static DependencyProperty RegisterAttached(
        string name,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type propertyType,
        Type ownerType,
        PropertyMetadata defaultMetadata)
#nullable restore annotations
        => RegisterAttached(name, propertyType, ownerType, defaultMetadata, null);

    /// <summary>Registers an attached property with requested-value validation.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="propertyType">The value type.</param>
    /// <param name="ownerType">The owner type.</param>
    /// <param name="defaultMetadata">The default metadata.</param>
    /// <param name="validateValueCallback">The requested-value validator.</param>
    /// <returns>The registered property.</returns>
#nullable disable annotations
    public static DependencyProperty RegisterAttached(
        string name,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type propertyType,
        Type ownerType,
        PropertyMetadata defaultMetadata,
        ValidateValueCallback validateValueCallback)
#nullable restore annotations
        => RegisterCore(name, propertyType, ownerType, defaultMetadata, validateValueCallback, false, true);

    /// <summary>Registers a read-only property and returns its authorization key.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="propertyType">The value type.</param>
    /// <param name="ownerType">The owner type.</param>
    /// <param name="typeMetadata">The default metadata.</param>
    /// <returns>The authorization key.</returns>
#nullable disable annotations
    public static DependencyPropertyKey RegisterReadOnly(
        string name,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type propertyType,
        Type ownerType,
        PropertyMetadata typeMetadata)
#nullable restore annotations
        => RegisterReadOnly(name, propertyType, ownerType, typeMetadata, null);

    /// <summary>Registers a validated read-only property.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="propertyType">The value type.</param>
    /// <param name="ownerType">The owner type.</param>
    /// <param name="typeMetadata">The default metadata.</param>
    /// <param name="validateValueCallback">The requested-value validator.</param>
    /// <returns>The authorization key.</returns>
#nullable disable annotations
    public static DependencyPropertyKey RegisterReadOnly(
        string name,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type propertyType,
        Type ownerType,
        PropertyMetadata typeMetadata,
        ValidateValueCallback validateValueCallback)
#nullable restore annotations
        => RegisterCore(name, propertyType, ownerType, typeMetadata, validateValueCallback, true, false)._readOnlyKey!;

    /// <summary>Registers a read-only attached property.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="propertyType">The value type.</param>
    /// <param name="ownerType">The owner type.</param>
    /// <param name="defaultMetadata">The default metadata.</param>
    /// <returns>The authorization key.</returns>
#nullable disable annotations
    public static DependencyPropertyKey RegisterAttachedReadOnly(
        string name,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type propertyType,
        Type ownerType,
        PropertyMetadata defaultMetadata)
#nullable restore annotations
        => RegisterAttachedReadOnly(name, propertyType, ownerType, defaultMetadata, null);

    /// <summary>Registers a validated read-only attached property.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="propertyType">The value type.</param>
    /// <param name="ownerType">The owner type.</param>
    /// <param name="defaultMetadata">The default metadata.</param>
    /// <param name="validateValueCallback">The requested-value validator.</param>
    /// <returns>The authorization key.</returns>
#nullable disable annotations
    public static DependencyPropertyKey RegisterAttachedReadOnly(
        string name,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type propertyType,
        Type ownerType,
        PropertyMetadata defaultMetadata,
        ValidateValueCallback validateValueCallback)
#nullable restore annotations
        => RegisterCore(name, propertyType, ownerType, defaultMetadata, validateValueCallback, true, true)._readOnlyKey!;

    /// <summary>Checks whether a value is compatible with the registered property type.</summary>
    /// <param name="value">The proposed value.</param>
    /// <returns>Whether the value has a compatible type, independently of value validation.</returns>
#nullable disable annotations
    public bool IsValidType(object value)
#nullable restore annotations
        => value is null ? !PropertyType.IsValueType || Nullable.GetUnderlyingType(PropertyType) is not null : PropertyType.IsInstanceOfType(value);

    /// <summary>Checks type compatibility and the registered value validator.</summary>
    /// <param name="value">The proposed value.</param>
    /// <returns>Whether the value is valid.</returns>
#nullable disable annotations
    public bool IsValidValue(object value)
#nullable restore annotations
        => IsValidType(value) && (ValidateValueCallback?.Invoke(value) ?? true);

    /// <summary>Returns a stable hash for this property identity.</summary>
    /// <returns>The property's unique numeric identity.</returns>
    public override int GetHashCode() => GlobalIndex;

    /// <summary>Returns the registered property name.</summary>
    /// <returns>The property's name.</returns>
#nullable disable annotations
    public override string ToString()
#nullable restore annotations
        => Name;

    /// <summary>Gets metadata for an owner or derived type.</summary>
    /// <param name="forType">The runtime owner type.</param>
    /// <returns>The closest registered metadata.</returns>
#nullable disable annotations
    public PropertyMetadata GetMetadata(Type forType)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(forType);
        if (!typeof(DependencyObject).IsAssignableFrom(forType))
        {
            throw new ArgumentException($"'{forType.Name}' type does not have a matching DependencyObjectType.");
        }

        return _resolvedMetadata.TryGetValue(forType, out var metadata) ? metadata : ResolveMetadata(forType);
    }

    /// <summary>Gets metadata for the dependency object's runtime type.</summary>
    /// <param name="dependencyObject">The instance whose metadata is requested.</param>
    /// <returns>The closest registered metadata.</returns>
#nullable disable annotations
    public PropertyMetadata GetMetadata(DependencyObject dependencyObject)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dependencyObject);
        return GetMetadata(dependencyObject.GetType());
    }

    /// <summary>Gets metadata for the represented dependency-object type.</summary>
    /// <param name="dependencyObjectType">The descriptor whose metadata is requested.</param>
    /// <returns>The closest registered metadata.</returns>
#nullable disable annotations
    public PropertyMetadata GetMetadata(DependencyObjectType dependencyObjectType)
#nullable restore annotations
        => dependencyObjectType is null ? DefaultMetadata : GetMetadata(dependencyObjectType.SystemType);

    /// <summary>Registers metadata for a derived owner type.</summary>
    /// <param name="forType">The owner type.</param>
    /// <param name="typeMetadata">The property metadata.</param>
#nullable disable annotations
    public void OverrideMetadata(Type forType, PropertyMetadata typeMetadata)
#nullable restore annotations
    {
        var baseMetadata = SetupOverrideMetadata(forType, typeMetadata);
        if (ReadOnly)
        {
            throw new InvalidOperationException($"'{Name}' property was registered as read-only and its metadata cannot be overridden without an authorization key.");
        }

        OverrideMetadataCore(forType, typeMetadata, baseMetadata);
    }

    /// <summary>Registers metadata using a read-only property's authorization key.</summary>
    /// <param name="forType">The derived owner type.</param>
    /// <param name="typeMetadata">The owner's metadata.</param>
    /// <param name="key">The property's authorization key.</param>
#nullable disable annotations
    public void OverrideMetadata(Type forType, PropertyMetadata typeMetadata, DependencyPropertyKey key)
#nullable restore annotations
    {
        var baseMetadata = SetupOverrideMetadata(forType, typeMetadata);
        ArgumentNullException.ThrowIfNull(key);
        if (!ReadOnly)
        {
            throw new InvalidOperationException("This method overrides metadata only on read-only properties. This property is not read-only.");
        }

        if (key.DependencyProperty != this)
        {
            throw new ArgumentException($"Property key is not authorized to override metadata of property '{Name}'.");
        }

        if (!ReferenceEquals(_readOnlyKey, key))
        {
            throw new ArgumentException($"Property key is not authorized to modify property '{Name}'.");
        }

        OverrideMetadataCore(forType, typeMetadata, baseMetadata);
    }

    /// <summary>Adds an owner with the existing metadata.</summary>
    /// <param name="ownerType">The additional owner type.</param>
    /// <returns>This property identity.</returns>
#nullable disable annotations
    public DependencyProperty AddOwner(Type ownerType)
#nullable restore annotations
        => AddOwner(ownerType, null);

    /// <summary>Adds an owner with optional metadata.</summary>
    /// <param name="ownerType">The additional owner type.</param>
    /// <param name="typeMetadata">The owner's optional metadata.</param>
    /// <returns>This property identity.</returns>
#nullable disable annotations
    public DependencyProperty AddOwner(Type ownerType, PropertyMetadata typeMetadata)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(ownerType);
        CheckNameAvailable(Name, ownerType);
        if (typeMetadata is not null)
        {
            OverrideMetadata(ownerType, typeMetadata);
        }

        lock (RegistrationGate)
        {
            PropertiesByName[(ownerType, Name)] = this;
            _ = Interlocked.Increment(ref _applicableDefaultsVersion);
        }

        System.ComponentModel.DependencyPropertyDescriptor.ClearCache();

        return this;
    }

    /// <summary>Snapshots defaults applicable to a runtime owner, including added owners.</summary>
    /// <param name="ownerType">The runtime owner.</param>
    /// <returns>The current applicable metadata defaults.</returns>
    internal static Dictionary<DependencyProperty, object?> CaptureApplicableDefaults(Type ownerType)
    {
        var applicable = GetApplicableDefaults(ownerType);
        var properties = applicable.Properties;
        var defaults = applicable.Defaults;
        var values = new Dictionary<DependencyProperty, object?>(properties.Length);
        for (var index = 0; index < properties.Length; index++)
        {
            values.Add(properties[index], defaults[index]);
        }

        return values;
    }

    /// <summary>Reads the complete immutable registration inventory without executing metadata callbacks.</summary>
    /// <returns>The shared snapshot; framework consumers must not mutate it.</returns>
    internal static DependencyProperty[] CaptureRegisteredProperties()
    {
        lock (RegistrationGate)
        {
            return _registeredSnapshot ??= RegisteredProperties.ToArray();
        }
    }

    /// <summary>Rejects assignments that do not carry the read-only property's key.</summary>
    internal void EnsureWritable()
    {
        if (!ReadOnly)
        {
            return;
        }

        throw new InvalidOperationException("The dependency property is read-only.");
    }

    /// <summary>Checks that a key was issued for this property.</summary>
    /// <param name="key">The proposed authorization key.</param>
    internal void ValidateKey(DependencyPropertyKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (ReferenceEquals(_readOnlyKey, key))
        {
            return;
        }

        throw new ArgumentException("The key does not authorize this dependency property.", nameof(key));
    }

    /// <summary>Checks an explicitly supplied metadata default before application or merge.</summary>
    /// <param name="metadata">The proposed metadata.</param>
    internal void ValidateMetadataDefault(PropertyMetadata metadata)
    {
        if (metadata.FactoryDefaultPrototype is not null)
        {
            return;
        }

        var defaultValue = metadata.DefaultValue;
        if (ReferenceEquals(defaultValue, UnsetValue) || !IsValidType(defaultValue))
        {
            throw new ArgumentException($"Default value type does not match type of property '{Name}'.");
        }

        if (defaultValue is Expression)
        {
            throw new ArgumentException("An Expression object is not a valid default value for a DependencyProperty.");
        }

        ValidateShareableDefault(defaultValue, Name);
        if (ValidateValueCallback?.Invoke(defaultValue) != false)
        {
            return;
        }

        throw new ArgumentException($"Default value for '{Name}' property is not valid because ValidateValueCallback failed.");
    }

    /// <summary>Prepares registration authority before application and publishes only validated metadata.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="propertyType">The value type.</param>
    /// <param name="ownerType">The owner type.</param>
    /// <param name="typeMetadata">The optional metadata.</param>
    /// <param name="validateValueCallback">The requested-value validator.</param>
    /// <param name="readOnly">Whether application must observe read-only authority.</param>
    /// <param name="attached">Whether supplied metadata provides defaults for every owner.</param>
    /// <returns>The fully applied property and its original optional authorization key.</returns>
    private static DependencyProperty RegisterCore(
        string name,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type propertyType,
        Type ownerType,
        PropertyMetadata? typeMetadata,
        ValidateValueCallback? validateValueCallback,
        bool readOnly,
        bool attached)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (name.Length == 0)
        {
            throw new ArgumentException("Parameter cannot be a zero-length string.", nameof(name));
        }

        ArgumentNullException.ThrowIfNull(ownerType);
        ArgumentNullException.ThrowIfNull(propertyType);
        CheckNameAvailable(name, ownerType);
        RejectSealedRegistrationMetadata(typeMetadata, attached);

        var metadata = PrepareRegistrationMetadata(name, propertyType, ownerType, typeMetadata, validateValueCallback, attached, out var generated);
        var defaultValidated = generated && !readOnly;
        var property = new DependencyProperty(name, propertyType, ownerType, metadata, validateValueCallback);
        if (readOnly)
        {
            property._readOnlyKey = new(property);
        }

        if (!defaultValidated)
        {
            property.ValidateMetadataDefault(metadata);
        }

        metadata.Apply(property, null);
        if (!attached && (typeMetadata is not null || readOnly))
        {
            property.OverrideOwnerMetadata(ownerType, typeMetadata ?? AutoGenerateMetadata(name, propertyType, ownerType, validateValueCallback));
        }

        property.Storage = CreateStorage(name, propertyType, metadata.DefaultValue);
        lock (RegistrationGate)
        {
            PropertiesByName[(ownerType, name)] = property;
            RegisteredProperties.Add(property);
            _registeredSnapshot = null;
            _ = Interlocked.Increment(ref _applicableDefaultsVersion);
        }

        return property;
    }

    /// <summary>Rejects metadata already associated with another registration or override.</summary>
    /// <param name="typeMetadata">The supplied metadata.</param>
    /// <param name="attached">Whether supplied metadata provides defaults for every owner.</param>
    private static void RejectSealedRegistrationMetadata(PropertyMetadata? typeMetadata, bool attached)
    {
        if (attached || typeMetadata is not { IsMetadataSealed: true })
        {
            return;
        }

        throw new ArgumentException("Metadata is already associated with a type and property. A new one must be created.");
    }

    /// <summary>Creates the value storage with the comparer that matches the property type.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="propertyType">The value type.</param>
    /// <param name="defaultValue">The validated global default.</param>
    /// <returns>The storage for the property's values.</returns>
    private static ReactiveProperty<object?> CreateStorage(string name, Type propertyType, object? defaultValue) =>
        new(
            name,
            defaultValue,
            null,
            propertyType.IsValueType || propertyType == typeof(string)
                ? EqualityComparer<object?>.Default
                : ReferenceEqualityComparer.Instance,
            allowWhitespace: true);

    /// <summary>Prepares global registration defaults before property identity and authority are created.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="propertyType">The value type.</param>
    /// <param name="ownerType">The registering owner.</param>
    /// <param name="typeMetadata">The optional supplied metadata.</param>
    /// <param name="validateValueCallback">The validator also consulted during automatic generation.</param>
    /// <param name="attached">Whether supplied metadata provides defaults for every owner.</param>
    /// <param name="generated">Whether the default was automatically generated and validated by the generator.</param>
    /// <returns>The global default metadata, ready for application.</returns>
    private static PropertyMetadata PrepareRegistrationMetadata(
        string name,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type propertyType,
        Type ownerType,
        PropertyMetadata? typeMetadata,
        ValidateValueCallback? validateValueCallback,
        bool attached,
        out bool generated)
    {
        if ((attached && typeMetadata is null) || (!attached && typeMetadata is not { IsDefaultValueModified: true }))
        {
            generated = true;
            return AutoGenerateMetadata(name, propertyType, ownerType, validateValueCallback);
        }

        generated = false;
        var metadata = attached ? typeMetadata! : new PropertyMetadata();
        if (!attached && typeMetadata is { IsDefaultValueModified: true })
        {
            metadata.SetDefaultFrom(typeMetadata);
        }

        if (!metadata.IsDefaultValueModified)
        {
            metadata.SetDefaultIfUnspecified(propertyType.IsValueType ? Activator.CreateInstance(propertyType) : null);
        }

        return metadata;
    }

    /// <summary>Creates a language-default metadata instance and invokes WPF's generation-time validator.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="propertyType">The value type.</param>
    /// <param name="ownerType">The registering owner.</param>
    /// <param name="validateValueCallback">The validator invoked before common registration or owner override.</param>
    /// <returns>The metadata carrying an explicitly generated default.</returns>
    private static PropertyMetadata AutoGenerateMetadata(
        string name,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Type propertyType,
        Type ownerType,
        ValidateValueCallback? validateValueCallback)
    {
        var defaultValue = propertyType.IsValueType ? Activator.CreateInstance(propertyType) : null;
        if (validateValueCallback?.Invoke(defaultValue) == false)
        {
            throw new ArgumentException(
                $"Cannot automatically generate a valid default value for property '{name}'. " +
                $"Specify a default value explicitly when owner type '{ownerType.Name}' is registering this DependencyProperty.");
        }

        return new(defaultValue);
    }

    /// <summary>Reserves an identity before metadata callbacks can observe the property.</summary>
    /// <returns>A never-reused numeric identity.</returns>
    private static int ReserveGlobalIndex()
    {
        while (true)
        {
            var candidate = Volatile.Read(ref _nextGlobalIndex);
            if (candidate == int.MaxValue)
            {
                throw new InvalidOperationException("The dependency-property identity space has been exhausted.");
            }

            if (Interlocked.CompareExchange(ref _nextGlobalIndex, candidate + 1, candidate) == candidate)
            {
                return candidate;
            }
        }
    }

    /// <summary>Publishes only thread-safe dispatcher-associated shared metadata defaults.</summary>
    /// <param name="value">The default value.</param>
    /// <param name="propertyName">The property name used in WPF's thread-affinity diagnostic.</param>
    private static void ValidateShareableDefault(object? value, string propertyName)
    {
        if (value is Freezable freezable && freezable.Dispatcher is not null)
        {
            if (!freezable.CanFreeze)
            {
                throw new ArgumentException($"Default value for the '{propertyName}' property cannot be bound to a specific thread.");
            }

            freezable.Freeze();
        }
        else if (value is DispatcherObject dispatcherObject && dispatcherObject.Dispatcher is not null)
        {
            if (dispatcherObject is not ISealable { CanSeal: true } sealable)
            {
                throw new ArgumentException($"Default value for the '{propertyName}' property cannot be bound to a specific thread.");
            }

            SealSharedDefault(dispatcherObject, sealable, propertyName);
        }
    }

    /// <summary>Checks the dispatcher state after the definition publishes immutable state.</summary>
    /// <param name="value">The shared dispatcher-associated value.</param>
    /// <param name="sealable">The same value's immutable-publication contract.</param>
    /// <param name="propertyName">The property name used in WPF's thread-affinity diagnostic.</param>
    private static void SealSharedDefault(DispatcherObject value, ISealable sealable, string propertyName)
    {
        sealable.Seal();
        if (value.Dispatcher is null)
        {
            return;
        }

        throw new ArgumentException($"Default value for the '{propertyName}' property cannot be bound to a specific thread.");
    }

    /// <summary>Reads the cached applicable defaults of a runtime owner, rebuilding them after a registry or metadata change.</summary>
    /// <param name="ownerType">The runtime owner.</param>
    /// <returns>The current applicable properties and their metadata defaults.</returns>
    private static ApplicableDefaults GetApplicableDefaults(Type ownerType)
    {
        var version = Volatile.Read(ref _applicableDefaultsVersion);
        if (ApplicableDefaultsByType.TryGetValue(ownerType, out var cached) && cached.Version == version)
        {
            return cached;
        }

        var computed = ComputeApplicableDefaults(ownerType, version);
        ApplicableDefaultsByType.AddOrUpdate(ownerType, computed);
        return computed;
    }

    /// <summary>Finds the properties whose metadata applies to a runtime owner and reads their defaults.</summary>
    /// <param name="ownerType">The runtime owner.</param>
    /// <param name="version">The registry and metadata version read before the scan.</param>
    /// <returns>The applicable properties and defaults, in the order frozen snapshots enumerate them.</returns>
    private static ApplicableDefaults ComputeApplicableDefaults(Type ownerType, int version)
    {
        DependencyProperty[] registrations;
        bool[] applies;
        lock (RegistrationGate)
        {
            registrations = _registeredSnapshot ??= RegisteredProperties.ToArray();
            applies = ArrayPool<bool>.Shared.Rent(registrations.Length);
            for (var index = registrations.Length - 1; index >= 0; index--)
            {
                var property = registrations[index];
                var registeredOwner = property.OwnerType.IsAssignableFrom(ownerType);
                for (var type = ownerType; !registeredOwner && type is not null; type = type.BaseType)
                {
                    registeredOwner = PropertiesByName.TryGetValue((type, property.Name), out var namedProperty)
                        && ReferenceEquals(namedProperty, property);
                }

                applies[index] = registeredOwner;
            }
        }

        // Metadata application can call back into the registry while holding a metadata lock.
        // Retain the registration snapshot, but release its lock before any metadata access.
        try
        {
            var count = 0;
            for (var index = registrations.Length - 1; index >= 0; index--)
            {
                applies[index] = registrations[index].AppliesTo(ownerType, applies[index]);
                if (applies[index])
                {
                    count++;
                }
            }

            var properties = new DependencyProperty[count];
            var defaults = new object?[count];
            var next = 0;
            for (var index = registrations.Length - 1; index >= 0; index--)
            {
                if (applies[index])
                {
                    var property = registrations[index];
                    properties[next] = property;
                    defaults[next] = property.GetMetadata(ownerType).DefaultValue;
                    next++;
                }
            }

            return new(version, properties, defaults);
        }
        finally
        {
            ArrayPool<bool>.Shared.Return(applies);
        }
    }

    /// <summary>Applies original-owner metadata using the registration's real read-only authority.</summary>
    /// <param name="ownerType">The registering owner.</param>
    /// <param name="metadata">The supplied or generated owner metadata.</param>
    private void OverrideOwnerMetadata(Type ownerType, PropertyMetadata metadata)
    {
        if (_readOnlyKey is { } key)
        {
            OverrideMetadata(ownerType, metadata, key);
        }
        else
        {
            OverrideMetadata(ownerType, metadata);
        }
    }

    /// <summary>Checks metadata applicability after releasing the registration snapshot lock.</summary>
    /// <param name="ownerType">The runtime owner.</param>
    /// <param name="registeredOwner">Whether the registration snapshot includes this owner.</param>
    /// <returns>Whether this identity has metadata applicable to the owner.</returns>
    private bool AppliesTo(Type ownerType, bool registeredOwner)
    {
        if (registeredOwner)
        {
            return true;
        }

        lock (_metadataGate)
        {
            foreach (var additionalOwner in _metadata.Keys)
            {
                if (additionalOwner.IsAssignableFrom(ownerType))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Resolves an uncached runtime owner under the registration lock.</summary>
    /// <param name="forType">The runtime owner type.</param>
    /// <returns>The closest registered metadata.</returns>
    private PropertyMetadata ResolveMetadata(Type forType)
    {
        const int MaximumCachedTypes = 256;
        lock (_metadataGate)
        {
            var resolved = DefaultMetadata;
            for (var type = forType; type is not null; type = type.BaseType)
            {
                if (_metadata.TryGetValue(type, out var metadata))
                {
                    resolved = metadata;
                    break;
                }
            }

            if (!forType.IsCollectible && _resolvedMetadata.Count < MaximumCachedTypes)
            {
                _resolvedMetadata[forType] = resolved;
            }

            return resolved;
        }
    }

    /// <summary>Validates supplied defaults and resolves the inherited metadata before authorization.</summary>
    /// <param name="forType">The owner type.</param>
    /// <param name="typeMetadata">The proposed metadata.</param>
    /// <returns>The metadata inherited by the proposed target.</returns>
    private PropertyMetadata SetupOverrideMetadata(Type forType, PropertyMetadata typeMetadata)
    {
        ArgumentNullException.ThrowIfNull(forType);
        ArgumentNullException.ThrowIfNull(typeMetadata);
        if (typeMetadata.IsMetadataSealed)
        {
            throw new ArgumentException("Metadata is already associated with a type and property. A new one must be created.");
        }

        if (!typeof(DependencyObject).IsAssignableFrom(forType))
        {
            throw new ArgumentException($"'{forType.Name}' type must derive from DependencyObject.");
        }

        if (typeMetadata.IsDefaultValueModified)
        {
            ValidateMetadataDefault(typeMetadata);
        }

        RPF.RuntimeTypeRegistry.InitializeBaseTypes(forType);
        var descriptor = DependencyObjectType.FromSystemType(forType);
        var baseMetadata = GetMetadata(descriptor.BaseType);
        if (!baseMetadata.GetType().IsAssignableFrom(typeMetadata.GetType()))
        {
            throw new ArgumentException("Metadata override and base metadata must be of the same type or derived type.");
        }

        return baseMetadata;
    }

    /// <summary>Registers validated owner metadata.</summary>
    /// <param name="forType">The owner type.</param>
    /// <param name="typeMetadata">The property metadata.</param>
    /// <param name="baseMetadata">The inherited metadata resolved before authorization.</param>
    private void OverrideMetadataCore(Type forType, PropertyMetadata typeMetadata, PropertyMetadata baseMetadata)
    {
        ArgumentNullException.ThrowIfNull(forType);
        ArgumentNullException.ThrowIfNull(typeMetadata);
        lock (_metadataGate)
        {
            if (_metadata.ContainsKey(forType))
            {
                throw new ArgumentException($"PropertyMetadata is already registered for type '{forType.Name}'.");
            }

            _metadata.Add(forType, typeMetadata);
            _resolvedMetadata.Clear();
        }

        System.ComponentModel.DependencyPropertyDescriptor.ClearCache();
        typeMetadata.MergeWith(baseMetadata, this);
        typeMetadata.Apply(this, forType);
        _ = Interlocked.Increment(ref _applicableDefaultsVersion);
    }

    /// <summary>Retains missing-value identity with the native diagnostic name.</summary>
    private sealed class UnsetValueSentinel
    {
        /// <inheritdoc/>
        public override string ToString() => "{DependencyProperty.UnsetValue}";
    }

    /// <summary>Holds the properties whose metadata applies to one runtime owner type and their defaults.</summary>
    /// <param name="Version">The registry and metadata version the scan started at.</param>
    /// <param name="Properties">The applicable properties.</param>
    /// <param name="Defaults">The metadata default of each property for the owner type.</param>
    private sealed record ApplicableDefaults(int Version, DependencyProperty[] Properties, object?[] Defaults);
}
