// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;

namespace RPF.Ribbon.Tests;

/// <summary>Opens the submenu of ribbon menu items in a shown window, which is presented by a host without an operating system window.</summary>
[NotInParallel]
public sealed class RibbonMenuItemWindowTests
{
    /// <summary>The width of the window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 300;

    /// <summary>The header of the item.</summary>
    private const string Header = "Paste";

    /// <summary>The time to wait for something that does not happen, in milliseconds.</summary>
    private const int ShortWait = 700;

    /// <summary>The amount the drop down is made wider and higher in the tests of resizing.</summary>
    private const double ResizeDelta = 30;

    /// <summary>The binding flags of the internal members.</summary>
    private const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>Verifies the submenu opens in the popup of the template to the right of the item, and closes again.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SubmenuOpensToTheRightOfTheItem()
    {
        var (window, item) = Show();
        var popup = (Popup)item.Template!.FindName("PART_Popup", item)!;

        item.IsSubmenuOpen = true;
        RibbonMenuScene.Pump();
        var host = RibbonTestSetup.Hosts.FindOwned(window);
        var origin = item.PointToScreen(default);
        var opened = (item.IsSubmenuOpen, popup.IsOpen, host?.IsOpen);
        var bounds = host?.PopupBounds ?? Rect.Empty;
        var positionedLeft = item.IsDropDownPositionedLeft;

        item.IsSubmenuOpen = false;
        var closed = (item.IsSubmenuOpen, popup.IsOpen);
        window.Close();

        await Assert.That(opened).IsEqualTo((true, true, (bool?)true));
        await Assert.That(bounds.X).IsEqualTo(TestWindowHost.OriginX + origin.X + item.ActualWidth);
        await Assert.That(positionedLeft).IsFalse();
        await Assert.That(closed).IsEqualTo((false, false));
    }

    /// <summary>Verifies the enter key opens the submenu and focuses its first item, the arrow keys and the home and end keys move through its items, and the left key closes it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeysOpenTheSubmenuAndMoveThroughIt()
    {
        var (window, item) = Show();
        _ = item.Focus();
        var enter = PressKey(item, Key.Enter);
        RibbonMenuScene.Pump();
        var first = (item.IsSubmenuOpen, Keyboard.FocusedElement == item.ItemContainerGenerator.ContainerFromIndex(0), enter.Handled);

        var down = PressKey(item, Key.Down, item.ItemContainerGenerator.ContainerFromIndex(0));
        var second = Keyboard.FocusedElement == item.ItemContainerGenerator.ContainerFromIndex(1);
        _ = PressKey(item, Key.Down, item.ItemContainerGenerator.ContainerFromIndex(1));
        var wrapped = Keyboard.FocusedElement == item.ItemContainerGenerator.ContainerFromIndex(0);
        _ = PressKey(item, Key.End, item.ItemContainerGenerator.ContainerFromIndex(0));
        var last = Keyboard.FocusedElement == item.ItemContainerGenerator.ContainerFromIndex(1);
        _ = PressKey(item, Key.Home, item.ItemContainerGenerator.ContainerFromIndex(1));
        var home = Keyboard.FocusedElement == item.ItemContainerGenerator.ContainerFromIndex(0);
        _ = PressKey(item, Key.Up, item.ItemContainerGenerator.ContainerFromIndex(0));
        var up = Keyboard.FocusedElement == item.ItemContainerGenerator.ContainerFromIndex(1);
        var left = PressKey(item, Key.Left, item.ItemContainerGenerator.ContainerFromIndex(1));
        var closed = (item.IsSubmenuOpen, left.Handled);
        window.Close();

        await Assert.That(first).IsEqualTo((true, true, true));
        await Assert.That(down.Handled).IsTrue();
        await Assert.That(second).IsTrue();
        await Assert.That(wrapped).IsTrue();
        await Assert.That(last).IsTrue();
        await Assert.That(home).IsTrue();
        await Assert.That(up).IsTrue();
        await Assert.That(closed).IsEqualTo((false, true));
    }

