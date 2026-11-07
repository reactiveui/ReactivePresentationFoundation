// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;

namespace MS.Internal.ComponentModel;

/// <summary>Retains native lazy classification independently of metadata-only descriptor refreshes.</summary>
internal sealed partial class DependencyObjectProvider
{
    /// <summary>Stores classifications by dependency identity and WPF's target-type equality.</summary>
    private static readonly Dictionary<(DependencyProperty Property, Type Target), PropertyKind> Kinds = [with(comparer: PropertyKeyComparer.Instance)];

    /// <summary>Finds a stable classification without executing reflection/provider callbacks under the gate.</summary>
    /// <param name="property">The registered identity.</param>
    /// <param name="target">The requested actual type.</param>
    /// <returns>The lazily evaluated native classification.</returns>
    internal static PropertyKind GetKind(DependencyProperty property, Type target)
    {
        lock (CacheGate)
        {
            ref var kind = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(Kinds, (property, target), out _);
            return kind ??= new(property, target);
        }
    }

    /// <summary>Invalidates classification only when component metadata actually announces a type refresh.</summary>
    internal static void ClearKinds()
    {
        lock (CacheGate)
        {
            Kinds.Clear();
        }
    }

    /// <summary>Composes the three native lazy classification decisions with their observation history.</summary>
    /// <param name="property">The registered identity.</param>
    /// <param name="target">The actual target CLR type.</param>
    internal sealed class PropertyKind(DependencyProperty property, Type target)
    {
        /// <summary>Retains independently observed native decisions.</summary>
        private KindState _state;

        /// <summary>Tracks values and observation states independently.</summary>
        [Flags]
        private enum KindState
        {
            /// <summary>No classification has been observed.</summary>
            None = 0,
            /// <summary>The property has a direct CLR wrapper.</summary>
            Direct = 1,
            /// <summary>Direct classification has been observed.</summary>
            DirectChecked = 2,
            /// <summary>The property participates in attached categories.</summary>
            Attached = 4,
            /// <summary>Attached classification has been observed.</summary>
            AttachedChecked = 8,
            /// <summary>The property has no public exposure.</summary>
            Internal = 16,
            /// <summary>Internal classification has been observed.</summary>
            InternalChecked = 32,
        }

        /// <summary>Gets whether the actual target owns a matching public CLR wrapper.</summary>
        internal bool IsDirect
        {
            get
            {
                if ((_state & KindState.DirectChecked) != 0)
                {
                    return (_state & KindState.Direct) != 0;
                }

                if ((_state & KindState.Attached) == 0 && DependencyPropertyDescriptor.IsDirectProperty(property, target))
                {
                    _state |= KindState.Direct | KindState.AttachedChecked;
                }

                _state |= KindState.DirectChecked;
                return (_state & KindState.Direct) != 0;
            }
        }

        /// <summary>Gets whether the property can participate in attached validity categories.</summary>
        internal bool IsAttached
        {
            get
            {
                if ((_state & KindState.AttachedChecked) != 0)
                {
                    return (_state & KindState.Attached) != 0;
                }

                if (!IsDirect && CanUseAttachedCategories() &&
                    DependencyPropertyDescriptor.FindAttachedGetter(property) is not null)
                {
                    _state |= KindState.Attached;
                }

                _state |= KindState.AttachedChecked;
                return (_state & KindState.Attached) != 0;
            }
        }

        /// <summary>Gets whether neither a getter nor an owner CLR wrapper exposes this identity.</summary>
        internal bool IsInternal
        {
            get
            {
                if ((_state & KindState.InternalChecked) != 0)
                {
                    return (_state & KindState.Internal) != 0;
                }

                if ((_state & (KindState.Direct | KindState.Attached)) == 0 && DependencyPropertyDescriptor.FindAttachedGetter(property) is null &&
                    !DependencyPropertyDescriptor.HasPublicOwnerProperty(property))
                {
                    _state |= KindState.Internal;
                }

                _state |= KindState.InternalChecked;
                return (_state & KindState.Internal) != 0;
            }
        }

        /// <summary>Excludes a distinct added owner without changing original-owner inheritance.</summary>
        /// <returns>Whether the registration can be attached to this target.</returns>
        private bool CanUseAttachedCategories() => property.OwnerType.IsAssignableFrom(target) || DependencyProperty.FromName(property.Name, target) != property;
    }
}
