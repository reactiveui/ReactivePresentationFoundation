// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the input handling of the ribbon gallery: the mouse, the navigation keys and the requests to close popups.</summary>
public sealed class RibbonGalleryInputTests
{
    /// <summary>The width of the gallery.</summary>
    private const double GalleryWidth = 190;

    /// <summary>The height of the gallery.</summary>
    private const double GalleryHeight = 400;

    /// <summary>The height of the viewport of the page navigation: three rows.</summary>
    private const double PageHeight = 60;

    /// <summary>The name of the property that tells whether the gallery is the current selection of its parent.</summary>
    private const string IsSelectedName = "RibbonIsSelected";

    /// <summary>The number of changes of the selection that the gallery tells its parent about.</summary>
    private const int Pair = 2;

    /// <summary>The number of items of a category.</summary>
    private const int ItemCount = 8;

    /// <summary>The index of the last item of the first row of a category with four columns.</summary>
    private const int EndOfFirstRow = 3;

    /// <summary>Verifies a request to close the popups that comes from the filter pane is stopped at the gallery, and one from an item goes on.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FilterPaneDoesNotCloseThePopups()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        gallery.CanUserFilter = true;
        var content = new Border();
        gallery.FilterPaneContent = content;
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var item = RibbonGalleryScene.ItemAt(RibbonGalleryScene.CategoryAt(gallery, 0), 0);
        var fromPane = new RibbonDismissPopupEventArgs();
        var fromItem = new RibbonDismissPopupEventArgs();
        var always = new RibbonDismissPopupEventArgs(RibbonDismissPopupMode.MousePhysicallyNotOver);

        content.RaiseEvent(fromPane);
        item.RaiseEvent(fromItem);
        content.RaiseEvent(always);

