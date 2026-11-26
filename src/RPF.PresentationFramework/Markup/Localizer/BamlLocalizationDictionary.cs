// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Markup.Localizer;

#nullable disable annotations

/// <summary>Stores localizable BAML resources indexed by their resource keys.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1490", Justification = "The interface declaration order preserves canonical WPF metadata.")]
public sealed class BamlLocalizationDictionary : ICollection, IEnumerable, IDictionary
{
    /// <summary>Stores the resource entries and their live collection views.</summary>
    private readonly Dictionary<BamlLocalizableResourceKey, BamlLocalizableResource> _resources = new();

    /// <summary>Stores the key of the root element.</summary>
    private BamlLocalizableResourceKey _rootElementKey;

    /// <summary>Gets the number of resources in the dictionary.</summary>
    public int Count => _resources.Count;

    /// <summary>Gets a value indicating whether the dictionary has a fixed size.</summary>
    public bool IsFixedSize => ((IDictionary)_resources).IsFixedSize;

    /// <summary>Gets a value indicating whether the dictionary is read-only.</summary>
    public bool IsReadOnly => ((IDictionary)_resources).IsReadOnly;

    /// <summary>Gets the resource keys.</summary>
    public ICollection Keys => _resources.Keys;

    /// <summary>Gets the root element key, when supplied by BAML extraction.</summary>
    public BamlLocalizableResourceKey RootElementKey => _rootElementKey;

    /// <summary>Gets the resource values.</summary>
    public ICollection Values => _resources.Values;

    /// <inheritdoc/>
    int ICollection.Count => Count;

    /// <inheritdoc/>
    bool ICollection.IsSynchronized => ((ICollection)_resources).IsSynchronized;

    /// <inheritdoc/>
    object ICollection.SyncRoot => ((ICollection)_resources).SyncRoot;

    /// <summary>Gets or sets the resource identified by a key.</summary>
    /// <param name="key">The key identifying the resource.</param>
    /// <returns>The resource identified by the key.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1043", Justification = "Canonical WPF indexes resources by BamlLocalizableResourceKey.")]
    public BamlLocalizableResource this[BamlLocalizableResourceKey key]
    {
        get => _resources[key];

        set => _resources[key] = value;
    }

    /// <inheritdoc/>
    object IDictionary.this[object key]
    {
        get => ((IDictionary)_resources)[key];
        set => ((IDictionary)_resources)[key] = value;
    }

    /// <summary>Adds a resource to the dictionary.</summary>
    /// <param name="key">The resource key.</param>
    /// <param name="value">The resource value.</param>
    public void Add(BamlLocalizableResourceKey key, BamlLocalizableResource value) => _resources.Add(key, value);

    /// <summary>Removes all resources from the dictionary.</summary>
    public void Clear() => _resources.Clear();

    /// <summary>Determines whether the dictionary contains a key.</summary>
    /// <param name="key">The key to locate.</param>
    /// <returns>Whether the dictionary contains the key.</returns>
    public bool Contains(BamlLocalizableResourceKey key) => _resources.ContainsKey(key);

    /// <summary>Copies dictionary entries to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The first destination index.</param>
    public void CopyTo(DictionaryEntry[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
        if (arrayIndex >= array.Length)
        {
            throw new ArgumentException("'arrayIndex' parameter value is equal to or greater than the length of the 'array' parameter value.", nameof(arrayIndex));
        }

        if (Count > array.Length - arrayIndex)
        {
            throw new ArgumentException("The number of elements in this collection is greater than the available space from 'arrayIndex' to the end of destination 'array'.");
        }

        foreach (DictionaryEntry entry in this)
        {
            array[arrayIndex] = entry;
            arrayIndex++;
        }
    }

    /// <summary>Returns an enumerator over the dictionary entries.</summary>
    /// <returns>The dictionary enumerator.</returns>
    public BamlLocalizationDictionaryEnumerator GetEnumerator() => new(((IDictionary)_resources).GetEnumerator());

    /// <summary>Removes the resource identified by a key.</summary>
    /// <param name="key">The key to remove.</param>
    public void Remove(BamlLocalizableResourceKey key) => _resources.Remove(key);

    /// <summary>Creates a copy of the dictionary with copies of its resources.</summary>
    /// <returns>The copy.</returns>
    internal BamlLocalizationDictionary Copy()
    {
        BamlLocalizationDictionary copy = new() { _rootElementKey = _rootElementKey };
        foreach (var pair in _resources)
        {
            copy.Add(pair.Key, pair.Value is null ? null : new BamlLocalizableResource(pair.Value));
        }

        return copy;
    }

    /// <summary>Gets the resource of a key.</summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The resource.</param>
    /// <returns>Whether the dictionary contains the key.</returns>
    internal bool TryGetValue(BamlLocalizableResourceKey key, out BamlLocalizableResource value) => _resources.TryGetValue(key, out value);

    /// <summary>Sets the key of the root element.</summary>
    /// <param name="key">The key.</param>
    internal void SetRootElementKey(BamlLocalizableResourceKey key) => _rootElementKey = key;

    /// <inheritdoc/>
    void IDictionary.Add(object key, object value) => ((IDictionary)_resources).Add(key, value);

    /// <inheritdoc/>
    bool IDictionary.Contains(object key) => ((IDictionary)_resources).Contains(key);

    /// <inheritdoc/>
    void IDictionary.Remove(object key) => ((IDictionary)_resources).Remove(key);

    /// <inheritdoc/>
    IDictionaryEnumerator IDictionary.GetEnumerator() => GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => ((IDictionary)this).GetEnumerator();

    /// <inheritdoc/>
    void ICollection.CopyTo(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        if (array.Rank != 1)
        {
            throw new ArgumentException("Cannot pass multidimensional array to the CopyTo method on a collection.", nameof(array));
        }

        CopyTo(array as DictionaryEntry[], index);
    }
}

#nullable restore annotations
