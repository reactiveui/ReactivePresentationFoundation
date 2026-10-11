// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Builds quick access toolbars of buttons of a known width and lays them out, for the tests of the toolbar and its panels.</summary>
internal static class RibbonQuickAccessToolBarScene
{
    /// <summary>The width of a button.</summary>
    internal const double ButtonWidth = 50;

    /// <summary>The height of a button.</summary>
    internal const double ButtonHeight = 20;

    /// <summary>The height the toolbar is laid out in.</summary>
    internal const double Height = 30;

    /// <summary>The name of the part that shows the controls that fit.</summary>
    internal const string MainPanelName = "PART_MainPanel";

    /// <summary>The name of the part that shows the controls that do not fit.</summary>
    internal const string OverflowPanelName = "PART_OverflowPanel";

    /// <summary>The name of the popup of the controls that do not fit.</summary>
    internal const string OverflowPopupName = "PART_OverflowPopup";

    /// <summary>The name of the button that opens the popup of the controls that do not fit.</summary>
    internal const string OverflowButtonName = "PART_OverflowButton";

    /// <summary>The name of the grid that holds the overflow button.</summary>
    internal const string OverflowButtonHostName = "OverflowButtonHost";

    /// <summary>The name of the presenter of the customize menu next to the controls.</summary>
    internal const string MainCustomizeMenuHostName = "MainCustomizeMenuHost";

    /// <summary>The name of the presenter of the customize menu in the popup.</summary>
    internal const string OverflowCustomizeMenuHostName = "OverflowCustomizeMenuHost";

    /// <summary>The name of the border of the popup.</summary>
    internal const string PopupBorderName = "PopupBorder";

    /// <summary>The name of the element that draws the shadow of the popup.</summary>
    internal const string ShadowName = "Shdw";

    /// <summary>Creates a toolbar with buttons, applies its style and lays it out.</summary>
    /// <param name="count">The number of buttons.</param>
    /// <param name="width">The width the toolbar is laid out in.</param>
    /// <returns>The toolbar.</returns>
    internal static RibbonQuickAccessToolBar Create(int count, double width)
    {
        var qat = new RibbonQuickAccessToolBar();
        for (var i = 0; i < count; i++)
        {
            _ = qat.Items.Add(CreateButton());
        }

        return Prepare(qat, width);
    }

    /// <summary>Creates a button of the width all buttons of the scene have.</summary>
    /// <returns>The button.</returns>
    internal static RibbonButton CreateButton() => new() { Width = ButtonWidth, Height = ButtonHeight };

    /// <summary>Applies the style of a toolbar and lays it out.</summary>
    /// <param name="qat">The toolbar.</param>
    /// <param name="width">The width the toolbar is laid out in.</param>
    /// <returns>The same toolbar.</returns>
    internal static RibbonQuickAccessToolBar Prepare(RibbonQuickAccessToolBar qat, double width)
    {
        qat.UpdateDefaultStyle();
        _ = qat.ApplyTemplate();
        Layout(qat, width);
        return qat;
    }

    /// <summary>Lays a toolbar out.</summary>
    /// <param name="qat">The toolbar.</param>
    /// <param name="width">The width.</param>
    internal static void Layout(RibbonQuickAccessToolBar qat, double width)
    {
        qat.Measure(new(width, Height));
        qat.Arrange(new(0, 0, width, Height));
    }

    /// <summary>Finds a named element of the template of a toolbar.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="qat">The toolbar.</param>
    /// <param name="name">The name.</param>
    /// <returns>The element.</returns>
    internal static T Find<T>(RibbonQuickAccessToolBar qat, string name)
        where T : class => (T)qat.Template!.FindName(name, qat)!;

    /// <summary>Gets the panel that hosts the controls that fit, which the items presenter of the template shows.</summary>
    /// <param name="qat">The toolbar.</param>
    /// <returns>The panel.</returns>
    internal static RibbonQuickAccessToolBarPanel MainPanel(RibbonQuickAccessToolBar qat) =>
        (RibbonQuickAccessToolBarPanel)VisualTreeHelper.GetChild(Find<ItemsPresenter>(qat, MainPanelName), 0);

    /// <summary>Finds the arrows on the overflow button.</summary>
    /// <param name="host">The grid that holds the overflow button.</param>
    /// <returns>The path that draws the arrows.</returns>
    internal static System.Windows.Shapes.Path FindArrows(Grid host)
    {
        foreach (var child in host.Children)
        {
            if (child is System.Windows.Shapes.Path path)
            {
                return path;
            }
        }

        throw new InvalidOperationException("The overflow button has no arrows.");
    }

    /// <summary>Asks a toolbar whether one of its items has a quick access toolbar identifier.</summary>
    /// <param name="qat">The toolbar.</param>
    /// <param name="identifier">The identifier.</param>
    /// <returns>Whether an item has the identifier.</returns>
    internal static bool ContainsId(RibbonQuickAccessToolBar qat, object identifier) =>
        (bool)typeof(RibbonQuickAccessToolBar).GetMethod(nameof(ContainsId), BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(qat, [identifier])!;

    /// <summary>Makes an element part of a ribbon.</summary>
    /// <param name="element">The element.</param>
    /// <param name="ribbon">The ribbon.</param>
    internal static void SetRibbon(DependencyObject element, System.Windows.Controls.Ribbon.Ribbon ribbon) =>
        _ = typeof(RibbonControlService).GetMethod(nameof(SetRibbon), BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [element, ribbon]);
}
