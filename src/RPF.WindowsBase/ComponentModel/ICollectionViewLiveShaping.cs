// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable disable

namespace System.ComponentModel;

/// <summary>Exposes a collection view's live sorting, filtering, and grouping settings.</summary>
public interface ICollectionViewLiveShaping
{
    /// <summary>Gets a value indicating whether live sorting can be changed.</summary>
    bool CanChangeLiveSorting { get; }

    /// <summary>Gets a value indicating whether live filtering can be changed.</summary>
    bool CanChangeLiveFiltering { get; }

    /// <summary>Gets a value indicating whether live grouping can be changed.</summary>
    bool CanChangeLiveGrouping { get; }

    /// <summary>Gets or sets a value indicating whether live sorting is enabled.</summary>
    bool? IsLiveSorting { get; set; }

    /// <summary>Gets or sets a value indicating whether live filtering is enabled.</summary>
    bool? IsLiveFiltering { get; set; }

    /// <summary>Gets or sets a value indicating whether live grouping is enabled.</summary>
    bool? IsLiveGrouping { get; set; }

    /// <summary>Gets the property names that participate in live sorting.</summary>
    System.Collections.ObjectModel.ObservableCollection<string> LiveSortingProperties { get; }

    /// <summary>Gets the property names that participate in live filtering.</summary>
    System.Collections.ObjectModel.ObservableCollection<string> LiveFilteringProperties { get; }

    /// <summary>Gets the property names that participate in live grouping.</summary>
    System.Collections.ObjectModel.ObservableCollection<string> LiveGroupingProperties { get; }
}
