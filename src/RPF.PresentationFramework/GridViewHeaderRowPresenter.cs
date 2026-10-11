// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/GridViewHeaderRowPresenter.cs.
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Presents the column headers of a <see cref="GridView"/>.</summary>
/// <remarks>
/// The children of the presenter are, in visual order, the padding header that fills the width after the last column, the headers of the columns from the last to the first,
/// the indicator that marks where a dragged header will drop, and the floating header that follows the pointer while a header is dragged. When
/// <see cref="AllowsColumnReorder"/> is true, pressing a header and moving the pointer more than four device independent pixels drags it; releasing moves the column to the
/// position of the indicator, and Escape cancels the drag. The floating header is always a <see cref="GridViewColumnHeader"/>, also when the dragged header is of a derived type.
/// </remarks>
[StyleTypedProperty(Property = nameof(ColumnHeaderContainerStyle), StyleTargetType = typeof(GridViewColumnHeader))]
public partial class GridViewHeaderRowPresenter : GridViewRowPresenterBase
{
    /// <summary>Identifies the <see cref="ColumnHeaderContainerStyle"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderContainerStyleProperty = GridView.ColumnHeaderContainerStyleProperty.AddOwner(
        typeof(GridViewHeaderRowPresenter),
        new FrameworkPropertyMetadata(null, OnPresenterPropertyChanged));

    /// <summary>Identifies the <see cref="ColumnHeaderTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderTemplateProperty = GridView.ColumnHeaderTemplateProperty.AddOwner(
        typeof(GridViewHeaderRowPresenter),
        new FrameworkPropertyMetadata(null, OnPresenterPropertyChanged));

    /// <summary>Identifies the <see cref="ColumnHeaderTemplateSelector"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderTemplateSelectorProperty = GridView.ColumnHeaderTemplateSelectorProperty.AddOwner(
        typeof(GridViewHeaderRowPresenter),
        new FrameworkPropertyMetadata(null, OnPresenterPropertyChanged));

    /// <summary>Identifies the <see cref="ColumnHeaderStringFormat"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderStringFormatProperty = GridView.ColumnHeaderStringFormatProperty.AddOwner(
        typeof(GridViewHeaderRowPresenter),
        new FrameworkPropertyMetadata(null, OnPresenterPropertyChanged));

    /// <summary>Identifies the <see cref="AllowsColumnReorder"/> dependency property.</summary>
    public static readonly DependencyProperty AllowsColumnReorderProperty = GridView.AllowsColumnReorderProperty.AddOwner(typeof(GridViewHeaderRowPresenter));

    /// <summary>Identifies the <see cref="ColumnHeaderContextMenu"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderContextMenuProperty = GridView.ColumnHeaderContextMenuProperty.AddOwner(
        typeof(GridViewHeaderRowPresenter),
        new FrameworkPropertyMetadata(null, OnPresenterPropertyChanged));

    /// <summary>Identifies the <see cref="ColumnHeaderToolTip"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnHeaderToolTipProperty = GridView.ColumnHeaderToolTipProperty.AddOwner(
        typeof(GridViewHeaderRowPresenter),
        new FrameworkPropertyMetadata(null, OnPresenterPropertyChanged));

    /// <summary>Stores the number of children that follow the column headers: the padding header, the indicator and the floating header.</summary>
    private const int SpecialChildren = 3;

    /// <summary>Stores the index of the first property of the list that the padding header does not take.</summary>
    private const int FirstPropertyOfTheContent = 1;

    /// <summary>Stores the properties of the grid view, in the order of <see cref="ColumnProperties"/> and <see cref="HeaderProperties"/>.</summary>
    private static readonly DependencyProperty[] ViewProperties =
    [
        ColumnHeaderContainerStyleProperty,
        ColumnHeaderTemplateProperty,
        ColumnHeaderTemplateSelectorProperty,
        ColumnHeaderStringFormatProperty,
        ColumnHeaderContextMenuProperty,
        ColumnHeaderToolTipProperty,
    ];

    /// <summary>Stores the properties of the columns that correspond to <see cref="ViewProperties"/>, with null where a column has none.</summary>
    private static readonly DependencyProperty?[] ColumnProperties =
    [
        GridViewColumn.HeaderContainerStyleProperty,
        GridViewColumn.HeaderTemplateProperty,
        GridViewColumn.HeaderTemplateSelectorProperty,
        GridViewColumn.HeaderStringFormatProperty,
        null,
        null,
    ];

    /// <summary>Stores the properties of the headers that correspond to <see cref="ViewProperties"/>.</summary>
    private static readonly DependencyProperty[] HeaderProperties =
    [
        StyleProperty,
        ContentControl.ContentTemplateProperty,
        ContentControl.ContentTemplateSelectorProperty,
        ContentControl.ContentStringFormatProperty,
        ContextMenuProperty,
        ToolTipProperty,
    ];

    /// <summary>Stores the header that fills the width after the last column.</summary>
    private GridViewColumnHeader? _paddingHeader;

    /// <summary>Stores the columns' headers in the order of the columns, valid while <see cref="_columnHeadersValid"/>.</summary>
    private List<GridViewColumnHeader>? _columnHeaders;

    /// <summary>Stores whether <see cref="_columnHeaders"/> is up to date.</summary>
    private bool _columnHeadersValid;

    /// <summary>Stores whether the columns changed or the headers were created since they were last arranged.</summary>
    private bool _isColumnChangedOrCreated;

    /// <summary>Stores whether the handler of the layout update is attached.</summary>
    private bool _layoutUpdatedHooked;

    /// <summary>Gets or sets the style applied to generated column headers.</summary>
    public Style? ColumnHeaderContainerStyle { get => (Style?)GetValue(ColumnHeaderContainerStyleProperty); set => SetValue(ColumnHeaderContainerStyleProperty, value); }

    /// <summary>Gets or sets the template applied to the content of generated column headers.</summary>
    public DataTemplate? ColumnHeaderTemplate { get => (DataTemplate?)GetValue(ColumnHeaderTemplateProperty); set => SetValue(ColumnHeaderTemplateProperty, value); }

    /// <summary>Gets or sets the selector that picks the template of generated column headers.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplateSelector? ColumnHeaderTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(ColumnHeaderTemplateSelectorProperty);
        set => SetValue(ColumnHeaderTemplateSelectorProperty, value);
    }

    /// <summary>Gets or sets the format applied to a string header.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? ColumnHeaderStringFormat { get => (string?)GetValue(ColumnHeaderStringFormatProperty); set => SetValue(ColumnHeaderStringFormatProperty, value); }

    /// <summary>Gets or sets a value indicating whether columns can be reordered.</summary>
    public bool AllowsColumnReorder { get => (bool)GetValue(AllowsColumnReorderProperty)!; set => SetValue(AllowsColumnReorderProperty, value); }

    /// <summary>Gets or sets the context menu of generated column headers.</summary>
    public ContextMenu? ColumnHeaderContextMenu { get => (ContextMenu?)GetValue(ColumnHeaderContextMenuProperty); set => SetValue(ColumnHeaderContextMenuProperty, value); }

    /// <summary>Gets or sets the tooltip of generated column headers.</summary>
    public object? ColumnHeaderToolTip { get => GetValue(ColumnHeaderToolTipProperty); set => SetValue(ColumnHeaderToolTipProperty, value); }

    /// <summary>Gets the column headers in column order, excluding the padding header, the indicator and the floating header.</summary>
    internal List<GridViewColumnHeader> ActualColumnHeaders
    {
        get
        {
            OnPreApplyTemplate();
            if (_columnHeaders is null || !_columnHeadersValid)
            {
                _columnHeaders = CollectColumnHeaders();
                _columnHeadersValid = true;
            }

            return _columnHeaders;
        }
    }

    /// <summary>Makes the items control that shows the presenter take the keyboard focus, as a press on a header does.</summary>
    internal void MakeParentItemsControlGotFocus()
    {
        if (_itemsControl?.IsKeyboardFocusWithin != false)
        {
            return;
        }

        // The focus goes to the item that was acted on last, as in WPF, when the items control is a list box that has one.
        if (_itemsControl is ListBox { LastActionItem: { } lastAction })
        {
            _ = lastAction.Focus();
            return;
        }

        _ = _itemsControl.Focus();
    }

    /// <summary>Applies the value of a column or of the presenter to a header again, after the application cleared the property of a header it supplied.</summary>
    /// <param name="header">The header.</param>
    /// <param name="property">The property of the header.</param>
    internal void UpdateHeaderProperty(GridViewColumnHeader header, DependencyProperty property)
    {
        GetMatchingDependencyProperties(property, out var viewProperty, out var columnProperty, out var headerProperty);
        if (viewProperty is null || headerProperty is null)
        {
            return;
        }

        UpdateHeaderProperty(header, headerProperty, columnProperty, viewProperty);
    }

    /// <inheritdoc/>
    internal override void OnPreApplyTemplate()
    {
        if (!NeedUpdateVisualTree)
        {
            return;
        }

        RenewEvents();
        var children = InternalChildren;
        if (children.Count == 0)
        {
            AddPaddingColumnHeader();
            AddIndicator();
            AddFloatingHeader(null);
        }
        else if (children.Count > SpecialChildren)
        {
            RemoveHeaders(children.Count - SpecialChildren);
        }

        UpdatePaddingHeader(_paddingHeader!);
        if (Columns is { } columns)
        {
            for (var columnIndex = columns.Count - 1; columnIndex >= 0; columnIndex--)
            {
                _ = CreateAndInsertHeader(columns[columnIndex], columns.Count - columnIndex);
            }
        }

        BuildHeaderLinks();
        NeedUpdateVisualTree = false;
        _isColumnChangedOrCreated = true;
    }

    /// <inheritdoc/>
    internal override void OnColumnPropertyChanged(GridViewColumn column, string? propertyName)
    {
        if (column.ActualIndex < 0 || FindHeaderByColumn(column) is not { } header)
        {
            return;
        }

        if (propertyName is nameof(GridViewColumn.Width) or nameof(GridViewColumn.ActualWidth))
        {
            InvalidateMeasure();
            return;
        }

        if (propertyName == nameof(GridViewColumn.Header))
        {
            OnColumnHeaderChanged(column, header);
            return;
        }

        if (GetColumnPropertyFromName(propertyName) is not { } columnProperty)
        {
            return;
        }

        UpdateHeaderProperty(header, columnProperty);
    }

    /// <inheritdoc/>
    internal override void OnColumnCollectionChanged(GridViewColumnCollectionChangedEventArgs e)
    {
        base.OnColumnCollectionChanged(e);
        ApplyCollectionChange(e);

        BuildHeaderLinks();
        _isColumnChangedOrCreated = true;
        InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        OnPreApplyTemplate();
        var children = InternalChildren;
        var maxHeight = 0.0;
        var accumulatedWidth = 0.0;
        var constraintHeight = availableSize.Height;
        var desiredWidthListEnsured = false;
        if (Columns is { } columns)
        {
            for (var i = 0; i < columns.Count; i++)
            {
                var child = children[GetVisualIndex(i)];
                var childConstraintWidth = Math.Max(0.0, availableSize.Width - accumulatedWidth);
                var column = columns[i];
                if (column.State == ColumnMeasureState.Init)
                {
                    if (!desiredWidthListEnsured)
                    {
                        EnsureDesiredWidthList();
                        HookLayoutUpdated();
                        desiredWidthListEnsured = true;
                    }

                    child.Measure(new(childConstraintWidth, constraintHeight));
                    DesiredWidthList![column.ActualIndex] = column.EnsureWidth(child.DesiredSize.Width);
                    accumulatedWidth += column.DesiredWidth;
                }
                else
                {
                    var width = column.State == ColumnMeasureState.SpecificWidth ? column.Width : column.DesiredWidth;
                    child.Measure(new(Math.Min(childConstraintWidth, width), constraintHeight));
                    accumulatedWidth += width;
                }

                maxHeight = Math.Max(maxHeight, child.DesiredSize.Height);
            }
        }

        _paddingHeader!.Measure(new(0.0, constraintHeight));
        maxHeight = Math.Max(maxHeight, _paddingHeader.DesiredSize.Height);
        accumulatedWidth += PaddingHeaderMinWidth;
        MeasureDragVisuals(availableSize);
        return new(accumulatedWidth, maxHeight);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var children = InternalChildren;
        var accumulatedWidth = 0.0;
        var remainingWidth = finalSize.Width;
        HeadersPositionList.Clear();
        if (Columns is { } columns)
        {
            for (var i = 0; i < columns.Count; i++)
            {
                var child = children[GetVisualIndex(i)];
                var column = columns[i];
                var childArrangeWidth = Math.Min(remainingWidth, column.State == ColumnMeasureState.SpecificWidth ? column.Width : column.DesiredWidth);
                Rect rect = new(accumulatedWidth, 0.0, childArrangeWidth, finalSize.Height);
                child.Arrange(rect);
                HeadersPositionList.Add(rect);
                remainingWidth -= childArrangeWidth;
                accumulatedWidth += childArrangeWidth;
            }

            CheckGrippersAfterChange(columns, children);
        }

        Rect paddingRect = new(accumulatedWidth, 0.0, Math.Max(remainingWidth, 0.0), finalSize.Height);
        _paddingHeader!.Arrange(paddingRect);
        HeadersPositionList.Add(paddingRect);
        ArrangeDragVisuals(finalSize);
        return finalSize;
    }

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new GridViewHeaderRowPresenterAutomationPeer(this);

    /// <summary>Applies a changed property of the presenter to the headers.</summary>
    /// <param name="d">The presenter.</param>
    /// <param name="e">The change data.</param>
    private static void OnPresenterPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((GridViewHeaderRowPresenter)d).UpdateAllHeaders(e.Property);

    /// <summary>Finds the properties of the grid view, of the columns and of the headers that belong together.</summary>
    /// <param name="indexProperty">One of the properties.</param>
    /// <param name="viewProperty">The property of the grid view.</param>
    /// <param name="columnProperty">The property of the columns, or null.</param>
    /// <param name="headerProperty">The property of the headers.</param>
    private static void GetMatchingDependencyProperties(
        DependencyProperty indexProperty,
        out DependencyProperty? viewProperty,
        out DependencyProperty? columnProperty,
        out DependencyProperty? headerProperty)
    {
        for (var j = 0; j < ViewProperties.Length; j++)
        {
            if (indexProperty == ViewProperties[j] || indexProperty == ColumnProperties[j] || indexProperty == HeaderProperties[j])
            {
                viewProperty = ViewProperties[j];
                columnProperty = ColumnProperties[j];
                headerProperty = HeaderProperties[j];
                return;
            }
        }

        viewProperty = null;
        columnProperty = null;
        headerProperty = null;
    }

    /// <summary>Finds the property of the columns that has a name.</summary>
    /// <param name="name">The name of the property.</param>
    /// <returns>The property, or null.</returns>
    private static DependencyProperty? GetColumnPropertyFromName(string? name)
    {
        foreach (var dp in ColumnProperties)
        {
            if (dp is not null && dp.Name == name)
            {
                return dp;
            }
        }

        return null;
    }

    /// <summary>Gets the index in the children of the header of a column.</summary>
    /// <param name="columnIndex">The display index of the column.</param>
    /// <returns>The index of the header.</returns>
    private int GetVisualIndex(int columnIndex) => InternalChildren.Count - SpecialChildren - columnIndex;

    /// <summary>Attaches the handler that settles the column widths after the layout pass.</summary>
    private void HookLayoutUpdated()
    {
        if (_layoutUpdatedHooked)
        {
            return;
        }

        _layoutUpdatedHooked = true;
        LayoutUpdated += OnLayoutUpdated;
    }

    /// <summary>Settles the automatic column widths once the headers have been measured, and measures again when a width changed.</summary>
    /// <param name="sender">The presenter.</param>
    /// <param name="e">The event data.</param>
    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (SettleWidths(ColumnMeasureState.Headered, true))
        {
            InvalidateMeasure();
        }

        LayoutUpdated -= OnLayoutUpdated;
        _layoutUpdatedHooked = false;
    }

    /// <summary>Adds, removes, replaces or moves the headers that a change of the columns concerns.</summary>
    /// <param name="e">The change data.</param>
    private void ApplyCollectionChange(GridViewColumnCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Move)
        {
            MoveHeader(e);
            return;
        }

        if (e.Action == NotifyCollectionChangedAction.Add)
        {
            _ = CreateAndInsertHeader((GridViewColumn)e.NewItems![0]!, GetVisualIndex(e.NewStartingIndex) + 1);
            return;
        }

        if (e.Action == NotifyCollectionChangedAction.Remove)
        {
            RemoveHeader(null, GetVisualIndex(e.OldStartingIndex));
            return;
        }

        if (e.Action == NotifyCollectionChangedAction.Replace)
        {
            ReplaceHeader(e);
            return;
        }

        if (e.Action != NotifyCollectionChangedAction.Reset)
        {
            return;
        }

        RemoveHeaders(e.ClearedColumns!.Count);
    }

    /// <summary>Tells the headers after a change of the columns that they were arranged, so that they hide the half of the gripper that overlaps an empty neighbor.</summary>
    /// <param name="columns">The columns.</param>
    /// <param name="children">The children of the presenter.</param>
    private void CheckGrippersAfterChange(GridViewColumnCollection columns, UIElementCollection children)
    {
        if (!_isColumnChangedOrCreated)
        {
            return;
        }

        for (var i = 0; i < columns.Count; i++)
        {
            (children[GetVisualIndex(i)] as GridViewColumnHeader)?.CheckWidthForPreviousHeaderGripper();
        }

        _paddingHeader!.CheckWidthForPreviousHeaderGripper();
        _isColumnChangedOrCreated = false;
    }

    /// <summary>Links every header to the one before it, which the gripper handling needs.</summary>
    private void BuildHeaderLinks()
    {
        GridViewColumnHeader? lastHeader = null;
        if (Columns is { } columns)
        {
            for (var i = 0; i < columns.Count; i++)
            {
                var header = (GridViewColumnHeader)InternalChildren[GetVisualIndex(i)];
                header.PreviousVisualHeader = lastHeader;
                lastHeader = header;
            }
        }

        _paddingHeader?.PreviousVisualHeader = lastHeader;
    }

    /// <summary>Finds the header of a column.</summary>
    /// <param name="column">The column.</param>
    /// <returns>The header, or null.</returns>
    private GridViewColumnHeader? FindHeaderByColumn(GridViewColumn column)
    {
        var children = InternalChildren;
        if (Columns is not { } columns || children.Count <= columns.Count)
        {
            return null;
        }

        var index = columns.IndexOf(column);
        if (index == -1)
        {
            return null;
        }

        return children[GetVisualIndex(index)] is GridViewColumnHeader header && ReferenceEquals(header.Column, column) ? header : FindHeaderByScanning(column);
    }

    /// <summary>Finds the header of a column by looking at every child.</summary>
    /// <param name="column">The column.</param>
    /// <returns>The header, or null.</returns>
    private GridViewColumnHeader? FindHeaderByScanning(GridViewColumn column)
    {
        var children = InternalChildren;
        for (var i = 1; i < children.Count; i++)
        {
            if (children[i] is GridViewColumnHeader candidate && ReferenceEquals(candidate.Column, column))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Collects the headers of the columns in the order of the columns.</summary>
    /// <returns>The headers.</returns>
    private List<GridViewColumnHeader> CollectColumnHeaders()
    {
        var headers = new List<GridViewColumnHeader>();
        if (Columns is not { } columns)
        {
            return headers;
        }

        for (var i = 0; i < columns.Count; i++)
        {
            if (InternalChildren[GetVisualIndex(i)] is GridViewColumnHeader header)
            {
                headers.Add(header);
            }
        }

        return headers;
    }
}
