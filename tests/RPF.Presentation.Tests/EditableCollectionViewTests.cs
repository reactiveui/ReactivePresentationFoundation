// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF-compatible editable transactions over list collection views and item collections.</summary>
[NotInParallel]
public sealed class EditableCollectionViewTests
{
    /// <summary>Stores the commonly used second index or count.</summary>
    private const int Two = 2;

    /// <summary>Stores the commonly used third index, count or rank.</summary>
    private const int Three = 3;

    /// <summary>Stores a rank rejected by the test filter.</summary>
    private const int RejectedRank = 9;

    /// <summary>Add transactions keep the pending item visible, then apply sorting and filtering at commit.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddNewCommitAndCancelMatchWpfProjectionSemantics()
    {
        var first = new EditableRow("a", 1);
        var third = new EditableRow("c", Three);
        var source = new ObservableCollection<EditableRow> { first, third };
        var view = new ListCollectionView(source)
        {
            Filter = static item => ((EditableRow)item).Rank < 5,
        };
        view.SortDescriptions.Add(new(nameof(EditableRow.Rank), ListSortDirection.Ascending));

        var added = (EditableRow)view.AddNew();
        added.Name = "b";
        added.Rank = Two;

        await Assert.That(view.IsAddingNew).IsTrue();
        await Assert.That(view.CurrentAddItem).IsSameReferenceAs(added);
        await Assert.That(view.GetItemAt(Two)).IsSameReferenceAs(added);
        await Assert.That(view.CanRemove).IsFalse();
        await Assert.That(added.BeginEditCount).IsEqualTo(1);

        view.CommitNew();

        await Assert.That(view.IsAddingNew).IsFalse();
        await Assert.That(Names(view)).IsEqualTo("a,b,c");
        await Assert.That(view.CurrentItem).IsSameReferenceAs(added);
        await Assert.That(view.CurrentPosition).IsEqualTo(1);
        await Assert.That(added.EndEditCount).IsEqualTo(1);

        var rejected = (EditableRow)view.AddNew();
        rejected.Name = "rejected";
        rejected.Rank = RejectedRank;
        await Assert.That(view.Contains(rejected)).IsTrue();

        view.CommitNew();

        await Assert.That(source.Contains(rejected)).IsTrue();
        await Assert.That(view.Contains(rejected)).IsFalse();

        var canceled = (EditableRow)view.AddNew();
        canceled.Name = "canceled";
        view.CancelNew();

        await Assert.That(source.Contains(canceled)).IsFalse();
        await Assert.That(view.Contains(canceled)).IsFalse();
        await Assert.That(canceled.CancelEditCount).IsEqualTo(1);
    }

    /// <summary>Edit transactions rollback through IEditableObject and reapply ordering only when committed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EditCommitAndCancelMatchWpfTransactionSemantics()
    {
        var first = new EditableRow("a", 1);
        var second = new EditableRow("b", Two);
        var view = new ListCollectionView(new ObservableCollection<EditableRow> { first, second });
        view.SortDescriptions.Add(new(nameof(EditableRow.Rank), ListSortDirection.Ascending));

        view.EditItem(first);
        first.Name = "changed";
        first.Rank = RejectedRank;

        await Assert.That(view.IsEditingItem).IsTrue();
        await Assert.That(view.CanCancelEdit).IsTrue();
        await Assert.That(view.CanAddNew).IsFalse();
        await Assert.That(view.CanRemove).IsFalse();
        await Assert.That(view.GetItemAt(0)).IsSameReferenceAs(first);

        view.CancelEdit();

        await Assert.That(first.Name).IsEqualTo("a");
        await Assert.That(first.Rank).IsEqualTo(1);
        await Assert.That(first.CancelEditCount).IsEqualTo(1);

        view.EditItem(first);
        first.Rank = RejectedRank;
        view.CommitEdit();

        await Assert.That(view.IsEditingItem).IsFalse();
        await Assert.That(view.GetItemAt(1)).IsSameReferenceAs(first);
        await Assert.That(first.EndEditCount).IsEqualTo(1);
    }