        await Assert.That(fromPane.Handled).IsTrue();
        await Assert.That(fromItem.Handled).IsFalse();
        await Assert.That(always.Handled).IsFalse();
    }

    /// <summary>Verifies the page keys highlight the item that is a page away, and the other keys leave the event alone.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PageKeysHighlightTheItemAPageAway()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount, ItemCount);
        foreach (RibbonGalleryCategory category in gallery.Items)
        {
            category.HeaderVisibility = Visibility.Collapsed;
        }

        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var panel = RibbonGalleryScene.FindDescendant<RibbonGalleryCategoriesPanel>(gallery);
        panel.ScrollOwner = new();
        panel.Measure(new(GalleryWidth, PageHeight));
        panel.Arrange(new(0, 0, GalleryWidth, PageHeight));
        var first = RibbonGalleryScene.ItemAt(RibbonGalleryScene.CategoryAt(gallery, 0), 0);
        var expected = RibbonGalleryScene.ItemAt(RibbonGalleryScene.CategoryAt(gallery, 1), EndOfFirstRow);
        var pageDown = new KeyEventArgs(Key.PageDown) { RoutedEvent = UIElement.KeyDownEvent };
        var other = new KeyEventArgs(Key.A) { RoutedEvent = UIElement.KeyDownEvent };

        Navigate(gallery, pageDown, first);
        Navigate(gallery, other, first);

        await Assert.That(pageDown.Handled).IsTrue();
        await Assert.That(expected.IsHighlighted).IsTrue();
        await Assert.That(gallery.HighlightedItem).IsSameReferenceAs(expected);
        await Assert.That(other.Handled).IsFalse();
    }

    /// <summary>Verifies the arrow keys are not handled without a focused element, or when the gallery is not in a menu item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ArrowKeysAreLeftAloneWithoutAnythingToMoveTo()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var item = RibbonGalleryScene.ItemAt(RibbonGalleryScene.CategoryAt(gallery, 0), 0);
        var down = new KeyEventArgs(Key.Down) { RoutedEvent = UIElement.KeyDownEvent };
        var left = new KeyEventArgs(Key.Left) { RoutedEvent = UIElement.KeyDownEvent };
        var leftWithoutFocus = new KeyEventArgs(Key.Left) { RoutedEvent = UIElement.KeyDownEvent };

        Navigate(gallery, down, null);
        Navigate(gallery, left, item);
        Navigate(gallery, leftWithoutFocus, null);

        await Assert.That(down.Handled).IsFalse();
        await Assert.That(left.Handled).IsFalse();
        await Assert.That(leftWithoutFocus.Handled).IsFalse();
    }

    /// <summary>Verifies the gallery is the current selection of its parent while the mouse is over it, and tells its parent when this changes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MouseOverMakesTheGalleryTheCurrentSelection()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        var parent = new Border { Child = gallery };
        var changes = new List<bool>();
        var routedEvent = (RoutedEvent)typeof(RibbonMenuButton).GetField("RibbonIsSelectedChangedEvent", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        parent.AddHandler(routedEvent, new RoutedPropertyChangedEventHandler<bool>((_, e) => changes.Add(e.NewValue)));

        RibbonGalleryScene.Write(gallery, IsSelectedName, true);
        var selected = RibbonGalleryScene.Read<bool>(gallery, IsSelectedName);
        RibbonGalleryScene.Write(gallery, IsSelectedName, false);

        await Assert.That(selected).IsTrue();
        await Assert.That(RibbonGalleryScene.Read<bool>(gallery, IsSelectedName)).IsFalse();
        await Assert.That(changes.Count).IsEqualTo(Pair);
        await Assert.That(changes[0]).IsTrue();
        await Assert.That(changes[1]).IsFalse();
    }

    /// <summary>Verifies pressing the left mouse button on an item of a gallery highlights it, and releasing the button selects it and asks the popups to close.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MouseClickHighlightsAndSelectsAnItem()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var item = RibbonGalleryScene.ItemAt(RibbonGalleryScene.CategoryAt(gallery, 0), 1);
        var dismissals = 0;
        RibbonControlService.AddDismissPopupHandler(item, (_, _) => dismissals++);
        var down = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent };
        var up = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonUpEvent };

        item.RaiseEvent(down);
        var pressed = (item.IsHighlighted, gallery.HighlightedItem, down.Handled);
        item.RaiseEvent(up);

        await Assert.That(pressed).IsEqualTo((true, item, true));
        await Assert.That(item.IsSelected).IsTrue();
        await Assert.That(gallery.SelectedItem).IsSameReferenceAs(item);
        await Assert.That(dismissals).IsEqualTo(1);
        await Assert.That(item.IsPressed).IsFalse();
        await Assert.That(RibbonGalleryScene.Read<bool>(gallery, "HasHighlightChangedViaMouse")).IsFalse();
    }

    /// <summary>Verifies the items of a gallery take the focus when they are highlighted, unless the gallery is in a combo box.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemsAcquireTheFocusByDefault()
    {
        var gallery = new RibbonGallery();

        await Assert.That(RibbonGalleryScene.Read<bool>(gallery, "ShouldGalleryItemsAcquireFocus")).IsTrue();
        await Assert.That(RibbonGalleryScene.Read<bool>(gallery, "ShouldExecuteCommand")).IsTrue();
        await Assert.That(RibbonGalleryScene.Read<bool>(gallery, "HasHighlightChangedViaMouse")).IsFalse();
    }

    /// <summary>Raises the navigation of a key in a gallery, as the gallery does when the key reaches it before its scroll viewer.</summary>
    /// <param name="gallery">The gallery.</param>
    /// <param name="e">The key event.</param>
    /// <param name="focusedElement">The element that has the keyboard focus.</param>
    private static void Navigate(RibbonGallery gallery, KeyEventArgs e, DependencyObject? focusedElement) =>
        _ = typeof(RibbonGallery).GetMethod("OnNavigationKeyDown", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(gallery, [e, focusedElement]);
}
