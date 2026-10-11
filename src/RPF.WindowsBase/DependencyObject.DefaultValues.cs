// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows;

/// <summary>Maintains mutable defaults for ordinary dependency objects.</summary>
public partial class DependencyObject
{
    /// <summary>Stores lazily created defaults until assignment or promotion.</summary>
    private Dictionary<DependencyProperty, OrdinaryDefaultValueEntry>? _ordinaryFactoryDefaults;

    /// <summary>Reads a factory cache without creating a value or invoking application getters.</summary>
    /// <param name="property">The defaulted property.</param>
    /// <returns>The cached default, or null before its first demanded read.</returns>
    internal virtual Freezable? ReadCachedFactoryDefault(DependencyProperty property) =>
        _ordinaryFactoryDefaults?.GetValueOrDefault(property)?.Value;

    /// <summary>Installs an already created ordinary default with its weak promotion listener.</summary>
    /// <param name="property">The defaulted property.</param>
    /// <param name="value">The new per-owner default.</param>
    internal virtual void CacheFactoryDefault(DependencyProperty property, Freezable value)
    {
        var entry = new OrdinaryDefaultValueEntry(this, property, value);
        _ordinaryFactoryDefaults ??= [];
        _ordinaryFactoryDefaults.Add(property, entry);
        value.Changed += entry.OnChanged;
    }

    /// <summary>Captures raw factory-property history while no effective entry or known higher source exists.</summary>
    /// <param name="property">The ordinary local assignment's property.</param>
    /// <param name="phase">The exact assignment authority.</param>
    /// <param name="previous">The selected style value, cached default or unresolved historical reference.</param>
    /// <returns>Whether the certified raw source supplies the prior entry.</returns>
    private bool TryCaptureFactoryDefaultPrevious(DependencyProperty property, ValuePublicationPhase phase, out object? previous)
    {
        previous = null;
        var metadata = property.GetMetadata(GetType());
        if (metadata.FactoryDefaultPrototype is not { } prototype || metadata.IsInherited ||
            !CanReadRawFactoryDefault(property) || !phase.IsCurrent(this, property))
        {
            return false;
        }

        // A virtual style lookup can accept a source or reenter this assignment.
        // Recheck the actual raw entry after it returns; Unknown is no certificate.
        var hasStyle = TryGetDefaultStyleValue(property, out var style);
        if (!phase.IsCurrent(this, property) || !CanReadRawFactoryDefault(property))
        {
            return false;
        }

        if (hasStyle)
        {
            // At this certified factory-property boundary, raw WPF history also
            // takes precedence over RPF's virtual getter hook when style wins.
            // Preserve this exact callback result: another GetValue could invoke
            // a stateful provider again. It is history, not the new local source.
            previous = ReadPublicationPreviousValue(property, style);
            return true;
        }

        previous = ReadCachedFactoryDefault(property);
        if (previous is not null)
        {
            return true;
        }

        var history = new FactoryDefaultPreviousValue(this, property, prototype, phase);
        previous = new DeferredPropertyValue(history.Read) { IsFactoryDefault = true };
        return true;
    }

    /// <summary>Checks actual raw state without resolving defaults, inheritance, expressions or virtual getters.</summary>
    /// <param name="property">The factory property.</param>
    /// <returns>Whether raw storage permits the factory/default-style history boundary.</returns>
    private bool CanReadRawFactoryDefault(DependencyProperty property) =>
        !IsSealed && this is not Freezable { IsGraphOperationActive: true } &&
        !HasStoredValue(property) && !HasCloneLocalOrTemplateSource(property) &&
        !HasCloneLowerSource(property) && !HasCloneModifiedSource(property) &&
        !UsesIndirectInheritedStorage(property) && !TryReadPromotedInheritedSnapshot(property, out _);

