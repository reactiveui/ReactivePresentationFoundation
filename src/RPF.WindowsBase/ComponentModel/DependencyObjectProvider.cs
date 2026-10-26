// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;

#nullable disable annotations

namespace MS.Internal.ComponentModel;

/// <summary>Supplies marked dependency-property descriptors through the ordinary component-model provider chain.</summary>
internal sealed class DependencyObjectProvider : TypeDescriptionProvider
{
    /// <summary>Serializes only cache lookup/publication, never application provider callbacks.</summary>
    private static readonly Lock CacheGate = new();

    /// <summary>Retains stable property identities for each requested runtime type.</summary>
    private static readonly Dictionary<Type, Dictionary<PropertyDescriptor, DependencyObjectPropertyDescriptor>> Cache = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Initializes a new instance of the <see cref="DependencyObjectProvider"/> class.</summary>
    public DependencyObjectProvider()
        : base(TypeDescriptor.GetProvider(typeof(DependencyObject)))
    {
    }

    /// <inheritdoc/>
    public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object instance) =>
        new Description(base.GetTypeDescriptor(objectType, instance), objectType);

    /// <summary>Invalidates framework wrapper identities after component metadata refresh.</summary>
    internal static void ClearCache()
    {
        lock (CacheGate)
        {
            Cache.Clear();
        }
    }

    /// <summary>Composes parent properties with framework identities before applying attribute filters.</summary>
    /// <param name="parent">The preceding provider descriptor.</param>
    /// <param name="objectType">The requested runtime type.</param>
    private sealed class Description(ICustomTypeDescriptor parent, Type objectType) : CustomTypeDescriptor(parent)
    {
        /// <inheritdoc/>
        public override PropertyDescriptorCollection GetProperties() => GetProperties(null);

        /// <inheritdoc/>
        public override PropertyDescriptorCollection GetProperties(Attribute[] attributes)
        {
            List<PropertyDescriptor> properties = [];
            foreach (PropertyDescriptor property in base.GetProperties())
            {
                var descriptor = Wrap(property, objectType);
                if (attributes is null || descriptor.Attributes.Matches(attributes))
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
