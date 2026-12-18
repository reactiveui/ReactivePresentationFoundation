// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Maintains exclusive ownership of document elements.</summary>
/// <typeparam name = "TextElementType">The element type.</typeparam>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1715", Justification = "WPF exposes this exact generic parameter name in its public metadata.")]
public partial class TextElementCollection<TextElementType> : IList<TextElementType>, IList
    where TextElementType : TextElement
{
    /// <summary>The error reported for a sibling outside this collection.</summary>
    private const string ForeignSiblingMessage = "The sibling belongs to another collection.";

    /// <summary>Stores owner.</summary>
    private readonly DependencyObject _owner;

    /// <summary>The physical storage or live sibling view.</summary>
    private readonly IList<TextElementType> _items;

    /// <summary>Provides the standard collection copying and synchronization contracts.</summary>
    private readonly Collection<TextElementType> _collection;

    /// <summary>Initializes a new instance of the <see cref = "TextElementCollection{TextElementType}"/> class.</summary>
    /// <param name = "owner">The owner value.</param>
    internal TextElementCollection(DependencyObject owner)
        : this(owner, [])
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextElementCollection{TextElementType}"/> class over a live backing list.</summary>
    /// <param name="owner">The view's owning element.</param>
    /// <param name="items">The live backing list.</param>
    internal TextElementCollection(DependencyObject owner, IList<TextElementType> items)
    {
        _owner = owner;
        _items = items;
        _collection = new(items);
    }

    /// <summary>Gets the number of elements.</summary>
    public int Count
    {
        get
        {
            EnsureContent();
            return _items.Count;
        }
    }

    /// <summary>Gets the first element.</summary>
    public TextElementType? FirstElement => Count == 0 ? null : this[0];

    /// <summary>Gets whether the collection is read-only.</summary>
    public bool IsReadOnly => _items.IsReadOnly;

    /// <summary>Gets the last element.</summary>
    public TextElementType? LastElement => Count == 0 ? null : this[Count - 1];

    /// <summary>Gets the physical backing list for atomic editing operations.</summary>
    protected IList<TextElementType> Items => _items;

    /// <summary>Gets or replaces an element by index.</summary>
    /// <param name="index">The element index.</param>
    /// <returns>The element at the index.</returns>
    public TextElementType this[int index]
    {
        get
        {
            EnsureContent();
            return _items[index];
        }
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
            SetItem(index, value);
        }
    }

    bool IList.IsReadOnly => ((IList)_collection).IsReadOnly;

    bool IList.IsFixedSize => ((IList)_collection).IsFixedSize;

    bool ICollection.IsSynchronized => true;

    object ICollection.SyncRoot
    {
        get
        {
            EnsureContent();
            return ((ICollection)_collection).SyncRoot;
        }
    }

    object? IList.this[int index]
    {
        get => this[index];
        set => this[index] = CastValue(value);
    }

    /// <summary>Appends an element.</summary>
    /// <param name="item">The element to append.</param>
    public void Add(TextElementType item)
    {
        ArgumentNullException.ThrowIfNull(item);
        InsertItem(Count, item);
    }

    /// <summary>Removes all elements.</summary>
    public void Clear()
    {
        EnsureContent();
        ClearItems();
    }

    /// <summary>Determines whether an element is present.</summary>
    /// <param name="item">The element to find.</param>
    /// <returns>Whether the element is present.</returns>
    public bool Contains(TextElementType item)
    {
        if (item is null)
        {
            return false;
        }

        EnsureContent();
        return _items.Contains(item);
    }

    /// <summary>Copies the elements to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The destination index.</param>
    public void CopyTo(TextElementType[] array, int arrayIndex)
    {
        EnsureContent();
        _items.CopyTo(array, arrayIndex);
    }

    /// <summary>Returns an enumerator over the elements.</summary>
    /// <returns>An enumerator.</returns>
    public IEnumerator<TextElementType> GetEnumerator()
    {
        EnsureContent();
        return HasExtractedEditingShell() ? EnumeratePhysicalElements() : _items.GetEnumerator();
    }

    /// <summary>Finds the index of an element.</summary>
    /// <param name="item">The element to find.</param>
    /// <returns>The index, or minus one when absent.</returns>
    public int IndexOf(TextElementType item)
    {
        EnsureContent();
        return _items.IndexOf(item);
    }

    /// <summary>Inserts an element at an index.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="item">The element to insert.</param>
    public void Insert(int index, TextElementType item)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Count);
        InsertItem(index, item);
    }

    /// <summary>Removes an element if present.</summary>
    /// <param name="item">The element to remove.</param>
    /// <returns>Whether the element was removed.</returns>
    public bool Remove(TextElementType item)
    {
        if (item is null || !IsInlineOwnershipCurrent(item))
        {
            return false;
        }

        var index = IndexOf(item);
        if (index < 0)
        {
            return false;
        }

        RemoveItem(index);
        return true;
    }

    /// <summary>Removes an element by index.</summary>
    /// <param name="index">The element index.</param>
    public void RemoveAt(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
        RemoveItem(index);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        EnsureContent();
        return HasExtractedEditingShell() ? EnumeratePhysicalContent() : _items.GetEnumerator();
    }

    void ICollection.CopyTo(Array array, int index)
    {
        EnsureContent();
        ((ICollection)_collection).CopyTo(array, index);
    }

    bool IList.Contains(object? value) => value is TextElementType item && Contains(item);

    int IList.IndexOf(object? value)
    {
        if (value is null)
        {
            return -1;
        }

        EnsureContent();
        return value is TextElementType item ? _items.IndexOf(item) : -1;
    }

    void IList.Insert(int index, object? value) => Insert(index, CastValue(value));

    void IList.Remove(object? value)
    {
        if (value is not TextElementType item)
        {
            return;
        }

        _ = Remove(item);
    }

    /// <summary>Appends a sequence of elements.</summary>
    /// <param name = "range">The elements.</param>
    public void AddRange(IEnumerable<TextElementType> range)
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
        EnsureContent();
        var document = (_owner as TextElement)?.RootDocument;
        document?.BeginMutation();
        try
        {
            while (enumerator.MoveNext())
            {
                if (enumerator.Current is not TextElementType item)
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
    public void InsertBefore(TextElementType nextSibling, TextElementType newItem)
    {
        ArgumentNullException.ThrowIfNull(nextSibling);
        ArgumentNullException.ThrowIfNull(newItem);
        if (!IsInlineOwnershipCurrent(nextSibling))
        {
            throw new InvalidOperationException(ForeignSiblingMessage);
        }

        var index = Find(nextSibling);
        EnsureUnownedInsertion(newItem);
        Insert(index, newItem);
    }

    /// <summary>Inserts an element after an existing child.</summary>
    /// <param name = "previousSibling">The existing child.</param>
    /// <param name = "newItem">The new child.</param>
    public void InsertAfter(TextElementType previousSibling, TextElementType newItem)
    {
        ArgumentNullException.ThrowIfNull(previousSibling);
        ArgumentNullException.ThrowIfNull(newItem);
        if (!IsInlineOwnershipCurrent(previousSibling))
        {
            throw new InvalidOperationException(ForeignSiblingMessage);
        }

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
        if (value is not TextElementType item)
        {
            throw new ArgumentException($"A {typeof(TextElementType).Name} element is required.", nameof(value));
        }

        Add(item);
        return IndexOf(item);
    }

    /// <summary>Captures physical children without observing the public content model.</summary>
    /// <returns>The current physical children.</returns>
    internal TextElementType[] SnapshotItems()
    {
        var children = new TextElementType[_items.Count];
        _items.CopyTo(children, 0);
        return children;
    }

    /// <summary>Replaces the elements from an index to the end with other elements as one change, which resolves the positions and publishes the change once.</summary>
    /// <param name="index">The index of the first element that is replaced.</param>
    /// <param name="items">The elements that follow the first ones, which no tree holds yet.</param>
    internal void ReplaceFrom(int index, List<TextElementType> items) => ReplaceRange(index, Count - index, items);

    /// <summary>Replaces a run of elements with other elements as one change, which resolves the positions and publishes the change once.</summary>
    /// <param name="index">The index of the first element that is replaced.</param>
    /// <param name="count">The number of elements that are replaced.</param>
    /// <param name="items">The elements that take their place, which no tree holds yet.</param>
    internal void ReplaceRange(int index, int count, List<TextElementType> items)
    {
        _owner.VerifyAccess();
        (_owner as FrameworkContentElement)?.CompleteInitialization();
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Count - count);
        for (var position = 0; position < items.Count; position++)
        {
            Validate(items[position]);
        }

        var removed = new TextElementType[count];
        for (var position = 0; position < removed.Length; position++)
        {
            removed[position] = this[index + position];
        }

        var document = (_owner as TextElement)?.RootDocument;
        var container = FindExistingTextContainer();
        SynchronizePointers(container);
        document?.BeginMutation();
        try
        {
            var removals = new (DependencyObject? OldParent, DependencyObject? Parent, ulong Version)[removed.Length];
            for (var position = removed.Length - 1; position >= 0; position--)
            {
                Items.RemoveAt(index + position);
                removals[position] = removed[position].SetContainerParentWithoutNotification(null);
            }

            var insertions = new (DependencyObject? OldParent, DependencyObject? Parent, ulong Version)[items.Count];
            for (var position = 0; position < items.Count; position++)
            {
                Items.Insert(index + position, items[position]);
                insertions[position] = items[position].SetContainerParentWithoutNotification(_owner);
            }

            SynchronizePointers(container);
            PublishReplacement(removed, removals, items, insertions);
        }
        finally
        {
            FinishChange(document);
        }
    }

    /// <summary>Adds generated simple content without observing the public collection.</summary>
    /// <param name="item">The generated child.</param>
    internal void AddSimpleItem(TextElementType item)
    {
        (_owner as FrameworkContentElement)?.CompleteInitialization();
        _items.Add(item);
        var change = item.SetContainerParentWithoutNotification(_owner);
        item.PublishParentChange(change);
    }

    /// <summary>Detaches generated simple content without observing the public collection.</summary>
    internal void ClearSimpleItems()
    {
        var children = SnapshotItems();
        var container = FindExistingTextContainer();
        SynchronizePointers(container);
        _items.Clear();
        var changes = new (DependencyObject? OldParent, DependencyObject? Parent, ulong Version)[children.Length];
        for (var index = 0; index < children.Length; index++)
        {
            changes[index] = children[index].SetContainerParentWithoutNotification(null);
        }

        SynchronizePointers(container);
        for (var index = 0; index < children.Length; index++)
        {
            children[index].PublishParentChange(changes[index]);
        }
    }

    /// <summary>Inserts an element and publishes its ownership change.</summary>
    /// <param name = "index">The index value.</param>
    /// <param name = "item">The item value.</param>
    protected virtual void InsertItem(int index, TextElementType item)
    {
        Validate(item);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Count);
        (_owner as FrameworkContentElement)?.CompleteInitialization();

        // Initialization callbacks can change both ownership and the collection.
        Validate(item);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Count);
        if (GetRecoverableTextBlock(item) is { } previousHost)
        {
            InsertRecoveredInline(index, item, previousHost);
            return;
        }

        if (_owner is TextBlock)
        {
            InsertTextBlockItem(index, item);
            return;
        }

        var document = (_owner as TextElement)?.RootDocument;
        document?.BeginMutation();
        try
        {
            Items.Insert(index, item);
            var change = item.SetContainerParentWithoutNotification(_owner);
            item.PublishParentChange(change);
        }
        finally
        {
            FinishChange(document);
        }
    }

    /// <summary>Replaces an element and publishes both ownership changes.</summary>
    /// <param name = "index">The index value.</param>
    /// <param name = "item">The item value.</param>
    protected virtual void SetItem(int index, TextElementType item)
    {
        _owner.VerifyAccess();
        if (ReferenceEquals(this[index], item))
        {
            return;
        }

        Validate(item);
        (_owner as FrameworkContentElement)?.CompleteInitialization();
        if (ReferenceEquals(this[index], item))
        {
            return;
        }

        Validate(item);
        if (GetRecoverableTextBlock(item) is not null)
        {
            // Replacement publishes removal before recovering the physical inline.
            // Keep the insertion separate so a failed removal leaves the source intact,
            // and revalidate ownership after any reentrant removal callbacks.
            RemoveItem(index);
            if (item.Parent is not null)
            {
                throw new ArgumentException("The replacement element already belongs to a tree.", nameof(item));
            }

            InsertItem(index, item);
            return;
        }

        var previous = this[index];
        var document = (_owner as TextElement)?.RootDocument;
        var container = FindExistingTextContainer();
        SynchronizePointers(container);
        document?.BeginMutation();
        try
        {
            Items[index] = item;
            var previousChange = previous.SetContainerParentWithoutNotification(null);
            var itemChange = item.SetContainerParentWithoutNotification(_owner);
            SynchronizePointers(container);
            try
            {
                previous.PublishParentChange(previousChange);
            }
            finally
            {
                item.PublishParentChange(itemChange);
            }
        }
        finally
        {
            FinishChange(document);
        }
    }

    /// <summary>Removes an element and publishes its ownership change.</summary>
    /// <param name = "index">The index value.</param>
    protected virtual void RemoveItem(int index)
    {
        _owner.VerifyAccess();
        var item = this[index];
        var document = (_owner as TextElement)?.RootDocument;
        var container = FindExistingTextContainer();
        SynchronizePointers(container);
        document?.BeginMutation();
        try
        {
            Items.RemoveAt(index);
            var change = item.SetContainerParentWithoutNotification(null);
            SynchronizePointers(container);
            item.PublishParentChange(change);
        }
        finally
        {
            FinishChange(document);
        }
    }

    /// <summary>Removes all elements and publishes their ownership changes.</summary>
    protected virtual void ClearItems()
    {
        _owner.VerifyAccess();
        var children = new TextElementType[Count];
        CopyTo(children, 0);
        var document = (_owner as TextElement)?.RootDocument;
        var container = FindExistingTextContainer();
        SynchronizePointers(container);
        document?.BeginMutation();
        try
        {
            Items.Clear();
            var changes = new (DependencyObject? OldParent, DependencyObject? Parent, ulong Version)[children.Length];
            for (var index = 0; index < children.Length; index++)
            {
                changes[index] = children[index].SetContainerParentWithoutNotification(null);
            }

            SynchronizePointers(container);

            System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            for (var index = 0; index < children.Length; index++)
            {
                try
                {
                    children[index].PublishParentChange(changes[index]);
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

    /// <summary>Publishes the ownership changes of elements that a replacement removed and added, and throws the first failure after all were published.</summary>
    /// <param name="removed">The removed elements.</param>
    /// <param name="removals">The ownership changes of the removed elements.</param>
    /// <param name="added">The added elements.</param>
    /// <param name="insertions">The ownership changes of the added elements.</param>
    private static void PublishReplacement(
        TextElementType[] removed,
        (DependencyObject? OldParent, DependencyObject? Parent, ulong Version)[] removals,
        List<TextElementType> added,
        (DependencyObject? OldParent, DependencyObject? Parent, ulong Version)[] insertions)
    {
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        for (var position = 0; position < removed.Length; position++)
        {
            try
            {
                removed[position].PublishParentChange(removals[position]);
            }
            catch (Exception exception)
            {
                failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        for (var position = 0; position < added.Count; position++)
        {
            try
            {
                added[position].PublishParentChange(insertions[position]);
            }
            catch (Exception exception)
            {
                failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Synchronizes existing pointer positions without publishing callbacks.</summary>
    /// <param name="container">The optional owning container.</param>
    private static void SynchronizePointers(TextContainer? container) => container?.SynchronizePointers();

    /// <summary>Checks a nongeneric collection value before dispatching a mutation.</summary>
    /// <param name="value">The value to convert.</param>
    /// <returns>The typed value.</returns>
    private static TextElementType CastValue(object? value)
    {
        if (value is null)
        {
            return null!;
        }

        return value is TextElementType item ? item : throw new ArgumentException($"A {typeof(TextElementType).Name} element is required.", nameof(value));
    }

    /// <summary>Rejects inserting an already owned element through sibling-relative APIs.</summary>
    /// <param name="item">The proposed new element.</param>
    private static void EnsureUnownedInsertion(TextElementType item)
    {
        if (item.Parent is null && item.PhysicalParent is null)
        {
            return;
        }

        throw new ArgumentException("The new element already belongs to a tree.");
    }

    /// <summary>Finds a physical inline left logically detached by a failed host publication.</summary>
    /// <param name="item">The proposed child.</param>
    /// <returns>The physical host, or null when this is not a recoverable inline.</returns>
    private static TextBlock? GetRecoverableTextBlock(TextElementType item)
        => item is Inline inline && item.Parent is null && !item.IsPublishingContainerInsertion &&
            item is not Run { EditingSplitChild: not null } &&
            item.PhysicalParent is TextBlock block && block.Inlines.Contains(inline) ? block : null;

    /// <summary>Finds the physical text block containing an inline collection owner.</summary>
    /// <param name="owner">The collection owner.</param>
    /// <returns>The text block, or null when the owner is not hosted there.</returns>
    private static TextBlock? GetOwningTextBlock(DependencyObject owner)
    {
        for (DependencyObject? current = owner; current is not null; current = current is TextElement element ? element.PhysicalParent : null)
        {
            if (current is TextBlock block)
            {
                return block;
            }
        }

        return null;
    }

    /// <summary>Publishes hosted inline content before committing its logical parent.</summary>
    /// <param name="index">The physical insertion index.</param>
    /// <param name="item">The inline to insert.</param>
    private void InsertTextBlockItem(int index, TextElementType item)
    {
        Items.Insert(index, item);
        _ = item.SetContainerParentWithoutNotification(_owner, setLogicalParent: false);
        PublishPendingInsertion(item);
        if (!ReferenceEquals(item.PhysicalParent, _owner) || !Items.Contains(item))
        {
            return;
        }

        var logical = item.SetParentWithoutNotification(_owner);
        item.PublishParentChange(logical);
    }

    /// <summary>Moves a physically hosted but logically detached inline after interrupted publication.</summary>
    /// <param name="index">The destination index.</param>
    /// <param name="item">The inline being recovered.</param>
    /// <param name="previousHost">Its original physical host.</param>
    private void InsertRecoveredInline(int index, TextElementType item, TextBlock previousHost)
    {
        var previous = (TextElementCollection<Inline>)previousHost.Inlines;
        var inline = (Inline)(TextElement)item;
        var oldIndex = previous._items.IndexOf(inline);
        SynchronizePointers(previousHost.ExistingTextContainer);
        if (ReferenceEquals(previous._items, Items) && oldIndex < index)
        {
            index--;
        }

        previous._items.RemoveAt(oldIndex);
        _ = item.SetContainerParentWithoutNotification(null, setLogicalParent: false);
        SynchronizePointers(previousHost.ExistingTextContainer);
        item.IsPublishingContainerInsertion = true;
        try
        {
            var sameHost = ReferenceEquals(GetOwningTextBlock(_owner), previousHost);
            if (sameHost)
            {
                TextElement.NotifyTextBlockChanged(previousHost, true);
            }

            Items.Insert(index, item);
            _ = item.SetContainerParentWithoutNotification(_owner, setLogicalParent: false);
            if (!sameHost)
            {
                TextElement.NotifyTextBlockChanged(previousHost, true);
            }

            PublishPendingInsertion(item);
            if (!ReferenceEquals(item.PhysicalParent, _owner) || !Items.Contains(item))
            {
                return;
            }

            var logical = item.SetParentWithoutNotification(_owner);
            item.PublishParentChange(logical);
        }
        finally
        {
            item.IsPublishingContainerInsertion = false;
        }
    }

    /// <summary>Publishes an insertion while preventing a nested move of its pending child.</summary>
    /// <param name="item">The physically attached child.</param>
    private void PublishPendingInsertion(TextElementType item)
    {
        var alreadyPublishing = item.IsPublishingContainerInsertion;
        item.IsPublishingContainerInsertion = true;
        try
        {
            FinishChange(null);
        }
        finally
        {
            item.IsPublishingContainerInsertion = alreadyPublishing;
        }
    }

    /// <summary>Finds a connected or previously materialized detached text container.</summary>
    /// <returns>The existing text container, or null.</returns>
    private TextContainer? FindExistingTextContainer() => _owner switch
    {
        TextElement element => element.RootDocument?.TextContainer ?? element.FindExistingDetachedTextContainer(),
        TextBlock block => block.ExistingTextContainer,
        _ => null,
    };

    /// <summary>Materializes the owner's externally observable inline model.</summary>
    private void EnsureContent()
    {
        (_owner as TextBlock)?.EnsureComplexInlineContent();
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
    private int Find(TextElementType item)
    {
        var index = IndexOf(item);
        return index < 0 ? throw new InvalidOperationException(ForeignSiblingMessage) : index;
    }

    /// <summary>Checks published logical membership while allowing a composed mnemonic renderer's physical ownership.</summary>
    /// <param name="item">The proposed inline child or sibling.</param>
    /// <returns>Whether the current host still owns the inline.</returns>
    private bool IsInlineOwnershipCurrent(TextElementType item) => _owner is not TextBlock || ReferenceEquals(
        _owner is TextBlock { AccessTextOwner: not null } ? item.PhysicalParent : item.Parent,
        _owner);

    /// <summary>Provides Validate.</summary>
    /// <param name = "item">The item value.</param>
    private void Validate(TextElementType item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _owner.VerifyAccess();
        item.VerifyAccess();
        if (item.Parent is not null || (item.PhysicalParent is not null &&
            (GetOwningTextBlock(_owner) is null || GetRecoverableTextBlock(item) is null)))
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
