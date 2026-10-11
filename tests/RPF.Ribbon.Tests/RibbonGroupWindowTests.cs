// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Opens the drop down of collapsed ribbon groups in a shown window, which is presented by a host without an operating system window.</summary>
[NotInParallel]
public sealed class RibbonGroupWindowTests
{
    /// <summary>The width of the window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 300;

    /// <summary>The label of the button in the group.</summary>
    private const string ButtonLabel = "Paste";

    /// <summary>The header of the group.</summary>
    private const string Header = "Clipboard";

    /// <summary>The binding flags of the internal members.</summary>
    private const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>Verifies the drop down of a collapsed group opens in a popup, shows the header as no tooltip while open, and closes again.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OpensAndClosesTheDropDownOfACollapsedGroup()
    {
        var (window, group) = ShowCollapsed();
        var collapsed = group.IsCollapsed;
        var toolTipWhenClosed = ((FrameworkElement)VisualTreeHelper.GetChild(group, 0)).ToolTip as RibbonToolTip;
        var titleWhenClosed = toolTipWhenClosed?.Title;
        var popup = (Popup)group.Template!.FindName("PART_Popup", group)!;

        group.IsDropDownOpen = true;
        KeyTipScene.Pump();
        var host = RibbonTestSetup.Hosts.FindOwned(window);
        var opened = (group.IsDropDownOpen, popup.IsOpen, host?.IsOpen);
        var toolTipWhenOpen = ((FrameworkElement)VisualTreeHelper.GetChild(group, 0)).ToolTip;

        group.IsDropDownOpen = false;
        var closed = (group.IsDropDownOpen, popup.IsOpen);
        window.Close();

        await Assert.That(collapsed).IsTrue();
        await Assert.That(titleWhenClosed).IsEqualTo(Header);
        await Assert.That(opened).IsEqualTo((true, true, (bool?)true));
        await Assert.That(toolTipWhenOpen).IsNull();
        await Assert.That(closed).IsEqualTo((false, false));
    }

    /// <summary>Verifies a request to dismiss the popups, and the Escape key, close the drop down, and F4 toggles it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DismissingThePopupsAndTheKeysCloseTheDropDown()
    {
        var (window, group) = ShowCollapsed();
        group.IsDropDownOpen = true;
        var openedFirst = group.IsDropDownOpen;
        group.RaiseEvent(new RibbonDismissPopupEventArgs(RibbonDismissPopupMode.Always));
        var afterDismiss = group.IsDropDownOpen;

        group.IsDropDownOpen = true;
        group.RaiseEvent(new KeyEventArgs(Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent });
        var afterEscape = group.IsDropDownOpen;

        group.RaiseEvent(new KeyEventArgs(Key.F4) { RoutedEvent = Keyboard.KeyDownEvent });
        var afterF4 = group.IsDropDownOpen;
        group.RaiseEvent(new KeyEventArgs(Key.F4) { RoutedEvent = Keyboard.KeyDownEvent });
        var afterSecondF4 = group.IsDropDownOpen;
        window.Close();

        await Assert.That(openedFirst).IsTrue();
        await Assert.That(afterDismiss).IsFalse();
        await Assert.That(afterEscape).IsFalse();
        await Assert.That(afterF4).IsTrue();
        await Assert.That(afterSecondF4).IsFalse();
    }

