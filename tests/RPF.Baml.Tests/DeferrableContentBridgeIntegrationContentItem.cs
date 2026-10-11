// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Markup;

namespace DeferredFixture;

/// <summary>A generic collection with a distinct XAML content property.</summary>
[ContentProperty(nameof(Selected))]
[UidProperty(nameof(Uid))]
public sealed class DeferrableContentBridgeIntegrationContentItem : ICollection<DeferrableContentBridgeIntegrationPopulatedNode>
{
    /// <summary>The generic collection storage.</summary>
    private readonly List<DeferrableContentBridgeIntegrationPopulatedNode> _items = [];

    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationContentItem"/> class.</summary>
    public DeferrableContentBridgeIntegrationContentItem() => Constructions++;

    /// <summary>Gets or sets the constructor count.</summary>
    public static int Constructions { get; set; }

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

    /// <summary>Gets the number of collection Add calls.</summary>
    public int AddCalls { get; private set; }

    /// <summary>Gets the number of content setter calls.</summary>
    public int SelectedSetterCalls { get; private set; }

    /// <summary>Gets the last content value passed to the setter.</summary>
    public DeferrableContentBridgeIntegrationPopulatedNode? LastSelected { get; private set; }

    /// <summary>Gets or sets an optional content setter failure.</summary>
    public Exception? SelectedFailure { get; set; }

    /// <summary>Gets or sets the content property, distinct from Items.</summary>
    public DeferrableContentBridgeIntegrationPopulatedNode? Selected
    {
        get => field;
        set
        {
            SelectedSetterCalls++;
            LastSelected = value;
            if (SelectedFailure is not null)
            {
                throw SelectedFailure;
            }

            field = value;
        }
    }

    /// <inheritdoc/>
    public int Count => _items.Count;

    /// <inheritdoc/>
    public bool IsReadOnly => false;

    /// <inheritdoc/>
    public void Add(DeferrableContentBridgeIntegrationPopulatedNode item)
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
