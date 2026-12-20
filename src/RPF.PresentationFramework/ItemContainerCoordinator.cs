// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.ExceptionServices;

namespace System.Windows.Controls;

/// <summary>Coordinates retained item containers independently of control inheritance.</summary>
internal sealed partial class ItemContainerCoordinator
{
    /// <summary>Provides a dictionary key for null item occurrences.</summary>
    private static readonly object NullItem = new();

    /// <summary>Stores the visual host.</summary>
    private readonly Panel _host;

    /// <summary>Stores the container factory.</summary>
    private readonly Func<DependencyObject> _create;

    /// <summary>Stores the item ownership predicate.</summary>
    private readonly Func<object, bool> _isOwn;

    /// <summary>Stores the preparation callback.</summary>
    private readonly Action<DependencyObject, object> _prepare;

    /// <summary>Stores the clearing callback.</summary>
    private readonly Action<DependencyObject, object> _clear;

    /// <summary>Stores the latest notified source snapshot, including unrealized items.</summary>
    private object?[] _sourceItems = [];

    /// <summary>Stores the committed item and container pairs.</summary>
    private List<Entry> _entries = [];

    /// <summary>Detects callbacks that replace committed occurrence membership.</summary>
    private ulong _version;

    /// <summary>Initializes a new instance of the <see cref="ItemContainerCoordinator"/> class.</summary>
    /// <param name="owner">The actual generator owner.</param>
    /// <param name="host">The visual host.</param>
    /// <param name="create">The container factory.</param>
    /// <param name="isOwn">The ownership predicate.</param>
    /// <param name="prepare">The preparation callback.</param>
    /// <param name="clear">The clearing callback.</param>
    internal ItemContainerCoordinator(
        ItemsControl owner,
        Panel host,
        Func<DependencyObject> create,
        Func<object, bool> isOwn,
        Action<DependencyObject, object> prepare,
        Action<DependencyObject, object> clear)
    {
        _host = host;
        host.RegisterGeneratedItemsHost(owner);
        _create = create;
        _isOwn = isOwn;
        _prepare = prepare;
        _clear = clear;
    }

    /// <summary>Stages containers and commits a validated visual order.</summary>
    /// <param name="items">The source snapshot.</param>
    /// <param name="refresh">Whether retained containers require preparation.</param>
    internal void Update(object?[] items, bool refresh)
    {
        if (!_host.IsItemsHost)
        {
            return;
        }

        _host.OnGeneratedItemsChanging();
        if (GeneratesOnDemand)
        {
            UpdateOnDemand(items, refresh);
            return;
        }

        _ = _host.Children;
        var retained = new HashSet<Entry>(ReferenceEqualityComparer.Instance);
        var visuals = new HashSet<UIElement>(ReferenceEqualityComparer.Instance);
        var next = StageEntries(items, retained, visuals);
        var attached = AttachAndPrepareEntries(next, retained, refresh);
        CommitEntries(next, retained, attached, visuals, items);
    }

    /// <summary>Reconciles realized containers and captures the position of a replaced visual.</summary>
    /// <param name="items">The current source snapshot.</param>
    /// <param name="change">The positional collection change, if available.</param>
    /// <param name="generator">The generator owning the realized entries, if it has been requested.</param>
    /// <param name="publishRemoval">The notification for one removed item, if sent by this coordinator.</param>
    internal void RemoveMissing(
        object?[] items,
        NotifyCollectionChangedEventArgs? change = null,
        ItemContainerGenerator? generator = null,
        Action<int?>? publishRemoval = null)
    {
        _host.OnGeneratedItemsChanging();
        int? replacementPosition = null;
        var removalPosition = GetRealizedRemovalPosition(change, publishRemoval);
        List<(int Position, Entry Entry)>? replacements = null;
        Entry? retiredReplacement = null;
        if (change is not null && IsPositionalChange(change, items.Length))
        {
            if (!TryStageReplacements(items, change, out replacements, out retiredReplacement))
            {
                return;
            }

            replacementPosition = retiredReplacement is null ? null : CountRealizedBefore(retiredReplacement.SourceIndex);
            MapPositionalEntries(items, change, replacements);
        }
        else
        {
            MatchSnapshotOccurrences(items);
        }

        _sourceItems = items;
        var missing = SnapshotMissingEntries();
        ExceptionDispatchInfo? failure = null;
        if (replacements is not null)
        {
            foreach (var (_, entry) in replacements)
            {
                TryPrepareReplacement(entry, ref failure);
            }
        }

        CompleteContainerExchange(retiredReplacement, replacements, generator, replacementPosition, ref failure);
        if (missing is not null)
        {
            RetireMissingEntries(missing, removalPosition, ref publishRemoval, ref failure);
        }

        TryPublishRemoval(null, ref publishRemoval, ref failure);
        failure?.Throw();
    }

    /// <summary>Finds the current source occurrence represented by a committed container.</summary>
    /// <param name="container">The committed container.</param>
    /// <returns>The latest source position, or minus one if the container is not committed.</returns>
    internal int IndexFromContainer(UIElement container)
    {
        foreach (var entry in _entries)
        {
            if (ReferenceEquals(entry.Container, container))
            {
                return entry.SourceIndex;
            }
        }

        return -1;
    }

