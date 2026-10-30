// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Provides equal but distinct collections with separately observable storage.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>Owns two retrieved collections that share value equality.</summary>
    public sealed class EqualCollectionsRoot
    {
        /// <summary>Gets the original dependency target.</summary>
        public EqualItems First { get; } = new();

        /// <summary>Gets the equal collection that flushes the shared pending queue.</summary>
        public EqualItems Second { get; } = new();
    }

    /// <summary>Composes independent storage with deliberate equality across all instances.</summary>
    public sealed class EqualItems : ICollection<object>
    {
        /// <summary>The items actually added to this instance.</summary>
        private readonly List<object> _items = [];

        /// <inheritdoc/>
        public int Count => _items.Count;

        /// <inheritdoc/>
        public bool IsReadOnly => false;

        /// <summary>Gets an item by its observed addition order.</summary>
        /// <param name="index">The item index.</param>
        /// <returns>The item added at that position.</returns>
        public object this[int index] => _items[index];

        /// <inheritdoc/>
        public void Add(object item) => _items.Add(item);

        /// <inheritdoc/>
        public void Clear() => _items.Clear();

        /// <inheritdoc/>
        public bool Contains(object item) => _items.Contains(item);

        /// <inheritdoc/>
        public void CopyTo(object[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

        /// <inheritdoc/>
        public bool Remove(object item) => _items.Remove(item);

        /// <inheritdoc/>
        public IEnumerator<object> GetEnumerator() => _items.GetEnumerator();

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is EqualItems;

        /// <inheritdoc/>
        public override int GetHashCode() => 0;

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
