// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

#nullable disable annotations
namespace System.Windows.Controls;

/// <summary>Owns the definitions for a grid's columns.</summary>
public sealed class ColumnDefinitionCollection : Collection<ColumnDefinition>, IList<ColumnDefinition>, IList
{
    /// <summary>The WPF diagnostic used as the invalid index parameter name.</summary>
    private const string InvalidIndex = "Index is out of collection's boundary.";

    /// <summary>The owning grid.</summary>
    private readonly Grid _owner;

    /// <summary>Initializes a new instance of the <see cref="ColumnDefinitionCollection"/> class.</summary>
    /// <param name="owner">The owning grid.</param>
    internal ColumnDefinitionCollection(Grid owner) => _owner = owner;

    /// <summary>Gets whether the owning grid is measuring or arranging.</summary>
    public bool IsReadOnly => _owner.DefinitionCollectionsReadOnly;

    /// <summary>Gets whether access to the collection is synchronized.</summary>
    public bool IsSynchronized => false;

    /// <summary>Gets the collection's synchronization root.</summary>
    public object SyncRoot => this;

    /// <summary>Gets or replaces the definition at an index.</summary>
    /// <param name="index">The definition index.</param>
    /// <returns>The definition at the index.</returns>
    public new ColumnDefinition this[int index]
    {
        get
        {
            ValidateExistingIndex(index);
            return base[index];
        }
        set
        {
            VerifyWriteAccess();
            ValidateForAddition(value);
            ValidateExistingIndex(index);
            base[index] = value;
        }
    }

    /// <summary>Gets whether the collection is fixed-size during layout.</summary>
    bool IList.IsFixedSize => IsReadOnly;

    /// <summary>Gets whether the collection is read-only during layout.</summary>
    bool IList.IsReadOnly => IsReadOnly;

    /// <summary>Gets whether the collection is read-only during layout.</summary>
    bool ICollection<ColumnDefinition>.IsReadOnly => IsReadOnly;

    /// <summary>Gets whether access to the collection is synchronized.</summary>
    bool ICollection.IsSynchronized => false;

    /// <summary>Gets the collection's synchronization root.</summary>
    object ICollection.SyncRoot => this;

    /// <summary>Gets or replaces a definition through the non-generic interface.</summary>
    /// <param name="index">The definition index.</param>
    /// <returns>The definition at the index.</returns>
    object IList.this[int index]
    {
        get => this[index];
        set
        {
            VerifyWriteAccess();
            var item = RequireDefinition(value);
            ValidateForAddition(item);
            ValidateExistingIndex(index);
            base[index] = item;
        }
    }

    /// <summary>Adds a definition.</summary>
    /// <param name="value">The definition to add.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1318", Justification = "WPF names this public parameter value.")]
    public new void Add(ColumnDefinition value)
    {
        VerifyWriteAccess();
        ValidateForAddition(value);
        base.Add(value);
    }

    /// <summary>Removes all definitions.</summary>
    public new void Clear()
    {
        VerifyWriteAccess();
        base.Clear();
    }

    /// <summary>Inserts a definition at an index.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="value">The definition to insert.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1318", Justification = "WPF names this public parameter value.")]
    public new void Insert(int index, ColumnDefinition value)
    {
        VerifyWriteAccess();
        if (index < 0 || index > Count)
        {
            throw new ArgumentOutOfRangeException(InvalidIndex);
        }

        ValidateForAddition(value);
        base.Insert(index, value);
    }

    /// <summary>Removes a definition when it is present.</summary>
    /// <param name="value">The definition to remove.</param>
    /// <returns>Whether the definition was removed.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1318", Justification = "WPF names this public parameter value.")]
    public new bool Remove(ColumnDefinition value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return base.Remove(value);
    }

    /// <summary>Removes the definition at an index.</summary>
    /// <param name="index">The index to remove.</param>
    public new void RemoveAt(int index)
    {
        VerifyWriteAccess();
        ValidateExistingIndex(index);
        base.RemoveAt(index);
    }

