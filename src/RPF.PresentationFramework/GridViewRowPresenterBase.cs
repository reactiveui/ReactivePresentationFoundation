// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/GridViewRowPresenterBase.cs.
using System.Collections;
using System.Collections.Specialized;

namespace System.Windows.Controls.Primitives;

/// <summary>Provides the base class for the presenters of a <see cref="GridView"/> row.</summary>
public abstract class GridViewRowPresenterBase : FrameworkElement, IWeakEventListener
{
    /// <summary>Identifies the <see cref="Columns"/> dependency property.</summary>
    public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(
        nameof(Columns),
        typeof(GridViewColumnCollection),
        typeof(GridViewRowPresenterBase),
        new FrameworkPropertyMetadata(
            null,
            FrameworkPropertyMetadataOptions.AffectsMeasure,
            static (d, e) => ((GridViewRowPresenterBase)d).OnColumnsChanged((GridViewColumnCollection?)e.OldValue, (GridViewColumnCollection?)e.NewValue)));

    /// <summary>Stores the minimum width of the padding header, and the width that a row adds after its last cell.</summary>
    internal const double PaddingHeaderMinWidth = 2.0;

    /// <summary>Stores the generated children.</summary>
    private UIElementCollection? _children;

    /// <summary>Gets or sets the collection of columns that defines the presented cells.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2305", Justification = "The settable Columns dependency property is part of the public WPF API.")]
    public GridViewColumnCollection? Columns { get => (GridViewColumnCollection?)GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }

    /// <summary>Gets the generated children of the presenter.</summary>
    internal UIElementCollection InternalChildren => _children ??= new(this, this);

    /// <summary>Gets or sets a value indicating whether the children must be rebuilt before the next measure.</summary>
    internal bool NeedUpdateVisualTree { get; set; } = true;

    /// <summary>Gets the widths that the columns had when this presenter last measured them, indexed by the order in which the columns were added.</summary>
    internal List<double>? DesiredWidthList { get; private set; }

    /// <inheritdoc/>
    protected internal override IEnumerator LogicalChildren => _children is { Count: > 0 } ? _children.GetEnumerator() : Panel.EmptyLogicalChildren;

    /// <inheritdoc/>
    protected override int VisualChildrenCount => _children?.Count ?? 0;

    /// <inheritdoc/>
    public override string ToString() => $"{GetType()} Items.Count:{Columns?.Count ?? 0}";

    /// <inheritdoc/>
    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e) => false;

    /// <summary>Builds or updates the generated children when the columns changed since the last build.</summary>
    internal abstract void OnPreApplyTemplate();

    /// <summary>Responds to a property change of a column.</summary>
    /// <param name="column">The column that changed.</param>
    /// <param name="propertyName">The property name.</param>
    internal abstract void OnColumnPropertyChanged(GridViewColumn column, string? propertyName);

    /// <summary>Responds to a structural change of the column collection.</summary>
    /// <param name="e">The change data.</param>
    internal virtual void OnColumnCollectionChanged(GridViewColumnCollectionChangedEventArgs e)
    {
        if (DesiredWidthList is null)
        {
            return;
        }

        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            DesiredWidthList = null;
            return;
        }

        if (e.Action is not (NotifyCollectionChangedAction.Remove or NotifyCollectionChangedAction.Replace) || DesiredWidthList.Count <= e.ActualIndex)
        {
            return;
        }

        DesiredWidthList.RemoveAt(e.ActualIndex);
    }

    /// <summary>Makes sure there is a slot in the desired width list for every column.</summary>
    internal void EnsureDesiredWidthList()
    {
        if (Columns is not { } columns)
        {
            return;
        }

        var count = columns.Count;
        DesiredWidthList ??= [];
        var missing = count - DesiredWidthList.Count;
        for (var i = 0; i < missing; i++)
        {
            DesiredWidthList.Add(double.NaN);
        }
    }

    /// <summary>Moves the automatic columns on to the next measure state after a layout pass and records the widths they have now.</summary>
    /// <param name="settledState">The state that the columns take.</param>
    /// <param name="onlyFromInit">True to move only the columns that have not been measured at all.</param>
    /// <returns>True when the width of a column differs from the one recorded, so that the presenter must measure again.</returns>
    internal bool SettleWidths(ColumnMeasureState settledState, bool onlyFromInit)
    {
        if (Columns is not { } columns)
        {
            return false;
        }

        var changed = false;
        foreach (var column in columns)
        {
            if (column.State == ColumnMeasureState.SpecificWidth)
            {
                continue;
            }

            if (!onlyFromInit || column.State == ColumnMeasureState.Init)
            {
                column.State = settledState;
            }

            if (DesiredWidthList is null || column.ActualIndex >= DesiredWidthList.Count)
            {
                return true;
            }

            if (Math.Abs(column.DesiredWidth - DesiredWidthList[column.ActualIndex]) <= double.Epsilon)
            {
                continue;
            }

            DesiredWidthList[column.ActualIndex] = column.DesiredWidth;
            changed = true;
        }

        return changed;
    }

    /// <inheritdoc/>
    protected override Visual GetVisualChild(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _children?.Count ?? 0);
        return _children![index];
    }

    /// <summary>Moves the subscriptions from the old column collection to the new one.</summary>
    /// <param name="oldColumns">The previous collection.</param>
    /// <param name="newColumns">The new collection.</param>
    private void OnColumnsChanged(GridViewColumnCollection? oldColumns, GridViewColumnCollection? newColumns)
    {
        if (oldColumns is not null)
        {
            InternalCollectionChangedEventManager.RemoveHandler(oldColumns, ColumnCollectionChanged);
            if (!oldColumns.InViewMode && ReferenceEquals(oldColumns.Owner, GetStableAncestor()))
            {
                oldColumns.Owner = null;
            }
        }

        if (newColumns is not null)
        {
            InternalCollectionChangedEventManager.AddHandler(newColumns, ColumnCollectionChanged);
            if (!newColumns.InViewMode && newColumns.Owner is null)
            {
                newColumns.Owner = GetStableAncestor();
            }
        }

        NeedUpdateVisualTree = true;
        InvalidateMeasure();
    }

    /// <summary>Gets the element that supplies the inheritance context of columns that no grid view owns: the items control or this presenter.</summary>
    /// <returns>The element.</returns>
    private FrameworkElement GetStableAncestor() =>
        TemplatedParent is { } parent && ItemsControl.ItemsControlFromItemContainer(parent) is { } itemsControl ? itemsControl : this;

    /// <summary>Forwards a change of the column collection or of one of its columns, when the generated children are ready.</summary>
    /// <param name="sender">The collection.</param>
    /// <param name="arg">The change data.</param>
    private void ColumnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs arg)
    {
        if (arg is not GridViewColumnCollectionChangedEventArgs e || NeedUpdateVisualTree)
        {
            return;
        }

        if (e.Column is not null)
        {
            OnColumnPropertyChanged(e.Column, e.PropertyName);
            return;
        }

        OnColumnCollectionChanged(e);
    }
}
