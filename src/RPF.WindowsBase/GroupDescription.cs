// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.ComponentModel;

/// <summary>Describes group membership, explicit group names and group ordering criteria.</summary>
#nullable disable annotations
public abstract class GroupDescription : INotifyPropertyChanged
#nullable restore annotations
{
    /// <summary>The names owned by this description once requested.</summary>
    private ObservableCollection<object>? _groupNames;

    /// <summary>The current ordering criteria, distinct from detached escaped collections.</summary>
    private SortDescriptionCollection? _sortDescriptions;

    /// <summary>The accepted custom ordering comparer, when present.</summary>
    private IComparer? _customSort;

    /// <summary>The subscribers shared by protected and interface event routes.</summary>
    private PropertyChangedEventHandler? _propertyChanged;

    /// <summary>Initializes a new instance of the <see cref="GroupDescription"/> class.</summary>
    protected GroupDescription()
    {
    }

    /// <summary>Occurs after a group-description property changes.</summary>
    [SuppressMessage("Style", "SST2304", Justification = "The canonical virtual event uses PropertyChangedEventHandler.")]
    [SuppressMessage("Style", "RCS1159", Justification = "Preserves the canonical delegate on the overridable protected event.")]
#nullable disable annotations
    protected virtual event PropertyChangedEventHandler PropertyChanged
#nullable restore annotations
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }

#nullable disable annotations
    event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
#nullable restore annotations
    {
        add => PropertyChanged += value;
        remove => PropertyChanged -= value;
    }

    /// <summary>Gets or sets the custom comparer, discarding the current sort-criteria association on every write.</summary>
#nullable disable annotations
    public IComparer CustomSort
#nullable restore annotations
    {
        get => _customSort;
        set
        {
            _customSort = value;
            if (_sortDescriptions is not null)
            {
                ((INotifyCollectionChanged)_sortDescriptions).CollectionChanged -= OnSortDescriptionsChanged;
                _sortDescriptions = null;
                OnPropertyChanged(new(nameof(SortDescriptions)));
            }

            OnPropertyChanged(new(nameof(CustomSort)));
        }
    }

    /// <summary>Gets the explicit group names owned by this description.</summary>
#nullable disable annotations
    public ObservableCollection<object> GroupNames
#nullable restore annotations
    {
        get
        {
            if (_groupNames is null)
            {
                _groupNames = [];
                _groupNames.CollectionChanged += OnGroupNamesChanged;
            }

            return _groupNames;
        }
    }

    /// <summary>Gets the current sort criteria, creating and publishing a new association after a reset.</summary>
#nullable disable annotations
    public SortDescriptionCollection SortDescriptions
#nullable restore annotations
    {
        get
        {
            if (_sortDescriptions is null)
            {
                _sortDescriptions = [];
                ((INotifyCollectionChanged)_sortDescriptions).CollectionChanged += OnSortDescriptionsChanged;
                OnPropertyChanged(new(nameof(SortDescriptions)));
            }

            return _sortDescriptions;
        }
    }

    /// <summary>Returns the group name for an item at the requested level and culture.</summary>
    /// <param name="item">The item to classify.</param>
    /// <param name="level">The grouping level.</param>
    /// <param name="culture">The culture supplied by the grouping consumer.</param>
    /// <returns>The derived description's group name.</returns>
#nullable disable annotations
    public abstract object GroupNameFromItem(object item, int level, CultureInfo culture);
#nullable restore annotations

    /// <summary>Compares group names using null-safe object equality with the group name on the left.</summary>
    /// <param name="groupName">The existing group name.</param>
    /// <param name="itemName">The candidate item's group name.</param>
    /// <returns>Whether the names match.</returns>
#nullable disable annotations
    public virtual bool NamesMatch(object groupName, object itemName)
#nullable restore annotations
        => Equals(groupName, itemName);

    /// <summary>Reports whether explicit group names are currently present without initializing a collection.</summary>
    /// <returns>Whether the names should be serialized.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeGroupNames() => _groupNames is { Count: > 0 };

    /// <summary>Reports whether current sort criteria are present without initializing a collection.</summary>
    /// <returns>Whether the criteria should be serialized.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeSortDescriptions() => _sortDescriptions is { Count: > 0 };

    /// <summary>Publishes the supplied property-change arguments to the captured subscribers.</summary>
    /// <param name="e">The original event arguments, including an explicitly supplied null.</param>
#nullable disable annotations
    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e)
#nullable restore annotations
    {
        var handler = _propertyChanged;
        handler?.Invoke(this, e);
    }

    /// <summary>Publishes an already accepted names mutation.</summary>
    /// <param name="sender">The owned names collection.</param>
    /// <param name="e">The accepted mutation.</param>
    private void OnGroupNamesChanged(object? sender, NotifyCollectionChangedEventArgs e) => OnPropertyChanged(new(nameof(GroupNames)));

    /// <summary>Accepts the current criteria over a custom comparer before notifying consumers.</summary>
    /// <param name="sender">The currently associated criteria collection.</param>
    /// <param name="e">The accepted mutation.</param>
    private void OnSortDescriptionsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_sortDescriptions!.Count > 0 && _customSort is not null)
        {
            _customSort = null;
            OnPropertyChanged(new(nameof(CustomSort)));
        }

        OnPropertyChanged(new(nameof(SortDescriptions)));
    }
}
