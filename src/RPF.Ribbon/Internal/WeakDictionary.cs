// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// A dictionary that does not keep its keys alive: the entry of a key that is collected leaves the dictionary. WPF has an internal
/// dictionary for this; here the weak table of the runtime holds the entries.
/// </summary>
/// <typeparam name="TKey">The type of the keys.</typeparam>
/// <typeparam name="TValue">The type of the values.</typeparam>
internal sealed class WeakDictionary<TKey, TValue>
    where TKey : class
{
    /// <summary>The entries, with each value in a box so that values of any type can be stored.</summary>
    private readonly ConditionalWeakTable<TKey, StrongBox<TValue>> _entries = [];

    /// <summary>Gets the number of entries whose keys are still alive.</summary>
    internal int Count
    {
        get
        {
            var count = 0;
            foreach (var unused in _entries)
            {
                count++;
            }

            return count;
        }
    }

    /// <summary>Gets the keys that are still alive, as they are now.</summary>
    internal List<TKey> Keys
    {
        get
        {
            List<TKey> keys = [];
            foreach (var entry in _entries)
            {
                keys.Add(entry.Key);
            }

            return keys;
        }
    }

    /// <summary>Sets the value of a key, which is added when the dictionary does not have it.</summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The value.</param>
    internal void Set(TKey key, TValue value) => _entries.AddOrUpdate(key, new(value));

    /// <summary>Checks whether the dictionary has a key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>True when the dictionary has the key.</returns>
    internal bool ContainsKey(TKey key) => _entries.TryGetValue(key, out _);

    /// <summary>Gets the value of a key.</summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The value; the default value of its type when the dictionary does not have the key.</param>
    /// <returns>True when the dictionary has the key.</returns>
    internal bool TryGetValue(TKey key, out TValue value)
    {
        if (_entries.TryGetValue(key, out var box))
        {
            value = box.Value;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>Removes a key.</summary>
    /// <param name="key">The key.</param>
    /// <returns>True when the dictionary had the key.</returns>
    internal bool Remove(TKey key) => _entries.Remove(key);

    /// <summary>Removes every entry.</summary>
    internal void Clear() => _entries.Clear();
}
