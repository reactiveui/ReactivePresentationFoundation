// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

namespace System.Windows.Data;

/// <summary>Stores collection synchronization registrations belonging to the calling thread.</summary>
internal sealed class CollectionSynchronizationRegistry
{
    /// <summary>Matches the thread-local lifetime of the WPF data-binding engine.</summary>
    [ThreadStatic]
    private static CollectionSynchronizationRegistry? _current;

    /// <summary>Indexes collection records without retaining their collection or cached views.</summary>
    private readonly Dictionary<WeakCollectionKey, WeakReference<CollectionRecord>> _records = [];

    /// <summary>Keeps each record alive only while its source collection is reachable.</summary>
    private readonly ConditionalWeakTable<object, CollectionRecord> _recordLifetimes = new();

    /// <summary>Protects owner registrations read by source notifications on other threads.</summary>
    private readonly Lock _gate = new();

    /// <summary>Creates a view when the source supports one.</summary>
    /// <param name="source">The source selected for view creation.</param>
    /// <param name="view">The created view, when available.</param>
    /// <returns>Whether a view was created.</returns>
    internal delegate bool TryCreateViewCallback(
        object source,
        [NotNullWhen(true)] out ICollectionView? view);

    /// <summary>Gets the registry associated with the calling thread.</summary>
    internal static CollectionSynchronizationRegistry Current => _current ??= new();

    /// <summary>Replaces the synchronization information for a collection.</summary>
    /// <param name="collection">The collection identity.</param>
    /// <param name="context">The lock object or weak callback context.</param>
    /// <param name="callback">The callback, or null for monitor synchronization.</param>
    internal void Register(IEnumerable collection, object? context, CollectionSynchronizationCallback? callback)
    {
        var record = EnsureCollectionRecord(collection, null);
        List<CollectionView> views = [];
        lock (_gate)
        {
            record.SynchronizationInfo = new(context, callback);
            foreach (var reference in record.CachedViews)
            {
                if (reference.TryGetTarget(out var view))
                {
                    views.Add(view);
                }
            }

            _ = record.CachedViews.RemoveAll(static reference => !reference.TryGetTarget(out _));
        }

        foreach (var view in views)
        {
            view.SetAllowsCrossThreadChanges(GetSynchronizationInfo(collection).IsSynchronized);
        }
    }

    /// <summary>Gets or creates a view after registering its source collection.</summary>
    /// <param name="collection">The source identity.</param>
    /// <param name="owner">The default-view marker or weakly owned collection-view source.</param>
    /// <param name="collectionViewType">The requested exact view type, or null for the default.</param>
    /// <param name="getSourceItem">The optional binding source-item lookup.</param>
    /// <param name="createView">Creates the default view outside the registry gate.</param>
    /// <param name="viewRecord">The existing or newly cached view record, when available.</param>
    /// <returns>Whether a view was found or created.</returns>
    internal bool TryGetViewRecord(
        object collection,
        object owner,
        Type? collectionViewType,
        Func<object, object?>? getSourceItem,
        TryCreateViewCallback createView,
        [NotNullWhen(true)] out CollectionViewRecord? viewRecord)
    {
        if (collection is CollectionView directView)
        {
            ValidateViewType(directView, collectionViewType);
            viewRecord = new(directView);
            return true;
        }

        var record = EnsureCollectionRecord(collection, getSourceItem);
        if (GetCachedView(record, owner, collectionViewType) is { } existing)
        {
            viewRecord = existing;
            return true;
        }

        var list = (collection as IListSource)?.GetList();
        var listView = GetListView(list, owner, collectionViewType, getSourceItem, out var listRecord);
        if (listView is not null)
        {
            viewRecord = CacheView(record, owner, listView);
            return true;
        }

        if (!TryCreateRequestedView(collection, list, collectionViewType, createView, out var created))
        {
            viewRecord = null;
            return false;
        }

        var concreteView = created as CollectionView ?? new CollectionViewProxy(created);
        viewRecord = CacheCreatedView(record, listRecord, owner, new(concreteView), out var wasCreated);
        if (!wasCreated)
        {
            return true;
        }

        BindingOperations.OnCollectionViewRegistering(concreteView);
        return true;
    }

    /// <summary>Runs an access under the synchronization registered on the calling thread.</summary>
    /// <param name="collection">The collection identity, which may be null.</param>
    /// <param name="accessMethod">The application access action.</param>
    /// <param name="writeAccess">Whether the action modifies the collection.</param>
    internal void AccessCollection(IEnumerable? collection, Action? accessMethod, bool writeAccess) =>
        GetSynchronizationInfo(collection).AccessCollection(collection, accessMethod, writeAccess);