    /// <summary>Verifies the drop down only opens for a collapsed group that is loaded: an expanded group stays closed, and a group not yet loaded opens when it is.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OnlyACollapsedAndLoadedGroupOpens()
    {
        var expanded = new RibbonGroup { Header = Header };
        _ = expanded.Items.Add(new RibbonButton { Label = ButtonLabel });
        var window = new Window { Content = expanded, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        KeyTipScene.Pump();
        expanded.IsDropDownOpen = true;
        var expandedOpen = expanded.IsDropDownOpen;
        window.Close();

        var (laterWindow, later) = CreateCollapsed();
        later.IsDropDownOpen = true;
        var beforeLoad = later.IsDropDownOpen;
        laterWindow.Show();
        KeyTipScene.Pump();
        Prepare(later);
        KeyTipScene.Pump();
        KeyTipScene.Pump();
        var afterLoad = later.IsDropDownOpen;
        laterWindow.Close();

        await Assert.That(expandedOpen).IsFalse();
        await Assert.That(beforeLoad).IsFalse();
        await Assert.That(afterLoad).IsTrue();
    }

    /// <summary>Verifies the key tip of a group is hidden while the group shows its controls, and a collapsed group in the quick access toolbar centers it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PlacesTheKeyTipOfTheGroup()
    {
        var (window, group) = ShowCollapsed();
        var activated = Activate(group);
        var collapsedPlacement = (activated.KeyTipVisibility, activated.KeyTipHorizontalPlacement);
        window.Close();

        var expanded = new RibbonGroup { Header = Header };
        _ = expanded.Items.Add(new RibbonButton { Label = ButtonLabel });
        var hidden = Activate(expanded).KeyTipVisibility;
        SetQuickAccessToolBar(group);
        var inQuickAccessToolBar = Activate(group);

        await Assert.That(collapsedPlacement.KeyTipVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(hidden).IsEqualTo(Visibility.Hidden);
        await Assert.That(inQuickAccessToolBar.KeyTipHorizontalPlacement).IsEqualTo(KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter);
        await Assert.That(inQuickAccessToolBar.KeyTipVerticalPlacement).IsEqualTo(KeyTipVerticalPlacement.KeyTipTopAtTargetCenter);
    }

    /// <summary>Verifies accessing the key tip of a collapsed group opens its drop down and hands the key tips over to the popup.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AccessingTheKeyTipOfACollapsedGroupOpensTheDropDown()
    {
        var (window, group) = ShowCollapsed();
        var accessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent };

        group.RaiseEvent(accessed);
        var open = group.IsDropDownOpen;
        var popup = (Popup)group.Template!.FindName("PART_Popup", group)!;
        var scope = accessed.TargetKeyTipScope;
        var popupChild = popup.Child;
        var handled = accessed.Handled;
        window.Close();

        await Assert.That(open).IsTrue();
        await Assert.That(scope).IsSameReferenceAs(popupChild);
        await Assert.That(handled).IsTrue();
    }

    /// <summary>Verifies the automation peer of the group lists its header, has no scroll pattern and reports the drop down.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TheAutomationPeerOfACollapsedGroupExposesItsHeader()
    {
        var (window, group) = ShowCollapsed();
        var peer = (RibbonGroupAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(group)!;
        var children = peer.GetChildren();
        var header = new List<RibbonGroupHeaderAutomationPeer>();
        foreach (var child in children)
        {
            if (child is RibbonGroupHeaderAutomationPeer headerPeer)
            {
                header.Add(headerPeer);
            }
        }

        var scroll = peer.GetPattern(PatternInterface.Scroll);
        var className = peer.GetClassName();
        var headerName = header.Count > 0 ? header[0].GetName() : null;
        var headerType = header.Count > 0 ? header[0].GetAutomationControlType() : AutomationControlType.Custom;
        var headerContent = header.Count > 0 && header[0].IsContentElement();
        window.Close();

        await Assert.That(header.Count).IsEqualTo(1);
        await Assert.That(scroll).IsNull();
        await Assert.That(className).IsEqualTo(nameof(RibbonGroup));
        await Assert.That(headerType).IsEqualTo(AutomationControlType.Header);
        await Assert.That(headerContent).IsFalse();
        await Assert.That(headerName).IsNotNull();
    }

    /// <summary>Verifies the data peer of a group in a tab supports the expand collapse pattern only while the group is collapsed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TheDataPeerSupportsExpandCollapseOnlyWhileCollapsed()
    {
        var group = new RibbonGroup { Header = Header, GroupSizeDefinitions = [new RibbonGroupSizeDefinition { IsCollapsed = true }] };
        _ = group.Items.Add(new RibbonButton { Label = ButtonLabel });
        RibbonTab tab = new() { Template = new(typeof(RibbonTab)) { Factory = static _ => new ItemsPresenter() } };
        _ = tab.Items.Add(group);
        var window = new Window { Content = tab, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        KeyTipScene.Pump();
        Prepare(group);
        KeyTipScene.Pump();
        window.UpdateLayout();
        KeyTipScene.Pump();
        var tabPeer = new RibbonTabAutomationPeer(tab);
        var dataPeer = new RibbonGroupDataAutomationPeer(group, tabPeer);
        var expandable = dataPeer.GetPattern(PatternInterface.ExpandCollapse);
        var provider = (IExpandCollapseProvider)dataPeer;
        var closed = provider.ExpandCollapseState;
        provider.Expand();
        var expanded = provider.ExpandCollapseState;
        provider.Collapse();
        var collapsedAgain = provider.ExpandCollapseState;
        var scroll = dataPeer.GetPattern(PatternInterface.ScrollItem);
        var type = ((AutomationPeer)dataPeer).GetAutomationControlType();
        window.Close();

        var other = new RibbonGroup();
        var otherPeer = new RibbonGroupDataAutomationPeer(other, new(new RibbonTab()));
        var notExpandable = otherPeer.GetPattern(PatternInterface.ExpandCollapse);

        await Assert.That(expandable).IsSameReferenceAs(dataPeer);
        await Assert.That(closed).IsEqualTo(ExpandCollapseState.Collapsed);
        await Assert.That(expanded).IsEqualTo(ExpandCollapseState.Expanded);
        await Assert.That(collapsedAgain).IsEqualTo(ExpandCollapseState.Collapsed);
        await Assert.That(scroll).IsSameReferenceAs(dataPeer);
        await Assert.That(type).IsEqualTo(AutomationControlType.Group);
        await Assert.That(notExpandable).IsNull();
    }

    /// <summary>Creates a group that is collapsed as soon as its sizes are applied, and a window that is not shown.</summary>
    /// <returns>The window and the group.</returns>
    private static (Window Window, RibbonGroup Group) CreateCollapsed()
    {
        var group = new RibbonGroup { Header = Header };
        group.GroupSizeDefinitions = [new RibbonGroupSizeDefinition { IsCollapsed = true }];
        _ = group.Items.Add(new RibbonButton { Label = ButtonLabel });
        var window = new Window { Content = group, Width = WindowWidth, Height = WindowHeight };
        return (window, group);
    }

    /// <summary>Shows a window with a group that is collapsed.</summary>
    /// <returns>The window and the group.</returns>
    private static (Window Window, RibbonGroup Group) ShowCollapsed()
    {
        var (window, group) = CreateCollapsed();
        window.Show();
        KeyTipScene.Pump();
        Prepare(group);
        KeyTipScene.Pump();
        window.UpdateLayout();
        KeyTipScene.Pump();
        return (window, group);
    }

    /// <summary>Prepares a group the way its tab does when it generates the container of the group.</summary>
    /// <param name="group">The group.</param>
    private static void Prepare(RibbonGroup group) => _ = typeof(RibbonGroup).GetMethod("PrepareRibbonGroup", Internal)!.Invoke(group, null);

    /// <summary>Puts a group in the quick access toolbar.</summary>
    /// <param name="group">The group.</param>
    private static void SetQuickAccessToolBar(RibbonGroup group) =>
        _ = typeof(RibbonControlService).GetMethod("SetIsInQuickAccessToolBar", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [group, true]);

    /// <summary>Raises the event that asks a group where to place its key tip.</summary>
    /// <param name="group">The group.</param>
    /// <returns>The event data after the group handled it.</returns>
    private static ActivatingKeyTipEventArgs Activate(RibbonGroup group)
    {
        var args = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent };
        group.RaiseEvent(args);
        return args;
    }
}
