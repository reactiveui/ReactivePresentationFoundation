// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Markup;

namespace DeferredFixture;

/// <summary>A generic collection with a distinct XAML content property.</summary>
[ContentProperty(nameof(Selected))]
public sealed class DeferrableContentBridgeIntegrationContentItem : ICollection<DeferrableContentBridgeIntegrationPopulatedNode>
{
    /// <summary>The generic collection storage.</summary>
    private readonly List<DeferrableContentBridgeIntegrationPopulatedNode> _items = [];

    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationContentItem"/> class.</summary>
    public DeferrableContentBridgeIntegrationContentItem() => Constructions++;

    /// <summary>Gets or sets the constructor count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the content property, distinct from Items.</summary>
    public DeferrableContentBridgeIntegrationPopulatedNode? Selected { get; set; }

    /// <inheritdoc/>
    public int Count => _items.Count;

    /// <inheritdoc/>
    public bool IsReadOnly => false;

    /// <inheritdoc/>
    public void Add(DeferrableContentBridgeIntegrationPopulatedNode item) => _items.Add(item);

    /// <inheritdoc/>
    public void Clear() => _items.Clear();

    /// <inheritdoc/>
    public bool Contains(DeferrableContentBridgeIntegrationPopulatedNode item) => _items.Contains(item);

    /// <inheritdoc/>
    public void CopyTo(DeferrableContentBridgeIntegrationPopulatedNode[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    /// <inheritdoc/>
    public IEnumerator<DeferrableContentBridgeIntegrationPopulatedNode> GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc/>
    public bool Remove(DeferrableContentBridgeIntegrationPopulatedNode item) => _items.Remove(item);

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