    /// <summary>Gets the current registration without creating a collection record.</summary>
    /// <param name="collection">The collection identity, which may be null.</param>
    /// <returns>The registration snapshot.</returns>
    internal SynchronizationInfo GetSynchronizationInfo(IEnumerable? collection)
    {
        var key = new WeakCollectionKey(collection);
        lock (_gate)
        {
            return _records.TryGetValue(key, out var reference) && reference.TryGetTarget(out var record)
                ? record.SynchronizationInfo
                : default;
        }
    }

    /// <summary>Selects the factory or view identity before falling back to a backing list.</summary>
    /// <param name="collection">The requested source identity.</param>
    /// <param name="list">The optional backing list.</param>
    /// <returns>The source passed to view creation.</returns>
    private static object GetViewSource(object collection, IList? list) =>
        collection is ICollectionView or ICollectionViewFactory ? collection : list ?? collection;

    /// <summary>Constructs the requested exact type after resolving an optional backing list.</summary>
    /// <param name="collection">The outer source identity.</param>
    /// <param name="list">The optional backing list.</param>
    /// <param name="collectionViewType">The requested type, or null for default selection.</param>
    /// <param name="createView">Creates the default view when no custom type is required.</param>
    /// <param name="view">The created view, when available.</param>
    /// <returns>Whether the source supplied a view.</returns>
    private static bool TryCreateRequestedView(object collection, IList? list, Type? collectionViewType, TryCreateViewCallback createView, [NotNullWhen(true)] out ICollectionView? view)
    {
        if (collectionViewType is null || collection is ICollectionView)
        {
            return createView(GetViewSource(collection, list), out view);
        }

        if (!typeof(ICollectionView).IsAssignableFrom(collectionViewType))
        {
            throw new ArgumentException($"'{collectionViewType.Name}' type is not a CollectionView type.");
        }

        try
        {
            view = Activator.CreateInstance(collectionViewType, BindingFlags.CreateInstance, null, [list ?? collection], null) as ICollectionView;
            return view is not null;
        }
        catch (MissingMethodException exception)
        {
            throw new ArgumentException($"'{collectionViewType.Name}' does not have a constructor that accepts collection type '{collection.GetType()}'.", exception);
        }
    }

    /// <summary>Rejects a cached view whose original exact type differs from the requested type.</summary>
    /// <param name="view">The cached concrete view or internal proxy.</param>
    /// <param name="collectionViewType">The requested type, or null to accept any cached view.</param>
    private static void ValidateViewType(ICollectionView view, Type? collectionViewType)
    {
        if (collectionViewType is null)
        {
            return;
        }

        var cachedType = view is CollectionViewProxy proxy ? proxy.ProxiedView.GetType() : view.GetType();
        if (cachedType == collectionViewType)
        {
            return;
        }

        throw new ArgumentException($"Cannot get CollectionView of type '{collectionViewType}' for CollectionViewSource that already uses type '{cachedType}'.");
    }

    /// <summary>Stores an owner alias while the registry gate is held.</summary>
    /// <param name="record">The source record.</param>
    /// <param name="owner">The weak view owner.</param>
    /// <param name="viewRecord">The cached view record.</param>
    /// <returns>The existing or newly inserted view record.</returns>
    private static CollectionViewRecord CacheViewUnderGate(CollectionRecord record, object owner, CollectionViewRecord viewRecord)
    {
        if (record.Views.TryGetValue(owner, out var existing))
        {
            return existing;
        }

        record.Views.Add(owner, viewRecord);
        if (viewRecord.View is CollectionView cached)
        {
            record.CachedViews.Add(new(cached));
        }

        return viewRecord;
    }

    /// <summary>Reads an owner-scoped view without invoking application code.</summary>
    /// <param name="record">The collection's record.</param>
    /// <param name="owner">The view owner.</param>
    /// <param name="collectionViewType">The exact type required of a cached view.</param>
    /// <returns>The cached view record, or null.</returns>
    private CollectionViewRecord? GetCachedView(CollectionRecord record, object owner, Type? collectionViewType)
    {
        CollectionViewRecord? view;
        lock (_gate)
        {
            _ = record.Views.TryGetValue(owner, out view);
        }

        if (view is not null)
        {
            ValidateViewType(view.View, collectionViewType);
        }

        return view;
    }

