// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Runtime.CompilerServices;

namespace System.Windows;

/// <summary>Traverses a captured set of local dependency-property assignments.</summary>
public struct LocalValueEnumerator : IEnumerator, IEquatable<LocalValueEnumerator>
{
    /// <summary>Stores the privately owned assignment snapshot.</summary>
    private readonly LocalValueEntry[]? _entries;

    /// <summary>Stores the current traversal position.</summary>
    private int _index;

    /// <summary>Initializes a new instance of the <see cref="LocalValueEnumerator"/> struct.</summary>
    /// <param name="entries">An exclusively owned assignment snapshot.</param>
    internal LocalValueEnumerator(LocalValueEntry[] entries)
    {
        _entries = entries;
        _index = -1;
    }

    /// <summary>Gets the number of captured local assignments.</summary>
    public readonly int Count => _entries?.Length ?? 0;

    /// <summary>Gets the assignment at the current position.</summary>
    /// <exception cref="InvalidOperationException">Traversal has not started or has passed its final entry.</exception>
    public readonly LocalValueEntry Current => _index >= 0 && _index < Count
        ? _entries![_index]
        : throw new InvalidOperationException("The enumerator is not positioned on a local value.");

    /// <inheritdoc/>
    readonly object IEnumerator.Current => Current;

    /// <summary>Compares snapshot identity and traversal position.</summary>
    /// <param name="obj1">The first enumerator.</param>
    /// <param name="obj2">The second enumerator.</param>
    /// <returns>Whether both enumerate the same snapshot at the same position.</returns>
    public static bool operator ==(LocalValueEnumerator obj1, LocalValueEnumerator obj2) =>
        ReferenceEquals(obj1._entries, obj2._entries) && obj1._index == obj2._index;

    /// <summary>Compares snapshots and traversal positions for inequality.</summary>
    /// <param name="obj1">The first enumerator.</param>
    /// <param name="obj2">The second enumerator.</param>
    /// <returns>Whether snapshot identity or traversal position differs.</returns>
    public static bool operator !=(LocalValueEnumerator obj1, LocalValueEnumerator obj2) =>
        !ReferenceEquals(obj1._entries, obj2._entries) || obj1._index != obj2._index;

    /// <inheritdoc/>
    public override readonly bool Equals(object? obj) => obj is LocalValueEnumerator enumerator && this == enumerator;

    /// <inheritdoc/>
    public override readonly int GetHashCode() => _entries is null ? 0 : RuntimeHelpers.GetHashCode(_entries);

    /// <inheritdoc/>
    readonly bool IEquatable<LocalValueEnumerator>.Equals(LocalValueEnumerator other) => this == other;

    /// <summary>Advances to the next captured assignment.</summary>
    /// <returns>Whether traversal is positioned on a captured assignment.</returns>
    public bool MoveNext()
    {
        if (_index < Count)
        {
            _index++;
        }

        return _index < Count;
    }

    /// <summary>Returns traversal to the position before the first captured assignment.</summary>
    public void Reset() => _index = -1;
}
