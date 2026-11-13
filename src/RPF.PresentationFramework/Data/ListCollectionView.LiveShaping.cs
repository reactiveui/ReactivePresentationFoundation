// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace System.Windows.Data;

/// <summary>Observes the property paths participating in live projection maintenance.</summary>
public partial class ListCollectionView : ICollectionViewLiveShaping
{
    /// <summary>Owns observations once per source reference, including excluded items.</summary>
    private readonly Dictionary<object, List<LivePathObserver>> _liveObservers = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Retains the former filtered list's subscriptions without keeping removed sources alive.</summary>
    private readonly ConditionalWeakTable<object, List<LivePathObserver>> _clearedLiveFilterObservers = new();

    /// <summary>Tracks add occurrences excluded from the live filter list during completion or after rejection.</summary>
    private readonly HashSet<long> _excludedLiveFilterAdds = [];

    /// <summary>Tracks passing add occurrences while their observations are being established.</summary>
    private readonly HashSet<long> _observingLiveFilterAdds = [];

    /// <summary>Combines property changes before the next dispatcher restoration.</summary>
    private readonly Dictionary<object, LiveModes> _liveDirtyItems = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Retains eligible grouping occurrences independently of later filter admission.</summary>
    private readonly Dictionary<long, CollectionViewProjection.Entry> _liveGroupDebt = [];

    /// <summary>Retains the effective property-path configuration.</summary>
    private Dictionary<string, LiveModes> _liveObservedPaths = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Stores the stable sorting property list.</summary>
    private ObservableCollection<string>? _liveSortingProperties;

    /// <summary>Stores the stable filtering property list.</summary>
    private ObservableCollection<string>? _liveFilteringProperties;

    /// <summary>Stores the stable grouping property list.</summary>
    private ObservableCollection<string>? _liveGroupingProperties;

    /// <summary>Stores the enabled live channels independently of their public nullable signatures.</summary>
    private LiveModes _liveModes;

    /// <summary>Invalidates proposals after owner-thread property notifications or configuration changes.</summary>
    private long _liveVersion;

    /// <summary>Invalidates publications when live-shaping configuration changes.</summary>
    private long _liveConfigurationVersion;

    /// <summary>Identifies the current weak dispatcher restoration ticket.</summary>
    private LiveRestoreTicket? _liveRestoreTicket;

    /// <summary>Serializes callbacks invoked by application property getters and event accessors.</summary>
    private bool _synchronizingLiveObservers;

    /// <summary>Requests another reconciliation after an application callback changed the source or configuration.</summary>
    private bool _liveObserversNeedSync;

    /// <summary>Tracks refresh frames that still expose their old local list during observer removal.</summary>
    private bool _retiringLiveRefreshObservers;

    /// <summary>Identifies the live channels affected by one property notification.</summary>
    [Flags]
    private enum LiveModes
    {
        /// <summary>No live channel is affected.</summary>
        None = 0,

        /// <summary>The item's sorted position may have changed.</summary>
        Sorting = 1,

        /// <summary>The item's inclusion may have changed.</summary>
        Filtering = 2,

        /// <summary>The item's group membership may have changed.</summary>
        Grouping = 4,
    }

    /// <summary>Gets whether live sorting can be enabled or disabled.</summary>
    public bool CanChangeLiveSorting => true;

    /// <summary>Gets whether live filtering can be enabled or disabled.</summary>
    public bool CanChangeLiveFiltering => true;

    /// <summary>Gets whether live grouping can be enabled or disabled.</summary>
    public bool CanChangeLiveGrouping => true;

    /// <summary>Gets or sets whether observed property changes restore sorted positions.</summary>
    public bool? IsLiveSorting
    {
        get => (_liveModes & LiveModes.Sorting) != 0;
        set => SetLiveMode(LiveModes.Sorting, value, nameof(IsLiveSorting));
    }

    /// <summary>Gets or sets whether observed property changes restore filter inclusion.</summary>
    public bool? IsLiveFiltering
    {
        get => (_liveModes & LiveModes.Filtering) != 0;
        set => SetLiveMode(LiveModes.Filtering, value, nameof(IsLiveFiltering));
    }

    /// <summary>Gets or sets whether observed property changes restore group membership.</summary>
    public bool? IsLiveGrouping
    {
        get => (_liveModes & LiveModes.Grouping) != 0;
        set => SetLiveMode(LiveModes.Grouping, value, nameof(IsLiveGrouping));
    }

    /// <summary>Gets the sorting paths, with sort-description paths used when this list is empty.</summary>
    public ObservableCollection<string> LiveSortingProperties => GetLiveProperties(ref _liveSortingProperties);

    /// <summary>Gets the explicitly observed filtering paths.</summary>
    public ObservableCollection<string> LiveFilteringProperties => GetLiveProperties(ref _liveFilteringProperties);

    /// <summary>Gets the grouping paths, with property-group paths used when this list is empty.</summary>
    public ObservableCollection<string> LiveGroupingProperties => GetLiveProperties(ref _liveGroupingProperties);

