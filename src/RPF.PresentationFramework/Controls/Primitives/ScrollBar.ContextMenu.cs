// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/ScrollBar.cs.
using System.Windows.Automation;
using System.Windows.Data;
using System.Windows.Input;

namespace System.Windows.Controls.Primitives;

/// <content>The default context menus of a scroll bar, whose items send the scroll commands to the scroll bar the menu opened on.</content>
public partial class ScrollBar
{
    /// <summary>The automation identifier and command name of the scroll here item.</summary>
    private const string ScrollHereName = "ScrollHere";

    /// <summary>The text of the scroll here item.</summary>
    private const string ScrollHereText = "Scroll Here";

    /// <summary>The automation identifier of the left edge item.</summary>
    private const string LeftEdgeName = "LeftEdge";

    /// <summary>The text of the left edge item.</summary>
    private const string LeftEdgeText = "Left Edge";

    /// <summary>The automation identifier of the right edge item.</summary>
    private const string RightEdgeName = "RightEdge";

    /// <summary>The text of the right edge item.</summary>
    private const string RightEdgeText = "Right Edge";

    /// <summary>The automation identifier of the page left item.</summary>
    private const string PageLeftName = "PageLeft";

    /// <summary>The text of the page left item.</summary>
    private const string PageLeftText = "Page Left";

    /// <summary>The automation identifier of the page right item.</summary>
    private const string PageRightName = "PageRight";

    /// <summary>The text of the page right item.</summary>
    private const string PageRightText = "Page Right";

    /// <summary>The automation identifier of the scroll left item.</summary>
    private const string ScrollLeftName = "ScrollLeft";

    /// <summary>The text of the scroll left item.</summary>
    private const string ScrollLeftText = "Scroll Left";

    /// <summary>The automation identifier of the scroll right item.</summary>
    private const string ScrollRightName = "ScrollRight";

    /// <summary>The text of the scroll right item.</summary>
    private const string ScrollRightText = "Scroll Right";

    /// <summary>Creates the context menu of a vertical scroll bar.</summary>
    /// <returns>The context menu.</returns>
    private static ContextMenu CreateVerticalContextMenu()
    {
        var menu = new ContextMenu();
        _ = menu.Items.Add(CreateMenuItem(ScrollHereText, ScrollHereName, ScrollHereCommand));
        _ = menu.Items.Add(new Separator());
        _ = menu.Items.Add(CreateMenuItem("Top", "Top", ScrollToTopCommand));
        _ = menu.Items.Add(CreateMenuItem("Bottom", "Bottom", ScrollToBottomCommand));
        _ = menu.Items.Add(new Separator());
        _ = menu.Items.Add(CreateMenuItem("Page Up", "PageUp", PageUpCommand));
        _ = menu.Items.Add(CreateMenuItem("Page Down", "PageDown", PageDownCommand));
        _ = menu.Items.Add(new Separator());
        _ = menu.Items.Add(CreateMenuItem("Scroll Up", "ScrollUp", LineUpCommand));
        _ = menu.Items.Add(CreateMenuItem("Scroll Down", "ScrollDown", LineDownCommand));
        return menu;
    }

    /// <summary>Creates the context menu of a horizontal scroll bar; from right to left its edge, page and line items swap their commands.</summary>
    /// <param name="rightToLeft">Whether the scroll bar flows from right to left.</param>
    /// <returns>The context menu.</returns>
    private static ContextMenu CreateHorizontalContextMenu(bool rightToLeft)
    {
        var menu = new ContextMenu();
        _ = menu.Items.Add(CreateMenuItem(ScrollHereText, ScrollHereName, ScrollHereCommand));
        _ = menu.Items.Add(new Separator());
        _ = menu.Items.Add(CreateMenuItem(LeftEdgeText, LeftEdgeName, rightToLeft ? ScrollToRightEndCommand : ScrollToLeftEndCommand));
        _ = menu.Items.Add(CreateMenuItem(RightEdgeText, RightEdgeName, rightToLeft ? ScrollToLeftEndCommand : ScrollToRightEndCommand));
        _ = menu.Items.Add(new Separator());
        _ = menu.Items.Add(CreateMenuItem(PageLeftText, PageLeftName, rightToLeft ? PageRightCommand : PageLeftCommand));
        _ = menu.Items.Add(CreateMenuItem(PageRightText, PageRightName, rightToLeft ? PageLeftCommand : PageRightCommand));
        _ = menu.Items.Add(new Separator());
        _ = menu.Items.Add(CreateMenuItem(ScrollLeftText, ScrollLeftName, rightToLeft ? LineRightCommand : LineLeftCommand));
        _ = menu.Items.Add(CreateMenuItem(ScrollRightText, ScrollRightName, rightToLeft ? LineLeftCommand : LineRightCommand));
        return menu;
    }

    /// <summary>Creates an item of a default context menu, whose command goes to the element the menu is placed on.</summary>
    /// <param name="header">The text of the item.</param>
    /// <param name="automationId">The automation identifier of the item.</param>
    /// <param name="command">The command of the item.</param>
    /// <returns>The item.</returns>
    private static MenuItem CreateMenuItem(string header, string automationId, RoutedCommand command)
    {
        var menuItem = new MenuItem { Header = header, Command = command };
        AutomationProperties.SetAutomationId(menuItem, automationId);
        var binding = new Binding
        {
            Path = new(ContextMenu.PlacementTargetProperty),
            Mode = BindingMode.OneWay,
            RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(ContextMenu), 1),
        };
        _ = menuItem.SetBinding(MenuItem.CommandTargetProperty, binding);
        return menuItem;
    }
}
