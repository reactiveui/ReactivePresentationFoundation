// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the members of the button, menu item, progress bar, scroll viewer, window and combo box peers that WPF defines and that RPF lacked.</summary>
[NotInParallel]
public sealed class ControlPeerParityTests
{
    /// <summary>The width the hosted controls are laid out in.</summary>
    private const double SurfaceWidth = 500;

    /// <summary>The height the hosted controls are laid out in.</summary>
    private const double SurfaceHeight = 300;

    /// <summary>The name of the template part that shows the submenu.</summary>
    private const string PopupName = "PART_Popup";

    /// <summary>The name of the command the button peer tests use.</summary>
    private const string CommandName = "Copy";

    /// <summary>The text of the command the button peer tests use.</summary>
    private const string CommandText = "Ctrl+C";

    /// <summary>The title the window peer tests use.</summary>
    private const string WindowTitle = "Peer window";

    /// <summary>The value of a progress bar that is not indeterminate.</summary>
    private const double ProgressValue = 25;

    /// <summary>The number of menu items, and the position of the last one, when separators are not counted.</summary>
    private const int ItemCount = 2;

    /// <summary>The position the automation property assigns to an item.</summary>
    private const int ExplicitPosition = 7;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies deterministic text dimensions.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A button takes its automation id from the name of its command when it has no id of its own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonAutomationIdComesFromTheCommandName()
    {
        var button = new Button { Command = new RoutedUICommand(CommandText, CommandName, typeof(ControlPeerParityTests)) };
        var peer = new ButtonAutomationPeer(button);

        await Assert.That(peer.GetAutomationId()).IsEqualTo(CommandName);

        AutomationProperties.SetAutomationId(button, "explicit");

        await Assert.That(peer.GetAutomationId()).IsEqualTo("explicit");
    }

    /// <summary>A button takes its accelerator key from the text of a routed UI command.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonAcceleratorKeyComesFromTheCommandText()
    {
        var button = new Button { Command = new RoutedUICommand(CommandText, CommandName, typeof(ControlPeerParityTests)) };
        var plain = new Button { Command = new RoutedCommand(CommandName, typeof(ControlPeerParityTests)) };
        var explicitKey = new Button { Command = button.Command };
        AutomationProperties.SetAcceleratorKey(explicitKey, "F5");

        await Assert.That(new ButtonAutomationPeer(button).GetAcceleratorKey()).IsEqualTo(CommandText);
        await Assert.That(new ButtonAutomationPeer(plain).GetAcceleratorKey()).IsEqualTo(string.Empty);
        await Assert.That(new ButtonAutomationPeer(explicitKey).GetAcceleratorKey()).IsEqualTo("F5");
    }

    /// <summary>A button without content is named by the text of its command, and a string content loses its access key marker.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonNameUsesTheCommandTextAndDropsTheAccessKeyMarker()
    {
        var empty = new Button { Command = new RoutedUICommand(CommandText, CommandName, typeof(ControlPeerParityTests)) };
        var marked = new Button { Content = "_Save" };

        await Assert.That(new ButtonAutomationPeer(empty).GetName()).IsEqualTo(CommandText);
        await Assert.That(new ButtonAutomationPeer(marked).GetName()).IsEqualTo("Save");
    }

    /// <summary>An element takes its help text from a string tool tip and its automation id from its uid.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementHelpTextComesFromTheToolTipAndTheIdFromTheUid()
    {
        var border = new Border { ToolTip = "Tip", Uid = "uid1" };
        var peer = new FrameworkElementAutomationPeer(border);

        await Assert.That(peer.GetHelpText()).IsEqualTo("Tip");
        await Assert.That(peer.GetAutomationId()).IsEqualTo("uid1");

        border.Name = "named";

        await Assert.That(peer.GetAutomationId()).IsEqualTo("uid1");

        border.Uid = string.Empty;

        await Assert.That(peer.GetAutomationId()).IsEqualTo("named");
    }

