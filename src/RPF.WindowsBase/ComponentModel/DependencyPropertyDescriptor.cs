// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows;

#nullable disable annotations

namespace System.ComponentModel;

/// <summary>Combines dependency-property metadata with a component property descriptor.</summary>
public sealed class DependencyPropertyDescriptor : PropertyDescriptor
{
    /// <summary>Retains direct and component descriptor identities until metadata refresh.</summary>
    private static readonly Dictionary<object, DependencyPropertyDescriptor> Cache = CreateCache();

    /// <summary>Retains the separate native cache for lookups that ignore the CLR property type.</summary>
    private static readonly Dictionary<DependencyProperty, DependencyPropertyDescriptor> IgnorePropertyTypeCache = [];

    /// <summary>Caches the provider's Boolean reflection type until metadata refresh.</summary>
    private static Type _booleanReflectionType;

    /// <summary>Caches the provider's dependency-object reflection type until metadata refresh.</summary>
    private static Type _dependencyObjectReflectionType;

    /// <summary>Distinguishes a public direct wrapper awaiting its component descriptor.</summary>
    private readonly bool _lazyDirect;

    /// <summary>Distinguishes the framework's native storage adapter from an externally supplied descriptor.</summary>
    private readonly bool _nativeOperations;

    /// <summary>Provides change notification tracking.</summary>
    private readonly Dictionary<DependencyObject, ChangeTracker> _trackers = [];

    /// <summary>Stores the composed CLR descriptor for attributes and provider overrides.</summary>
    private PropertyDescriptor _property;

    /// <summary>Caches the merged CLR and dependency-property attributes.</summary>
    private AttributeCollection _attributes;

    /// <summary>The independently cached reset convention method, if present.</summary>
    private MethodInfo _resetMethod;

    /// <summary>The independently cached serialization convention method, if usable.</summary>
    private MethodInfo _shouldSerializeMethod;

    /// <summary>Whether reset method discovery completed.</summary>
    private bool _queriedResetMethod;

    /// <summary>Whether serialization method discovery completed.</summary>
    private bool _queriedShouldSerializeMethod;

    /// <summary>Initializes a new instance of the <see cref="DependencyPropertyDescriptor"/> class.</summary>
    /// <param name="property">The property value.</param>
    /// <param name="name">The name value.</param>
    /// <param name="componentType">The componentType value.</param>
    /// <param name="dependencyProperty">The dependencyProperty value.</param>
    /// <param name="isAttached">The isAttached value.</param>
    /// <param name="nativeOperations">Whether operations must use dependency storage beneath the CLR descriptor.</param>
    private DependencyPropertyDescriptor(PropertyDescriptor property, string name, Type componentType, DependencyProperty dependencyProperty, bool isAttached, bool nativeOperations = false)
        : base(name, null)
    {
        _property = property;
        _nativeOperations = nativeOperations;
        _lazyDirect = property is null && !isAttached && !nativeOperations;
        ComponentType = componentType;
        DependencyProperty = dependencyProperty;
        IsAttached = isAttached;
        Metadata = dependencyProperty.GetMetadata(componentType);
    }

    /// <summary>Gets the dependency-property identity.</summary>
    public DependencyProperty DependencyProperty { get; }

    /// <summary>Gets whether this descriptor attaches the property to its component.</summary>
    public bool IsAttached { get; }

    /// <summary>Gets metadata selected for the component type.</summary>
    public PropertyMetadata Metadata { get; }

    /// <inheritdoc/>
    public override Type ComponentType { get; }

    /// <inheritdoc/>
    public override Type PropertyType => DependencyProperty.PropertyType;

    /// <inheritdoc/>
    public override bool IsReadOnly => HasCustomDescriptor
        ? _property.IsReadOnly
        : DependencyProperty.ReadOnly || Attributes[typeof(ReadOnlyAttribute)] is ReadOnlyAttribute { IsReadOnly: true };

    /// <inheritdoc/>
    public override bool SupportsChangeEvents => !HasCustomDescriptor || _property.SupportsChangeEvents;

    /// <inheritdoc/>
    public override AttributeCollection Attributes => HasCustomDescriptor ? _property.Attributes : _attributes ??= CreateAttributes();

    /// <inheritdoc/>
    public override string Category => HasCustomDescriptor ? _property.Category : (Attributes[typeof(CategoryAttribute)] as CategoryAttribute)?.Category ?? CategoryAttribute.Default.Category;