    /// <summary>Verifies the mouse over an item selects and highlights it, opens its submenu after the delay of the menus, and leaves the submenu open when the mouse leaves.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MouseOverSelectsTheItemAndOpensTheSubmenuLater()
    {
        var (window, item) = Show();
        RaiseMouse(item, Mouse.MouseEnterEvent);
        var entered = (IsSelected(item), item.IsHighlighted, item.IsSubmenuOpen);

        var opened = RibbonMenuScene.PumpUntil(() => item.IsSubmenuOpen);
        RaiseMouse(item, Mouse.MouseLeaveEvent);
        var leftOpen = (IsSelected(item), item.IsHighlighted, item.IsSubmenuOpen);
        item.IsSubmenuOpen = false;
        RaiseMouse(item, Mouse.MouseLeaveEvent);
        var leftClosed = (IsSelected(item), item.IsHighlighted);
        window.Close();

        await Assert.That(entered).IsEqualTo((true, true, false));
        await Assert.That(opened).IsTrue();
        await Assert.That(leftOpen).IsEqualTo((true, true, true));
        await Assert.That(leftClosed).IsEqualTo((false, false));
    }

    /// <summary>Verifies the mouse over a leaf selects it and starts no timer that opens a submenu, and leaving it deselects it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MouseOverALeafOnlySelectsIt()
    {
        var leaf = new RibbonMenuItem { Header = Header };
        var window = new Window { Content = leaf, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        RibbonMenuScene.Pump();

        RaiseMouse(leaf, Mouse.MouseEnterEvent);
        var entered = (IsSelected(leaf), leaf.IsHighlighted);
        var opened = RibbonMenuScene.PumpUntil(() => leaf.IsSubmenuOpen, ShortWait);
        RaiseMouse(leaf, Mouse.MouseLeaveEvent);
        var left = (IsSelected(leaf), leaf.IsHighlighted);
        window.Close();

        await Assert.That(entered).IsEqualTo((true, true));
        await Assert.That(opened).IsFalse();
        await Assert.That(left).IsEqualTo((false, false));
    }

    /// <summary>Verifies clicking a leaf item asks the popups around it to close, unless it stays open on a click, and clicking a header does not.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ClickingALeafDismissesThePopups()
    {
        var (window, item) = ShowInline();
        List<RibbonDismissPopupMode> dismissed = [];
        RibbonControlService.AddDismissPopupHandler(window, (_, e) => dismissed.Add(e.DismissMode));
        var leaf = (RibbonMenuItem)item.ItemContainerGenerator.ContainerFromIndex(0)!;
        item.IsSubmenuOpen = true;
        RibbonMenuScene.Pump();

        Click(leaf);
        var afterLeaf = dismissed.ToArray();
        dismissed.Clear();
        leaf.StaysOpenOnClick = true;
        Click(leaf);
        var staying = dismissed.Count;
        Click(item);
        var afterHeader = dismissed.Count;
        window.Close();

        await Assert.That(afterLeaf).IsEquivalentTo([RibbonDismissPopupMode.Always]);
        await Assert.That(staying).IsEqualTo(0);
        await Assert.That(afterHeader).IsEqualTo(0);
    }

    /// <summary>Verifies a request to dismiss the popups closes the submenu, and an item that stays open on a click that was asked by its own header keeps it open and stops the request.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DismissingThePopupsClosesTheSubmenu()
    {
        var (window, item) = Show();
        item.IsSubmenuOpen = true;
        RibbonMenuScene.Pump();
        List<bool> outer = [];
        RibbonControlService.AddDismissPopupHandler(window, (_, _) => outer.Add(true));

        item.RaiseEvent(new RibbonDismissPopupEventArgs(RibbonDismissPopupMode.Always));
        var dismissed = item.IsSubmenuOpen;
        outer.Clear();
        item.IsSubmenuOpen = true;
        item.StaysOpenOnClick = true;
        item.RaiseEvent(new RibbonDismissPopupEventArgs(RibbonDismissPopupMode.Always));
        var stays = (item.IsSubmenuOpen, outer.Count);
        window.Close();

        await Assert.That(dismissed).IsFalse();
        await Assert.That(stays).IsEqualTo((true, 0));
    }

    /// <summary>Verifies the selection of a child makes it the current selection of the item, selecting another one deselects the first, and closing the submenu clears the selection.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectionOfAChildDeselectsItsSibling()
    {
        var (window, item) = ShowInline();
        item.IsSubmenuOpen = true;
        RibbonMenuScene.Pump();
        var first = (RibbonMenuItem)item.ItemContainerGenerator.ContainerFromIndex(0)!;
        var second = (RibbonMenuItem)item.ItemContainerGenerator.ContainerFromIndex(1)!;

        SetSelected(first, true);
        var firstSelected = (IsSelected(first), IsSelected(second));
        SetSelected(second, true);
        var secondSelected = (IsSelected(first), IsSelected(second));
        item.IsSubmenuOpen = false;
        var closed = (IsSelected(first), IsSelected(second));
        window.Close();

        await Assert.That(firstSelected).IsEqualTo((true, false));
        await Assert.That(secondSelected).IsEqualTo((false, true));
        await Assert.That(closed).IsEqualTo((false, false));
    }

    /// <summary>Verifies the key tip of an item with a submenu opens the submenu and makes it a scope of key tips, and the key tip of a leaf clicks it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipOpensTheSubmenuOrClicksTheLeaf()
    {
        var (window, item) = Show();
        var accessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent, Source = item };
        item.RaiseEvent(accessed);
        RibbonMenuScene.Pump();
        var scope = accessed.TargetKeyTipScope;
        var opened = (item.IsSubmenuOpen, accessed.Handled, scope is not null && KeyTipService.GetIsKeyTipScope(scope));
        var leaf = (RibbonMenuItem)item.ItemContainerGenerator.ContainerFromIndex(0)!;
        var clicks = 0;
        leaf.Click += (_, _) => clicks++;
        var leafAccessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent, Source = leaf };
        leaf.RaiseEvent(leafAccessed);
        window.Close();