    /// <summary>Placeholder positions, protected indexes and pending item placement match genuine WPF.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlaceholderPlacementAndRemovalUseViewRelativeIndexes()
    {
        var source = new ObservableCollection<EditableRow> { new("a", 1), new("b", Two) };
        var view = new ListCollectionView(source)
        {
            NewItemPlaceholderPosition = NewItemPlaceholderPosition.AtBeginning,
        };

        await Assert.That(view.Count).IsEqualTo(Three);
        await Assert.That(view.GetItemAt(0)).IsSameReferenceAs(CollectionView.NewItemPlaceholder);
        await Assert.That(() => view.RemoveAt(0)).Throws<InvalidOperationException>();

        var added = (EditableRow)view.AddNew();
        added.Name = "c";
        added.Rank = Three;

        await Assert.That(view.GetItemAt(1)).IsSameReferenceAs(added);
        await Assert.That(() => view.NewItemPlaceholderPosition = NewItemPlaceholderPosition.AtEnd).Throws<InvalidOperationException>();

        view.CommitNew();
        await Assert.That(view.GetItemAt(0)).IsSameReferenceAs(CollectionView.NewItemPlaceholder);
        await Assert.That(view.GetItemAt(Three)).IsSameReferenceAs(added);

        view.RemoveAt(1);
        await Assert.That(SourceNames(source)).IsEqualTo("b,c");

        view.NewItemPlaceholderPosition = NewItemPlaceholderPosition.AtEnd;
        await Assert.That(view.GetItemAt(view.Count - 1)).IsSameReferenceAs(CollectionView.NewItemPlaceholder);
    }

    /// <summary>ItemsControl.Items forwards the canonical explicit editable interfaces to its active source view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemCollectionDelegatesEditableTransactionsToItemsSourceView()
    {
        var source = new ObservableCollection<EditableRow> { new("a", 1) };
        var list = new ListBox { ItemsSource = source };
        var editable = (IEditableCollectionView)list.Items;
        var addNewItem = (IEditableCollectionViewAddNewItem)list.Items;
        var supplied = new EditableRow("b", Two);

        var returned = addNewItem.AddNewItem(supplied);

        await Assert.That(returned).IsSameReferenceAs(supplied);
        await Assert.That(editable.IsAddingNew).IsTrue();
        await Assert.That(list.Items.Count).IsEqualTo(Two);
        editable.CommitNew();

        await Assert.That(editable.IsAddingNew).IsFalse();
        await Assert.That(source[1]).IsSameReferenceAs(supplied);
        await Assert.That(list.Items[1]).IsSameReferenceAs(supplied);
    }

    /// <summary>Refreshing an item collection rejects active add and edit transactions without changing them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemCollectionRefreshRejectsActiveTransactions()
    {
        var row = new EditableRow("existing", 1);
        var list = new ListBox { ItemsSource = new ObservableCollection<EditableRow> { row } };
        var editable = (IEditableCollectionView)list.Items;
        var pending = editable.AddNew();
        var notifications = 0;
        ((INotifyCollectionChanged)list.Items).CollectionChanged += (_, _) => notifications++;
        await Assert.That(() => list.Items.Refresh()).Throws<InvalidOperationException>();
        await Assert.That(notifications).IsEqualTo(0);
        await Assert.That(editable.IsAddingNew).IsTrue();
        await Assert.That(editable.CurrentAddItem).IsSameReferenceAs(pending);
        editable.CancelNew();
        editable.EditItem(row);
        notifications = 0;
        await Assert.That(() => list.Items.Refresh()).Throws<InvalidOperationException>();
        await Assert.That(notifications).IsEqualTo(0);
        await Assert.That(editable.IsEditingItem).IsTrue();
        await Assert.That(editable.CurrentEditItem).IsSameReferenceAs(row);
        editable.CancelEdit();
        list.Items.Refresh();
    }