    /// <inheritdoc/>
    public override string Description => HasCustomDescriptor ? _property.Description : (Attributes[typeof(DescriptionAttribute)] as DescriptionAttribute)?.Description ?? string.Empty;

    /// <inheritdoc/>
    public override bool DesignTimeOnly => HasCustomDescriptor ? _property.DesignTimeOnly : Attributes[typeof(DesignOnlyAttribute)] is DesignOnlyAttribute { IsDesignOnly: true };

    /// <inheritdoc/>
    public override string DisplayName => HasCustomDescriptor ? _property.DisplayName : ReadAttributeDisplayName();

    /// <inheritdoc/>
    public override bool IsBrowsable => HasCustomDescriptor ? _property.IsBrowsable : Attributes[typeof(BrowsableAttribute)] is not BrowsableAttribute { Browsable: false };

    /// <inheritdoc/>
    public override bool IsLocalizable => HasCustomDescriptor ? _property.IsLocalizable : Attributes[typeof(LocalizableAttribute)] is LocalizableAttribute { IsLocalizable: true };

    /// <inheritdoc/>
    public override TypeConverter Converter
    {
        [UnconditionalSuppressMessage("Trimming", "IL2046", Justification = "WPF's public override does not declare RequiresUnreferencedCode; preserve its metadata contract.")]
        get
        {
            var converter = ReadConverter(ResolveProperty());
            return converter.GetType().IsPublic ? converter : null;
        }
    }

    /// <summary>Gets or sets the shared designer coercion callback for this property.</summary>
    public CoerceValueCallback DesignerCoerceValueCallback
    {
        get => DependencyProperty.DesignerCoerceValueCallback;
        set => DependencyProperty.DesignerCoerceValueCallback = value;
    }

    /// <summary>Gets whether the composed descriptor supplies operations and component metadata.</summary>
    private bool HasCustomDescriptor => !_nativeOperations && ResolveProperty() is not null;

    /// <summary>Finds the dependency-property descriptor represented by a component descriptor.</summary>
    /// <param name="property">The component descriptor.</param>
    /// <returns>The dependency descriptor, or null for an ordinary CLR property.</returns>
    public static DependencyPropertyDescriptor FromProperty(PropertyDescriptor property)
    {
        ArgumentNullException.ThrowIfNull(property);
        lock (Cache)
        {
            if (Cache.TryGetValue(property, out var cached))
            {
                return cached;
            }
        }

        DependencyProperty dependencyProperty;
        bool isAttached;
        if (property is MS.Internal.ComponentModel.DependencyObjectPropertyDescriptor native)
        {
            dependencyProperty = native.DependencyProperty;
            isAttached = native.IsAttached;
        }
        else if (property.Attributes[typeof(MS.Internal.ComponentModel.DependencyPropertyAttribute)] is MS.Internal.ComponentModel.DependencyPropertyAttribute marker)
        {
            dependencyProperty = marker.DependencyProperty;
            isAttached = marker.IsAttached;
        }
        else
        {
            return null;
        }

        var result = new DependencyPropertyDescriptor(property, property.Name, property.ComponentType, dependencyProperty, isAttached);
        lock (Cache)
        {
            Cache[property] = result;
        }

        return result;
    }

    /// <summary>Finds a direct or attached descriptor for a dependency property.</summary>
    /// <param name="dependencyProperty">The registered property.</param>
    /// <param name="targetType">The component type.</param>
    /// <returns>The descriptor, or null when the property has no public accessor.</returns>
    public static DependencyPropertyDescriptor FromProperty(DependencyProperty dependencyProperty, Type targetType)
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        ArgumentNullException.ThrowIfNull(targetType);
        ValidateTarget(targetType);
        var kind = MS.Internal.ComponentModel.DependencyObjectProvider.GetKind(dependencyProperty, targetType);
        if (kind.IsDirect)
        {
            return GetDirect(dependencyProperty, targetType, false);
        }

