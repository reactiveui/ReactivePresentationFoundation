// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace DeferredFixture;

/// <summary>A generic-only collection whose explicit Add records its item and fails.</summary>
public sealed class DeferrableContentBridgeIntegrationGenericCollectionFailure : ICollection<GenericOnlyNode>
{
    /// <summary>The storage behind non-Add operations.</summary>
    private readonly List<GenericOnlyNode> _items = [];

    /// <summary>Gets the number of explicit Add calls.</summary>
    public int AddCalls { get; private set; }

    /// <summary>Gets the item passed to the failing Add.</summary>
    public GenericOnlyNode? LastItem { get; private set; }

    /// <inheritdoc/>
    public int Count => _items.Count;

    /// <inheritdoc/>
    public bool IsReadOnly => false;

    /// <inheritdoc/>
    void ICollection<GenericOnlyNode>.Add(GenericOnlyNode item)
    {
        AddCalls++;
        LastItem = item;
        throw new InvalidOperationException("generic collection add failure");
    }

    /// <inheritdoc/>
    public void Clear() => _items.Clear();

    /// <inheritdoc/>
    public bool Contains(GenericOnlyNode item) => _items.Contains(item);

    /// <inheritdoc/>
    public void CopyTo(GenericOnlyNode[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    /// <inheritdoc/>
    public IEnumerator<GenericOnlyNode> GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc/>
    public bool Remove(GenericOnlyNode item) => _items.Remove(item);

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
