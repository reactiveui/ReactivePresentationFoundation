// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;
using static RPF.Ribbon.Tests.RibbonApplicationMenuScene;

namespace RPF.Ribbon.Tests;

/// <summary>Opens the application menu of the ribbon and its submenus in a shown window, which is presented by a host without an operating system window.</summary>
[NotInParallel]
public sealed class RibbonApplicationMenuWindowTests
{
    /// <summary>The width of the window.</summary>
    private const double WindowWidth = 800;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 600;

    /// <summary>The overlay button in the popup.</summary>
    private const string PopupToggleName = "PART_PopupToggleButton";

    /// <summary>The region reserved for the submenu.</summary>
    private const string PlaceholderName = "PART_SubmenuPlaceholder";

    /// <summary>The label of the menu.</summary>
    private const string Label = "File";

    /// <summary>The name of the presenter of the auxiliary pane.</summary>
    private const string AuxiliaryName = "PART_AuxiliaryPaneContentPresenter";

    /// <summary>The name of the presenter of the footer pane.</summary>
    private const string FooterName = "PART_FooterPaneContentPresenter";

    /// <summary>The index of the second item of the menu, which has a submenu.</summary>
    private const int SecondIndex = 1;

    /// <summary>The index of the third item of the menu, which is a leaf.</summary>
    private const int LeafIndex = 2;

    /// <summary>The width of the auxiliary pane.</summary>
    private const double AuxiliaryWidth = 300;

    /// <summary>The distance in device independent pixels two positions may differ by and still be the same.</summary>
    private const double Tolerance = 1.5;

    /// <summary>The binding flags of the internal members.</summary>
    private const BindingFlags InternalMembers = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>The number of items of the menu: two with submenus, a leaf and a last item.</summary>
    private const int ItemCount = 4;

    /// <summary>The index of the last item of the menu.</summary>
    private const int LastIndex = 3;

    /// <summary>Verifies the popup opens with the drop down, the toggle buttons follow it, the tooltip is off while it is open, and the toggle button closes it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PopupOpensWithTheDropDownAndTheToggleButtonsFollow()
    {
        var (window, menu) = Show();
        var popup = Find<Popup>(menu, "PART_Popup");
        var toggle = Find<RibbonToggleButton>(menu, "PART_ToggleButton");
        var popupToggle = Find<RibbonToggleButton>(menu, PopupToggleName);
        var closedTip = ToolTipService.GetIsEnabled(menu);

        OpenAndArrange(menu);
        var host = RibbonTestSetup.Hosts.FindOwned(window);
        var opened = (popup.IsOpen, host?.IsOpen, toggle.IsChecked, popupToggle.IsChecked, ToolTipService.GetIsEnabled(menu));
        toggle.IsChecked = false;
        var closed = (menu.IsDropDownOpen, popup.IsOpen);
        window.Close();

        await Assert.That(closedTip).IsTrue();
        await Assert.That(opened).IsEqualTo((true, (bool?)true, (bool?)true, (bool?)true, false));
        await Assert.That(closed).IsEqualTo((false, false));
    }

    /// <summary>Verifies the popup covers the button from its top edge, and the toggle button of the popup is moved over the toggle button of the menu.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PopupToggleButtonIsPlacedOverTheMenuButton()
    {
        var (window, menu) = Show();
        var toggle = Find<RibbonToggleButton>(menu, "PART_ToggleButton");
        var popupToggle = Find<RibbonToggleButton>(menu, PopupToggleName);

        OpenAndArrange(menu);
        var host = RibbonTestSetup.Hosts.FindOwned(window);
        var origin = menu.PointToScreen(default);
        var bounds = host?.PopupBounds ?? Rect.Empty;
        var main = toggle.PointToScreen(default);
        var overlay = popupToggle.PointToScreen(default);
        window.Close();

        await Assert.That(Math.Abs(bounds.Y - (origin.Y))).IsLessThanOrEqualTo(Tolerance);
        await Assert.That(Math.Abs(main.X - overlay.X)).IsLessThanOrEqualTo(Tolerance);
        await Assert.That(Math.Abs(main.Y - overlay.Y)).IsLessThanOrEqualTo(Tolerance);
    }