        await Assert.That(opened).IsEqualTo((true, true, true));
        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(leafAccessed.Handled).IsTrue();
    }

    /// <summary>Verifies the key tip of an item is placed at the side bar of the item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipIsPlacedAtTheSideBar()
    {
        var (window, item) = Show();
        var activating = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = item };

        item.RaiseEvent(activating);
        var placement = (activating.KeyTipHorizontalPlacement, activating.KeyTipVerticalPlacement, activating.PlacementTarget);
        var sideBar = item.Template!.FindName("PART_SideBarBorder", item);
        window.Close();

        await Assert.That(placement.KeyTipHorizontalPlacement).IsEqualTo(KeyTipHorizontalPlacement.KeyTipLeftAtTargetCenter);
        await Assert.That(placement.KeyTipVerticalPlacement).IsEqualTo(KeyTipVerticalPlacement.KeyTipTopAtTargetCenter);
        await Assert.That(placement.PlacementTarget).IsSameReferenceAs(sideBar);
    }

    /// <summary>Verifies the space key clicks an item without a submenu and opens the submenu of an item with one, and the release of the key that opened it is swallowed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SpaceClicksALeafAndOpensASubmenu()
    {
        var (window, item) = Show();
        var leaf = (RibbonMenuItem)item.ItemContainerGenerator.ContainerFromIndex(0)!;
        var clicks = 0;
        leaf.Click += (_, _) => clicks++;
        item.IsSubmenuOpen = true;
        RibbonMenuScene.Pump();
        var clicked = PressKey(leaf, Key.Space);
        item.IsSubmenuOpen = false;

        _ = item.Focus();
        var opened = PressKey(item, Key.Space);
        var up = new KeyEventArgs(Key.Space) { RoutedEvent = Keyboard.PreviewKeyUpEvent, Source = item };
        item.RaiseEvent(up);
        var secondUp = new KeyEventArgs(Key.Space) { RoutedEvent = Keyboard.PreviewKeyUpEvent, Source = item };
        item.RaiseEvent(secondUp);
        var state = (item.IsSubmenuOpen, opened.Handled, up.Handled, secondUp.Handled);
        window.Close();

        await Assert.That((clicks, clicked.Handled)).IsEqualTo((1, true));
        await Assert.That(state).IsEqualTo((true, true, true, false));
    }

    /// <summary>Verifies the resize through automation changes the size of the presenter of the items of the item, and starting to resize closes the submenus of the items.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ResizingChangesTheSizeOfTheItemsPresenter()
    {
        var (window, item) = Show();
        _ = item.Items.Add(new RibbonGallery());
        item.CanUserResizeHorizontally = true;
        item.CanUserResizeVertically = true;
        _ = item.ItemContainerGenerator.ContainerFromIndex(item.Items.Count - 1);
        item.IsSubmenuOpen = true;
        RibbonMenuScene.Pump();
        var presenter = (FrameworkElement)item.Template!.FindName(nameof(ItemsPresenter), item)!;
        var before = presenter.ActualWidth;

        var resized = (bool)typeof(RibbonMenuItem).GetMethod("ResizePopupInternal", Internal)!.Invoke(item, [before + ResizeDelta, presenter.ActualHeight + ResizeDelta])!;
        var after = presenter.Width;
        window.Close();

        await Assert.That(resized).IsTrue();
        await Assert.That(after).IsEqualTo(before + ResizeDelta);
    }

    /// <summary>Raises a key press at an item.</summary>
    /// <param name="item">The item.</param>
    /// <param name="key">The key.</param>
    /// <param name="source">The element the key press comes from; the item when null.</param>
    /// <returns>The event data.</returns>
    private static KeyEventArgs PressKey(RibbonMenuItem item, Key key, DependencyObject? source = null)
    {
        var e = new KeyEventArgs(key) { RoutedEvent = Keyboard.KeyDownEvent, Source = source ?? item };
        item.RaiseEvent(e);
        return e;
    }

    /// <summary>Raises a mouse event at an item.</summary>
    /// <param name="item">The item.</param>
    /// <param name="routedEvent">The event: the mouse enters or leaves.</param>
    private static void RaiseMouse(RibbonMenuItem item, RoutedEvent routedEvent) =>
        item.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount) { RoutedEvent = routedEvent });

    /// <summary>Clicks an item, the way the item is clicked by an automation client.</summary>
    /// <param name="item">The item.</param>
    private static void Click(RibbonMenuItem item) => typeof(RibbonMenuItem).GetMethod("ClickItemInternal", Internal)!.Invoke(item, null);

    /// <summary>Tells whether an item is the current item of its parent.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True when it is.</returns>
    private static bool IsSelected(RibbonMenuItem item) => (bool)typeof(RibbonMenuItem).GetProperty("RibbonIsSelected", Internal)!.GetValue(item)!;

    /// <summary>Makes an item the current item of its parent, or not.</summary>
    /// <param name="item">The item.</param>
    /// <param name="value">Whether it is selected.</param>
    private static void SetSelected(RibbonMenuItem item, bool value) => typeof(RibbonMenuItem).GetProperty("RibbonIsSelected", Internal)!.SetValue(item, value);

    /// <summary>
    /// Shows an item with a submenu in a window; its template has no popup, so its items are part of its tree and the events they raise bubble up to it.
    /// </summary>
    /// <returns>The window and the item.</returns>
    private static (Window Window, RibbonMenuItem Item) ShowInline()
    {
        var (window, item) = Show();
        item.Template = new(typeof(RibbonMenuItem)) { Factory = static _ => new ItemsPresenter() };
        _ = item.ApplyTemplate();
        RibbonMenuScene.Pump();
        return (window, item);
    }

    /// <summary>Shows an item with a submenu in a window.</summary>
    /// <returns>The window and the item.</returns>
    private static (Window Window, RibbonMenuItem Item) Show()
    {
        var item = new RibbonMenuItem { Header = Header };
        _ = item.Items.Add(new RibbonMenuItem { Header = "Cut" });
        _ = item.Items.Add(new RibbonMenuItem { Header = "Copy" });
        var window = new Window { Content = item, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        RibbonMenuScene.Pump();
        return (window, item);
    }
}
