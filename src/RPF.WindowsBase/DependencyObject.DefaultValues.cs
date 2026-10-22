// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows;

/// <summary>Maintains mutable defaults for ordinary dependency objects.</summary>
public partial class DependencyObject
{
    /// <summary>Stores lazily created defaults until assignment or promotion.</summary>
    private Dictionary<DependencyProperty, OrdinaryDefaultValueEntry>? _ordinaryFactoryDefaults;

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
        var entry = new OrdinaryDefaultValueEntry(this, property, value);
        _ordinaryFactoryDefaults ??= [];
        _ordinaryFactoryDefaults.Add(property, entry);
        value.Changed += entry.OnChanged;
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
        entry.Value.Changed -= entry.OnChanged;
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

        entry.Value.Changed -= entry.OnChanged;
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
                Value.Changed -= OnChanged;
            }
        }
    }
}
