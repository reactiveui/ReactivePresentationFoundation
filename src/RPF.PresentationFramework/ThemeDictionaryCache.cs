// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

/// <summary>
/// Keeps the theme dictionary of each theme mode, colour scheme and accent colour that the application built, so that a switch back to a state built before merges the
/// same dictionary instead of building it again. The application owns the cache and uses it on its dispatcher thread; an entry is dropped when its dictionary was
/// changed after it was built, and the cache holds at most <see cref="Capacity"/> entries.
/// </summary>
internal sealed class ThemeDictionaryCache
{
    /// <summary>The largest number of dictionaries kept: the light and dark scheme of each theme mode, with room for an accent colour change.</summary>
    internal const int Capacity = 8;

    /// <summary>The kept dictionaries by the state they were built for.</summary>
    private readonly Dictionary<FluentThemeState, Entry> _entries = [with(Capacity)];

    /// <summary>Gets the number of dictionaries that were built because the cache had none for the state.</summary>
    internal int Builds { get; private set; }

    /// <summary>Gets the dictionary kept for a state.</summary>
    /// <param name="state">The theme mode, colour scheme and accent colour.</param>
    /// <param name="dictionary">Receives the dictionary.</param>
    /// <returns>Whether a dictionary that nobody changed since it was built is kept for the state.</returns>
    internal bool TryGet(in FluentThemeState state, [NotNullWhen(true)] out ResourceDictionary? dictionary)
    {
        if (_entries.TryGetValue(state, out var entry))
        {
            if (entry.Dictionary.GetMutationStamp() == entry.Stamp)
            {
                dictionary = entry.Dictionary;
                return true;
            }

            _ = _entries.Remove(state);
        }

        dictionary = null;
        return false;
    }

    /// <summary>Keeps a dictionary that was just built for a state.</summary>
    /// <param name="state">The theme mode, colour scheme and accent colour.</param>
    /// <param name="dictionary">The dictionary.</param>
    internal void Add(FluentThemeState state, ResourceDictionary dictionary)
    {
        Builds++;
        if (_entries.Count >= Capacity && !_entries.ContainsKey(state))
        {
            _entries.Clear();
        }

        _entries[state] = new(dictionary, dictionary.GetMutationStamp());
    }

    /// <summary>A kept dictionary and the stamp it had when it was built.</summary>
    /// <param name="Dictionary">The dictionary.</param>
    /// <param name="Stamp">The mutation stamp after the build.</param>
    private readonly record struct Entry(ResourceDictionary Dictionary, long Stamp);
}
