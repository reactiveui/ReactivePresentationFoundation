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
        new(null, static (d, e) => ((GridView)d).Forward(GridViewHeaderRowPresenter.ColumnHeaderContainerStyleProperty, e.NewValue)));

    /// <summary>Identifies the <see cref="ColumnHeaderTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderTemplateProperty = DependencyProperty.Register(
        nameof(ColumnHeaderTemplate),
        typeof(DataTemplate),
        typeof(GridView),
        new(null, static (d, e) => ((GridView)d).Forward(GridViewHeaderRowPresenter.ColumnHeaderTemplateProperty, e.NewValue)));

    /// <summary>Identifies the <see cref="ColumnHeaderTemplateSelector"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderTemplateSelectorProperty = DependencyProperty.Register(
        nameof(ColumnHeaderTemplateSelector),
        typeof(DataTemplateSelector),
        typeof(GridView),
        new(null, static (d, e) => ((GridView)d).Forward(GridViewHeaderRowPresenter.ColumnHeaderTemplateSelectorProperty, e.NewValue)));

    /// <summary>Identifies the <see cref="ColumnHeaderStringFormat"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderStringFormatProperty = DependencyProperty.Register(
        nameof(ColumnHeaderStringFormat),
        typeof(string),
        typeof(GridView),
        new(null, static (d, e) => ((GridView)d).Forward(GridViewHeaderRowPresenter.ColumnHeaderStringFormatProperty, e.NewValue)));

    /// <summary>Identifies the <see cref="AllowsColumnReorder"/> dependency property.</summary>
    public static readonly DependencyProperty AllowsColumnReorderProperty = DependencyProperty.Register(
        nameof(AllowsColumnReorder),
        typeof(bool),
        typeof(GridView),
        new(true, static (d, e) => ((GridView)d).Forward(GridViewHeaderRowPresenter.AllowsColumnReorderProperty, e.NewValue)));

    /// <summary>Identifies the <see cref="ColumnHeaderContextMenu"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderContextMenuProperty = DependencyProperty.Register(
        nameof(ColumnHeaderContextMenu),
        typeof(ContextMenu),
        typeof(GridView),
        new(null, static (d, e) => ((GridView)d).Forward(GridViewHeaderRowPresenter.ColumnHeaderContextMenuProperty, e.NewValue)));

    /// <summary>Identifies the <see cref="ColumnHeaderToolTip"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderToolTipProperty = DependencyProperty.Register(
        nameof(ColumnHeaderToolTip),
        typeof(object),
        typeof(GridView),
        new(null, static (d, e) => ((GridView)d).Forward(GridViewHeaderRowPresenter.ColumnHeaderToolTipProperty, e.NewValue)));

    /// <summary>Stores the columns of the view.</summary>
    private GridViewColumnCollection? _columns;

    /// <summary>Stores the template that creates the row presenter of an item.</summary>
    private DataTemplate? _rowTemplate;

    /// <summary>Gets the key of the style of a <see cref="ListView"/> that uses a <see cref="GridView"/>.</summary>
    public static ResourceKey GridViewStyleKey { get; } = new GridViewResourceKey(nameof(GridViewStyleKey));

    /// <summary>Gets the key of the style of the scroll viewer of a <see cref="GridView"/>.</summary>
    public static ResourceKey GridViewScrollViewerStyleKey { get; } = new GridViewResourceKey(nameof(GridViewScrollViewerStyleKey));

    /// <summary>Gets the key of the style of the item containers of a <see cref="GridView"/>.</summary>
    public static ResourceKey GridViewItemContainerStyleKey { get; } = new GridViewResourceKey(nameof(GridViewItemContainerStyleKey));

    /// <summary>Gets the collection of columns of the view.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public GridViewColumnCollection Columns => _columns ??= new() { Owner = this };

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

    /// <summary>Gets the presenter of the column headers, or null while no <see cref="ListView"/> shows it.</summary>
    internal GridViewHeaderRowPresenter? HeaderRowPresenter { get; private set; }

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

    /// <summary>Gets the presenter of the column headers and creates it on first use.</summary>
    /// <returns>The header row presenter.</returns>
    internal GridViewHeaderRowPresenter EnsureHeaderRowPresenter()
    {
        if (HeaderRowPresenter is { } existing)
        {
            return existing;
        }

        var presenter = new GridViewHeaderRowPresenter
        {
            Columns = Columns,
            ColumnHeaderContainerStyle = ColumnHeaderContainerStyle,
            ColumnHeaderTemplate = ColumnHeaderTemplate,
            ColumnHeaderTemplateSelector = ColumnHeaderTemplateSelector,
            ColumnHeaderStringFormat = ColumnHeaderStringFormat,
            AllowsColumnReorder = AllowsColumnReorder,
            ColumnHeaderContextMenu = ColumnHeaderContextMenu,
            ColumnHeaderToolTip = ColumnHeaderToolTip,
        };
        HeaderRowPresenter = presenter;
        return presenter;
    }

    /// <summary>Releases the presenter of the column headers.</summary>
    internal void ReleaseHeaderRowPresenter() => HeaderRowPresenter = null;

    /// <inheritdoc/>
    protected internal override void PrepareItem(ListViewItem item)
    {
        base.PrepareItem(item);
        SetColumnCollection(item, Columns);
        item.ContentTemplate = _rowTemplate ??= new() { Factory = CreateRow };
    }

    /// <inheritdoc/>
    protected internal override void ClearItem(ListViewItem item)
    {
        item.ClearValue(ColumnCollectionProperty);
        if (ReferenceEquals(item.ContentTemplate, _rowTemplate))
        {
            item.ClearValue(ContentControl.ContentTemplateProperty);
        }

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

    /// <summary>Creates the row presenter of an item.</summary>
    /// <param name="item">The data item.</param>
    /// <returns>The row presenter.</returns>
    private GridViewRowPresenter CreateRow(object item) => new() { Content = item, Columns = Columns };

    /// <summary>Copies a changed value to the header row presenter.</summary>
    /// <param name="property">The presenter property.</param>
    /// <param name="value">The new value.</param>
    private void Forward(DependencyProperty property, object? value) => HeaderRowPresenter?.SetValue(property, value);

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
