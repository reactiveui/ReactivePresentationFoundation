// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace DeferredFixture;

/// <summary>A concrete generic collection that can itself be an outer list item.</summary>
public sealed class DeferrableContentBridgeIntegrationNestedItem : ICollection<DeferrableContentBridgeIntegrationNestedNode>
{
    /// <summary>The contained nodes.</summary>
    private readonly List<DeferrableContentBridgeIntegrationNestedNode> _items = [];

    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationNestedItem"/> class.</summary>
    public DeferrableContentBridgeIntegrationNestedItem() => Constructions++;

    /// <summary>Gets or sets the number of item constructions.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the item label.</summary>
    public string? Label { get; set; }

    /// <inheritdoc/>
    public int Count => _items.Count;

    /// <inheritdoc/>
    public bool IsReadOnly => false;

    /// <inheritdoc/>
    public void Add(DeferrableContentBridgeIntegrationNestedNode item) => _items.Add(item);

    /// <inheritdoc/>
    public void Clear() => _items.Clear();

    /// <inheritdoc/>
    public bool Contains(DeferrableContentBridgeIntegrationNestedNode item) => _items.Contains(item);

    /// <inheritdoc/>
    public void CopyTo(DeferrableContentBridgeIntegrationNestedNode[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    /// <inheritdoc/>
    public IEnumerator<DeferrableContentBridgeIntegrationNestedNode> GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc/>
    public bool Remove(DeferrableContentBridgeIntegrationNestedNode item) => _items.Remove(item);

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
