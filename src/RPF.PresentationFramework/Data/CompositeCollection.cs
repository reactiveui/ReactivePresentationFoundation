// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Data;

/// <summary>Combines individual items and contained collections into one list.</summary>
public class CompositeCollection : IList, INotifyCollectionChanged, ICollectionViewFactory, IWeakEventListener, IAddChild
{
    /// <summary>Stores the top-level collection entries.</summary>
    private readonly List<object?> _items;

    /// <summary>Initializes a new instance of the <see cref="CompositeCollection"/> class.</summary>
    public CompositeCollection()
        : this(0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CompositeCollection"/> class with the specified capacity.</summary>
    /// <param name="capacity">The initial number of entries the collection can store.</param>
    public CompositeCollection(int capacity)
    {
        _items = new() { Capacity = capacity };
    }

    /// <summary>Occurs when the collection changes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1159", Justification = "The canonical WPF contract requires NotifyCollectionChangedEventHandler.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2304", Justification = "The canonical WPF contract requires NotifyCollectionChangedEventHandler.")]
    protected event NotifyCollectionChangedEventHandler? CollectionChanged;

    event NotifyCollectionChangedEventHandler? INotifyCollectionChanged.CollectionChanged
    {
        add => CollectionChanged += value;
        remove => CollectionChanged -= value;
    }

    /// <summary>Gets the number of top-level entries.</summary>
    public int Count => _items.Count;

    /// <summary>Gets or replaces a top-level entry.</summary>
    /// <param name="index">The zero-based entry index.</param>
    /// <returns>The entry at the specified index.</returns>
    public object? this[int index]
    {
        get => _items[index];
        set => Replace(index, value);
    }

    bool IList.IsReadOnly => false;

    bool IList.IsFixedSize => false;

    bool ICollection.IsSynchronized => false;

    object ICollection.SyncRoot => this;

    /// <summary>Adds an item and returns its top-level index.</summary>
    /// <param name="value">The item to add.</param>
    /// <returns>The zero-based index where the item was added.</returns>
    public int Add(object? value)
    {
        var index = Count;
        Insert(index, value);
        return index;
    }

    /// <summary>Removes all entries.</summary>
    public void Clear()
    {
        if (_items.Count == 0)
        {
            return;
        }

        DetachAll();
        _items.Clear();
        Changed(new(NotifyCollectionChangedAction.Reset));
    }

    /// <summary>Checks whether a top-level entry is present.</summary>
    /// <param name="value">The entry to find.</param>
    /// <returns><see langword="true"/> if the entry is present.</returns>
    public bool Contains(object? value) => _items.Contains(value);

    /// <summary>Copies top-level entries into an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The destination starting index.</param>
    public void CopyTo(Array array, int index)
    {
        ArgumentNullException.ThrowIfNull(array);
        foreach (var item in _items)
        {
            array.SetValue(item, index);
            index++;
        }
    }

    /// <summary>Finds the first top-level index of an entry.</summary>
    /// <param name="value">The entry to find.</param>
    /// <returns>The entry index, or -1 if no matching entry exists.</returns>
    public int IndexOf(object? value) => _items.IndexOf(value);

    /// <summary>Inserts an entry at a top-level index.</summary>
    /// <param name="index">The zero-based insertion index.</param>
    /// <param name="value">The entry to insert.</param>
    public void Insert(int index, object? value)
    {
        if (index < 0 || index > Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        _items.Insert(index, value);
        Attach(value);
        Changed(new(NotifyCollectionChangedAction.Add, value, index));
    }

    /// <summary>Removes the first matching top-level entry.</summary>
    /// <param name="value">The entry to remove.</param>
    public void Remove(object? value)
    {
        var index = IndexOf(value);
        if (index < 0)
        {
            return;
        }

        RemoveAt(index);
    }

    /// <summary>Removes the entry at a top-level index.</summary>
    /// <param name="index">The zero-based entry index.</param>
    public void RemoveAt(int index)
    {
        var item = _items[index];
        Detach(item);
        _items.RemoveAt(index);
        Changed(new(NotifyCollectionChangedAction.Remove, item, index));
    }

    IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();

    bool IWeakEventListener.ReceiveWeakEvent(Type managerType, object sender, EventArgs e) => ReceiveWeakEvent(managerType, sender, e);

    /// <summary>Handles a change notification from a contained collection container.</summary>
    /// <param name="managerType">The event manager type.</param>
    /// <param name="sender">The notifying container.</param>
    /// <param name="e">The event data.</param>
    /// <returns>Whether the event was handled.</returns>
    protected virtual bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
    {
        if (e is not NotifyCollectionChangedEventArgs args)
        {
            return false;
        }

        var index = _items.FindIndex(item => ReferenceEquals(item, sender));
        if (index < 0)
        {
            return false;
        }

        var offset = 0;
        for (var i = 0; i < index; i++)
        {
            offset += Size(_items[i]);
        }

        Changed(Translate(args, offset));
        return true;
    }

    ICollectionView ICollectionViewFactory.CreateView() => new ListCollectionView(new FlattenedCollection(this));

    void IAddChild.AddChild(object value) => Add(value);

    void IAddChild.AddText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        throw new ArgumentException("Text is not valid in a CompositeCollection.", nameof(text));
    }

    /// <summary>Translates contained collection indices into flattened view indices.</summary>
    /// <param name="e">The contained collection change.</param>
    /// <param name="offset">The number of items preceding the container.</param>
    /// <returns>A change event with flattened indices.</returns>
    private static NotifyCollectionChangedEventArgs Translate(NotifyCollectionChangedEventArgs e, int offset)
    {
        return e.Action switch
        {
            NotifyCollectionChangedAction.Add => new(e.Action, e.NewItems!, offset + e.NewStartingIndex),
            NotifyCollectionChangedAction.Remove => new(e.Action, e.OldItems!, offset + e.OldStartingIndex),
            NotifyCollectionChangedAction.Replace => new(e.Action, e.NewItems!, e.OldItems!, offset + e.NewStartingIndex),
            NotifyCollectionChangedAction.Move => new(e.Action, e.NewItems!, offset + e.NewStartingIndex, offset + e.OldStartingIndex),
            _ => new(NotifyCollectionChangedAction.Reset),
        };
    }

    /// <summary>Gets the flattened size of one top-level entry.</summary>
    /// <param name="item">The top-level entry.</param>
    /// <returns>The number of flattened items in the entry.</returns>
    private static int Size(object? item)
    {
        if (item is not CollectionContainer container || container.Collection is not IEnumerable enumerable)
        {
            return 1;
        }

        var count = 0;
        foreach (var unused in enumerable)
        {
            _ = unused;
            count++;
        }

        return count;
    }

    /// <summary>Flattens contained collections for a collection view.</summary>
    /// <returns>The flattened sequence of items.</returns>
    private IEnumerable<object?> Flatten()
    {
        foreach (var item in _items)
        {
            if (item is not CollectionContainer container)
            {
                yield return item;
                continue;
            }

            if (container.Collection is IEnumerable enumerable)
            {
                foreach (var child in enumerable)
                {
                    yield return child;
                }
            }
        }
    }

    /// <summary>Replaces a top-level entry.</summary>
    /// <param name="index">The zero-based top-level index.</param>
    /// <param name="value">The replacement entry.</param>
    private void Replace(int index, object? value)
    {
        var old = _items[index];
        Detach(old);
        _items[index] = value;
        Attach(value);
        Changed(new(NotifyCollectionChangedAction.Reset));
    }

    /// <summary>Subscribes to changes from a contained collection.</summary>
    /// <param name="item">The entry to subscribe to.</param>
    private void Attach(object? item)
    {
        if (item is not CollectionContainer container)
        {
            return;
        }

        ((INotifyCollectionChanged)container).CollectionChanged += OnNestedChanged;
    }

    /// <summary>Unsubscribes from changes from a contained collection.</summary>
    /// <param name="item">The entry to unsubscribe from.</param>
    private void Detach(object? item)
    {
        if (item is not CollectionContainer container)
        {
            return;
        }

        ((INotifyCollectionChanged)container).CollectionChanged -= OnNestedChanged;
    }

    /// <summary>Removes all contained collection subscriptions.</summary>
    private void DetachAll()
    {
        foreach (var item in _items)
        {
            Detach(item);
        }
    }

    /// <summary>Handles changes from a contained collection.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The collection change data.</param>
    private void OnNestedChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        _ = ((IWeakEventListener)this).ReceiveWeakEvent(typeof(CollectionContainer), sender!, e);
    }

