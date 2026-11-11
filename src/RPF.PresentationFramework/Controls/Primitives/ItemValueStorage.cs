// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace System.Windows.Controls.Primitives;

/// <summary>Stores per-item property values for an items owner without keeping the items alive.</summary>
internal sealed class ItemValueStorage : IContainItemStorage
{
    /// <summary>Stores the values recorded for each item.</summary>
    private readonly ConditionalWeakTable<object, Dictionary<DependencyProperty, object>> _values = [];

#nullable disable annotations
    /// <inheritdoc/>
    public void StoreItemValue(object item, DependencyProperty dp, object value)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(dp);
        _values.GetValue(item, static _ => [])[dp] = value;
    }

    /// <inheritdoc/>
    public object ReadItemValue(object item, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(dp);
        return _values.TryGetValue(item, out var values) && values.TryGetValue(dp, out var value) ? value : DependencyProperty.UnsetValue;
    }

    /// <inheritdoc/>
    public void ClearItemValue(object item, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(dp);
        if (!_values.TryGetValue(item, out var values))
        {
            return;
        }

        _ = values.Remove(dp);
    }

    /// <inheritdoc/>
    public void ClearValue(DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(dp);
        foreach (var entry in _values)
        {
            _ = entry.Value.Remove(dp);
        }
    }
#nullable restore annotations

    /// <inheritdoc/>
    public void Clear() => _values.Clear();
}
