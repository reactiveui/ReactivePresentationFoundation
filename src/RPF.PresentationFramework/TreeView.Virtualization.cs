// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/VirtualizingPanel.cs.
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <content>Passes the virtualization settings of a tree view on to the items containers of every level.</content>
public partial class TreeView
{
    /// <summary>Passes the virtualization settings on to the containers hosted in a panel and, recursively, to their own containers.</summary>
    /// <param name="itemsHost">The panel that hosts the containers of the parent.</param>
    internal void PropagateVirtualization(Panel itemsHost) => PropagateVirtualization(this, itemsHost);

    /// <summary>Passes the virtualization settings of a parent on to the containers hosted in a panel and, recursively, to their own containers.</summary>
    /// <param name="parent">The parent items control.</param>
    /// <param name="itemsHost">The panel that hosts the containers of the parent.</param>
    private static void PropagateVirtualization(DependencyObject parent, Panel itemsHost)
    {
        var children = itemsHost.InternalChildren;
        for (var index = 0; index < children.Count; index++)
        {
            if (children[index] is not IHierarchicalVirtualizationAndScrollInfo { } child)
            {
                continue;
            }

            TreeViewItem.IsVirtualizingPropagationHelper(parent, (DependencyObject)child);
            if (child.ItemsHost is { } childHost)
            {
                PropagateVirtualization((DependencyObject)child, childHost);
            }
        }
    }
}
