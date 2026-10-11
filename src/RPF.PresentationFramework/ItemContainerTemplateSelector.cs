// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Chooses the data template used to present the container of an item.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "The class matches the WPF ItemContainerTemplateSelector surface.")]
public abstract class ItemContainerTemplateSelector
{
    /// <summary>Initializes a new instance of the <see cref="ItemContainerTemplateSelector"/> class.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "The protected constructor matches the WPF surface.")]
    protected ItemContainerTemplateSelector()
    {
    }

    /// <summary>Selects the data template for an item container.</summary>
    /// <param name="item">The item.</param>
    /// <param name="parentItemsControl">The items control that owns the container.</param>
    /// <returns>The selected template, or null to use the default.</returns>
    public virtual DataTemplate SelectTemplate(object item, ItemsControl parentItemsControl) => null;
}
