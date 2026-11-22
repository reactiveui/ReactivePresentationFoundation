// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/GridViewColumnCollection.cs.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace System.Windows.Controls;

/// <summary>Represents a collection of <see cref="GridViewColumn"/> objects.</summary>
/// <remarks>
/// The order of the collection is the display order of the columns. The collection also keeps the order in which the columns were added, which the row presenters use
/// to keep their cells in place while the columns move. While a column header is dragged the collection cannot be changed.
/// </remarks>
public class GridViewColumnCollection : ObservableCollection<GridViewColumn>
{
    /// <summary>Stores the columns in the order in which they were added.</summary>
    private readonly List<GridViewColumn> _columns = [];

    /// <summary>Stores, for each display position, the index of its column in the order in which the columns were added.</summary>
    private readonly List<int> _actualIndices = [];

    /// <summary>Stores the shared column change handler.</summary>
    private readonly PropertyChangedEventHandler _columnPropertyChanged;

    /// <summary>Stores the owner that supplies the inheritance context of the columns.</summary>
    private DependencyObject? _owner;

    /// <summary>Stores whether the collection rejects changes.</summary>
    private bool _isImmutable;

    /// <summary>Stores the subscribers of the internal change notification.</summary>
    private EventHandler<NotifyCollectionChangedEventArgs>? _internalCollectionChanged;

    /// <summary>Stores the description of the change that is under way, which the presenters receive before the public notification.</summary>
    private GridViewColumnCollectionChangedEventArgs? _internalEventArg;

    /// <summary>Initializes a new instance of the <see cref="GridViewColumnCollection"/> class.</summary>
    public GridViewColumnCollection() => _columnPropertyChanged = OnColumnPropertyChanged;

    /// <summary>Occurs before <see cref="ObservableCollection{T}.CollectionChanged"/> when the collection or one of its columns changes, with the details the row presenters need.</summary>
    internal event EventHandler<NotifyCollectionChangedEventArgs>? InternalCollectionChanged
    {
        add => _internalCollectionChanged += value;
        remove => _internalCollectionChanged -= value;
    }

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

            foreach (var column in _columns)
            {
                SetContext(column, _owner, false);
                SetContext(column, value, true);
            }