        return kind.IsInternal ? null : GetAttached(dependencyProperty, targetType);
    }

    /// <summary>Finds a descriptor by its registered owner and name.</summary>
    /// <param name="name">The exact property name.</param>
    /// <param name="ownerType">The registered owner type.</param>
    /// <param name="targetType">The component type.</param>
    /// <returns>The descriptor, or null when the property is unavailable.</returns>
    public static DependencyPropertyDescriptor FromName(
        string name,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicMethods)] Type ownerType,
        Type targetType) => FromName(name, ownerType, targetType, false);

    /// <summary>Finds a descriptor, optionally accepting a CLR accessor with a different property type.</summary>
    /// <param name="name">The exact property name.</param>
    /// <param name="ownerType">The registered owner type.</param>
    /// <param name="targetType">The component type.</param>
    /// <param name="ignorePropertyType">Whether to ignore the CLR accessor's property type.</param>
    /// <returns>The descriptor, or null when the property is unavailable.</returns>
    public static DependencyPropertyDescriptor FromName(
        string name,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicMethods)] Type ownerType,
        Type targetType,
        bool ignorePropertyType)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(ownerType);
        ArgumentNullException.ThrowIfNull(targetType);
        var property = DependencyProperty.FromName(name, ownerType);
        if (property is null)
        {
            return null;
        }

        if (ignorePropertyType)
        {
            try
            {
                if (ownerType.GetProperty(property.Name) is not null)
                {
                    ValidateTarget(targetType);
                    return GetDirect(property, targetType, true);
                }

                if (ownerType.GetMethod($"Get{property.Name}") is null && ownerType.GetMethod($"Set{property.Name}") is null)
                {
                    return null;
                }

                ValidateTarget(targetType);
                return GetAttached(property, targetType);
            }
            catch (AmbiguousMatchException)
            {
                return FromProperty(property, targetType);
            }
        }

        return FromProperty(property, targetType);
    }

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is DependencyPropertyDescriptor descriptor && descriptor.DependencyProperty == DependencyProperty && descriptor.ComponentType == ComponentType;

    /// <inheritdoc/>
    public override int GetHashCode() => DependencyProperty.GetHashCode() ^ ComponentType.GetHashCode();

    /// <inheritdoc/>
    public override string ToString() => Name;

    /// <inheritdoc/>
    public override object GetValue(object component) => HasCustomDescriptor ? _property.GetValue(component) : GetObject(component).GetValue(DependencyProperty);

    /// <inheritdoc/>
    public override void SetValue(object component, object value)
    {
        if (HasCustomDescriptor)
        {
            _property.SetValue(component, value);
            return;
        }

        GetObject(component).SetValue(DependencyProperty, value);
    }

    /// <inheritdoc/>
    public override bool CanResetValue(object component) => HasCustomDescriptor ? _property.CanResetValue(component) : ShouldSerializeValue(component);

    /// <inheritdoc/>
    public override void ResetValue(object component)
    {
        if (HasCustomDescriptor)
        {
            _property.ResetValue(component);
            return;
        }

        if (!_queriedResetMethod)
        {
            _resetMethod = GetSpecialMethod("Reset");
            _queriedResetMethod = true;
        }

        var instance = GetObject(component);
        if (_resetMethod is null)
        {
            instance.ClearValue(DependencyProperty);
        }
        else
        {
            _ = _resetMethod.Invoke(IsAttached ? null : instance, IsAttached ? [instance] : null);
        }
    }

    /// <inheritdoc/>
    public override bool ShouldSerializeValue(object component)
    {
        if (HasCustomDescriptor)
        {
            return _property.ShouldSerializeValue(component);
        }

        var instance = GetObject(component);
        if (!instance.ShouldSerializeProperty(DependencyProperty))
        {
            return false;
        }

        if (!_queriedShouldSerializeMethod)
        {
            var method = GetSpecialMethod("ShouldSerialize");
            if (method is not null && method.ReturnType == GetBooleanReflectionType())
            {
                _shouldSerializeMethod = method;
            }

            _queriedShouldSerializeMethod = true;
        }

        return _shouldSerializeMethod is null || (bool)_shouldSerializeMethod.Invoke(IsAttached ? null : instance, IsAttached ? [instance] : null)!;
    }

    /// <inheritdoc/>
    public override void AddValueChanged(object component, EventHandler handler)
    {
        if (HasCustomDescriptor)
        {
            _property.AddValueChanged(component, handler);
            return;
        }

        var instance = GetObject(component);
        var tracker = _trackers.GetValueOrDefault(instance);
        if (tracker is null)
        {
            tracker = new(instance, DependencyProperty);
            _trackers.Add(instance, tracker);
        }

        tracker.Changed += handler;
    }

    /// <inheritdoc/>
    public override void RemoveValueChanged(object component, EventHandler handler)
    {
        if (HasCustomDescriptor)
        {
            _property.RemoveValueChanged(component, handler);
            return;
        }

        if (_trackers.Count == 0)
        {
            return;
        }

        var instance = GetObject(component);
        var tracker = _trackers.GetValueOrDefault(instance);
        if (tracker is null)
        {
            return;
        }

        tracker.Changed -= handler;
        if (tracker.HasHandlers)
        {
            return;
        }

        tracker.Dispose();
        _ = _trackers.Remove(instance);
    }

    /// <inheritdoc/>
    [UnconditionalSuppressMessage("Trimming", "IL2046", Justification = "WPF's public override does not declare RequiresUnreferencedCode; preserve its metadata contract.")]
    public override PropertyDescriptorCollection GetChildProperties(object instance, Attribute[] filter)
    {
        if (!RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            return GetRegisteredChildProperties(PropertyType, instance, filter);
        }

        return ResolveProperty() is { } property ? property.GetChildProperties(instance, filter) : base.GetChildProperties(instance, filter);
    }

    /// <inheritdoc/>
    [UnconditionalSuppressMessage("Trimming", "IL2046", Justification = "WPF's public override does not declare RequiresUnreferencedCode; preserve its metadata contract.")]
    public override object GetEditor(Type editorBaseType)
    {
        if (!RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            return null;
        }

        return ResolveProperty() is { } property ? property.GetEditor(editorBaseType) : base.GetEditor(editorBaseType);
    }

    /// <summary>Invalidates descriptors after a metadata or type-description change.</summary>
    internal static void ClearCache()
    {
        lock (Cache)
        {
            Cache.Clear();
        }

        MS.Internal.ComponentModel.DependencyObjectProvider.ClearCache();
    }

    /// <summary>Composes an uncached native storage adapter beneath the framework component descriptor.</summary>
    /// <param name="property">The original CLR descriptor.</param>
    /// <param name="dependencyProperty">The actual registration for the requested type.</param>
    /// <param name="objectType">The type whose metadata is selected.</param>
    /// <returns>The operational adapter, without reentering TypeDescriptor property enumeration.</returns>
    internal static DependencyPropertyDescriptor CreateOperationalDescriptor(PropertyDescriptor property, DependencyProperty dependencyProperty, Type objectType) =>
        new(property, property.Name, objectType, dependencyProperty, false, true);

    /// <summary>Creates native operations for an attached identity without recursing through component property enumeration.</summary>
    /// <param name="dependencyProperty">The actual registration.</param>
    /// <param name="objectType">The target metadata type.</param>
    /// <returns>The uncached native attached adapter.</returns>
    internal static DependencyPropertyDescriptor CreateAttachedOperationalDescriptor(DependencyProperty dependencyProperty, Type objectType) =>
        new(null, $"{dependencyProperty.OwnerType.Name}.{dependencyProperty.Name}", objectType, dependencyProperty, true, true);

    /// <summary>Reads the native direct-property classification without creating a component descriptor.</summary>
    /// <param name="property">The registration.</param>
    /// <param name="objectType">The target type.</param>
    /// <returns>Whether its matching public CLR wrapper is direct on this type.</returns>
    internal static bool IsDirectProperty(DependencyProperty property, Type objectType) =>
        DependencyProperty.FromName(property.Name, objectType) == property &&
        RPF.RuntimeTypeRegistry.GetPublicPropertyOfType(objectType, property.Name, property.PropertyType) is not null;

    /// <summary>Reads the attached getter selected by the component-model signature rules.</summary>
    /// <param name="property">The registration.</param>
    /// <returns>The public getter, or null.</returns>
    internal static MethodInfo FindAttachedGetter(DependencyProperty property) => GetAttachedAccessor(property, false);

    /// <summary>Checks whether a foreign direct registration remains publicly exposable as an attached view.</summary>
    /// <param name="property">The registration.</param>
    /// <returns>Whether its owner exposes a matching CLR property.</returns>
    internal static bool HasPublicOwnerProperty(DependencyProperty property) =>
        RPF.RuntimeTypeRegistry.GetPublicPropertyOfType(property.OwnerType, property.Name, property.PropertyType) is not null;

    /// <summary>Gets the underlying converter before the public wrapper applies WPF's visibility filter.</summary>
    /// <returns>The underlying component converter.</returns>
    [RequiresUnreferencedCode("The property converter may require types that cannot be statically discovered.")]
    internal TypeConverter GetUnderlyingConverter()
    {
        var property = ResolveProperty();
        return property is null ? base.Converter : property.Converter;
    }

    /// <summary>Creates the identity cache and subscribes to type-description refreshes.</summary>
    /// <returns>The shared descriptor identity cache.</returns>
    private static Dictionary<object, DependencyPropertyDescriptor> CreateCache()
    {
        TypeDescriptor.Refreshed += OnTypeDescriptorRefreshed;
        return [with(comparer: ReferenceEqualityComparer.Instance)];
    }

    /// <summary>Gets the Boolean reflection type using WPF's shared lazy cache.</summary>
    /// <returns>The current cached reflection type.</returns>
    private static Type GetBooleanReflectionType() => _booleanReflectionType ??= TypeDescriptor.GetReflectionType(typeof(bool));

    /// <summary>Gets the dependency-object reflection type using WPF's shared lazy cache.</summary>
    /// <returns>The current cached reflection type.</returns>
    private static Type GetDependencyObjectReflectionType() => _dependencyObjectReflectionType ??= TypeDescriptor.GetReflectionType(typeof(DependencyObject));

    /// <summary>Separates actual type metadata refreshes from ordinary DP metadata changes.</summary>
    /// <param name="args">The component metadata refresh.</param>
    private static void OnTypeDescriptorRefreshed(RefreshEventArgs args)
    {
        ClearCache();
        if (args.TypeChanged is not { } type || !typeof(DependencyObject).IsAssignableFrom(type))
        {
            return;
        }

        _booleanReflectionType = null;
        _dependencyObjectReflectionType = null;
        MS.Internal.ComponentModel.DependencyObjectProvider.ClearKinds();
    }

    /// <summary>Validates that the requested component supports dependency properties.</summary>
    /// <param name="targetType">The targetType value.</param>
    private static void ValidateTarget(Type targetType)
    {
        if (typeof(DependencyObject).IsAssignableFrom(targetType))
        {
            return;
        }

        throw new ArgumentException("The target type must derive from DependencyObject.");
    }

    /// <summary>Lists the child properties of a value from registered type descriptions, applying the attribute filter.</summary>
    /// <param name="propertyType">The property type, described when no value is supplied.</param>
    /// <param name="instance">The property value, or null to describe the property type.</param>
    /// <param name="filter">The attributes a child property must match, or null for all.</param>
    /// <returns>The matching child properties.</returns>
    private static PropertyDescriptorCollection GetRegisteredChildProperties(Type propertyType, object instance, Attribute[] filter)
    {
        var all = instance is null ? RPF.RuntimeTypeRegistry.GetPropertiesForType(propertyType) : RPF.RuntimeTypeRegistry.GetPropertiesForInstance(instance);
        if (filter is null || filter.Length == 0)
        {
            return all;
        }

        var matches = new List<PropertyDescriptor>(all.Count);
        foreach (PropertyDescriptor candidate in all)
        {
            if (MatchesFilter(candidate.Attributes, filter))
            {
                matches.Add(candidate);
            }
        }

        return new([.. matches], true);
    }

    /// <summary>Checks the attributes of a property against a filter, as TypeDescriptor does: a missing attribute matches when the wanted one is its default.</summary>
    /// <param name="attributes">The attributes of the candidate property.</param>
    /// <param name="filter">The wanted attributes.</param>
    /// <returns>Whether every wanted attribute matches.</returns>
    private static bool MatchesFilter(AttributeCollection attributes, Attribute[] filter)
    {
        foreach (var wanted in filter)
        {
            var found = FindAttribute(attributes, wanted.GetType());
            var matches = found is null ? wanted.IsDefaultAttribute() : wanted.Match(found);
            if (!matches)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds the attribute of a type, preferring an exact type over a derived one.</summary>
    /// <param name="attributes">The attributes to search.</param>
    /// <param name="type">The attribute type.</param>
    /// <returns>The attribute, or null.</returns>
    private static Attribute FindAttribute(AttributeCollection attributes, Type type)
    {
        Attribute derived = null;
        foreach (Attribute attribute in attributes)
        {
            if (attribute.GetType() == type)
            {
                return attribute;
            }

            if (derived is null && type.IsInstanceOfType(attribute))
            {
                derived = attribute;
            }
        }

        return derived;
    }

    /// <summary>Resolves component associations to the dependency object.</summary>
    /// <param name="component">The component value.</param>
    /// <returns>The requested descriptor information.</returns>
    private static DependencyObject GetObject(object component) => (DependencyObject)TypeDescriptor.GetAssociation(typeof(DependencyObject), component);

    /// <summary>Retrieves the direct descriptor through the native property-identity cache.</summary>
    /// <param name="property">The property value.</param>
    /// <param name="targetType">The targetType value.</param>
    /// <param name="ignorePropertyType">The ignorePropertyType value.</param>
    /// <returns>The requested descriptor information.</returns>
    private static DependencyPropertyDescriptor GetDirect(DependencyProperty property, Type targetType, bool ignorePropertyType)
    {
        lock (Cache)
        {
            var cached = ignorePropertyType ? IgnorePropertyTypeCache.GetValueOrDefault(property) : Cache.GetValueOrDefault(property);
            if (cached is not null)
            {
                return cached;
            }
        }

        // Publish the direct wrapper before asking application metadata providers for its property.
        var descriptor = new DependencyPropertyDescriptor(null, property.Name, targetType, property, false);
        lock (Cache)
        {
            return ignorePropertyType
                ? IgnorePropertyTypeCache.GetValueOrDefault(property) ?? (IgnorePropertyTypeCache[property] = descriptor)
                : Cache.GetValueOrDefault(property) ?? (Cache[property] = descriptor);
        }
    }

    /// <summary>Retrieves an attached descriptor for a specific target type.</summary>
    /// <param name="property">The property value.</param>
    /// <param name="targetType">The targetType value.</param>
    /// <returns>The requested descriptor information.</returns>
    private static DependencyPropertyDescriptor GetAttached(DependencyProperty property, Type targetType) =>
        FromProperty(MS.Internal.ComponentModel.DependencyObjectProvider.GetAttachedDescriptor(property, targetType));

    /// <summary>Finds a public static dependency-property accessor with its required signature.</summary>
    /// <param name="property">The property value.</param>
    /// <param name="setter">The setter value.</param>
    /// <returns>The requested descriptor information.</returns>
    private static MethodInfo GetAttachedAccessor(DependencyProperty property, bool setter)
    {
        const int SetterParameterCount = 2;
        var type = RPF.RuntimeTypeRegistry.GetProviderReflectionType(property.OwnerType);
        var targetType = GetDependencyObjectReflectionType();
        var valueType = setter ? RPF.RuntimeTypeRegistry.GetProviderReflectionType(property.PropertyType) : null;
        foreach (var method in RPF.RuntimeTypeRegistry.GetDeclaredPublicStaticMethods(type))
        {
            var parameters = method.GetParameters();
            if (method.Name == $"{(setter ? "Set" : "Get")}{property.Name}" && parameters.Length == (setter ? SetterParameterCount : 1) &&
                targetType.IsAssignableFrom(parameters[0].ParameterType) && (!setter || valueType!.IsAssignableFrom(parameters[1].ParameterType)))
            {
                return method;
            }
        }

        return null;
    }

    /// <summary>Finds an attached serialization or reset method.</summary>
    /// <param name="type">The reflection owner.</param>
    /// <param name="flags">The lookup flags.</param>
    /// <param name="name">The method name.</param>
    /// <param name="targetType">The projected dependency-object type.</param>
    /// <returns>The matching method, or null.</returns>
    private static MethodInfo FindAttachedSpecialMethod(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods)] Type type,
        BindingFlags flags,
        string name,
        Type targetType)
    {
        foreach (var method in type.GetMethods(flags))
        {
            if (method.Name == name && method.GetParameters() is [var parameter] && targetType.IsAssignableFrom(parameter.ParameterType))
            {
                return method;
            }
        }

        return null;
    }

    /// <summary>Uses the current provider and ordinary reflection for convention-method discovery.</summary>
    /// <param name="owner">The owner or component type.</param>
    /// <param name="flags">The method lookup flags.</param>
    /// <param name="name">The convention method name.</param>
    /// <param name="targetType">The projected dependency-object type for an attached property.</param>
    /// <param name="attached">Whether the property is attached.</param>
    /// <returns>The matching method, or null.</returns>
    [RequiresUnreferencedCode("Convention-method discovery requires the provider's projected methods to be preserved.")]
    private static MethodInfo GetSpecialMethodWithReflection(Type owner, BindingFlags flags, string name, Type targetType, bool attached) =>
        FindSpecialMethod(TypeDescriptor.GetReflectionType(owner), flags, name, targetType, attached);

    /// <summary>Finds a convention on the registered provider projection.</summary>
    /// <param name="owner">The owner or component type.</param>
    /// <param name="flags">The method lookup flags.</param>
    /// <param name="name">The convention method name.</param>
    /// <param name="targetType">The projected dependency-object type for an attached property.</param>
    /// <param name="attached">Whether the property is attached.</param>
    /// <returns>The matching method, or null.</returns>
    private static MethodInfo GetRegisteredSpecialMethod(Type owner, BindingFlags flags, string name, Type targetType, bool attached)
    {
        var type = RPF.RuntimeTypeRegistry.GetSpecialMethodReflectionType(owner);
        return type is null ? null : FindSpecialMethod(type, flags, name, targetType, attached);
    }

    /// <summary>Finds a convention method on the provider's projected type.</summary>
    /// <param name="type">The projected type.</param>
    /// <param name="flags">The method lookup flags.</param>
    /// <param name="name">The convention method name.</param>
    /// <param name="targetType">The projected dependency-object type for an attached property.</param>
    /// <param name="attached">Whether the property is attached.</param>
    /// <returns>The matching method, or null.</returns>
    private static MethodInfo FindSpecialMethod(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.NonPublicMethods)] Type type,
        BindingFlags flags,
        string name,
        Type targetType,
        bool attached) =>
        attached ? FindAttachedSpecialMethod(type, flags, name, targetType) : type.GetMethod(name, flags, null, Type.EmptyTypes, null);

    /// <summary>Resolves a direct wrapper's component descriptor only when a delegated member needs it.</summary>
    /// <returns>The existing or lazily resolved component descriptor.</returns>
    private PropertyDescriptor ResolveProperty() => !_lazyDirect || _property is not null
        ? _property
        : _property = RPF.RuntimeTypeRegistry.GetPropertiesForType(ComponentType)[Name] ??
            CreateMissingDirectProperty();

    /// <summary>Reads the converter of the composed descriptor, or of this descriptor's own property type, using the configured discovery path.</summary>
    /// <param name="property">The composed CLR descriptor, or null.</param>
    /// <returns>The current converter.</returns>
    private TypeConverter ReadConverter(PropertyDescriptor property)
    {
        if (!RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            return property is null ? ConverterFromRegisteredType : property.ConverterFromRegisteredType;
        }

        return property is null ? base.Converter : property.Converter;
    }

    /// <summary>Creates a hidden-property fallback using the configured discovery path.</summary>
    /// <returns>The resolved CLR property descriptor.</returns>
    private PropertyDescriptor CreateMissingDirectProperty() => RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled
        ? CreateMissingDirectPropertyWithReflection()
        : RPF.RuntimeTypeRegistry.CreateRegisteredDirectPropertyDescriptor(ComponentType, Name);

    /// <summary>Uses WPF's dynamic CLR descriptor fallback.</summary>
    /// <returns>The CLR property descriptor.</returns>
    [RequiresUnreferencedCode("Creating a CLR property descriptor requires the component type's preserved members.")]
    private PropertyDescriptor CreateMissingDirectPropertyWithReflection() =>
        TypeDescriptor.CreateProperty(ComponentType, Name, DependencyProperty.PropertyType);

    /// <summary>Finds a public reset or serialization convention method.</summary>
    /// <param name="prefix">The prefix value.</param>
    /// <returns>The requested descriptor information.</returns>
    private MethodInfo GetSpecialMethod(string prefix)
    {
        var targetType = IsAttached ? GetDependencyObjectReflectionType() : null;
        var owner = IsAttached ? DependencyProperty.OwnerType : _property?.ComponentType ?? ComponentType;
        var flags = BindingFlags.Public | BindingFlags.NonPublic | (IsAttached ? BindingFlags.Static : BindingFlags.Instance);
        var name = $"{prefix}{DependencyProperty.Name}";
        var method = RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled
            ? GetSpecialMethodWithReflection(owner, flags, name, targetType, IsAttached)
            : GetRegisteredSpecialMethod(owner, flags, name, targetType, IsAttached);

        if (method?.IsPublic == false)
        {
            throw new InvalidOperationException($"The special method '{method.Name}' must be public.");
        }

        return method;
    }

    /// <summary>Resolves framework display attributes without bypassing application descriptor overrides.</summary>
    /// <returns>The declared display name or property name.</returns>
    private string ReadAttributeDisplayName() =>
        Attributes[typeof(DisplayNameAttribute)] is DisplayNameAttribute display && !display.IsDefaultAttribute() ? display.DisplayName : Name;

    /// <summary>Merges CLR attributes with authoritative dependency-property defaults and mutability.</summary>
    /// <returns>The requested descriptor information.</returns>
    private AttributeCollection CreateAttributes()
    {
        List<Attribute> attributes = [];
        HashSet<object> identities = [];
        var readOnly = false;
        foreach (Attribute attribute in _property?.Attributes ?? new AttributeCollection(GetAttachedAttributes()))
        {
            if (attribute is ReadOnlyAttribute readOnlyAttribute)
            {
                readOnly = readOnlyAttribute.IsReadOnly;
            }
            else if (attribute is not DefaultValueAttribute && identities.Add(attribute.TypeId))
            {
                attributes.Add(attribute);
            }
        }

        if (!ReferenceEquals(Metadata.DefaultValue, DependencyProperty.UnsetValue))
        {
            attributes.Add(new DefaultValueAttribute(Metadata.DefaultValue));
        }

        if (RequiresReadOnlyAttribute(readOnly))
        {
            attributes.Add(ReadOnlyAttribute.Yes);
        }

        attributes.Add(new MS.Internal.ComponentModel.DependencyPropertyAttribute(DependencyProperty, IsAttached));

        return new(attributes.ToArray());
    }

    /// <summary>Applies authoritative dependency-property and attached-setter constraints after attribute precedence.</summary>
    /// <param name="declared">The last declared read-only attribute.</param>
    /// <returns>Whether the final descriptor is read-only.</returns>
    private bool RequiresReadOnlyAttribute(bool declared) =>
        declared || DependencyProperty.ReadOnly || (IsAttached && GetAttachedAccessor(DependencyProperty, true) is null);

    /// <summary>Reads attached getter attributes and the registered property type attributes.</summary>
    /// <returns>The requested descriptor information.</returns>
    private Attribute[] GetAttachedAttributes()
    {
        var method = GetAttachedAccessor(DependencyProperty, false);
        if (method is null)
        {
            return [];
        }

        List<Attribute> attributes = [];
        attributes.AddRange(method.GetCustomAttributes<Attribute>(true));
        attributes.AddRange(RPF.RuntimeTypeRegistry.GetProviderReflectionType(PropertyType).GetCustomAttributes<Attribute>(true));

        // Only the original getter/type attributes supply providers; imported providers are not recursive.
        var originalCount = attributes.Count;
        for (var index = 0; index < originalCount; index++)
        {
            if (attributes[index] is AttributeProviderAttribute provider)
            {
                attributes.AddRange(RPF.RuntimeTypeRegistry.GetAttributeProviderAttributes(provider.TypeName!, provider.PropertyName));
            }
        }

        return attributes.ToArray();
    }

    /// <summary>Provides change notification tracking.</summary>
    private sealed class ChangeTracker : IObserver<ReactivePropertyChange<object>>, IDisposable
    {
        /// <summary>Stores the component that sends the descriptor notifications.</summary>
        private readonly DependencyObject _instance;

        /// <summary>Retains the dependency-property observation until the last handler is removed.</summary>
        private readonly IDisposable _subscription;

        /// <summary>Initializes a new instance of the <see cref="ChangeTracker"/> class.</summary>
        /// <param name="instance">The instance value.</param>
        /// <param name="property">The property value.</param>
        internal ChangeTracker(DependencyObject instance, DependencyProperty property)
        {
            _instance = instance;
            _subscription = instance.ObserveChanges(property).Subscribe(this);
        }

        /// <summary>Provides dependency-property descriptor state and behavior.</summary>
        internal event EventHandler Changed;

        /// <summary>Gets whether change handlers remain subscribed.</summary>
        internal bool HasHandlers => Changed is not null;

        /// <inheritdoc/>
        public void OnNext(ReactivePropertyChange<object> value) => Changed?.Invoke(_instance, EventArgs.Empty);

        /// <inheritdoc/>
        public void OnError(Exception error) { }

        /// <inheritdoc/>
        public void OnCompleted() { }

        /// <inheritdoc/>
        public void Dispose() => _subscription.Dispose();
    }
}
