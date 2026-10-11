// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Stores local resources and resolves merged dictionaries in reverse order.</summary>
public partial class ResourceDictionary : IDictionary, IDictionary<object, object>
{
    /// <summary>The authority of the pack URIs that name the resources of the application.</summary>
    private const string ApplicationAuthority = "application:,,,";

    /// <summary>Stores compiled dictionary factories.</summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Func<ResourceDictionary>> Sources = new(StringComparer.Ordinal);

    /// <summary>The handlers of <see cref="Changed"/>, one or more for each resource reference and element.</summary>
    private static readonly StaticEventHandlerList ChangedHandlers = new();

    /// <summary>The handlers of <see cref="Invalidating"/>, one for each resource reference.</summary>
    private static readonly StaticEventHandlerList InvalidatingHandlers = new();

    /// <summary>Tracks source factory recursion on the current thread.</summary>
    [ThreadStatic]
    private static HashSet<string>? _loadingSources;

    /// <summary>Tells whether publication of changes is suppressed on the current thread.</summary>
    [ThreadStatic]
    private static bool _publicationSuppressed;

    /// <summary>Tracks mutations even when subscribers belong to another UI thread.</summary>
    private static long _version;

    /// <summary>Synchronizes local storage and publication of merged lookup snapshots.</summary>
    private readonly ResourceDictionaryState _gate = new();

    /// <summary>Stores the shareable local entry backing independently of instance state.</summary>
    private SharedStorage _storage = new();

    /// <summary>Stores merged scopes and their immutable lookup snapshots.</summary>
    private ResourceDictionaryCollection _mergedDictionaries;

    /// <summary>Whether a merged collection has escaped through its public getter.</summary>
    private bool _mergedDictionariesCreated;

    /// <summary>Stores whether local entries reject mutation.</summary>
    private bool _isReadOnly;

    /// <summary>Initializes a new instance of the <see cref="ResourceDictionary"/> class.</summary>
    public ResourceDictionary() => _mergedDictionaries = new(_gate);

    /// <summary>Notifies resource consumers of mutations.</summary>
    internal static event EventHandler? Changed
    {
        add => ChangedHandlers.Add(value);
        remove => ChangedHandlers.Remove(value);
    }

    /// <summary>Marks affected expression caches before consumers begin synchronous refresh.</summary>
    internal static event EventHandler? Invalidating
    {
        add => InvalidatingHandlers.Add(value);
        remove => InvalidatingHandlers.Remove(value);
    }

    /// <summary>Gets merged dictionaries, with the last dictionary taking precedence.</summary>
    public Collection<ResourceDictionary> MergedDictionaries
    {
        get
        {
            ResourceDictionaryCollection merged;
            lock (_gate)
            {
                merged = _mergedDictionaries;
                if (!_mergedDictionariesCreated)
                {
                    merged.AttachOwner(this);
                    _mergedDictionariesCreated = true;
                }
            }

            return merged;
        }
    }

    /// <summary>Gets or sets a registered compiled source or a package or local file XAML source.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Uri? Source
    {
        get => field;
        set
        {
            ValidateSource(value);

            if (IsUnsafe || !TryGetRegisteredSource(value, out var factory))
            {
                field = value;
                LoadPackageSource(value);
                return;
            }

            EnforceCompiledSourceBoundary(value);

            lock (_gate)
            {
                if (_isReadOnly)
                {
                    field = value;
                    ThrowIfReadOnly();
                }
            }

            bool publish = LoadSource(value, factory);
            lock (_gate)
            {
                field = value;
                publish |= _gate.RecordMutation();
            }

            PublishMutation(publish, this);
        }
    }

    /// <summary>Gets local keys.</summary>
#nullable disable annotations
    public ICollection Keys
#nullable restore annotations
    {
        get
        {
            using var storage = LockStorage();
            var keys = new object[storage.Values.Count];
            storage.Values.Keys.CopyTo(keys, 0);
            return keys;
        }
    }

