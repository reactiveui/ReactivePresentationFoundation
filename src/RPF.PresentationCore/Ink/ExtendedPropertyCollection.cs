// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Windows.Ink.Serialization;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Holds the custom property data of an ink object, keyed by identifier and kept in the order the data was added.</summary>
internal sealed class ExtendedPropertyCollection
{
    /// <summary>The parameter name that identifies a property data identifier in exceptions.</summary>
    private const string IdParameter = "propertyDataId";

    /// <summary>Stores the identifier and value of each property data item.</summary>
    private readonly List<KeyValuePair<Guid, object>> _items = [];

    /// <summary>Gets the number of property data items.</summary>
    internal int Count => _items.Count;

    /// <summary>Gets the identifier of a property data item.</summary>
    /// <param name="index">The position of the item, in the order the items were added.</param>
    /// <returns>The identifier.</returns>
    internal Guid IdAt(int index) => _items[index].Key;

    /// <summary>Gets the value of a property data item.</summary>
    /// <param name="index">The position of the item, in the order the items were added.</param>
    /// <returns>The value.</returns>
    internal object ValueAt(int index) => _items[index].Value;

    /// <summary>Gets the identifiers of the property data items, in the order they were added.</summary>
    /// <returns>The identifiers.</returns>
    internal Guid[] Ids()
    {
        var ids = new Guid[_items.Count];
        for (var index = 0; index < ids.Length; index++)
        {
            ids[index] = _items[index].Key;
        }

        return ids;
    }

    /// <summary>Reports whether a property data item exists for an identifier.</summary>
    /// <param name="id">The identifier to find.</param>
    /// <returns>Whether the item exists.</returns>
    internal bool Contains(Guid id) => IndexOf(id) >= 0;

    /// <summary>Gets the value of a property data item.</summary>
    /// <param name="id">The identifier of the item.</param>
    /// <returns>The value.</returns>
    internal object Get(Guid id)
    {
        var index = IndexOf(id);
        if (index < 0)
        {
            throw new ArgumentException("The GUID is not part of the property data.", IdParameter);
        }

        return _items[index].Value;
    }

    /// <summary>Adds or replaces a property data item.</summary>
    /// <param name="id">The identifier of the item, which must not be empty.</param>
    /// <param name="propertyData">The value, which must not be null.</param>
    /// <returns>The value that was replaced, or null when the item is new.</returns>
    internal object Set(Guid id, object propertyData)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("GUID cannot be empty.", IdParameter);
        }

        ArgumentNullException.ThrowIfNull(propertyData, nameof(propertyData));
        ExtendedPropertySerializer.Validate(id, propertyData);
        var index = IndexOf(id);
        if (index < 0)
        {
            _items.Add(new(id, propertyData));
            return null;
        }

        var previous = _items[index].Value;
        _items[index] = new(id, propertyData);
        return previous;
    }

    /// <summary>Removes a property data item.</summary>
    /// <param name="id">The identifier of the item to remove.</param>
    /// <returns>The value that was removed.</returns>
    internal object Remove(Guid id)
    {
        var index = IndexOf(id);
        if (index < 0)
        {
            throw new ArgumentException("The GUID is not part of the property data.", IdParameter);
        }

        var previous = _items[index].Value;
        _items.RemoveAt(index);
        return previous;
    }

    /// <summary>Creates a copy that holds the same items in the same order.</summary>
    /// <returns>The copy.</returns>
    internal ExtendedPropertyCollection Clone()
    {
        var copy = new ExtendedPropertyCollection();
        foreach (var item in _items)
        {
            copy._items.Add(new(item.Key, item.Value is Array array ? array.Clone() : item.Value));
        }

        return copy;
    }

    /// <summary>Reports whether another collection holds the same identifiers with equal values, in any order.</summary>
    /// <param name="other">The collection to compare with.</param>
    /// <returns>Whether the collections hold equal items.</returns>
    internal bool ValueEquals(ExtendedPropertyCollection other)
    {
        if (_items.Count != other._items.Count)
        {
            return false;
        }

        foreach (var item in _items)
        {
            var index = other.IndexOf(item.Key);
            if (index < 0 || !ValuesEqual(other._items[index].Value, item.Value))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reports whether two property values are equal, where arrays are equal when they hold equal items.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>Whether the values are equal.</returns>
    private static bool ValuesEqual(object left, object right)
    {
        if (left is not Array leftArray || right is not Array rightArray)
        {
            return object.Equals(left, right);
        }

        if (leftArray.GetType() != rightArray.GetType() || leftArray.Length != rightArray.Length)
        {
            return false;
        }

        for (var index = 0; index < leftArray.Length; index++)
        {
            if (!object.Equals(leftArray.GetValue(index), rightArray.GetValue(index)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds the position of an item by its identifier.</summary>
    /// <param name="id">The identifier to find.</param>
    /// <returns>The position, or minus one when it is absent.</returns>
    private int IndexOf(Guid id)
    {
        for (var index = 0; index < _items.Count; index++)
        {
            if (_items[index].Key == id)
            {
                return index;
            }
        }

        return -1;
    }
}

#nullable restore annotations
