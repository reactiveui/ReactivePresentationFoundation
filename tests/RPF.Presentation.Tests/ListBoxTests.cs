// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies list selection, physical input, and retained item containers.</summary>
[NotInParallel]
public sealed class ListBoxTests
{
    /// <summary>The index of the third visible slot.</summary>
    private const int ThirdSlotIndex = 2;

    /// <summary>The number of items in a selected pair.</summary>
    private const int SelectedPairCount = 2;

    /// <summary>The number of items in the default list.</summary>
    private const int DefaultItemCount = 3;

    /// <summary>The number of selection changes across three gestures.</summary>
    private const int ThreeGestureCount = 3;

    /// <summary>The number of transitions when a callback clears a new selection.</summary>
    private const int ReentrantTransitionCount = 2;

    /// <summary>The available width and height used for layout.</summary>
    private const double AvailableSize = 200;

    /// <summary>The first item's displayed text.</summary>
    private const string FirstItemText = "first";

    /// <summary>The second item's displayed text.</summary>
    private const string SecondItemText = "second";

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement for generated item layout.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new ListTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The read-only dependency property exposes the same live list before its CLR getter is read.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectedItemsDependencyPropertyIsInitializedAndRemainsLive()
    {
        var list = new ListBox();
        var initialValue = list.GetValue(ListBox.SelectedItemsProperty);
        var selectedItems = list.SelectedItems;
        _ = list.Items.Add(FirstItemText);
        list.SelectedIndex = 0;
        var countAfterSelection = selectedItems.Count;
        list.UnselectAll();
        await Assert.That(initialValue).IsSameReferenceAs(selectedItems);
        await Assert.That(list.GetValue(ListBox.SelectedItemsProperty)).IsSameReferenceAs(selectedItems);
        await Assert.That(countAfterSelection).IsEqualTo(1);
        await Assert.That(selectedItems.Count).IsEqualTo(0);
    }

    /// <summary>A throwing item cleanup event propagates after selection and occurrence state are reconciled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingUnselectedHandlerDoesNotLeaveSelectionOrOccurrencesStale()
    {
        var item = new ListBoxItem { Content = FirstItemText, IsSelected = true };
        var list = new ListBox();
        _ = list.Items.Add(item);
        Layout(list);
        item.Unselected += static (_, _) => throw new InvalidOperationException("Item cleanup callback failed.");
        await Assert.That(() => list.Items.RemoveAt(0)).Throws<InvalidOperationException>();
        var indexAfterFailure = list.SelectedIndex;
        var countAfterFailure = list.SelectedItems.Count;
        var replacement = new ListBoxItem { Content = SecondItemText };
        _ = list.Items.Add(replacement);
        Layout(list);
        replacement.IsSelected = true;
        await Assert.That(indexAfterFailure).IsEqualTo(-1);
        await Assert.That(countAfterFailure).IsEqualTo(0);
        await Assert.That(item.IsSelected).IsFalse();
        await Assert.That(item.VisualParent).IsNull();
        await Assert.That(list.SelectedIndex).IsEqualTo(0);
        await Assert.That(list.SelectedItems.Count).IsEqualTo(1);
        await Assert.That(list.SelectedItem).IsSameReferenceAs(replacement);
        await Assert.That(ContainerAt(list, 0)).IsSameReferenceAs(replacement);
    }

