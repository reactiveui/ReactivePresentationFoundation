// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Maintains mutable per-owner defaults without exposing factory implementation types.</summary>
public abstract partial class Freezable
{
    /// <summary>Stores defaults until their first mutation or replacement.</summary>
    private readonly Dictionary<DependencyProperty, DefaultValueEntry> _factoryDefaults = [];

    /// <inheritdoc/>
    internal override Freezable? ReadCachedFactoryDefault(DependencyProperty property) =>
        _factoryDefaults.GetValueOrDefault(property)?.Value;

    /// <inheritdoc/>
    internal override void CacheFactoryDefault(DependencyProperty property, Freezable value) => InstallFactoryDefault(property, value);

    /// <summary>Reads a cached default, avoiding new mutable values during graph operations.</summary>
    /// <param name="property">The defaulted property.</param>
    /// <param name="prototype">The immutable metadata prototype.</param>
    /// <returns>The owner's cached value or immutable prototype.</returns>
    internal override Freezable GetFactoryDefault(DependencyProperty property, Freezable prototype)
    {
        if (_factoryDefaults.TryGetValue(property, out var entry))
        {
            return entry.Value;
        }

        if (IsFrozen || _operationDepth != 0)
        {
            return prototype;
        }

        var value = prototype.Clone();
        InstallFactoryDefault(property, value);
        return value;
    }

    /// <summary>Retires defaults when a committed layer takes ownership, including equal local assignments.</summary>
    /// <param name="property">The assigned property.</param>
    /// <param name="value">The value being synchronized.</param>
    internal override void RetireAssignedFactoryDefault(DependencyProperty property, object? value)
    {
        if (!_factoryDefaults.TryGetValue(property, out var entry) ||
            (ReferenceEquals(value, entry.Value) && ReferenceEquals(ReadLocalValue(property), DependencyProperty.UnsetValue)))
        {
            return;
        }

        RetireFactoryDefault(property);
    }

    /// <summary>Installs a graph-cloned default while retaining its nonlocal origin.</summary>
    /// <param name="property">The defaulted property.</param>
    /// <param name="value">The cloned value.</param>
    private void InstallFactoryDefault(DependencyProperty property, Freezable value)
    {
        RetireFactoryDefault(property);
        var entry = new DefaultValueEntry(this, property, value);
        _factoryDefaults.Add(property, entry);
        if (!value.IsFrozen)
        {
            // Establish promotion before context callbacks can mutate or replace
            // the default. Retirement can then detach this exact listener even
            // when context notification reenters or throws.
            value.Changed += entry.OnChanged;
        }

        OnFreezablePropertyChanged(null, value, property);
    }

    /// <summary>Releases a default before replacement or reentrant promotion callbacks.</summary>
    /// <param name="property">The defaulted property.</param>
    private void RetireFactoryDefault(DependencyProperty property)
    {
        if (!_factoryDefaults.Remove(property, out var entry))
        {
            return;
        }

        entry.Value.RemoveMutableDefaultHandler(entry.OnChanged);

        RemoveFieldChild(entry.Value);
        entry.Value.RemoveOwner(this, property);
        _ = _readValues.Remove(property);
    }

    /// <summary>Discards a replaced default without invalidating a reentrant replacement entry.</summary>
    /// <param name="property">The changed property.</param>
    private void RetireReplacedFactoryDefault(DependencyProperty property)
    {
        if (!_factoryDefaults.TryGetValue(property, out var entry) || ReferenceEquals(GetValue(property), entry.Value))
        {
            return;
        }

        RetireFactoryDefault(property);
    }

    /// <summary>Checks whether the field is a cached default with a separate freeze lifetime.</summary>
    /// <param name="child">The field child.</param>
    /// <returns>Whether the field was acquired through default metadata.</returns>
    private bool IsCachedFreezeDefault(Freezable child)
    {
        foreach (var entry in _factoryDefaults.Values)
        {
            if (ReferenceEquals(entry.Value, child))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Freezes and discards default instances after detaching their callbacks.</summary>
    private void FreezeCachedDefaults()
    {
        foreach (var pair in (KeyValuePair<DependencyProperty, DefaultValueEntry>[])[.. _factoryDefaults])
        {
            if (!_factoryDefaults.TryGetValue(pair.Key, out var current) || !ReferenceEquals(current, pair.Value))
            {
                continue;
            }

            var child = pair.Value.Value;
            child.ClearFreezeContextAndHandlers();
            child.Freeze();
            if (!_factoryDefaults.TryGetValue(pair.Key, out current) || !ReferenceEquals(current, pair.Value))
            {
                continue;
            }

            RetireFactoryDefault(pair.Key);
        }
    }

    /// <summary>Promotes a changed cached default through the ordinary local-value pipeline.</summary>
    /// <param name="property">The changed property.</param>
    /// <param name="entry">The identity captured by the weak listener.</param>
    private void PromoteFactoryDefault(DependencyProperty property, DefaultValueEntry entry)
    {
        if (!_factoryDefaults.TryGetValue(property, out var current) || !ReferenceEquals(current, entry))
        {
            return;
        }

        var effective = GetValue(property);
        if (!ReferenceEquals(effective, entry.Value))
        {
            RetireFactoryDefault(property);
            return;
        }

        entry.Value.RemoveMutableDefaultHandler(entry.OnChanged);

        try
        {
            SetValue(property, entry.Value);
        }
        finally
        {
            if (_factoryDefaults.TryGetValue(property, out current) && ReferenceEquals(current, entry))
            {
                RetireFactoryDefault(property);
            }
        }
    }

    /// <summary>Subscribes to default changes without strongly retaining the owner.</summary>
    /// <param name="owner">The weak owner.</param>
    /// <param name="property">The defaulted property.</param>
    /// <param name="value">The cached default.</param>
    private sealed class DefaultValueEntry(Freezable owner, DependencyProperty property, Freezable value)
    {
        /// <summary>Stores the weak reverse edge.</summary>
        private readonly WeakReference<Freezable> _owner = new(owner);

        /// <summary>Gets the cached value.</summary>
        internal Freezable Value { get; } = value;

        /// <summary>Promotes only the entry still owned by the live owner.</summary>
        /// <param name="sender">The changed value.</param>
        /// <param name="args">The change arguments.</param>
        internal void OnChanged(object? sender, EventArgs args)
        {
            if (_owner.TryGetTarget(out var target))
            {
                target.PromoteFactoryDefault(property, this);
            }
            else
            {
                Value.RemoveMutableDefaultHandler(OnChanged);
            }
        }
    }
}
