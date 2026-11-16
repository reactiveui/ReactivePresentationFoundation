// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls.Primitives;

/// <summary>Displays the header row of a <see cref="DataGrid"/>, one <see cref="DataGridColumnHeader"/> per visible column.</summary>
public class DataGridColumnHeadersPresenter : ItemsControl
{
    /// <summary>Initializes static members of the <see cref="DataGridColumnHeadersPresenter"/> class: the type is the default style key, as in WPF.</summary>
    static DataGridColumnHeadersPresenter() => DefaultStyleKeyProperty.OverrideMetadata(typeof(DataGridColumnHeadersPresenter), new FrameworkPropertyMetadata(typeof(DataGridColumnHeadersPresenter)));

    /// <summary>Initializes a new instance of the <see cref="DataGridColumnHeadersPresenter"/> class.</summary>
    public DataGridColumnHeadersPresenter() => ItemPresentation.Orientation = Orientation.Horizontal;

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
    protected override bool IsItemItsOwnContainerOverride(object item) => item is DataGridRow;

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
}
