// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace DeferredFixture;

/// <summary>A generic-only nested item with complex properties after its implicit Items.</summary>
public sealed class DeferrableContentBridgeIntegrationComplexAfterItem : ICollection<DeferrableContentBridgeIntegrationPopulatedNode>
{
    /// <summary>The nested node storage.</summary>
    private readonly List<DeferrableContentBridgeIntegrationPopulatedNode> _items = [];

    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationComplexAfterItem"/> class.</summary>
    public DeferrableContentBridgeIntegrationComplexAfterItem() => Constructions++;

    /// <summary>Gets or sets the item constructor count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets the number of explicit generic Add calls.</summary>
    public int AddCalls { get; private set; }

    /// <summary>Gets the count when the Detail setter ran.</summary>
    public int CountAtDetailSetter { get; private set; }

    /// <summary>Gets the count when the Extras getter ran.</summary>
    public int CountAtExtrasGetter { get; private set; }

    /// <summary>Gets a value indicating whether Detail was set before the Extras getter.</summary>
    public bool HadDetailAtExtrasGetter { get; private set; }

    /// <summary>Gets the number of Extras getter calls.</summary>
    public int ExtrasGetterCalls { get; private set; }

    /// <summary>Gets the number of Detail setter calls.</summary>
    public int DetailSetterCalls { get; private set; }

    /// <summary>Gets or sets the explicit object property.</summary>
    public DeferrableContentBridgeIntegrationPopulatedNode? Detail
    {
        get => field;
        set
        {
            DetailSetterCalls++;
            CountAtDetailSetter = _items.Count;
            field = value;
        }
    }

    /// <summary>Gets the original extra collection.</summary>
    public List<DeferrableContentBridgeIntegrationPopulatedNode> OriginalExtras { get; } = [];

    /// <summary>Gets the explicit readable list property.</summary>
    public List<DeferrableContentBridgeIntegrationPopulatedNode> Extras
    {
        get
        {
            ExtrasGetterCalls++;
            CountAtExtrasGetter = _items.Count;
            HadDetailAtExtrasGetter = Detail is not null;
            return OriginalExtras;
        }
    }

    /// <summary>Gets the unsupported dictionary property.</summary>
    public Dictionary<string, DeferrableContentBridgeIntegrationPopulatedNode> Map { get; } = [];

    /// <inheritdoc/>
    public int Count => _items.Count;

    /// <inheritdoc/>
    public bool IsReadOnly => false;

    /// <summary>Gets a nested node by insertion order.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The nested node.</returns>
    public DeferrableContentBridgeIntegrationPopulatedNode this[int index] => _items[index];

    /// <inheritdoc/>
    void ICollection<DeferrableContentBridgeIntegrationPopulatedNode>.Add(DeferrableContentBridgeIntegrationPopulatedNode item)
    {
        AddCalls++;
        _items.Add(item);
    }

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
