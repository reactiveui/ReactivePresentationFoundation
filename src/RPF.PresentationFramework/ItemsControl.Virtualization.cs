// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ItemsControl.cs.
namespace System.Windows.Controls;

/// <content>Brings items into view, realizing their containers first when a virtualizing items host has not realized them, and applies the virtualization defaults.</content>
public partial class ItemsControl
{
    /// <summary>Stores the items panel that the WPF theme gives a virtualizing tree view and tree view item.</summary>
    private static readonly ItemsPanelTemplate VirtualizingTreePanel = CreateVirtualizingTreePanel();

    /// <summary>Stores whether the next coercion of the scroll unit may replace a default value, as WPF only coerces after a change it observed.</summary>
    private bool _shouldCoerceScrollUnit;

    /// <summary>
    /// Gets the items panel that the WPF theme styles of <see cref="TreeView"/> and <see cref="TreeViewItem"/> set while
    /// <see cref="VirtualizingPanel.IsVirtualizingProperty"/> is true, or null when the default panel applies.
    /// </summary>
    private ItemsPanelTemplate? ThemeItemsPanel => this is TreeView or TreeViewItem && VirtualizingPanel.GetIsVirtualizing(this) ? VirtualizingTreePanel : null;

    /// <summary>Coerces the scroll unit again after the grouping state changed, because a default unit is pixels while grouping.</summary>
    internal void OnGroupingStateChanged()
    {
        _shouldCoerceScrollUnit = true;
        CoerceValue(VirtualizingPanel.ScrollUnitProperty);
    }

    /// <summary>Makes the items host follow a change of <see cref="VirtualizingPanel.IsVirtualizingProperty"/>, as the theme trigger of a tree view does.</summary>
    internal void OnIsVirtualizingChanged() => UpdateItemsHost();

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

    /// <summary>Coerces the scroll unit to pixels while the items are grouped and the unit was not set, as WPF does.</summary>
    /// <param name="d">The items control.</param>
    /// <param name="baseValue">The scroll unit that was set.</param>
    /// <returns>The effective scroll unit.</returns>
    private static object CoerceScrollUnit(DependencyObject d, object baseValue)
    {
        if (d is not ItemsControl { _shouldCoerceScrollUnit: true } owner)
        {
            return baseValue;
        }

        // The value source is only reliable once the change that triggered the coercion was stored, so each change asks for one coercion.
        owner._shouldCoerceScrollUnit = false;
        return owner.IsGrouping && DependencyPropertyHelper.GetValueSource(owner, VirtualizingPanel.ScrollUnitProperty).BaseValueSource == BaseValueSource.Default
            ? ScrollUnit.Pixel
            : baseValue;
    }

    /// <summary>Coerces the scroll unit again after it changed, so that the grouping rule sees the new value source, and invalidates the layout of the items host.</summary>
    /// <param name="d">The items control.</param>
    /// <param name="e">The change.</param>
    private static void OnScrollUnitChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ItemsControl)d)._shouldCoerceScrollUnit = true;
        d.CoerceValue(VirtualizingPanel.ScrollUnitProperty);
        VirtualizingPanel.OnVirtualizationPropertyChanged(d, e);
    }

    /// <summary>Creates the virtualizing stack panel template of the tree view theme styles.</summary>
    /// <returns>The sealed template.</returns>
    private static ItemsPanelTemplate CreateVirtualizingTreePanel()
    {
        var template = new ItemsPanelTemplate { StandaloneFactory = static () => new VirtualizingStackPanel() };
        template.Seal();
        return template;
    }
}
