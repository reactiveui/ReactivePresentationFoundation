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

/// <summary>Opens the drop down of ribbon menu buttons in a shown window, which is presented by a host without an operating system window.</summary>
[NotInParallel]
public sealed class RibbonMenuButtonWindowTests
{
    /// <summary>The width of the window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 300;

    /// <summary>The label of the button.</summary>
    private const string Label = "Paste";

    /// <summary>The amount the drop down is made wider and higher in the tests of resizing.</summary>
    private const double ResizeDelta = 30;

    /// <summary>The binding flags of the internal members.</summary>
    private const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>Verifies the drop down opens in the popup below the button, raises its events, and closes again.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DropDownOpensBelowTheButton()
    {
        var (window, button) = Show();
        var popup = (Popup)button.Template!.FindName("PART_Popup", button)!;
        List<string> events = [];
        button.DropDownOpened += (_, _) => events.Add("opened");
        button.DropDownClosed += (_, _) => events.Add("closed");

        button.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var host = RibbonTestSetup.Hosts.FindOwned(window);
        var origin = button.PointToScreen(default);
        var opened = (button.IsDropDownOpen, popup.IsOpen, host?.IsOpen);
        var bounds = host?.PopupBounds ?? Rect.Empty;
        var above = button.IsDropDownPositionedAbove;

        button.IsDropDownOpen = false;
        var closed = (button.IsDropDownOpen, popup.IsOpen);
        window.Close();

        await Assert.That(opened).IsEqualTo((true, true, (bool?)true));
        await Assert.That(bounds.Y).IsGreaterThanOrEqualTo(origin.Y + button.ActualHeight - 1);
        await Assert.That(above).IsFalse();
        await Assert.That(closed).IsEqualTo((false, false));
        await Assert.That(events).IsEquivalentTo(["opened", "closed"]);
    }