    /// <summary>Publishes a collection change notification.</summary>
    /// <param name="e">The change notification to publish.</param>
    private void Changed(NotifyCollectionChangedEventArgs e) => CollectionChanged?.Invoke(this, e);

    /// <summary>Provides the flattened collection view source.</summary>
    private sealed class FlattenedCollection : IList, INotifyCollectionChanged
    {
        /// <summary>Stores the source composite collection.</summary>
        private readonly CompositeCollection _owner;

        /// <summary>Initializes a new instance of the <see cref="FlattenedCollection"/> class.</summary>
        /// <param name="owner">The source composite collection.</param>
        internal FlattenedCollection(CompositeCollection owner)
        {
            _owner = owner;
        }

        public event NotifyCollectionChangedEventHandler? CollectionChanged
        {
            add => _owner.CollectionChanged += value;
            remove => _owner.CollectionChanged -= value;
        }

        /// <summary>Gets whether the collection is read-only.</summary>
        public bool IsReadOnly => true;

        /// <summary>Gets whether the collection has a fixed size.</summary>
        public bool IsFixedSize => true;

        /// <summary>Gets whether access is synchronized.</summary>
        public bool IsSynchronized => false;

        /// <summary>Gets the synchronization root.</summary>
        public object SyncRoot => _owner;