    /// <summary>Creates a mutable default without adding a local value or retaining its owner.</summary>
    /// <param name="property">The defaulted property.</param>
    /// <param name="prototype">The frozen metadata prototype.</param>
    /// <returns>The cached mutable default.</returns>
    private Freezable GetOrdinaryFactoryDefault(DependencyProperty property, Freezable prototype)
    {
        if (_ordinaryFactoryDefaults?.TryGetValue(property, out var current) == true)
        {
            return current.Value;
        }

        var value = prototype.Clone();
        CacheFactoryDefault(property, value);
        return value;
    }

    /// <summary>Releases defaults replaced by an effective or equal local assignment.</summary>
    /// <param name="property">The synchronized property.</param>
    /// <param name="value">The effective value.</param>
    private void RetireOrdinaryAssignedFactoryDefault(DependencyProperty property, object? value)
    {
        if (_ordinaryFactoryDefaults is not { } defaults || !defaults.TryGetValue(property, out var entry) ||
            (ReferenceEquals(value, entry.Value) && ReferenceEquals(ReadLocalValue(property), DependencyProperty.UnsetValue)))
        {
            return;
        }

        RetireOrdinaryFactoryDefault(property, entry);
    }

    /// <summary>Detaches only the matching entry before reentrant callbacks.</summary>
    /// <param name="property">The defaulted property.</param>
    /// <param name="entry">The entry to release.</param>
    private void RetireOrdinaryFactoryDefault(DependencyProperty property, OrdinaryDefaultValueEntry entry)
    {
        if (_ordinaryFactoryDefaults?.TryGetValue(property, out var current) != true || !ReferenceEquals(current, entry))
        {
            return;
        }

        _ = _ordinaryFactoryDefaults.Remove(property);
        entry.Value.RemoveMutableDefaultHandler(entry.OnChanged);
    }

    /// <summary>Promotes the effective default through the local assignment pipeline.</summary>
    /// <param name="property">The changed property.</param>
    /// <param name="entry">The listener identity.</param>
    private void PromoteOrdinaryFactoryDefault(DependencyProperty property, OrdinaryDefaultValueEntry entry)
    {
        if (_ordinaryFactoryDefaults?.TryGetValue(property, out var current) != true || !ReferenceEquals(current, entry))
        {
            return;
        }

        if (!ReferenceEquals(GetValue(property), entry.Value))
        {
            RetireOrdinaryFactoryDefault(property, entry);
            return;
        }

        entry.Value.RemoveMutableDefaultHandler(entry.OnChanged);
        try
        {
            SetValue(property, entry.Value);
            NotifyFreezableSubProperty(property, entry.Value);
        }
        finally
        {
            RetireOrdinaryFactoryDefault(property, entry);
        }
    }

    /// <summary>Owns one memoized historical default independently of the owner's later value or frozen state.</summary>
    /// <param name="owner">The original value owner.</param>
    /// <param name="property">The original defaulted property.</param>
    /// <param name="prototype">The immutable metadata prototype.</param>
    /// <param name="phase">The original raw-entry assignment authority.</param>
    private sealed class FactoryDefaultPreviousValue(DependencyObject owner, DependencyProperty property, Freezable prototype, ValuePublicationPhase phase)
    {
        /// <summary>Retains affinity without making historical values retain their former owner.</summary>
        private readonly Thread _thread = owner._propertyOwner;

        /// <summary>Retains the owner only while it is independently alive.</summary>
        private readonly WeakReference<DependencyObject> _owner = new(owner);

        /// <summary>Stores the successfully resolved historical identity.</summary>
        private Freezable? _value;

        /// <summary>Rejects recursive evaluation while keeping failed creation retryable.</summary>
        private bool _resolving;

        /// <summary>Resolves actual default storage before acceptance, and detached history afterwards.</summary>
        /// <returns>The same mutable old default on every successful read.</returns>
        internal Freezable Read()
        {
            if (!ReferenceEquals(_thread, Thread.CurrentThread))
            {
                throw new InvalidOperationException("Reactive property access requires the creating thread.");
            }

            if (_value is { } cached)
            {
                RetryCachedValueAdoption(cached);
                return _value ?? cached;
            }

            if (_resolving)
            {
                throw new InvalidOperationException("A deferred factory default cannot recursively evaluate itself.");
            }

            _resolving = true;
            try
            {
                return ResolveValue();
            }
            finally
            {
                _resolving = false;
            }
        }

