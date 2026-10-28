// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Documents;

/// <summary>Provides a sibling view that follows its anchor through reparenting.</summary>
public partial class InlineCollection
{
    /// <summary>The anchor for a sibling view, or null for an owning collection.</summary>
    private readonly Inline? _siblingAnchor;

    /// <summary>Initializes a new instance of the <see cref="InlineCollection"/> class as a live sibling view.</summary>
    /// <param name="anchor">The inline whose current container defines the view.</param>
    /// <param name="items">The live sibling backing list.</param>
    private InlineCollection(Inline anchor, SiblingList items)
        : base(anchor, items) => _siblingAnchor = anchor;

    /// <summary>Creates a view that follows an inline's current owner.</summary>
    /// <param name="anchor">The inline defining the view.</param>
    /// <returns>A live sibling collection.</returns>
    internal static InlineCollection CreateSiblingView(Inline anchor) => new(anchor, new SiblingList(anchor));

    /// <inheritdoc/>
    protected override void InsertItem(int index, Inline item)
    {
        if (_siblingAnchor is null)
        {
            base.InsertItem(index, item);
            return;
        }

        var owner = _siblingAnchor.GetSiblingCollection();
        owner!.Insert(index, item);
    }

    /// <inheritdoc/>
    protected override void SetItem(int index, Inline item)
    {
        if (_siblingAnchor is null)
        {
            base.SetItem(index, item);
            return;
        }

        var owner = _siblingAnchor.GetSiblingCollection();
        owner![index] = item;
    }

    /// <inheritdoc/>
    protected override void RemoveItem(int index)
    {
        if (_siblingAnchor is null)
        {
            base.RemoveItem(index);
            return;
        }

        _siblingAnchor.GetSiblingCollection()?.RemoveAt(index);
    }

    /// <inheritdoc/>
    protected override void ClearItems()
    {
        if (_siblingAnchor is null)
        {
            base.ClearItems();
            return;
        }

        _siblingAnchor.GetSiblingCollection()?.Clear();
    }

    /// <summary>Resolves read operations against the anchor's current physical collection.</summary>
    /// <param name="anchor">The view's anchor.</param>
    private sealed class SiblingList(Inline anchor) : IList<Inline>
    {
        /// <inheritdoc/>
        public int Count
        {
            get
            {
                anchor.VerifyAccess();
                return anchor.GetSiblingCollection()?.Count ?? 1;
            }
        }

        /// <inheritdoc/>
        public bool IsReadOnly => false;

        /// <inheritdoc/>
        public Inline this[int index]
        {
            get
            {
                anchor.VerifyAccess();
                var siblings = anchor.GetSiblingCollection();
                if (siblings is not null)
                {
                    return siblings[index];
                }

                ArgumentOutOfRangeException.ThrowIfNotEqual(index, 0);
                return anchor;
            }

            set => throw new NotSupportedException();
        }

        /// <inheritdoc/>
        public int IndexOf(Inline item)
        {
            for (var index = 0; index < Count; index++)
            {
                if (ReferenceEquals(this[index], item))
                {
                    return index;
                }
            }

            return -1;
        }

        /// <inheritdoc/>
        public bool Contains(Inline item) => IndexOf(item) >= 0;

        /// <inheritdoc/>
        public void CopyTo(Inline[] array, int arrayIndex)
        {
            ArgumentNullException.ThrowIfNull(array);
            anchor.VerifyAccess();
            if (anchor.GetSiblingCollection() is { } siblings)
            {
                siblings.CopyTo(array, arrayIndex);
                return;
            }

            new[] { anchor }.CopyTo(array, arrayIndex);
        }

        /// <inheritdoc/>
        public IEnumerator<Inline> GetEnumerator()
        {
            anchor.VerifyAccess();
            return (anchor.GetSiblingCollection() ?? (IEnumerable<Inline>)[anchor]).GetEnumerator();
        }

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <inheritdoc/>
        public void Add(Inline item) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void Clear() => throw new NotSupportedException();

        /// <inheritdoc/>
        public void Insert(int index, Inline item) => throw new NotSupportedException();

        /// <inheritdoc/>
        public bool Remove(Inline item) => throw new NotSupportedException();

        /// <inheritdoc/>
        public void RemoveAt(int index) => throw new NotSupportedException();
    }
}
