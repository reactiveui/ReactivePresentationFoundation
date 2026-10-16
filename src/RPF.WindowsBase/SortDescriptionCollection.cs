// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;

namespace System.ComponentModel;

/// <summary>Stores sort descriptions and publishes accepted collection changes.</summary>
#nullable disable annotations
public class SortDescriptionCollection : Collection<SortDescription>, INotifyCollectionChanged
#nullable restore annotations
{
    /// <summary>An empty, nonmodifiable collection of sort descriptions.</summary>
#nullable disable annotations
    public static readonly SortDescriptionCollection Empty = new EmptyCollection();
#nullable restore annotations

    /// <summary>The subscribers shared by the protected and explicit interface events.</summary>
    private NotifyCollectionChangedEventHandler? _collectionChanged;

    /// <summary>Initializes a new instance of the <see cref="SortDescriptionCollection"/> class.</summary>
    public SortDescriptionCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SortDescriptionCollection"/> class with private storage.</summary>
    /// <param name="items">The private backing list.</param>
    private SortDescriptionCollection(IList<SortDescription> items)
        : base(items)
    {
    }

    /// <summary>Occurs after an item is added, replaced or removed, or the collection is cleared.</summary>
    [SuppressMessage("Style", "SST2304", Justification = "The canonical event uses NotifyCollectionChangedEventHandler.")]
    [SuppressMessage("Style", "RCS1159", Justification = "Preserves the canonical delegate type on the protected event.")]
#nullable disable annotations
    protected event NotifyCollectionChangedEventHandler CollectionChanged
#nullable restore annotations
    {
        add => _collectionChanged += value;
        remove => _collectionChanged -= value;
    }

#nullable disable annotations
    event NotifyCollectionChangedEventHandler INotifyCollectionChanged.CollectionChanged
#nullable restore annotations
    {
        add => CollectionChanged += value;
        remove => CollectionChanged -= value;
    }

    /// <summary>Clears the accepted collection and then publishes a reset.</summary>
    protected override void ClearItems()
    {
        base.ClearItems();
        var handler = _collectionChanged;
        handler?.Invoke(this, new(NotifyCollectionChangedAction.Reset));
    }

    /// <summary>Stores a sealed descriptor copy before publishing its insertion.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="item">The descriptor to copy into the collection.</param>
    protected override void InsertItem(int index, SortDescription item)
    {
        item.Seal();
        base.InsertItem(index, item);
        var handler = _collectionChanged;
        handler?.Invoke(this, new(NotifyCollectionChangedAction.Add, item, index));
    }

    /// <summary>Removes a stored copy before publishing its removal.</summary>
    /// <param name="index">The index to remove.</param>
    protected override void RemoveItem(int index)
    {
        var item = this[index];
        base.RemoveItem(index);
        var handler = _collectionChanged;
        handler?.Invoke(this, new(NotifyCollectionChangedAction.Remove, item, index));
    }

    /// <summary>Stores a sealed replacement before publishing both captured copies.</summary>
    /// <param name="index">The replacement index.</param>
    /// <param name="item">The replacement descriptor.</param>
    protected override void SetItem(int index, SortDescription item)
    {
        var previous = this[index];
        item.Seal();
        base.SetItem(index, item);
        var handler = _collectionChanged;
        handler?.Invoke(this, new(NotifyCollectionChangedAction.Remove, previous, index));
        handler = _collectionChanged;
        handler?.Invoke(this, new(NotifyCollectionChangedAction.Add, item, index));
    }

    /// <summary>Blocks mutation while retaining the inherited generic client capabilities and validation order.</summary>
    private sealed class EmptyCollection : SortDescriptionCollection, IList
    {
        /// <summary>Initializes a new instance of the <see cref="EmptyCollection"/> class.</summary>
        public EmptyCollection()
            : base([])
        {
        }

        /// <inheritdoc/>
        bool IList.IsReadOnly => true;

        /// <inheritdoc/>
        bool IList.IsFixedSize => true;

        /// <inheritdoc/>
        protected override void InsertItem(int index, SortDescription item) => throw new NotSupportedException();

        /// <inheritdoc/>
        protected override void ClearItems() => throw new NotSupportedException();
    }
}