    /// <summary>Cleanup before first layout reconciles selection despite a throwing explicit item callback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnrealizedThrowingUnselectedHandlerDoesNotLeaveSelectionOrOccurrencesStale()
    {
        var item = new ListBoxItem { Content = FirstItemText, IsSelected = true };
        var list = new ListBox();
        _ = list.Items.Add(item);
        item.Unselected += static (_, _) => throw new InvalidOperationException("Unrealized item cleanup failed.");
        await Assert.That(() => list.Items.RemoveAt(0)).Throws<InvalidOperationException>();
        var indexAfterFailure = list.SelectedIndex;
        var countAfterFailure = list.SelectedItems.Count;
        var replacement = new ListBoxItem { Content = SecondItemText };
        _ = list.Items.Add(replacement);
        replacement.IsSelected = true;
        await Assert.That(indexAfterFailure).IsEqualTo(-1);
        await Assert.That(countAfterFailure).IsEqualTo(0);
        await Assert.That(item.IsSelected).IsFalse();
        await Assert.That(list.Items.Count).IsEqualTo(1);
        await Assert.That(list.SelectedIndex).IsEqualTo(0);
        await Assert.That(list.SelectedItems.Count).IsEqualTo(1);
        await Assert.That(list.SelectedItem).IsSameReferenceAs(replacement);
        await Assert.That(list.SelectedItems[0]).IsSameReferenceAs(replacement);
        await Assert.That(list.VisualChildren[0].VisualChildren.Count).IsEqualTo(0);
    }

    /// <summary>Replacing an item with the same reference preserves occurrence selection and container identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SameReferenceReplacementPreservesSelectionAndContainerWithoutEvent()
    {
        var item = new object();
        var list = new ListBox();
        _ = list.Items.Add(item);
        Layout(list);
        list.SelectedIndex = 0;
        var container = ContainerAt(list, 0);
        var events = 0;
        list.SelectionChanged += (_, _) => events++;
        list.Items[0] = item;
        Layout(list);
        await Assert.That(events).IsEqualTo(0);
        await Assert.That(list.SelectedIndex).IsEqualTo(0);
        await Assert.That(list.SelectedItems.Count).IsEqualTo(1);
        await Assert.That(list.SelectedItem).IsSameReferenceAs(item);
        await Assert.That(ContainerAt(list, 0)).IsSameReferenceAs(container);
        await Assert.That(container.IsSelected).IsTrue();
    }

    /// <summary>Selection publishes coherent inherited properties and container state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectedItemAssignmentPublishesOneConsistentEvent()
    {
        var list = CreateList();
        var events = 0;
        var indexDuringEvent = -1;
        object? itemDuringEvent = null;
        object? valueDuringEvent = null;
        var selectedCountDuringEvent = 0;
        var containerSelectedDuringEvent = false;
        list.SelectionChanged += (_, _) =>
        {
            events++;
            indexDuringEvent = list.SelectedIndex;
            itemDuringEvent = list.SelectedItem;
            valueDuringEvent = list.SelectedValue;
            selectedCountDuringEvent = list.SelectedItems.Count;
            containerSelectedDuringEvent = ContainerAt(list, 1).IsSelected;
        };
        list.SelectedItem = SecondItemText;
        await Assert.That(events).IsEqualTo(1);
        await Assert.That(indexDuringEvent).IsEqualTo(1);
        await Assert.That(itemDuringEvent).IsEqualTo(SecondItemText);
        await Assert.That(valueDuringEvent).IsEqualTo(SecondItemText);
        await Assert.That(selectedCountDuringEvent).IsEqualTo(1);
        await Assert.That(containerSelectedDuringEvent).IsTrue();
    }

    /// <summary>Keyboard changes keep a default two-way binding attached.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyboardSelectionPreservesTwoWayBinding()
    {
        var source = CreateList();
        var target = CreateList();
        using var expression = target.SetBinding(Selector.SelectedIndexProperty, new Binding(nameof(Selector.SelectedIndex)) { Source = source });
        PressKey(target, System.Windows.Input.Key.End);
        var sourceAfterEnd = source.SelectedIndex;
        source.SelectedIndex = 0;
        await Assert.That(sourceAfterEnd).IsEqualTo(ThirdSlotIndex);
        await Assert.That(target.SelectedIndex).IsEqualTo(0);
        await Assert.That(ContainerAt(target, 0).IsSelected).IsTrue();
        await Assert.That(ContainerAt(target, ThirdSlotIndex).IsSelected).IsFalse();
    }