    /// <summary>Verifies the auxiliary pane is as wide as the template says, as high as the pane of the items, and shows its content.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AuxiliaryPaneIsBesideTheItems()
    {
        var (window, menu) = Show();
        OpenAndArrange(menu);
        var placeholder = Find<Border>(menu, PlaceholderName);
        var mainPane = Find<Border>(menu, "MainPaneBorder");
        var auxiliary = (Button)Find<ContentPresenter>(menu, AuxiliaryName).Content;
        var footer = (Button)Find<ContentPresenter>(menu, FooterName).Content;
        var sizes = (Width: placeholder.ActualWidth, Height: placeholder.ActualHeight, Main: mainPane.ActualHeight, Auxiliary: auxiliary.IsVisible, Footer: footer.IsVisible);
        var itemsWidth = mainPane.ActualWidth;
        var placeholderLeft = placeholder.PointToScreen(default).X;
        var mainLeft = mainPane.PointToScreen(default).X;
        window.Close();

        await Assert.That(sizes.Width).IsEqualTo(AuxiliaryWidth);
        await Assert.That(sizes.Height).IsEqualTo(sizes.Main);
        await Assert.That(sizes.Height).IsGreaterThan(0);
        await Assert.That((sizes.Auxiliary, sizes.Footer)).IsEqualTo((true, true));
        await Assert.That(placeholderLeft).IsGreaterThan(mainLeft + itemsWidth - 1);
    }

    /// <summary>Verifies the popup of a top level item is placed relative to the auxiliary pane, with its size, while its submenu is open.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SubmenuOfATopLevelItemCoversTheAuxiliaryPane()
    {
        var (window, menu) = Show();
        OpenAndArrange(menu);
        var item = (RibbonApplicationMenuItem)menu.ItemContainerGenerator.ContainerFromIndex(0)!;
        var placeholder = Find<Border>(menu, PlaceholderName);
        var popup = Find<Popup>(item, "PART_Popup");

        item.IsSubmenuOpen = true;
        RibbonMenuScene.Pump();
        var paneSize = (placeholder.ActualWidth, placeholder.ActualHeight);
        var state = (popup.IsOpen, ReferenceEquals(popup.PlacementTarget, placeholder), popup.Width, popup.Height);
        var dropDownHeight = item.DropDownHeight;
        var placement = popup.Placement;
        item.IsSubmenuOpen = false;
        window.Close();

        await Assert.That(state).IsEqualTo((true, true, paneSize.ActualWidth, paneSize.ActualHeight));
        await Assert.That(dropDownHeight).IsEqualTo(paneSize.ActualHeight);
        await Assert.That(placement).IsEqualTo(PlacementMode.Relative);
    }

    /// <summary>Verifies the items of a top level item are generated in the middle level, and the popup of such an item opens to its right.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemsOfTheSubmenuAreOnTheMiddleLevel()
    {
        var (window, menu) = Show();
        menu.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var item = (RibbonApplicationMenuItem)menu.ItemContainerGenerator.ContainerFromIndex(0)!;
        item.IsSubmenuOpen = true;
        RibbonMenuScene.Pump();
        var child = (RibbonApplicationMenuItem)item.ItemContainerGenerator.ContainerFromIndex(0)!;
        var level = child.Level;
        window.Close();

        await Assert.That(level).IsEqualTo(RibbonApplicationMenuItemLevel.Middle);
        await Assert.That(item.Level).IsEqualTo(RibbonApplicationMenuItemLevel.Top);
    }

