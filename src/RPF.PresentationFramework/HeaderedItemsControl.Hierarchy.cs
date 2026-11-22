// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/HeaderedItemsControl.cs.

using System.Windows.Data;

namespace System.Windows.Controls;

/// <summary>Preparation of a headered items control as the container of a data item, including hierarchical data templates.</summary>
public partial class HeaderedItemsControl
{
    /// <summary>Stores whether the header was assigned from the represented item.</summary>
    private bool _headerIsItem;

    /// <summary>Stores the header template assigned from the parent items control.</summary>
    private DataTemplate? _preparedHeaderTemplate;

    /// <summary>Stores the header template selector assigned from the parent items control.</summary>
    private DataTemplateSelector? _preparedHeaderTemplateSelector;

    /// <summary>Stores the items source binding assigned from a hierarchical data template.</summary>
    private BindingBase? _forwardedItemsSource;

    /// <summary>Stores the items control that prepared this control as its container, for the lookup of resources before it is attached.</summary>
    private ItemsControl? _preparingParent;

    /// <summary>Prepares this control as the container of an item: the item becomes the header unless a header was set, and the item settings of the parent are applied.</summary>
    /// <param name="item">The represented item.</param>
    /// <param name="parentItemsControl">The items control that generated this container.</param>
    internal void PrepareHeaderedItemsControl(object item, ItemsControl parentItemsControl)
    {
        PrepareItemsControl(item, parentItemsControl);
        if (ReferenceEquals(item, this))
        {
            return;
        }

        _preparingParent = parentItemsControl;

        if (_headerIsItem || !HasNonDefaultValueSource(HeaderProperty))
        {
            var path = parentItemsControl.DisplayMemberPath;
            Header = path.Length == 0 ? item : Primitives.Selector.ReadMemberPath(item, path);
            _headerIsItem = true;
        }

        PrepareHeaderTemplates(parentItemsControl);
        PrepareHierarchy(item, parentItemsControl);
    }

    /// <summary>Undoes what <see cref="PrepareHeaderedItemsControl"/> assigned.</summary>
    /// <param name="item">The represented item.</param>
    internal void ClearHeaderedItemsControl(object item)
    {
        if (ReferenceEquals(item, this))
        {
            return;
        }

        if (_headerIsItem)
        {
            ClearValue(HeaderProperty);
            _headerIsItem = false;
        }

        if (_preparedHeaderTemplate is not null && ReferenceEquals(HeaderTemplate, _preparedHeaderTemplate))
        {
            ClearValue(HeaderTemplateProperty);
        }

        if (_preparedHeaderTemplateSelector is not null && ReferenceEquals(HeaderTemplateSelector, _preparedHeaderTemplateSelector))
        {
            ClearValue(HeaderTemplateSelectorProperty);
        }

        _preparedHeaderTemplate = null;
        _preparedHeaderTemplateSelector = null;
        _preparingParent = null;
        ClearForwardedItemsSource();
    }

    /// <summary>Forwards the item template, its selector and the item string format of the parent to the header.</summary>
    /// <param name="parent">The parent items control.</param>
    private void PrepareHeaderTemplates(ItemsControl parent)
    {
        var itemTemplate = parent.ItemTemplate;
        if (itemTemplate is not null)
        {
            SetValue(HeaderTemplateProperty, itemTemplate);
            _preparedHeaderTemplate = itemTemplate;
        }
        else if (_preparedHeaderTemplate is not null && ReferenceEquals(HeaderTemplate, _preparedHeaderTemplate))
        {
            ClearValue(HeaderTemplateProperty);
            _preparedHeaderTemplate = null;
        }

        var selector = parent.ItemTemplateSelector;
        if (selector is not null)
        {
            SetValue(HeaderTemplateSelectorProperty, selector);
            _preparedHeaderTemplateSelector = selector;
        }
        else if (_preparedHeaderTemplateSelector is not null && ReferenceEquals(HeaderTemplateSelector, _preparedHeaderTemplateSelector))
        {
            ClearValue(HeaderTemplateSelectorProperty);
            _preparedHeaderTemplateSelector = null;
        }

        if (parent.ItemStringFormat is not { } format || HasNonDefaultValueSource(HeaderStringFormatProperty))
        {
            return;
        }

        SetValue(HeaderStringFormatProperty, format);
    }

