// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the mapping of the control types of the mirror to the roles, subroles, labels, titles and values of NSAccessibility.</summary>
public sealed class MacAccessibilityRolesTests
{
    /// <summary>The name of the nodes the tests make.</summary>
    private const string Name = "Save";

    /// <summary>The description of a node.</summary>
    private const string Help = "Saves the file";

    /// <summary>The value of a slider.</summary>
    private const double SliderValue = 3;

    /// <summary>A button is a push button whose name is its title, not its label.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ButtonHasButtonRoleAndTitle()
    {
        var store = MacAccessibilityNodes.Create();
        var button = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Button, Name);
        store.At(button).Description = Help;
        await Assert.That(MacAccessibilityRoles.Of(store, button)).IsEqualTo(new(MacAccessibilityNames.Button, null));
        await Assert.That(MacAccessibilityProperties.Title(store, button)).IsEqualTo(Name);
        await Assert.That(MacAccessibilityProperties.Label(store, button)).IsNull();
        await Assert.That(MacAccessibilityProperties.Help(store, button)).IsEqualTo(Help);
    }

    /// <summary>A text box is a text field, a multi-line one is a text area and a password box is a secure text field.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EditRolesFollowLinesAndPassword()
    {
        var store = MacAccessibilityNodes.Create();
        var single = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Edit, Name);
        var multi = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Edit, Name);
        var secret = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Edit, Name);
        store.At(multi).States |= AccessibleStates.MultiLine;
        store.At(secret).Flags |= AccessibleNodeFlags.Password;
        await Assert.That(MacAccessibilityRoles.Of(store, single).Role).IsEqualTo(MacAccessibilityNames.TextField);
        await Assert.That(MacAccessibilityRoles.Of(store, multi).Role).IsEqualTo(MacAccessibilityNames.TextArea);
        await Assert.That(MacAccessibilityRoles.Of(store, secret)).IsEqualTo(new(MacAccessibilityNames.TextField, MacAccessibilityNames.SecureTextField));
        await Assert.That(MacAccessibilityProperties.Label(store, single)).IsEqualTo(Name);
    }

    /// <summary>The window node is a window, a dialog is told apart by its subrole and the application root is the application.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowDialogAndApplicationRoles()
    {
        var store = MacAccessibilityNodes.Create();
        var window = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Window, Name);
        var dialog = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Window, Name);
        store.At(dialog).Flags |= AccessibleNodeFlags.Dialog;
        store.At(NodeStore.RootSlot).Flags |= AccessibleNodeFlags.Application;
        await Assert.That(MacAccessibilityRoles.Of(store, window)).IsEqualTo(new(MacAccessibilityNames.Window, MacAccessibilityNames.StandardWindow));
        await Assert.That(MacAccessibilityRoles.Of(store, dialog)).IsEqualTo(new(MacAccessibilityNames.Window, MacAccessibilityNames.Dialog));
        await Assert.That(MacAccessibilityRoles.Of(store, NodeStore.RootSlot).Role).IsEqualTo(MacAccessibilityNames.Application);
    }

    /// <summary>A menu item below a menu bar is a menu bar item; below a menu it is a menu item, and a menu inside a menu is a menu.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MenuRolesFollowTheParent()
    {
        var store = MacAccessibilityNodes.Create();
        var bar = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Menu, "bar");
        var barItem = MacAccessibilityNodes.Add(store, bar, AutomationControlType.MenuItem, "Entry");
        var popup = MacAccessibilityNodes.Add(store, barItem, AutomationControlType.Menu, "popup");
        var item = MacAccessibilityNodes.Add(store, popup, AutomationControlType.MenuItem, "Open");
        await Assert.That(MacAccessibilityRoles.Of(store, bar).Role).IsEqualTo(MacAccessibilityNames.MenuBar);
        await Assert.That(MacAccessibilityRoles.Of(store, barItem).Role).IsEqualTo(MacAccessibilityNames.MenuBarItem);
        await Assert.That(MacAccessibilityRoles.Of(store, popup).Role).IsEqualTo(MacAccessibilityNames.Menu);
        await Assert.That(MacAccessibilityRoles.Of(store, item).Role).IsEqualTo(MacAccessibilityNames.MenuItem);
        await Assert.That(MacAccessibilityProperties.Title(store, item)).IsEqualTo("Open");
    }

    /// <summary>Lists, tree items, tabs, sliders and the other control types map to their AppKit counterparts.</summary>
    /// <param name="type">The control type.</param>
    /// <param name="role">The expected role.</param>
    /// <param name="subrole">The expected subrole, or null.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(AutomationControlType.CheckBox, MacAccessibilityNames.CheckBox, null)]
    [Arguments(AutomationControlType.RadioButton, MacAccessibilityNames.RadioButton, null)]
    [Arguments(AutomationControlType.TabItem, MacAccessibilityNames.RadioButton, null)]
    [Arguments(AutomationControlType.Tab, MacAccessibilityNames.TabGroup, null)]
    [Arguments(AutomationControlType.List, MacAccessibilityNames.List, MacAccessibilityNames.ContentList)]
    [Arguments(AutomationControlType.ListItem, MacAccessibilityNames.Row, MacAccessibilityNames.TableRow)]
    [Arguments(AutomationControlType.Tree, MacAccessibilityNames.Outline, null)]
    [Arguments(AutomationControlType.TreeItem, MacAccessibilityNames.Row, MacAccessibilityNames.OutlineRow)]
    [Arguments(AutomationControlType.DataGrid, MacAccessibilityNames.Table, null)]
    [Arguments(AutomationControlType.Slider, MacAccessibilityNames.Slider, null)]
    [Arguments(AutomationControlType.ProgressBar, MacAccessibilityNames.ProgressIndicator, null)]
    [Arguments(AutomationControlType.ScrollBar, MacAccessibilityNames.ScrollBar, null)]
    [Arguments(AutomationControlType.Spinner, MacAccessibilityNames.Incrementor, null)]
    [Arguments(AutomationControlType.ComboBox, MacAccessibilityNames.ComboBox, null)]
    [Arguments(AutomationControlType.Text, MacAccessibilityNames.StaticText, null)]
    [Arguments(AutomationControlType.Hyperlink, MacAccessibilityNames.Link, null)]
    [Arguments(AutomationControlType.Image, MacAccessibilityNames.Image, null)]
    [Arguments(AutomationControlType.ToolBar, MacAccessibilityNames.Toolbar, null)]
    [Arguments(AutomationControlType.Separator, MacAccessibilityNames.Splitter, null)]
    [Arguments(AutomationControlType.Pane, MacAccessibilityNames.Group, null)]
    [Arguments(AutomationControlType.Custom, MacAccessibilityNames.Group, null)]
    public async Task ControlTypesMapToRoles(AutomationControlType type, string role, string? subrole)
    {
        var mapped = MacAccessibilityRoles.From(type, false, false, false, false, false);
        await Assert.That(mapped).IsEqualTo(new(role, subrole));
    }

    /// <summary>A heading node is a heading whatever its control type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeadingFlagWinsOverControlType()
    {
        var store = MacAccessibilityNodes.Create();
        var heading = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Text, Name);
        store.At(heading).Flags |= AccessibleNodeFlags.Heading;
        await Assert.That(MacAccessibilityRoles.Of(store, heading).Role).IsEqualTo(MacAccessibilityNames.Heading);
    }

    /// <summary>A static text answers its text as the value and has no label; a check box answers 1 when on and 2 when mixed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValuesFollowTheRole()
    {
        var store = MacAccessibilityNodes.Create();
        var label = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Text, Name);
        var on = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.CheckBox, Name);
        var mixed = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.CheckBox, Name);
        var off = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.CheckBox, Name);
        var slider = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Slider, Name);
        store.At(on).States |= AccessibleStates.Checkable | AccessibleStates.Checked;
        store.At(mixed).States |= AccessibleStates.Checkable | AccessibleStates.Indeterminate;
        MacAccessibilityNodes.MakeRange(store, slider, SliderValue, 0, SliderValue * SliderValue, 1);
        await Assert.That(MacAccessibilityProperties.Value(store, label)).IsEqualTo(MacAccessibilityValue.OfText(Name));
        await Assert.That(MacAccessibilityProperties.Label(store, label)).IsNull();
        await Assert.That(MacAccessibilityProperties.Value(store, on)).IsEqualTo(MacAccessibilityValue.OfNumber(MacAccessibilityProperties.CheckedValue));
        await Assert.That(MacAccessibilityProperties.Value(store, mixed)).IsEqualTo(MacAccessibilityValue.OfNumber(MacAccessibilityProperties.MixedValue));
        await Assert.That(MacAccessibilityProperties.Value(store, off)).IsEqualTo(MacAccessibilityValue.OfNumber(0));
        await Assert.That(MacAccessibilityProperties.Value(store, slider)).IsEqualTo(MacAccessibilityValue.OfNumber(SliderValue));
    }

    /// <summary>A password is answered as bullets and an element without text answers no value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PasswordValueIsHiddenAndEmptyEditHasNone()
    {
        var store = MacAccessibilityNodes.Create();
        var secret = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Edit, Name);
        var empty = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.Edit, Name);
        store.At(secret).Flags |= AccessibleNodeFlags.Password;
        MacAccessibilityNodes.MakeText(store, secret, "abc", 0, 0, 0);
        var value = MacAccessibilityProperties.Value(store, secret);
        await Assert.That(value.Text).IsEqualTo("•••");
        await Assert.That(MacAccessibilityProperties.Value(store, empty)).IsEqualTo(MacAccessibilityValue.None);
    }

    /// <summary>The state properties follow the state set of the node, and the focus follows the table.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnabledFocusedSelectedAndExpandedFollowStates()
    {
        var store = MacAccessibilityNodes.Create();
        var item = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.TreeItem, Name);
        var other = MacAccessibilityNodes.Add(store, NodeStore.RootSlot, AutomationControlType.TreeItem, Name);
        store.At(item).States |= AccessibleStates.Selected | AccessibleStates.Expandable | AccessibleStates.Expanded | AccessibleStates.Vertical;
        store.At(other).States &= ~AccessibleStates.Enabled;
        store.FocusedSlot = item;
        await Assert.That(MacAccessibilityProperties.IsEnabled(store, item)).IsTrue();
        await Assert.That(MacAccessibilityProperties.IsEnabled(store, other)).IsFalse();
        await Assert.That(MacAccessibilityProperties.IsFocused(store, item)).IsTrue();
        await Assert.That(MacAccessibilityProperties.IsFocused(store, other)).IsFalse();
        await Assert.That(MacAccessibilityProperties.IsSelected(store, item)).IsTrue();
        await Assert.That(MacAccessibilityProperties.TryGetExpansion(store, item, out var expanded) && expanded).IsTrue();
        await Assert.That(MacAccessibilityProperties.TryGetExpansion(store, other, out _)).IsFalse();
        await Assert.That(MacAccessibilityProperties.Orientation(store, item)).IsEqualTo(1);
    }
}
