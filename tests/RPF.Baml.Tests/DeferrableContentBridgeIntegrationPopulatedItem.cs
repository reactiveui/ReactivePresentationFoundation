// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Markup;

namespace DeferredFixture;

/// <summary>A generic-only collection-valued item with explicit Add.</summary>
[UidProperty(nameof(Uid))]
public sealed class DeferrableContentBridgeIntegrationPopulatedItem : ICollection<DeferrableContentBridgeIntegrationPopulatedNode>
{
    /// <summary>The storage for nested nodes.</summary>
    private readonly List<DeferrableContentBridgeIntegrationPopulatedNode> _items = [];

    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationPopulatedItem"/> class.</summary>
    public DeferrableContentBridgeIntegrationPopulatedItem() => Constructions++;

    /// <summary>Gets or sets the constructor count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets whether the explicit Add throws.</summary>
    public static bool ThrowAdd { get; set; }

    /// <summary>Gets the UID setter call count.</summary>
    public int UidSetterCalls { get; private set; }

    /// <summary>Gets the collection count observed when the UID was assigned.</summary>
    public int CountAtUidSetter { get; private set; }

    /// <summary>Gets or sets the value of the UID directive alias.</summary>
    public string? Uid
    {
        get => field;
        set
        {
            UidSetterCalls++;
            CountAtUidSetter = _items.Count;
            field = value;
        }
    }

    /// <summary>Gets or sets the SDK item label.</summary>
    public string? Label
    {
        get => field;
        set
        {
            LabelSetterCalls++;
            CountAtLabelSetter = _items.Count;
            field = value;
        }
    }

    /// <summary>Gets the number of label setter calls.</summary>
    public int LabelSetterCalls { get; private set; }

    /// <summary>Gets the nested item count when the label was last assigned.</summary>
    public int CountAtLabelSetter { get; private set; }

    /// <summary>Gets the number of explicit Add calls.</summary>
    public int AddCalls { get; private set; }

    /// <summary>Gets the last attempted nested node.</summary>
    public DeferrableContentBridgeIntegrationPopulatedNode? LastAdded { get; private set; }

    /// <inheritdoc/>
    public int Count => _items.Count;

    /// <inheritdoc/>
    public bool IsReadOnly => false;

    /// <summary>Gets a nested node in insertion order.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The stored node.</returns>
    public DeferrableContentBridgeIntegrationPopulatedNode this[int index] => _items[index];

    /// <inheritdoc/>
    void ICollection<DeferrableContentBridgeIntegrationPopulatedNode>.Add(DeferrableContentBridgeIntegrationPopulatedNode item)
    {
        AddCalls++;
        LastAdded = item;
        if (ThrowAdd)
        {
            throw new InvalidOperationException("nested collection add failure");
        }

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
