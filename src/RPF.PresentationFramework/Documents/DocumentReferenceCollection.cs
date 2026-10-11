// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace System.Windows.Documents;

#nullable disable annotations
/// <summary>Provides an ordered collection of document references.</summary>
#pragma warning disable CS3021 // WPF requires this type's CLS metadata, but the assembly is not marked CLS-compliant.
[CLSCompliant(false)]
public sealed class DocumentReferenceCollection : IEnumerable<DocumentReference>, INotifyCollectionChanged
{
#pragma warning restore CS3021
    /// <summary>Stores the document references in insertion order.</summary>
    private List<DocumentReference> _items;

    /// <summary>Initializes a new instance of the <see cref="DocumentReferenceCollection"/> class.</summary>
    internal DocumentReferenceCollection()
    {
    }

    /// <summary>Occurs after a reference is added to the collection.</summary>
    public event NotifyCollectionChangedEventHandler CollectionChanged;

    /// <summary>Gets the number of document references.</summary>
    public int Count => Items.Count;

    /// <summary>Gets the list, creating it when first accessed.</summary>
    private List<DocumentReference> Items => _items ??= [];

    /// <summary>Gets the document reference at the specified position.</summary>
    /// <param name="index">The zero-based position.</param>
    /// <returns>The reference at the specified position.</returns>
    public DocumentReference this[int index] => Items[index];

    /// <summary>Appends a document reference and raises the collection changed event.</summary>
    /// <param name="item">The reference to append, which may be null.</param>
    public void Add(DocumentReference item)
    {
        var index = Items.Count;
        Items.Add(item);
        CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, item, index));
    }

    /// <summary>Copies the references into an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The starting index in the destination array.</param>
    public void CopyTo(DocumentReference[] array, int arrayIndex) => Items.CopyTo(array, arrayIndex);

    /// <summary>Returns an enumerator over the references in insertion order.</summary>
    /// <returns>An enumerator for the collection.</returns>
    public IEnumerator<DocumentReference> GetEnumerator() => Items.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
#nullable restore annotations