    /// <summary>Single mode handles pointer selection and skips disabled keyboard targets.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PointerAndKeyboardSkipDisabledItems()
    {
        var list = CreateList();
        ContainerAt(list, 1).IsEnabled = false;
        SetModifiers(list, System.Windows.Input.ModifierKeys.None);
        ContainerAt(list, 0).DispatchPointerPressed(new());
        var afterPointer = list.SelectedIndex;
        PressKey(list, System.Windows.Input.Key.Down);
        var afterDown = list.SelectedIndex;
        ContainerAt(list, 1).DispatchPointerPressed(new());
        list.IsEnabled = false;
        PressKey(list, System.Windows.Input.Key.Home);
        ContainerAt(list, 0).DispatchPointerPressed(new());
        await Assert.That(afterPointer).IsEqualTo(0);
        await Assert.That(afterDown).IsEqualTo(ThirdSlotIndex);
        await Assert.That(list.SelectedIndex).IsEqualTo(ThirdSlotIndex);
    }

    /// <summary>Multiple mode toggles item membership and raises one list event per gesture.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MultiplePointerSelectionTogglesWithoutReplacingOtherItems()
    {
        var list = CreateList(SelectionMode.Multiple);
        var changes = new List<SelectionChangedEventArgs>();
        list.SelectionChanged += (_, e) => changes.Add(e);
        SetModifiers(list, System.Windows.Input.ModifierKeys.None);
        ContainerAt(list, 0).DispatchPointerPressed(new());
        ContainerAt(list, ThirdSlotIndex).DispatchPointerPressed(new());
        var countAfterAdding = list.SelectedItems.Count;
        ContainerAt(list, 0).DispatchPointerPressed(new());
        await Assert.That(countAfterAdding).IsEqualTo(SelectedPairCount);
        await Assert.That(list.SelectedItems.Count).IsEqualTo(1);
        await Assert.That(list.SelectedIndex).IsEqualTo(ThirdSlotIndex);
        await Assert.That(changes.Count).IsEqualTo(ThreeGestureCount);
        await Assert.That(changes[2].RemovedItems[0]).IsEqualTo(FirstItemText);
        await Assert.That(changes[2].AddedItems.Count).IsEqualTo(0);
    }

    /// <summary>Extended mode supports ranges, Control toggling, and Control-only focus movement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExtendedKeyboardUsesAnchorAndModifiers()
    {
        var list = CreateList(SelectionMode.Extended);
        PressKey(list, System.Windows.Input.Key.Home);
        PressKey(list, System.Windows.Input.Key.End, System.Windows.Input.ModifierKeys.Shift);
        var rangeCount = list.SelectedItems.Count;
        PressKey(list, System.Windows.Input.Key.Home, System.Windows.Input.ModifierKeys.Control);
        var countAfterFocus = list.SelectedItems.Count;
        PressKey(list, System.Windows.Input.Key.Space, System.Windows.Input.ModifierKeys.Control);
        await Assert.That(rangeCount).IsEqualTo(DefaultItemCount);
        await Assert.That(countAfterFocus).IsEqualTo(DefaultItemCount);
        await Assert.That(list.SelectedItems.Count).IsEqualTo(SelectedPairCount);
        await Assert.That(ContainerAt(list, 0).IsSelected).IsFalse();
        await Assert.That(ContainerAt(list, 1).IsSelected).IsTrue();
        await Assert.That(ContainerAt(list, ThirdSlotIndex).IsSelected).IsTrue();
    }

