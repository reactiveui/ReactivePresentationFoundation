// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Owns the definitions for a grid's columns.</summary>
public sealed class ColumnDefinitionCollection : Collection<ColumnDefinition>
{
    /// <summary>The owning grid.</summary>
    private readonly Grid _owner;

    /// <summary>Initializes a new instance of the <see cref="ColumnDefinitionCollection"/> class.</summary>
    /// <param name="owner">The owning grid.</param>
    internal ColumnDefinitionCollection(Grid owner) => _owner = owner;

    /// <summary>Removes a range of definitions from the collection.</summary>
    /// <param name="index">The zero-based index of the first definition to remove.</param>
    /// <param name="count">The number of definitions to remove.</param>
    public void RemoveRange(int index, int count)
    {
        if (index < 0 || index >= Count)
        {
            throw new ArgumentOutOfRangeException("Index is out of collection's boundary.");
        }

        if (count < 0)
        {
            throw new ArgumentOutOfRangeException("Count must be zero or positive.");
        }

        if (Count - index < count)
        {
            throw new ArgumentException("Requested range is out of collection's boundary.");
        }

        if (count == 0)
        {
            base.SetItem(index, this[index]);
        }

        for (var remaining = count; remaining > 0; remaining--)
        {
            RemoveItem(index + remaining - 1);
        }

        _owner.InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override void InsertItem(int index, ColumnDefinition item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Owner is not null)
        {
            throw new InvalidOperationException("A definition already belongs to a grid.");
        }

        base.InsertItem(index, item);
        item.Attach(_owner);
        _owner.InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, ColumnDefinition item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (ReferenceEquals(this[index], item))
        {
            return;
        }

        if (item.Owner is not null)
        {
            throw new InvalidOperationException("A definition already belongs to a grid.");
        }

        var previous = this[index];
        base.SetItem(index, item);
        previous.Attach(null);
        item.Attach(_owner);
        _owner.InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override void RemoveItem(int index)
    {
        var previous = this[index];
        base.RemoveItem(index);
        previous.Attach(null);
        _owner.InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override void ClearItems()
    {
        foreach (var item in this)
        {
            item.Attach(null);
        }

        base.ClearItems();
        _owner.InvalidateMeasure();
    }
}
