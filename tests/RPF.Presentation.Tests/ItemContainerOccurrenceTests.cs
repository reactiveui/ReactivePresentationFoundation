// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Verifies generated containers follow exact source occurrences across collection changes.</summary>
[NotInParallel]
public sealed class ItemContainerOccurrenceTests
{
    /// <summary>The available layout extent.</summary>
    private const double Extent = 200;

    /// <summary>The third occurrence position.</summary>
    private const int ThirdIndex = 2;

    /// <summary>The fourth occurrence position.</summary>
    private const int FourthIndex = 3;

    /// <summary>The expected pair of containers.</summary>
    private const int PairCount = 2;

    /// <summary>The common value of distinct, equal data objects.</summary>
    private const string EqualValue = "equal";

    /// <summary>The disconnected generated-context marker.</summary>
    private const string DisconnectedMarker = "{DisconnectedItem}";

    /// <summary>Stores the previous global text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Provides deterministic measurement for list and tab fallback text.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new TestTextMeasurer();
    }

    /// <summary>Restores the global text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Removing the second repeated source item clears only its selected container.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemovingSecondRepeatedListItemPreservesFirstContainerAndSelection()
    {
        var item = new object();
        var source = new ObservableCollection<object> { item, item };
        var list = new ListBox { ItemsSource = source, SelectedIndex = 0 };
        Layout(list);
        var first = (ListBoxItem)ContainerAt(list, 0);
        var second = (ListBoxItem)ContainerAt(list, 1);

        source.RemoveAt(1);
        var removedParent = second.VisualParent;
        Layout(list);

        await Assert.That(ContainerAt(list, 0)).IsSameReferenceAs(first);
        await Assert.That(first.DataContext).IsSameReferenceAs(item);
        await Assert.That(first.IsSelected).IsTrue();
        await Assert.That(second.IsSelected).IsFalse();
        await Assert.That(removedParent).IsNull();
        await Assert.That(second.DataContext?.ToString()).IsEqualTo(DisconnectedMarker);
        await Assert.That(second.Content).IsSameReferenceAs(second.DataContext);
        await Assert.That(list.SelectedIndex).IsEqualTo(0);
    }

    /// <summary>Moving a repeated tab occurrence carries its precise container and selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MovingRepeatedTabOccurrencePreservesExactContainer()
    {
        var item = new object();
        var source = new ObservableCollection<object> { item, item };
        var tabs = new TabControl { ItemsSource = source, SelectedIndex = 1 };
        Layout(tabs);
        var first = (TabItem)ContainerAt(tabs, 0);
        var second = (TabItem)ContainerAt(tabs, 1);

        source.Move(1, 0);
        Layout(tabs);

        await Assert.That(ContainerAt(tabs, 0)).IsSameReferenceAs(second);
        await Assert.That(ContainerAt(tabs, 1)).IsSameReferenceAs(first);
        await Assert.That(tabs.SelectedIndex).IsEqualTo(0);
        await Assert.That(second.IsSelected).IsTrue();
        await Assert.That(first.IsSelected).IsFalse();
        await Assert.That(second.DataContext).IsSameReferenceAs(item);
    }

    /// <summary>Local insertions and removals keep realized occurrence positions before another measure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LocalChangesBeforeMeasureRetainOnlyTheSurvivingOccurrence()
    {
        var item = new object();
        var other = new object();
        var items = CreateItemsControl();
        _ = items.Items.Add(item);
        _ = items.Items.Add(item);
        Layout(items);
        var first = ContainerAt(items, 0);
        var second = ContainerAt(items, 1);

        items.Items.Insert(0, item);
        items.Items.RemoveAt(ThirdIndex);
        items.Items.Insert(1, other);
        items.Items.Move(ThirdIndex, 0);
        items.Items.RemoveAt(1);
        var removedParent = second.VisualParent;
        Layout(items);

        await Assert.That(ContainerAt(items, 0)).IsSameReferenceAs(first);
        await Assert.That(ContainerAt(items, 1).DataContext).IsSameReferenceAs(other);
        await Assert.That(first.DataContext).IsSameReferenceAs(item);
        await Assert.That(removedParent).IsNull();
        await Assert.That(second.DataContext?.ToString()).IsEqualTo(DisconnectedMarker);
        await Assert.That(items.VisualChildren[0].VisualChildren.Count).IsEqualTo(PairCount);
    }

    /// <summary>Several external moves and removal before layout preserve the surviving repeated occurrence.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceChangesBeforeMeasureTrackMovedRepeatedOccurrences()
    {
        var item = new object();
        var other = new object();
        var source = new ObservableCollection<object> { item, other, item };
        var items = CreateItemsControl();
        items.ItemsSource = source;
        Layout(items);
        var first = ContainerAt(items, 0);
        var middle = ContainerAt(items, 1);
        var last = ContainerAt(items, ThirdIndex);

        source.Move(ThirdIndex, 0);
        source.Move(1, ThirdIndex);
        source.RemoveAt(0);
        var removedParent = last.VisualParent;
        Layout(items);

        await Assert.That(ContainerAt(items, 0)).IsSameReferenceAs(middle);
        await Assert.That(ContainerAt(items, 1)).IsSameReferenceAs(first);
        await Assert.That(removedParent).IsNull();
        await Assert.That(last.DataContext?.ToString()).IsEqualTo(DisconnectedMarker);
    }

    /// <summary>Replacing an equal-valued instance clears its container while preserving the other instance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementUsesReferenceIdentityForEqualValues()
    {
        var firstItem = new EqualItem(EqualValue);
        var secondItem = new EqualItem(EqualValue);
        var replacement = new EqualItem(EqualValue);
        var source = new ObservableCollection<object> { firstItem, secondItem };
        var items = CreateItemsControl();
        items.ItemsSource = source;
        Layout(items);
        var first = ContainerAt(items, 0);
        var second = ContainerAt(items, 1);

        source[1] = replacement;
        var removedParent = second.VisualParent;
        Layout(items);

        await Assert.That(firstItem).IsEqualTo(replacement);
        await Assert.That(ContainerAt(items, 0)).IsSameReferenceAs(first);
        await Assert.That(ContainerAt(items, 1)).IsNotSameReferenceAs(second);
        await Assert.That(ContainerAt(items, 1).DataContext).IsSameReferenceAs(replacement);
        await Assert.That(removedParent).IsNull();
        await Assert.That(second.DataContext?.ToString()).IsEqualTo(DisconnectedMarker);
    }

    /// <summary>Null items have distinct occurrence containers and exact positional removal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemovingSecondNullOccurrencePreservesFirstContainer()
    {
        var source = new ObservableCollection<object?> { null, null };
        var items = CreateItemsControl();
        items.ItemsSource = source;
        Layout(items);
        var first = ContainerAt(items, 0);
        var second = ContainerAt(items, 1);

        source.RemoveAt(1);
        Layout(items);

        await Assert.That(ContainerAt(items, 0)).IsSameReferenceAs(first);
        await Assert.That(first.DataContext).IsNull();
        await Assert.That(second.VisualParent).IsNull();
        await Assert.That(second.DataContext?.ToString()).IsEqualTo(DisconnectedMarker);
    }

    /// <summary>Reset maps ambiguous repeated references by their preceding source ordinal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResetDeterministicallyRetainsFirstRepeatedAndNullOccurrences()
    {
        var item = new object();
        var items = CreateItemsControl();
        items.ItemsSource = new object?[] { item, null, item, null };
        Layout(items);
        var first = ContainerAt(items, 0);
        var firstNull = ContainerAt(items, 1);
        var second = ContainerAt(items, ThirdIndex);
        var secondNull = ContainerAt(items, FourthIndex);

        items.ItemsSource = new object?[] { null, item };
        Layout(items);

        await Assert.That(ContainerAt(items, 0)).IsSameReferenceAs(firstNull);
        await Assert.That(ContainerAt(items, 1)).IsSameReferenceAs(first);
        await Assert.That(second.VisualParent).IsNull();
        await Assert.That(secondNull.VisualParent).IsNull();
        await Assert.That(second.DataContext?.ToString()).IsEqualTo(DisconnectedMarker);
        await Assert.That(secondNull.DataContext?.ToString()).IsEqualTo(DisconnectedMarker);
    }

    /// <summary>Reset ordinal mapping includes a repeated occurrence inserted before layout.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResetIncludesUnrealizedOccurrencesInOrdinalMapping()
    {
        var item = new object();
        var items = CreateItemsControl();
        ObservableCollection<object> source = [item, item];
        items.ItemsSource = source;
        Layout(items);
        var first = ContainerAt(items, 0);
        var second = ContainerAt(items, 1);

        source.Insert(0, item);
        items.ItemsSource = new object[] { item, item, item };
        Layout(items);

        await Assert.That(ContainerAt(items, 1)).IsSameReferenceAs(first);
        await Assert.That(ContainerAt(items, ThirdIndex)).IsSameReferenceAs(second);
        await Assert.That(ContainerAt(items, 0)).IsNotSameReferenceAs(first);
        await Assert.That(ContainerAt(items, 0)).IsNotSameReferenceAs(second);
    }

    /// <summary>Unknown source positions fall back to resets while preserving selection and containers.</summary>
    /// <param name="action">The source action with an unknown position.</param>
    /// <param name="expectedIndex">The retained selected item's new position.</param>
    /// <param name="expectedCount">The resulting item count.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(NotifyCollectionChangedAction.Add, ThirdIndex, FourthIndex)]
    [Arguments(NotifyCollectionChangedAction.Remove, 0, 1)]
    [Arguments(NotifyCollectionChangedAction.Replace, 1, PairCount)]
    public async Task UnknownSourcePositionsPreserveListAndTabSelection(NotifyCollectionChangedAction action, int expectedIndex, int expectedCount)
    {
        var firstItem = new object();
        var selectedItem = new object();
        var source = new UnknownIndexSource { firstItem, selectedItem };
        var list = new ListBox { ItemsSource = source, SelectedIndex = 1 };
        var tabs = new TabControl { ItemsSource = source, SelectedIndex = 1 };
        Layout(list);
        Layout(tabs);
        var selectedListContainer = (ListBoxItem)ContainerAt(list, 1);
        var selectedTabContainer = (TabItem)ContainerAt(tabs, 1);

        ApplyUnknownIndexChange(source, action);
        Layout(list);
        Layout(tabs);

        await Assert.That(list.Items.Count).IsEqualTo(expectedCount);
        await Assert.That(tabs.Items.Count).IsEqualTo(expectedCount);
        await Assert.That(list.SelectedIndex).IsEqualTo(expectedIndex);
        await Assert.That(tabs.SelectedIndex).IsEqualTo(expectedIndex);
        await Assert.That(list.SelectedItem).IsSameReferenceAs(selectedItem);
        await Assert.That(tabs.SelectedItem).IsSameReferenceAs(selectedItem);
        await Assert.That(ContainerAt(list, expectedIndex)).IsSameReferenceAs(selectedListContainer);
        await Assert.That(ContainerAt(tabs, expectedIndex)).IsSameReferenceAs(selectedTabContainer);
        await Assert.That(selectedListContainer.IsSelected).IsTrue();
        await Assert.That(selectedTabContainer.IsSelected).IsTrue();
    }

    /// <summary>Source changes from Count callbacks are published as one coherent final snapshot.</summary>
    /// <param name="useTabs">Whether the owner is a tab control rather than a list.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SourceMutationFromCountCallbackKeepsSelectionCoherent(bool useTabs)
    {
        var firstItem = new object();
        var secondItem = new object();
        var source = new ObservableCollection<object>();
        var list = new ListBox();
        var tabs = new TabControl();
        var items = useTabs ? tabs.Items : list.Items;
        FrameworkElement owner = useTabs ? tabs : list;
        if (useTabs)
        {
            tabs.ItemsSource = source;
        }
        else
        {
            list.ItemsSource = source;
        }

        ((INotifyPropertyChanged)items).PropertyChanged += (_, change) =>
        {
            if (change.PropertyName != nameof(items.Count) || source.Count != 1)
            {
                return;
            }

            source.Add(secondItem);
        };

        source.Add(firstItem);
        Layout(owner);
        if (useTabs)
        {
            tabs.SelectedIndex = 1;
        }
        else
        {
            list.SelectedIndex = 1;
        }

        var selectedItem = useTabs ? tabs.SelectedItem : list.SelectedItem;
        await Assert.That(items.Count).IsEqualTo(PairCount);
        await Assert.That(ContainerAt(owner, 0).DataContext).IsSameReferenceAs(firstItem);
        await Assert.That(selectedItem).IsSameReferenceAs(secondItem);
        await Assert.That(Selector.GetIsSelected(ContainerAt(owner, 1))).IsTrue();
    }

    /// <summary>Source mutations during container cleanup are deferred until the current notification completes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceMutationFromUnselectedHandlerReconcilesRemainingListOccurrence()
    {
        var firstItem = new object();
        var secondItem = new object();
        var lastItem = new object();
        var source = new ObservableCollection<object> { firstItem, secondItem, lastItem };
        var list = new ListBox { ItemsSource = source, SelectedIndex = 0 };
        Layout(list);
        var first = (ListBoxItem)ContainerAt(list, 0);
        var second = ContainerAt(list, 1);
        var last = (ListBoxItem)ContainerAt(list, ThirdIndex);
        first.Unselected += (_, _) => source.RemoveAt(0);

        source.RemoveAt(0);
        Layout(list);
        var selectedIndexAfterRemoval = list.SelectedIndex;
        list.SelectedIndex = 0;

        await Assert.That(source.Count).IsEqualTo(1);
        await Assert.That(list.Items.Count).IsEqualTo(1);
        await Assert.That(selectedIndexAfterRemoval).IsEqualTo(-1);
        await Assert.That(ContainerAt(list, 0)).IsSameReferenceAs(last);
        await Assert.That(first.VisualParent).IsNull();
        await Assert.That(second.VisualParent).IsNull();
        await Assert.That(first.DataContext?.ToString()).IsEqualTo(DisconnectedMarker);
        await Assert.That(second.DataContext?.ToString()).IsEqualTo(DisconnectedMarker);
        await Assert.That(list.SelectedItem).IsSameReferenceAs(lastItem);
        await Assert.That(last.IsSelected).IsTrue();
    }

    /// <summary>A source mutation followed by a cleanup error drains pending removal before rethrowing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingUnselectedSourceMutationPublishesFinalEmptySnapshot()
    {
        var first = new ListBoxItem { Content = new Border(), IsSelected = true };
        var second = new ListBoxItem { Content = new Border() };
        var source = new ObservableCollection<object> { first, second };
        var list = new ListBox { ItemsSource = source, SelectedIndex = 0 };
        Layout(list);
        var expected = new InvalidOperationException("Unselected source mutation failed.");
        first.Unselected += (_, _) =>
        {
            source.RemoveAt(0);
            throw expected;
        };
        Exception? observed = null;
        try
        {
            source.RemoveAt(0);
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(source).IsEmpty();
        await Assert.That(list.Items).IsEmpty();
        await Assert.That(list.SelectedItems.Count).IsEqualTo(0);
        await Assert.That(list.SelectedIndex).IsEqualTo(-1);
        await Assert.That(list.SelectedItem).IsNull();
        await Assert.That(first.VisualParent).IsNull();
        await Assert.That(second.VisualParent).IsNull();
        await Assert.That(first.IsSelected).IsFalse();
        await Assert.That(second.IsSelected).IsFalse();
        await Assert.That(list.VisualChildren[0].VisualChildren).IsEmpty();
        var replacement = new ListBoxItem { Content = new Border() };
        source.Add(replacement);
        Layout(list);
        list.SelectedIndex = 0;
        await Assert.That(list.SelectedItem).IsSameReferenceAs(replacement);
        await Assert.That(replacement.IsSelected).IsTrue();
    }

    /// <summary>Applies one source mutation whose notification omits its position.</summary>
    /// <param name="source">The source collection.</param>
    /// <param name="action">The source mutation.</param>
    private static void ApplyUnknownIndexChange(UnknownIndexSource source, NotifyCollectionChangedAction action)
    {
        if (action == NotifyCollectionChangedAction.Add)
        {
            source.Insert(0, new());
            return;
        }

        if (action == NotifyCollectionChangedAction.Remove)
        {
            source.RemoveAt(0);
            return;
        }

        if (action == NotifyCollectionChangedAction.Replace)
        {
            source[0] = new();
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(action));
    }

    /// <summary>Creates an items control with a text-independent data template.</summary>
    /// <returns>The items control.</returns>
    private static ItemsControl CreateItemsControl() => new() { ItemTemplate = new DataTemplate { Factory = static _ => new Border() } };

    /// <summary>Measures and arranges retained item visuals.</summary>
    /// <param name="control">The control to lay out.</param>
    private static void Layout(FrameworkElement control)
    {
        control.Measure(new(Extent, Extent));
        control.Arrange(new(0, 0, Extent, Extent));
    }

    /// <summary>Gets a generated container at a source position.</summary>
    /// <param name="control">The item owner.</param>
    /// <param name="index">The source position.</param>
    /// <returns>The generated container.</returns>
    private static ContentControl ContainerAt(FrameworkElement control, int index) => (ContentControl)control.VisualChildren[0].VisualChildren[index];

    /// <summary>Provides stable text dimensions for generated list and tab content.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>Publishes valid collection changes with unknown source positions.</summary>
    private sealed class UnknownIndexSource : ObservableCollection<object>
    {
        /// <inheritdoc/>
        protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
        {
            var change = e.Action switch
            {
                NotifyCollectionChangedAction.Add => new NotifyCollectionChangedEventArgs(e.Action, e.NewItems!),
                NotifyCollectionChangedAction.Remove => new NotifyCollectionChangedEventArgs(e.Action, e.OldItems!),
                NotifyCollectionChangedAction.Replace => new NotifyCollectionChangedEventArgs(e.Action, e.NewItems!, e.OldItems!),
                _ => e,
            };
            base.OnCollectionChanged(change);
        }
    }

    /// <summary>Represents distinct reference instances with equal values.</summary>
    /// <param name="Value">The equality value.</param>
    private sealed record EqualItem(string Value);
}
