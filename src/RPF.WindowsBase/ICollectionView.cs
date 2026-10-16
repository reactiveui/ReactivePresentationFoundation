// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.ComponentModel;

/// <summary>Defines collection-view filtering, sorting, grouping and current-item contracts.</summary>
#nullable disable annotations
public interface ICollectionView : IEnumerable, INotifyCollectionChanged
{
    /// <summary>Occurs after the current item changes.</summary>
    event EventHandler CurrentChanged;

    /// <summary>Occurs before the current item changes and permits cancellation.</summary>
    [SuppressMessage("Style", "SST2304", Justification = "Preserves the canonical CurrentChangingEventHandler contract.")]
    [SuppressMessage("Style", "RCS1159", Justification = "Preserves the canonical CurrentChangingEventHandler contract.")]
    event CurrentChangingEventHandler CurrentChanging;

    /// <summary>Gets or sets the culture used by view operations.</summary>
    CultureInfo Culture { get; set; }

    /// <summary>Gets the underlying source collection.</summary>
    IEnumerable SourceCollection { get; }

    /// <summary>Gets or sets the callback that determines which items belong in the view.</summary>
    Predicate<object> Filter { get; set; }

    /// <summary>Gets whether the view supports filtering.</summary>
    bool CanFilter { get; }

    /// <summary>Gets the collection of sort criteria.</summary>
    SortDescriptionCollection SortDescriptions { get; }

    /// <summary>Gets whether the view supports sorting.</summary>
    bool CanSort { get; }

    /// <summary>Gets whether the view supports grouping.</summary>
    bool CanGroup { get; }

    /// <summary>Gets the collection of group descriptions.</summary>
    ObservableCollection<GroupDescription> GroupDescriptions { get; }

    /// <summary>Gets the top-level groups.</summary>
    ReadOnlyObservableCollection<object> Groups { get; }

    /// <summary>Gets whether the view contains no items.</summary>
    bool IsEmpty { get; }

    /// <summary>Gets the current item, or null when there is no current item.</summary>
    object CurrentItem { get; }

    /// <summary>Gets the position of the current item.</summary>
    int CurrentPosition { get; }

    /// <summary>Gets whether the current item is beyond the end of the view.</summary>
    bool IsCurrentAfterLast { get; }

    /// <summary>Gets whether the current item is before the beginning of the view.</summary>
    bool IsCurrentBeforeFirst { get; }

    /// <summary>Determines whether an item belongs in the view.</summary>
    /// <param name="item">The item to inspect.</param>
    /// <returns>Whether the item belongs in the view.</returns>
    bool Contains(object item);

    /// <summary>Enters a cycle that delays automatic view refresh.</summary>
    /// <returns>The token that ends the defer cycle when disposed.</returns>
    IDisposable DeferRefresh();

    /// <summary>Sets the supplied item as the current item.</summary>
    /// <param name="item">The item to make current.</param>
    /// <returns>Whether the resulting current item belongs in the view.</returns>
    bool MoveCurrentTo(object item);

    /// <summary>Moves the current item to the first item.</summary>
    /// <returns>Whether the resulting current item belongs in the view.</returns>
    bool MoveCurrentToFirst();

    /// <summary>Moves the current item to the last item.</summary>
    /// <returns>Whether the resulting current item belongs in the view.</returns>
    bool MoveCurrentToLast();

    /// <summary>Moves the current item to the next item.</summary>
    /// <returns>Whether the resulting current item belongs in the view.</returns>
    bool MoveCurrentToNext();

    /// <summary>Moves the current item to the supplied position.</summary>
    /// <param name="position">The position to make current.</param>
    /// <returns>Whether the resulting current item belongs in the view.</returns>
    bool MoveCurrentToPosition(int position);

    /// <summary>Moves the current item to the previous item.</summary>
    /// <returns>Whether the resulting current item belongs in the view.</returns>
    bool MoveCurrentToPrevious();

    /// <summary>Recreates the view.</summary>
    void Refresh();
}
#nullable restore annotations