    /// <summary>
    /// Verifies the submenu of a top level item stays open while the timer that closes it runs and the selection has moved to another item with a
    /// submenu, which keeps the auxiliary pane from flickering, and closes when the timer elapsed.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SubmenuStaysOpenWhileTheSelectionMovesToAnotherSubmenu()
    {
        var (window, menu) = Show();
        menu.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var first = (RibbonApplicationMenuItem)menu.ItemContainerGenerator.ContainerFromIndex(0)!;
        var second = (RibbonMenuItem)menu.ItemContainerGenerator.ContainerFromIndex(SecondIndex)!;
        first.IsSubmenuOpen = true;
        _ = typeof(RibbonMenuItem).GetMethod("SetTimerToCloseSubmenu", InternalMembers)!.Invoke(first, null);
        typeof(RibbonMenuButton).GetProperty("RibbonCurrentSelection", InternalMembers)!.SetValue(menu, second);
        var timerRuns = Internal<System.Windows.Threading.DispatcherTimer>(first, "CloseSubmenuTimer")?.IsEnabled;

        first.IsSubmenuOpen = false;
        var keptOpen = first.IsSubmenuOpen;
        var closed = RibbonMenuScene.PumpUntil(() => !first.IsSubmenuOpen);
        window.Close();

        await Assert.That(timerRuns).IsTrue();
        await Assert.That(keptOpen).IsTrue();
        await Assert.That(closed).IsTrue();
    }

    /// <summary>Verifies the submenu of a top level item closes at once when the selection did not move to another submenu.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SubmenuClosesWhenTheSelectionIsNotAnotherSubmenu()
    {
        var (window, menu) = Show();
        menu.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var first = (RibbonApplicationMenuItem)menu.ItemContainerGenerator.ContainerFromIndex(0)!;
        var leaf = (RibbonApplicationMenuItem)menu.ItemContainerGenerator.ContainerFromIndex(LeafIndex)!;
        first.IsSubmenuOpen = true;
        _ = typeof(RibbonMenuItem).GetMethod("SetTimerToCloseSubmenu", InternalMembers)!.Invoke(first, null);
        typeof(RibbonMenuButton).GetProperty("RibbonCurrentSelection", InternalMembers)!.SetValue(menu, leaf);

        first.IsSubmenuOpen = false;
        var closed = first.IsSubmenuOpen;
        window.Close();

        await Assert.That(closed).IsFalse();
    }

    /// <summary>Verifies the down key on the last item moves the focus into the auxiliary pane, and the up key on the first item into the footer pane.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ArrowKeysLeaveTheItemsPaneAtItsEnds()
    {
        var (window, menu) = Show();
        menu.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var auxiliary = (Button)Find<ContentPresenter>(menu, AuxiliaryName).Content;
        var footer = (Button)Find<ContentPresenter>(menu, FooterName).Content;
        var first = (RibbonApplicationMenuItem)menu.ItemContainerGenerator.ContainerFromIndex(0)!;
        var last = (RibbonApplicationMenuItem)menu.ItemContainerGenerator.ContainerFromIndex(LastIndex)!;

        _ = last.Focus();
        var down = PressKey(last, Key.Down);
        var intoAuxiliary = Keyboard.FocusedElement == auxiliary;
        _ = first.Focus();
        var up = PressKey(first, Key.Up);
        var intoFooter = Keyboard.FocusedElement == footer;
        window.Close();

        await Assert.That((down.Handled, intoAuxiliary)).IsEqualTo((true, true));
        await Assert.That((up.Handled, intoFooter)).IsEqualTo((true, true));
    }

    /// <summary>
    /// Verifies no element is predicted below the last element of the footer pane, which is how the menu knows the down key leaves the pane: the
    /// closed popups of the items take no space, so no item lies below the footer.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task NothingIsPredictedBelowTheFooterPane()
    {
        var (window, menu) = Show();
        menu.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var footer = (Button)Find<ContentPresenter>(menu, FooterName).Content;
        var scrollViewer = (ScrollViewer)menu.Template!.FindName("PART_SubMenuScrollViewer", menu)!;

        _ = footer.Focus();
        var predicted = footer.PredictFocus(FocusNavigationDirection.Down);
        var fits = scrollViewer.ExtentHeight <= scrollViewer.ViewportHeight;
        window.Close();

        await Assert.That(predicted).IsNull();
        await Assert.That(fits).IsTrue();
    }

