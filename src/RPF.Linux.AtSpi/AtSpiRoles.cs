// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;

namespace RPF.Linux.AtSpi;

/// <summary>Maps automation control types to AT-SPI role numbers and role names. The numbers come from <c>atspi-constants.h</c>.</summary>
internal static class AtSpiRoles
{
    /// <summary>The role of a calendar.</summary>
    internal const uint Calendar = 5;

    /// <summary>The role of a check box.</summary>
    internal const uint CheckBox = 7;

    /// <summary>The role of a menu item that can be checked.</summary>
    internal const uint CheckMenuItem = 8;

    /// <summary>The role of a combo box.</summary>
    internal const uint ComboBox = 11;

    /// <summary>The role of a dialog.</summary>
    internal const uint Dialog = 16;

    /// <summary>The role of a filler, used for a thumb.</summary>
    internal const uint Filler = 20;

    /// <summary>The role of a top-level window.</summary>
    internal const uint Frame = 23;

    /// <summary>The role of an image.</summary>
    internal const uint Image = 27;

    /// <summary>The role of a text label.</summary>
    internal const uint Label = 29;

    /// <summary>The role of a list.</summary>
    internal const uint List = 31;

    /// <summary>The role of a list item.</summary>
    internal const uint ListItem = 32;

    /// <summary>The role of a menu.</summary>
    internal const uint Menu = 33;

    /// <summary>The role of a menu bar.</summary>
    internal const uint MenuBar = 34;

    /// <summary>The role of a menu item.</summary>
    internal const uint MenuItem = 35;

    /// <summary>The role of a page tab.</summary>
    internal const uint PageTab = 37;

    /// <summary>The role of a page tab list.</summary>
    internal const uint PageTabList = 38;

    /// <summary>The role of a panel.</summary>
    internal const uint Panel = 39;

    /// <summary>The role of a password entry.</summary>
    internal const uint PasswordText = 40;

    /// <summary>The role of a progress bar.</summary>
    internal const uint ProgressBar = 42;

    /// <summary>The role of a push button.</summary>
    internal const uint PushButton = 43;

    /// <summary>The role of a radio button.</summary>
    internal const uint RadioButton = 44;

    /// <summary>The role of a scroll bar.</summary>
    internal const uint ScrollBar = 48;

    /// <summary>The role of a separator.</summary>
    internal const uint Separator = 50;

    /// <summary>The role of a slider.</summary>
    internal const uint Slider = 51;

    /// <summary>The role of a spin button.</summary>
    internal const uint SpinButton = 52;

    /// <summary>The role of a status bar.</summary>
    internal const uint StatusBar = 54;

    /// <summary>The role of a table.</summary>
    internal const uint Table = 55;

    /// <summary>The role of a table cell.</summary>
    internal const uint TableCell = 56;

    /// <summary>The role of a table column header.</summary>
    internal const uint ColumnHeader = 57;

    /// <summary>The role of a tool bar.</summary>
    internal const uint ToolBar = 63;

    /// <summary>The role of a tool tip.</summary>
    internal const uint ToolTip = 64;

    /// <summary>The role of a tree.</summary>
    internal const uint Tree = 65;

    /// <summary>The role of an unknown element.</summary>
    internal const uint Unknown = 67;

    /// <summary>The role of the application root.</summary>
    internal const uint Application = 75;

    /// <summary>The role of a text entry.</summary>
    internal const uint Entry = 79;

    /// <summary>The role of a document.</summary>
    internal const uint DocumentFrame = 82;

    /// <summary>The role of a heading.</summary>
    internal const uint Heading = 83;

    /// <summary>The role of a link.</summary>
    internal const uint Link = 88;

    /// <summary>The role of a tree item.</summary>
    internal const uint TreeItem = 91;

    /// <summary>The role of a group.</summary>
    internal const uint Grouping = 99;

    /// <summary>The role of a title bar.</summary>
    internal const uint TitleBar = 104;

    /// <summary>The role of a button that opens a menu.</summary>
    internal const uint PushButtonMenu = 129;

    /// <summary>The role of a header.</summary>
    internal const uint Header = 71;

    /// <summary>The first role number past the end of the name table.</summary>
    private const int RoleCount = 130;

    /// <summary>The role names, indexed by role number.</summary>
    private static readonly string[] Names = BuildNames();

    /// <summary>Gets the role of a node.</summary>
    /// <param name="store">The nodes. The caller holds the store lock.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The role number.</returns>
    internal static uint Of(NodeStore store, int slot)
    {
        ref var node = ref store.At(slot);
        if ((node.Flags & AccessibleNodeFlags.Application) != 0)
        {
            return Application;
        }

        if ((node.Flags & AccessibleNodeFlags.Heading) != 0)
        {
            return Heading;
        }

        var parentIsMenu = node.Parent >= 0 && store.At(node.Parent).ControlType is AutomationControlType.Menu or AutomationControlType.MenuItem;
        var isPassword = (node.Flags & AccessibleNodeFlags.Password) != 0;
        var isDialog = (node.Flags & AccessibleNodeFlags.Dialog) != 0;
        var isCheckable = (node.Flags & AccessibleNodeFlags.Checkable) != 0;
        return From(node.ControlType, isPassword, isDialog, isCheckable, parentIsMenu);
    }