    /// <summary>Locates and validates a backing-list view before publishing its outer-source alias.</summary>
    /// <param name="list">The optional backing list.</param>
    /// <param name="owner">The view owner.</param>
    /// <param name="collectionViewType">The exact type required of a cached view.</param>
    /// <param name="getSourceItem">The optional binding source-item lookup.</param>
    /// <param name="listRecord">The backing-list registration, when registration is required.</param>
    /// <returns>The previously cached backing-list view, or null.</returns>
    private CollectionViewRecord? GetListView(IList? list, object owner, Type? collectionViewType, Func<object, object?>? getSourceItem, out CollectionRecord? listRecord)
    {
        listRecord = null;
        if (list is null)
        {
            return null;
        }

        if (list is CollectionView directView)
        {
            ValidateViewType(directView, collectionViewType);
            return new(directView);
        }

        listRecord = EnsureCollectionRecord(list, getSourceItem);
        return GetCachedView(listRecord, owner, collectionViewType);
    }

    /// <summary>Aliases a source to a previously cached concrete view.</summary>
    /// <param name="record">The source record.</param>
    /// <param name="owner">The view owner.</param>
    /// <param name="viewRecord">The view record to cache.</param>
    /// <returns>The source's cached view record.</returns>
    private CollectionViewRecord CacheView(CollectionRecord record, object owner, CollectionViewRecord viewRecord)
    {
        lock (_gate)
        {
            return CacheViewUnderGate(record, owner, viewRecord);
        }
    }

    /// <summary>Publishes both list aliases before notifying application code.</summary>
    /// <param name="record">The outer source record.</param>
    /// <param name="listRecord">The optional backing-list record.</param>
    /// <param name="owner">The view owner.</param>
    /// <param name="viewRecord">The newly created view record.</param>
    /// <param name="wasCreated">Whether this call published a new view.</param>
    /// <returns>The cached view record, including a reentrant creation winner.</returns>
    private CollectionViewRecord CacheCreatedView(CollectionRecord record, CollectionRecord? listRecord, object owner, CollectionViewRecord viewRecord, out bool wasCreated)
    {
        lock (_gate)
        {
            if (record.Views.TryGetValue(owner, out var existing))
            {
                wasCreated = false;
                return existing;
            }

            var cached = listRecord is null ? viewRecord : CacheViewUnderGate(listRecord, owner, viewRecord);
            wasCreated = ReferenceEquals(cached, viewRecord);
            return CacheViewUnderGate(record, owner, cached);
        }
    }

    /// <summary>Inserts a record before asking application code for its parent or announcing it.</summary>
    /// <param name="collection">The collection identity.</param>
    /// <param name="getSourceItem">The optional binding source-item lookup.</param>
    /// <returns>The previously inserted or newly created record.</returns>
    private CollectionRecord EnsureCollectionRecord(object collection, Func<object, object?>? getSourceItem)
    {
        var key = new WeakCollectionKey(collection);
        CollectionRecord record;
        lock (_gate)
        {
            if (_records.TryGetValue(key, out var reference) && reference.TryGetTarget(out var existing))
            {
                return existing;
            }

            RemoveCollectedCollections();
            record = _recordLifetimes.GetValue(collection, static _ => new());
            _records[key] = new(record);
        }

        var parent = getSourceItem?.Invoke(collection);
        if (collection is IEnumerable enumerable)
        {
            BindingOperations.OnCollectionRegistering(enumerable, parent);
        }

        return record;
    }

    /// <summary>Removes source identities whose collection records have expired.</summary>
    private void RemoveCollectedCollections()
    {
        List<WeakCollectionKey>? collected = null;
        foreach (var entry in _records)
        {
            if (entry.Key.Target is null || !entry.Value.TryGetTarget(out _))
            {
                (collected ??= []).Add(entry.Key);
            }
        }

        foreach (var key in collected ?? [])
        {
            _ = _records.Remove(key);
        }
    }