    /// <summary>Collection resets preserve selected objects and publish removals once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceMutationRetainsContainersAndMultipleSelection()
    {
        var first = new object();
        var second = new object();
        var third = new object();
        var source = new ObservableCollection<object> { first, second, third };
        var list = new ListBox { SelectionMode = SelectionMode.Multiple, ItemsSource = source };
        Layout(list);
        var secondContainer = ContainerAt(list, 1);
        var thirdContainer = ContainerAt(list, ThirdSlotIndex);
        _ = list.SelectedItems.Add(second);
        _ = list.SelectedItems.Add(third);
        var events = 0;
        list.SelectionChanged += (_, _) => events++;
        source.Insert(0, new());
        Layout(list);
        var eventsAfterInsert = events;
        var shiftedIndex = list.SelectedIndex;
        var retainedSecond = ReferenceEquals(secondContainer, ContainerAt(list, ThirdSlotIndex));
        _ = source.Remove(second);
        Layout(list);
        await Assert.That(eventsAfterInsert).IsEqualTo(0);
        await Assert.That(shiftedIndex).IsEqualTo(ThirdSlotIndex);
        await Assert.That(retainedSecond).IsTrue();
        await Assert.That(events).IsEqualTo(1);
        await Assert.That(list.SelectedItems.Count).IsEqualTo(1);
        await Assert.That(list.SelectedItem).IsSameReferenceAs(third);
        await Assert.That(ContainerAt(list, ThirdSlotIndex)).IsSameReferenceAs(thirdContainer);
        await Assert.That(secondContainer.Content?.ToString()).IsEqualTo("{DisconnectedItem}");
        await Assert.That(secondContainer.DataContext?.ToString()).IsEqualTo("{DisconnectedItem}");
        await Assert.That(secondContainer.IsSelected).IsFalse();
    }

    /// <summary>Explicit items preserve content and context while direct item selection updates the owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitContainersKeepContextAndSynchronizeSelection()
    {
        var context = new object();
        var first = new ListBoxItem { Content = FirstItemText, DataContext = context, IsSelected = true };
        var second = new ListBoxItem { Content = SecondItemText };
        var list = new ListBox();
        _ = list.Items.Add(first);
        _ = list.Items.Add(second);
        Layout(list);
        var initiallySelected = list.SelectedItem;
        second.IsSelected = true;
        var selectedAfterDirectChange = list.SelectedItem;
        list.Items.Remove(first);
        await Assert.That(initiallySelected).IsSameReferenceAs(first);
        await Assert.That(selectedAfterDirectChange).IsSameReferenceAs(second);
        await Assert.That(first.IsSelected).IsFalse();
        await Assert.That(first.Content).IsEqualTo(FirstItemText);
        await Assert.That(first.DataContext).IsSameReferenceAs(context);
        await Assert.That(list.SelectedIndex).IsEqualTo(0);
    }

    /// <summary>Generated data containers receive the item template and data context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedContainersApplyAndRefreshItemTemplates()
    {
        var data = new object();
        var list = new ListBox { ItemTemplate = new() { Factory = item => new TextBlock { Text = ReferenceEquals(item, data) ? "templated" : "wrong" } } };
        _ = list.Items.Add(data);
        Layout(list);
        var container = ContainerAt(list, 0);
        var firstText = ThemeTemplateTree.FindDescendant<TextBlock>(container)!.Text;
        list.ItemTemplate = new() { Factory = static _ => new TextBlock { Text = "updated" } };
        Layout(list);
        await Assert.That(container.Content).IsSameReferenceAs(data);
        await Assert.That(container.DataContext).IsSameReferenceAs(data);
        await Assert.That(firstText).IsEqualTo("templated");
        await Assert.That(ContainerAt(list, 0)).IsSameReferenceAs(container);
        await Assert.That(ThemeTemplateTree.FindDescendant<TextBlock>(container)!.Text).IsEqualTo("updated");
    }