        /// <summary>Retries adoption after a cache-adoption callback threw following creation.</summary>
        /// <param name="cached">The successfully resolved historical default.</param>
        private void RetryCachedValueAdoption(Freezable cached)
        {
            // Only the original authority may retry adoption of the raw default,
            // without probing an installed value.
            if (_resolving || !_owner.TryGetTarget(out var target) || !phase.IsCurrent(target, property) ||
                !target.CanReadRawFactoryDefault(property) ||
                ReferenceEquals(target.ReadCachedFactoryDefault(property), cached))
            {
                return;
            }

            _resolving = true;
            try
            {
                if (CanCacheValue(target))
                {
                    CacheValue(target, cached);
                }
            }
            finally
            {
                _resolving = false;
            }
        }

        /// <summary>Creates or reuses the historical identity before checking whether it can join live storage.</summary>
        /// <returns>The resolved historical mutable default.</returns>
        private Freezable ResolveValue()
        {
            _ = _owner.TryGetTarget(out var target);
            var live = target is not null && phase.IsCurrent(target, property) && target.CanReadRawFactoryDefault(property);
            var value = live && target is not null ? target.ReadCachedFactoryDefault(property) : null;
            value ??= prototype.Clone();
            ValidateDeferredValueType(property, value);
            ValidateChildAccess(value);
            _value = value;

            // Clone hooks and style providers can replace the source. Only an
            // unchanged pre-acceptance default may acquire promotion or child
            // ownership. Historical reads after replacement remain detached.
            if (live && target is not null && CanCacheValue(target))
            {
                CacheValue(target, value);
            }

            return _value ?? value;
        }

        /// <summary>Adopts any default created by reentry or caches this resolved identity.</summary>
        /// <param name="target">The original owner with unchanged default authority.</param>
        /// <param name="value">The resolved historical default.</param>
        private void CacheValue(DependencyObject target, Freezable value)
        {
            if (target.ReadCachedFactoryDefault(property) is { } existing)
            {
                _value = existing;
            }
            else
            {
                target.CacheFactoryDefault(property, value);
            }
        }

        /// <summary>Rechecks raw authority around a potentially reentrant style lookup.</summary>
        /// <param name="target">The independently live original owner.</param>
        /// <returns>Whether this historical value can still enter the owner's default cache.</returns>
        private bool CanCacheValue(DependencyObject target) =>
            phase.IsCurrent(target, property) && target.CanReadRawFactoryDefault(property) &&
            !target.TryGetDefaultStyleValue(property, out _) && phase.IsCurrent(target, property) && target.CanReadRawFactoryDefault(property);
    }

    /// <summary>Listens for mutation without retaining the ordinary owner.</summary>
    /// <param name="owner">The default owner.</param>
    /// <param name="property">The defaulted property.</param>
    /// <param name="value">The cached default.</param>
    private sealed class OrdinaryDefaultValueEntry(DependencyObject owner, DependencyProperty property, Freezable value)
    {
        /// <summary>Stores the weak reverse reference.</summary>
        private readonly WeakReference<DependencyObject> _owner = new(owner);

        /// <summary>Gets the cached default.</summary>
        internal Freezable Value { get; } = value;

        /// <summary>Promotes the live owner's cached default on mutation.</summary>
        /// <param name="sender">The changed default.</param>
        /// <param name="args">The event arguments.</param>
        internal void OnChanged(object? sender, EventArgs args)
        {
            if (_owner.TryGetTarget(out var target))
            {
                target.PromoteOrdinaryFactoryDefault(property, this);
            }
            else
            {
                Value.RemoveMutableDefaultHandler(OnChanged);
            }
        }
    }
}
