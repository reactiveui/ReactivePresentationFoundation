// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies selection, scrolling into view and keyboard navigation over items whose containers are not realized.</summary>
[NotInParallel]
public sealed class VirtualizationSelectionTests
{
    /// <summary>The number of items.</summary>
    private const int ItemCount = 10_000;

    /// <summary>An item far below the viewport.</summary>
    private const int Far = 7_000;

    /// <summary>The last item that is wholly in the viewport at the top.</summary>
    private const int LastVisible = VirtualizationTestList.ViewportItems - 1;

    /// <summary>The target of a second page step down from the top.</summary>
    private const int SecondPage = LastVisible * 2;

    /// <summary>The offset that shows the second page target at the bottom of the viewport.</summary>
    private const double SecondPageOffset = SecondPage - VirtualizationTestList.ViewportItems + 1;

    /// <summary>The farthest item offset.</summary>
    private const double LastOffset = ItemCount - VirtualizationTestList.ViewportItems;

    /// <summary>Verifies an unrealized item can be selected by index and its container shows the selection once it is realized.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SelectedIndexSelectsAnUnrealizedItem()
    {
        var list = new VirtualizationTestList(ItemCount);
        list.Layout();
        list.SelectedIndex = Far;
        var before = list.ItemContainerGenerator.ContainerFromIndex(Far);
        list.ScrollIntoView(Far);
        var container = list.ItemContainerGenerator.ContainerFromIndex(Far) as ListBoxItem;

        await Assert.That(before).IsNull();
        await Assert.That(list.SelectedItem).IsEqualTo(Far);
        await Assert.That(container).IsNotNull();
        await Assert.That(container!.IsSelected).IsTrue();
    }

    /// <summary>Verifies scrolling an unrealized item into view realizes its container and scrolls it into the viewport.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ScrollIntoViewRealizesAnUnrealizedItem()
    {
        var list = new VirtualizationTestList(ItemCount);
        list.Layout();
        list.ScrollIntoView(Far);
        var realized = list.ItemContainerGenerator.ContainerFromIndex(Far);
        list.Layout();
        var offset = list.Viewer!.VerticalOffset;
        var top = (list.ItemContainerGenerator.ContainerFromIndex(Far) as UIElement)?.Bounds.Y ?? double.NaN;

        await Assert.That(realized).IsNotNull();
        await Assert.That(offset).IsEqualTo(Far - VirtualizationTestList.ViewportItems + 1);
        await Assert.That(top).IsEqualTo(VirtualizationTestList.ViewportLength - VirtualizationTestList.ItemLength);
    }

    /// <summary>Verifies Shift+End selects the range up to the last item and realizes and focuses it.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ShiftEndSelectsTheRangeToTheLastItem()
    {
        var list = new VirtualizationTestList(ItemCount) { SelectionMode = SelectionMode.Extended };
        list.Layout();
        int selected;
        bool lastFocused;
        double offset;
        try
        {
            PressKey(list, Key.Home);
            PressKey(list, Key.End, ModifierKeys.Shift);
            selected = list.SelectedItems.Count;
            lastFocused = list.ItemContainerGenerator.ContainerFromIndex(ItemCount - 1) is UIElement { IsKeyboardFocused: true };
            list.Layout();
            offset = list.Viewer!.VerticalOffset;
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(selected).IsEqualTo(ItemCount);
        await Assert.That(lastFocused).IsTrue();
        await Assert.That(offset).IsEqualTo(LastOffset);
    }

    /// <summary>Verifies Page Down moves to the last item in view, then a page further, realizing it; Page Up comes back to the first item in view.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PageKeysMoveByPages()
    {
        var list = new VirtualizationTestList(ItemCount);
        list.Layout();
        var targets = new List<int>();
        double offset;
        try
        {
            PressKey(list, Key.Home);
            PressKey(list, Key.PageDown);
            targets.Add(list.SelectedIndex);
            list.Layout();
            PressKey(list, Key.PageDown);
            targets.Add(list.SelectedIndex);
            list.Layout();
            offset = list.Viewer!.VerticalOffset;
            PressKey(list, Key.PageUp);
            targets.Add(list.SelectedIndex);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(targets).IsEquivalentTo(new List<int> { LastVisible, SecondPage, (int)SecondPageOffset });
        await Assert.That(offset).IsEqualTo(SecondPageOffset);
    }

    /// <summary>Delivers a key gesture to a list.</summary>
    /// <param name="list">The list.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    private static void PressKey(ListBox list, Key key, ModifierKeys modifiers = ModifierKeys.None) =>
        list.RaiseEvent(new KeyEventArgs(key, modifiers) { RoutedEvent = UIElement.KeyDownEvent });
}
