// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Stores per-item property values on behalf of virtualizing panels.</summary>
public partial class ItemsControl : IContainItemStorage
{
    /// <summary>Stores the per-item values, created on first use.</summary>
    private ItemValueStorage? _itemValueStorage;

    /// <summary>Gets the per-item value storage.</summary>
    private ItemValueStorage ItemValues => _itemValueStorage ??= new();

#nullable disable annotations
    /// <inheritdoc/>
    void IContainItemStorage.StoreItemValue(object item, DependencyProperty dp, object value) => ItemValues.StoreItemValue(item, dp, value);

    /// <inheritdoc/>
    object IContainItemStorage.ReadItemValue(object item, DependencyProperty dp) => ItemValues.ReadItemValue(item, dp);

    /// <inheritdoc/>
    void IContainItemStorage.ClearItemValue(object item, DependencyProperty dp) => _itemValueStorage?.ClearItemValue(item, dp);

    /// <inheritdoc/>
    void IContainItemStorage.ClearValue(DependencyProperty dp) => _itemValueStorage?.ClearValue(dp);
#nullable restore annotations

    /// <inheritdoc/>
    void IContainItemStorage.Clear() => _itemValueStorage?.Clear();
}