    /// <summary>Gets whether the ungrouped local list uses only live filtering.</summary>
    private bool UsesUngroupedLiveFilter => _liveModes == LiveModes.Filtering && Groups is null && UsesPendingLocalList;

    /// <summary>Merges the modes requested for each valid explicit path.</summary>
    /// <param name="paths">The merged path dictionary.</param>
    /// <param name="properties">The public path entries.</param>
    /// <param name="mode">The requesting channel.</param>
    private static void AddLivePaths(Dictionary<string, LiveModes> paths, IEnumerable<string> properties, LiveModes mode)
    {
        foreach (var path in properties)
        {
            AddLivePath(paths, path, mode);
        }
    }

    /// <summary>Combines duplicate paths without rejecting legal empty public-list entries.</summary>
    /// <param name="paths">The merged path dictionary.</param>
    /// <param name="path">The candidate path.</param>
    /// <param name="mode">The requesting channel.</param>
    private static void AddLivePath(Dictionary<string, LiveModes> paths, string? path, LiveModes mode)
    {
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        _ = paths.TryGetValue(path, out var previous);
        paths[path] = previous | mode;
    }

    /// <summary>Releases all observations while preserving the first cleanup failure.</summary>
    /// <param name="observers">The retired source observations.</param>
    private void DisposeLiveObservers(IEnumerable<LivePathObserver> observers)
    {
        ExceptionDispatchInfo? failure = null;
        foreach (var observer in observers)
        {
            if (_clearedLiveFilterObservers.TryGetValue(observer.Item, out var retained) && retained.Contains(observer))
            {
                continue;
            }

            try
            {
                observer.Dispose();
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Changes an enabled channel without refreshing unrelated projection state.</summary>
    /// <param name="mode">The requested channel.</param>
    /// <param name="value">The non-null public flag.</param>
    /// <param name="propertyName">The public notification name.</param>
    private void SetLiveMode(LiveModes mode, bool? value, string propertyName)
    {
        if (value is not bool enabled)
        {
            throw new ArgumentNullException(nameof(value));
        }

        VerifyAccess();
        if (((_liveModes & mode) != 0) == enabled)
        {
            return;
        }

        _liveModes = enabled ? _liveModes | mode : _liveModes & ~mode;
        _liveVersion++;
        _liveConfigurationVersion++;
        RebuildLiveConfiguration();
        SyncLiveObservers();
        OnPropertyChanged(new(propertyName));
    }

    /// <summary>Creates a stable property list with a weak receiving edge.</summary>
    /// <param name="properties">The retained list slot.</param>
    /// <returns>The stable public collection.</returns>
    private ObservableCollection<string> GetLiveProperties(ref ObservableCollection<string>? properties)
    {
        if (properties is null)
        {
            properties = [];
            properties.CollectionChanged += new LivePropertiesListener(this).Changed;
        }

        return properties;
    }

    /// <summary>Reconciles observers against the complete owner-thread source occurrence snapshot.</summary>
    private void SyncLiveObservers()
    {
        VerifyAccess();
        if (_synchronizingLiveObservers)
        {
            _liveObserversNeedSync = true;
            return;
        }

        _synchronizingLiveObservers = true;
        try
        {
            for (var pass = 0; pass < MaximumSourceProjectionPasses; pass++)
            {
                _liveObserversNeedSync = false;
                ReconcileLiveObservers();
                if (!_liveObserversNeedSync)
                {
                    return;
                }
            }

            throw new InvalidOperationException("Live property observations did not settle after repeated source changes.");
        }
        finally
        {
            _synchronizingLiveObservers = false;
        }
    }

    /// <summary>Reconciles one immutable path and source-reference snapshot.</summary>
    private void ReconcileLiveObservers()
    {
        if (_excludedLiveFilterAdds.Count != 0)
        {
            _ = _excludedLiveFilterAdds.RemoveWhere(IsSourceGroupAdmissionRemoved);
        }

        var paths = GetLivePaths();
        if (!SameLivePaths(paths))
        {
            _liveVersion++;
            _liveConfigurationVersion++;
            _liveObservedPaths = paths;
            RetireLiveObservers();
        }

        var items = GetLiveSourceItems(paths.Count != 0);
        RetireMissingLiveObservers(items);
        RemoveMissingLiveDirtyItems(items);
        RemoveMissingLiveGroupDebt();
        ObserveLiveItems(items, paths);
    }

    /// <summary>Captures every source reference requiring observation.</summary>
    /// <param name="hasPaths">Whether any path is currently observed.</param>
    /// <returns>The source reference snapshot.</returns>
    private HashSet<object> GetLiveSourceItems(bool hasPaths)
    {
        HashSet<object> items = [with(comparer: ReferenceEqualityComparer.Instance)];
        if (!hasPaths)
        {
            return items;
        }

        foreach (var entry in _projection.SourceEntries)
        {
            if (entry.Item is not null && !IsPendingLiveObservation(entry) &&
                (!IsExcludedLiveFilterAdd(entry.Identity) || _observingLiveFilterAdds.Contains(entry.Identity)))
            {
                _ = items.Add(entry.Item);
            }
        }

        return items;
    }

    /// <summary>Identifies the pending occurrence excluded from the ungrouped live list.</summary>
    /// <param name="entry">The source occurrence.</param>
    /// <returns>Whether the occurrence belongs to the pending decoration.</returns>
    private bool IsPendingLiveObservation(CollectionViewProjection.Entry entry) =>
        IsPendingLiveSortEntry(entry) || (UsesUngroupedLiveFilter && entry.Identity == _newItemIdentity &&
            (IsAddingNew || _pendingCompletion?.DeferredAdd == true));

    /// <summary>Identifies the pending decoration outside the ungrouped live sort list.</summary>
    /// <param name="entry">The source occurrence.</param>
    /// <returns>Whether the occurrence belongs to the pending decoration.</returns>
    private bool IsPendingLiveSortEntry(CollectionViewProjection.Entry entry) =>
        UsesUngroupedLiveSort && IsAddingNew && entry.Identity == _newItemIdentity;

    /// <summary>Checks whether this occurrence has yet to enter the live filter list.</summary>
    /// <param name="identity">The source occurrence identity.</param>
    /// <returns>Whether the occurrence is excluded.</returns>
    private bool IsExcludedLiveFilterAdd(long identity) => UsesUngroupedLiveFilter && _excludedLiveFilterAdds.Contains(identity);

    /// <summary>Keeps a pending occurrence excluded while transaction completion callbacks run.</summary>
    /// <param name="identity">The pending occurrence.</param>
    /// <returns>The pending decoration's old rank, or null if this is a different kind of completion.</returns>
    private LiveFilterCompletion? BeginLiveFilterAddCompletion(long identity)
    {
        if (!UsesUngroupedLiveFilter)
        {
            return null;
        }

        _ = _excludedLiveFilterAdds.Add(identity);
        var index = FindViewIdentity(identity);
        if (index >= 0)
        {
            var next = new List<CollectionViewProjection.Entry>(_viewEntries);
            next.RemoveAt(index);
            InstallPendingEntries(next);
        }

        return new(index, FindSourceIndex(identity));
    }

    /// <summary>Completes a pending add without reevaluating unrelated filter membership.</summary>
    /// <param name="identity">The source occurrence being committed.</param>
    /// <param name="item">The committed transaction item.</param>
    /// <param name="pendingIndex">The old pending rank for a completion owned by the live filter list.</param>
    /// <returns>Whether the live filter list completed the transaction.</returns>
    private bool TryCommitLiveFilterNew(long identity, object item, LiveFilterCompletion? pendingIndex)
    {
        if (pendingIndex is not { } completion)
        {
            return false;
        }

        if (!UsesUngroupedLiveFilter)
        {
            _ = _excludedLiveFilterAdds.Remove(identity);
            return false;
        }

        ValidateLiveFilterCommitSource(item, completion.SourceIndex);
        CommitLiveFilterNew(identity, completion.ViewIndex);
        return true;
    }

    /// <summary>Validates the source slot captured before transaction-end callbacks.</summary>
    /// <param name="item">The committed transaction item.</param>
    /// <param name="index">The original source position.</param>
    private void ValidateLiveFilterCommitSource(object item, int index)
    {
        IList source = AllowsCrossThreadChanges ? _shadowCollection : SourceList;
        if (index < 0)
        {
            if (source.IndexOf(item) < 0)
            {
                throw new InvalidOperationException("A collection Add event refers to item that does not belong to collection.");
            }

            return;
        }

        if (index > source.Count)
        {
            throw new InvalidOperationException($"'{index}' index in collection change event is not valid for collection of size '{source.Count}'.");
        }

        if (ItemsEqual(item, source[index]))
        {
            return;
        }

        throw new InvalidOperationException($"Added item does not appear at given index '{index}'.");
    }

    /// <summary>Evaluates and observes the committed occurrence before publishing it.</summary>
    /// <param name="identity">The source occurrence being committed.</param>
    /// <param name="oldIndex">The pending rank before transaction-end callbacks.</param>
    private void CommitLiveFilterNew(long identity, int oldIndex)
    {
        var index = FindSourceIndex(identity);
        if (index < 0 || !IsExcludedLiveFilterAdd(identity))
        {
            return;
        }

        var entry = _projection.SourceEntries[index];
        var included = PassesFilter(entry.Item);
        if (included && IsExcludedLiveFilterAdd(identity) && FindSourceIndex(identity) >= 0)
        {
            _ = _observingLiveFilterAdds.Add(identity);
            try
            {
                SyncLiveObservers();
            }
            finally
            {
                _ = _observingLiveFilterAdds.Remove(identity);
            }
        }

        PublishLiveFilterNew(entry, included, oldIndex);
    }

    /// <summary>Publishes the result against the latest view after filter and subscription callbacks.</summary>
    /// <param name="entry">The committed source occurrence.</param>
    /// <param name="included">Whether the predicate accepted the occurrence.</param>
    /// <param name="oldIndex">The pending rank before transaction-end callbacks.</param>
    private void PublishLiveFilterNew(CollectionViewProjection.Entry entry, bool included, int oldIndex)
    {
        for (var pass = 0; pass < MaximumSourceProjectionPasses; pass++)
        {
            var version = _projection.Version;
            if (!IsSourceVersionCurrent(version) || FindSourceIndex(entry.Identity) < 0)
            {
                return;
            }

            if (!UsesUngroupedLiveFilter)
            {
                _ = _excludedLiveFilterAdds.Remove(entry.Identity);
                RebuildProjectionWithDelta();
                return;
            }

            if (!included)
            {
                if (oldIndex >= 0)
                {
                    PublishPendingCompletionRemoveChange(entry.Item, oldIndex, _viewEntries.Count + 1);
                }

                return;
            }

            var oldEntries = _viewEntries;
            var next = new List<CollectionViewProjection.Entry>(oldEntries);
            var liveVersion = _liveVersion;
            var configurationVersion = _liveConfigurationVersion;
            var newIndex = FindLiveInsertionIndex(next, entry);
            next.Insert(newIndex, entry);

            if (!IsProjectionProposalCurrent(version, liveVersion, configurationVersion) || !ReferenceEquals(oldEntries, _viewEntries))
            {
                continue;
            }

            _ = _excludedLiveFilterAdds.Remove(entry.Identity);
            PublishAcceptedLiveFilterNew(entry, next, oldIndex, newIndex, version);
            return;
        }

        throw new InvalidOperationException("Collection view source callbacks contain an unstable feedback cycle.");
    }

    /// <summary>Publishes a successful admission as a move from the previous pending rank.</summary>
    /// <param name="entry">The accepted source occurrence.</param>
    /// <param name="next">The accepted projection.</param>
    /// <param name="oldIndex">The pending decoration's old rank.</param>
    /// <param name="newIndex">The ordinary item's final rank.</param>
    /// <param name="version">The source generation owning the publication.</param>
    private void PublishAcceptedLiveFilterNew(CollectionViewProjection.Entry entry, List<CollectionViewProjection.Entry> next, int oldIndex, int newIndex, long version)
    {
        if (oldIndex < 0)
        {
            PublishEntries(_viewEntries, next, new(NotifyCollectionChangedAction.Add, entry.Item, newIndex));
            return;
        }

        InstallPendingEntries(next);
        if (oldIndex == newIndex)
        {
            return;
        }

        var currency = new PendingCompletionCurrency(this);
        var position = FindSortedMoveCurrencyPosition(oldIndex, newIndex);
        SetCurrent(currency.Item, position, next.Count);
        OnCollectionChanged(new(NotifyCollectionChangedAction.Move, entry.Item, newIndex, oldIndex));
        if (!IsSourceVersionCurrent(version) || CurrentPosition != position || !ReferenceEquals(CurrentItem, currency.Item))
        {
            return;
        }

        PublishPendingCompletionCurrency(currency);
    }

    /// <summary>Retires absent source references before application removal callbacks run.</summary>
    /// <param name="items">The current source reference snapshot.</param>
    private void RetireMissingLiveObservers(HashSet<object> items)
    {
        foreach (var item in new List<object>(_liveObservers.Keys))
        {
            if (items.Contains(item))
            {
                continue;
            }

            var retired = _liveObservers[item];
            _ = _liveObservers.Remove(item);
            _ = _liveDirtyItems.Remove(item);
            DisposeLiveObservers(retired);
        }
    }

    /// <summary>Discards pending notifications for absent source references.</summary>
    /// <param name="items">The current source reference snapshot.</param>
    private void RemoveMissingLiveDirtyItems(HashSet<object> items)
    {
        foreach (var item in new List<object>(_liveDirtyItems.Keys))
        {
            if (!items.Contains(item))
            {
                _ = _liveDirtyItems.Remove(item);
            }
        }
    }

    /// <summary>Releases grouping debt for source occurrences that no longer exist.</summary>
    private void RemoveMissingLiveGroupDebt()
    {
        if (_liveGroupDebt.Count == 0)
        {
            return;
        }

        HashSet<long> identities = [];
        foreach (var entry in _projection.SourceEntries)
        {
            _ = identities.Add(entry.Identity);
        }

        foreach (var identity in new List<long>(_liveGroupDebt.Keys))
        {
            if (!identities.Contains(identity))
            {
                _ = _liveGroupDebt.Remove(identity);
            }
        }
    }

    /// <summary>Starts missing observations until an application callback invalidates this pass.</summary>
    /// <param name="items">The current source reference snapshot.</param>
    /// <param name="paths">The current path configuration.</param>
    private void ObserveLiveItems(HashSet<object> items, Dictionary<string, LiveModes> paths)
    {
        foreach (var item in items)
        {
            if (_liveObserversNeedSync)
            {
                return;
            }

            if (_liveObservers.ContainsKey(item))
            {
                continue;
            }

            if (!ObserveLiveItem(item, paths))
            {
                return;
            }
        }
    }

    /// <summary>Owns an item's observations before resolving application property paths.</summary>
    /// <param name="item">The source reference.</param>
    /// <param name="paths">The current path configuration.</param>
    /// <returns>Whether the source pass can continue.</returns>
    private bool ObserveLiveItem(object item, Dictionary<string, LiveModes> paths)
    {
        List<LivePathObserver> observers = [];
        _liveObservers.Add(item, observers);
        try
        {
            StartLiveObservers(item, observers, paths);
            if (!_liveObserversNeedSync || !IsCurrentLiveItem(item, observers))
            {
                return true;
            }

            _ = _liveObservers.Remove(item);
            DisposeLiveObservers(observers);
            return false;
        }
        catch
        {
            if (IsCurrentLiveItem(item, observers))
            {
                _ = _liveObservers.Remove(item);
            }

            DisposeLiveObservers(observers);
            throw;
        }
    }

    /// <summary>Resolves each path only while its item's ownership remains current.</summary>
    /// <param name="item">The source reference.</param>
    /// <param name="observers">The owned observation list.</param>
    /// <param name="paths">The current path configuration.</param>
    private void StartLiveObservers(object item, List<LivePathObserver> observers, Dictionary<string, LiveModes> paths)
    {
        _ = _clearedLiveFilterObservers.TryGetValue(item, out var cleared);
        foreach (var path in paths)
        {
            if (!IsCurrentLiveItem(item, observers) || _liveObserversNeedSync)
            {
                break;
            }

            var observer = cleared?.Find(observer => observer.Path == path.Key && observer.Modes == path.Value)
                ?? new LivePathObserver(this, item, path.Key, path.Value);
            observers.Add(observer);
            observer.Start();
        }
    }

    /// <summary>Builds merged modes for explicit paths and the supported declarative fallbacks.</summary>
    /// <returns>The effective path configuration.</returns>
    private Dictionary<string, LiveModes> GetLivePaths()
    {
        Dictionary<string, LiveModes> paths = [with(comparer: StringComparer.Ordinal)];
        if ((_liveModes & LiveModes.Sorting) != 0)
        {
            AddLiveSortingPaths(paths);
        }

        if ((_liveModes & LiveModes.Filtering) != 0 && _liveFilteringProperties is not null)
        {
            AddLivePaths(paths, _liveFilteringProperties, LiveModes.Filtering);
        }

        if ((_liveModes & LiveModes.Grouping) != 0)
        {
            AddLiveGroupingPaths(paths);
        }

        return paths;
    }

    /// <summary>Uses explicit sorting paths or each declarative sorting property.</summary>
    /// <param name="paths">The merged path dictionary.</param>
    private void AddLiveSortingPaths(Dictionary<string, LiveModes> paths)
    {
        if (_liveSortingProperties is { Count: > 0 })
        {
            AddLivePaths(paths, _liveSortingProperties, LiveModes.Sorting);
            return;
        }

        foreach (var sort in _sortDescriptions)
        {
            AddLivePath(paths, sort.PropertyName, LiveModes.Sorting);
        }
    }

    /// <summary>Uses explicit grouping paths or each supported declarative grouping property.</summary>
    /// <param name="paths">The merged path dictionary.</param>
    private void AddLiveGroupingPaths(Dictionary<string, LiveModes> paths)
    {
        if (_liveGroupingProperties is { Count: > 0 })
        {
            AddLivePaths(paths, _liveGroupingProperties, LiveModes.Grouping);
            return;
        }

        foreach (var description in GroupDescriptions)
        {
            if (description is PropertyGroupDescription group)
            {
                AddLivePath(paths, group.PropertyName, LiveModes.Grouping);
            }
        }
    }

    /// <summary>Checks both path identity and the channels sharing each observer.</summary>
    /// <param name="paths">The new configuration.</param>
    /// <returns>Whether the retained observers already use this configuration.</returns>
    private bool SameLivePaths(Dictionary<string, LiveModes> paths)
    {
        if (paths.Count != _liveObservedPaths.Count)
        {
            return false;
        }

        foreach (var path in paths)
        {
            if (!_liveObservedPaths.TryGetValue(path.Key, out var modes) || modes != path.Value)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks an observation's exact current ownership before a callback is admitted.</summary>
    /// <param name="item">The source reference.</param>
    /// <param name="observers">Its owned observation list.</param>
    /// <returns>Whether the source reference still owns that list.</returns>
    private bool IsCurrentLiveItem(object item, List<LivePathObserver> observers) =>
        _liveObservers.TryGetValue(item, out var current) && ReferenceEquals(current, observers);

    /// <summary>Synchronizes observers after a source mutation and checks its authority.</summary>
    /// <param name="version">The accepted source generation.</param>
    /// <returns>Whether callbacks left the source generation current.</returns>
    private bool SyncLiveObserversAfterSourceChange(long version)
    {
        if (_liveModes != LiveModes.None && !_retiringLiveRefreshObservers && !RetainsLiveResetList)
        {
            SyncLiveObservers();
        }

        return IsSourceVersionCurrent(version);
    }

    /// <summary>Observes a newly admitted item without reconciling the retained list against the reset source.</summary>
    /// <param name="entry">The accepted ordinary occurrence.</param>
    private void ObserveLiveResetAddition(CollectionViewProjection.Entry entry)
    {
        if (_livePendingSourceReset is not { Retaining: true } reset || entry.Item is not { } item)
        {
            return;
        }

        _ = reset.ObservedOccurrences.TryAdd(entry.Identity, item);
        if (_liveObservedPaths.Count == 0 || _liveObservers.ContainsKey(item))
        {
            return;
        }

        _ = ObserveLiveItem(item, _liveObservedPaths);
    }

    /// <summary>Searches the retained live tree with the new item's temporary sort observations.</summary>
    /// <param name="state">The guarded insertion state.</param>
    /// <param name="item">The prospective ordinary item.</param>
    /// <returns>The insertion boundary before the item has a retained observation.</returns>
    private int FindLiveResetAdditionBoundary(SortedSourceMoveState state, object? item)
    {
        List<LivePathObserver> probes = [];
        try
        {
            if (item is not null && state.Tree is not null)
            {
                foreach (var (path, modes) in _liveObservedPaths)
                {
                    if ((modes & LiveModes.Sorting) == 0)
                    {
                        continue;
                    }

                    var probe = new LivePathObserver(this, item, path, LiveModes.Sorting);
                    probes.Add(probe);
                    probe.Start();
                    if (!state.IsCurrent())
                    {
                        throw state.Interruption;
                    }
                }
            }

            return FindSortedSourceBoundary(state, item);
        }
        finally
        {
            DisposeLiveObservers(probes);
        }
    }

    /// <summary>Releases the observation when the last retained occurrence of an item leaves the old list.</summary>
    /// <param name="entry">The removed occurrence.</param>
    private void RetireLiveResetRemoval(CollectionViewProjection.Entry entry)
    {
        if (_livePendingSourceReset is not { Retaining: true } reset ||
            !reset.ObservedOccurrences.Remove(entry.Identity, out var item) ||
            reset.Observes(item) ||
            !_liveObservers.Remove(item, out var observers))
        {
            return;
        }

        _ = _liveDirtyItems.Remove(item);
        DisposeLiveObservers(observers);
    }

    /// <summary>Clears observations in local-list order, retaining observations after a failed removal.</summary>
    private void RetireLiveRefreshObservers()
    {
        var retired = new Dictionary<object, List<LivePathObserver>>(ReferenceEqualityComparer.Instance);
        foreach (var entry in _viewEntries)
        {
            if (entry.Item is not null && _liveObservers.TryGetValue(entry.Item, out var observers))
            {
                _ = retired.TryAdd(entry.Item, observers);
            }
        }

        foreach (var (item, observers) in _liveObservers)
        {
            _ = retired.TryAdd(item, observers);
        }

        var retiring = _retiringLiveRefreshObservers;
        _retiringLiveRefreshObservers = true;
        try
        {
            foreach (var (item, observers) in retired)
            {
                if (IsCurrentLiveItem(item, observers))
                {
                    _ = _liveObservers.Remove(item);
                    _ = _liveDirtyItems.Remove(item);
                    DisposeLiveObservers(observers);
                }
            }
        }
        finally
        {
            _retiringLiveRefreshObservers = retiring;
        }
    }

    /// <summary>Clears only admitted observations in the mutable local list during a pending filter reset.</summary>
    private void RetireAdmittedLiveResetObservers()
    {
        for (var index = 0; index < _viewEntries.Count; index++)
        {
            var entry = _viewEntries[index];
            if (IsLiveResetDecoration(entry) || entry.Item is not { } item || !_liveObservers.Remove(item, out var observers))
            {
                continue;
            }

            _ = _liveDirtyItems.Remove(item);
            DisposeLiveObservers(observers);
        }
    }

    /// <summary>Transfers subscriptions skipped during clearing to weak storage until their source is observed again.</summary>
    private void PreserveClearedLiveFilterObservers()
    {
        foreach (var (item, observers) in _liveObservers)
        {
            var retained = _clearedLiveFilterObservers.GetOrCreateValue(item);
            foreach (var observer in observers)
            {
                if (!retained.Contains(observer))
                {
                    retained.Add(observer);
                }
            }
        }

        _liveObservers.Clear();
        _liveDirtyItems.Clear();
    }

    /// <summary>Combines current notifications and posts one weak dispatcher callback.</summary>
    /// <param name="observer">The source observation delivering the notification.</param>
    private void QueueLiveDirty(LivePathObserver observer)
    {
        if (!_liveObservers.TryGetValue(observer.Item, out var observations) || !observations.Contains(observer))
        {
            return;
        }

        var modes = observer.Modes & _liveModes;
        if (modes == LiveModes.None)
        {
            return;
        }

        _liveVersion++;
        modes = AdmitLiveSortCallback(observer.Item, modes);
        if (modes == LiveModes.None)
        {
            return;
        }

        _ = _liveDirtyItems.TryGetValue(observer.Item, out var previous);
        _liveDirtyItems[observer.Item] = previous | modes;
        CaptureLiveGroupDebt(observer.Item, modes);
        ScheduleLiveRestore();
    }

    /// <summary>Retains accepted occurrences whose group changes are awaiting restoration.</summary>
    /// <param name="item">The source item that changed.</param>
    /// <param name="modes">The affected live-shaping channels.</param>
    private void CaptureLiveGroupDebt(object item, LiveModes modes)
    {
        if ((modes & LiveModes.Grouping) == 0 || Groups is null)
        {
            return;
        }

        foreach (var entry in _grouping.Backbone)
        {
            if (ReferenceEquals(entry.Item, item) && (!IsAddingNew || entry.Identity != _newItemIdentity))
            {
                _liveGroupDebt[entry.Identity] = entry;
            }
        }
    }

    /// <summary>Posts a weak dispatcher callback for pending live changes.</summary>
    private void ScheduleLiveRestore()
    {
        if (_liveRestoreTicket is not null || Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished)
        {
            return;
        }

        var ticket = new LiveRestoreTicket(this);
        _liveRestoreTicket = ticket;
        try
        {
            var operation = Dispatcher.Schedule(ticket.Invoke, DispatcherPriority.DataBind, Dispatcher.Timestamp, observeFailure: true);
            if (!ReferenceEquals(_liveRestoreTicket, ticket))
            {
                _ = operation.Abort();
            }
        }
        catch
        {
            if (ReferenceEquals(_liveRestoreTicket, ticket))
            {
                _liveRestoreTicket = null;
            }

            throw;
        }
    }

    /// <summary>Distinguishes an existing dirty sort occurrence from an append during enumeration.</summary>
    /// <param name="item">The source item delivering the callback.</param>
    /// <param name="modes">The channels affected by its notification.</param>
    /// <returns>The channels still requiring a subsequent dispatcher batch.</returns>
    private LiveModes AdmitLiveSortCallback(object item, LiveModes modes)
    {
        if (_liveSortRestoration is not { Publishing: true } restoration)
        {
            return modes;
        }

        restoration.LiveVersion = _liveVersion;
        if ((modes & LiveModes.Sorting) == 0)
        {
            return modes;
        }

        var accepted = false;
        foreach (var entry in restoration.Entries)
        {
            if (IsLiveSortable(entry) && ReferenceEquals(entry.Item, item))
            {
                accepted = true;
                restoration.DirtyCollectionChanged |= restoration.EnumeratingDirty && !restoration.Pending.Contains(entry.Identity);
            }
        }

        return accepted ? modes & ~LiveModes.Sorting : modes;
    }

    /// <summary>Delivers only current source references and enabled channels to incremental restoration.</summary>
    /// <param name="ticket">The queued restoration identity.</param>
    private void DrainLiveDirty(LiveRestoreTicket ticket)
    {
        if (!ReferenceEquals(ticket, _liveRestoreTicket))
        {
            return;
        }

        _liveRestoreTicket = null;
        var dirty = new List<LiveDirty>();
        foreach (var pair in _liveDirtyItems)
        {
            var modes = pair.Value & _liveModes;
            if (modes != LiveModes.None && _liveObservers.ContainsKey(pair.Key))
            {
                List<CollectionViewProjection.Entry> grouping = [];
                foreach (var entry in _liveGroupDebt.Values)
                {
                    if (ReferenceEquals(entry.Item, pair.Key))
                    {
                        grouping.Add(entry);
                    }
                }

                dirty.Add(new(pair.Key, modes, grouping));
            }
        }

        _liveDirtyItems.Clear();
        _liveGroupDebt.Clear();
        if (dirty.Count == 0)
        {
            return;
        }

        var previous = _processingLiveRestoration;
        _processingLiveRestoration = true;
        try
        {
            RestoreLiveDirty(dirty);
        }
        finally
        {
            _processingLiveRestoration = previous;
        }
    }

    /// <summary>Removes every ownership identity before application event-removal callbacks run.</summary>
    private void RetireLiveObservers()
    {
        List<LivePathObserver> retired = [];
        foreach (var observers in _liveObservers.Values)
        {
            retired.AddRange(observers);
        }

        _liveObservers.Clear();
        DisposeLiveObservers(retired);
    }

    /// <summary>Publishes changes to the active add transaction.</summary>
    /// <param name="active">Whether the transaction is active.</param>
    /// <param name="item">The active item.</param>
    private void SetAddItem(bool active, object? item)
    {
        ResetPendingSourceAppearance();
        _isAddingNew = active;
        _currentAddItem = item;
        OnPropertyChanged(new(nameof(CurrentAddItem)));
        OnPropertyChanged(new(nameof(IsAddingNew)));
        OnPropertyChanged(new(nameof(CanRemove)));
    }

    /// <summary>Publishes changes to the active edit transaction.</summary>
    /// <param name="item">The active item, or null to end the transaction.</param>
    private void SetEditItem(object? item)
    {
        if (ItemsEqual(item, _currentEditItem))
        {
            return;
        }

        _currentEditItem = item;
        OnPropertyChanged(new(nameof(CurrentEditItem)));
        OnPropertyChanged(new(nameof(IsEditingItem)));
        OnPropertyChanged(new(nameof(CanCancelEdit)));
        OnPropertyChanged(new(nameof(CanAddNew)));
        OnPropertyChanged(new(nameof(CanAddNewItem)));
        OnPropertyChanged(new(nameof(CanRemove)));
    }

    /// <summary>Captures the view and source positions before add-completion callbacks.</summary>
    /// <param name="ViewIndex">The pending decoration rank.</param>
    /// <param name="SourceIndex">The selected source slot.</param>
    private readonly record struct LiveFilterCompletion(int ViewIndex, int SourceIndex);

    /// <summary>Reuses binding-path observation without rooting the receiving collection view.</summary>
    private sealed class LivePathObserver : IDisposable
    {
        /// <summary>Retains the receiving view weakly across application producers.</summary>
        private readonly WeakReference<ListCollectionView> _view;

        /// <summary>Retains the immutable path until subscriptions start after construction.</summary>
        private readonly string _path;

        /// <summary>Owns the nested path subscriptions and dispatcher context.</summary>
        private BindingValueObserver? _observer;

        /// <summary>Rejects callbacks after retirement, including queued worker-thread notifications.</summary>
        private bool _disposed;

        /// <summary>Prevents source callbacks from recursively resolving the same path.</summary>
        private bool _refreshing;

        /// <summary>Initializes a new instance of the <see cref="LivePathObserver"/> class.</summary>
        /// <param name="view">The owner-thread receiving view.</param>
        /// <param name="item">The source item reference.</param>
        /// <param name="path">The immutable observed path.</param>
        /// <param name="modes">The channels sharing this path.</param>
        internal LivePathObserver(ListCollectionView view, object item, string path, LiveModes modes)
        {
            _view = new(view);
            Item = item;
            Modes = modes;
            _path = path;
        }

        /// <summary>Gets the unique observed source reference.</summary>
        internal object Item { get; }

        /// <summary>Gets the channels sharing the observed path.</summary>
        internal LiveModes Modes { get; }

        /// <summary>Gets the path used to match a subscription when a removed source returns.</summary>
        internal string Path => _path;

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _observer?.Dispose();
        }

        /// <summary>Resolves after the view has retained this exact observation identity.</summary>
        internal void Start()
        {
            if (_disposed || _observer is not null)
            {
                return;
            }

            var binding = new Binding(_path) { BindsDirectlyToSource = true };
            _observer = new(new DependencyObject(), binding, Changed, Item, _path, true);
            RefreshPath();
        }

        /// <summary>Refreshes nested ownership before making the item dirty.</summary>
        private void Changed()
        {
            if (_disposed || !_view.TryGetTarget(out var view))
            {
                Dispose();
                return;
            }

            RefreshPath();
            if (_disposed)
            {
                return;
            }

            view.QueueLiveDirty(this);
        }

        /// <summary>Reattaches nested paths once without recursive getter-driven path traversal.</summary>
        private void RefreshPath()
        {
            if (_disposed || _refreshing)
            {
                return;
            }

            _refreshing = true;
            try
            {
                _observer?.Refresh();
            }
            finally
            {
                _refreshing = false;
            }
        }
    }

    /// <summary>Keeps a public property list from rooting its view after the view is otherwise abandoned.</summary>
    /// <param name="view">The weak receiving owner.</param>
    private sealed class LivePropertiesListener(ListCollectionView view)
    {
        /// <summary>Retains only the weak receiving edge.</summary>
        private readonly WeakReference<ListCollectionView> _view = new(view);

        /// <summary>Reconciles observation without issuing a collection reset.</summary>
        /// <param name="sender">The stable property list.</param>
        /// <param name="args">The list change.</param>
        internal void Changed(object? sender, NotifyCollectionChangedEventArgs args)
        {
            if (_view.TryGetTarget(out var current))
            {
                if (current._liveModes != LiveModes.None)
                {
                    current._liveVersion++;
                    current._liveConfigurationVersion++;
                    current.RebuildLiveConfiguration();
                }

                current.SyncLiveObservers();
            }
            else if (sender is INotifyCollectionChanged collection)
            {
                collection.CollectionChanged -= Changed;
            }
        }
    }

    /// <summary>Contains only a weak receiver while queued in the dispatcher.</summary>
    /// <param name="view">The weak receiving view.</param>
    private sealed class LiveRestoreTicket(ListCollectionView view)
    {
        /// <summary>Retains no source item or collection view strongly.</summary>
        private readonly WeakReference<ListCollectionView> _view = new(view);

        /// <summary>Delivers only while this ticket is still owned by a live view.</summary>
        internal void Invoke()
        {
            if (!_view.TryGetTarget(out var view))
            {
                return;
            }

            view.DrainLiveDirty(this);
        }
    }

    /// <summary>Contains one unique source reference and its affected channels.</summary>
    /// <param name="Item">The changed source reference.</param>
    /// <param name="Modes">The affected enabled channels.</param>
    /// <param name="Grouping">The eligible source occurrences owing grouping restoration.</param>
    private sealed record LiveDirty(object Item, LiveModes Modes, IReadOnlyList<CollectionViewProjection.Entry> Grouping);
}
