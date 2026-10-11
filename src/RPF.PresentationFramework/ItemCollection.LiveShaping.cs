// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Composes retained live-shaping requests with the capabilities of the current view.</summary>
public sealed partial class ItemCollection
{
    /// <summary>Retains sorting requests only when used.</summary>
    private LiveState? _liveSorting;

    /// <summary>Retains filtering requests only when used.</summary>
    private LiveState? _liveFiltering;

    /// <summary>Retains grouping requests only when used.</summary>
    private LiveState? _liveGrouping;

    /// <summary>Identifies one independent live-shaping channel.</summary>
    private enum LiveKind
    {
        /// <summary>Live sorting.</summary>
        Sorting,

        /// <summary>Live filtering.</summary>
        Filtering,

        /// <summary>Live grouping.</summary>
        Grouping,
    }

    /// <inheritdoc/>
    public bool CanChangeLiveSorting => CurrentLiveView?.CanChangeLiveSorting == true;

    /// <inheritdoc/>
    public bool CanChangeLiveFiltering => CurrentLiveView?.CanChangeLiveFiltering == true;

    /// <inheritdoc/>
    public bool CanChangeLiveGrouping => CurrentLiveView?.CanChangeLiveGrouping == true;

    /// <inheritdoc/>
    public bool? IsLiveSorting
    {
        get => CurrentLiveView?.IsLiveSorting;
        set => SetLiveRequest(LiveKind.Sorting, value);
    }

    /// <inheritdoc/>
    public bool? IsLiveFiltering
    {
        get => CurrentLiveView?.IsLiveFiltering;
        set => SetLiveRequest(LiveKind.Filtering, value);
    }

    /// <inheritdoc/>
    public bool? IsLiveGrouping
    {
        get => CurrentLiveView?.IsLiveGrouping;
        set => SetLiveRequest(LiveKind.Grouping, value);
    }

    /// <inheritdoc/>
    public ObservableCollection<string> LiveSortingProperties => GetLiveProperties(LiveKind.Sorting);

    /// <inheritdoc/>
    public ObservableCollection<string> LiveFilteringProperties => GetLiveProperties(LiveKind.Filtering);

    /// <inheritdoc/>
    public ObservableCollection<string> LiveGroupingProperties => GetLiveProperties(LiveKind.Grouping);

    /// <summary>Gets actual external live support while keeping direct local storage's native capabilities.</summary>
    private ICollectionViewLiveShaping? CurrentLiveView => _isUsingItemsSource ? StoredCollectionView as ICollectionViewLiveShaping : null;