    /// <summary>Removes the items source that a hierarchical data template supplied, so that a reused container does not keep the children of its former item.</summary>
    private void ClearForwardedItemsSource()
    {
        if (_forwardedItemsSource is null)
        {
            return;
        }

        if (ReferenceEquals(BindingOperations.GetBindingBase(this, ItemsSourceProperty), _forwardedItemsSource))
        {
            ClearValue(ItemsSourceProperty);
        }

        _forwardedItemsSource = null;
    }

    /// <summary>Finds the template that shows the header: the explicit one, the one of the selector, or the implicit one for the type of the item.</summary>
    /// <param name="item">The represented item.</param>
    /// <param name="parentItemsControl">The items control that generated this container.</param>
    /// <returns>The template, or null.</returns>
    private DataTemplate? FindHeaderTemplate(object item, ItemsControl parentItemsControl) =>
        HeaderTemplate ?? HeaderTemplateSelector?.SelectTemplate(item, this) ?? FindImplicitHeaderTemplate(item, parentItemsControl);

    /// <summary>Finds the implicit data template of the item through this control, or, while it is not attached to its parent, through the controls that generate it.</summary>
    /// <param name="item">The represented item.</param>
    /// <param name="parentItemsControl">The items control that generated this container.</param>
    /// <returns>The template, or null.</returns>
    private DataTemplate? FindImplicitHeaderTemplate(object item, ItemsControl parentItemsControl)
    {
        var found = ContentControl.FindImplicitDataTemplate(this, item);
        ItemsControl? next = parentItemsControl;
        while (found is null && next is not null)
        {
            found = ContentControl.FindImplicitDataTemplate(next, item);
            next = (next as HeaderedItemsControl)?._preparingParent;
        }

        return found;
    }

    /// <summary>When the template of the header is a hierarchical data template, forwards its items source and item settings to this control.</summary>
    /// <param name="item">The represented item.</param>
    /// <param name="parent">The items control that generated this container.</param>
    private void PrepareHierarchy(object item, ItemsControl parent)
    {
        if (FindHeaderTemplate(item, parent) is not HierarchicalDataTemplate template)
        {
            return;
        }

        var templateMatches = Equals(ItemTemplate, parent.ItemTemplate);
        var containerStyleMatches = Equals(ItemContainerStyle, parent.ItemContainerStyle);
        ForwardItemsSource(template);
        ForwardItemStringFormat(template, parent);
        ForwardItemTemplateSelector(template, parent);
        ForwardItemTemplate(template, templateMatches);
        ForwardItemContainerStyleSelector(template, parent);
        ForwardItemContainerStyle(template, containerStyleMatches);
        ForwardAlternationCount(template, parent);
        ForwardItemBindingGroup(template, parent);
    }

    /// <summary>Binds the items of this control to the items source of the template unless items were set.</summary>
    /// <param name="template">The hierarchical data template.</param>
    private void ForwardItemsSource(HierarchicalDataTemplate template)
    {
        if (template.ItemsSource is not { } binding || HasNonDefaultValueSource(ItemsSourceProperty))
        {
            return;
        }

        _ = SetBinding(ItemsSourceProperty, binding);
        _forwardedItemsSource = binding;
    }

    /// <summary>Forwards the item string format of the template, which replaces the forwarded item templates.</summary>
    /// <param name="template">The hierarchical data template.</param>
    /// <param name="parent">The parent items control.</param>
    private void ForwardItemStringFormat(HierarchicalDataTemplate template, ItemsControl parent)
    {
        if (!template.IsItemStringFormatSet || ItemStringFormat != parent.ItemStringFormat)
        {
            return;
        }

        // A string format of the template turns off the forwarding of the item templates, which would get in the way.
        ClearValue(ItemTemplateProperty);
        ClearValue(ItemTemplateSelectorProperty);
        ClearValue(ItemStringFormatProperty);
        if (template.ItemStringFormat is not { } format)
        {
            return;
        }

        ItemStringFormat = format;
    }