    /// <summary>Verifies the down key on the last element of the footer pane moves the focus to the first item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DownKeyLeavesTheFooterPaneForTheItems()
    {
        var (window, menu) = Show();
        menu.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var footer = (Button)Find<ContentPresenter>(menu, FooterName).Content;
        var first = (RibbonApplicationMenuItem)menu.ItemContainerGenerator.ContainerFromIndex(0)!;

        _ = footer.Focus();
        var down = PreviewKey(footer, Key.Down);
        var intoItems = Keyboard.FocusedElement == first;
        window.Close();

        await Assert.That((down.Handled, intoItems)).IsEqualTo((true, true));
    }

    /// <summary>Verifies the left key in the auxiliary pane moves the focus out of the pane to the items.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LeftKeyLeavesTheAuxiliaryPane()
    {
        var (window, menu) = Show();
        menu.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var auxiliary = (Button)Find<ContentPresenter>(menu, AuxiliaryName).Content;

        _ = auxiliary.Focus();
        var left = PreviewKey(menu, Key.Left, auxiliary);
        var focused = Keyboard.FocusedElement;
        window.Close();

        await Assert.That(left.Handled).IsTrue();
        await Assert.That(focused).IsNotSameReferenceAs(auxiliary);
    }

    /// <summary>Verifies the drop down of the menu opens by the keys of a menu button, and the peer expands and collapses it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerExpandsAndCollapsesThePopup()
    {
        var (window, menu) = Show();
        var peer = (System.Windows.Automation.Peers.RibbonApplicationMenuAutomationPeer)System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(menu)!;
        var provider = (System.Windows.Automation.Provider.IExpandCollapseProvider)peer;

        provider.Expand();
        RibbonMenuScene.Pump();
        var expanded = (menu.IsDropDownOpen, provider.ExpandCollapseState);
        var children = peer.GetChildren()!.Count;
        provider.Collapse();
        var collapsed = (menu.IsDropDownOpen, provider.ExpandCollapseState);
        window.Close();

        await Assert.That(expanded).IsEqualTo((true, System.Windows.Automation.ExpandCollapseState.Expanded));
        await Assert.That(collapsed).IsEqualTo((false, System.Windows.Automation.ExpandCollapseState.Collapsed));
        await Assert.That(children).IsGreaterThanOrEqualTo(ItemCount);
    }

    /// <summary>Waits for the separate popup root to complete layout before sampling screen coordinates.</summary>
    /// <param name="menu">The application menu to open.</param>
    private static void OpenAndArrange(RibbonApplicationMenu menu)
    {
        menu.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var placeholder = Find<Border>(menu, PlaceholderName);
        var toggle = Find<RibbonToggleButton>(menu, PopupToggleName);
        if (!RibbonMenuScene.PumpUntil(() => placeholder.IsArrangeValid && placeholder.ActualHeight > 0 && toggle.IsArrangeValid))
        {
            Window.GetWindow(menu)?.Close();
            throw new TimeoutException("The application menu popup did not finish layout.");
        }
    }

    /// <summary>Shows a menu with items, an auxiliary pane and a footer pane in a window.</summary>
    /// <returns>The window and the menu.</returns>
    private static (Window Window, RibbonApplicationMenu Menu) Show()
    {
        var menu = new RibbonApplicationMenu { Label = Label, AuxiliaryPaneContent = new Button { Content = "aux" }, FooterPaneContent = new Button { Content = "footer" } };
        var first = new RibbonApplicationMenuItem { Header = "Open" };
        _ = first.Items.Add(new RibbonApplicationMenuItem { Header = "Recent" });
        var second = new RibbonApplicationSplitMenuItem { Header = "Save As" };
        _ = second.Items.Add(new RibbonApplicationMenuItem { Header = "Pdf" });
        _ = menu.Items.Add(first);
        _ = menu.Items.Add(second);
        _ = menu.Items.Add(new RibbonApplicationMenuItem { Header = "Print" });
        _ = menu.Items.Add(new RibbonApplicationMenuItem { Header = "Close" });
        var window = new Window { Content = menu, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        RibbonMenuScene.Pump();
        return (window, menu);
    }
}
