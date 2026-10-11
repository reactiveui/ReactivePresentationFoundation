// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable disable

namespace System.ComponentModel;

/// <summary>Exposes information about the properties available on collection items.</summary>
public interface IItemProperties
{
    /// <summary>Gets the properties available on items in the collection.</summary>
    System.Collections.ObjectModel.ReadOnlyCollection<ItemPropertyInfo> ItemProperties { get; }
}