    /// <summary>Gets local values.</summary>
#nullable disable annotations
    public ICollection Values
#nullable restore annotations
    {
        get
        {
            var entries = GetEntriesSnapshot();
            var values = new object[entries.Length];
            for (var index = 0; index < entries.Length; index++)
            {
                if (entries[index].Value is DeferredResource)
                {
                    return new DeferredValuesCollection(this, entries);
                }

                values[index] = entries[index].Value;
            }

            return values;
        }
    }

    /// <summary>Gets the local entry count.</summary>
    public int Count
    {
        get
        {
            using var storage = LockStorage();
            return storage.Values.Count;
        }
    }

    /// <summary>Gets whether entries are read-only.</summary>
    public bool IsReadOnly
    {
        get
        {
            lock (_gate)
            {
                return _isReadOnly;
            }
        }
        internal set => SetReadOnly(value, [with(comparer: ReferenceEqualityComparer.Instance)]);
    }

    /// <summary>Gets or sets a value indicating whether the source was produced by a <see cref="ThemeDictionaryExtension"/>.</summary>
    internal bool IsSourcedFromThemeDictionary { get; set; }

    /// <summary>Gets a resolved resource or sets a local entry.</summary>
    /// <param name="key">The resource key.</param>
    /// <returns>The resolved resource.</returns>
#nullable disable annotations
    public object this[object key]
#nullable restore annotations
    {
        get => TryGetValue(key, out var value) ? value : throw new KeyNotFoundException($"Resource '{key}' was not found.");
        set
        {
            PrepareResourceValue(value);
            bool publish;
            using (var storage = LockStorage())
            {
                ThrowIfReadOnly();
                storage.Values[key] = value;
                publish = _gate.RecordMutation();
            }

            PublishMutation(publish, this, key);
        }
    }

    /// <summary>Registers an exact relative or absolute compiled source URI.</summary>
    /// <param name="source">The source URI.</param>
    /// <param name="factory">The dictionary factory.</param>
    public static void RegisterSource(Uri source, Func<ResourceDictionary> factory)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(factory);
        Sources[source.OriginalString] = factory;
    }

    /// <summary>Adds a local entry.</summary>
    /// <param name="key">The resource key.</param>
    /// <param name="value">The resource value.</param>
#nullable disable annotations
    public void Add(object key, object value)
