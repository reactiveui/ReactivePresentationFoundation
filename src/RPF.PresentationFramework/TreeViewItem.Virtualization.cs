// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TreeViewItem.cs.
namespace System.Windows.Controls;

/// <content>Synchronizes the virtualization settings of a tree view item with those of its parent.</content>
public partial class TreeViewItem
{
    /// <summary>Gives an element the virtualization settings of its parent.</summary>
    /// <param name="parent">The parent items control.</param>
    /// <param name="element">The element whose settings follow the parent.</param>
    internal static void IsVirtualizingPropagationHelper(DependencyObject parent, DependencyObject element)
    {
        SynchronizeValue(VirtualizingPanel.IsVirtualizingProperty, parent, element);
        SynchronizeValue(VirtualizingPanel.IsVirtualizingWhenGroupingProperty, parent, element);
        SynchronizeValue(VirtualizingPanel.VirtualizationModeProperty, parent, element);
        SynchronizeValue(VirtualizingPanel.ScrollUnitProperty, parent, element);
    }

    /// <summary>Gets how far the items host of the tree item lies from the start of the item: below the header, after the indent.</summary>
    /// <param name="vertical">Whether the stack is vertical.</param>
    /// <returns>The distance along the stack.</returns>
    internal double ItemsHostInset(bool vertical)
    {
        // A template places its items presenter below or beside its header, where its layout has put it.
        if (Template is not null && GetTemplateChild(ItemsHostPartName) is FrameworkElement host)
        {
            var offset = host.VisualOffset;
            return vertical ? Math.Max(offset.Y, HeaderElement.DesiredSize.Height) : offset.X;
        }

        return vertical ? HeaderPresentation.DesiredSize.Height : 0;
    }

    /// <summary>Gives a child the value a parent has for a property.</summary>
    /// <param name="property">The property.</param>
    /// <param name="parent">The parent.</param>
    /// <param name="child">The child.</param>
    private static void SynchronizeValue(DependencyProperty property, DependencyObject parent, DependencyObject child) =>
        child.SetValue(property, parent.GetValue(property));
}
