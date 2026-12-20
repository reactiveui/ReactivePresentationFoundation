// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Data;

namespace System.Windows.Controls;

/// <summary>Container style, alternation, string format, panel and container lookup members matching the WPF surface.</summary>
public partial class ItemsControl
{
    /// <summary>Identifies the number of alternating item containers.</summary>
    public static readonly DependencyProperty AlternationCountProperty = DependencyProperty.Register(
        nameof(AlternationCount),
        typeof(int),
        typeof(ItemsControl),
        new FrameworkPropertyMetadata(0, OnAlternationCountChanged),
        static value => value is int count && count >= 0);

    /// <summary>Identifies the alternation index assigned to a container.</summary>
    public static readonly DependencyProperty AlternationIndexProperty;

    /// <summary>Identifies the binding group applied to the items.</summary>
    public static readonly DependencyProperty ItemBindingGroupProperty = DependencyProperty.Register(
        nameof(ItemBindingGroup),
        typeof(BindingGroup),
        typeof(ItemsControl),
        new FrameworkPropertyMetadata(null, OnItemBindingGroupChanged));

    /// <summary>Identifies the style applied to item containers.</summary>
    public static readonly DependencyProperty ItemContainerStyleProperty = DependencyProperty.Register(
        nameof(ItemContainerStyle),
        typeof(Style),
        typeof(ItemsControl),
        new FrameworkPropertyMetadata(null, OnItemContainerStyleChanged));

    /// <summary>Identifies the selector of the style applied to item containers.</summary>
    public static readonly DependencyProperty ItemContainerStyleSelectorProperty = DependencyProperty.Register(
        nameof(ItemContainerStyleSelector),
        typeof(StyleSelector),
        typeof(ItemsControl),
        new FrameworkPropertyMetadata(null, OnItemContainerStyleSelectorChanged));

    /// <summary>Identifies the template that creates the panel for the items.</summary>
    public static readonly DependencyProperty ItemsPanelProperty = DependencyProperty.Register(
        nameof(ItemsPanel),
        typeof(ItemsPanelTemplate),
        typeof(ItemsControl),
        new FrameworkPropertyMetadata(CreateDefaultItemsPanel(), OnItemsPanelChanged));

    /// <summary>Identifies the format applied to the displayed items.</summary>
    public static readonly DependencyProperty ItemStringFormatProperty = DependencyProperty.Register(
        nameof(ItemStringFormat),
        typeof(string),
        typeof(ItemsControl),
        new FrameworkPropertyMetadata(null, OnItemStringFormatChanged));

