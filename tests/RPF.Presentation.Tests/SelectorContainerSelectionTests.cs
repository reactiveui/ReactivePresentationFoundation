// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies a selector that is not one of the built-in ones keeps the selection flag of its item containers and its selection in
/// step, as the selector of WPF does for any container.
/// </summary>
public sealed class SelectorContainerSelectionTests
{
    /// <summary>The first data item.</summary>
    private const string First = "first";

    /// <summary>The second data item.</summary>
    private const string Second = "second";

    /// <summary>The third data item.</summary>
    private const string Third = "third";

    /// <summary>The position of the last of three items.</summary>
    private const int Last = 2;

    /// <summary>Verifies the container of the selected item is flagged, and the flag moves with the selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectionFlagsTheContainerOfTheSelectedItem()
    {
        var selector = CreateSelector();
        selector.SelectedIndex = 1;
        var afterSelect = Flags(selector);
        selector.SelectedItem = Third;
        var afterMove = Flags(selector);
        selector.SelectedIndex = -1;
        var afterClear = Flags(selector);

        await Assert.That(afterSelect).IsEqualTo((false, true, false));
        await Assert.That(afterMove).IsEqualTo((false, false, true));
        await Assert.That(afterClear).IsEqualTo((false, false, false));
    }

    /// <summary>Verifies a container that is selected selects its item, and unselecting the selected container clears the selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectingAContainerSelectsItsItem()
    {
        var selector = CreateSelector();
        var changes = 0;
        selector.SelectionChanged += (_, _) => changes++;
        var second = (ProbeItem)selector.ItemContainerGenerator.ContainerFromIndex(1)!;
        var last = (ProbeItem)selector.ItemContainerGenerator.ContainerFromIndex(Last)!;

        Selector.SetIsSelected(second, true);
        var afterSecond = (selector.SelectedIndex, selector.SelectedItem, changes);
        Selector.SetIsSelected(last, true);
        var afterLast = (selector.SelectedIndex, Selector.GetIsSelected(second), changes);
        Selector.SetIsSelected(second, false);
        var afterUnselectingOther = selector.SelectedIndex;
        Selector.SetIsSelected(last, false);
        var afterUnselect = (selector.SelectedIndex, selector.SelectedItem);

        await Assert.That(afterSecond).IsEqualTo((1, (object?)Second, 1));
        await Assert.That(afterLast).IsEqualTo((Last, false, Last));
        await Assert.That(afterUnselectingOther).IsEqualTo(Last);
        await Assert.That(afterUnselect).IsEqualTo((-1, (object?)null));
    }

    /// <summary>Verifies an item that is its own container and is already selected becomes the selection when it is added.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASelectedContainerThatIsAddedBecomesTheSelection()
    {
        var selector = new ProbeSelector();
        var plain = new ProbeItem();
        var selected = new ProbeItem();
        Selector.SetIsSelected(selected, true);
        _ = selector.Items.Add(plain);
        _ = selector.Items.Add(selected);
        _ = selector.ItemContainerGenerator.ContainerFromIndex(1);

        await Assert.That(selector.SelectedIndex).IsEqualTo(1);
        await Assert.That(selector.SelectedItem).IsSameReferenceAs(selected);
        await Assert.That(Selector.GetIsSelected(plain)).IsFalse();
    }

    /// <summary>Verifies the selection flag of a generated container is cleared when its item leaves the selector.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovingTheSelectedItemClearsTheFlagOfItsContainer()
    {
        var selector = CreateSelector();
        selector.SelectedIndex = 0;
        var container = (ProbeItem)selector.ItemContainerGenerator.ContainerFromIndex(0)!;
        var before = Selector.GetIsSelected(container);
        selector.Items.RemoveAt(0);
        _ = selector.ItemContainerGenerator.ContainerFromIndex(0);

        await Assert.That(before).IsTrue();
        await Assert.That(Selector.GetIsSelected(container)).IsFalse();
        await Assert.That(selector.SelectedIndex).IsEqualTo(-1);
    }

    /// <summary>Creates a selector with three data items and generates their containers.</summary>
    /// <returns>The selector.</returns>
    private static ProbeSelector CreateSelector()
    {
        var selector = new ProbeSelector();
        _ = selector.Items.Add(First);
        _ = selector.Items.Add(Second);
        _ = selector.Items.Add(Third);
        _ = selector.ItemContainerGenerator.ContainerFromIndex(0);
        return selector;
    }

    /// <summary>Reads the selection flags of the three containers of a selector.</summary>
    /// <param name="selector">The selector.</param>
    /// <returns>The flags, in item order.</returns>
    private static (bool First, bool Second, bool Third) Flags(ProbeSelector selector) =>
        (Selector.GetIsSelected(selector.ItemContainerGenerator.ContainerFromIndex(0)!),
            Selector.GetIsSelected(selector.ItemContainerGenerator.ContainerFromIndex(1)!),
            Selector.GetIsSelected(selector.ItemContainerGenerator.ContainerFromIndex(Last)!));

    /// <summary>A selector with its own kind of container.</summary>
    private sealed class ProbeSelector : Selector
    {
        /// <inheritdoc/>
        protected override DependencyObject GetContainerForItemOverride() => new ProbeItem();

        /// <inheritdoc/>
        protected override bool IsItemItsOwnContainerOverride(object item) => item is ProbeItem;
    }

    /// <summary>A container that reports when it is selected and unselected, as the containers of WPF do.</summary>
    private sealed class ProbeItem : ContentControl
    {
        /// <summary>Initializes static members of the <see cref="ProbeItem"/> class.</summary>
        static ProbeItem() => Selector.IsSelectedProperty.AddOwner(typeof(ProbeItem), new FrameworkPropertyMetadata(false, OnIsSelectedChanged));

        /// <summary>Raises the selected or the unselected event of the selector for the container.</summary>
        /// <param name="d">The container.</param>
        /// <param name="e">The change.</param>
        private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
            ((ProbeItem)d).RaiseEvent(new(e.NewValue is true ? Selector.SelectedEvent : Selector.UnselectedEvent, d));
    }
}