        /// <summary>Gets the flattened item count.</summary>
        public int Count
        {
            get
            {
                var count = 0;
                foreach (var unused in _owner.Flatten())
                {
                    _ = unused;
                    count++;
                }

                return count;
            }
        }

        public object? this[int index]
        {
            get
            {
                var current = 0;
                foreach (var item in _owner.Flatten())
                {
                    if (current == index)
                    {
                        return item;
                    }

                    current++;
                }

                throw new ArgumentOutOfRangeException(nameof(index));
            }
            set => throw new NotSupportedException();
        }

        /// <summary>Not supported for the flattened read-only view source.</summary>
        /// <param name="value">The item to add.</param>
        /// <returns>This method does not return.</returns>
        public int Add(object? value) => throw new NotSupportedException();

        /// <summary>Not supported for the flattened read-only view source.</summary>
        public void Clear() => throw new NotSupportedException();

        /// <summary>Checks whether an item is present.</summary>
        /// <param name="value">The item to find.</param>
        /// <returns>Whether the item is present.</returns>
        public bool Contains(object? value) => IndexOf(value) >= 0;

        /// <summary>Copies the flattened items to an array.</summary>
        /// <param name="array">The destination array.</param>
        /// <param name="index">The starting index in the destination.</param>
        public void CopyTo(Array array, int index)
        {
            ArgumentNullException.ThrowIfNull(array);
            foreach (var item in _owner.Flatten())
            {
                array.SetValue(item, index);
                index++;
            }
        }

        /// <summary>Finds an item in the flattened collection.</summary>
        /// <param name="value">The item to find.</param>
        /// <returns>The item index, or -1 if it is not present.</returns>
        public int IndexOf(object? value)
        {
            var index = 0;
            foreach (var item in _owner.Flatten())
            {
                if (Equals(item, value))
                {
                    return index;
                }

                index++;
            }

            return -1;
        }

        /// <summary>Not supported for the flattened read-only view source.</summary>
        /// <param name="index">The insertion index.</param>
        /// <param name="value">The item to insert.</param>
        public void Insert(int index, object? value) => throw new NotSupportedException();

        /// <summary>Not supported for the flattened read-only view source.</summary>
        /// <param name="value">The item to remove.</param>
        public void Remove(object? value) => throw new NotSupportedException();

        /// <summary>Not supported for the flattened read-only view source.</summary>
        /// <param name="index">The item index.</param>
        public void RemoveAt(int index) => throw new NotSupportedException();

        /// <summary>Gets an enumerator over the flattened items.</summary>
        /// <returns>An enumerator over the flattened items.</returns>
        public IEnumerator GetEnumerator() => _owner.Flatten().GetEnumerator();
    }
}