    /// <summary>SelectAll and mode changes publish one coherent batch each.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectAllAndSingleModeCoercionPublishBatchEvents()
    {
        var list = CreateList(SelectionMode.Extended);
        var changes = new List<SelectionChangedEventArgs>();
        list.SelectionChanged += (_, e) => changes.Add(e);
        list.SelectAll();
        var afterSelectAll = list.SelectedItems.Count;
        list.SelectionMode = SelectionMode.Single;
        var afterSingle = list.SelectedItems.Count;
        list.UnselectAll();
        await Assert.That(afterSelectAll).IsEqualTo(DefaultItemCount);
        await Assert.That(afterSingle).IsEqualTo(1);
        await Assert.That(list.SelectedIndex).IsEqualTo(-1);
        await Assert.That(changes.Count).IsEqualTo(ThreeGestureCount);
        await Assert.That(changes[0].AddedItems.Count).IsEqualTo(DefaultItemCount);
        await Assert.That(changes[1].RemovedItems.Count).IsEqualTo(SelectedPairCount);
        await Assert.That(changes[2].RemovedItems.Count).IsEqualTo(1);
    }

    /// <summary>A null item can be selected and later removed without losing occurrence state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullAndRepeatedDataItemsHaveDistinctGeneratedContainers()
    {
        var item = new object();
        var list = new ListBox { SelectionMode = SelectionMode.Multiple };
        _ = list.Items.Add(null);
        _ = list.Items.Add(item);
        _ = list.Items.Add(item);
        Layout(list);
        _ = list.SelectedItems.Add(null);
        _ = list.SelectedItems.Add(item);
        _ = list.SelectedItems.Add(item);
        var selectedCount = list.SelectedItems.Count;
        var nullSelected = ContainerAt(list, 0).IsSelected;
        var distinctContainers = !ReferenceEquals(ContainerAt(list, 1), ContainerAt(list, ThirdSlotIndex));
        list.Items.RemoveAt(0);
        await Assert.That(selectedCount).IsEqualTo(DefaultItemCount);
        await Assert.That(nullSelected).IsTrue();
        await Assert.That(distinctContainers).IsTrue();
        await Assert.That(list.SelectedItems.Count).IsEqualTo(SelectedPairCount);
        await Assert.That(list.SelectedIndex).IsEqualTo(0);
    }

    /// <summary>Local changes retain exact duplicate occurrences instead of matching the first equal item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateOccurrenceRemovalKeepsOrRemovesTheSelectedOccurrence()
    {
        var item = new object();
        var preserved = new ListBox();
        _ = preserved.Items.Add(item);
        _ = preserved.Items.Add(item);
        Layout(preserved);
        preserved.SelectedIndex = 1;
        _ = preserved.Items.Add("appended");
        var indexAfterAppend = preserved.SelectedIndex;
        preserved.Items.RemoveAt(0);
        Layout(preserved);
        var removed = new ListBox();
        _ = removed.Items.Add(item);
        _ = removed.Items.Add(item);
        Layout(removed);
        removed.SelectedIndex = 1;
        removed.Items.RemoveAt(1);
        Layout(removed);
        await Assert.That(indexAfterAppend).IsEqualTo(1);
        await Assert.That(preserved.SelectedIndex).IsEqualTo(0);
        await Assert.That(ContainerAt(preserved, 0).IsSelected).IsTrue();
        await Assert.That(removed.SelectedIndex).IsEqualTo(-1);
        await Assert.That(ContainerAt(removed, 0).IsSelected).IsFalse();
    }

    /// <summary>Item callbacks may clear selection after a coherent selection event.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ItemSelectedHandlerCanClearSelectionWithoutStaleListEvents()
    {
        var list = CreateList();
        var indices = new List<int>();
        var counts = new List<int>();
        list.SelectionChanged += (_, _) =>
        {
            indices.Add(list.SelectedIndex);
            counts.Add(list.SelectedItems.Count);
        };
        ContainerAt(list, 0).Selected += (_, _) => list.UnselectAll();
        list.SelectedIndex = 0;
        await Assert.That(list.SelectedIndex).IsEqualTo(-1);
        await Assert.That(list.SelectedItems.Count).IsEqualTo(0);
        await Assert.That(ContainerAt(list, 0).IsSelected).IsFalse();
        await Assert.That(indices.Count).IsEqualTo(ReentrantTransitionCount);
        await Assert.That(indices[0]).IsEqualTo(0);
        await Assert.That(indices[1]).IsEqualTo(-1);
        await Assert.That(counts[0]).IsEqualTo(1);
        await Assert.That(counts[1]).IsEqualTo(0);
    }

