// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CollectionViewWorkspaceSample;

/// <summary>Represents a row that participates in WPF collection-view edit transactions.</summary>
public sealed class EditableWorkItem : INotifyPropertyChanged, IEditableObject
{
    /// <summary>The title snapshot captured by <see cref="BeginEdit"/>.</summary>
    private string? _originalTitle;

    /// <summary>The rank snapshot captured by <see cref="BeginEdit"/>.</summary>
    private int _originalRank;

    /// <summary>Tracks whether an edit transaction is active.</summary>
    private bool _editing;

    /// <summary>Notifies bindings when mutable row values change.</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets or sets the visible title.</summary>
    public string Title { get; set => Set(ref field, value); } = "New item";

    /// <summary>Gets or sets the value used for filtering and sorting.</summary>
    public int Rank { get; set => Set(ref field, value); }

    /// <summary>Gets the number of edit transactions begun by the view.</summary>
    public int BeginEditCount { get; private set; }

    /// <summary>Gets the number of edit transactions committed by the view.</summary>
    public int EndEditCount { get; private set; }

    /// <summary>Gets the number of edit transactions canceled by the view.</summary>
    public int CancelEditCount { get; private set; }

    /// <summary>Captures the current values when a collection view begins a transaction.</summary>
    public void BeginEdit()
    {
        if (_editing)
        {
            return;
        }

        _editing = true;
        _originalTitle = Title;
        _originalRank = Rank;
        BeginEditCount++;
    }

    /// <summary>Restores the values captured for the current transaction.</summary>
    public void CancelEdit()
    {
        if (!_editing)
        {
            return;
        }

        Title = _originalTitle ?? string.Empty;
        Rank = _originalRank;
        _editing = false;
        CancelEditCount++;
    }

    /// <summary>Commits the current transaction.</summary>
    public void EndEdit()
    {
        if (!_editing)
        {
            return;
        }

        _editing = false;
        EndEditCount++;
    }

    /// <summary>Returns the row label used by the default item presenter.</summary>
    /// <returns>The visible title and rank.</returns>
    public override string ToString() => $"{Title} ({Rank})";

    /// <summary>Updates a property and publishes its name.</summary>
    /// <typeparam name="T">The property type.</typeparam>
    /// <param name="storage">The current value.</param>
    /// <param name="value">The new value.</param>
    /// <param name="propertyName">The property name.</param>
    private void Set<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(storage, value))
        {
            return;
        }

        storage = value;
        PropertyChanged?.Invoke(this, new(propertyName));
    }
}
