// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace System.Windows.Controls;

/// <summary>Represents a collection of <see cref="GridViewColumn"/> objects.</summary>
/// <remarks>The order of the collection is the display order of the columns.</remarks>
public class GridViewColumnCollection : ObservableCollection<GridViewColumn>
{
    /// <summary>Stores the shared column change handler.</summary>
    private readonly PropertyChangedEventHandler _columnPropertyChanged;

    /// <summary>Stores the owner that supplies the inheritance context of the columns.</summary>
    private DependencyObject? _owner;

    /// <summary>Initializes a new instance of the <see cref="GridViewColumnCollection"/> class.</summary>
    public GridViewColumnCollection() => _columnPropertyChanged = OnColumnPropertyChanged;

    /// <summary>Occurs when a property of a column in the collection changes.</summary>
    internal event EventHandler<GridViewColumnPropertyChangedEventArgs>? ColumnPropertyChanged;

    /// <summary>Gets or sets the object that supplies the inheritance context of the columns.</summary>
    internal DependencyObject? Owner
    {
        get => _owner;
        set
        {
            if (ReferenceEquals(_owner, value))
            {
                return;
            }

            foreach (var column in this)
            {
                SetContext(column, _owner, false);
                SetContext(column, value, true);
            }

            _owner = value;
        }
    }

    /// <summary>Adds or removes the inheritance context of a column.</summary>
    /// <param name="column">The column.</param>
    /// <param name="owner">The owner, or null.</param>
    /// <param name="add">True to add the context.</param>
    internal static void SetContext(GridViewColumn column, DependencyObject? owner, bool add)
    {
        if (owner is null)
        {
            return;
        }

        if (!add)
        {
            column.RemoveInheritanceContext(owner, null);
            return;
        }

        column.AddInheritanceContext(owner, null);
    }

    /// <inheritdoc/>
    protected override void ClearItems()
    {
        CheckReentrancy();
        foreach (var column in this)
        {
            Detach(column);
        }

        base.ClearItems();
    }

    /// <inheritdoc/>
    protected override void RemoveItem(int index)
    {
        CheckReentrancy();
        Detach(this[index]);
        base.RemoveItem(index);
    }

    /// <inheritdoc/>
    protected override void InsertItem(int index, GridViewColumn item)
    {
        CheckReentrancy();
        Attach(item);
        base.InsertItem(index, item);
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, GridViewColumn item)
    {
        CheckReentrancy();
        var old = this[index];
        if (ReferenceEquals(old, item))
        {
            return;
        }

        Attach(item);
        Detach(old);
        base.SetItem(index, item);
    }

    /// <inheritdoc/>
    protected override void MoveItem(int oldIndex, int newIndex)
    {
        CheckReentrancy();
        base.MoveItem(oldIndex, newIndex);
    }

    /// <summary>Claims a column for this collection.</summary>
    /// <param name="column">The column to claim.</param>
    private void Attach(GridViewColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);
        if (column.IsInCollection)
        {
            throw new InvalidOperationException("A GridViewColumn cannot be shared between two GridViewColumnCollection instances.");
        }

        column.IsInCollection = true;
        SetContext(column, _owner, true);
        ((INotifyPropertyChanged)column).PropertyChanged += _columnPropertyChanged;
    }

    /// <summary>Releases a column from this collection.</summary>
    /// <param name="column">The column to release.</param>
    private void Detach(GridViewColumn column)
    {
        ((INotifyPropertyChanged)column).PropertyChanged -= _columnPropertyChanged;
        SetContext(column, _owner, false);
        column.IsInCollection = false;
        column.ResetPrivateData();
    }

    /// <summary>Forwards a column property change.</summary>
    /// <param name="sender">The column.</param>
    /// <param name="e">The change data.</param>
    private void OnColumnPropertyChanged(object? sender, PropertyChangedEventArgs e) =>
        ColumnPropertyChanged?.Invoke(this, new((GridViewColumn)sender!, e.PropertyName));
}
