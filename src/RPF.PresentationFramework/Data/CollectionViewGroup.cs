// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace System.Windows.Data;

#nullable disable annotations

/// <summary>Represents a named group of items in a collection view.</summary>
public abstract class CollectionViewGroup : INotifyPropertyChanged
{
    /// <summary>Stores the group name without converting or comparing it.</summary>
    private readonly object _name;

    /// <summary>Stores the items exposed to derived grouping implementations.</summary>
    private readonly ObservableCollection<object> _items;

    /// <summary>Provides a stable observable, read-only view of the group items.</summary>
    private readonly ReadOnlyObservableCollection<object> _readOnlyItems;

    /// <summary>Stores the independently maintained number of leaf items.</summary>
    private int _itemCount;

    /// <summary>Initializes a new instance of the <see cref="CollectionViewGroup"/> class.</summary>
    /// <param name="name">The name of the group.</param>
    protected CollectionViewGroup(object name)
    {
        _name = name;
        _items = new();
        _readOnlyItems = new(_items);
    }

    /// <summary>Occurs when a property of the group changes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1070", Justification = "WPF exposes virtual protected event accessors for interface subscriptions.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "The canonical INotifyPropertyChanged contract uses PropertyChangedEventHandler.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "The canonical INotifyPropertyChanged contract uses PropertyChangedEventHandler.")]
    protected virtual event PropertyChangedEventHandler PropertyChanged
    {
        add => PropertyChangedCore += value;
        remove => PropertyChangedCore -= value;
    }

    /// <summary>Occurs when a property of the group changes.</summary>
    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
    {
        add => PropertyChanged += value;
        remove => PropertyChanged -= value;
    }

    /// <summary>Stores subscriptions using atomic, compiler-generated event accessors.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Stores the canonical PropertyChangedEventHandler subscriptions without adapting delegate identities.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Stores the canonical PropertyChangedEventHandler subscriptions without adapting delegate identities.")]
    private event PropertyChangedEventHandler PropertyChangedCore;

    /// <summary>Gets the name of this group.</summary>
    public object Name => _name;

    /// <summary>Gets the items or subgroups belonging to this group.</summary>
    public ReadOnlyObservableCollection<object> Items => _readOnlyItems;

    /// <summary>Gets the number of leaf items represented by this group.</summary>
    public int ItemCount => _itemCount;

    /// <summary>Gets a value indicating whether the group contains leaf items.</summary>
    public abstract bool IsBottomLevel { get; }

    /// <summary>Gets the mutable collection of items or subgroups.</summary>
    protected ObservableCollection<object> ProtectedItems => _items;

    /// <summary>Gets or sets the number of leaf items represented by this group.</summary>
    protected int ProtectedItemCount
    {
        get => _itemCount;
        set
        {
            _itemCount = value;
            OnPropertyChanged(new(nameof(ItemCount)));
        }
    }

    /// <summary>Raises the <see cref="PropertyChanged"/> event.</summary>
    /// <param name="e">The event data to pass to each subscribed handler.</param>
    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e) => PropertyChangedCore?.Invoke(this, e);
}

#nullable restore annotations