    /// <summary>Forwards the item template selector of the template, which replaces the forwarded item template.</summary>
    /// <param name="template">The hierarchical data template.</param>
    /// <param name="parent">The parent items control.</param>
    private void ForwardItemTemplateSelector(HierarchicalDataTemplate template, ItemsControl parent)
    {
        if (!template.IsItemTemplateSelectorSet || !Equals(ItemTemplateSelector, parent.ItemTemplateSelector))
        {
            return;
        }

        ClearValue(ItemTemplateProperty);
        ClearValue(ItemTemplateSelectorProperty);
        if (template.ItemTemplateSelector is not { } selector)
        {
            return;
        }

        ItemTemplateSelector = selector;
    }

    /// <summary>Forwards the item template of the template.</summary>
    /// <param name="template">The hierarchical data template.</param>
    /// <param name="templateMatches">Whether the item template was the one of the parent before anything was forwarded.</param>
    private void ForwardItemTemplate(HierarchicalDataTemplate template, bool templateMatches)
    {
        if (!template.IsItemTemplateSet || !templateMatches)
        {
            return;
        }

        ClearValue(ItemTemplateProperty);
        if (template.ItemTemplate is not { } itemTemplate)
        {
            return;
        }

        ItemTemplate = itemTemplate;
    }

    /// <summary>Forwards the item container style selector of the template, which replaces the forwarded container style.</summary>
    /// <param name="template">The hierarchical data template.</param>
    /// <param name="parent">The parent items control.</param>
    private void ForwardItemContainerStyleSelector(HierarchicalDataTemplate template, ItemsControl parent)
    {
        if (!template.IsItemContainerStyleSelectorSet || !Equals(ItemContainerStyleSelector, parent.ItemContainerStyleSelector))
        {
            return;
        }

        ClearValue(ItemContainerStyleProperty);
        ClearValue(ItemContainerStyleSelectorProperty);
        if (template.ItemContainerStyleSelector is not { } selector)
        {
            return;
        }

        ItemContainerStyleSelector = selector;
    }

    /// <summary>Forwards the item container style of the template.</summary>
    /// <param name="template">The hierarchical data template.</param>
    /// <param name="containerStyleMatches">Whether the container style was the one of the parent before anything was forwarded.</param>
    private void ForwardItemContainerStyle(HierarchicalDataTemplate template, bool containerStyleMatches)
    {
        if (!template.IsItemContainerStyleSet || !containerStyleMatches)
        {
            return;
        }

        ClearValue(ItemContainerStyleProperty);
        if (template.ItemContainerStyle is not { } style)
        {
            return;
        }

        ItemContainerStyle = style;
    }

    /// <summary>Forwards the alternation count of the template.</summary>
    /// <param name="template">The hierarchical data template.</param>
    /// <param name="parent">The parent items control.</param>
    private void ForwardAlternationCount(HierarchicalDataTemplate template, ItemsControl parent)
    {
        if (!template.IsAlternationCountSet || AlternationCount != parent.AlternationCount)
        {
            return;
        }

        ClearValue(AlternationCountProperty);
        AlternationCount = template.AlternationCount;
    }

    /// <summary>Forwards the item binding group of the template.</summary>
    /// <param name="template">The hierarchical data template.</param>
    /// <param name="parent">The parent items control.</param>
    private void ForwardItemBindingGroup(HierarchicalDataTemplate template, ItemsControl parent)
    {
        if (!template.IsItemBindingGroupSet || !Equals(ItemBindingGroup, parent.ItemBindingGroup))
        {
            return;
        }

        ClearValue(ItemBindingGroupProperty);
        if (template.ItemBindingGroup is not { } group)
        {
            return;
        }

        ItemBindingGroup = group;
    }
}