    /// <summary>Authorizes writes of the alternation index.</summary>
    private static readonly DependencyPropertyKey AlternationIndexPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        "AlternationIndex",
        typeof(int),
        typeof(ItemsControl),
        new FrameworkPropertyMetadata(0));

    /// <summary>Remembers the styles this control assigned to its containers.</summary>
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<FrameworkElement, Style> _appliedStyles = [];

    /// <summary>Gets or sets how many alternating containers are used.</summary>
    public int AlternationCount { get => (int)GetValue(AlternationCountProperty)!; set => SetValue(AlternationCountProperty, value); }

    /// <summary>Gets or sets the binding group applied to the items.</summary>
    public BindingGroup? ItemBindingGroup { get => (BindingGroup?)GetValue(ItemBindingGroupProperty); set => SetValue(ItemBindingGroupProperty, value); }

    /// <summary>Gets or sets the style applied to item containers.</summary>
    public Style? ItemContainerStyle { get => (Style?)GetValue(ItemContainerStyleProperty); set => SetValue(ItemContainerStyleProperty, value); }

    /// <summary>Gets or sets the selector of the style applied to item containers.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public StyleSelector? ItemContainerStyleSelector { get => (StyleSelector?)GetValue(ItemContainerStyleSelectorProperty); set => SetValue(ItemContainerStyleSelectorProperty, value); }

    /// <summary>Gets or sets the template that creates the panel for the items.</summary>
    public ItemsPanelTemplate ItemsPanel { get => (ItemsPanelTemplate)GetValue(ItemsPanelProperty)!; set => SetValue(ItemsPanelProperty, value); }

    /// <summary>Gets or sets the format applied to each displayed item.</summary>
    public string? ItemStringFormat { get => (string?)GetValue(ItemStringFormatProperty); set => SetValue(ItemStringFormatProperty, value); }

    /// <summary>Finds the container of an item control that contains an element.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="element">The element inside a container.</param>
    /// <returns>The item container, or null when the element is not inside one.</returns>
    public static DependencyObject? ContainerFromElement(ItemsControl itemsControl, DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(itemsControl);
        ArgumentNullException.ThrowIfNull(element);
        for (DependencyObject? current = element; current is not null && !ReferenceEquals(current, itemsControl); current = ParentOf(current))
        {
            if (ReferenceEquals(ItemsControlFromItemContainer(current), itemsControl))
            {
                return current;
            }
        }

        return null;
    }

    /// <summary>Gets the alternation index of a container.</summary>
    /// <param name="element">The container.</param>
    /// <returns>The index.</returns>
    public static int GetAlternationIndex(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(AlternationIndexProperty)!;
    }

    /// <summary>Gets the items control that owns an item container.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The owning items control, or null.</returns>
    public static ItemsControl? ItemsControlFromItemContainer(DependencyObject container)
    {
        ArgumentNullException.ThrowIfNull(container);
        if (container is not UIElement and not ContentElement)
        {
            return null;
        }

        if (LogicalTreeHelper.GetParent(container) is ItemsControl logical)
        {
            return logical.IsItemItsOwnContainer(container) || logical.IsGeneratedContainer(container) ? logical : null;
        }

        return container is Visual visual && VisualTreeHelper.GetParent(visual) is Panel { IsItemsHost: true } panel ? GetItemsOwner(panel) : null;
    }

    /// <summary>Finds the container of this control that contains an element.</summary>
    /// <param name="element">The element inside a container.</param>
    /// <returns>The item container, or null.</returns>
    public DependencyObject? ContainerFromElement(DependencyObject element) => ContainerFromElement(this, element);

    /// <summary>Determines whether an item is its own container.</summary>
    /// <param name="item">The item.</param>
    /// <returns>Whether the item is its own container.</returns>
    public bool IsItemItsOwnContainer(object item) => IsItemItsOwnContainerOverride(item);

    /// <summary>Reports whether the group styles need serialization.</summary>
    /// <returns>Whether any group style is defined.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeGroupStyle() => GroupStyle.Count > 0;

    /// <summary>Gives a container its own binding group, a copy of <see cref="ItemBindingGroup"/>, unless it has a binding group of its own.</summary>
    /// <param name="element">The container.</param>
    internal void ApplyItemBindingGroup(DependencyObject element)
    {
        if (ItemBindingGroup is not { } master || element.ReadLocalValue(FrameworkElement.BindingGroupProperty) != DependencyProperty.UnsetValue)
        {
            return;
        }

        element.SetValue(FrameworkElement.BindingGroupProperty, new BindingGroup(master));
    }

    /// <summary>Lets an owner react to a new item binding group without widening the public surface.</summary>
    /// <param name="newGroup">The new group.</param>
    internal virtual void OnItemBindingGroupReplaced(BindingGroup newGroup)
    {
    }

    /// <summary>Responds to a change of the alternation count.</summary>
    /// <param name="oldAlternationCount">The previous count.</param>
    /// <param name="newAlternationCount">The new count.</param>
    protected virtual void OnAlternationCountChanged(int oldAlternationCount, int newAlternationCount) => InvalidateItemContainers();

    /// <summary>Responds to a change of the display member path.</summary>
    /// <param name="oldDisplayMemberPath">The previous path.</param>
    /// <param name="newDisplayMemberPath">The new path.</param>
    protected virtual void OnDisplayMemberPathChanged(string oldDisplayMemberPath, string newDisplayMemberPath)
    {
    }

    /// <summary>Responds to a change of the group style selector.</summary>
    /// <param name="oldGroupStyleSelector">The previous selector.</param>
    /// <param name="newGroupStyleSelector">The new selector.</param>
    protected virtual void OnGroupStyleSelectorChanged(GroupStyleSelector oldGroupStyleSelector, GroupStyleSelector newGroupStyleSelector)
    {
    }

    /// <summary>Responds to a change of the item binding group.</summary>
    /// <param name="oldItemBindingGroup">The previous group.</param>
    /// <param name="newItemBindingGroup">The new group.</param>
    protected virtual void OnItemBindingGroupChanged(BindingGroup oldItemBindingGroup, BindingGroup newItemBindingGroup)
    {
    }

    /// <summary>Responds to a change of the item container style.</summary>
    /// <param name="oldItemContainerStyle">The previous style.</param>
    /// <param name="newItemContainerStyle">The new style.</param>
    protected virtual void OnItemContainerStyleChanged(Style oldItemContainerStyle, Style newItemContainerStyle) => InvalidateItemContainers();

    /// <summary>Responds to a change of the item container style selector.</summary>
    /// <param name="oldItemContainerStyleSelector">The previous selector.</param>
    /// <param name="newItemContainerStyleSelector">The new selector.</param>
    protected virtual void OnItemContainerStyleSelectorChanged(StyleSelector oldItemContainerStyleSelector, StyleSelector newItemContainerStyleSelector) => InvalidateItemContainers();

    /// <summary>Responds to a change of the items panel.</summary>
    /// <param name="oldItemsPanel">The previous template.</param>
    /// <param name="newItemsPanel">The new template.</param>
    protected virtual void OnItemsPanelChanged(ItemsPanelTemplate oldItemsPanel, ItemsPanelTemplate newItemsPanel)
    {
    }

    /// <summary>Responds to a change of the item string format.</summary>
    /// <param name="oldItemStringFormat">The previous format.</param>
    /// <param name="newItemStringFormat">The new format.</param>
    protected virtual void OnItemStringFormatChanged(string oldItemStringFormat, string newItemStringFormat) => InvalidateItemContainers();

    /// <summary>Responds to a change of the item template.</summary>
    /// <param name="oldItemTemplate">The previous template.</param>
    /// <param name="newItemTemplate">The new template.</param>
    protected virtual void OnItemTemplateChanged(DataTemplate oldItemTemplate, DataTemplate newItemTemplate)
    {
    }

    /// <summary>Responds to a change of the item template selector.</summary>
    /// <param name="oldItemTemplateSelector">The previous selector.</param>
    /// <param name="newItemTemplateSelector">The new selector.</param>
    protected virtual void OnItemTemplateSelectorChanged(DataTemplateSelector oldItemTemplateSelector, DataTemplateSelector newItemTemplateSelector)
    {
    }

    /// <summary>Determines whether the item container style is applied to a container.</summary>
    /// <param name="container">The container.</param>
    /// <param name="item">The represented item.</param>
    /// <returns>Whether the style should be applied.</returns>
    protected virtual bool ShouldApplyItemContainerStyle(DependencyObject container, object item) => true;

    /// <summary>Gets the logical parent, falling back to the visual parent.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The parent, or null.</returns>
    private static DependencyObject? ParentOf(DependencyObject element) =>
        LogicalTreeHelper.GetParent(element) ?? (element is Visual visual ? VisualTreeHelper.GetParent(visual) : null);

    /// <summary>Creates the sealed default panel template.</summary>
    /// <returns>A template whose root is a stack panel.</returns>
    private static ItemsPanelTemplate CreateDefaultItemsPanel()
    {
        var template = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(StackPanel)));
        template.Seal();
        return template;
    }

    /// <summary>Forwards an alternation count change to the owner.</summary>
    /// <param name="d">The items control.</param>
    /// <param name="e">The change.</param>
    private static void OnAlternationCountChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ItemsControl)d).OnAlternationCountChanged((int)e.OldValue!, (int)e.NewValue!);

    /// <summary>Forwards an item binding group change to the owner.</summary>
    /// <param name="d">The items control.</param>
    /// <param name="e">The change.</param>
    private static void OnItemBindingGroupChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ForwardItemBindingGroupChanged((ItemsControl)d, (BindingGroup)e.OldValue!, (BindingGroup)e.NewValue!);

    /// <summary>Raises the protected change method and then the internal hook.</summary>
    /// <param name="owner">The items control.</param>
    /// <param name="oldGroup">The previous group.</param>
    /// <param name="newGroup">The new group.</param>
    private static void ForwardItemBindingGroupChanged(ItemsControl owner, BindingGroup oldGroup, BindingGroup newGroup)
    {
        owner.OnItemBindingGroupChanged(oldGroup, newGroup);
        owner.OnItemBindingGroupReplaced(newGroup);
    }

    /// <summary>Forwards an item container style change to the owner.</summary>
    /// <param name="d">The items control.</param>
    /// <param name="e">The change.</param>
    private static void OnItemContainerStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ItemsControl)d).OnItemContainerStyleChanged((Style)e.OldValue!, (Style)e.NewValue!);

    /// <summary>Forwards an item container style selector change to the owner.</summary>
    /// <param name="d">The items control.</param>
    /// <param name="e">The change.</param>
    private static void OnItemContainerStyleSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ItemsControl)d).OnItemContainerStyleSelectorChanged((StyleSelector)e.OldValue!, (StyleSelector)e.NewValue!);

    /// <summary>Forwards an items panel change to the owner.</summary>
    /// <param name="d">The items control.</param>
    /// <param name="e">The change.</param>
    private static void OnItemsPanelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (ItemsControl)d;
        control.UpdateItemsHost();
        control.OnItemsPanelChanged((ItemsPanelTemplate)e.OldValue!, (ItemsPanelTemplate)e.NewValue!);
    }

    /// <summary>Forwards an item string format change to the owner.</summary>
    /// <param name="d">The items control.</param>
    /// <param name="e">The change.</param>
    private static void OnItemStringFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ItemsControl)d).OnItemStringFormatChanged((string)e.OldValue!, (string)e.NewValue!);

    /// <summary>Raises the typed change notification for a parity property.</summary>
    /// <param name="e">The property change.</param>
    private void RaiseParityChanged(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == DisplayMemberPathProperty)
        {
            OnDisplayMemberPathChanged((string?)e.OldValue ?? string.Empty, (string?)e.NewValue ?? string.Empty);
            return;
        }

        if (e.Property == ItemTemplateProperty)
        {
            OnItemTemplateChanged((DataTemplate)e.OldValue!, (DataTemplate)e.NewValue!);
            return;
        }

        if (e.Property == ItemTemplateSelectorProperty)
        {
            OnItemTemplateSelectorChanged((DataTemplateSelector)e.OldValue!, (DataTemplateSelector)e.NewValue!);
            return;
        }

        if (e.Property != GroupStyleSelectorProperty)
        {
            return;
        }

        OnGroupStyleSelectorChanged((GroupStyleSelector)e.OldValue!, (GroupStyleSelector)e.NewValue!);
    }

    /// <summary>Applies the container style, alternation index and string format to a container.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The represented item.</param>
    private void ApplyContainerPresentation(DependencyObject element, object item)
    {
        ApplyAlternation(element, item);
        ApplyContainerStyle(element, item);
        ApplyItemBindingGroup(element);
        if (ReferenceEquals(element, item) || element is HeaderedContentControl || ItemStringFormat is not { } format)
        {
            return;
        }

        if (element is ContentControl { ContentStringFormat: null } content)
        {
            content.SetCurrentValue(ContentControl.ContentStringFormatProperty, format);
        }
        else if (element is ContentPresenter { ContentStringFormat: null } presenter)
        {
            presenter.SetCurrentValue(ContentPresenter.ContentStringFormatProperty, format);
        }
    }

    /// <summary>Assigns the alternation index to a container.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The represented item.</param>
    private void ApplyAlternation(DependencyObject element, object item)
    {
        var count = AlternationCount;
        if (count <= 0)
        {
            element.ClearValue(AlternationIndexPropertyKey);
            return;
        }

        var index = element is UIElement ui ? RelativeSourceIndexFromContainer(ui) : -1;
        element.SetValue(AlternationIndexPropertyKey, Math.Max(0, index < 0 ? Items.IndexOf(item) : index) % count);
    }

    /// <summary>Applies the item container style when the container has no local style.</summary>
    /// <param name="element">The container.</param>
    /// <param name="item">The represented item.</param>
    private void ApplyContainerStyle(DependencyObject element, object item)
    {
        if (element is not FrameworkElement fe || !ShouldApplyItemContainerStyle(element, item))
        {
            return;
        }

        var ours = _appliedStyles.TryGetValue(fe, out var applied) && ReferenceEquals(applied, fe.ReadLocalValue(StyleProperty));
        if (!ours && fe.ReadLocalValue(StyleProperty) != DependencyProperty.UnsetValue)
        {
            return;
        }

        var style = ItemContainerStyle ?? ItemContainerStyleSelector?.SelectStyle(item, element);
        if (style is null)
        {
            if (ours)
            {
                fe.ClearValue(StyleProperty);
                _ = _appliedStyles.Remove(fe);
            }

            return;
        }

        fe.Style = style;
        _appliedStyles.AddOrUpdate(fe, style);
    }

    /// <summary>Reports whether the control realized a container.</summary>
    /// <param name="container">The candidate container.</param>
    /// <returns>Whether the container was generated by this control.</returns>
    private bool IsGeneratedContainer(DependencyObject container) =>
        container is UIElement element && RelativeSourceIndexFromContainer(element) >= 0;
}