    /// <summary>Attached selection and early explicit item changes use the same selection property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachedSelectionAndUnrealizedExplicitSelectionUpdateTheOwner()
    {
        var item = new ListBoxItem { Content = "explicit" };
        var list = new ListBox();
        _ = list.Items.Add(item);
        Selector.SetIsSelected(item, true);
        var beforeLayout = list.SelectedIndex;
        Layout(list);
        list.Items.Remove(item);
        item.IsSelected = true;
        await Assert.That(beforeLayout).IsEqualTo(0);
        await Assert.That(Selector.GetIsSelected(item)).IsTrue();
        await Assert.That(list.SelectedIndex).IsEqualTo(-1);
    }

    /// <summary>A user control template is measured and replaces the visible default item host.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UserControlTemplateReplacesDefaultHostAndCanBeRemoved()
    {
        var root = new TextBlock { Text = "custom list template" };
        var list = CreateList();
        var host = (UIElement)VisualTreeHelper.GetParent(ContainerAt(list, 0))!;
        list.Template = new() { Factory = _ => root };
        Layout(list);
        var hostVisibility = host.Visibility;
        var rootWidth = root.RenderSize.Width;
        list.Template = null;
        Layout(list);
        await Assert.That(hostVisibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(rootWidth).IsGreaterThan(0);
        await Assert.That(root.VisualParent).IsNull();
        await Assert.That(list.VisualChildren.Count).IsEqualTo(1);
        await Assert.That(list.VisualChildren[0]).IsSameReferenceAs(host);
        await Assert.That(host.Visibility).IsEqualTo(Visibility.Visible);
    }

    /// <summary>Creates a measured list with three distinguishable text items.</summary>
    /// <param name="mode">The requested selection mode.</param>
    /// <returns>The prepared list.</returns>
    private static ListBox CreateList(SelectionMode mode = SelectionMode.Single)
    {
        var list = new ListBox { SelectionMode = mode };
        _ = list.Items.Add(FirstItemText);
        _ = list.Items.Add(SecondItemText);
        _ = list.Items.Add("third");
        Layout(list);
        return list;
    }

    /// <summary>Measures and arranges item containers.</summary>
    /// <param name="list">The list to lay out.</param>
    private static void Layout(ListBox list)
    {
        list.Measure(new(AvailableSize, AvailableSize));
        list.Arrange(new(0, 0, AvailableSize, AvailableSize));
        list.UpdateLayout();
    }

    /// <summary>Obtains a generated or explicit item container.</summary>
    /// <param name="list">The list.</param>
    /// <param name="index">The item index.</param>
    /// <returns>The item container.</returns>
    private static ListBoxItem ContainerAt(ListBox list, int index) => (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(index)!;

    /// <summary>Delivers a physical key gesture.</summary>
    /// <param name="list">The list.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    private static void PressKey(ListBox list, System.Windows.Input.Key key, System.Windows.Input.ModifierKeys modifiers = System.Windows.Input.ModifierKeys.None) =>
        list.RaiseEvent(new System.Windows.Input.KeyEventArgs(key, modifiers) { RoutedEvent = UIElement.KeyDownEvent });

    /// <summary>Updates physical modifier state without a selection gesture.</summary>
    /// <param name="list">The list.</param>
    /// <param name="modifiers">The held modifiers.</param>
    private static void SetModifiers(ListBox list, System.Windows.Input.ModifierKeys modifiers) =>
        list.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Space, modifiers) { RoutedEvent = UIElement.KeyUpEvent });

    /// <summary>Provides deterministic dimensions for selection and container layout tests.</summary>
    private sealed class ListTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
