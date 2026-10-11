// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that item containers are linked to their item and attached to the items host before they are prepared.</summary>
public sealed class ItemContainerPreparationOrderTests
{
    /// <summary>The available measure size.</summary>
    private const double AvailableSize = 100;

    /// <summary>The inherited value set on the items control.</summary>
    private const string InheritedValue = "from the items control";

    /// <summary>The number of items in the initial scenarios.</summary>
    private const int InitialCount = 3;

    /// <summary>The index of the last of the initial items.</summary>
    private const int LastIndex = 2;

    /// <summary>The position used to insert an item in the middle.</summary>
    private const int MiddleIndex = 1;

    /// <summary>Identifies an inherited attached property used to prove the container sees its ancestors.</summary>
    private static readonly DependencyProperty ProbeProperty = DependencyProperty.RegisterAttached(
        "Probe",
        typeof(string),
        typeof(ItemContainerPreparationOrderTests),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Verifies each container sees its owner, index, item, parent and inherited values while it is prepared.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ContainersAreAttachedAndLinkedWhenTheyArePrepared()
    {
        var items = CreateItems();
        items.ItemsSource = new[] { "a", "b", "c" };

        items.Measure(new(AvailableSize, AvailableSize));

        await AssertRecords(items.Prepared, items, ["a", "b", "c"], [0, 1, LastIndex]);
    }

    /// <summary>Verifies an item inserted in the middle is prepared with its final index and after it has been attached.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task InsertedContainerIsLinkedAtItsIndexWhenPrepared()
    {
        var items = CreateItems();
        var source = new ObservableCollection<string> { "a", "b", "c" };
        items.ItemsSource = source;
        items.Measure(new(AvailableSize, AvailableSize));
        items.Prepared.Clear();

        source.Insert(MiddleIndex, "x");
        items.Measure(new(AvailableSize, AvailableSize));

        await AssertRecords(items.Prepared, items, ["x"], [MiddleIndex]);
        await Assert.That(items.ItemContainerGenerator.ItemFromContainer(items.ItemContainerGenerator.ContainerFromIndex(MiddleIndex + 1)!)).IsEqualTo("b");
    }

    /// <summary>Verifies the containers of a replaced items source are prepared in the same state.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ReplacedItemsSourceContainersAreLinkedWhenPrepared()
    {
        var items = CreateItems();
        items.ItemsSource = new[] { "a", "b", "c" };
        items.Measure(new(AvailableSize, AvailableSize));
        items.Prepared.Clear();

        items.ItemsSource = new[] { "p", "q" };
        items.Measure(new(AvailableSize, AvailableSize));

        await AssertRecords(items.Prepared, items, ["p", "q"], [0, 1]);
    }

    /// <summary>Verifies items added to the items collection are prepared in the same state.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task AddedItemsAreLinkedWhenPrepared()
    {
        var items = CreateItems();
        _ = items.Items.Add("a");
        _ = items.Items.Add("b");
        items.Measure(new(AvailableSize, AvailableSize));
        items.Prepared.Clear();

        items.Items.Insert(0, "first");
        items.Measure(new(AvailableSize, AvailableSize));

        await AssertRecords(items.Prepared, items, ["first"], [0]);
    }

    /// <summary>Verifies the list box prepares its containers in the same state.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ListBoxContainersAreLinkedWhenPrepared()
    {
        var list = new RecordingListBox { ItemTemplate = new() { Factory = static _ => new Border() } };
        list.SetValue(ProbeProperty, InheritedValue);
        list.ItemsSource = new[] { "a", "b", "c" };

        list.Measure(new(AvailableSize, AvailableSize));

        await AssertRecords(list.Prepared, list, ["a", "b", "c"], [0, 1, LastIndex]);
    }

    /// <summary>Verifies clearing still reports the item and keeps the item context until the hook has run.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ClearedContainerStillSeesItsItem()
    {
        var items = CreateItems();
        var source = new ObservableCollection<string> { "a", "b", "c" };
        items.ItemsSource = source;
        items.Measure(new(AvailableSize, AvailableSize));

        source.RemoveAt(MiddleIndex);

        await Assert.That(items.Cleared.Count).IsEqualTo(1);
        await Assert.That(items.Cleared[0].Item).IsEqualTo("b");
        await Assert.That(items.Cleared[0].DataContext).IsEqualTo("b");
    }

    /// <summary>Creates a recording items control with an inherited value.</summary>
    /// <returns>The items control.</returns>
    private static RecordingItems CreateItems()
    {
        var items = new RecordingItems { ItemTemplate = new() { Factory = static _ => new Border() } };
        items.SetValue(ProbeProperty, InheritedValue);
        return items;
    }

    /// <summary>Asserts the preparation records.</summary>
    /// <param name="records">The records.</param>
    /// <param name="owner">The expected items control.</param>
    /// <param name="expectedItems">The expected items in preparation order.</param>
    /// <param name="expectedIndexes">The expected indexes in preparation order.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertRecords(List<PrepareRecord> records, ItemsControl owner, string[] expectedItems, int[] expectedIndexes)
    {
        await Assert.That(records.Count).IsEqualTo(expectedItems.Length);
        for (var index = 0; index < records.Count; index++)
        {
            var record = records[index];
            await Assert.That(record.Owner).IsSameReferenceAs(owner);
            await Assert.That(record.Index).IsEqualTo(expectedIndexes[index]);
            await Assert.That(record.GeneratorItem).IsEqualTo(expectedItems[index]);
            await Assert.That(record.Item).IsEqualTo(expectedItems[index]);
            await Assert.That(record.HasVisualParent).IsTrue();
            await Assert.That(record.Inherited).IsEqualTo(InheritedValue);
        }
    }

    /// <summary>Captures the observable state of a container.</summary>
    /// <param name="owner">The items control.</param>
    /// <param name="element">The container.</param>
    /// <param name="item">The item.</param>
    /// <returns>The record.</returns>
    private static PrepareRecord Record(ItemsControl owner, DependencyObject element, object item) => new(
        item,
        ItemsControl.ItemsControlFromItemContainer(element),
        owner.ItemContainerGenerator.IndexFromContainer(element),
        owner.ItemContainerGenerator.ItemFromContainer(element),
        element is Visual visual && VisualTreeHelper.GetParent(visual) is not null,
        element.GetValue(ProbeProperty));

    /// <summary>Records the state of containers while they are prepared.</summary>
    private sealed class RecordingItems : ItemsControl
    {
        /// <summary>Gets the preparation records.</summary>
        internal List<PrepareRecord> Prepared { get; } = [];

        /// <summary>Gets the clearing records.</summary>
        internal List<ClearRecord> Cleared { get; } = [];

        /// <inheritdoc/>
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            Prepared.Add(Record(this, element, item));
            base.PrepareContainerForItemOverride(element, item);
        }

        /// <inheritdoc/>
        protected override void ClearContainerForItemOverride(DependencyObject element, object item)
        {
            Cleared.Add(new(item, (element as FrameworkElement)?.DataContext));
            base.ClearContainerForItemOverride(element, item);
        }
    }

    /// <summary>Records the state of list box containers while they are prepared.</summary>
    private sealed class RecordingListBox : ListBox
    {
        /// <summary>Gets the preparation records.</summary>
        internal List<PrepareRecord> Prepared { get; } = [];

        /// <inheritdoc/>
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            Prepared.Add(Record(this, element, item));
            base.PrepareContainerForItemOverride(element, item);
        }
    }

    /// <summary>The state of a container observed while it is prepared.</summary>
    /// <param name="Item">The item passed to the hook.</param>
    /// <param name="Owner">The items control found from the container.</param>
    /// <param name="Index">The index reported by the generator.</param>
    /// <param name="GeneratorItem">The item reported by the generator.</param>
    /// <param name="HasVisualParent">Whether the container has a visual parent.</param>
    /// <param name="Inherited">The inherited value seen by the container.</param>
    private sealed record PrepareRecord(object Item, ItemsControl? Owner, int Index, object? GeneratorItem, bool HasVisualParent, object? Inherited);

    /// <summary>The state of a container observed while it is cleared.</summary>
    /// <param name="Item">The item passed to the hook.</param>
    /// <param name="DataContext">The data context of the container.</param>
    private sealed record ClearRecord(object Item, object? DataContext);
}
