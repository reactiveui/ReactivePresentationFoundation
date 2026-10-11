// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace System.Windows.Data;

/// <summary>Forwards live shaping when the original view supports it.</summary>
#nullable disable annotations
internal sealed partial class CollectionViewProxy
{
    /// <summary>Retains the unused live-sorting property list for unsupported views.</summary>
    private ObservableCollection<string> _liveSortingProperties;

    /// <summary>Retains the unused live-filtering property list for unsupported views.</summary>
    private ObservableCollection<string> _liveFilteringProperties;

    /// <summary>Retains the unused live-grouping property list for unsupported views.</summary>
    private ObservableCollection<string> _liveGroupingProperties;

    /// <inheritdoc/>
    bool ICollectionViewLiveShaping.CanChangeLiveSorting => (ProxiedView as ICollectionViewLiveShaping)?.CanChangeLiveSorting == true;

    /// <inheritdoc/>
    bool ICollectionViewLiveShaping.CanChangeLiveFiltering => (ProxiedView as ICollectionViewLiveShaping)?.CanChangeLiveFiltering == true;

    /// <inheritdoc/>
    bool ICollectionViewLiveShaping.CanChangeLiveGrouping => (ProxiedView as ICollectionViewLiveShaping)?.CanChangeLiveGrouping == true;

    /// <inheritdoc/>
    bool? ICollectionViewLiveShaping.IsLiveSorting
    {
        get => (ProxiedView as ICollectionViewLiveShaping)?.IsLiveSorting;
        set => GetLiveShapingView(nameof(ICollectionViewLiveShaping.IsLiveSorting), nameof(ICollectionViewLiveShaping.CanChangeLiveSorting)).IsLiveSorting = value;
    }

    /// <inheritdoc/>
    bool? ICollectionViewLiveShaping.IsLiveFiltering
    {
        get => (ProxiedView as ICollectionViewLiveShaping)?.IsLiveFiltering;
        set => GetLiveShapingView(nameof(ICollectionViewLiveShaping.IsLiveFiltering), nameof(ICollectionViewLiveShaping.CanChangeLiveFiltering)).IsLiveFiltering = value;
    }

    /// <inheritdoc/>
    bool? ICollectionViewLiveShaping.IsLiveGrouping
    {
        get => (ProxiedView as ICollectionViewLiveShaping)?.IsLiveGrouping;
        set => GetLiveShapingView(nameof(ICollectionViewLiveShaping.IsLiveGrouping), nameof(ICollectionViewLiveShaping.CanChangeLiveGrouping)).IsLiveGrouping = value;
    }

    /// <inheritdoc/>
    ObservableCollection<string> ICollectionViewLiveShaping.LiveSortingProperties =>
        (ProxiedView as ICollectionViewLiveShaping)?.LiveSortingProperties ?? (_liveSortingProperties ??= []);

    /// <inheritdoc/>
    ObservableCollection<string> ICollectionViewLiveShaping.LiveFilteringProperties =>
        (ProxiedView as ICollectionViewLiveShaping)?.LiveFilteringProperties ?? (_liveFilteringProperties ??= []);

    /// <inheritdoc/>
    ObservableCollection<string> ICollectionViewLiveShaping.LiveGroupingProperties =>
        (ProxiedView as ICollectionViewLiveShaping)?.LiveGroupingProperties ?? (_liveGroupingProperties ??= []);

    /// <summary>Gets live shaping or rejects a change to an unsupported capability.</summary>
    /// <param name="member">The live-shaping setting to change.</param>
    /// <param name="capability">The capability required to change the setting.</param>
    /// <returns>The original live-shaping interface.</returns>
    private ICollectionViewLiveShaping GetLiveShapingView(string member, string capability) =>
        ProxiedView as ICollectionViewLiveShaping ?? throw new InvalidOperationException($"Cannot set '{member}' property when '{capability}' property is false.");
}
#nullable restore annotations
