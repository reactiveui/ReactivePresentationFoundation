// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows;

#nullable disable annotations

namespace MS.Internal.ComponentModel;

/// <summary>Supplies marked dependency-property descriptors through the ordinary component-model provider chain.</summary>
internal sealed partial class DependencyObjectProvider : TypeDescriptionProvider
{
    /// <summary>Matches the framework's member annotation on the object type passed to TypeDescriptionProvider.GetTypeDescriptor.</summary>
    private const DynamicallyAccessedMemberTypes DescriptorMemberTypes =
        DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.AllMethods |
        DynamicallyAccessedMemberTypes.AllFields | DynamicallyAccessedMemberTypes.AllProperties |
        DynamicallyAccessedMemberTypes.AllEvents | DynamicallyAccessedMemberTypes.AllConstructors |
        DynamicallyAccessedMemberTypes.AllNestedTypes;

    /// <summary>Matches the framework's preservation contract for registered types.</summary>
    private const DynamicallyAccessedMemberTypes RegisteredMemberTypes =
        DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields |
        DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicProperties |
        DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicEvents;

    /// <summary>Serializes only cache lookup/publication, never application provider callbacks.</summary>
    private static readonly Lock CacheGate = new();

    /// <summary>Retains stable property identities for each requested runtime type.</summary>
    private static readonly Dictionary<Type, Dictionary<PropertyDescriptor, DependencyObjectPropertyDescriptor>> Cache = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>The preceding provider, used to forward explicit type registration.</summary>
    private readonly TypeDescriptionProvider _parent;

    /// <summary>Initializes a new instance of the <see cref="DependencyObjectProvider"/> class.</summary>
    public DependencyObjectProvider()
        : this(TypeDescriptor.GetProvider(typeof(DependencyObject)))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DependencyObjectProvider"/> class.</summary>
    /// <param name="parent">The preceding provider.</param>
    private DependencyObjectProvider(TypeDescriptionProvider parent)
        : base(parent)
    {
        _parent = parent;
        if (!StrictRegistrationRequested)
        {
            return;
        }

        // TypeDescriptor installs an attributed provider and refreshes its type before forwarding registration.
        // Register through the captured parent first so that strict-mode refresh can see the base type.
        parent.RegisterType<DependencyObject>();
    }

    /// <summary>Gets whether the component-model registration requirement is enabled at startup.</summary>
    [FeatureSwitchDefinition("System.ComponentModel.TypeDescriptor.RequireRegisteredTypes")]
    private static bool StrictRegistrationRequested =>
        AppContext.TryGetSwitch("System.ComponentModel.TypeDescriptor.RequireRegisteredTypes", out var enabled) && enabled;

    /// <inheritdoc/>
    public override void RegisterType<[DynamicallyAccessedMembers(RegisteredMemberTypes)] T>() => _parent.RegisterType<T>();

    /// <inheritdoc/>
    public override ICustomTypeDescriptor GetTypeDescriptor([DynamicallyAccessedMembers(DescriptorMemberTypes)] Type objectType, object instance) =>
        new Description(base.GetTypeDescriptor(objectType, instance), objectType, instance);

