// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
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

    /// <summary>Stores the generated children.</summary>
    private UIElementCollection? _children;

    /// <summary>Gets or sets the collection of columns that defines the presented cells.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2305", Justification = "The settable Columns dependency property is part of the public WPF API.")]
    public GridViewColumnCollection? Columns { get => (GridViewColumnCollection?)GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }

    /// <summary>Gets the generated children of the presenter.</summary>
    internal UIElementCollection InternalChildren => _children ??= new(this, this);

    /// <summary>Gets or sets a value indicating whether the children must be rebuilt before the next measure.</summary>
    internal bool NeedUpdateVisualTree { get; set; } = true;

    /// <inheritdoc/>
    protected internal override IEnumerator LogicalChildren => _children is { Count: > 0 } ? _children.GetEnumerator() : Panel.EmptyLogicalChildren;

    /// <inheritdoc/>
    protected override int VisualChildrenCount => _children?.Count ?? 0;

    /// <inheritdoc/>
    public override string ToString() => $"{GetType()} Items.Count:{Columns?.Count ?? 0}";

    /// <inheritdoc/>
    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
    {
        if (e is not NotifyCollectionChangedEventArgs args)
        {
            return false;
        }

        OnColumnCollectionChanged(args);
        return true;
    }

    /// <summary>Rebuilds the generated children from the columns.</summary>
    internal abstract void RebuildChildren();

    /// <summary>Responds to a property change of a column.</summary>
    /// <param name="column">The column that changed.</param>
    /// <param name="propertyName">The property name.</param>
    internal abstract void OnColumnPropertyChanged(GridViewColumn column, string? propertyName);

    /// <summary>Responds to a structural change of the column collection.</summary>
    /// <param name="e">The change data.</param>
    internal virtual void OnColumnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        NeedUpdateVisualTree = true;
        InvalidateMeasure();
    }

    /// <summary>Rebuilds the generated children when the columns changed since the last build.</summary>
    internal void EnsureVisualTree()
    {
        if (!NeedUpdateVisualTree)
        {
            return;
        }

        NeedUpdateVisualTree = false;
        RebuildChildren();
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
            ((INotifyCollectionChanged)oldColumns).CollectionChanged -= OnCollectionChanged;
            oldColumns.ColumnPropertyChanged -= OnColumnChanged;
        }

        if (newColumns is not null)
        {
            ((INotifyCollectionChanged)newColumns).CollectionChanged += OnCollectionChanged;
            newColumns.ColumnPropertyChanged += OnColumnChanged;
        }

        NeedUpdateVisualTree = true;
    }

    /// <summary>Forwards a collection change.</summary>
    /// <param name="sender">The collection.</param>
    /// <param name="e">The change data.</param>
    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => OnColumnCollectionChanged(e);

    /// <summary>Forwards a column change.</summary>
    /// <param name="sender">The collection.</param>
    /// <param name="e">The change data.</param>
    private void OnColumnChanged(object? sender, GridViewColumnPropertyChangedEventArgs e) => OnColumnPropertyChanged(e.Column, e.PropertyName);
}
