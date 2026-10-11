// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the view over <see cref="IBindingList"/> sources.</summary>
public sealed class BindingListCollectionViewTests
{
    /// <summary>The row count of the source list.</summary>
    private const int Three = 3;

    /// <summary>The count after one addition.</summary>
    private const int Four = 4;

    /// <summary>The group count and a middle index.</summary>
    private const int Two = 2;

    /// <summary>Verifies the source creates the binding-list view and reports its capabilities.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SourceCreatesBindingListView()
    {
        var view = CollectionViewSource.GetDefaultView(CreateList());
        await Assert.That(view).IsTypeOf<BindingListCollectionView>();
        var typed = (BindingListCollectionView)view;
        await Assert.That(typed.CanSort).IsTrue();
        await Assert.That(typed.CanFilter).IsFalse();
        await Assert.That(typed.CanCustomFilter).IsFalse();
        await Assert.That(typed.CanGroup).IsTrue();
        await Assert.That(typed.CanChangeLiveGrouping).IsTrue();
        await Assert.That(typed.IsLiveSorting).IsNull();
        await Assert.That(() => typed.IsLiveSorting = true).Throws<InvalidOperationException>();
        await Assert.That(() => typed.CustomFilter = "x").Throws<NotSupportedException>();
    }

    /// <summary>Verifies sorting is delegated to the list and list changes refresh the view.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SortsAndTracksListChanges()
    {
        var list = CreateList();
        var view = new BindingListCollectionView(list);
        await Assert.That(view.Count).IsEqualTo(Three);

        view.SortDescriptions.Add(new(nameof(Row.Name), ListSortDirection.Ascending));
        await Assert.That(((Row)view.GetItemAt(0)).Name).IsEqualTo("a");
        await Assert.That(((Row)view.GetItemAt(Two)).Name).IsEqualTo("c");
        await Assert.That(() => view.SortDescriptions.Add(new(nameof(Row.Name), ListSortDirection.Descending))).Throws<NotSupportedException>();

        list.Add(new() { Name = "b2" });
        await Assert.That(view.Count).IsEqualTo(Four);
        await Assert.That(((Row)view.GetItemAt(Two)).Name).IsEqualTo("b2");
        await Assert.That(view.ItemProperties.Count).IsGreaterThan(0);
    }

    /// <summary>Verifies grouping builds groups over the list items.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task GroupsItems()
    {
        var view = new BindingListCollectionView(CreateList());
        await Assert.That(view.Groups).IsNull();
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Kind)));
        await Assert.That(view.Groups!.Count).IsEqualTo(Two);
        await Assert.That(view.Count).IsEqualTo(Three);
    }

    /// <summary>Verifies add, cancel, commit and remove transactions.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AddsCancelsAndRemoves()
    {
        var list = CreateList();
        var view = new BindingListCollectionView(list);
        await Assert.That(view.CanAddNew).IsTrue();

        var added = (Row)view.AddNew();
        await Assert.That(view.IsAddingNew).IsTrue();
        await Assert.That(view.CurrentAddItem).IsSameReferenceAs(added);
        await Assert.That(view.Count).IsEqualTo(Four);
        view.CancelNew();
        await Assert.That(view.IsAddingNew).IsFalse();
        await Assert.That(view.Count).IsEqualTo(Three);

        _ = view.AddNew();
        view.CommitNew();
        await Assert.That(view.Count).IsEqualTo(Four);

        view.Remove(view.GetItemAt(0));
        await Assert.That(view.Count).IsEqualTo(Three);
        await Assert.That(list.Count).IsEqualTo(Three);
    }

    /// <summary>Verifies that deferred refresh cannot begin during an edit or add transaction.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DeferRefreshRejectsActiveTransactions()
    {
        var view = new BindingListCollectionView(CreateList());
        _ = view.AddNew();
        await Assert.That(() => view.DeferRefresh()).Throws<InvalidOperationException>();
        await Assert.That(view.IsAddingNew).IsTrue();
        view.CancelNew();

        view.EditItem(view.GetItemAt(0));
        await Assert.That(() => view.DeferRefresh()).Throws<InvalidOperationException>();
        await Assert.That(view.IsEditingItem).IsTrue();
        view.CommitEdit();

        using var deferred = view.DeferRefresh();
    }

    /// <summary>Verifies the placeholder is included at the requested position.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task IncludesPlaceholder()
    {
        var view = new BindingListCollectionView(CreateList()) { NewItemPlaceholderPosition = NewItemPlaceholderPosition.AtEnd };
        await Assert.That(view.Count).IsEqualTo(Four);
        await Assert.That(view.GetItemAt(Three)).IsSameReferenceAs(CollectionView.NewItemPlaceholder);
        view.NewItemPlaceholderPosition = NewItemPlaceholderPosition.None;
        await Assert.That(view.Count).IsEqualTo(Three);
    }

    /// <summary>Creates the source list.</summary>
    /// <returns>A list of three rows.</returns>
    private static SortableList CreateList() =>
    [
        new() { Name = "c", Kind = "x" },
        new() { Name = "a", Kind = "y" },
        new() { Name = "b", Kind = "x" },
    ];

    /// <summary>Represents a list row.</summary>
    public sealed class Row
    {
        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the kind.</summary>
        public string Kind { get; set; } = string.Empty;
    }

    /// <summary>A binding list that sorts by the Name property.</summary>
    public sealed class SortableList : BindingList<Row>
    {
        /// <inheritdoc/>
        protected override bool SupportsSortingCore => true;

        /// <inheritdoc/>
        protected override bool IsSortedCore => false;

        /// <inheritdoc/>
        protected override void ApplySortCore(PropertyDescriptor prop, ListSortDirection direction)
        {
            var items = new List<Row>(Items);
            items.Sort((x, y) => direction == ListSortDirection.Ascending
                ? string.CompareOrdinal(x.Name, y.Name)
                : string.CompareOrdinal(y.Name, x.Name));
            for (var i = 0; i < items.Count; i++)
            {
                Items[i] = items[i];
            }
        }
    }
}
