// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable annotations

namespace System.Windows.Controls.Primitives;

/// <summary>Allows a layout panel to communicate with a host about stored item property values.</summary>
public interface IContainItemStorage
{
    /// <summary>Stores a value associated with an item and dependency property.</summary>
    /// <param name="item">The item.</param>
    /// <param name="dp">The dependency property.</param>
    /// <param name="value">The value.</param>
    void StoreItemValue(object item, DependencyProperty dp, object value);

    /// <summary>Reads the value associated with an item and dependency property.</summary>
    /// <param name="item">The item.</param>
    /// <param name="dp">The dependency property.</param>
    /// <returns>The stored value.</returns>
    object ReadItemValue(object item, DependencyProperty dp);

    /// <summary>Clears the value associated with an item and dependency property.</summary>
    /// <param name="item">The item.</param>
    /// <param name="dp">The dependency property.</param>
    void ClearItemValue(object item, DependencyProperty dp);

    /// <summary>Clears the dependency property from this element and nested storage.</summary>
    /// <param name="dp">The dependency property.</param>
    void ClearValue(DependencyProperty dp);

    /// <summary>Clears the item storage on this element.</summary>
    void Clear();
}

#nullable restore annotations