            _owner = value;
        }
    }

    /// <summary>Gets or sets a value indicating whether the collection belongs to a <see cref="GridView"/>, which then owns it.</summary>
    internal bool InViewMode { get; set; }

    /// <summary>Gets the columns in the order in which they were added.</summary>
    internal List<GridViewColumn> ColumnCollection => _columns;

    /// <summary>Gets the index of the column in the order in which the columns were added, for each display position.</summary>
    internal List<int> IndexList => _actualIndices;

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

    /// <summary>Makes the collection reject changes while a header is dragged.</summary>
    internal void BlockWrite() => _isImmutable = true;

    /// <summary>Makes the collection accept changes again.</summary>
    internal void UnblockWrite() => _isImmutable = false;

    /// <inheritdoc/>
    protected override void ClearItems()
    {
        VerifyAccess();
        _internalEventArg = ClearPreprocess();
        base.ClearItems();
    }

    /// <inheritdoc/>
    protected override void RemoveItem(int index)
    {
        VerifyAccess();
        _internalEventArg = RemoveAtPreprocess(index);
        base.RemoveItem(index);
    }

    /// <inheritdoc/>
    protected override void InsertItem(int index, GridViewColumn item)
    {
        VerifyAccess();
        _internalEventArg = InsertPreprocess(index, item);
        base.InsertItem(index, item);
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, GridViewColumn item)
    {
        VerifyAccess();
        _internalEventArg = SetPreprocess(index, item);
        if (_internalEventArg is null)
        {
            return;
        }

        base.SetItem(index, item);
    }

    /// <inheritdoc/>
    protected override void MoveItem(int oldIndex, int newIndex)
    {
        if (oldIndex == newIndex)
        {
            return;
        }

        VerifyAccess();
        _internalEventArg = MovePreprocess(oldIndex, newIndex);
        base.MoveItem(oldIndex, newIndex);
    }

    /// <inheritdoc/>
    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        OnInternalCollectionChanged();
        base.OnCollectionChanged(e);
    }

    /// <summary>Throws when a column cannot be added.</summary>
    /// <param name="column">The column.</param>
    private static void ValidateColumnForInsert(GridViewColumn column)
    {
        ArgumentNullException.ThrowIfNull(column);
        if (column.ActualIndex < 0)
        {
            return;
        }

        throw new InvalidOperationException("A GridViewColumn cannot be shared between two GridViewColumnCollection instances.");
    }

    /// <summary>Sends the description of the current change to the row presenters.</summary>
    private void OnInternalCollectionChanged()
    {
        if (_internalCollectionChanged is null || _internalEventArg is null)
        {
            return;
        }

        var arg = _internalEventArg;
        _internalEventArg = null;
        _internalCollectionChanged(this, arg);
    }

    /// <summary>Forwards a column property change to the row presenters.</summary>
    /// <param name="sender">The column.</param>
    /// <param name="e">The change data.</param>
    private void OnColumnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_internalCollectionChanged is null || sender is not GridViewColumn column)
        {
            return;
        }

        _internalCollectionChanged(this, new GridViewColumnCollectionChangedEventArgs(column, e.PropertyName));
    }

    /// <summary>Records a move in the display positions.</summary>
    /// <param name="oldIndex">The old display position.</param>
    /// <param name="newIndex">The new display position.</param>
    /// <returns>The description of the change.</returns>
    private GridViewColumnCollectionChangedEventArgs MovePreprocess(int oldIndex, int newIndex)
    {
        VerifyIndexInRange(oldIndex);
        VerifyIndexInRange(newIndex);
        var actualIndex = _actualIndices[oldIndex];
        if (oldIndex < newIndex)
        {
            for (var targetIndex = oldIndex; targetIndex < newIndex; targetIndex++)
            {
                _actualIndices[targetIndex] = _actualIndices[targetIndex + 1];
            }
        }
        else
        {
            for (var targetIndex = oldIndex; targetIndex > newIndex; targetIndex--)
            {
                _actualIndices[targetIndex] = _actualIndices[targetIndex - 1];
            }
        }

        _actualIndices[newIndex] = actualIndex;
        return new(NotifyCollectionChangedAction.Move, _columns[actualIndex], newIndex, oldIndex, actualIndex);
    }

    /// <summary>Detaches all columns.</summary>
    /// <returns>The description of the change.</returns>
    private GridViewColumnCollectionChangedEventArgs ClearPreprocess()
    {
        var list = new GridViewColumn[Count];
        if (Count > 0)
        {
            CopyTo(list, 0);
        }

        foreach (var column in _columns)
        {
            column.ResetPrivateData();
            ((INotifyPropertyChanged)column).PropertyChanged -= _columnPropertyChanged;
            SetContext(column, _owner, false);
        }

        _columns.Clear();
        _actualIndices.Clear();
        return new(NotifyCollectionChangedAction.Reset, list);
    }

    /// <summary>Detaches the column at a display position.</summary>
    /// <param name="index">The display position.</param>
    /// <returns>The description of the change.</returns>
    private GridViewColumnCollectionChangedEventArgs RemoveAtPreprocess(int index)
    {
        VerifyIndexInRange(index);
        var actualIndex = _actualIndices[index];
        var column = _columns[actualIndex];
        column.ResetPrivateData();
        ((INotifyPropertyChanged)column).PropertyChanged -= _columnPropertyChanged;
        _columns.RemoveAt(actualIndex);
        UpdateIndexList(actualIndex, index);
        UpdateActualIndexInColumn(actualIndex);
        SetContext(column, _owner, false);
        return new(NotifyCollectionChangedAction.Remove, column, index, actualIndex);
    }

    /// <summary>Renumbers the display positions after a column was removed from the order of creation.</summary>
    /// <param name="actualIndex">The index of the removed column in the order of creation.</param>
    /// <param name="index">The display position of the removed column.</param>
    private void UpdateIndexList(int actualIndex, int index)
    {
        for (var sourceIndex = 0; sourceIndex < index; sourceIndex++)
        {
            var i = _actualIndices[sourceIndex];
            if (i > actualIndex)
            {
                _actualIndices[sourceIndex] = i - 1;
            }
        }

        for (var sourceIndex = index + 1; sourceIndex < _actualIndices.Count; sourceIndex++)
        {
            var i = _actualIndices[sourceIndex];
            if (i < actualIndex)
            {
                _actualIndices[sourceIndex - 1] = i;
            }
            else if (i > actualIndex)
            {
                _actualIndices[sourceIndex - 1] = i - 1;
            }
        }

        _actualIndices.RemoveAt(_actualIndices.Count - 1);
    }

    /// <summary>Renumbers the columns that follow a removed column in the order of creation.</summary>
    /// <param name="start">The first index to renumber.</param>
    private void UpdateActualIndexInColumn(int start)
    {
        for (var i = start; i < _columns.Count; i++)
        {
            _columns[i].ActualIndex = i;
        }
    }

    /// <summary>Attaches a column at a display position.</summary>
    /// <param name="index">The display position.</param>
    /// <param name="column">The column.</param>
    /// <returns>The description of the change.</returns>
    private GridViewColumnCollectionChangedEventArgs InsertPreprocess(int index, GridViewColumn column)
    {
        var count = _columns.Count;
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, count);
        ValidateColumnForInsert(column);
        _columns.Add(column);
        column.ActualIndex = count;
        _actualIndices.Insert(index, count);
        SetContext(column, _owner, true);
        ((INotifyPropertyChanged)column).PropertyChanged += _columnPropertyChanged;
        return new(NotifyCollectionChangedAction.Add, column, index, count);
    }

    /// <summary>Replaces the column at a display position.</summary>
    /// <param name="index">The display position.</param>
    /// <param name="newColumn">The new column.</param>
    /// <returns>The description of the change, or null when the column is the one that is there.</returns>
    private GridViewColumnCollectionChangedEventArgs? SetPreprocess(int index, GridViewColumn newColumn)
    {
        VerifyIndexInRange(index);
        var oldColumn = this[index];
        if (ReferenceEquals(oldColumn, newColumn))
        {
            return null;
        }

        var oldColumnActualIndex = _actualIndices[index];
        _ = RemoveAtPreprocess(index);
        _ = InsertPreprocess(index, newColumn);
        return new(NotifyCollectionChangedAction.Replace, newColumn, oldColumn, index, oldColumnActualIndex);
    }

    /// <summary>Throws when a display position is outside the collection.</summary>
    /// <param name="index">The display position.</param>
    private void VerifyIndexInRange(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _actualIndices.Count);
    }

    /// <summary>Throws when the collection cannot be changed now.</summary>
    private void VerifyAccess()
    {
        if (_isImmutable)
        {
            throw new InvalidOperationException("The GridViewColumnCollection cannot be changed while a column header is dragged.");
        }

        CheckReentrancy();
    }
}
