// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ColumnDefinition.cs.
using System.Collections;

#nullable disable annotations
namespace System.Windows.Controls;

/// <summary>An ordered, strongly typed, non-sparse collection of the column definitions of a grid.</summary>
/// <remarks>Replacing a definition through the indexer also lays the grid out again, which WPF omits.</remarks>
public sealed class ColumnDefinitionCollection : IList<ColumnDefinition>, IList
{
    /// <summary>The definitions.</summary>
    private readonly GridDefinitionStore<ColumnDefinition> _store;

    /// <summary>Initializes a new instance of the <see cref="ColumnDefinitionCollection"/> class.</summary>
    /// <param name="owner">The owning grid.</param>
    internal ColumnDefinitionCollection(Grid owner) =>
        _store = new(owner, columns: true, nameof(ColumnDefinitionCollection), nameof(ColumnDefinition));

    /// <summary>Gets the number of definitions.</summary>
    public int Count => _store.Count;

    /// <summary>Gets whether the owning grid is measuring or arranging, during which the collection cannot change.</summary>
    public bool IsReadOnly => _store.IsReadOnly;

    /// <summary>Gets whether access to the collection is synchronized.</summary>
    public bool IsSynchronized => false;

    /// <summary>Gets the collection's synchronization root.</summary>
    public object SyncRoot => this;

    /// <summary>Gets whether the collection is fixed-size during layout.</summary>
    bool IList.IsFixedSize => _store.IsReadOnly;

    /// <summary>Gets the storage array, of which the first <see cref="Count"/> entries are in use.</summary>
    internal ColumnDefinition[] InternalItems => _store.Items;

    /// <summary>Gets or sets the owning grid; null while the collection belongs to no grid.</summary>
    internal Grid Owner { get => _store.Owner; set => _store.Owner = value; }

    /// <summary>Gets the store that holds the definitions.</summary>
    internal GridDefinitionStore<ColumnDefinition> Store => _store;

    /// <summary>Gets or replaces the definition at an index.</summary>
    /// <param name="index">The definition index.</param>
    /// <returns>The definition at the index.</returns>
    public ColumnDefinition this[int index]
    {
        get => _store.Get(index);
        set => _store.Set(index, value);
    }

    /// <summary>Gets or replaces a definition through the non-generic interface.</summary>
    /// <param name="index">The definition index.</param>
    /// <returns>The definition at the index.</returns>
    object IList.this[int index]
    {
        get => _store.Get(index);
        set => _store.Set(index, value);
    }

    /// <summary>Adds a definition.</summary>
    /// <param name="value">The definition to add.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1318", Justification = "Preserves the WPF 11 parameter name 'value' for callers that use named arguments.")]
    public void Add(ColumnDefinition value) => _store.Add(value);

    /// <summary>Removes all definitions.</summary>
    public void Clear() => _store.Clear();

    /// <summary>Gets whether a definition belongs to this collection.</summary>
    /// <param name="value">The definition.</param>
    /// <returns>Whether the definition is in this collection.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1318", Justification = "Preserves the WPF 11 parameter name 'value' for callers that use named arguments.")]
    public bool Contains(ColumnDefinition value) => _store.Contains(value);

    /// <summary>Copies the definitions to an array.</summary>
    /// <param name="array">The destination.</param>
    /// <param name="index">The first destination index.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1318", Justification = "Preserves the WPF 11 parameter name 'index' for callers that use named arguments.")]
    public void CopyTo(ColumnDefinition[] array, int index) => _store.CopyTo(array, index);

    /// <summary>Gets the index of a definition.</summary>
    /// <param name="value">The definition.</param>
    /// <returns>The index, or -1 when the definition is not in this collection.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1318", Justification = "Preserves the WPF 11 parameter name 'value' for callers that use named arguments.")]
    public int IndexOf(ColumnDefinition value) => _store.IndexOf(value);

    /// <summary>Inserts a definition at an index.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="value">The definition to insert.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1318", Justification = "Preserves the WPF 11 parameter name 'value' for callers that use named arguments.")]
    public void Insert(int index, ColumnDefinition value) => _store.Insert(index, value);

    /// <summary>Removes a definition when it is present, which WPF also allows while the grid lays out.</summary>
    /// <param name="value">The definition to remove.</param>
    /// <returns>Whether the definition was removed.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1318", Justification = "Preserves the WPF 11 parameter name 'value' for callers that use named arguments.")]
    public bool Remove(ColumnDefinition value) => _store.Remove(value);

    /// <summary>Removes the definition at an index.</summary>
    /// <param name="index">The index to remove.</param>
    public void RemoveAt(int index) => _store.RemoveAt(index);

    /// <summary>Removes a range of definitions from the collection.</summary>
    /// <param name="index">The zero-based index of the first definition to remove.</param>
    /// <param name="count">The number of definitions to remove.</param>
    public void RemoveRange(int index, int count) => _store.RemoveRange(index, count);

    /// <summary>Returns an enumerator that fails once the collection changes.</summary>
    /// <returns>The enumerator.</returns>
    IEnumerator<ColumnDefinition> IEnumerable<ColumnDefinition>.GetEnumerator() => _store.GetEnumerator();

    /// <summary>Returns an enumerator that fails once the collection changes.</summary>
    /// <returns>The enumerator.</returns>
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<ColumnDefinition>)this).GetEnumerator();

    /// <summary>Copies the definitions to an array of any element type.</summary>
    /// <param name="array">The destination.</param>
    /// <param name="index">The first destination index.</param>
    void ICollection.CopyTo(Array array, int index) => _store.CopyTo(array, index);

    /// <summary>Adds a definition through the non-generic interface.</summary>
    /// <param name="value">The definition to add.</param>
    /// <returns>The inserted index.</returns>
    int IList.Add(object value)
    {
        _store.Add(value);
        return _store.Count - 1;
    }

    /// <summary>Gets whether a value is a definition of this collection.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether the value is in this collection.</returns>
    bool IList.Contains(object value) => _store.Contains(value);

    /// <summary>Gets the index of a value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The index, or -1 when the value is not in this collection.</returns>
    int IList.IndexOf(object value) => _store.IndexOf(value);

    /// <summary>Inserts a definition through the non-generic interface.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="value">The definition to insert.</param>
    void IList.Insert(int index, object value) => _store.Insert(index, value);

    /// <summary>Removes a definition through the non-generic interface, which is rejected while the grid lays out.</summary>
    /// <param name="value">The definition to remove.</param>
    void IList.Remove(object value) => _store.RemoveGuarded(value);
}
#nullable restore annotations