    /// <summary>Verifies the drop down only opens once the button is loaded: a request before is remembered.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DropDownOpensOnceTheButtonIsLoaded()
    {
        var button = new RibbonMenuButton { Label = Label };
        _ = button.Items.Add(new RibbonMenuItem { Header = Label });
        button.IsDropDownOpen = true;
        var beforeLoad = button.IsDropDownOpen;
        var window = new Window { Content = button, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        RibbonMenuScene.Pump();
        var afterLoad = RibbonMenuScene.PumpUntil(() => button.IsDropDownOpen);
        window.Close();

        await Assert.That(beforeLoad).IsFalse();
        await Assert.That(afterLoad).IsTrue();
    }

    /// <summary>Verifies a request to dismiss the popups, and the Escape key, close the drop down, and F4 toggles it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DismissingThePopupsAndTheKeysCloseTheDropDown()
    {
        var (window, button) = Show();
        button.IsDropDownOpen = true;
        var openedFirst = button.IsDropDownOpen;
        button.RaiseEvent(new RibbonDismissPopupEventArgs(RibbonDismissPopupMode.Always));
        var afterDismiss = button.IsDropDownOpen;

        button.IsDropDownOpen = true;
        _ = PressKey(button, Key.Escape);
        var afterEscape = button.IsDropDownOpen;
        _ = PressKey(button, Key.F4);
        var afterF4 = button.IsDropDownOpen;
        _ = PressKey(button, Key.F4);
        var afterSecondF4 = button.IsDropDownOpen;
        window.Close();

        await Assert.That(openedFirst).IsTrue();
        await Assert.That(afterDismiss).IsFalse();
        await Assert.That(afterEscape).IsFalse();
        await Assert.That(afterF4).IsTrue();
        await Assert.That(afterSecondF4).IsFalse();
    }

    /// <summary>Verifies a request to dismiss the popups that comes from the toggle button leaves the drop down alone, since the toggle button closes it itself.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DismissingFromTheToggleButtonIsCancelled()
    {
        var (window, button) = Show();
        button.IsDropDownOpen = true;
        var toggle = (RibbonToggleButton)button.Template!.FindName("PART_ToggleButton", button)!;
        var outer = 0;
        RibbonControlService.AddDismissPopupHandler(window, (_, _) => outer++);

        toggle.RaiseEvent(new RibbonDismissPopupEventArgs(RibbonDismissPopupMode.Always));
        var state = (button.IsDropDownOpen, outer);
        window.Close();

        await Assert.That(state).IsEqualTo((true, 0));
    }

    /// <summary>Verifies the space and enter keys open the drop down when they are released, not when they are pressed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SpaceAndEnterOpenTheDropDownOnKeyUp()
    {
        var (window, button) = Show();
        _ = button.Focus();

        var down = PressKey(button, Key.Space, preview: true);
        var afterDown = (button.IsDropDownOpen, down.Handled);
        var up = new KeyEventArgs(Key.Space) { RoutedEvent = Keyboard.KeyUpEvent, Source = button };
        button.RaiseEvent(up);
        RibbonMenuScene.Pump();
        var afterUp = (button.IsDropDownOpen, up.Handled);
        window.Close();

        await Assert.That(afterDown).IsEqualTo((false, true));
        await Assert.That(afterUp).IsEqualTo((true, true));
    }

    /// <summary>Verifies the keys move through the items of the open drop down: down and up wrap around, home and end go to the ends.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeysMoveThroughTheItems()
    {
        var (window, button) = Show();
        button.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var first = button.ItemContainerGenerator.ContainerFromIndex(0);
        var second = button.ItemContainerGenerator.ContainerFromIndex(1);

        var down = PressKey(button, Key.Down, first);
        var onSecond = Keyboard.FocusedElement == second;
        _ = PressKey(button, Key.Down, second);
        var wrapped = Keyboard.FocusedElement == first;
        _ = PressKey(button, Key.End, first);
        var onLast = Keyboard.FocusedElement == second;
        _ = PressKey(button, Key.Home, second);
        var onFirst = Keyboard.FocusedElement == first;
        _ = PressKey(button, Key.Up, first);
        var onLastAgain = Keyboard.FocusedElement == second;
        window.Close();

        await Assert.That(down.Handled).IsTrue();
        await Assert.That(onSecond).IsTrue();
        await Assert.That(wrapped).IsTrue();
        await Assert.That(onLast).IsTrue();
        await Assert.That(onFirst).IsTrue();
        await Assert.That(onLastAgain).IsTrue();
    }

    /// <summary>Verifies the keyboard focus within the button continues from an item in the popup to the button, and stops when the focus leaves.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyboardFocusInThePopupIsWithinTheButton()
    {
        var (window, button) = Show();
        button.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var first = (RibbonMenuItem)button.ItemContainerGenerator.ContainerFromIndex(0)!;

        var focused = first.Focus();
        var inside = (focused, Keyboard.FocusedElement == first, first.IsKeyboardFocusWithin, button.IsKeyboardFocusWithin);
        _ = Keyboard.Focus(null);
        var outside = button.IsKeyboardFocusWithin;
        window.Close();

        await Assert.That(inside).IsEqualTo((true, true, true, true));
        await Assert.That(outside).IsFalse();
    }

    /// <summary>Verifies the focus goes to the current selection of an open drop down when the button gets it, and stays there.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ButtonFocusMovesToTheCurrentSelectionOfTheOpenDropDown()
    {
        var (window, button) = Show();
        var second = (RibbonMenuItem)button.ItemContainerGenerator.ContainerFromIndex(1)!;
        button.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        SetSelected(second, true);

        _ = Keyboard.Focus(null);
        _ = button.Focus();
        RibbonMenuScene.Pump();
        var state = (Keyboard.FocusedElement == second, button.IsKeyboardFocusWithin, button.IsDropDownOpen);
        window.Close();

        await Assert.That(state).IsEqualTo((true, true, true));
    }

    /// <summary>Verifies a routed event raised on an item in the open popup bubbles through the popup to the button that owns it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RoutedEventsOfItemsInThePopupReachTheButton()
    {
        var (window, button) = Show();
        button.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var first = (RibbonMenuItem)button.ItemContainerGenerator.ContainerFromIndex(0)!;
        List<object?> sources = [];
        button.AddHandler(MenuItem.ClickEvent, new RoutedEventHandler((_, e) => sources.Add(e.OriginalSource)));
        var raised = new RoutedEventArgs(MenuItem.ClickEvent, first);

        first.RaiseEvent(raised);
        window.Close();

        await Assert.That(sources.Count).IsEqualTo(1);
        await Assert.That(sources[0]).IsSameReferenceAs(first);
    }

    /// <summary>Verifies a closed drop down leaves the navigation keys alone.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ClosedDropDownLeavesTheNavigationKeysAlone()
    {
        var (window, button) = Show();

        var down = PressKey(button, Key.Down);
        var home = PressKey(button, Key.Home);
        window.Close();

        await Assert.That(down.Handled).IsFalse();
        await Assert.That(home.Handled).IsFalse();
    }

    /// <summary>Verifies the key tip of the button opens its drop down and makes it a scope of key tips.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipOpensTheDropDown()
    {
        var (window, button) = Show();
        var accessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent, Source = button };

        button.RaiseEvent(accessed);
        RibbonMenuScene.Pump();
        var scope = accessed.TargetKeyTipScope;
        var state = (button.IsDropDownOpen, accessed.Handled, scope is not null && KeyTipService.GetIsKeyTipScope(scope));
        window.Close();

        await Assert.That(state).IsEqualTo((true, true, true));
    }

