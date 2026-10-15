// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Tracks one lookup's active ancestors on the stack, with a private overflow set for deep paths.</summary>
internal ref struct ResourceDictionaryLookupPath
{
    /// <summary>The number of active dictionaries retained without heap allocation.</summary>
    private const int InlineCapacity = 8;

    /// <summary>Reserves another inline path's worth of growth after the first overflow admission.</summary>
    private const int OverflowCapacity = (InlineCapacity * 2) + 1;

    /// <summary>Stores the active shallow path.</summary>
    private InlinePath _entries;

    /// <summary>Counts active dictionaries before the overflow set is created.</summary>
    private int _count;

    /// <summary>Tracks a deep path without sharing mutable state with another lookup.</summary>
    private HashSet<ResourceDictionary>? _overflow;

    /// <summary>Enters a dictionary unless it is already an active ancestor.</summary>
    /// <param name="dictionary">The dictionary being traversed.</param>
    /// <returns>Whether the dictionary was admitted.</returns>
    internal bool TryEnter(ResourceDictionary dictionary)
    {
        if (_overflow is not null)
        {
            return _overflow.Add(dictionary);
        }

        if (_count == 0)
        {
            _entries.First = dictionary;
            _count = 1;
            return true;
        }

        if (ReferenceEquals(_entries.First, dictionary))
        {
            return false;
        }

        for (var index = 1; index < _count; index++)
        {
            if (ReferenceEquals(_entries[index], dictionary))
            {
                return false;
            }
        }

        if (_count < InlineCapacity)
        {
            _entries[_count] = dictionary;
            _count++;
            return true;
        }

        _overflow = [with(capacity: OverflowCapacity, comparer: ReferenceEqualityComparer.Instance)];
        for (var index = 0; index < _count; index++)
        {
            _ = _overflow.Add(_entries[index]!);
            _entries[index] = null;
        }

        return _overflow.Add(dictionary);
    }

    /// <summary>Releases a completed miss so sibling branches may revisit it; success or exception discards the whole lookup-local path.</summary>
    /// <param name="dictionary">The dictionary leaving traversal.</param>
    internal void Exit(ResourceDictionary dictionary)
    {
        if (_overflow is not null)
        {
            _ = _overflow.Remove(dictionary);
            return;
        }

        _count--;
        _entries[_count] = null;
    }

    /// <summary>Provides GC-tracked inline reference slots without a per-lookup array.</summary>
    [System.Runtime.CompilerServices.InlineArray(InlineCapacity)]
    private struct InlinePath
    {
        /// <summary>Gets or sets the first slot, supplying the runtime inline array's sole backing field.</summary>
        internal ResourceDictionary? First { readonly get; set; }
    }
}