    /// <summary>Gets the role of a control type.</summary>
    /// <param name="type">The control type.</param>
    /// <param name="isPassword">Whether the element holds a password.</param>
    /// <param name="isDialog">Whether the element is a dialog.</param>
    /// <param name="isCheckable">Whether a menu item can be checked.</param>
    /// <param name="parentIsMenu">Whether the parent is a menu or a menu item, which tells a popup menu from a menu bar.</param>
    /// <returns>The role number.</returns>
    internal static uint From(AutomationControlType type, bool isPassword, bool isDialog, bool isCheckable, bool parentIsMenu) => type switch
    {
        AutomationControlType.Button => PushButton,
        AutomationControlType.SplitButton => PushButtonMenu,
        AutomationControlType.Calendar => Calendar,
        AutomationControlType.CheckBox => CheckBox,
        AutomationControlType.ComboBox => ComboBox,
        AutomationControlType.Edit => isPassword ? PasswordText : Entry,
        AutomationControlType.Hyperlink => Link,
        AutomationControlType.Image => Image,
        AutomationControlType.ListItem => ListItem,
        AutomationControlType.List => List,
        AutomationControlType.Menu => parentIsMenu ? Menu : MenuBar,
        AutomationControlType.MenuBar => MenuBar,
        AutomationControlType.MenuItem => isCheckable ? CheckMenuItem : MenuItem,
        AutomationControlType.ProgressBar => ProgressBar,
        AutomationControlType.RadioButton => RadioButton,
        AutomationControlType.ScrollBar => ScrollBar,
        AutomationControlType.Slider => Slider,
        AutomationControlType.Spinner => SpinButton,
        AutomationControlType.StatusBar => StatusBar,
        AutomationControlType.Tab => PageTabList,
        AutomationControlType.TabItem => PageTab,
        AutomationControlType.Text => Label,
        AutomationControlType.ToolBar => ToolBar,
        AutomationControlType.ToolTip => ToolTip,
        AutomationControlType.Tree => Tree,
        AutomationControlType.TreeItem => TreeItem,
        AutomationControlType.Group => Grouping,
        AutomationControlType.Thumb => Filler,
        AutomationControlType.DataGrid or AutomationControlType.Table => Table,
        AutomationControlType.DataItem => TableCell,
        AutomationControlType.Document => DocumentFrame,
        AutomationControlType.Window => isDialog ? Dialog : Frame,
        AutomationControlType.Header => Header,
        AutomationControlType.HeaderItem => ColumnHeader,
        AutomationControlType.TitleBar => TitleBar,
        AutomationControlType.Separator => Separator,
        _ => Panel,
    };

    /// <summary>Gets the name screen readers speak for a role.</summary>
    /// <param name="role">The role number.</param>
    /// <returns>The name.</returns>
    internal static string NameOf(uint role) => role < RoleCount ? Names[role] : Names[Unknown];

    /// <summary>Builds the name table.</summary>
    /// <returns>The names, indexed by role number.</returns>
    private static string[] BuildNames() =>
    [
        "invalid", "accelerator label", "alert", "animation", "arrow", "calendar", "canvas", "check box", "check menu item", "color chooser",
        "column header", "combo box", "date editor", "desktop icon", "desktop frame", "dial", "dialog", "directory pane", "drawing area", "file chooser",
        "filler", "focus traversable", "font chooser", "frame", "glass pane", "html container", "icon", "image", "internal frame", "label",
        "layered pane", "list", "list item", "menu", "menu bar", "menu item", "option pane", "page tab", "page tab list", "panel",
        "password text", "popup menu", "progress bar", "push button", "radio button", "radio menu item", "root pane", "row header", "scroll bar", "scroll pane",
        "separator", "slider", "spin button", "split pane", "status bar", "table", "table cell", "table column header", "table row header", "tearoff menu item",
        "terminal", "text", "toggle button", "tool bar", "tool tip", "tree", "tree table", "unknown", "viewport", "window",
        "extended", "header", "footer", "paragraph", "ruler", "application", "autocomplete", "edit bar", "embedded component", "entry",
        "chart", "caption", "document frame", "heading", "page", "section", "redundant object", "form", "link", "input method window",
        "table row", "tree item", "document spreadsheet", "document presentation", "document text", "document web", "document email", "comment", "list box", "grouping",
        "image map", "notification", "info bar", "level bar", "title bar", "block quote", "audio", "video", "definition", "article",
        "landmark", "log", "marquee", "math", "rating", "timer", "static", "math fraction", "math root", "subscript",
        "superscript", "description list", "description term", "description value", "footnote", "content deletion", "content insertion", "mark", "suggestion", "push button menu",
    ];
}