    /// <summary>Verifies the key tip of the button is placed at the image of its toggle button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipIsPlacedAtTheToggleButton()
    {
        var (window, button) = Show();
        var activating = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = button };

        button.RaiseEvent(activating);
        var placed = activating.KeyTipHorizontalPlacement;
        window.Close();

        await Assert.That(placed).IsEqualTo(KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter);
    }

    /// <summary>
    /// Verifies the selection of an item makes it the current selection of the button, which deselects the previous one, and the selection is cleared when
    /// the drop down closes. The template of the button has no popup, so the events its items raise bubble up to the button.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectionOfAnItemClearsWhenTheDropDownCloses()
    {
        var (window, button) = Show();
        button.Template = new(typeof(RibbonMenuButton)) { Factory = static _ => new ItemsPresenter() };
        _ = button.ApplyTemplate();
        RibbonMenuScene.Pump();
        button.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var first = (RibbonMenuItem)button.ItemContainerGenerator.ContainerFromIndex(0)!;
        var second = (RibbonMenuItem)button.ItemContainerGenerator.ContainerFromIndex(1)!;

        SetSelected(first, true);
        var firstSelected = (IsSelected(first), IsSelected(second));
        SetSelected(second, true);
        var secondSelected = (IsSelected(first), IsSelected(second));
        button.IsDropDownOpen = false;
        var closed = (IsSelected(first), IsSelected(second));
        window.Close();

        await Assert.That(firstSelected).IsEqualTo((true, false));
        await Assert.That(secondSelected).IsEqualTo((false, true));
        await Assert.That(closed).IsEqualTo((false, false));
    }

    /// <summary>Verifies the resize through automation changes the size of the presenter of the items, within the limits of the minimum size.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ResizingChangesTheSizeOfTheItemsPresenter()
    {
        var (window, button) = Show();
        _ = button.Items.Add(new RibbonGallery());
        button.CanUserResizeHorizontally = true;
        button.CanUserResizeVertically = true;
        _ = button.ItemContainerGenerator.ContainerFromIndex(button.Items.Count - 1);
        button.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var presenter = (FrameworkElement)button.Template!.FindName(nameof(ItemsPresenter), button)!;
        var before = presenter.ActualWidth;

        var resized = (bool)typeof(RibbonMenuButton).GetMethod("ResizePopupInternal", Internal)!.Invoke(button, [before + ResizeDelta, presenter.ActualHeight + ResizeDelta])!;
        var after = presenter.Width;
        window.Close();

        await Assert.That(resized).IsTrue();
        await Assert.That(after).IsEqualTo(before + ResizeDelta);
    }

    /// <summary>Raises a key press at a button.</summary>
    /// <param name="button">The button.</param>
    /// <param name="key">The key.</param>
    /// <param name="source">The element the key press comes from; the button when null.</param>
    /// <param name="preview">Whether the key press is the preview event.</param>
    /// <returns>The event data.</returns>
    private static KeyEventArgs PressKey(RibbonMenuButton button, Key key, DependencyObject? source = null, bool preview = false)
    {
        var e = new KeyEventArgs(key) { RoutedEvent = preview ? Keyboard.PreviewKeyDownEvent : Keyboard.KeyDownEvent, Source = source ?? button };
        button.RaiseEvent(e);
        return e;
    }

    /// <summary>Tells whether an item is the current item of its parent.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True when it is.</returns>
    private static bool IsSelected(RibbonMenuItem item) => (bool)typeof(RibbonMenuItem).GetProperty("RibbonIsSelected", Internal)!.GetValue(item)!;

    /// <summary>Makes an item the current item of its parent, or not.</summary>
    /// <param name="item">The item.</param>
    /// <param name="value">Whether it is selected.</param>
    private static void SetSelected(RibbonMenuItem item, bool value) => typeof(RibbonMenuItem).GetProperty("RibbonIsSelected", Internal)!.SetValue(item, value);

    /// <summary>Shows a button with two items in a window.</summary>
    /// <returns>The window and the button.</returns>
    private static (Window Window, RibbonMenuButton Button) Show()
    {
        var button = new RibbonMenuButton { Label = Label };
        _ = button.Items.Add(new RibbonMenuItem { Header = "Cut" });
        _ = button.Items.Add(new RibbonMenuItem { Header = "Copy" });
        var window = new Window { Content = button, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        RibbonMenuScene.Pump();
        return (window, button);
    }
}
