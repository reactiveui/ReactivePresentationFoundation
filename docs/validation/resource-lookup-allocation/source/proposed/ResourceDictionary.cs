// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Stores local resources and resolves merged dictionaries in reverse order.</summary>
public sealed class ResourceDictionary : IDictionary<object, object>
{
    /// <summary>Stores compiled dictionary factories.</summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Func<ResourceDictionary>> Sources = new(StringComparer.Ordinal);

    /// <summary>Tracks source factory recursion on the current thread.</summary>
    [ThreadStatic]
    private static HashSet<string>? _loadingSources;

    /// <summary>Tracks mutations even when subscribers belong to another UI thread.</summary>
    private static long _version;

    /// <summary>Stores local entries.</summary>
    private readonly Dictionary<object, object> _values = [];

    /// <summary>Synchronizes local storage and publication of merged lookup snapshots.</summary>
    private readonly object _gate = new();

    /// <summary>Stores merged scopes and their immutable lookup snapshots.</summary>
    private readonly ResourceDictionaryCollection _mergedDictionaries;

    /// <summary>Initializes a new instance of the <see cref="ResourceDictionary"/> class.</summary>
    public ResourceDictionary()
    {
        _mergedDictionaries = new(_gate);
        _mergedDictionaries.CollectionChanged += static (_, _) => NotifyChanged();
    }

    /// <summary>Notifies resource consumers of mutations.</summary>
    internal static event EventHandler? Changed;

    /// <summary>Gets merged dictionaries, with the last dictionary taking precedence.</summary>
    public ObservableCollection<ResourceDictionary> MergedDictionaries => _mergedDictionaries;

    /// <summary>Gets or sets the registered compiled source.</summary>
    public Uri? Source
    {
        get => field;
        set
        {
            if (value is null)
            {
                lock (_gate)
                {
                    _values.Clear();
                }

                MergedDictionaries.Clear();
                field = null;
                NotifyChanged();
                return;
            }

            LoadSource(value);
            field = value;
            NotifyChanged();
        }
    }

    /// <summary>Gets local keys.</summary>
    public ICollection<object> Keys
    {
        get
        {
            lock (_gate)
            {
                var keys = new object[_values.Count];
                _values.Keys.CopyTo(keys, 0);
                return keys;
            }
        }
    }

    /// <summary>Gets local values.</summary>
    public ICollection<object> Values
    {
        get
        {
            lock (_gate)
            {
                var values = new object[_values.Count];
                _values.Values.CopyTo(values, 0);
                return values;
            }
        }
    }