    /// <summary>Capability discovery follows WPF generic type inference and ignores a misleading IList Add index.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConstructorDiscoveryAndUnreliableListIndexesMatchWpf()
    {
        var objectList = new List<object>();
        var objectView = new ListCollectionView(objectList);

        await Assert.That(objectView.CanAddNew).IsFalse();

        objectList.Add(new EditableRow("representative", 1));
        objectView.Refresh();

        await Assert.That(objectView.CanAddNew).IsTrue();

        var first = new EditableRow("first", 1);
        var unreliable = new UnreliableReadOnlyList<EditableRow>();
        _ = unreliable.Add(first);
        var view = new ListCollectionView(unreliable);

        await Assert.That(view.CanAddNew).IsTrue();
        await Assert.That(view.CanAddNewItem).IsTrue();
        await Assert.That(view.CanRemove).IsTrue();

        var added = (EditableRow)view.AddNew();

        await Assert.That(view.CurrentAddItem).IsSameReferenceAs(added);
        await Assert.That(view.GetItemAt(1)).IsSameReferenceAs(added);
        await Assert.That(view.GetItemAt(0)).IsSameReferenceAs(first);
        view.CancelNew();

        var poorlyComparedView = new ListCollectionView(new ObservableCollection<PoorlyComparedRow>());
        var pending = (PoorlyComparedRow)poorlyComparedView.AddNew();
        var equalButDistinct = new PoorlyComparedRow();

        poorlyComparedView.EditItem(equalButDistinct);

        await Assert.That(poorlyComparedView.IsAddingNew).IsTrue();
        await Assert.That(poorlyComparedView.IsEditingItem).IsFalse();
        await Assert.That(equalButDistinct.BeginEditCount).IsEqualTo(0);
        await Assert.That(poorlyComparedView.Contains(new())).IsFalse();
        await Assert.That(poorlyComparedView.CurrentAddItem).IsSameReferenceAs(pending);
        poorlyComparedView.CancelNew();
    }

    /// <summary>Null add transactions and invalid placeholder values retain the same state as genuine WPF.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NullAddAndInvalidPlaceholderValueRetainTransactionState()
    {
        var source = new ArrayList { new EditableRow("a", 1) };
        var view = new ListCollectionView(source)
        {
            NewItemPlaceholderPosition = NewItemPlaceholderPosition.AtBeginning,
        };
        view.NewItemPlaceholderPosition = (NewItemPlaceholderPosition)RejectedRank;

        await Assert.That(view.NewItemPlaceholderPosition).IsEqualTo(NewItemPlaceholderPosition.AtBeginning);

        var added = view.AddNewItem(null!);

        await Assert.That(added).IsNull();
        await Assert.That(view.IsAddingNew).IsTrue();
        await Assert.That(view.CurrentAddItem).IsNull();
        await Assert.That(view.GetItemAt(1)).IsNull();
        view.CancelNew();

        await Assert.That(source.Count).IsEqualTo(1);
    }

    /// <summary>Source removals and resets implicitly cancel the affected WPF edit transactions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExternalSourceChangesCloseAffectedTransactions()
    {
        var edited = new EditableRow("edited", 1);
        var source = new ObservableCollection<EditableRow> { edited };
        var view = new ListCollectionView(source);

        view.EditItem(edited);
        _ = source.Remove(edited);

        await Assert.That(view.IsEditingItem).IsFalse();
        await Assert.That(edited.CancelEditCount).IsEqualTo(1);

        source.Add(edited);
        var pending = (EditableRow)view.AddNew();
        source.Clear();

        await Assert.That(view.IsAddingNew).IsFalse();
        await Assert.That(pending.CancelEditCount).IsEqualTo(1);

        source.Add(edited);
        view.EditItem(edited);
        source.Clear();

        await Assert.That(view.IsEditingItem).IsFalse();
        await Assert.That(edited.CancelEditCount).IsEqualTo(Two);
    }