    /// <summary>Captures one synchronization policy without retaining application callback owners.</summary>
    internal readonly record struct SynchronizationInfo
    {
        /// <summary>Distinguishes a static callback from a collected callback target.</summary>
        private static readonly object StaticCallbackTarget = new();

        /// <summary>Retains the sentinel weak reference without retaining application targets.</summary>
        private static readonly WeakReference StaticCallbackReference = new(StaticCallbackTarget);

        /// <summary>Stores a strong monitor object or a weak callback context.</summary>
        private readonly object? _context;

        /// <summary>Retains the callback method independently of its application target.</summary>
        private readonly MethodInfo? _callbackMethod;

        /// <summary>References the callback target weakly, or references the static sentinel.</summary>
        private readonly WeakReference? _callbackTarget;

        /// <summary>Initializes a new instance of the <see cref="SynchronizationInfo"/> struct.</summary>
        /// <param name="context">The monitor object or callback context.</param>
        /// <param name="callback">The callback, or null for monitor synchronization.</param>
        internal SynchronizationInfo(object? context, CollectionSynchronizationCallback? callback)
        {
            if (callback is null)
            {
                _context = context;
                _callbackMethod = null;
                _callbackTarget = null;
            }
            else
            {
                _context = new WeakReference(context);
                _callbackMethod = callback.Method;
                _callbackTarget = callback.Target is { } target ? new(target) : StaticCallbackReference;
            }
        }

        /// <summary>Gets whether a monitor or callback was registered, including an expired weak callback.</summary>
        internal bool IsSynchronized => _context is not null || _callbackMethod is not null;

        /// <summary>Invokes the application policy or directly acquires its monitor.</summary>
        /// <param name="collection">The collection passed back to the callback.</param>
        /// <param name="accessMethod">The access action passed back to the callback.</param>
        /// <param name="writeAccess">Whether the access modifies the collection.</param>
        internal void AccessCollection(IEnumerable? collection, Action? accessMethod, bool writeAccess)
        {
            if (_callbackMethod is not null)
            {
                var callbackTarget = _callbackTarget!.Target ?? throw new InvalidOperationException(
                    $"Synchronization callback for '{collection}' collection is no longer available.\\n This could happen if the callback is an anonymous method.");
                var target = ReferenceEquals(_callbackTarget, StaticCallbackReference) ? null : callbackTarget;
                var context = _context is WeakReference reference ? reference.Target : _context;
                _ = _callbackMethod.Invoke(target, [collection, context, accessMethod, writeAccess]);
            }
            else if (_context is not null)
            {
                lock (_context)
                {
                    accessMethod!();
                }
            }
            else
            {
                accessMethod!();
            }
        }
    }

    /// <summary>Preserves weak collection identity and the canonical virtual hash-code lookup.</summary>
    private readonly struct WeakCollectionKey : IEquatable<WeakCollectionKey>
    {
        /// <summary>The canonical hash used for null lookup keys.</summary>
        private const int NullHashCode = 314_159;

        /// <summary>References the collection without extending its lifetime.</summary>
        private readonly WeakReference _reference;

        /// <summary>Stores the collection hash calculated when this lookup key was created.</summary>
        private readonly int _hashCode;

        /// <summary>Initializes a new instance of the <see cref="WeakCollectionKey"/> struct.</summary>
        /// <param name="collection">The collection identity.</param>
        internal WeakCollectionKey(object? collection)
        {
            _reference = new(collection);
            _hashCode = collection?.GetHashCode() ?? NullHashCode;
        }

        /// <summary>Gets the currently live collection.</summary>
        internal object? Target => _reference.Target;

        /// <summary>Compares two weak collection identities.</summary>
        /// <param name="left">The first identity.</param>
        /// <param name="right">The second identity.</param>
        /// <returns>Whether both identities match.</returns>
        public static bool operator ==(WeakCollectionKey left, WeakCollectionKey right) => left.Equals(right);

        /// <summary>Compares two weak collection identities for inequality.</summary>
        /// <param name="left">The first identity.</param>
        /// <param name="right">The second identity.</param>
        /// <returns>Whether the identities differ.</returns>
        public static bool operator !=(WeakCollectionKey left, WeakCollectionKey right) => !left.Equals(right);

        /// <inheritdoc/>
        public bool Equals(WeakCollectionKey other)
        {
            var target = Target;
            var otherTarget = other.Target;
            return target is not null && otherTarget is not null
                ? ReferenceEquals(target, otherTarget)
                : ReferenceEquals(_reference, other._reference);
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is WeakCollectionKey other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => _hashCode;
    }

    /// <summary>Shares synchronization and owner-scoped cached views for one weak collection identity.</summary>
    private sealed class CollectionRecord
    {
        /// <summary>Gets or sets the collection's current synchronization policy.</summary>
        internal SynchronizationInfo SynchronizationInfo { get; set; }

        /// <summary>Gets views retained only while their default or CollectionViewSource owner lives.</summary>
        internal ConditionalWeakTable<object, CollectionViewRecord> Views { get; } = new();

        /// <summary>Gets weak references used to update live cached views after policy changes.</summary>
        internal List<WeakReference<CollectionView>> CachedViews { get; } = [];
    }
}
