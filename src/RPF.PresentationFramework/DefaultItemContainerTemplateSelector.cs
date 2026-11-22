// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ItemContainerTemplateSelector.cs.

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Finds the item container template that is keyed by the type of the item, as the default selector of menus does.</summary>
internal sealed class DefaultItemContainerTemplateSelector : ItemContainerTemplateSelector
{
    /// <summary>Finds the item container template for the type of an item, or for its nearest base type that has one.</summary>
    /// <param name="item">The item.</param>
    /// <param name="parentItemsControl">The items control that looks up the resources.</param>
    /// <returns>The template, or null.</returns>
    public override DataTemplate SelectTemplate(object item, ItemsControl parentItemsControl)
    {
        if (item is null || parentItemsControl is null)
        {
            return null;
        }

        for (var type = item.GetType(); type is not null && type != typeof(object); type = type.BaseType)
        {
            if (parentItemsControl.TryFindResource(new ItemContainerTemplateKey(type)) is ItemContainerTemplate template)
            {
                return template;
            }
        }

        return null;
    }
}
