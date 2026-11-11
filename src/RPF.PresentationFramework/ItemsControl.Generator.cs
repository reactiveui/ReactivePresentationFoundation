// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Exposes the item container generator of an items control.</summary>
public partial class ItemsControl
{
    /// <summary>Stores the lazily created public generator.</summary>
    private ItemContainerGenerator? _generator;

    /// <summary>Gets the object that maps items to the containers generated for them.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Advanced)]
    public ItemContainerGenerator ItemContainerGenerator => _generator ??= new(this);

    /// <summary>Gets the container coordinator, or null before the first refresh.</summary>
    internal ItemContainerCoordinator? Containers => _containers;
}
