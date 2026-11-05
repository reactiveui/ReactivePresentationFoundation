// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies native-compatible single-selection transactions.</summary>
public sealed class SelectorTests
{
    /// <summary>Stores FirstItem.</summary>
    private const string FirstItem = "first";

    /// <summary>Stores SecondItem.</summary>
    private const string SecondItem = "second";

    /// <summary>Stores SelectedIndexAfterInsert.</summary>
    private const int SelectedIndexAfterInsert = 2;

    /// <summary>All selected values are committed before one routed event is published.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DependencyPropertySelectionPublishesConsistentTypedEvent()
    {
        var combo = new ComboBox();
        _ = combo.Items.Add(FirstItem);
        _ = combo.Items.Add(SecondItem);
        var count = 0;
        var indexDuringEvent = -1;
        object? itemDuringEvent = null;
        object? valueDuringEvent = null;
        var observedEvents = new List<SelectionChangedEventArgs>();
        SelectionChangedEventHandler handler = (_, e) =>
        {
            count++;
            indexDuringEvent = combo.SelectedIndex;
            itemDuringEvent = combo.SelectedItem;
            valueDuringEvent = combo.SelectedValue;
            observedEvents.Add(e);
        };
        combo.SelectionChanged += handler;
        combo.SetValue(Selector.SelectedIndexProperty, 1);
        combo.SelectionChanged -= handler;
        combo.SelectedIndex = 0;
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(indexDuringEvent).IsEqualTo(1);
        await Assert.That(itemDuringEvent).IsEqualTo(SecondItem);
        await Assert.That(valueDuringEvent).IsEqualTo(SecondItem);
        await Assert.That(observedEvents.Count).IsEqualTo(1);
        var observedEvent = observedEvents[0];
        await Assert.That(observedEvent.AddedItems[0]).IsEqualTo(SecondItem);
        await Assert.That(observedEvent.RemovedItems.Count).IsEqualTo(0);
    }

    /// <summary>Keyboard changes retain a default two-way selection binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyboardSelectionUpdatesAndPreservesTwoWayBinding()
    {
        var source = new ComboBox();
        var target = new ComboBox();
        foreach (var combo in new[]
        {
            source,
            target
        }

        )
        {
            _ = combo.Items.Add(FirstItem);
            _ = combo.Items.Add(SecondItem);
        }

        using var expression = target.SetBinding(Selector.SelectedIndexProperty, new Binding(nameof(Selector.SelectedIndex)) { Source = source });
        target.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.End) { RoutedEvent = UIElement.KeyDownEvent });
        var sourceAfterKeyboard = source.SelectedIndex;
        source.SelectedIndex = 0;
        var targetAfterSource = target.SelectedIndex;
        await Assert.That(sourceAfterKeyboard).IsEqualTo(1);
        await Assert.That(targetAfterSource).IsEqualTo(0);
        await Assert.That(((FrameworkPropertyMetadata)Selector.SelectedIndexProperty.GetMetadata(typeof(ComboBox))).BindsTwoWayByDefault).IsTrue();
    }

    /// <summary>Absent item assignments preserve selection and absent values clear it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingItemAndMissingValueFollowNativeSelectionRules()
    {
        var combo = new ComboBox();
        _ = combo.Items.Add(FirstItem);
        combo.SelectedIndex = 0;
        combo.SelectedItem = "absent";
        var preserved = combo.SelectedItem;
        combo.SelectedValue = "absent";
        await Assert.That(preserved).IsEqualTo(FirstItem);
        await Assert.That(combo.SelectedIndex).IsEqualTo(-1);
        await Assert.That(combo.SelectedItem).IsNull();
        await Assert.That(combo.SelectedValue).IsNull();
    }

    /// <summary>Selection follows the object across source resets and clears on removal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ObservableSourceMutationPreservesObjectWithoutDuplicateEvent()
    {
        var source = new ObservableCollection<object>
        {
            FirstItem,
            SecondItem
        };
        var combo = new ComboBox
        {
            ItemsSource = source,
            SelectedIndex = 1
        };
        var events = 0;
        combo.SelectionChanged += (_, _) => events++;
        source.Insert(0, "inserted");
        var shiftedIndex = combo.SelectedIndex;
        var shiftedItem = combo.SelectedItem;
        var eventsAfterInsert = events;
        _ = source.Remove(SecondItem);
        await Assert.That(shiftedIndex).IsEqualTo(SelectedIndexAfterInsert);
        await Assert.That(shiftedItem).IsEqualTo(SecondItem);
        await Assert.That(eventsAfterInsert).IsEqualTo(0);
        await Assert.That(events).IsEqualTo(1);
        await Assert.That(combo.SelectedIndex).IsEqualTo(-1);
    }

    /// <summary>Projected values select the matching item's public member.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectedValuePathFindsProjectedItem()
    {
        var combo = new ComboBox
        {
            SelectedValuePath = nameof(TextBlock.Text)
        };
        var first = new TextBlock
        {
            Text = FirstItem
        };
        var second = new TextBlock
        {
            Text = SecondItem
        };
        _ = combo.Items.Add(first);
        _ = combo.Items.Add(second);
        combo.SetValue(Selector.SelectedValueProperty, SecondItem);
        await Assert.That(combo.SelectedIndex).IsEqualTo(1);
        await Assert.That(combo.SelectedItem).IsSameReferenceAs(second);
        await Assert.That(combo.SelectedValue).IsEqualTo(SecondItem);
    }

    /// <summary>Registered-only selection reads nested public CLR properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredOnlySelectedValuePathResolvesNestedProperties()
    {
        if (RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            Skip.Test("Run with RPF.ReflectionFallbackEnabled disabled at process startup.");
            return;
        }

        RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(SelectionRoot));
        RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(SelectionLeaf));
        var first = new SelectionRoot { Child = new SelectionLeaf { Name = FirstItem } };
        var second = new SelectionRoot { Child = new SelectionLeaf { Name = SecondItem } };
        var combo = new ComboBox { SelectedValuePath = "Child.Name", DisplayMemberPath = "Child.Name" };
        _ = combo.Items.Add(first);
        _ = combo.Items.Add(second);
        combo.SelectedValue = SecondItem;
        await Assert.That(combo.SelectedIndex).IsEqualTo(1);
        await Assert.That(combo.SelectedItem).IsSameReferenceAs(second);
        await Assert.That(combo.SelectedValue).IsEqualTo(SecondItem);
        await Assert.That(combo.SelectionBoxItem).IsEqualTo(SecondItem);
    }

    /// <summary>A selection item with a nested value.</summary>
    public sealed class SelectionRoot
    {
        /// <summary>Gets or sets the nested value.</summary>
        public SelectionLeaf? Child { get; set; }
    }

    /// <summary>A nested selection value.</summary>
    public sealed class SelectionLeaf
    {
        /// <summary>Gets or sets the selected name.</summary>
        public string? Name { get; set; }
    }
}