    /// <summary>Filter, sorting, and grouping configuration cannot change during add or edit transactions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProjectionConfigurationIsRejectedDuringTransactions()
    {
        var row = new EditableRow("a", 1);
        var view = new ListCollectionView(new ObservableCollection<EditableRow> { row });
        _ = view.AddNew();

        await Assert.That(() => view.Filter = static _ => true).Throws<InvalidOperationException>();
        await Assert.That(() => view.CustomSort = Comparer.Default).Throws<InvalidOperationException>();
        await Assert.That(() => view.SortDescriptions.Add(new(nameof(EditableRow.Rank), ListSortDirection.Ascending))).Throws<InvalidOperationException>();
        await Assert.That(() => view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(EditableRow.Name)))).Throws<InvalidOperationException>();
        view.CancelNew();

        view.EditItem(row);
        await Assert.That(() => view.GroupBySelector = static (_, _) => null).Throws<InvalidOperationException>();
        view.CancelEdit();
    }

    /// <summary>Local items reject editing while real source views expose placeholders and cancel old source transactions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemCollectionLocalProjectionAndSourceSwitchMatchWpf()
    {
        var local = new ListBox();
        _ = local.Items.Add(new EditableRow("local row", 1));
        var localEditable = (IEditableCollectionView)local.Items;
        await Assert.That(localEditable.CanAddNew || localEditable.CanRemove).IsFalse();
        await Assert.That(() => localEditable.NewItemPlaceholderPosition = NewItemPlaceholderPosition.AtBeginning).Throws<InvalidOperationException>();
        await Assert.That(() => localEditable.AddNew()).Throws<InvalidOperationException>();
        local.Items.Clear();
        local.ItemsSource = new ObservableCollection<EditableRow> { new("local row", 1) };
        localEditable.NewItemPlaceholderPosition = NewItemPlaceholderPosition.AtBeginning;

        await Assert.That(local.Items.Count).IsEqualTo(Two);
        await Assert.That(local.Items[0]).IsSameReferenceAs(CollectionView.NewItemPlaceholder);

        var localAdded = (EditableRow)localEditable.AddNew();
        await Assert.That(local.Items[1]).IsSameReferenceAs(localAdded);
        localEditable.CancelNew();

        var source = new ObservableCollection<EditableRow> { new("source", 1) };
        var sourced = new ListBox { ItemsSource = source };
        var sourcedEditable = (IEditableCollectionView)sourced.Items;
        var pending = (EditableRow)sourcedEditable.AddNew();

        sourced.ItemsSource = new ObservableCollection<EditableRow> { new("replacement", Two) };

        await Assert.That(pending.CancelEditCount).IsEqualTo(1);
        await Assert.That(source.Contains(pending)).IsFalse();
        await Assert.That(sourced.Items.Count).IsEqualTo(1);
    }

    /// <summary>The new public and protected surface has the WPF member visibility used by unchanged callers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EditableCollectionMetadataIsSourceCompatible()
    {
        var compare = typeof(ListCollectionView).GetMethod("Compare", BindingFlags.Instance | BindingFlags.NonPublic);
        var activeComparer = typeof(ListCollectionView).GetProperty("ActiveComparer", BindingFlags.Instance | BindingFlags.NonPublic);
        var filter = typeof(ItemCollection).GetProperty(nameof(ItemCollection.Filter), BindingFlags.Instance | BindingFlags.Public);

        await Assert.That(typeof(IEditableCollectionViewAddNewItem).IsAssignableFrom(typeof(ListCollectionView))).IsTrue();
        await Assert.That(typeof(ICollectionView).IsAssignableFrom(typeof(ItemCollection))).IsTrue();
        await Assert.That(compare).IsNotNull();
        await Assert.That(compare!.IsVirtual).IsTrue();
        await Assert.That(compare.IsFamily).IsTrue();
        await Assert.That(activeComparer?.SetMethod).IsNotNull();
        await Assert.That(activeComparer!.SetMethod!.IsFamily).IsTrue();
        await Assert.That(filter).IsNotNull();
    }

    /// <summary>Returns comma-separated names from a view projection.</summary>
    /// <param name="view">The view to enumerate.</param>
    /// <returns>The names.</returns>
    private static string Names(IEnumerable view)
    {
        var names = new List<string>();
        foreach (EditableRow item in view)
        {
            names.Add(item.Name);
        }

        return string.Join(",", names);
    }

    /// <summary>Returns comma-separated names from a typed source.</summary>
    /// <param name="source">The source items.</param>
    /// <returns>The names.</returns>
    private static string SourceNames(IEnumerable<EditableRow> source)
    {
        var names = new List<string>();
        foreach (var item in source)
        {
            names.Add(item.Name);
        }

        return string.Join(",", names);
    }

    /// <summary>Represents an editable item with observable transaction callback counts.</summary>
    private sealed class EditableRow : IEditableObject
    {
        /// <summary>Stores the edit snapshot.</summary>
        private (string Name, int Rank) _snapshot;

        /// <summary>Initializes a new instance of the <see cref="EditableRow"/> class for AddNew.</summary>
        public EditableRow()
            : this("new", 0)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="EditableRow"/> class.</summary>
        /// <param name="name">The name.</param>
        /// <param name="rank">The sort rank.</param>
        internal EditableRow(string name, int rank)
        {
            Name = name;
            Rank = rank;
        }

        /// <summary>Gets or sets the display name.</summary>
        public string Name { get; set; }

        /// <summary>Gets or sets the sort rank.</summary>
        public int Rank { get; set; }

        /// <summary>Gets the BeginEdit call count.</summary>
        internal int BeginEditCount { get; private set; }

        /// <summary>Gets the CancelEdit call count.</summary>
        internal int CancelEditCount { get; private set; }

        /// <summary>Gets the EndEdit call count.</summary>
        internal int EndEditCount { get; private set; }

        /// <inheritdoc/>
        public void BeginEdit()
        {
            BeginEditCount++;
            _snapshot = (Name, Rank);
        }

        /// <inheritdoc/>
        public void CancelEdit()
        {
            CancelEditCount++;
            (Name, Rank) = _snapshot;
        }

        /// <inheritdoc/>
        public void EndEdit() => EndEditCount++;
    }

    /// <summary>Models a common equality override that assumes matching operand types.</summary>
    private sealed class PoorlyComparedRow : IEditableObject
    {
        /// <summary>Gets the BeginEdit call count.</summary>
        internal int BeginEditCount { get; private set; }

        /// <inheritdoc/>
        public void BeginEdit() => BeginEditCount++;

        /// <inheritdoc/>
        public void CancelEdit()
        {
        }

        /// <inheritdoc/>
        public void EndEdit()
        {
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => ((PoorlyComparedRow)obj!).GetType() == typeof(PoorlyComparedRow);

        /// <inheritdoc/>
        public override int GetHashCode() => typeof(PoorlyComparedRow).GetHashCode();
    }

    /// <summary>Provides a mutable IList whose flags and Add return value expose WPF compatibility edge cases.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    private sealed class UnreliableReadOnlyList<T> : IList, IEnumerable<T>
    {
        /// <summary>Stores the actual items.</summary>
        private readonly List<T> _items = [];

        /// <inheritdoc/>
        public int Count => _items.Count;

        /// <inheritdoc/>
        public bool IsFixedSize => false;

        /// <inheritdoc/>
        public bool IsReadOnly => true;

        /// <inheritdoc/>
        public bool IsSynchronized => false;

        /// <inheritdoc/>
        public object SyncRoot => this;

        /// <inheritdoc/>
        public object? this[int index]
        {
            get => _items[index];
            set => _items[index] = (T)value!;
        }

        /// <inheritdoc/>
        public int Add(object? value)
        {
            _items.Add((T)value!);
            return 0;
        }

        /// <inheritdoc/>
        public void Clear() => _items.Clear();

        /// <inheritdoc/>
        public bool Contains(object? value) => value is T item && _items.Contains(item);

        /// <inheritdoc/>
        public int IndexOf(object? value) => value is T item ? _items.IndexOf(item) : -1;

        /// <inheritdoc/>
        public void Insert(int index, object? value) => _items.Insert(index, (T)value!);

        /// <inheritdoc/>
        public void Remove(object? value)
        {
            if (value is not T item)
            {
                return;
            }

            _ = _items.Remove(item);
        }

        /// <inheritdoc/>
        public void RemoveAt(int index) => _items.RemoveAt(index);

        /// <inheritdoc/>
        public void CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);

        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => ((IEnumerable<T>)this).GetEnumerator();

        /// <inheritdoc/>
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => _items.GetEnumerator();
    }
}
