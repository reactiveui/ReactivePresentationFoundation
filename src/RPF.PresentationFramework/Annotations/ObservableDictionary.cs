// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/ObservableDictionary.cs.
using System.Collections;
using System.ComponentModel;

namespace MS.Internal.Annotations;

/// <summary>A dictionary of strings that reports its changes.</summary>
internal sealed class ObservableDictionary : IDictionary<string, string>, INotifyPropertyChanged
{
    /// <summary>The values.</summary>
    private readonly Dictionary<string, string> _nameValues = [];

    /// <summary>Occurs when the dictionary changes.</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets the number of pairs.</summary>
    public int Count => _nameValues.Count;

    /// <summary>Gets a value indicating whether the dictionary is read-only, which it never is.</summary>
    public bool IsReadOnly => false;

    /// <summary>Gets the keys.</summary>
    public ICollection<string> Keys => _nameValues.Keys;

    /// <summary>Gets the values.</summary>
    public ICollection<string> Values => _nameValues.Values;

    /// <summary>Gets or sets the value of a key; a missing key reads as null.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The value, or null.</returns>
    public string this[string key]
    {
        get
        {
            ArgumentNullException.ThrowIfNull(key);
            return _nameValues.GetValueOrDefault(key)!;
        }

        set
        {
            ArgumentNullException.ThrowIfNull(key);
            ArgumentNullException.ThrowIfNull(value);
            if (_nameValues.TryGetValue(key, out var oldValue) && oldValue == value)
            {
                return;
            }

            _nameValues[key] = value;
            FireDictionaryChanged();
        }
    }

    /// <summary>Adds a pair.</summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The value.</param>
    public void Add(string key, string value)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(value);
        _nameValues.Add(key, value);
        FireDictionaryChanged();
    }

    /// <summary>Removes all pairs.</summary>
    public void Clear()
    {
        if (_nameValues.Count == 0)
        {
            return;
        }

        _nameValues.Clear();
        FireDictionaryChanged();
    }

    /// <summary>Determines whether the dictionary has a key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>True when the key exists.</returns>
    public bool ContainsKey(string key) => _nameValues.ContainsKey(key);

    /// <summary>Removes a key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>True when the key existed.</returns>
    public bool Remove(string key)
    {
        var exists = _nameValues.Remove(key);
        if (exists)
        {
            FireDictionaryChanged();
        }

        return exists;
    }

    /// <summary>Reads a value.</summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The value.</param>
    /// <returns>True when the key exists.</returns>
    public bool TryGetValue(string key, out string value)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _nameValues.TryGetValue(key, out value!);
    }

    /// <summary>Gets an enumerator of the pairs.</summary>
    /// <returns>The enumerator.</returns>
    public IEnumerator<KeyValuePair<string, string>> GetEnumerator() => _nameValues.GetEnumerator();

    /// <summary>Gets a non-generic enumerator of the pairs.</summary>
    /// <returns>The enumerator.</returns>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Adds a pair.</summary>
    /// <param name="item">The pair.</param>
    void ICollection<KeyValuePair<string, string>>.Add(KeyValuePair<string, string> item) => ((ICollection<KeyValuePair<string, string>>)_nameValues).Add(item);

    /// <summary>Determines whether the dictionary has a pair.</summary>
    /// <param name="item">The pair.</param>
    /// <returns>True when the pair exists.</returns>
    bool ICollection<KeyValuePair<string, string>>.Contains(KeyValuePair<string, string> item) =>
        ((ICollection<KeyValuePair<string, string>>)_nameValues).Contains(item);

    /// <summary>Removes a pair.</summary>
    /// <param name="item">The pair.</param>
    /// <returns>True when the pair existed.</returns>
    bool ICollection<KeyValuePair<string, string>>.Remove(KeyValuePair<string, string> item) =>
        ((ICollection<KeyValuePair<string, string>>)_nameValues).Remove(item);

    /// <summary>Copies the pairs to an array.</summary>
    /// <param name="array">The array.</param>
    /// <param name="arrayIndex">The index to start at.</param>
    void ICollection<KeyValuePair<string, string>>.CopyTo(KeyValuePair<string, string>[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(arrayIndex, array.Length);
        ((ICollection<KeyValuePair<string, string>>)_nameValues).CopyTo(array, arrayIndex);
    }

    /// <summary>Reports that the dictionary changed.</summary>
    private void FireDictionaryChanged() => PropertyChanged?.Invoke(this, new(null));
}
