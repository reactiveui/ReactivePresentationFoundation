// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Specialized;
using System.Windows.Controls.Primitives;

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
        items.Items.RemoveAt(0);
        items.Items.Insert(1, other);
        var removedParent = second.VisualParent;
        Layout(items);

        await Assert.That(ContainerAt(items, 0)).IsSameReferenceAs(first);
        await Assert.That(ContainerAt(items, 1).DataContext).IsSameReferenceAs(other);
        await Assert.That(first.DataContext).IsSameReferenceAs(item);
        await Assert.That(removedParent).IsNull();
        await Assert.That(second.DataContext?.ToString()).IsEqualTo(DisconnectedMarker);
        await Assert.That(HostOf(items).VisualChildren.Count).IsEqualTo(PairCount);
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

    /// <summary>Replacing an equal-valued instance relinks the exact wrapper before another layout.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementRelinksGeneratedContainerForEqualValues()
    {
        var firstItem = new EqualItem(EqualValue);
        var secondItem = new EqualItem(EqualValue);
        var replacement = new EqualItem(EqualValue);
        var source = new ObservableCollection<object> { firstItem, secondItem };
        var items = new ReplacementProbeItemsControl
        {
            ItemsSource = source,
            ItemTemplate = new() { Factory = static _ => new Border() },
        };
        Layout(items);
        var first = ContainerAt(items, 0);
        var second = ContainerAt(items, 1);
        var prepared = new List<object>();
        var cleared = new List<object>();
        items.PrepareItem = prepared.Add;
        items.ClearItem = cleared.Add;

        source[1] = replacement;
        var linkedItem = items.ItemContainerGenerator.ItemFromContainer(second);
        var linkedContext = second.DataContext;
        var linkedContent = ContentOf(second);
        Layout(items);

        await Assert.That(firstItem).IsEqualTo(replacement);
        await Assert.That(ContainerAt(items, 0)).IsSameReferenceAs(first);
        await Assert.That(ContainerAt(items, 1)).IsSameReferenceAs(second);
        await Assert.That(linkedItem).IsSameReferenceAs(replacement);
        await Assert.That(linkedContext).IsSameReferenceAs(replacement);
        await Assert.That(linkedContent).IsSameReferenceAs(replacement);
        await Assert.That(prepared.Count).IsEqualTo(1);
        await Assert.That(prepared[0]).IsSameReferenceAs(replacement);
        await Assert.That(cleared).IsEmpty();
    }

    /// <summary>Replacing data retains its explicit template target and lets the target inherit the new item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementKeepsExplicitDataTemplateTarget()
    {
        const string firstItem = "first";
        const string replacement = "second";
        var source = new ObservableCollection<string> { firstItem };
        var factory = new FrameworkElementFactory(typeof(TextBlock));
        factory.SetBinding(TextBlock.TextProperty, new Binding());
        var items = new ItemsControl { ItemsSource = source, ItemTemplate = new() { VisualTree = factory } };
        Layout(items);
        var container = ContainerAt(items, 0);
        var target = (TextBlock)container.VisualChildren[0];
        var initialText = target.Text;

        source[0] = replacement;
        Layout(items);

        await Assert.That(initialText).IsEqualTo(firstItem);
        await Assert.That(ContainerAt(items, 0)).IsSameReferenceAs(container);
        await Assert.That(container.VisualChildren[0]).IsSameReferenceAs(target);
        await Assert.That(target.DataContext).IsSameReferenceAs(replacement);
        await Assert.That(target.Text).IsEqualTo(replacement);
    }

    /// <summary>A selector reuses a canonical template only when the newly selected definition matches.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PresenterRetainsTargetWhenSelectorChoosesSameTemplate()
    {
        var presenter = new ContentPresenter { Content = new(), ContentTemplateSelector = new ReplacementTemplateSelector() };
        _ = presenter.ApplyTemplate();
        var original = (FrameworkElement)presenter.VisualChildren[0];
        var replacement = new object();

        presenter.Content = new();
        presenter.Content = replacement;
        var reapplied = presenter.ApplyTemplate();
        var retained = presenter.VisualChildren[0];
        var context = original.DataContext;
        presenter.Content = "switch template";
        var changed = presenter.ApplyTemplate();

        await Assert.That(reapplied).IsFalse();
        await Assert.That(retained).IsSameReferenceAs(original);
        await Assert.That(context).IsSameReferenceAs(replacement);
        await Assert.That(changed).IsTrue();
        await Assert.That(presenter.VisualChildren[0]).IsTypeOf<Grid>();
        await Assert.That(original.VisualParent).IsNull();
    }

    /// <summary>A portable selector factory still receives each item when the same definition is selected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PresenterRecreatesItemDependentFactoryTarget()
    {
        var presenter = new ContentPresenter { Content = "initial item", ContentTemplateSelector = new PortableReplacementTemplateSelector() };
        Layout(presenter);
        var original = presenter.VisualChildren[0];
        const string replacement = "replacement item";

        presenter.Content = replacement;
        Layout(presenter);
        var current = (TextBlock)presenter.VisualChildren[0];

        await Assert.That(current).IsNotSameReferenceAs(original);
        await Assert.That(current.Text).IsEqualTo(replacement);
    }

    /// <summary>Replacing a generated occurrence with an own container and back retires both displaced visuals.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementDoesNotReuseAnOwnContainerOrWrapItInThePreviousContainer()
    {
        var firstItem = new object();
        var lastItem = new object();
        var ownContext = new object();
        var own = new Border { DataContext = ownContext };
        var items = CreateItemsControl();
        _ = items.Items.Add(firstItem);
        Layout(items);
        var generated = ContainerAt(items, 0);

        items.Items[0] = own;
        Layout(items);
        var ownVisual = HostOf(items).VisualChildren[0];
        items.Items[0] = lastItem;
        Layout(items);
        var replacement = ContainerAt(items, 0);

        await Assert.That(ownVisual).IsSameReferenceAs(own);
        await Assert.That(own.DataContext).IsSameReferenceAs(ownContext);
        await Assert.That(own.VisualParent).IsNull();
        await Assert.That(generated.VisualParent).IsNull();
        await Assert.That(generated.DataContext?.ToString()).IsEqualTo(DisconnectedMarker);
        await Assert.That(replacement).IsNotSameReferenceAs(generated);
        await Assert.That(replacement.DataContext).IsSameReferenceAs(lastItem);
    }

    /// <summary>The outer preparation resumes after a nested replacement updates the container mapping.</summary>
    /// <param name="useListBox">Whether the owner also tracks selection occurrences.</param>
    /// <param name="useText">Whether the items retain the fallback string template across replacements.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ReentrantReplacementPreparesOuterItemOnTheRetainedVisual(bool useListBox, bool useText)
    {
        var (firstItem, intermediate, lastItem) = useText ? ((object)"first", (object)"outer", (object)"nested") : (new(), new(), new());
        ItemsControl items = useListBox ? new ListBox() : new ItemsControl();
        _ = items.Items.Add(firstItem);
        Layout(items);
        var container = ContainerAt(items, 0);
        var observedContent = new List<object?>();
        var collectionChanges = new List<object?>();
        var replaced = false;
        ((INotifyCollectionChanged)items.Items).CollectionChanged += (_, _) => collectionChanges.Add(ContentOf(container));
        container.DataContextChanged += (_, change) =>
        {
            if (replaced || !ReferenceEquals(change.NewValue, intermediate))
            {
                return;
            }

            replaced = true;
            observedContent.Add(ContentOf(container));
            items.Items[0] = lastItem;
            observedContent.Add(ContentOf(container));
        };

        items.Items[0] = intermediate;
        var linkedItem = items.ItemContainerGenerator.ItemFromContainer(container);
        var contextAfterReplacement = container.DataContext;
        Layout(items);
        items.UpdateLayout();

        await Assert.That(observedContent.Count).IsEqualTo(PairCount);
        await Assert.That(observedContent[0]).IsSameReferenceAs(firstItem);
        await Assert.That(observedContent[1]).IsSameReferenceAs(lastItem);
        await Assert.That(collectionChanges.Count).IsEqualTo(PairCount);
        await Assert.That(collectionChanges[0]).IsSameReferenceAs(lastItem);
        await Assert.That(collectionChanges[1]).IsSameReferenceAs(intermediate);
        await Assert.That(items.Items[0]).IsSameReferenceAs(lastItem);
        await Assert.That(linkedItem).IsSameReferenceAs(lastItem);
        await Assert.That(ContainerAt(items, 0)).IsSameReferenceAs(container);
        await Assert.That(contextAfterReplacement).IsSameReferenceAs(!useListBox && useText ? intermediate : lastItem);
        await Assert.That(ContentOf(container)).IsSameReferenceAs(intermediate);
        await Assert.That(container.DataContext).IsSameReferenceAs(useListBox ? lastItem : intermediate);
        if (items is not ListBox list)
        {
            return;
        }

        list.SelectedIndex = 0;
        await Assert.That(list.SelectedItem).IsSameReferenceAs(lastItem);
        await Assert.That(list.SelectedItems[0]).IsSameReferenceAs(lastItem);
        await Assert.That(((ListBoxItem)container).IsSelected).IsTrue();
    }

    /// <summary>Overridable preparation receives the nested item and then the item captured by the outer replacement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantLinkInvokesPreparationInStackOrder()
    {
        var intermediate = new object();
        var last = new object();
        var owner = new ReplacementProbeItemsControl();
        _ = owner.Items.Add(new());
        Layout(owner);
        var container = ContainerAt(owner, 0);
        var prepared = new List<object>();
        owner.PrepareItem = prepared.Add;
        container.DataContextChanged += (_, change) =>
        {
            if (!ReferenceEquals(change.NewValue, intermediate))
            {
                return;
            }

            owner.Items[0] = last;
        };

        owner.Items[0] = intermediate;

        await Assert.That(prepared).IsEquivalentTo([last, intermediate], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(ContentOf(container)).IsSameReferenceAs(intermediate);
        await Assert.That(container.DataContext).IsSameReferenceAs(last);
        await Assert.That(owner.ItemContainerGenerator.ItemFromContainer(container)).IsSameReferenceAs(last);
    }

    /// <summary>Replacing the linked item with its own container leaves the resumed preparation on the detached wrapper.</summary>
    /// <param name="useListBox">Whether the owner also tracks selection occurrences.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReentrantOwnContainerReplacementPreparesDetachedWrapper(bool useListBox)
    {
        var intermediate = new object();
        var own = useListBox ? (FrameworkElement)new ListBoxItem() : new ContentPresenter();
        ItemsControl owner = useListBox ? new ListBox() : new ItemsControl();
        _ = owner.Items.Add(new());
        Layout(owner);
        var generator = owner.ItemContainerGenerator;
        var container = ContainerAt(owner, 0);
        container.DataContextChanged += (_, change) =>
        {
            if (!ReferenceEquals(change.NewValue, intermediate))
            {
                return;
            }

            owner.Items[0] = own;
        };

        owner.Items[0] = intermediate;
        Layout(owner);

        await Assert.That(generator.ContainerFromIndex(0)).IsSameReferenceAs(own);
        await Assert.That(generator.ItemFromContainer(container)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(container.VisualParent).IsNull();
        await Assert.That(ContentOf(container)).IsSameReferenceAs(intermediate);
        await Assert.That(container.DataContext?.ToString()).IsEqualTo(DisconnectedMarker);
    }

    /// <summary>Removing the linked item leaves the outer preparation on the detached wrapper and invalidates its selector index.</summary>
    /// <param name="useListBox">Whether the owner validates the replacement position for selection.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReentrantRemovalPreparesDetachedWrapper(bool useListBox)
    {
        var intermediate = new object();
        ItemsControl owner = useListBox ? new ListBox() : new ItemsControl();
        _ = owner.Items.Add(new());
        Layout(owner);
        var generator = owner.ItemContainerGenerator;
        var container = ContainerAt(owner, 0);
        var collectionChanges = new List<NotifyCollectionChangedAction>();
        var contextChanges = new List<object?>();
        var generatorChanges = new List<ItemsChangedEventArgs>();
        object? contextAtRemoval = null;
        object? contentAtRemoval = null;
        var initialContent = ContentOf(container);
        generator.ItemsChanged += (_, change) =>
        {
            generatorChanges.Add(change);
            contextAtRemoval = container.DataContext;
            contentAtRemoval = ContentOf(container);
        };
        ((INotifyCollectionChanged)owner.Items).CollectionChanged += (_, change) => collectionChanges.Add(change.Action);
        container.DataContextChanged += (_, change) =>
        {
            if (!ReferenceEquals(change.NewValue, intermediate))
            {
                return;
            }

            owner.Items.RemoveAt(0);
        };
        container.DataContextChanged += (_, change) => contextChanges.Add(change.NewValue);

        if (useListBox)
        {
            _ = await Assert.That(() => owner.Items[0] = intermediate).Throws<ArgumentOutOfRangeException>();
        }
        else
        {
            owner.Items[0] = intermediate;
        }

        NotifyCollectionChangedAction[] expected = useListBox ? [NotifyCollectionChangedAction.Remove] : [NotifyCollectionChangedAction.Remove, NotifyCollectionChangedAction.Replace];
        await Assert.That(collectionChanges).IsEquivalentTo(expected, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(contextChanges.Count).IsEqualTo(1);
        await Assert.That(contextChanges[0]).IsSameReferenceAs(intermediate);
        await Assert.That(generatorChanges.Count).IsEqualTo(1);
        var removal = generatorChanges[0];
        await Assert.That(removal.Action).IsEqualTo(NotifyCollectionChangedAction.Remove);
        await Assert.That(removal.Position).IsEqualTo(new(0, 0));
        await Assert.That(removal.ItemUICount).IsEqualTo(1);
        await Assert.That(contextAtRemoval).IsSameReferenceAs(intermediate);
        await Assert.That(contentAtRemoval).IsSameReferenceAs(initialContent);
        await Assert.That(owner.Items.Count).IsEqualTo(0);
        await Assert.That(generator.ItemFromContainer(container)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(container.VisualParent).IsNull();
        await Assert.That(ContentOf(container)).IsSameReferenceAs(intermediate);
        await Assert.That(container.DataContext?.ToString()).IsEqualTo(DisconnectedMarker);
    }

    /// <summary>Uses committed source positions to report the removed visual after a move without layout.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemoveAfterMoveReportsSourceOrderedPosition()
    {
        var source = new ObservableCollection<object> { new(), new(), new() };
        var owner = new ItemsControl { ItemsSource = source };
        Layout(owner);
        var generator = owner.ItemContainerGenerator;
        var container = ContainerAt(owner, 0);
        var removals = new List<ItemsChangedEventArgs>();
        generator.ItemsChanged += (_, change) =>
        {
            if (change.Action != NotifyCollectionChangedAction.Remove)
            {
                return;
            }

            removals.Add(change);
        };

        source.Move(0, ThirdIndex);
        source.RemoveAt(ThirdIndex);

        await Assert.That(removals.Count).IsEqualTo(1);
        var removal = removals[0];
        await Assert.That(removal.Position).IsEqualTo(new(ThirdIndex, 0));
        await Assert.That(removal.ItemUICount).IsEqualTo(1);
        await Assert.That(container.VisualParent).IsNull();
    }

    /// <summary>Replacing a selection and restoring its item during preparation does not restore the selected occurrence.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedReplacementBackToOriginalItemClearsSelection()
    {
        var original = new object();
        var intermediate = new object();
        var list = new ListBox { ItemTemplate = new() { Factory = static _ => new Border() } };
        _ = list.Items.Add(original);
        list.SelectedIndex = 0;
        Layout(list);
        var container = (ListBoxItem)ContainerAt(list, 0);
        var selectionEvents = 0;
        list.SelectionChanged += (_, _) => selectionEvents++;
        container.DataContextChanged += (_, change) =>
        {
            if (!ReferenceEquals(change.NewValue, intermediate))
            {
                return;
            }

            list.Items[0] = original;
        };

        list.Items[0] = intermediate;
        Layout(list);

        await Assert.That(list.SelectedIndex).IsEqualTo(-1);
        await Assert.That(list.SelectedItems.Count).IsEqualTo(0);
        await Assert.That(selectionEvents).IsEqualTo(1);
        await Assert.That(ContainerAt(list, 0)).IsSameReferenceAs(container);
        await Assert.That(container.IsSelected).IsFalse();
        await Assert.That(container.DataContext).IsSameReferenceAs(original);
    }

    /// <summary>Ownership and content callbacks can supersede an outer replacement without disconnecting its wrapper.</summary>
    /// <param name="duringOwnershipCheck">Whether reentry occurs while checking ownership.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CallbackReplacementSupersedesTheOuterItem(bool duringOwnershipCheck)
    {
        var first = new object();
        var intermediate = new object();
        var last = new object();
        var items = new ReplacementProbeItemsControl
        {
            ItemTemplate = new() { Factory = static _ => new Border() },
        };
        _ = items.Items.Add(first);
        Layout(items);
        var container = (ReplacementProbeContainer)ContainerAt(items, 0);
        if (duringOwnershipCheck)
        {
            items.CheckOwnership = ReplaceIntermediate;
        }
        else
        {
            container.ChangeContent = ReplaceIntermediate;
        }

        items.Items[0] = intermediate;
        Layout(items);

        await Assert.That(items.Items[0]).IsSameReferenceAs(last);
        await Assert.That(ContainerAt(items, 0)).IsSameReferenceAs(container);
        await Assert.That(items.ItemContainerGenerator.ItemFromContainer(container)).IsSameReferenceAs(last);
        await Assert.That(container.DataContext).IsSameReferenceAs(last);
        await Assert.That(container.Content).IsSameReferenceAs(last);

        void ReplaceIntermediate(object item)
        {
            if (!ReferenceEquals(item, intermediate))
            {
                return;
            }

            items.Items[0] = last;
        }
    }

    /// <summary>A failed replacement callback can be retried while retaining the wrapper.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedReplacementPreparationCanRetryOnLayout()
    {
        var original = new object();
        var replacement = new object();
        var items = CreateItemsControl();
        _ = items.Items.Add(original);
        Layout(items);
        var container = ContainerAt(items, 0);
        var failure = new InvalidOperationException("Replacement context failed.");
        DependencyPropertyChangedEventHandler handler = (_, _) => throw failure;
        container.DataContextChanged += handler;

        var observed = await Assert.That(() => items.Items[0] = replacement).Throws<InvalidOperationException>();
        container.DataContextChanged -= handler;
        Layout(items);

        await Assert.That(observed).IsSameReferenceAs(failure);
        await Assert.That(ContainerAt(items, 0)).IsSameReferenceAs(container);
        await Assert.That(items.ItemContainerGenerator.ItemFromContainer(container)).IsSameReferenceAs(replacement);
        await Assert.That(container.DataContext).IsSameReferenceAs(replacement);
        await Assert.That(ContentOf(container)).IsSameReferenceAs(replacement);
    }

    /// <summary>A selected duplicate replacement unselects only the wrapper at the replaced position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacingSelectedDuplicateKeepsItsWrapperWithoutTransferringSelection()
    {
        var item = new object();
        var replacement = new object();
        var source = new ObservableCollection<object> { item, item };
        var list = new ListBox { ItemsSource = source, SelectedIndex = 1 };
        Layout(list);
        var first = (ListBoxItem)ContainerAt(list, 0);
        var second = (ListBoxItem)ContainerAt(list, 1);
        var unselected = 0;
        second.Unselected += (_, _) => unselected++;

        source[1] = replacement;
        var selectedIndex = list.SelectedIndex;
        var wasSelected = second.IsSelected;
        Layout(list);
        list.SelectedIndex = 1;

        await Assert.That(selectedIndex).IsEqualTo(-1);
        await Assert.That(wasSelected).IsFalse();
        await Assert.That(unselected).IsEqualTo(1);
        await Assert.That(first.IsSelected).IsFalse();
        await Assert.That(second.IsSelected).IsTrue();
        await Assert.That(list.SelectedItem).IsSameReferenceAs(replacement);
        await Assert.That(ContainerAt(list, 0)).IsSameReferenceAs(first);
        await Assert.That(ContainerAt(list, 1)).IsSameReferenceAs(second);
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
        await Assert.That(HostOf(list).VisualChildren.Count).IsEqualTo(expectedCount);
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
        await Assert.That(list.Items.Count).IsEqualTo(0);
        await Assert.That(list.SelectedItems.Count).IsEqualTo(0);
        await Assert.That(list.SelectedIndex).IsEqualTo(-1);
        await Assert.That(list.SelectedItem).IsNull();
        await Assert.That(first.VisualParent).IsNull();
        await Assert.That(second.VisualParent).IsNull();
        await Assert.That(first.IsSelected).IsFalse();
        await Assert.That(second.IsSelected).IsFalse();
        await Assert.That(HostOf(list).VisualChildren).IsEmpty();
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

    /// <summary>Measures and arranges retained item visuals, then lays out the template parts that their own changes invalidated.</summary>
    /// <param name="control">The control to lay out.</param>
    private static void Layout(FrameworkElement control)
    {
        // A tab control takes its theme template, which holds its tab strip, only once it has a parent.
        if (control is TabControl && control.VisualParent is null)
        {
            _ = new StackPanel().Children.Add(control);
        }

        control.Measure(new(Extent, Extent));
        control.Arrange(new(0, 0, Extent, Extent));
        control.UpdateLayout();
    }

    /// <summary>Gets a generated container at a source position.</summary>
    /// <param name="control">The item owner.</param>
    /// <param name="index">The source position.</param>
    /// <returns>The generated container.</returns>
    private static FrameworkElement ContainerAt(FrameworkElement control, int index) => (FrameworkElement)HostOf(control).VisualChildren[index];

    /// <summary>Reads the content of a generated container, a content control or a content presenter.</summary>
    /// <param name="container">The container.</param>
    /// <returns>The content.</returns>
    private static object? ContentOf(FrameworkElement container) => container.GetValue(ContentControl.ContentProperty);

    /// <summary>Gets the panel that hosts the containers: the tab panel of a tab control, inside the items presenter of another theme template, or the first visual child.</summary>
    /// <param name="control">The items control.</param>
    /// <returns>The panel.</returns>
    private static Visual HostOf(FrameworkElement control)
    {
        if (ThemeTemplateTree.FindDescendant<TabPanel>(control) is { } strip)
        {
            return strip;
        }

        return ThemeTemplateTree.FindDescendant<ItemsPresenter>(control) is { } presenter ? presenter.VisualChildren[0] : control.VisualChildren[0];
    }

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

    /// <summary>Chooses one canonical template for text and one for every other item.</summary>
    private sealed class ReplacementTemplateSelector : DataTemplateSelector
    {
        /// <summary>The template used for text content.</summary>
        private readonly DataTemplate _text = new() { VisualTree = new(typeof(Grid)) };

        /// <summary>The template used for remaining content.</summary>
        private readonly DataTemplate _other = new() { VisualTree = new(typeof(Border)) };

        /// <inheritdoc/>
        public override DataTemplate SelectTemplate(object item, DependencyObject container) => item is string ? _text : _other;
    }

    /// <summary>Selects a handwritten factory that consumes the actual item in its construction.</summary>
    private sealed class PortableReplacementTemplateSelector : DataTemplateSelector
    {
        /// <summary>The single portable template returned for all items.</summary>
        private readonly DataTemplate _template = new() { Factory = static item => new TextBlock { Text = (string)item } };

        /// <inheritdoc/>
        public override DataTemplate SelectTemplate(object item, DependencyObject container) => _template;
    }

    /// <summary>Provides an ownership callback and a generated content container for reentry tests.</summary>
    private sealed class ReplacementProbeItemsControl : ItemsControl
    {
        /// <summary>Gets or sets the action invoked before deciding item ownership.</summary>
        internal Action<object>? CheckOwnership { get; set; }

        /// <summary>Gets or sets the action invoked while preparing a generated item.</summary>
        internal Action<object>? PrepareItem { get; set; }

        /// <summary>Gets or sets the action invoked while clearing a generated item.</summary>
        internal Action<object>? ClearItem { get; set; }

        /// <inheritdoc/>
        protected override DependencyObject GetContainerForItemOverride() => new ReplacementProbeContainer();

        /// <inheritdoc/>
        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            CheckOwnership?.Invoke(item);
            return base.IsItemItsOwnContainerOverride(item);
        }

        /// <inheritdoc/>
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            PrepareItem?.Invoke(item);
            base.PrepareContainerForItemOverride(element, item);
        }

        /// <inheritdoc/>
        protected override void ClearContainerForItemOverride(DependencyObject element, object item)
        {
            ClearItem?.Invoke(item);
            base.ClearContainerForItemOverride(element, item);
        }
    }

    /// <summary>Exposes the actual content callback in the generated wrapper.</summary>
    private sealed class ReplacementProbeContainer : ContentControl
    {
        /// <summary>Gets or sets the action invoked after content is committed.</summary>
        internal Action<object>? ChangeContent { get; set; }

        /// <inheritdoc/>
        protected override void OnContentChanged(object oldContent, object newContent)
        {
            base.OnContentChanged(oldContent, newContent);
            ChangeContent?.Invoke(newContent);
        }
    }

    /// <summary>Represents distinct reference instances with equal values.</summary>
    /// <param name="Value">The equality value.</param>
    private sealed record EqualItem(string Value);
}