    /// <summary>A progress bar offers the range value pattern only while it is determinate, and it reports no change steps.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProgressBarOffersRangeValueOnlyWhileDeterminate()
    {
        var bar = new ProgressBar { Value = ProgressValue };
        var peer = new ProgressBarAutomationPeer(bar);

        var provider = (IRangeValueProvider?)peer.GetPattern(PatternInterface.RangeValue);

        await Assert.That(provider).IsNotNull();
        await Assert.That(provider!.IsReadOnly).IsTrue();
        await Assert.That(double.IsNaN(provider.LargeChange)).IsTrue();
        await Assert.That(double.IsNaN(provider.SmallChange)).IsTrue();
        await Assert.That(provider.Value).IsEqualTo(ProgressValue);
        await Assert.That(() => provider.SetValue(1)).ThrowsExactly<InvalidOperationException>();

        bar.IsIndeterminate = true;

        await Assert.That(peer.GetPattern(PatternInterface.RangeValue)).IsNull();
    }

    /// <summary>A menu item exposes the patterns of its role: invoke for an item, expand and collapse for a header, toggle when checkable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MenuItemPatternsFollowTheRole()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var (menu, header, leaf) = CreateMenu();
            var check = new MenuItem { Header = "Check", IsCheckable = true };
            _ = header.Items.Add(check);
            var owner = new Window { Content = menu };
            owner.Show();
            menu.Measure(new(SurfaceWidth, SurfaceHeight));
            var headerPeer = new MenuItemAutomationPeer(header);
            var leafPeer = new MenuItemAutomationPeer(leaf);
            var checkPeer = new MenuItemAutomationPeer(check);
            var observed = (
                HeaderRole: header.Role,
                LeafRole: leaf.Role,
                HeaderExpand: headerPeer.GetPattern(PatternInterface.ExpandCollapse) is not null,
                HeaderInvoke: headerPeer.GetPattern(PatternInterface.Invoke) is not null,
                LeafExpand: leafPeer.GetPattern(PatternInterface.ExpandCollapse) is not null,
                LeafInvoke: leafPeer.GetPattern(PatternInterface.Invoke) is not null,
                LeafToggle: leafPeer.GetPattern(PatternInterface.Toggle) is not null,
                CheckToggle: checkPeer.GetPattern(PatternInterface.Toggle) is not null,
                LeafState: ((IExpandCollapseProvider)headerPeer).ExpandCollapseState);
            owner.Close();
            return observed;
        });

        await Assert.That(result.HeaderRole).IsEqualTo(MenuItemRole.TopLevelHeader);
        await Assert.That(result.LeafRole).IsEqualTo(MenuItemRole.SubmenuItem);
        await Assert.That(result.HeaderExpand).IsTrue();
        await Assert.That(result.HeaderInvoke).IsFalse();
        await Assert.That(result.LeafExpand).IsFalse();
        await Assert.That(result.LeafInvoke).IsTrue();
        await Assert.That(result.LeafToggle).IsFalse();
        await Assert.That(result.CheckToggle).IsTrue();
        await Assert.That(result.LeafState).IsEqualTo(ExpandCollapseState.Collapsed);
    }

    /// <summary>The children of an expanded menu item are the peers of its item containers, which are not visual children because they live in a popup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenSubmenuItemsAreChildrenOfTheMenuItemPeer()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var (menu, header, leaf) = CreateMenu();
            var owner = new Window { Content = menu };
            owner.Show();
            menu.Measure(new(SurfaceWidth, SurfaceHeight));
            var peer = (MenuItemAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(header)!;
            var provider = (IExpandCollapseProvider)peer;
            var closedChildren = peer.GetChildren().Count;
            provider.Expand();
            var openState = provider.ExpandCollapseState;
            var openChildren = peer.GetChildren();
            var leafIsChild = openChildren is [UIElementAutomationPeer { Owner: var childOwner }] && ReferenceEquals(childOwner, leaf);
            provider.Collapse();
            var closedAgain = provider.ExpandCollapseState;
            owner.Close();
            return (closedChildren, openState, openChildren.Count, leafIsChild, closedAgain);
        });

        await Assert.That(result.openState).IsEqualTo(ExpandCollapseState.Expanded);
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.leafIsChild).IsTrue();
        await Assert.That(result.closedAgain).IsEqualTo(ExpandCollapseState.Collapsed);
    }

    /// <summary>Position and size in a menu do not count separators.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MenuItemPositionAndSizeSkipSeparators()
    {
        var menu = new Menu();
        var first = new MenuItem { Header = "One" };
        var second = new MenuItem { Header = "Two" };
        _ = menu.Items.Add(first);
        _ = menu.Items.Add(new Separator());
        _ = menu.Items.Add(second);

        var firstPeer = new MenuItemAutomationPeer(first);
        var secondPeer = new MenuItemAutomationPeer(second);

        await Assert.That(firstPeer.GetPositionInSet()).IsEqualTo(1);
        await Assert.That(secondPeer.GetPositionInSet()).IsEqualTo(ItemCount);
        await Assert.That(firstPeer.GetSizeOfSet()).IsEqualTo(ItemCount);
        await Assert.That(secondPeer.GetSizeOfSet()).IsEqualTo(ItemCount);

        AutomationProperties.SetPositionInSet(second, ExplicitPosition);

        await Assert.That(secondPeer.GetPositionInSet()).IsEqualTo(ExplicitPosition);
    }

    /// <summary>The access key of an item in the menu bar is prefixed with Alt, and that of a submenu item is not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MenuItemAccessKeyHasTheAltPrefixInTheMenuBar()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var (menu, header, leaf) = CreateMenu();
            AutomationProperties.SetAccessKey(header, "F");
            AutomationProperties.SetAccessKey(leaf, "O");
            var owner = new Window { Content = menu };
            owner.Show();
            menu.Measure(new(SurfaceWidth, SurfaceHeight));
            var observed = (new MenuItemAutomationPeer(header).GetAccessKey(), new MenuItemAutomationPeer(leaf).GetAccessKey());
            owner.Close();
            return observed;
        });

        await Assert.That(result).IsEqualTo(("Alt+F", "O"));
    }

    /// <summary>Invoking, toggling and expanding through a menu item peer act on the item and reject operations the role does not allow.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MenuItemProvidersActOnTheItemAndRejectWrongOperations()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var (menu, header, leaf) = CreateMenu();
            var check = new MenuItem { Header = "Check", IsCheckable = true };
            _ = header.Items.Add(check);
            var owner = new Window { Content = menu };
            owner.Show();
            menu.Measure(new(SurfaceWidth, SurfaceHeight));
            var clicks = 0;
            leaf.Click += (_, _) => clicks++;
            var checkProvider = (IToggleProvider)new MenuItemAutomationPeer(check);
            checkProvider.Toggle();
            var toggled = (check.IsChecked, checkProvider.ToggleState);
            var leafThrows = false;
            try
            {
                ((IExpandCollapseProvider)new MenuItemAutomationPeer(leaf)).Expand();
            }
            catch (InvalidOperationException)
            {
                leafThrows = true;
            }

            var toggleThrows = false;
            try
            {
                ((IToggleProvider)new MenuItemAutomationPeer(leaf)).Toggle();
            }
            catch (InvalidOperationException)
            {
                toggleThrows = true;
            }

            owner.Close();
            return (toggled, leafThrows, toggleThrows);
        });

        await Assert.That(result.toggled).IsEqualTo((true, ToggleState.On));
        await Assert.That(result.leafThrows).IsTrue();
        await Assert.That(result.toggleThrows).IsTrue();
    }

    /// <summary>A scroll viewer is a control element, except one that is part of a control template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScrollViewerInATemplateIsNotAControlElement()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var standalone = new ScrollViewer();
            var button = new Button { Template = new(typeof(Button)) { Factory = static _ => new ScrollViewer() } };
            _ = button.ApplyTemplate();
            var templated = (ScrollViewer)VisualTreeHelper.GetChild(button, 0);
            var observed = (
                new ScrollViewerAutomationPeer(standalone).IsControlElement(),
                new ScrollViewerAutomationPeer(templated).IsControlElement());
            return observed;
        });

        await Assert.That(result).IsEqualTo((true, false));
    }

    /// <summary>A window is a dialog when shown as one or when its automation property says so, and it is named by its title.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowIsADialogOnlyWhenTheAutomationPropertyOrTheShowModeSaysSo()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var window = new Window { Title = WindowTitle };
            var peer = new WindowAutomationPeer(window);
            var byDefault = peer.IsDialog();
            AutomationProperties.SetIsDialog(window, true);
            var explicitTrue = peer.IsDialog();
            AutomationProperties.SetIsDialog(window, false);
            var explicitFalse = peer.IsDialog();
            return (byDefault, explicitTrue, explicitFalse, peer.GetName());
        });

        await Assert.That(result).IsEqualTo((false, true, false, WindowTitle));
    }

    /// <summary>A combo box offers the value pattern only when it is editable, and the text box of an editable one is its first child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComboBoxValuePatternAndEditableChildFollowEditability()
    {
        var result = await PopupTests.OnUiThread(static _ =>
        {
            var combo = new ComboBox { IsEditable = true, Text = "typed" };
            var owner = new Window { Content = combo };
            owner.Show();
            combo.Measure(new(SurfaceWidth, SurfaceHeight));
            var peer = new ComboBoxAutomationPeer(combo);
            var editableValue = ((IValueProvider?)peer.GetPattern(PatternInterface.Value))?.Value;
            var firstChildIsText = peer.GetChildren() is [{ } first, ..] && first is TextBoxAutomationPeer;
            combo.IsEditable = false;
            combo.Measure(new(SurfaceWidth, SurfaceHeight));
            var readOnlyOffersValue = peer.GetPattern(PatternInterface.Value) is not null;
            var expand = peer.GetPattern(PatternInterface.ExpandCollapse) is not null;
            owner.Close();
            return (editableValue, firstChildIsText, readOnlyOffersValue, expand);
        });

        await Assert.That(result.editableValue).IsEqualTo("typed");
        await Assert.That(result.firstChildIsText).IsTrue();
        await Assert.That(result.readOnlyOffersValue).IsFalse();
        await Assert.That(result.expand).IsTrue();
    }

    /// <summary>A combo box that cannot take the focus reports it instead of silently doing nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComboBoxSetFocusThrowsWhenTheControlIsNotFocusable()
    {
        var combo = new ComboBox { Focusable = false };
        var peer = new ComboBoxAutomationPeer(combo);

        await Assert.That(() => peer.SetFocus()).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Creates a menu with one header that has one item.</summary>
    /// <returns>The menu, the header and the item.</returns>
    private static (Menu Menu, MenuItem Header, MenuItem Leaf) CreateMenu()
    {
        var menu = new Menu();
        var header = new MenuItem { Header = "File", Template = new(typeof(MenuItem)) { Factory = CreateTree } };
        var leaf = new MenuItem { Header = "Open" };
        _ = header.Items.Add(leaf);
        _ = menu.Items.Add(header);
        return (menu, header, leaf);
    }

    /// <summary>Creates the template tree: a panel with the popup part, whose child shows the items.</summary>
    /// <param name="owner">The menu item.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTree(Control owner)
    {
        var popup = new Popup { Name = PopupName, Child = new Border { Child = new ItemsPresenter() } };
        var root = new Grid();
        _ = root.Children.Add(new Border());
        _ = root.Children.Add(popup);
        return root;
    }
}