    /// <summary>Removes a range of definitions from the collection.</summary>
    /// <param name="index">The zero-based index of the first definition to remove.</param>
    /// <param name="count">The number of definitions to remove.</param>
    public void RemoveRange(int index, int count)
    {
        VerifyWriteAccess();
        if (index < 0 || index >= Count)
        {
            throw new ArgumentOutOfRangeException(InvalidIndex);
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

        OnModified();
    }

    /// <summary>Adds a definition through the non-generic interface.</summary>
    /// <param name="value">The definition to add.</param>
    /// <returns>The inserted index.</returns>
    int IList.Add(object value)
    {
        VerifyWriteAccess();
        var item = RequireDefinition(value);
        ValidateForAddition(item);
        base.Add(item);
        return Count - 1;
    }

    /// <summary>Inserts a definition through the non-generic interface.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="value">The definition to insert.</param>
    void IList.Insert(int index, object value)
    {
        VerifyWriteAccess();
        if (index < 0 || index > Count)
        {
            throw new ArgumentOutOfRangeException(InvalidIndex);
        }

        var item = RequireDefinition(value);
        ValidateForAddition(item);
        base.Insert(index, item);
    }

    /// <summary>Removes a definition through the non-generic interface.</summary>
    /// <param name="value">The definition to remove.</param>
    void IList.Remove(object value)
    {
        VerifyWriteAccess();
        _ = base.Remove(RequireDefinition(value));
    }

    /// <summary>Removes a definition by index through the non-generic interface.</summary>
    /// <param name="index">The index to remove.</param>
    void IList.RemoveAt(int index) => RemoveAt(index);

    /// <summary>Removes definitions through the non-generic interface.</summary>
    void IList.Clear() => Clear();

    /// <inheritdoc/>
    protected override void InsertItem(int index, ColumnDefinition item)
    {
        VerifyWriteAccess();
        ValidateForAddition(item);
        base.InsertItem(index, item);
        item.Attach(_owner);
        OnModified();
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, ColumnDefinition item)
    {
        VerifyWriteAccess();
        ValidateForAddition(item);
        var previous = this[index];
        base.SetItem(index, item);
        previous.Attach(null);
        item.Attach(_owner);
        OnModified();
    }

    /// <inheritdoc/>
    protected override void RemoveItem(int index)
    {
        var previous = this[index];
        base.RemoveItem(index);
        previous.Attach(null);
        OnModified();
    }

    /// <inheritdoc/>
    protected override void ClearItems()
    {
        VerifyWriteAccess();
        foreach (var item in this)
        {
            item.Attach(null);
        }

        base.ClearItems();
        OnModified();
    }

    /// <summary>Checks that a definition can be attached to this collection.</summary>
    /// <param name="value">The proposed definition.</param>
    private static void ValidateForAddition(ColumnDefinition value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Parent is null)
        {
            return;
        }

        throw new ArgumentException("'value' already belongs to another 'ColumnDefinitionCollection'.");
    }

    /// <summary>Converts a non-generic input to a column definition.</summary>
    /// <param name="value">The proposed value.</param>
    /// <returns>The column definition.</returns>
    private static ColumnDefinition RequireDefinition(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value as ColumnDefinition ?? throw new ArgumentException("'ColumnDefinitionCollection' must be type 'ColumnDefinition'.");
    }

    /// <summary>Checks an index that must identify an existing definition.</summary>
    /// <param name="index">The candidate index.</param>
    private void ValidateExistingIndex(int index)
    {
        if (index >= 0 && index < Count)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(InvalidIndex);
    }

    /// <summary>Marks the column definitions of the owning grid as changed and has the grid measure again.</summary>
    private void OnModified()
    {
        _owner.ColumnDefinitionCollectionDirty = true;
        _owner.Invalidate();
    }

    /// <summary>Rejects guarded writes during the owning grid's layout callbacks.</summary>
    private void VerifyWriteAccess()
    {
        if (!IsReadOnly)
        {
            return;
        }

        throw new InvalidOperationException("Cannot modify 'ColumnDefinitionCollection' in read-only state.");
    }
}
#nullable restore annotations
