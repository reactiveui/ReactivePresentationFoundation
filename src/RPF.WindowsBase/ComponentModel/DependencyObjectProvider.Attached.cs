// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows;

#nullable disable annotations

namespace MS.Internal.ComponentModel;

/// <summary>Supplies runtime attached properties independently of ordinary CLR property metadata.</summary>
internal sealed partial class DependencyObjectProvider
{
    /// <summary>Retains stable attached descriptor identities per registration and runtime target.</summary>
    private static readonly Dictionary<(DependencyProperty Property, Type Target), DependencyObjectPropertyDescriptor> AttachedCache = [with(comparer: PropertyKeyComparer.Instance)];

    /// <summary>Caches immutable attachment policies until component metadata refresh.</summary>
    private static readonly Dictionary<DependencyProperty, AttachmentPolicy> AttachmentPolicies = [];

    /// <summary>Reads the first property-state filter, using native default discovery otherwise.</summary>
    /// <param name="attributes">The requested component attributes.</param>
    /// <returns>The selected property categories.</returns>
    internal static PropertyFilterOptions ReadPropertyFilter(Attribute[] attributes)
    {
        if (attributes is not null)
        {
            foreach (var attribute in attributes)
            {
                if (attribute is PropertyFilterAttribute filter)
                {
                    return filter.Filter;
                }
            }
        }

        return PropertyFilterOptions.Valid | PropertyFilterOptions.SetValues;
    }

    /// <summary>Creates a stable native attached descriptor outside the cache gate.</summary>
    /// <param name="property">The exposed registration.</param>
    /// <param name="objectType">The actual target type.</param>
    /// <returns>The native attached component descriptor.</returns>
    internal static PropertyDescriptor GetAttachedDescriptor(DependencyProperty property, Type objectType)
    {
        lock (CacheGate)
        {
            if (AttachedCache.TryGetValue((property, objectType), out var cached))
            {
                return cached;
            }
        }

        var descriptor = new DependencyObjectPropertyDescriptor(property, objectType);
        lock (CacheGate)
        {
            return AttachedCache.GetValueOrDefault((property, objectType)) ?? (AttachedCache[(property, objectType)] = descriptor);
        }
    }

    /// <summary>Evaluates attachment predicates without holding framework cache locks during attribute callbacks.</summary>
    /// <param name="property">The registration.</param>
    /// <param name="instance">The actual target.</param>
    /// <returns>Whether its browsability policy admits this instance.</returns>
    internal static bool CanAttachProperty(DependencyProperty property, DependencyObject instance)
    {
        AttachmentPolicy policy;
        lock (CacheGate)
        {
            policy = AttachmentPolicies.GetValueOrDefault(property);
        }

        if (policy is null)
        {
            policy = new(property);
            lock (CacheGate)
            {
                policy = AttachmentPolicies.GetValueOrDefault(property) ?? (AttachmentPolicies[property] = policy);
            }
        }

        return policy.CanAttach(instance, property);
    }

    /// <summary>Combines browsability groups and an implicit getter parameter constraint where required.</summary>
    private sealed class AttachmentPolicy
    {
        /// <summary>The original and implicitly synthesized browsability predicates.</summary>
        private readonly AttachedPropertyBrowsableAttribute[] _attributes;

        /// <summary>Initializes a new instance of the <see cref="AttachmentPolicy"/> class.</summary>
        /// <param name="property">The registration whose public getter supplies policy.</param>
        internal AttachmentPolicy(DependencyProperty property)
        {
            var getter = DependencyPropertyDescriptor.FindAttachedGetter(property);
            List<AttachedPropertyBrowsableAttribute> attributes = [];
            var hasType = false;
            if (getter is not null)
            {
                foreach (var attribute in getter.GetCustomAttributes<AttachedPropertyBrowsableAttribute>(false))
                {
                    attributes.Add(attribute);
                    hasType |= attribute is AttachedPropertyBrowsableForTypeAttribute;
                }

                if (!hasType && attributes.Count != 0)
                {
                    var parameterType = TypeDescriptor.GetProvider(property.OwnerType).GetRuntimeType(getter.GetParameters()[0].ParameterType);
                    attributes.Add(new AttachedPropertyBrowsableForTypeAttribute(parameterType));
                }
            }

            _attributes = attributes.ToArray();
        }

        /// <summary>Intersects attribute groups while union-capable groups admit any matching predicate of that exact type.</summary>
        /// <param name="instance">The target.</param>
        /// <param name="property">The registration.</param>
        /// <returns>Whether at least one predicate exists and every group admits the target.</returns>
        internal bool CanAttach(DependencyObject instance, DependencyProperty property)
        {
            foreach (var attribute in _attributes)
            {
                if (attribute.IsBrowsable(instance, property))
                {
                    continue;
                }

                if (!attribute.UnionResults || !HasMatchingUnion(attribute.GetType(), instance, property))
                {
                    return false;
                }
            }

            return _attributes.Length != 0;
        }

        /// <summary>Finds an accepting member of one exact union group.</summary>
        /// <param name="type">The group identity.</param>
        /// <param name="instance">The target.</param>
        /// <param name="property">The registration.</param>
        /// <returns>Whether any same-type predicate accepts.</returns>
        private bool HasMatchingUnion(Type type, DependencyObject instance, DependencyProperty property)
        {
            foreach (var candidate in _attributes)
            {
                if (candidate.GetType() == type && candidate.IsBrowsable(instance, property))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
