// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;

namespace RPF.Platform.MacOS;

/// <summary>Maps the control types of the mirror to the roles and subroles of <c>NSAccessibility</c>.</summary>
internal static class MacAccessibilityRoles
{
    /// <summary>Gets the role of a node. The caller holds the store lock.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The role and subrole.</returns>
    internal static MacAccessibilityRole Of(NodeStore store, int slot)
    {
        ref var node = ref store.At(slot);
        if ((node.Flags & AccessibleNodeFlags.Application) != 0)
        {
            return new(MacAccessibilityNames.Application, null);
        }

        if ((node.Flags & AccessibleNodeFlags.Heading) != 0)
        {
            return new(MacAccessibilityNames.Heading, null);
        }

        var parentIsMenu = node.Parent >= 0 && IsMenuLike(store.At(node.Parent).ControlType);
        var parentIsBar = node.Parent >= 0 && IsMenuBar(store, node.Parent);
        var isPassword = (node.Flags & AccessibleNodeFlags.Password) != 0;
        var isDialog = (node.Flags & AccessibleNodeFlags.Dialog) != 0;
        var isMultiLine = (node.States & AccessibleStates.MultiLine) != 0;
        return From(node.ControlType, isPassword, isDialog, isMultiLine, parentIsMenu, parentIsBar);
    }

    /// <summary>Gets the role of a control type.</summary>
    /// <param name="type">The control type.</param>
    /// <param name="isPassword">Whether the element holds a password.</param>
    /// <param name="isDialog">Whether the element is a dialog.</param>
    /// <param name="isMultiLine">Whether a text element holds several lines.</param>
    /// <param name="parentIsMenu">Whether the parent is a menu, a menu bar or a menu item.</param>
    /// <param name="parentIsBar">Whether the parent is a menu bar.</param>
    /// <returns>The role and subrole.</returns>
    internal static MacAccessibilityRole From(AutomationControlType type, bool isPassword, bool isDialog, bool isMultiLine, bool parentIsMenu, bool parentIsBar) =>
        type switch
        {
            AutomationControlType.Button or AutomationControlType.HeaderItem => new(MacAccessibilityNames.Button, null),
            AutomationControlType.SplitButton => new(MacAccessibilityNames.MenuButton, null),
            AutomationControlType.CheckBox => new(MacAccessibilityNames.CheckBox, null),
            AutomationControlType.RadioButton or AutomationControlType.TabItem => new(MacAccessibilityNames.RadioButton, null),
            AutomationControlType.ComboBox => new(MacAccessibilityNames.ComboBox, null),
            AutomationControlType.Edit => EditRole(isPassword, isMultiLine),
            AutomationControlType.Document => new(MacAccessibilityNames.TextArea, null),
            AutomationControlType.Hyperlink => new(MacAccessibilityNames.Link, null),
            AutomationControlType.Image => new(MacAccessibilityNames.Image, null),
            AutomationControlType.Text => new(MacAccessibilityNames.StaticText, null),
            AutomationControlType.List => new(MacAccessibilityNames.List, MacAccessibilityNames.ContentList),
            AutomationControlType.ListItem or AutomationControlType.DataItem => new(MacAccessibilityNames.Row, MacAccessibilityNames.TableRow),
            AutomationControlType.Tree => new(MacAccessibilityNames.Outline, null),
            AutomationControlType.TreeItem => new(MacAccessibilityNames.Row, MacAccessibilityNames.OutlineRow),
            AutomationControlType.DataGrid or AutomationControlType.Table => new(MacAccessibilityNames.Table, null),
            AutomationControlType.Menu => new(parentIsMenu ? MacAccessibilityNames.Menu : MacAccessibilityNames.MenuBar, null),
            AutomationControlType.MenuBar => new(MacAccessibilityNames.MenuBar, null),
            AutomationControlType.MenuItem => new(parentIsBar ? MacAccessibilityNames.MenuBarItem : MacAccessibilityNames.MenuItem, null),
            AutomationControlType.ProgressBar => new(MacAccessibilityNames.ProgressIndicator, null),
            AutomationControlType.ScrollBar => new(MacAccessibilityNames.ScrollBar, null),
            AutomationControlType.Slider => new(MacAccessibilityNames.Slider, null),
            AutomationControlType.Spinner => new(MacAccessibilityNames.Incrementor, null),
            AutomationControlType.Tab => new(MacAccessibilityNames.TabGroup, null),
            AutomationControlType.ToolBar => new(MacAccessibilityNames.Toolbar, null),
            AutomationControlType.ToolTip => new(MacAccessibilityNames.HelpTag, null),
            AutomationControlType.Thumb => new(MacAccessibilityNames.ValueIndicator, null),
            AutomationControlType.Separator => new(MacAccessibilityNames.Splitter, null),
            AutomationControlType.Window => new(MacAccessibilityNames.Window, isDialog ? MacAccessibilityNames.Dialog : MacAccessibilityNames.StandardWindow),
            _ => new(MacAccessibilityNames.Group, null),
        };

    /// <summary>Tells whether a role carries its name as the title, as AppKit does for buttons, menu items and windows; other roles carry it as the label.</summary>
    /// <param name="role">The role.</param>
    /// <returns>Whether the name is the title.</returns>
    internal static bool HasTitle(string role) =>
        role is MacAccessibilityNames.Button or MacAccessibilityNames.MenuButton or MacAccessibilityNames.CheckBox or MacAccessibilityNames.RadioButton
            or MacAccessibilityNames.MenuItem or MacAccessibilityNames.MenuBarItem or MacAccessibilityNames.Window or MacAccessibilityNames.Link;

    /// <summary>Gets the role of an edit element.</summary>
    /// <param name="isPassword">Whether the element holds a password.</param>
    /// <param name="isMultiLine">Whether the element holds several lines.</param>
    /// <returns>The role and subrole.</returns>
    private static MacAccessibilityRole EditRole(bool isPassword, bool isMultiLine)
    {
        if (isPassword)
        {
            return new(MacAccessibilityNames.TextField, MacAccessibilityNames.SecureTextField);
        }

        return new(isMultiLine ? MacAccessibilityNames.TextArea : MacAccessibilityNames.TextField, null);
    }

    /// <summary>Tells whether a control type is a menu, a menu bar or a menu item.</summary>
    /// <param name="type">The control type.</param>
    /// <returns>Whether it is.</returns>
    private static bool IsMenuLike(AutomationControlType type) => type is AutomationControlType.Menu or AutomationControlType.MenuItem or AutomationControlType.MenuBar;

    /// <summary>Tells whether a node is a menu bar: a menu bar, or a menu that is not inside another menu.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>Whether it is a menu bar.</returns>
    private static bool IsMenuBar(NodeStore store, int slot)
    {
        ref var node = ref store.At(slot);
        if (node.ControlType == AutomationControlType.MenuBar)
        {
            return true;
        }

        return node.ControlType == AutomationControlType.Menu && !(node.Parent >= 0 && IsMenuLike(store.At(node.Parent).ControlType));
    }
}
