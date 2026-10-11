// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ItemsControl.cs.

namespace System.Windows.Controls;

/// <summary>Preparation of nested items controls that are the containers of another items control.</summary>
public partial class ItemsControl
{
    /// <summary>Applies the item container style, alternation index and item string format of this control to a container.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The represented item.</param>
    internal void PrepareContainerPresentation(DependencyObject element, object item) => ApplyContainerPresentation(element, item);

    /// <summary>Copies the item settings of the parent items control to this items control, which is a container of the parent, unless values were set on it.</summary>
    /// <param name="item">The represented item.</param>
    /// <param name="parentItemsControl">The items control that generated this container.</param>
    internal void PrepareItemsControl(object item, ItemsControl parentItemsControl)
    {
        if (ReferenceEquals(item, this))
        {
            return;
        }

        CopyItemTemplates(parentItemsControl);
        CopyItemContainerSettings(parentItemsControl);
    }

    /// <summary>Copies the item template, its selector and the item string format of the parent.</summary>
    /// <param name="parent">The parent items control.</param>
    private void CopyItemTemplates(ItemsControl parent)
    {
        if (parent.ItemTemplate is { } itemTemplate)
        {
            SetValue(ItemTemplateProperty, itemTemplate);
        }

        if (parent.ItemTemplateSelector is { } itemTemplateSelector)
        {
            SetValue(ItemTemplateSelectorProperty, itemTemplateSelector);
        }

        if (parent.ItemStringFormat is not { } format || HasNonDefaultValueSource(ItemStringFormatProperty))
        {
            return;
        }

        SetValue(ItemStringFormatProperty, format);
    }

    /// <summary>Copies the container style, its selector, the alternation count and the binding group of the parent when this control has none of its own.</summary>
    /// <param name="parent">The parent items control.</param>
    private void CopyItemContainerSettings(ItemsControl parent)
    {
        if (parent.ItemContainerStyle is { } style && !HasNonDefaultValueSource(ItemContainerStyleProperty))
        {
            SetValue(ItemContainerStyleProperty, style);
        }

        if (parent.ItemContainerStyleSelector is { } selector && !HasNonDefaultValueSource(ItemContainerStyleSelectorProperty))
        {
            SetValue(ItemContainerStyleSelectorProperty, selector);
        }

        if (parent.AlternationCount != 0 && !HasNonDefaultValueSource(AlternationCountProperty))
        {
            SetValue(AlternationCountProperty, parent.AlternationCount);
        }

        if (parent.ItemBindingGroup is not { } group || HasNonDefaultValueSource(ItemBindingGroupProperty))
        {
            return;
        }

        SetValue(ItemBindingGroupProperty, group);
    }
}