    /// <summary>Finds the committed container representing a current source occurrence.</summary>
    /// <param name="sourceIndex">The latest source occurrence position.</param>
    /// <returns>The committed container, or null if that occurrence is unrealized.</returns>
    internal UIElement? ContainerFromIndex(int sourceIndex)
    {
        foreach (var entry in _entries)
        {
            if (entry.SourceIndex == sourceIndex)
            {
                return entry.Container;
            }
        }

        return null;
    }

    /// <summary>Finds the item a committed container represents.</summary>
    /// <param name="container">The visual container.</param>
    /// <param name="item">The represented item.</param>
    /// <returns>Whether the container is committed.</returns>
    internal bool TryGetItem(UIElement container, out object? item)
    {
        foreach (var entry in _entries)
        {
            if (ReferenceEquals(entry.Container, container))
            {
                item = entry.Item;
                return true;
            }
        }

        item = null;
        return false;
    }

    /// <summary>Finds the first committed container representing an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The container, or null when the item is not realized.</returns>
    internal UIElement? ContainerFromItem(object? item)
    {
        foreach (var entry in _entries)
        {
            if (Equals(entry.Item, item))
            {
                return entry.Container;
            }
        }

        return null;
    }

    /// <summary>Snapshots realized containers in their current flat source occurrence positions.</summary>
    /// <returns>The source-indexed retained containers, including unrealized positions.</returns>
    internal UIElement?[] SnapshotContainers()
    {
        var result = new UIElement?[_sourceItems.Length];
        foreach (var entry in _entries)
        {
            if (entry.SourceIndex >= 0 && entry.SourceIndex < result.Length)
            {
                result[entry.SourceIndex] = entry.Container;
            }
        }

        return result;
    }

    /// <summary>Maps a realized occurrence through a positional collection change.</summary>
    /// <param name="index">The preceding source position.</param>
    /// <param name="change">The collection change.</param>
    /// <returns>The new source position, or minus one for a removed occurrence.</returns>
    private static int MapSourceIndex(int index, NotifyCollectionChangedEventArgs change)
    {
        var oldCount = change.OldItems?.Count ?? 0;
        var newCount = change.NewItems?.Count ?? 0;
        return change.Action switch
        {
            NotifyCollectionChangedAction.Add => index >= change.NewStartingIndex ? index + newCount : index,
            NotifyCollectionChangedAction.Remove => MapRemovedIndex(index, change.OldStartingIndex, oldCount),
            NotifyCollectionChangedAction.Replace => MapReplacedIndex(index, change.OldStartingIndex, oldCount, newCount),
            NotifyCollectionChangedAction.Move => MapMovedIndex(index, change.OldStartingIndex, change.NewStartingIndex, oldCount),
            _ => index,
        };
    }

    /// <summary>Maps an occurrence through removal of a source range.</summary>
    /// <param name="index">The preceding source position.</param>
    /// <param name="start">The removed range's first position.</param>
    /// <param name="count">The removed range's length.</param>
    /// <returns>The new source position, or minus one for a removed occurrence.</returns>
    private static int MapRemovedIndex(int index, int start, int count)
    {
        if (index < start)
        {
            return index;
        }

        return index < start + count ? -1 : index - count;
    }

    /// <summary>Maps an occurrence through replacement of a source range.</summary>
    /// <param name="index">The preceding source position.</param>
    /// <param name="start">The replaced range's first position.</param>
    /// <param name="oldCount">The preceding range's length.</param>
    /// <param name="newCount">The replacement range's length.</param>
    /// <returns>The corresponding position for subsequent reference validation.</returns>
    private static int MapReplacedIndex(int index, int start, int oldCount, int newCount)
    {
        if (index < start)
        {
            return index;
        }

        if (index >= start + oldCount)
        {
            return index + newCount - oldCount;
        }

        return index - start < newCount ? index : -1;
    }

    /// <summary>Maps an occurrence through movement of a source range.</summary>
    /// <param name="index">The preceding source position.</param>
    /// <param name="oldStart">The moved range's preceding first position.</param>
    /// <param name="newStart">The moved range's new first position.</param>
    /// <param name="count">The moved range's length.</param>
    /// <returns>The new source position.</returns>
    private static int MapMovedIndex(int index, int oldStart, int newStart, int count)
    {
        if (index >= oldStart && index < oldStart + count)
        {
            return newStart + index - oldStart;
        }

        var remainingIndex = index >= oldStart + count ? index - count : index;
        return remainingIndex >= newStart ? remainingIndex + count : remainingIndex;
    }

    /// <summary>Assigns the item context owned by a generated wrapper.</summary>
    /// <param name="entry">The item and its wrapper.</param>
    private static void PrepareItemContext(Entry entry)
    {
        if (ReferenceEquals(entry.Item, entry.Container) || entry.Container is not FrameworkElement element)
        {
            return;
        }

        if (element is ContentControl contentContainer)
        {
            contentContainer.PrepareItemContext(entry.Item);
        }
        else if (element is ContentPresenter presenter)
        {
            presenter.PrepareItemContext(entry.Item);
        }
        else
        {
            element.DataContext = entry.Item;
        }
    }

