// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls.Primitives;

/// <summary>Displays the header row of a <see cref="DataGrid"/>, one <see cref="DataGridColumnHeader"/> per visible column.</summary>
public partial class DataGridColumnHeadersPresenter : ItemsControl
{
    /// <summary>Initializes static members of the <see cref="DataGridColumnHeadersPresenter"/> class: the type is the default style key, as in WPF.</summary>
    static DataGridColumnHeadersPresenter()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DataGridColumnHeadersPresenter), new FrameworkPropertyMetadata(typeof(DataGridColumnHeadersPresenter)));
        ItemsPanelProperty.OverrideMetadata(typeof(DataGridColumnHeadersPresenter), new FrameworkPropertyMetadata(DataGridCellsPresenter.CreatePanelTemplate()));
        ClipToBoundsProperty.OverrideMetadata(typeof(DataGridColumnHeadersPresenter), new FrameworkPropertyMetadata(true));
        VirtualizingPanel.IsVirtualizingProperty.OverrideMetadata(typeof(DataGridColumnHeadersPresenter), new FrameworkPropertyMetadata(false, null, CoerceIsVirtualizing));
        VirtualizingPanel.VirtualizationModeProperty.OverrideMetadata(typeof(DataGridColumnHeadersPresenter), new FrameworkPropertyMetadata(VirtualizationMode.Recycling));
    }

    /// <summary>Gets or sets the panel that hosts the headers, once it is the items host of the presenter.</summary>
    internal DataGridCellsPanel? InternalItemsHost { get; set; }

    /// <summary>Gets the grid that contains the presenter, or null for a presenter outside of a grid.</summary>
    internal DataGrid? DataGridOwner
    {
        get
        {
            for (DependencyObject? parent = VisualTreeHelper.GetParent(this); parent is not null; parent = VisualTreeHelper.GetParent(parent))
            {
                if (parent is DataGrid grid)
                {
                    return grid;
                }
            }

            return null;
        }
    }

    /// <summary>Makes this presenter the presenter of the column headers of its data grid, once its template is applied, as WPF does.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        DataGridOwner?.AttachColumnHeadersPresenter(this);
    }

    /// <summary>Lays the headers out again after the horizontal scroll offset or the widths of the columns changed.</summary>
    /// <param name="measure">Whether the realized headers can change.</param>
    internal void NotifyColumnLayoutChanged(bool measure)
    {
        InvalidateArrange();
        if (measure)
        {
            InvalidateMeasure();
            InternalItemsHost?.InvalidateMeasure();
            return;
        }

        InternalItemsHost?.InvalidateArrange();
    }

    /// <summary>Takes the transferred value of <see cref="VirtualizingPanel.IsVirtualizingProperty"/> from the grid again, after <see cref="DataGrid.EnableColumnVirtualization"/> changed.</summary>
    internal void NotifyColumnVirtualizationChanged()
    {
        CoerceValue(VirtualizingPanel.IsVirtualizingProperty);
        if (DataGridOwner is not { } grid)
        {
            return;
        }

        ItemsSource = null;
        SetColumns(grid.VisibleColumns);
        InternalItemsHost?.InvalidateMeasure();
        InvalidateMeasure();
    }

    /// <summary>Measures the headers without a limit on their width, so that the headers that scroll out of view keep their place, and offers the presenter no more than its width.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The desired size.</returns>
    internal override Size MeasureControlContent(Size availableSize)
    {
        var desired = base.MeasureControlContent(new(double.PositiveInfinity, availableSize.Height));
        return new(Math.Min(availableSize.Width, desired.Width), desired.Height);
    }

    /// <summary>Places the headers at the horizontal scroll offset of the grid, and makes them as wide as they need when that exceeds the presenter.</summary>
    /// <param name="finalSize">The size of the presenter.</param>
    /// <returns>The size that the presenter uses.</returns>
    internal override Size ArrangeControlContent(Size finalSize)
    {
        if (TemplateRoot is not { } root)
        {
            return finalSize;
        }

        var rect = new Rect(finalSize);
        if (DataGridOwner is { } grid)
        {
            rect.X = -grid.HorizontalScrollOffset;
            rect.Width = Math.Max(finalSize.Width, grid.CellsPanelActualWidth);
        }

        root.Arrange(rect);
        return finalSize;
    }

    /// <summary>Replaces the displayed columns.</summary>
    /// <param name="columns">The visible columns in display order.</param>
    internal void SetColumns(IReadOnlyList<DataGridColumn> columns)
    {
        var array = new DataGridColumn[columns.Count];
        for (var i = 0; i < array.Length; i++)
        {
            array[i] = columns[i];
        }

        ItemsSource = array;
    }

    /// <summary>Refreshes the realized headers.</summary>
    internal void RefreshHeaders()
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(i) is DataGridColumnHeader header && Items[i] is DataGridColumn column)
            {
                header.PrepareHeader(column);
            }
        }
    }

    /// <inheritdoc/>
    protected override bool IsItemItsOwnContainerOverride(object item) => item is DataGridColumnHeader;

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.DataGridColumnHeadersPresenterAutomationPeer(this);

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride() => new DataGridColumnHeader();

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is not DataGridColumnHeader header || item is not DataGridColumn column)
        {
            return;
        }

        header.PrepareHeader(column);
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        (element as DataGridColumnHeader)?.ClearHeader();
        base.ClearContainerForItemOverride(element, item);
    }

    /// <summary>Takes the value of <see cref="DataGrid.EnableColumnVirtualization"/> unless the presenter has a value of its own.</summary>
    /// <param name="d">The presenter.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The effective value.</returns>
    private static object? CoerceIsVirtualizing(DependencyObject d, object? baseValue) =>
        d is DataGridColumnHeadersPresenter { DataGridOwner: { } grid } presenter &&
        DependencyPropertyHelper.GetValueSource(presenter, VirtualizingPanel.IsVirtualizingProperty).BaseValueSource == BaseValueSource.Default
            ? grid.EnableColumnVirtualization
            : baseValue;
}
