// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Selector.cs.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows.Controls.Primitives;

/// <summary>
/// Keeps the <see cref="IsSelectedProperty"/> of the item containers of a selector and its selection in step, for any kind of
/// container: the container of the selected item is marked selected, and a container that reports that it was selected or
/// unselected changes the selection.
/// </summary>
public abstract partial class Selector
{
    /// <summary>Stores whether the selector is writing the selection to its containers, which must not select in turn.</summary>
    private bool _synchronizingContainers;

    /// <summary>Initializes static members of the <see cref="Selector"/> class.</summary>
    static Selector()
    {
        IsSelectionActiveProperty = IsSelectionActivePropertyKey.DependencyProperty;
        EventManager.RegisterClassHandler(typeof(Selector), SelectedEvent, new RoutedEventHandler(OnContainerSelected));
        EventManager.RegisterClassHandler(typeof(Selector), UnselectedEvent, new RoutedEventHandler(OnContainerUnselected));
    }

    /// <summary>
    /// Gets a value indicating whether the selector itself keeps the selection flags of its containers. The list box, the combo
    /// box, the tab control and the multiple selectors do that work themselves.
    /// </summary>
    internal virtual bool SynchronizesContainerSelection => true;

    /// <summary>
    /// Marks the container of the selected item as selected and every other container as not selected. Only containers that exist
    /// are touched: a container that is generated later is marked when it is prepared.
    /// </summary>
    internal void SynchronizeContainerSelection()
    {
        if (!SynchronizesContainerSelection || _synchronizingContainers || Containers is not { } containers)
        {
            return;
        }

        _synchronizingContainers = true;
        try
        {
            var selected = SelectedIndex;
            var count = Items.Count;
            for (var index = 0; index < count; index++)
            {
                SetContainerSelected(containers.ContainerFromIndex(index), index == selected);
            }
        }
        finally
        {
            _synchronizingContainers = false;
        }
    }

    /// <summary>Marks the container of the selected item as selected; a container that is already selected selects its item.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (!SynchronizesContainerSelection || _synchronizingContainers)
        {
            return;
        }

        if (SelectedIndex >= 0 && Equals(item, SelectedItem))
        {
            SetContainerSelected(element, true);
            return;
        }

        if (!GetIsSelected(element))
        {
            return;
        }

        SetCurrentValue(SelectedItemProperty, item);
    }

    /// <summary>Clears the selection flag of a container that was generated for an item.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        base.ClearContainerForItemOverride(element, item);
        if (!SynchronizesContainerSelection || ReferenceEquals(element, item))
        {
            return;
        }

        element.ClearValue(IsSelectedProperty);
    }

    /// <summary>Selects the item of a container of the selector that reports it was selected.</summary>
    /// <param name="sender">The selector.</param>
    /// <param name="e">The event data.</param>
    private static void OnContainerSelected(object sender, RoutedEventArgs e) => ((Selector)sender).HandleContainerSelection(e, true);

    /// <summary>Clears the selection when the container of the selected item reports it was unselected.</summary>
    /// <param name="sender">The selector.</param>
    /// <param name="e">The event data.</param>
    private static void OnContainerUnselected(object sender, RoutedEventArgs e) => ((Selector)sender).HandleContainerSelection(e, false);

    /// <summary>Writes the selection flag of a container, keeping a value the container was given by a binding or a style.</summary>
    /// <param name="container">The container, or null when the item has none.</param>
    /// <param name="selected">Whether the item of the container is selected.</param>
    private static void SetContainerSelected(DependencyObject? container, bool selected)
    {
        if (container is null || GetIsSelected(container) == selected)
        {
            return;
        }

        container.SetCurrentValue(IsSelectedProperty, selected);
    }

    /// <summary>Changes the selection for a container of this selector that was selected or unselected.</summary>
    /// <param name="e">The event data.</param>
    /// <param name="selected">Whether the container was selected.</param>
    private void HandleContainerSelection(RoutedEventArgs e, bool selected)
    {
        if (!SynchronizesContainerSelection || _synchronizingContainers || e.OriginalSource is not DependencyObject container ||
            !ReferenceEquals(ItemsControlFromItemContainer(container), this))
        {
            return;
        }

        var index = ItemContainerGenerator.IndexFromContainer(container);
        if (index < 0)
        {
            return;
        }

        e.Handled = true;
        if (selected)
        {
            SetCurrentValue(SelectedIndexProperty, index);
            return;
        }

        if (SelectedIndex != index)
        {
            return;
        }

        SetCurrentValue(SelectedIndexProperty, -1);
    }
}
