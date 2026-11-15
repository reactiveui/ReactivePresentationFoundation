// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>
/// Hosts contextual tab groups the way the ribbon does, which is not ported yet: a title bar with the title, a toolbar and the headers of the groups
/// in a title panel above the headers of the tabs, which the ribbon finds in its template in WPF.
/// </summary>
internal sealed class RibbonContextualScene : IDisposable
{
    /// <summary>The width the scene is laid out in.</summary>
    internal const double Width = 800;

    /// <summary>The height the scene is laid out in.</summary>
    internal const double Height = 300;

    /// <summary>The width of the toolbar of the scene.</summary>
    internal const double QatWidth = 100;

    /// <summary>The height of the toolbar of the scene.</summary>
    internal const double QatHeight = 22;

    /// <summary>The smallest width of the title of the scene.</summary>
    internal const double TitleMinWidth = 40;

    /// <summary>The width of the title of the scene.</summary>
    internal const double TitleWidth = 120;

    /// <summary>The height of the title of the scene.</summary>
    internal const double TitleHeight = 20;

    /// <summary>The number of times the scene is laid out and the queued work is run, which lets what one pass queues take effect.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The window that presents the ribbon.</summary>
    private readonly Window _window;

    /// <summary>Initializes a new instance of the <see cref="RibbonContextualScene"/> class.</summary>
    /// <param name="tabs">The tabs of the ribbon.</param>
    /// <param name="groups">The contextual tab groups of the ribbon.</param>
    /// <param name="width">The width of the window.</param>
    private RibbonContextualScene(RibbonTab[] tabs, RibbonContextualTabGroup[] groups, double width)
    {
        Tabs = tabs;
        Groups = groups;
        Ribbon = new();
        foreach (var group in groups)
        {
            Ribbon.ContextualTabGroups.Add(group);
        }

        foreach (var tab in tabs)
        {
            _ = Ribbon.Items.Add(tab);
        }

        _window = new() { Content = Ribbon, Width = width, Height = Height };
        _window.Show();
    }

    /// <summary>Gets the ribbon.</summary>
    internal ContextualRibbon Ribbon { get; }

    /// <summary>Gets the tabs.</summary>
    internal RibbonTab[] Tabs { get; }

    /// <summary>Gets the contextual tab groups.</summary>
    internal RibbonContextualTabGroup[] Groups { get; }

    /// <summary>Gets the window that presents the ribbon.</summary>
    internal Window Window => _window;

    /// <summary>Closes the window.</summary>
    public void Dispose() => _window.Close();

    /// <summary>Creates a scene and lays it out.</summary>
    /// <param name="tabs">The tabs of the ribbon.</param>
    /// <param name="groups">The contextual tab groups of the ribbon.</param>
    /// <returns>The scene.</returns>
    internal static RibbonContextualScene Create(RibbonTab[] tabs, params RibbonContextualTabGroup[] groups) => Create(Width, tabs, groups);

    /// <summary>Creates a scene of a width and lays it out.</summary>
    /// <param name="width">The width of the window.</param>
    /// <param name="tabs">The tabs of the ribbon.</param>
    /// <param name="groups">The contextual tab groups of the ribbon.</param>
    /// <returns>The scene.</returns>
    internal static RibbonContextualScene Create(double width, RibbonTab[] tabs, params RibbonContextualTabGroup[] groups)
    {
        var scene = new RibbonContextualScene(tabs, groups, width);
        scene.Layout();
        return scene;
    }

    /// <summary>Lays out the window, which generates the tabs, their headers and the headers of the groups.</summary>
    internal void Layout()
    {
        for (var pass = 0; pass < LayoutPasses; pass++)
        {
            KeyTipScene.Pump();
            _window.UpdateLayout();
        }
    }

    /// <summary>A ribbon with a template that presents its tabs, their headers, and the headers of its contextual tab groups in a title bar; the ribbon finds them by name.</summary>
    internal sealed class ContextualRibbon : WpfRibbon
    {
        /// <summary>The row of the title bar.</summary>
        private const int TitleRow = 0;

        /// <summary>The row of the headers of the tabs.</summary>
        private const int HeadersRow = 1;

        /// <summary>The row of the tabs.</summary>
        private const int ContentRow = 2;

        /// <summary>Initializes a new instance of the <see cref="ContextualRibbon"/> class with a template that presents the parts.</summary>
        internal ContextualRibbon()
        {
            // The headers show without the scroll viewer: the scroll content presenter measures a scrolling panel with an unlimited width, which gives the panel no space to share.
            Headers.Template = new(typeof(RibbonTabHeaderItemsControl)) { Factory = static _ => new ItemsPresenter() };
            Template = new(typeof(WpfRibbon)) { Factory = static owner => ((ContextualRibbon)owner).BuildTemplate() };
        }

        /// <summary>Gets the tab header items control the ribbon shows its headers in.</summary>
        internal RibbonTabHeaderItemsControl Headers { get; } = new();

        /// <summary>Gets the items control that shows the headers of the contextual tab groups.</summary>
        internal RibbonContextualTabGroupItemsControl GroupHeaders { get; } = new();

        /// <summary>Gets the panel that lays out the title bar.</summary>
        internal RibbonTitlePanel TitlePanel { get; } = new();

        /// <summary>Gets the element that hosts the quick access toolbar.</summary>
        internal Border Qat { get; } = new() { Width = QatWidth, Height = QatHeight };

        /// <summary>Gets the element that hosts the title.</summary>
        internal Border TitleBox { get; } = new() { Width = TitleWidth, Height = TitleHeight, MinWidth = TitleMinWidth };

        /// <summary>Gives an element of the template the name the ribbon finds it by.</summary>
        /// <param name="names">The names of the template.</param>
        /// <param name="name">The name.</param>
        /// <param name="element">The element.</param>
        private static void Register(NameScope names, string name, FrameworkElement element)
        {
            element.Name = name;
            names.RegisterName(name, element);
        }

        /// <summary>Builds the tree of the template: the title bar above the tab headers above the tabs.</summary>
        /// <returns>The root.</returns>
        private Grid BuildTemplate()
        {
            var grid = new Grid();
            var names = new NameScope();
            NameScope.SetNameScope(grid, names);
            grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) });
            Register(names, "PART_ContextualTabGroupItemsControl", GroupHeaders);
            Register(names, "QatTopHost", Qat);
            Register(names, "PART_TitleHost", TitleBox);
            Register(names, "PART_TitlePanel", TitlePanel);
            Register(names, "TabHeaderItemsControl", Headers);
            _ = TitlePanel.Children.Add(GroupHeaders);
            _ = TitlePanel.Children.Add(Qat);
            _ = TitlePanel.Children.Add(TitleBox);
            Grid.SetRow(TitlePanel, TitleRow);
            _ = grid.Children.Add(TitlePanel);
            Grid.SetRow(Headers, HeadersRow);
            _ = grid.Children.Add(Headers);
            var presenter = new ItemsPresenter();
            Register(names, nameof(ItemsPresenter), presenter);
            Grid.SetRow(presenter, ContentRow);
            _ = grid.Children.Add(presenter);
            return grid;
        }
    }
}
