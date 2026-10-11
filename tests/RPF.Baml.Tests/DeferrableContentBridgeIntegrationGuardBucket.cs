// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace DeferredFixture;

/// <summary>A concrete collection assignable to both the tested property and its item type.</summary>
public sealed class DeferrableContentBridgeIntegrationGuardBucket : IList<object>
{
    /// <summary>The contained items.</summary>
    private readonly List<object> _items = [];

    /// <summary>Initializes a new instance of the <see cref="DeferrableContentBridgeIntegrationGuardBucket"/> class.</summary>
    public DeferrableContentBridgeIntegrationGuardBucket() => Constructions++;

    /// <summary>Gets or sets the bucket construction count.</summary>
    public static int Constructions { get; set; }

    /// <summary>Gets or sets the label declared in the SDK fixture.</summary>
    public string? Label { get; set; }

    /// <inheritdoc/>
    public int Count => _items.Count;

    /// <inheritdoc/>
    public bool IsReadOnly => false;

    /// <inheritdoc/>
    public object this[int index]
    {
        get => _items[index];
        set => _items[index] = value;
    }

    /// <inheritdoc/>
    public void Add(object item) => _items.Add(item);

    /// <inheritdoc/>
    public void Clear() => _items.Clear();

    /// <inheritdoc/>
    public bool Contains(object item) => _items.Contains(item);

    /// <inheritdoc/>
    public void CopyTo(object[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    /// <inheritdoc/>
    public IEnumerator<object> GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc/>
    public int IndexOf(object item) => _items.IndexOf(item);

    /// <inheritdoc/>
    public void Insert(int index, object item) => _items.Insert(index, item);

    /// <inheritdoc/>
    public bool Remove(object item) => _items.Remove(item);

    /// <inheritdoc/>
    public void RemoveAt(int index) => _items.RemoveAt(index);

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
