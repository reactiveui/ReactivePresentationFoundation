// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ItemsControl.cs.
namespace System.Windows.Controls;

/// <content>Brings items into view, realizing their containers first when a virtualizing items host has not realized them.</content>
public partial class ItemsControl
{
    /// <summary>Brings the container of an item into view, as the WPF items control does for <c>ScrollIntoView</c>.</summary>
    /// <param name="item">The item.</param>
    internal void BringItemIntoView(object item)
    {
        if (ItemContainerGenerator.ContainerFromItem(item) is FrameworkElement element)
        {
            element.BringIntoView();
            return;
        }

        _ = BringItemIndexIntoView(Items.IndexOf(item));
    }

    /// <summary>Brings the container of the item at an index into view, realizing it through a virtualizing items host when it is not realized.</summary>
    /// <param name="index">The item index.</param>
    /// <returns>The container, or null when the item has none.</returns>
    internal DependencyObject? BringItemIndexIntoView(int index)
    {
        if (index < 0 || index >= Items.Count)
        {
            return null;
        }

        if (ItemContainerGenerator.ContainerFromIndex(index) is FrameworkElement element)
        {
            element.BringIntoView();
            return element;
        }

        // A pending measure can replace the items host; the request goes to the host that is current after it.
        UpdateLayout();
        if (ItemsHostPanel is not VirtualizingPanel panel)
        {
            return null;
        }

        panel.BringIndexIntoView(index);
        return ItemContainerGenerator.ContainerFromIndex(index);
    }
}
