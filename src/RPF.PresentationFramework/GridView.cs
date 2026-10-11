// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Automation.Peers;
using System.Windows.Markup;

namespace System.Windows.Controls;

/// <summary>Represents a view mode that displays data items in columns for a <see cref="ListView"/>.</summary>
/// <remarks>
/// A <see cref="GridViewHeaderRowPresenter"/> is displayed above the rows, and every row is a <see cref="GridViewRowPresenter"/> that shares the column widths.
/// The column header context menu is shared by every column header through <see cref="ColumnHeaderContextMenu"/>.
/// </remarks>
[ContentProperty(nameof(Columns))]
[StyleTypedProperty(Property = nameof(ColumnHeaderContainerStyle), StyleTargetType = typeof(GridViewColumnHeader))]
public class GridView : ViewBase, IAddChild
{
    /// <summary>Identifies the ColumnCollection attached dependency property.</summary>
    public static readonly DependencyProperty ColumnCollectionProperty = DependencyProperty.RegisterAttached(
        "ColumnCollection",
        typeof(GridViewColumnCollection),
        typeof(GridView),
        new(null));

    /// <summary>Identifies the <see cref="ColumnHeaderContainerStyle"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderContainerStyleProperty = DependencyProperty.Register(
        nameof(ColumnHeaderContainerStyle),
        typeof(Style),
        typeof(GridView),
        new(null));

    /// <summary>Identifies the <see cref="ColumnHeaderTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderTemplateProperty = DependencyProperty.Register(
        nameof(ColumnHeaderTemplate),
        typeof(DataTemplate),
        typeof(GridView),
        new(null));

    /// <summary>Identifies the <see cref="ColumnHeaderTemplateSelector"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderTemplateSelectorProperty = DependencyProperty.Register(
        nameof(ColumnHeaderTemplateSelector),
        typeof(DataTemplateSelector),
        typeof(GridView),
        new(null));

    /// <summary>Identifies the <see cref="ColumnHeaderStringFormat"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderStringFormatProperty = DependencyProperty.Register(
        nameof(ColumnHeaderStringFormat),
        typeof(string),
        typeof(GridView),
        new(null));

    /// <summary>Identifies the <see cref="AllowsColumnReorder"/> dependency property.</summary>
    public static readonly DependencyProperty AllowsColumnReorderProperty = DependencyProperty.Register(
        nameof(AllowsColumnReorder),
        typeof(bool),
        typeof(GridView),
        new(true));

    /// <summary>Identifies the <see cref="ColumnHeaderContextMenu"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderContextMenuProperty = DependencyProperty.Register(
        nameof(ColumnHeaderContextMenu),
        typeof(ContextMenu),
        typeof(GridView),
        new(null));

    /// <summary>Identifies the <see cref="ColumnHeaderToolTip"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderToolTipProperty = DependencyProperty.Register(
        nameof(ColumnHeaderToolTip),
        typeof(object),
        typeof(GridView),
        new(null));

    /// <summary>Stores the columns of the view.</summary>
    private GridViewColumnCollection? _columns;

    /// <summary>Gets the key of the style of a <see cref="ListView"/> that uses a <see cref="GridView"/>.</summary>
    public static ResourceKey GridViewStyleKey { get; } = new GridViewResourceKey(nameof(GridViewStyleKey));

    /// <summary>Gets the key of the style of the scroll viewer of a <see cref="GridView"/>.</summary>
    public static ResourceKey GridViewScrollViewerStyleKey { get; } = new GridViewResourceKey(nameof(GridViewScrollViewerStyleKey));

    /// <summary>Gets the key of the style of the item containers of a <see cref="GridView"/>.</summary>
    public static ResourceKey GridViewItemContainerStyleKey { get; } = new GridViewResourceKey(nameof(GridViewItemContainerStyleKey));

    /// <summary>Gets the collection of columns of the view.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public GridViewColumnCollection Columns => _columns ??= new() { InViewMode = true, Owner = this };

    /// <summary>Gets or sets the style applied to the column headers.</summary>
    public Style? ColumnHeaderContainerStyle { get => (Style?)GetValue(ColumnHeaderContainerStyleProperty); set => SetValue(ColumnHeaderContainerStyleProperty, value); }

    /// <summary>Gets or sets the template applied to the content of the column headers.</summary>
    public DataTemplate? ColumnHeaderTemplate { get => (DataTemplate?)GetValue(ColumnHeaderTemplateProperty); set => SetValue(ColumnHeaderTemplateProperty, value); }

    /// <summary>Gets or sets the selector that picks the template of the column headers.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplateSelector? ColumnHeaderTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(ColumnHeaderTemplateSelectorProperty);
        set => SetValue(ColumnHeaderTemplateSelectorProperty, value);
    }

    /// <summary>Gets or sets a composite string that specifies how to format a string column header.</summary>
    public string? ColumnHeaderStringFormat { get => (string?)GetValue(ColumnHeaderStringFormatProperty); set => SetValue(ColumnHeaderStringFormatProperty, value); }

    /// <summary>Gets or sets a value indicating whether columns can be reordered by dragging a header.</summary>
    public bool AllowsColumnReorder { get => (bool)GetValue(AllowsColumnReorderProperty)!; set => SetValue(AllowsColumnReorderProperty, value); }

    /// <summary>Gets or sets the context menu of the column headers.</summary>
    public ContextMenu? ColumnHeaderContextMenu { get => (ContextMenu?)GetValue(ColumnHeaderContextMenuProperty); set => SetValue(ColumnHeaderContextMenuProperty, value); }

    /// <summary>Gets or sets the content of the tooltip of the column headers.</summary>
    public object? ColumnHeaderToolTip { get => GetValue(ColumnHeaderToolTipProperty); set => SetValue(ColumnHeaderToolTipProperty, value); }

    /// <summary>Gets or sets the presenter of the column headers, which sets itself when the template of the list view shows it.</summary>
    internal GridViewHeaderRowPresenter? HeaderRowPresenter { get; set; }

    /// <inheritdoc/>
    protected internal override object DefaultStyleKey => GridViewStyleKey;

    /// <inheritdoc/>
    protected internal override object ItemContainerDefaultStyleKey => GridViewItemContainerStyleKey;

    /// <summary>Gets the collection of columns attached to an item container.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>The column collection.</returns>
    public static GridViewColumnCollection? GetColumnCollection(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (GridViewColumnCollection?)element.GetValue(ColumnCollectionProperty);
    }

    /// <summary>Attaches a collection of columns to an item container.</summary>
    /// <param name="element">The element to write.</param>
    /// <param name="collection">The column collection.</param>
    public static void SetColumnCollection(DependencyObject element, GridViewColumnCollection? collection)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ColumnCollectionProperty, collection);
    }

    /// <summary>Gets a value indicating whether the attached column collection of an item differs from the one of its view.</summary>
    /// <param name="obj">The item container.</param>
    /// <returns>True when the value must be persisted.</returns>
    public static bool ShouldSerializeColumnCollection(DependencyObject obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        return obj is ListViewItem { Owner: ListView { View: GridView view } } item && !ReferenceEquals(view.Columns, GetColumnCollection(item));
    }

    /// <inheritdoc/>
    public override string ToString() => $"{GetType()}: Columns.Count:{Columns.Count}";

    /// <inheritdoc/>
    void IAddChild.AddChild(object value) => AddChild(value);

    /// <inheritdoc/>
    void IAddChild.AddText(string text) => AddText(text);

    /// <inheritdoc/>
    protected internal override void PrepareItem(ListViewItem item)
    {
        base.PrepareItem(item);
        SetColumnCollection(item, Columns);
    }

    /// <inheritdoc/>
    protected internal override void ClearItem(ListViewItem item)
    {
        item.ClearValue(ColumnCollectionProperty);
        base.ClearItem(item);
    }

    /// <inheritdoc/>
    protected internal override IViewAutomationPeer? GetAutomationPeer(ListView parent) => new GridViewAutomationPeer(this, parent);

    /// <summary>Adds a column to the view.</summary>
    /// <param name="column">The column to add.</param>
    protected virtual void AddChild(object column)
    {
        var item = column as GridViewColumn ?? throw new InvalidOperationException("A GridView can only contain GridViewColumn objects.");
        Columns.Add(item);
    }

    /// <summary>Adds text to the view; only whitespace is accepted.</summary>
    /// <param name="text">The text to add.</param>
    protected virtual void AddText(string text) => AddChild(text);

    /// <summary>Identifies a style of a <see cref="GridView"/>.</summary>
    private sealed class GridViewResourceKey : ResourceKey
    {
        /// <summary>Stores the name of the key.</summary>
        private readonly string _name;

        /// <summary>Initializes a new instance of the <see cref="GridViewResourceKey"/> class.</summary>
        /// <param name="name">The name of the key.</param>
        internal GridViewResourceKey(string name) => _name = name;

        /// <inheritdoc/>
        public override Assembly Assembly => typeof(GridView).Assembly;

        /// <inheritdoc/>
        public override string ToString() => _name;
    }
}