    /// <summary>Gets the local entry count.</summary>
    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _values.Count;
            }
        }
    }

    /// <summary>Gets whether entries are read-only.</summary>
    public bool IsReadOnly => false;

    /// <summary>Gets a resolved resource or sets a local entry.</summary>
    /// <param name="key">The resource key.</param>
    /// <returns>The resolved resource.</returns>
    public object this[object key]
    {
        get => TryGetValue(key, out var value) ? value : throw new KeyNotFoundException($"Resource '{key}' was not found.");
        set
        {
            lock (_gate)
            {
                _values[key] = value;
            }

            NotifyChanged();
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
    public void Add(object key, object value)
    {
        lock (_gate)
        {
            _values.Add(key, value);
        }

        NotifyChanged();
    }

    /// <summary>Adds a local entry.</summary>
    /// <param name="item">The resource entry.</param>
    public void Add(KeyValuePair<object, object> item) => Add(item.Key, item.Value);

    /// <summary>Clears local entries.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _values.Clear();
        }

        NotifyChanged();
    }

    /// <summary>Reports whether a resource resolves.</summary>
    /// <param name="key">The resource key.</param>
    /// <returns>Whether a resource resolves.</returns>
    public bool ContainsKey(object key) => TryGetValue(key, out _);

    /// <summary>Reports whether a matching local entry exists.</summary>
    /// <param name="item">The resource entry.</param>
    /// <returns>Whether the entry exists.</returns>
    public bool Contains(KeyValuePair<object, object> item)
    {
        lock (_gate)
        {
            return ((ICollection<KeyValuePair<object, object>>)_values).Contains(item);
        }
    }

    /// <summary>Copies local entries.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The destination offset.</param>
    public void CopyTo(KeyValuePair<object, object>[] array, int arrayIndex)
    {
        lock (_gate)
        {
            ((ICollection<KeyValuePair<object, object>>)_values).CopyTo(array, arrayIndex);
        }
    }

    /// <summary>Removes a local entry.</summary>
    /// <param name="key">The resource key.</param>
    /// <returns>Whether an entry was removed.</returns>
    public bool Remove(object key)
    {
        bool removed;
        lock (_gate)
        {
            removed = _values.Remove(key);
        }

        if (removed)
        {
            NotifyChanged();
        }

        return removed;
    }

    /// <summary>Removes a matching local entry.</summary>
    /// <param name="item">The resource entry.</param>
    /// <returns>Whether an entry was removed.</returns>
    public bool Remove(KeyValuePair<object, object> item)
    {
        bool removed;
        lock (_gate)
        {
            removed = ((ICollection<KeyValuePair<object, object>>)_values).Remove(item);
        }

        if (removed)
        {
            NotifyChanged();
        }

        return removed;
    }

    /// <summary>Resolves a local or merged resource.</summary>
    /// <param name="key">The resource key.</param>
    /// <param name="value">The resolved resource.</param>
    /// <returns>Whether a resource was found.</returns>
    public bool TryGetValue(object key, out object value)
    {
        ArgumentNullException.ThrowIfNull(key);
        ResourceDictionary[] merged;
        lock (_gate)
        {
            if (_values.TryGetValue(key, out value!))
            {
                return true;
            }

            merged = _mergedDictionaries.GetSnapshot();
        }

        if (merged.Length == 0)
        {
            value = null!;
            return false;
        }

        return ResolveMerged(key, out value);
    }

    /// <summary>Enumerates local entries.</summary>
    /// <returns>The entry enumerator.</returns>
    public IEnumerator<KeyValuePair<object, object>> GetEnumerator() => ((IEnumerable<KeyValuePair<object, object>>)GetEntriesSnapshot()).GetEnumerator();

    /// <summary>Enumerates local entries.</summary>
    /// <returns>The entry enumerator.</returns>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Notifies weak resource subscribers.</summary>
    internal static void NotifyChanged()
    {
        AdvanceVersion();
        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Marks a style mutation for resolution before the next read or layout pass.</summary>
    internal static void AdvanceVersion() => _ = Interlocked.Increment(ref _version);

    /// <summary>Reads the current mutation generation.</summary>
    /// <returns>The generation visible across UI threads.</returns>
    internal static long GetVersion() => Interlocked.Read(ref _version);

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

    /// <summary>Loads an explicitly registered compiled source.</summary>
    /// <param name="source">The source URI.</param>
    private void LoadSource(Uri source)
    {
        if (!Sources.TryGetValue(source.OriginalString, out var factory))
        {
            throw new InvalidOperationException($"No compiled dictionary is registered for '{source}'.");
        }

        var loaded = CreateSource(source.OriginalString, factory);
        ArgumentNullException.ThrowIfNull(loaded);
        if (ReferenceEquals(loaded, this))
        {
            throw new InvalidOperationException("A source cannot return its receiving dictionary.");
        }

        var entries = loaded.GetEntriesSnapshot();
        var merged = loaded._mergedDictionaries.GetSnapshot();
        lock (_gate)
        {
            _values.Clear();
            foreach (var item in entries)
            {
                _values.Add(item.Key, item.Value);
            }
        }

        MergedDictionaries.Clear();
        foreach (var dictionary in merged)
        {
            MergedDictionaries.Add(dictionary);
        }
    }

    /// <summary>Keeps stack-path initialization outside the ordinary local-lookup frame.</summary>
    /// <param name="key">The resource key.</param>
    /// <param name="value">The resolved resource.</param>
    /// <returns>Whether a resource was found.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private bool ResolveMerged(object key, out object value)
    {
        ResourceDictionaryLookupPath path = default;
        return Resolve(key, ref path, out value);
    }

    /// <summary>Resolves resources while detecting cycles.</summary>
    /// <param name="key">The resource key.</param>
    /// <param name="path">The current dictionary path owned by this lookup.</param>
    /// <param name="value">The resolved resource.</param>
    /// <returns>Whether a resource was found.</returns>
    private bool Resolve(object key, ref ResourceDictionaryLookupPath path, out object value)
    {
        if (!path.TryEnter(this))
        {
            throw new InvalidOperationException("Merged dictionaries contain a cycle.");
        }

        ResourceDictionary[] merged;
        lock (_gate)
        {
            if (_values.TryGetValue(key, out value!))
            {
                return true;
            }

            merged = _mergedDictionaries.GetSnapshot();
        }

        for (var index = merged.Length - 1; index >= 0; index--)
        {
            if (merged[index].Resolve(key, ref path, out value))
            {
                return true;
            }
        }

        path.Exit(this);
        value = null!;
        return false;
    }

    /// <summary>Captures local entries without retaining a lock during enumeration or source callbacks.</summary>
    /// <returns>The stable local entry snapshot.</returns>
    private KeyValuePair<object, object>[] GetEntriesSnapshot()
    {
        lock (_gate)
        {
            var entries = new KeyValuePair<object, object>[_values.Count];
            ((ICollection<KeyValuePair<object, object>>)_values).CopyTo(entries, 0);
            return entries;
        }
    }
}