    /// <summary>Releases generated context even when an overridable clear hook fails.</summary>
    /// <param name="entry">The released container and item.</param>
    private static void ReleaseItemContext(Entry entry)
    {
        if (ReferenceEquals(entry.Item, entry.Container) || entry.Container is not FrameworkElement element)
        {
            return;
        }

        if (element is ContentControl content)
        {
            content.ClearItemContext();
        }
        else if (element is ContentPresenter presenter)
        {
            presenter.ClearItemContext();
        }
        else if (!ReferenceEquals(element.DataContext, ContentControl.DisconnectedItem))
        {
            element.DataContext = ContentControl.DisconnectedItem;
        }
    }

    /// <summary>Checks whether replacing an item can relink its generated wrapper.</summary>
    /// <param name="oldOwn">Whether the old item supplied its own container.</param>
    /// <param name="ownsContainer">Whether the new item supplies its own container.</param>
    /// <returns>Whether a generated wrapper can represent the replacement.</returns>
    private static bool CanReuseContainer(bool oldOwn, bool ownsContainer) => !oldOwn && !ownsContainer;

    /// <summary>Reports the removed occurrence while preserving cleanup after notification failure.</summary>
    /// <param name="position">The realized position, if the removed item had a visual.</param>
    /// <param name="publishRemoval">The pending notification.</param>
    /// <param name="failure">The first callback failure.</param>
    private static void TryPublishRemoval(int? position, ref Action<int?>? publishRemoval, ref ExceptionDispatchInfo? failure)
    {
        var publish = publishRemoval;
        publishRemoval = null;
        try
        {
            publish?.Invoke(position);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Stages relinkable wrappers without updating membership during ownership callbacks.</summary>
    /// <param name="items">The latest source snapshot.</param>
    /// <param name="change">The validated positional delta.</param>
    /// <param name="replacements">The retained wrappers and their positions in the realized list.</param>
    /// <param name="retiredReplacement">The old visual of a replacement that exchanges containers.</param>
    /// <returns>Whether no nested callback superseded this update.</returns>
    private bool TryStageReplacements(
        object?[] items,
        NotifyCollectionChangedEventArgs change,
        out List<(int Position, Entry Entry)>? replacements,
        out Entry? retiredReplacement)
    {
        replacements = null;
        retiredReplacement = null;
        if (!CanStageReplacements(change))
        {
            return true;
        }

        var start = change.OldStartingIndex;
        var count = Math.Min(change.OldItems!.Count, change.NewItems!.Count);
        var isSingle = change.OldItems.Count == 1 && change.NewItems.Count == 1;
        for (var position = 0; position < _entries.Count; position++)
        {
            var entry = _entries[position];
            var index = entry.SourceIndex;
            if (index < start || index - start >= count)
            {
                continue;
            }

            var item = items[index];
            if (!TryResolveReplacementOwnership(entry, item, isSingle, out var oldOwn, out var ownsContainer))
            {
                return false;
            }

            if (CanReuseContainer(oldOwn, ownsContainer))
            {
                var replacement = new Entry(item, entry.Container, index) { NeedsPreparation = true };
                (replacements ??= []).Add((position, replacement));
            }
            else if (isSingle)
            {
                retiredReplacement = entry;
                return TryStageNewContainer(item, ownsContainer, entry, position, out replacements);
            }
        }

        return true;
    }

    /// <summary>Checks whether the coordinator presents the generator's replaced occurrences.</summary>
    /// <param name="change">The collection change.</param>
    /// <returns>Whether the change replaces occurrences in this generator.</returns>
    private bool CanStageReplacements(NotifyCollectionChangedEventArgs change) =>
        change.Action == NotifyCollectionChangedAction.Replace && _host.GeneratedItemsOwner is not { IsGrouping: true };

    /// <summary>Resolves the replacement's old and new container ownership across a possible callback.</summary>
    /// <param name="entry">The old realized occurrence.</param>
    /// <param name="item">The new source item.</param>
    /// <param name="isSingle">Whether this replacement can exchange one realized container.</param>
    /// <param name="oldOwn">Whether the old item supplied its own container.</param>
    /// <param name="ownsContainer">Whether the new item supplies its own container.</param>
    /// <returns>Whether a nested callback left the preceding snapshot current.</returns>
    private bool TryResolveReplacementOwnership(Entry entry, object? item, bool isSingle, out bool oldOwn, out bool ownsContainer)
    {
        var version = _version;
        var previous = _sourceItems;
        oldOwn = ReferenceEquals(entry.Item, entry.Container);
        ownsContainer = (!oldOwn || isSingle) && _isOwn(item!);
        return version == _version && ReferenceEquals(previous, _sourceItems);
    }

    /// <summary>Creates a new container for a previously realized occurrence.</summary>
    /// <param name="item">The new item.</param>
    /// <param name="ownsContainer">Whether the item supplies its visual.</param>
    /// <param name="previous">The old realized occurrence.</param>
    /// <param name="position">The position in the committed entries.</param>
    /// <param name="replacements">The new realized entry.</param>
    /// <returns>Whether the factory finished without superseding this replacement.</returns>
    private bool TryStageNewContainer(object? item, bool ownsContainer, Entry previous, int position, out List<(int Position, Entry Entry)>? replacements)
    {
        replacements = null;
        var version = _version;
        var source = _sourceItems;
        var container = (ownsContainer ? item : _create()) as UIElement ?? throw new InvalidOperationException("An item container must be a UIElement.");
        if (version != _version || !ReferenceEquals(source, _sourceItems))
        {
            return false;
        }

        if (ReferenceEquals(previous.Container, container))
        {
            return true;
        }

        ValidateContainer(container, false);
        replacements = [(position, new Entry(item, container, previous.SourceIndex) { NeedsPreparation = true })];
        return true;
    }

    /// <summary>Publishes the new visual before clearing the old item's presentation.</summary>
    /// <param name="retired">The previous entry, if a single container is exchanged.</param>
    /// <param name="replacements">The staged replacement entries.</param>
    /// <param name="generator">The generator owning the occurrence.</param>
    /// <param name="position">The old occurrence's realized generator position.</param>
    /// <param name="failure">The first failure from preparation or visual callbacks.</param>
    private void CompleteContainerExchange(
        Entry? retired,
        List<(int Position, Entry Entry)>? replacements,
        ItemContainerGenerator? generator,
        int? position,
        ref ExceptionDispatchInfo? failure)
    {
        if (retired is null)
        {
            return;
        }

        var withdrawn = retired.SourceIndex < 0 && replacements is { Count: 1 };
        if (withdrawn)
        {
            ReplaceAttachedContainer(retired, replacements![0].Entry, ref failure);
        }

        try
        {
            generator?.NotifyContainerReplacement(position);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        if (!withdrawn || HasCommittedContainer(retired.Container))
        {
            return;
        }

        TryClearEntry(retired, ref failure);
    }

    /// <summary>Swaps physical ownership before generator subscribers inspect the new container.</summary>
    /// <param name="retired">The previous entry whose visual is still attached.</param>
    /// <param name="replacement">The newly committed entry.</param>
    /// <param name="failure">The first failure from preparation or visual callbacks.</param>
    private void ReplaceAttachedContainer(Entry retired, Entry replacement, ref ExceptionDispatchInfo? failure)
    {
        var version = _version;
        var visualIndex = _host.Children.IndexOf(retired.Container);
        TryDetachRetiredEntry(retired.Container, Math.Max(0, visualIndex), version, ref failure);
        if (replacement.SourceIndex < 0 || replacement.Container.ParentVisual is not null)
        {
            return;
        }

        var position = _entries.IndexOf(replacement);
        if (position < 0)
        {
            return;
        }

        try
        {
            _host.Children.InsertInternal(Math.Min(position, _host.Children.Count), replacement.Container);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Converts a realized source index to its generator position.</summary>
    /// <param name="sourceIndex">The realized occurrence's source index.</param>
    /// <returns>The number of realized occurrences before the replacement.</returns>
    private int CountRealizedBefore(int sourceIndex)
    {
        var count = 0;
        foreach (var entry in _entries)
        {
            if (entry.SourceIndex >= 0 && entry.SourceIndex < sourceIndex)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Gets the generator position before the removal changes the committed source indices.</summary>
    /// <param name="change">The collection change.</param>
    /// <param name="publishRemoval">The removal notification, if it will publish the position.</param>
    /// <returns>The source-ordered position of the removed visual, if it was realized.</returns>
    private int? GetRealizedRemovalPosition(NotifyCollectionChangedEventArgs? change, Action<int?>? publishRemoval) =>
        publishRemoval is not null && change is { OldStartingIndex: >= 0 } && ContainerFromIndex(change.OldStartingIndex) is not null
            ? CountRealizedBefore(change.OldStartingIndex)
            : null;

    /// <summary>Maps realized occurrences and commits previously staged replacement wrappers.</summary>
    /// <param name="items">The latest source snapshot.</param>
    /// <param name="change">The validated positional delta.</param>
    /// <param name="replacements">The retained wrappers and their positions in the realized list.</param>
    private void MapPositionalEntries(object?[] items, NotifyCollectionChangedEventArgs change, List<(int Position, Entry Entry)>? replacements)
    {
        foreach (var entry in _entries)
        {
            var index = MapSourceIndex(entry.SourceIndex, change);
            entry.SetSourceIndex(index >= 0 && index < items.Length && ReferenceEquals(items[index], entry.Item) ? index : -1);
        }

        if (replacements is null)
        {
            return;
        }

        foreach (var (position, replacement) in replacements)
        {
            _entries[position].SetSourceIndex(-1);
            _entries[position] = replacement;
            _version++;
        }
    }

    /// <summary>Snapshots removed occurrence identities before any clearing callback.</summary>
    /// <returns>The removed entries and preceding visual positions, or null when none are removed.</returns>
    private List<(Entry Entry, int Index)>? SnapshotMissingEntries()
    {
        List<(Entry Entry, int Index)>? missing = null;
        for (var index = _entries.Count - 1; index >= 0; index--)
        {
            if (_entries[index].SourceIndex < 0)
            {
                (missing ??= []).Add((_entries[index], index));
            }
        }

        return missing;
    }

    /// <summary>Retires removed membership before callbacks and preserves reattached replacements.</summary>
    /// <param name="missing">The removed occurrence snapshot.</param>
    /// <param name="removalPosition">The realized generator position before membership changed.</param>
    /// <param name="publishRemoval">The notification to publish between detaching and clearing a single removed visual.</param>
    /// <param name="failure">The first callback failure.</param>
    private void RetireMissingEntries(
        List<(Entry Entry, int Index)> missing,
        int? removalPosition,
        ref Action<int?>? publishRemoval,
        ref ExceptionDispatchInfo? failure)
    {
        foreach (var (entry, position) in missing)
        {
            var index = position;
            if (index >= _entries.Count || !ReferenceEquals(_entries[index], entry))
            {
                index = _entries.IndexOf(entry);
            }

            if (index < 0 || entry.SourceIndex >= 0)
            {
                continue;
            }

            // Retire occurrence identity before callbacks can mutate or realize the collection.
            _entries.RemoveAt(index);
            var version = ++_version;
            if (publishRemoval is null)
            {
                TryClearEntry(entry, ref failure);
                TryDetachRetiredEntry(entry.Container, index, version, ref failure);
            }
            else
            {
                TryDetachRetiredEntry(entry.Container, index, version, ref failure);
                TryPublishRemoval(removalPosition, ref publishRemoval, ref failure);
                if (!HasCommittedContainer(entry.Container))
                {
                    TryClearEntry(entry, ref failure);
                }
            }
        }
    }

    /// <summary>Checks whether a delta supplies valid positions in the preceding source.</summary>
    /// <param name="change">The collection change.</param>
    /// <param name="count">The new source length.</param>
    /// <returns>Whether occurrence positions can be mapped precisely.</returns>
    private bool IsPositionalChange(NotifyCollectionChangedEventArgs change, int count) => change.Action switch
    {
        NotifyCollectionChangedAction.Add => IsValidInsertion(change, count),
        NotifyCollectionChangedAction.Remove => IsValidRemoval(change, count),
        NotifyCollectionChangedAction.Move => IsValidMove(change, count),
        NotifyCollectionChangedAction.Replace => IsValidReplacement(change, count),
        _ => false,
    };

    /// <summary>Checks insertion positions and the resulting source length.</summary>
    /// <param name="change">The insertion change.</param>
    /// <param name="count">The new source length.</param>
    /// <returns>Whether the change describes a valid insertion.</returns>
    private bool IsValidInsertion(NotifyCollectionChangedEventArgs change, int count)
    {
        var start = change.NewStartingIndex;
        var addedCount = change.NewItems?.Count ?? 0;
        return start >= 0 && start <= _sourceItems.Length && count == _sourceItems.Length + addedCount;
    }

    /// <summary>Checks removal positions and the resulting source length.</summary>
    /// <param name="change">The removal change.</param>
    /// <param name="count">The new source length.</param>
    /// <returns>Whether the change describes a valid removal.</returns>
    private bool IsValidRemoval(NotifyCollectionChangedEventArgs change, int count)
    {
        var start = change.OldStartingIndex;
        var removedCount = change.OldItems?.Count ?? 0;
        return start >= 0 && start + removedCount <= _sourceItems.Length && count == _sourceItems.Length - removedCount;
    }

    /// <summary>Checks movement positions and the resulting source length.</summary>
    /// <param name="change">The movement change.</param>
    /// <param name="count">The new source length.</param>
    /// <returns>Whether the change describes a valid movement.</returns>
    private bool IsValidMove(NotifyCollectionChangedEventArgs change, int count)
    {
        var oldStart = change.OldStartingIndex;
        var newStart = change.NewStartingIndex;
        var movedCount = change.OldItems?.Count ?? 0;
        return oldStart >= 0 && newStart >= 0 && oldStart + movedCount <= _sourceItems.Length && newStart + movedCount <= count && count == _sourceItems.Length;
    }

    /// <summary>Checks replacement positions and the resulting source length.</summary>
    /// <param name="change">The replacement change.</param>
    /// <param name="count">The new source length.</param>
    /// <returns>Whether the change describes a valid replacement.</returns>
    private bool IsValidReplacement(NotifyCollectionChangedEventArgs change, int count)
    {
        var oldStart = change.OldStartingIndex;
        var removedCount = change.OldItems?.Count ?? 0;
        var addedCount = change.NewItems?.Count ?? 0;
        return oldStart >= 0 && change.NewStartingIndex == oldStart && oldStart + removedCount <= _sourceItems.Length && count == _sourceItems.Length - removedCount + addedCount;
    }

    /// <summary>Maps resets by reference identity and occurrence ordinal in current source order.</summary>
    /// <remarks>A reset has no positional history, so identical references retain their first, second, and subsequent containers deterministically.</remarks>
    /// <param name="items">The new source snapshot.</param>
    private void MatchSnapshotOccurrences(object?[] items)
    {
        var heads = new Dictionary<object, int>(items.Length, ReferenceEqualityComparer.Instance);
        var following = new int[items.Length];
        for (var index = items.Length - 1; index >= 0; index--)
        {
            var key = items[index] ?? NullItem;
            following[index] = heads.TryGetValue(key, out var head) ? head : -1;
            heads[key] = index;
        }

        // Source order can differ from visual order after several changes before layout.
        var previous = IndexEntries(_sourceItems.Length);
        for (var oldIndex = 0; oldIndex < previous.Length; oldIndex++)
        {
            var key = _sourceItems[oldIndex] ?? NullItem;
            var newIndex = heads.TryGetValue(key, out var index) ? index : -1;
            if (newIndex >= 0)
            {
                heads[key] = following[newIndex];
            }

            if (previous[oldIndex] is { } entry)
            {
                entry.SetSourceIndex(newIndex);
            }
        }
    }

    /// <summary>Stages container identities without changing the committed visual order.</summary>
    /// <param name="items">The source snapshot.</param>
    /// <param name="retained">The reused entries.</param>
    /// <param name="visuals">The unique staged containers.</param>
    /// <returns>The staged entries.</returns>
    private List<Entry> StageEntries(object?[] items, HashSet<Entry> retained, HashSet<UIElement> visuals)
    {
        var previous = IndexEntries(items.Length);
        var next = new List<Entry>(items.Length);
        for (var index = 0; index < items.Length; index++)
        {
            var item = items[index];
            var entry = previous[index];
            if (entry is not null && ReferenceEquals(entry.Item, item))
            {
                _ = retained.Add(entry);
            }
            else
            {
                // The WPF hook signatures accept null items at runtime.
                entry = new(item, (_isOwn(item!) ? item : _create()) as UIElement ?? throw new InvalidOperationException("An item container must be a UIElement."), index);
            }

            if (!visuals.Add(entry.Container))
            {
                throw new InvalidOperationException("An item container cannot represent multiple items.");
            }

            ValidateContainer(entry.Container, retained.Contains(entry));
            next.Add(entry);
        }

        return next;
    }

    /// <summary>Indexes realized entries by their latest source occurrence position.</summary>
    /// <param name="count">The source length.</param>
    /// <returns>The indexed entries, with null for unrealized occurrences.</returns>
    private Entry?[] IndexEntries(int count)
    {
        var indexed = new Entry?[count];
        foreach (var entry in _entries)
        {
            if (entry.SourceIndex >= 0 && entry.SourceIndex < count)
            {
                indexed[entry.SourceIndex] = entry;
            }
        }

        return indexed;
    }

    /// <summary>Attaches the new containers and prepares the entries, holding back the layout invalidation until the preparation succeeded.</summary>
    /// <param name="next">The staged entries.</param>
    /// <param name="retained">The reused entries.</param>
    /// <param name="refresh">Whether reused entries require preparation.</param>
    /// <returns>The entries that were linked and attached.</returns>
    private HashSet<Entry> AttachAndPrepareEntries(List<Entry> next, HashSet<Entry> retained, bool refresh)
    {
        var published = false;
        _host.HoldVisualChildrenLayout();
        try
        {
            var attached = AttachEntries(next, retained);
            PrepareEntries(next, retained, attached, refresh);
            published = true;
            return attached;
        }
        finally
        {
            // A failed preparation takes the new containers out again, so the host is as it was and needs no layout.
            _host.ReleaseVisualChildrenLayout(published);
        }
    }

    /// <summary>
    /// Links the new containers to their items and adds them to the host, so that they are in the tree of the owner and known to the
    /// generator when they are prepared.
    /// </summary>
    /// <param name="next">The staged entries.</param>
    /// <param name="retained">The reused entries.</param>
    /// <returns>The entries that were linked and attached.</returns>
    private HashSet<Entry> AttachEntries(List<Entry> next, HashSet<Entry> retained)
    {
        var attached = new HashSet<Entry>(ReferenceEqualityComparer.Instance);
        try
        {
            for (var index = 0; index < next.Count; index++)
            {
                var entry = next[index];
                if (retained.Contains(entry))
                {
                    continue;
                }

                _ = attached.Add(entry);
                _entries.Add(entry);
                if (ReferenceEquals(entry.Container.ParentVisual, _host))
                {
                    continue;
                }

                _host.Children.InsertInternal(Math.Min(index, _host.Children.Count), entry.Container);
            }
        }
        catch
        {
            DetachAttachedEntries(attached);
            throw;
        }

        return attached;
    }

    /// <summary>Unlinks entries that were attached for preparation and removes their containers from the host.</summary>
    /// <param name="attached">The entries to unlink.</param>
    private void DetachAttachedEntries(HashSet<Entry> attached)
    {
        foreach (var entry in attached)
        {
            _ = _entries.Remove(entry);
            if (ReferenceEquals(entry.Container.ParentVisual, _host))
            {
                _host.Children.RemoveInternal(entry.Container);
            }
        }
    }

    /// <summary>Prepares staged entries, and takes the entries that were attached for them out again on failure.</summary>
    /// <param name="next">The staged entries.</param>
    /// <param name="retained">The reused entries.</param>
    /// <param name="attached">The new entries that are already linked and in the host.</param>
    /// <param name="refresh">Whether reused entries require preparation.</param>
    private void PrepareEntries(List<Entry> next, HashSet<Entry> retained, HashSet<Entry> attached, bool refresh)
    {
        var prepared = new List<Entry>();
        try
        {
            foreach (var entry in next)
            {
                var isRetained = retained.Contains(entry);
                if (!refresh && !entry.NeedsPreparation && isRetained)
                {
                    continue;
                }

                if (!isRetained)
                {
                    prepared.Add(entry);
                }

                if (entry.NeedsPreparation)
                {
                    PrepareReplacement(entry);
                }
                else
                {
                    PrepareEntry(entry, isRetained);
                }
            }
        }
        catch
        {
            ExceptionDispatchInfo? cleanupFailure = null;
            foreach (var entry in prepared)
            {
                TryClearEntry(entry, ref cleanupFailure);
            }

            // Preserve the preparation failure while still releasing every staged container.
            DetachAttachedEntries(attached);
            throw;
        }
    }

    /// <summary>Prepares a relinked visual while preserving cleanup and later replacement callbacks.</summary>
    /// <param name="entry">The relinked entry.</param>
    /// <param name="failure">The first callback failure.</param>
    private void TryPrepareReplacement(Entry entry, ref ExceptionDispatchInfo? failure)
    {
        if (!entry.NeedsPreparation || entry.SourceIndex < 0)
        {
            return;
        }

        try
        {
            PrepareReplacement(entry);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Links a retained wrapper and retries preparation on a later layout if a callback fails.</summary>
    /// <param name="entry">The relinked entry.</param>
    private void PrepareReplacement(Entry entry)
    {
        entry.NeedsPreparation = false;
        try
        {
            PrepareEntry(entry, true, relinking: true);
        }
        catch
        {
            entry.NeedsPreparation = true;
            throw;
        }
    }

    /// <summary>Initializes a container's item context before the preparation hook.</summary>
    /// <param name="entry">The staged entry.</param>
    /// <param name="retained">Whether the entry is committed.</param>
    /// <param name="relinking">Whether this prepares an already realized replacement visual.</param>
    private void PrepareEntry(Entry entry, bool retained, bool relinking = false)
    {
        entry.Container.SetValue(ItemContainerGenerator.ItemForItemContainerProperty, entry.Item);
        PrepareItemContext(entry);

        // WPF prepares the captured item and visual after linking, even if a nested change
        // relinks the visual again or removes it during DataContextChanged.
        _prepare(entry.Container, entry.Item!);
        if (relinking)
        {
            return;
        }

        ValidateContainer(entry.Container, true);
        if (retained)
        {
            return;
        }

        if (entry.Container is ContentControl content)
        {
            content.StageItemVisual();
        }
        else if (entry.Container is ContentPresenter presenter)
        {
            presenter.StageItemVisual();
        }
    }

    /// <summary>Detaches a container without searching when its visual position is unchanged.</summary>
    /// <param name="container">The container to detach.</param>
    /// <param name="index">The preceding committed visual position.</param>
    private void DetachEntry(UIElement container, int index)
    {
        if (index < _host.Children.Count && ReferenceEquals(_host.Children[index], container))
        {
            _host.Children.RemoveAtInternal(index);
        }
        else
        {
            _host.Children.RemoveInternal(container);
        }
    }

    /// <summary>Clears a container and releases generated item context.</summary>
    /// <param name="entry">The released container and item.</param>
    private void ClearEntry(Entry entry)
    {
        var version = _version;
        try
        {
            entry.Container.ClearValue(ItemContainerGenerator.ItemForItemContainerProperty);
            _clear(entry.Container, entry.Item!);
        }
        finally
        {
            if (version == _version || !HasReplacement(entry))
            {
                ReleaseItemContext(entry);
            }
        }
    }

    /// <summary>Attempts cleanup without preventing subsequent containers from being released.</summary>
    /// <param name="entry">The container to release.</param>
    /// <param name="failure">The first callback exception, preserving its original stack.</param>
    private void TryClearEntry(Entry entry, ref ExceptionDispatchInfo? failure)
    {
        try
        {
            ClearEntry(entry);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Detaches a retired visual only if callbacks did not commit it as a replacement occurrence.</summary>
    /// <param name="container">The retiring visual.</param>
    /// <param name="index">Its preceding visual position.</param>
    /// <param name="version">The committed membership version before callbacks.</param>
    /// <param name="failure">The first callback failure.</param>
    private void TryDetachRetiredEntry(UIElement container, int index, ulong version, ref ExceptionDispatchInfo? failure)
    {
        if (version != _version && HasCommittedContainer(container))
        {
            return;
        }

        try
        {
            DetachEntry(container, index);
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Checks whether callbacks committed a new occurrence for a retiring container.</summary>
    /// <param name="retiring">The occurrence being cleared.</param>
    /// <returns>Whether another committed occurrence now owns its container.</returns>
    private bool HasReplacement(Entry retiring)
    {
        foreach (var entry in _entries)
        {
            if (!ReferenceEquals(entry, retiring) && ReferenceEquals(entry.Container, retiring.Container))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a visual currently belongs to any committed occurrence.</summary>
    /// <param name="container">The visual identity.</param>
    /// <returns>Whether an occurrence owns the visual.</returns>
    private bool HasCommittedContainer(UIElement container)
    {
        foreach (var entry in _entries)
        {
            if (ReferenceEquals(entry.Container, container))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Commits validated containers and releases removed entries.</summary>
    /// <param name="next">The staged entries.</param>
    /// <param name="retained">The reused entries.</param>
    /// <param name="attached">The new entries that were linked and attached before they were prepared.</param>
    /// <param name="visuals">The staged visual identities.</param>
    /// <param name="items">The committed source snapshot.</param>
    private void CommitEntries(List<Entry> next, HashSet<Entry> retained, HashSet<Entry> attached, HashSet<UIElement> visuals, object?[] items)
    {
        ExceptionDispatchInfo? failure = null;
        ClearReplacedEntries(retained, attached, ref failure);

        for (var index = _host.Children.Count - 1; index >= 0; index--)
        {
            if (!visuals.Contains(_host.Children[index]))
            {
                _host.Children.RemoveAtInternal(index);
            }
        }

        for (var index = 0; index < next.Count; index++)
        {
            next[index].SetSourceIndex(index);
            PlaceContainer(index, next[index].Container);
        }

        _entries = next;
        _version++;
        _sourceItems = items;
        failure?.Throw();
    }

    /// <summary>Clears the committed entries that no staged entry continues.</summary>
    /// <param name="retained">The reused entries.</param>
    /// <param name="attached">The new entries that were attached before they were prepared.</param>
    /// <param name="failure">The first clearing failure.</param>
    private void ClearReplacedEntries(HashSet<Entry> retained, HashSet<Entry> attached, ref ExceptionDispatchInfo? failure)
    {
        foreach (var entry in _entries)
        {
            if (!retained.Contains(entry) && !attached.Contains(entry))
            {
                TryClearEntry(entry, ref failure);
            }
        }
    }

    /// <summary>Puts a container at a position of the host, moving it when it is elsewhere.</summary>
    /// <param name="index">The position.</param>
    /// <param name="container">The container.</param>
    private void PlaceContainer(int index, UIElement container)
    {
        if (index < _host.Children.Count && ReferenceEquals(_host.Children[index], container))
        {
            return;
        }

        var previousIndex = _host.Children.IndexOf(container);
        if (previousIndex >= 0)
        {
            _host.Children.RemoveAtInternal(previousIndex);
        }

        _host.Children.InsertInternal(index, container);
    }

    /// <summary>Validates ownership and cycle constraints before visual changes.</summary>
    /// <param name="container">The staged container.</param>
    /// <param name="retained">Whether this is a committed container.</param>
    private void ValidateContainer(UIElement container, bool retained)
    {
        container.VerifyAccess();
        var ownsHostPosition = (ReferenceEquals(container.ParentVisual, _host) || IsGroupLeafHostPanel(container.ParentVisual)) && (retained || !HasCommittedContainer(container));
        if (container.ParentVisual is not null && !ownsHostPosition)
        {
            throw new InvalidOperationException("An item container already has a visual parent.");
        }

        for (Visual? ancestor = _host; ancestor is not null; ancestor = ancestor.ParentVisual)
        {
            if (ReferenceEquals(ancestor, container))
            {
                throw new InvalidOperationException("An item container cannot contain its owner.");
            }
        }
    }

    /// <summary>Stores a committed item and its visual container.</summary>
    /// <param name="item">The represented item.</param>
    /// <param name="container">The visual container.</param>
    /// <param name="sourceIndex">The source occurrence position.</param>
    private sealed class Entry(object? item, UIElement container, int sourceIndex)
    {
        /// <summary>Stores the source position, including pending collection changes.</summary>
        private int _sourceIndex = sourceIndex;

        /// <summary>Gets the represented source item.</summary>
        internal object? Item { get; } = item;

        /// <summary>Gets the visual container.</summary>
        internal UIElement Container { get; } = container;

        /// <summary>Gets the latest source occurrence position.</summary>
        internal int SourceIndex => _sourceIndex;

        /// <summary>Gets or sets whether a replacement association needs its presentation prepared.</summary>
        internal bool NeedsPreparation { get; set; }

        /// <summary>Updates the occurrence position after a collection change or commit.</summary>
        /// <param name="index">The latest source occurrence position.</param>
        internal void SetSourceIndex(int index) => _sourceIndex = index;
    }
}
