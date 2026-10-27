// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
namespace System.Windows.Controls;

/// <summary>Resolves items-host ownership from actual template provenance.</summary>
public partial class ItemsControl
{
#nullable disable annotations

    /// <summary>Finds the items control whose template designated the panel as its host.</summary>
    /// <param name="element">The candidate host, or null.</param>
    /// <returns>The originating items control, or null.</returns>
    public static ItemsControl GetItemsOwner(DependencyObject element) => element is Panel { IsItemsHost: true } panel
        ? panel.TemplatedParent switch
        {
            ItemsPresenter presenter => presenter.ItemsOwner,
            ItemsControl owner => owner,
            _ => panel.GeneratedItemsOwner,
        }
        : null;

#nullable restore annotations
}