    /// <summary>Reads a view's property-list channel without retaining the publisher.</summary>
    /// <param name="view">The actual view.</param>
    /// <param name="kind">The requested channel.</param>
    /// <returns>The view's observable property list.</returns>
    private static ObservableCollection<string> ViewLiveProperties(ICollectionViewLiveShaping view, LiveKind kind) => kind switch
    {
        LiveKind.Sorting => view.LiveSortingProperties,
        LiveKind.Filtering => view.LiveFilteringProperties,
        LiveKind.Grouping => view.LiveGroupingProperties,
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>Applies a requested setting only when the view permits changing that channel.</summary>
    /// <param name="view">The actual view.</param>
    /// <param name="kind">The requested channel.</param>
    /// <param name="value">The requested nullable state.</param>
    private static void ApplyLiveRequest(ICollectionViewLiveShaping view, LiveKind kind, bool? value)
    {
        if (kind == LiveKind.Sorting && view.CanChangeLiveSorting)
        {
            view.IsLiveSorting = value;
        }
        else if (kind == LiveKind.Filtering && view.CanChangeLiveFiltering)
        {
            view.IsLiveFiltering = value;
        }
        else if (kind == LiveKind.Grouping && view.CanChangeLiveGrouping)
        {
            view.IsLiveGrouping = value;
        }
    }

    /// <summary>Returns a retained channel without allocating unrelated shaping state.</summary>
    /// <param name="kind">The requested channel.</param>
    /// <returns>The channel state.</returns>
    private LiveState GetLiveState(LiveKind kind) => kind switch
    {
        LiveKind.Sorting => _liveSorting ??= new(),
        LiveKind.Filtering => _liveFiltering ??= new(),
        LiveKind.Grouping => _liveGrouping ??= new(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>Returns existing channel state without manufacturing it.</summary>
    /// <param name="kind">The requested channel.</param>
    /// <returns>The channel state when used.</returns>
    private LiveState? ExistingLiveState(LiveKind kind) => kind switch
    {
        LiveKind.Sorting => _liveSorting,
        LiveKind.Filtering => _liveFiltering,
        LiveKind.Grouping => _liveGrouping,
        _ => null,
    };

    /// <summary>Stores requested live state even when the current view cannot apply it.</summary>
    /// <param name="kind">The requested channel.</param>
    /// <param name="value">The requested state.</param>
    private void SetLiveRequest(LiveKind kind, bool? value)
    {
        GetLiveState(kind).Requested = value;
        if (CurrentLiveView is not { } live)
        {
            return;
        }

        ApplyLiveRequest(live, kind, value);
    }

    /// <summary>Returns the stable owner property list and observes subsequent owner edits.</summary>
    /// <param name="kind">The requested channel.</param>
    /// <returns>The owner property list.</returns>
    private ObservableCollection<string> GetLiveProperties(LiveKind kind)
    {
        var state = GetLiveState(kind);
        if (state.Properties is not null)
        {
            return state.Properties;
        }

        state.Properties = [];
        if (CurrentLiveView is { } live)
        {
            CopyDescriptions(ViewLiveProperties(live, kind), state.Properties);
        }

        state.Properties.CollectionChanged += OwnerLivePropertiesChanged;
        return state.Properties;
    }

    /// <summary>Mirrors an owner property-list edit into the current live view.</summary>
    /// <param name="sender">The stable owner property list.</param>
    /// <param name="args">The list change.</param>
    private void OwnerLivePropertiesChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (_synchronizingShaping)
        {
            return;
        }

        var kind = LiveKind.Grouping;
        if (ReferenceEquals(_liveSorting?.Properties, sender))
        {
            kind = LiveKind.Sorting;
        }
        else if (ReferenceEquals(_liveFiltering?.Properties, sender))
        {
            kind = LiveKind.Filtering;
        }

        var state = GetLiveState(kind);
        state.IsPropertiesSet = true;
        if (CurrentLiveView is not { } live)
        {
            return;
        }

        _synchronizingShaping = true;
        try
        {
            CopyDescriptions(state.Properties!, ViewLiveProperties(live, kind));
        }
        finally
        {
            _synchronizingShaping = false;
        }
    }

    /// <summary>Transfers retained requests and property-list direction to an incoming view.</summary>
    /// <param name="view">The incoming actual view.</param>
    private void ApplyLiveShaping(ICollectionView view)
    {
        if (!_isUsingItemsSource || view is not ICollectionViewLiveShaping live)
        {
            return;
        }

        ApplyLiveChannel(live, LiveKind.Sorting);
        ApplyLiveChannel(live, LiveKind.Filtering);
        ApplyLiveChannel(live, LiveKind.Grouping);
    }

    /// <summary>Transfers one independent live channel during ordinary shaping synchronization.</summary>
    /// <param name="view">The incoming live view.</param>
    /// <param name="kind">The requested channel.</param>
    private void ApplyLiveChannel(ICollectionViewLiveShaping view, LiveKind kind)
    {
        if (ExistingLiveState(kind) is not { } state)
        {
            return;
        }

        if (state.Requested is not null)
        {
            ApplyLiveRequest(view, kind, state.Requested);
        }

        if (state.Properties is null)
        {
            return;
        }

        if (state.IsPropertiesSet)
        {
            CopyDescriptions(state.Properties, ViewLiveProperties(view, kind));
        }
        else
        {
            CopyDescriptions(ViewLiveProperties(view, kind), state.Properties);
        }
    }

    /// <summary>Adopts external property-list edits without changing owner list identity.</summary>
    /// <param name="view">The actual publisher.</param>
    /// <param name="kind">The changed channel.</param>
    private void CopyViewLiveProperties(ICollectionView view, LiveKind kind)
    {
        if (_synchronizingShaping || !ReferenceEquals(view, StoredCollectionView) || CurrentLiveView is not { } live || ExistingLiveState(kind)?.Properties is not { } properties)
        {
            return;
        }

        _synchronizingShaping = true;
        try
        {
            CopyDescriptions(ViewLiveProperties(live, kind), properties);
            GetLiveState(kind).IsPropertiesSet = false;
        }
        finally
        {
            _synchronizingShaping = false;
        }
    }

    /// <summary>Retains one lazily allocated channel independently of current view identity.</summary>
    private sealed class LiveState
    {
        /// <summary>Gets or sets the requested actual live state.</summary>
        internal bool? Requested { get; set; }

        /// <summary>Gets or sets the stable owner property list, once requested.</summary>
        internal ObservableCollection<string>? Properties { get; set; }

        /// <summary>Gets or sets whether owner edits govern the next replacement.</summary>
        internal bool IsPropertiesSet { get; set; }
    }
}