#nullable restore annotations
    {
        PrepareResourceValue(value);
        bool publish;
        using (var storage = LockStorage())
        {
            ThrowIfReadOnly();
            storage.Values.Add(key, value);
            publish = _gate.RecordMutation();
        }

        PublishMutation(publish, this, key);
    }

    /// <summary>Adds a local entry.</summary>
    /// <param name="item">The resource entry.</param>
    void ICollection<KeyValuePair<object, object>>.Add(KeyValuePair<object, object> item) => Add(item.Key, item.Value);

    /// <summary>Clears local entries.</summary>
    public void Clear()
    {
        bool publish;
        using (var storage = LockStorage())
        {
            ThrowIfReadOnly();
            storage.Values.Clear();
            publish = _gate.RecordMutation();
        }

        PublishMutation(publish, this);
    }

    /// <summary>Reports whether a resource resolves.</summary>
    /// <param name="key">The resource key.</param>
    /// <returns>Whether a resource resolves.</returns>
    public bool ContainsKey(object key) => TryGetValue(key, false, out _, out _);

    /// <summary>Reports whether a matching local entry exists.</summary>
    /// <param name="item">The resource entry.</param>
    /// <returns>Whether the entry exists.</returns>
    bool ICollection<KeyValuePair<object, object>>.Contains(KeyValuePair<object, object> item)
    {
        object value;
        using (var storage = LockStorage())
        {
            if (!storage.Values.TryGetValue(item.Key, out value!))
            {
                return false;
            }
        }

        return Equals(ProjectSnapshotValue(item.Key, value), item.Value);
    }

    /// <summary>Copies local entries.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The destination offset.</param>
    void ICollection<KeyValuePair<object, object>>.CopyTo(KeyValuePair<object, object>[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        var entries = GetEntriesSnapshot();
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
        if (array.Length - arrayIndex < entries.Length)
        {
            throw new ArgumentException("The destination does not have enough space for the local entries.", nameof(array));
        }

        for (var index = 0; index < entries.Length; index++)
        {
            var entry = entries[index];
            array[arrayIndex + index] = new(entry.Key, ProjectSnapshotValue(entry.Key, entry.Value));
        }
    }

    /// <summary>Removes a local entry.</summary>
    /// <param name="key">The resource key.</param>
#nullable disable annotations
    public void Remove(object key)
#nullable restore annotations
        => _ = RemoveCore(key);

    /// <summary>Removes a matching local entry.</summary>
    /// <param name="item">The resource entry.</param>
    /// <returns>Whether an entry was removed.</returns>
    bool ICollection<KeyValuePair<object, object>>.Remove(KeyValuePair<object, object> item)
    {
        object value;
        using (var storage = LockStorage())
        {
            ThrowIfReadOnly();
            if (!storage.Values.TryGetValue(item.Key, out value!))
            {
                return false;
            }
        }

        var requestedValue = ProjectSnapshotValue(item.Key, value);
        if (!Equals(requestedValue, item.Value))
        {
            return false;
        }

        object current;
        using (var storage = LockStorage())
        {
            ThrowIfReadOnly();
            if (!storage.Values.TryGetValue(item.Key, out current!))
            {
                return false;
            }
        }

        if (!ReferenceEquals(current, value) && (value is not DeferredResource || !Equals(current, requestedValue)))
        {
            return false;
        }

        return RemoveCapturedEntry(item.Key, current);
    }

    /// <summary>Resolves a local or merged resource.</summary>
    /// <param name="key">The resource key.</param>
    /// <param name="value">The resolved resource.</param>
    /// <returns>Whether a resource was found.</returns>
    public bool TryGetValue(object key, out object value) => TryGetValue(key, out value, out _);

    /// <summary>Enumerates local entries.</summary>
    /// <returns>The entry enumerator.</returns>
#nullable disable annotations
    public IDictionaryEnumerator GetEnumerator()
#nullable restore annotations
    {
        var entries = GetEntriesSnapshot();
        return new EntryEnumerator(HasDeferredEntries(entries) ? this : null, entries);
    }

    /// <summary>Enumerates local entries.</summary>
    /// <returns>The entry enumerator.</returns>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Notifies weak resource subscribers.</summary>
    internal static void NotifyChanged()
    {
        AdvanceVersion();
        PublishMutation(true);
    }

    /// <summary>Notifies weak resource subscribers of a change of the theme dictionaries, naming the keys that can differ so that elements that use none of them can stay as they are.</summary>
    /// <param name="changedKeys">The keys of the dictionaries that were added, removed or replaced.</param>
    /// <param name="scope">The element whose resources changed, so that only the elements below it and the expressions that read them are told; null for the application resources.</param>
    internal static void NotifyChanged(HashSet<object> changedKeys, FrameworkElement? scope)
    {
        AdvanceVersion();
        ResourceMutationEventArgs change = new(changedKeys, scope);
        var dictionary = scope?.Resources;
        InvalidatingHandlers.Raise(dictionary, change);
        if (_publicationSuppressed)
        {
            return;
        }

        ChangedHandlers.Raise(dictionary, change);
    }

    /// <summary>Refreshes resource scope selection without invalidating unrelated dictionary caches.</summary>
    internal static void NotifyScopeChanged()
    {
        AdvanceVersion();
        PublishChanged(true, null);
    }

    /// <summary>Delivers an accepted owner's notification outside its storage gate.</summary>
    /// <param name="publish">Whether the accepted mutation permits immediate publication.</param>
    /// <param name="dictionary">The edited scope, or null for an application scope change.</param>
    /// <param name="key">The edited key, or null for a whole scope change.</param>
    /// <param name="mergedChange">The affected merged dictionaries, when applicable.</param>
    internal static void PublishMutation(bool publish, ResourceDictionary? dictionary = null, object? key = null, NotifyCollectionChangedEventArgs? mergedChange = null)
    {
        dictionary?.SynchronizeInheritanceContexts();
        InvalidateMutation(dictionary, key, mergedChange);
        PublishChanged(publish, dictionary, key, mergedChange);
    }

    /// <summary>Invalidates affected expression caches before arbitrary public observers can interrupt publication.</summary>
    /// <param name="dictionary">The edited scope.</param>
    /// <param name="key">The edited key, or null for a whole scope change.</param>
    /// <param name="mergedChange">The affected merged dictionaries, when applicable.</param>
    internal static void InvalidateMutation(ResourceDictionary? dictionary, object? key = null, NotifyCollectionChangedEventArgs? mergedChange = null) =>
        InvalidatingHandlers.Raise(dictionary, new ResourceMutationEventArgs(key, mergedChange));

    /// <summary>Publishes an accepted mutation after its public collection callbacks reach the established global-notification point.</summary>
    /// <param name="publish">Whether the accepted mutation permits immediate publication.</param>
    /// <param name="dictionary">The edited scope.</param>
    /// <param name="key">The edited key, or null for a whole scope change.</param>
    /// <param name="mergedChange">The affected merged dictionaries, when applicable.</param>
    internal static void PublishChanged(bool publish, ResourceDictionary? dictionary, object? key = null, NotifyCollectionChangedEventArgs? mergedChange = null)
    {
        if (!publish || _publicationSuppressed)
        {
            return;
        }

        ChangedHandlers.Raise(dictionary, new ResourceMutationEventArgs(key, mergedChange));
    }

    /// <summary>Stops publishing changes of dictionaries on the current thread, while a dictionary that nobody uses yet is built.</summary>
    /// <returns>Whether publication was suppressed before, to hand to <see cref="RestorePublication"/>.</returns>
    internal static bool SuppressPublication()
    {
        var previous = _publicationSuppressed;
        _publicationSuppressed = true;
        return previous;
    }

    /// <summary>Restores the publication of changes that <see cref="SuppressPublication"/> stopped.</summary>
    /// <param name="previous">The value that <see cref="SuppressPublication"/> returned.</param>
    internal static void RestorePublication(bool previous) => _publicationSuppressed = previous;

    /// <summary>Marks a style mutation for resolution before the next read or layout pass.</summary>
    internal static void AdvanceVersion() => _ = Interlocked.Increment(ref _version);

    /// <summary>Reads the current mutation generation.</summary>
    /// <returns>The generation visible across UI threads.</returns>
    internal static long GetVersion() => Interlocked.Read(ref _version);

    /// <summary>Gets a stamp that changes whenever this dictionary or one of its merged dictionaries accepts a mutation.</summary>
    /// <returns>The sum of the mutation counts of the tree of dictionaries.</returns>
    internal long GetMutationStamp()
    {
        var stamp = _gate.Mutations;
        var merged = _mergedDictionaries.GetSnapshot();
        for (var index = 0; index < merged.Length; index++)
        {
            stamp += merged[index].GetMutationStamp();
        }

        return stamp;
    }

    /// <summary>Checks scope membership without materializing resource values.</summary>
    /// <param name="dictionary">The edited dictionary.</param>
    /// <param name="path">The current merged dictionary path.</param>
    /// <returns>Whether the dictionary participates in this scope.</returns>
    internal bool ContainsScope(ResourceDictionary dictionary, ref ResourceDictionaryLookupPath path)
    {
        if (ReferenceEquals(this, dictionary))
        {
            return true;
        }

        if (!path.TryEnter(this))
        {
            return false;
        }

        ResourceDictionary[] merged;
        lock (_gate)
        {
            merged = _mergedDictionaries.GetSnapshot();
        }

        foreach (var child in merged)
        {
            if (child.ContainsScope(dictionary, ref path))
            {
                return true;
            }
        }

        path.Exit(this);
        return false;
    }

    /// <summary>Resolves a resource and its permission for persistent consumer caching.</summary>
    /// <param name="key">The resource key.</param>
    /// <param name="value">The resolved resource.</param>
    /// <param name="canCache">Whether a consumer may retain the requested value.</param>
    /// <returns>Whether a resource was found.</returns>
    internal bool TryGetValue(object key, out object value, out bool canCache) => TryGetValue(key, true, out value, out canCache);

#nullable disable
    /// <summary>Transforms a requested local resource and reports whether consumers may retain it.</summary>
    /// <param name="key">The requested resource key.</param>
    /// <param name="value">The stored value, replaced with the requested value by an override.</param>
    /// <param name="canCache">Whether a consumer may retain the requested value.</param>
    protected virtual void OnGettingValue(object key, ref object value, out bool canCache)
    {
        if (value is DeferredResource deferred)
        {
            value = deferred.GetValue(this, out canCache);
            return;
        }

        canCache = true;
    }
#nullable enable

    /// <summary>Invokes a source factory while rejecting recursive source references.</summary>
    /// <param name="sourceKey">The source identity.</param>
    /// <param name="factory">The compiled factory.</param>
    /// <returns>The loaded dictionary.</returns>
    private static ResourceDictionary CreateSource(string sourceKey, Func<ResourceDictionary> factory)
    {
        var loading = _loadingSources ??= [with(comparer: StringComparer.Ordinal)];
        if (!loading.Add(sourceKey))
        {
            throw new InvalidOperationException("Resource dictionary sources contain a cycle.");
        }

        try
        {
            return factory();
        }
        finally
        {
            _ = loading.Remove(sourceKey);
        }
    }

    /// <summary>Finds the factory registered for a source URI. A URI into a theme assembly of PresentationFramework loads the assembly first, which registers its dictionaries.</summary>
    /// <param name="source">The source URI.</param>
    /// <param name="factory">The registered factory.</param>
    /// <returns>Whether a factory is registered for the URI.</returns>
    private static bool TryGetRegisteredSource(Uri source, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Func<ResourceDictionary>? factory)
    {
        // A pack URI of the application names the same resource as the relative component URI that the assembly registers.
        var relative = source.IsAbsoluteUri && string.Equals(source.Scheme, System.IO.Packaging.PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase)
            && string.Equals(source.Authority, ApplicationAuthority, StringComparison.OrdinalIgnoreCase)
            ? source.AbsolutePath
            : null;
        if (Sources.TryGetValue(source.OriginalString, out factory) || (relative is not null && Sources.TryGetValue(relative, out factory)))
        {
            return true;
        }

        return SystemResources.TryLoadThemeAssembly(source)
            && (Sources.TryGetValue(source.OriginalString, out factory) || (relative is not null && Sources.TryGetValue(relative, out factory)));
    }

    /// <summary>Loads an explicitly registered compiled source.</summary>
    /// <param name="source">The source URI.</param>
    /// <param name="factory">The exact registered factory selected before source mutation.</param>
    /// <returns>Whether an accepted raw edit permits immediate publication.</returns>
    private bool LoadSource(Uri source, Func<ResourceDictionary> factory)
    {
        var loaded = CreateSource(source.OriginalString, factory);
        ArgumentNullException.ThrowIfNull(loaded);
        if (ReferenceEquals(loaded, this))
        {
            throw new InvalidOperationException("A source cannot return its receiving dictionary.");
        }

        var entries = loaded.GetEntriesSnapshot();
        var merged = loaded._mergedDictionaries.GetSnapshot();
        var publish = false;
        var mutationStarted = false;
        try
        {
            using var storage = LockStorage();
            ThrowIfReadOnly();
            storage.Values.Clear();
            mutationStarted = true;
            publish = _gate.RecordMutation();
            foreach (var item in entries)
            {
                storage.Values.Add(item.Key, item.Value);
                publish |= _gate.RecordMutation();
            }
        }
        catch
        {
            if (mutationStarted)
            {
                PublishMutation(false, this);
            }

            throw;
        }

        MergedDictionaries.Clear();
        foreach (var dictionary in merged)
        {
            MergedDictionaries.Add(dictionary);
        }

        return publish;
    }

    /// <summary>Resolves a resource or checks raw existence without executing value callbacks.</summary>
    /// <param name="key">The resource key.</param>
    /// <param name="materialize">Whether to invoke the winning owner's value hook.</param>
    /// <param name="value">The resolved resource.</param>
    /// <param name="canCache">Whether a consumer may retain the requested value.</param>
    /// <returns>Whether a resource was found.</returns>
    private bool TryGetValue(object key, bool materialize, out object value, out bool canCache)
    {
        ArgumentNullException.ThrowIfNull(key);
        ResourceDictionary[] merged;
        bool found;
        using (var storage = LockStorage())
        {
            found = storage.Values.TryGetValue(key, out value!);
            merged = _mergedDictionaries.GetSnapshot();
        }

        canCache = true;
        if (found)
        {
            return TryGetLocalResourceValue(key, materialize, ref value, out canCache, out _);
        }

        if (merged.Length == 0)
        {
            value = null!;
            return false;
        }

        return ResolveMerged(key, materialize, out value, out canCache);
    }

    /// <summary>Keeps stack-path initialization outside the ordinary local-lookup frame.</summary>
    /// <param name="key">The resource key.</param>
    /// <param name="materialize">Whether to invoke the winning owner's value hook.</param>
    /// <param name="value">The resolved resource.</param>
    /// <param name="canCache">Whether a consumer may retain the requested value.</param>
    /// <returns>Whether a resource was found.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private bool ResolveMerged(object key, bool materialize, out object value, out bool canCache)
    {
        ResourceDictionaryLookupPath path = default;
        return Resolve(key, materialize, ref path, out value, out canCache, out _);
    }

    /// <summary>Resolves resources while detecting cycles.</summary>
    /// <param name="key">The resource key.</param>
    /// <param name="materialize">Whether to invoke the winning owner's value hook.</param>
    /// <param name="path">The current dictionary path owned by this lookup.</param>
    /// <param name="value">The resolved resource.</param>
    /// <param name="canCache">Whether a consumer may retain the requested value.</param>
    /// <param name="deferredNull">Whether a deferred location supplies null while allowing its parent to search earlier siblings.</param>
    /// <returns>Whether a resource was found.</returns>
    private bool Resolve(object key, bool materialize, ref ResourceDictionaryLookupPath path, out object value, out bool canCache, out bool deferredNull)
    {
        if (!path.TryEnter(this))
        {
            throw new InvalidOperationException("Merged dictionaries contain a cycle.");
        }

        ResourceDictionary[] merged;
        bool found;
        using (var storage = LockStorage())
        {
            found = storage.Values.TryGetValue(key, out value!);
            merged = _mergedDictionaries.GetSnapshot();
        }

        canCache = true;
        deferredNull = false;
        if (found)
        {
            var resolved = TryGetLocalResourceValue(key, materialize, ref value, out canCache, out deferredNull);
            path.Exit(this);
            return resolved;
        }

        for (var index = merged.Length - 1; index >= 0; index--)
        {
            if (merged[index].Resolve(key, materialize, ref path, out value, out canCache, out var childDeferredNull))
            {
                if (!childDeferredNull)
                {
                    deferredNull = false;
                    path.Exit(this);
                    return true;
                }

                deferredNull = true;
            }
        }

        path.Exit(this);
        value = null!;
        return deferredNull;
    }

    /// <summary>Captures local entries without retaining a lock during enumeration or source callbacks.</summary>
    /// <returns>The stable local entry snapshot.</returns>
    private KeyValuePair<object, object>[] GetEntriesSnapshot()
    {
        using var storage = LockStorage();
        var entries = new KeyValuePair<object, object>[storage.Values.Count];
        ((ICollection<KeyValuePair<object, object>>)storage.Values).CopyTo(entries, 0);
        return entries;
    }
}
