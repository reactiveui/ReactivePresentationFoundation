// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Maintains exclusive ownership of document elements.</summary>
/// <typeparam name = "T">The element type.</typeparam>
public partial class TextElementCollection<T> : Collection<T>, IList
    where T : TextElement
{
    /// <summary>Stores owner.</summary>
    private readonly DependencyObject _owner;

    /// <summary>Initializes a new instance of the <see cref = "TextElementCollection{T}"/> class.</summary>
    /// <param name = "owner">The owner value.</param>
    internal TextElementCollection(DependencyObject owner) => _owner = owner;

    /// <summary>Initializes a new instance of the <see cref="TextElementCollection{T}"/> class over a live backing list.</summary>
    /// <param name="owner">The view's owning element.</param>
    /// <param name="items">The live backing list.</param>
    internal TextElementCollection(DependencyObject owner, IList<T> items)
        : base(items) => _owner = owner;

    /// <summary>Gets the first element.</summary>
    public T? FirstElement => Count == 0 ? null : this[0];

    /// <summary>Gets the last element.</summary>
    public T? LastElement => Count == 0 ? null : this[Count - 1];

    /// <summary>Appends a sequence of elements.</summary>
    /// <param name = "range">The elements.</param>
    public void AddRange(IEnumerable<T> range)
    {
        ArgumentNullException.ThrowIfNull(range);
        AddRange((IEnumerable)range);
    }

    /// <summary>Appends a sequence supplied through the native nongeneric collection contract.</summary>
    /// <param name="range">The sequence of elements.</param>
    public void AddRange(IEnumerable range)
    {
        ArgumentNullException.ThrowIfNull(range);
        var enumerator = range.GetEnumerator() ?? throw new ArgumentException("The range did not provide an enumerator.", nameof(range));
        var document = (_owner as TextElement)?.RootDocument;
        document?.BeginMutation();
        try
        {
            while (enumerator.MoveNext())
            {
                if (enumerator.Current is not T item)
                {
                    throw new ArgumentException("The range contains an invalid element.", "value");
                }

                Add(item);
            }
        }
        finally
        {
            document?.EndMutation();
        }
    }

    /// <summary>Inserts an element before an existing child.</summary>
    /// <param name = "nextSibling">The existing child.</param>
    /// <param name = "newItem">The new child.</param>
    public void InsertBefore(T nextSibling, T newItem)
    {
        ArgumentNullException.ThrowIfNull(nextSibling);
        ArgumentNullException.ThrowIfNull(newItem);
        var index = Find(nextSibling);
        EnsureUnownedInsertion(newItem);
        Insert(index, newItem);
    }

    /// <summary>Inserts an element after an existing child.</summary>
    /// <param name = "previousSibling">The existing child.</param>
    /// <param name = "newItem">The new child.</param>
    public void InsertAfter(T previousSibling, T newItem)
    {
        ArgumentNullException.ThrowIfNull(previousSibling);
        ArgumentNullException.ThrowIfNull(newItem);
        var index = Find(previousSibling);
        EnsureUnownedInsertion(newItem);
        Insert(index + 1, newItem);
    }

    /// <summary>Dispatches nongeneric additions through the collection's content rules.</summary>
    /// <param name="value">The proposed content.</param>
    /// <returns>The inserted element's index.</returns>
    int IList.Add(object? value) => OnAdd(value);

    /// <summary>Adds a document element supplied through the nongeneric collection interface.</summary>
    /// <param name="value">The proposed document element.</param>
    /// <returns>The inserted element's index.</returns>
#nullable disable annotations
    internal virtual int OnAdd(object value)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value is not T item)
        {
            throw new ArgumentException($"A {typeof(T).Name} element is required.", nameof(value));
        }

        Add(item);
        return IndexOf(item);
    }

    /// <inheritdoc/>
    /// <param name = "index">The index value.</param>
    /// <param name = "item">The item value.</param>
    protected override void InsertItem(int index, T item)
    {
        Validate(item);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Count);
        var document = (_owner as TextElement)?.RootDocument;
        document?.BeginMutation();
        try
        {
            base.InsertItem(index, item);
            item.SetContainerParentWithoutNotification(_owner);
            item.PublishParentChange();
        }
        finally
        {
            FinishChange(document);
        }
    }

    /// <inheritdoc/>
    /// <param name = "index">The index value.</param>
    /// <param name = "item">The item value.</param>
    protected override void SetItem(int index, T item)
    {
        _owner.VerifyAccess();
        if (ReferenceEquals(this[index], item))
        {
            return;
        }

        Validate(item);
        var previous = this[index];
        var document = (_owner as TextElement)?.RootDocument;
        document?.BeginMutation();
        try
        {
            base.SetItem(index, item);
            previous.SetContainerParentWithoutNotification(null);
            item.SetContainerParentWithoutNotification(_owner);
            try
            {
                previous.PublishParentChange();
            }
            finally
            {
                item.PublishParentChange();
            }
        }
        finally
        {
            FinishChange(document);
        }
    }

    /// <inheritdoc/>
    /// <param name = "index">The index value.</param>
    protected override void RemoveItem(int index)
    {
        _owner.VerifyAccess();
        var item = this[index];
        var document = (_owner as TextElement)?.RootDocument;
        document?.BeginMutation();
        try
        {
            base.RemoveItem(index);
            item.SetContainerParentWithoutNotification(null);
            item.PublishParentChange();
        }
        finally
        {
            FinishChange(document);
        }
    }

    /// <inheritdoc/>
    protected override void ClearItems()
    {
        _owner.VerifyAccess();
        var children = new T[Count];
        CopyTo(children, 0);
        var document = (_owner as TextElement)?.RootDocument;
        document?.BeginMutation();
        try
        {
            base.ClearItems();
            foreach (var item in children)
            {
                item.SetContainerParentWithoutNotification(null);
            }

            System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            foreach (var item in children)
            {
                try
                {
                    item.PublishParentChange();
                }
                catch (Exception exception)
                {
                    failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                }
            }

            failure?.Throw();
        }
        finally
        {
            FinishChange(document);
        }
    }

    /// <summary>Rejects inserting an already owned element through sibling-relative APIs.</summary>
    /// <param name="item">The proposed new element.</param>
    private static void EnsureUnownedInsertion(T item)
    {
        if (item.Parent is null)
        {
            return;
        }

        throw new ArgumentException("The new element already belongs to a tree.");
    }

    /// <summary>Publishes the captured document mutation and discards callback snapshots.</summary>
    /// <param name="document">The document owning the collection before mutation.</param>
    private void FinishChange(FlowDocument? document)
    {
        try
        {
            if (document is not null)
            {
                document.NotifyDocumentChanged();
            }
            else
            {
                TextElement.NotifyTextBlockChanged(_owner, true);
            }
        }
        finally
        {
            document?.EndMutation();
        }
    }

    /// <summary>Provides Find.</summary>
    /// <param name = "item">The item value.</param>
    /// <returns>The operation result.</returns>
    private int Find(T item)
    {
        var index = IndexOf(item);
        return index < 0 ? throw new InvalidOperationException("The sibling belongs to another collection.") : index;
    }

    /// <summary>Provides Validate.</summary>
    /// <param name = "item">The item value.</param>
    private void Validate(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _owner.VerifyAccess();
        item.VerifyAccess();
        if (item.Parent is not null)
        {
            throw new InvalidOperationException("A document element already has an owner.");
        }

        for (var ancestor = _owner; ancestor is not null; ancestor = LogicalTreeHelper.GetParent(ancestor))
        {
            if (ReferenceEquals(ancestor, item))
            {
                throw new InvalidOperationException("Document ownership cannot contain a cycle.");
            }
        }

        HyperlinkSchema.ValidateChild(_owner, item);
    }
}