    /// <inheritdoc/>
    public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object instance) =>
        new Description(base.GetTypeDescriptorFromRegisteredType(objectType, instance), objectType, instance);

    /// <inheritdoc/>
    [RequiresUnreferencedCode("The Type of instance cannot be statically discovered.")]
    public override ICustomTypeDescriptor GetExtendedTypeDescriptor(object instance)
    {
        var descriptor = base.GetExtendedTypeDescriptor(instance);
        return instance is null or Type ? descriptor : new APCustomTypeDescriptor(descriptor, instance);
    }

    /// <inheritdoc/>
    public override ICustomTypeDescriptor GetExtendedTypeDescriptorFromRegisteredType(object instance)
    {
        var descriptor = base.GetExtendedTypeDescriptorFromRegisteredType(instance);
        return instance is null or Type || !RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled
            ? descriptor
            : new RegisteredAttachedTypeDescriptor(descriptor, instance);
    }

    /// <summary>Invalidates framework wrapper identities after component metadata refresh.</summary>
    internal static void ClearCache()
    {
        lock (CacheGate)
        {
            Cache.Clear();
            AttachedCache.Clear();
            AttachmentPolicies.Clear();
        }
    }

    /// <summary>Composes parent properties with framework identities before applying attribute filters.</summary>
    /// <param name="parent">The preceding provider descriptor.</param>
    /// <param name="objectType">The requested runtime type.</param>
    /// <param name="instance">The instance for value-state filters, or null for type-only queries.</param>
    private sealed class Description(ICustomTypeDescriptor parent, Type objectType, object instance) : CustomTypeDescriptor(parent)
    {
        /// <inheritdoc/>
        public override PropertyDescriptorCollection GetPropertiesFromRegisteredType()
        {
            List<PropertyDescriptor> properties = [];
            foreach (PropertyDescriptor property in base.GetPropertiesFromRegisteredType())
            {
                properties.Add(Wrap(property, objectType));
            }

            return new(properties.ToArray(), true);
        }

        /// <inheritdoc/>
        [RequiresUnreferencedCode("PropertyDescriptor's PropertyType cannot be statically discovered.")]
        public override PropertyDescriptorCollection GetProperties() => GetProperties(null);

        /// <inheritdoc/>
        [RequiresUnreferencedCode(
            "PropertyDescriptor's PropertyType cannot be statically discovered. " +
            "The public parameterless constructor or the 'Default' static field may be trimmed from the Attribute's Type.")]
        public override PropertyDescriptorCollection GetProperties(Attribute[] attributes)
        {
            var filter = ReadPropertyFilter(attributes);
            if (filter is PropertyFilterOptions.None or PropertyFilterOptions.Invalid ||
                (filter == PropertyFilterOptions.SetValues && instance is null))
            {
                return PropertyDescriptorCollection.Empty;
            }

            var includeAll = (filter & PropertyFilterOptions.Valid) != 0 ||
                (filter & (PropertyFilterOptions.SetValues | PropertyFilterOptions.UnsetValues)) == (PropertyFilterOptions.SetValues | PropertyFilterOptions.UnsetValues);
            var filterValue = filter == PropertyFilterOptions.SetValues ? instance : null;
            List<PropertyDescriptor> properties = [];
            foreach (PropertyDescriptor property in base.GetProperties())
            {
                var descriptor = Wrap(property, objectType);
                if (includeAll || (descriptor.ShouldSerializeValue(filterValue!) ^
                    ((filter & (PropertyFilterOptions.SetValues | PropertyFilterOptions.UnsetValues)) == PropertyFilterOptions.UnsetValues)))
                {
                    properties.Add(descriptor);
                }
            }

            return new(properties.ToArray(), true);
        }

        /// <summary>Wraps an actual registration without inferring identity from an application descriptor later.</summary>
        /// <param name="property">The original CLR descriptor.</param>
        /// <param name="objectType">The requested type, including descendant registrations.</param>
        /// <returns>The stable framework adapter, or the unchanged ordinary property.</returns>
        private static PropertyDescriptor Wrap(PropertyDescriptor property, Type objectType)
        {
            var dependencyProperty = DependencyProperty.FromName(property.Name, objectType);
            if (dependencyProperty is null || dependencyProperty.PropertyType != property.PropertyType)
            {
                return property;
            }

            lock (CacheGate)
            {
                if (Cache.TryGetValue(objectType, out var properties) && properties.TryGetValue(property, out var cached))
                {
                    return cached;
                }
            }

            var descriptor = new DependencyObjectPropertyDescriptor(property, dependencyProperty, objectType);
            lock (CacheGate)
            {
                ref var properties = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(Cache, objectType, out _);
                properties ??= [with(comparer: ReferenceEqualityComparer.Instance)];
                return properties.GetValueOrDefault(property) ?? (properties[property] = descriptor);
            }
        }
    }
}
