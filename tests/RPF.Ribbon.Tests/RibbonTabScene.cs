// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>
/// Hosts tabs and their headers in a ribbon with a template of its own: the tabs are the items of the ribbon that presents them in a stack, and the headers
/// are the items of a tab header items control, which the ribbon finds in its template by name.
/// </summary>
internal sealed class RibbonTabScene : IDisposable
{
    /// <summary>The width the scene is laid out in.</summary>
    internal const double Width = 800;

    /// <summary>The height the scene is laid out in.</summary>
    internal const double Height = 300;

    /// <summary>The binding flags of the internal members.</summary>
    private const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>The window that presents the ribbon.</summary>
    private readonly Window _window;

    /// <summary>Initializes a new instance of the <see cref="RibbonTabScene"/> class.</summary>
    /// <param name="tabs">The tabs of the ribbon.</param>
    private RibbonTabScene(RibbonTab[] tabs)
    {
        Tabs = tabs;
        Headers = new();
        Ribbon = new(Headers);
        foreach (var tab in tabs)
        {
            _ = Ribbon.Items.Add(tab);
        }

        _window = new() { Content = Ribbon, Width = Width, Height = Height };
        _window.Show();
    }

    /// <summary>Gets the ribbon.</summary>
    internal TestRibbon Ribbon { get; }

    /// <summary>Gets the tab header items control the ribbon shows its headers in.</summary>
    internal RibbonTabHeaderItemsControl Headers { get; }

    /// <summary>Gets the tabs.</summary>
    internal RibbonTab[] Tabs { get; }

    /// <summary>Closes the window.</summary>
    public void Dispose() => _window.Close();

    /// <summary>Creates a scene and lays it out.</summary>
    /// <param name="tabs">The tabs of the ribbon.</param>
    /// <returns>The scene.</returns>
    internal static RibbonTabScene Create(params RibbonTab[] tabs)
    {
        var scene = new RibbonTabScene(tabs);
        scene.Layout();
        return scene;
    }

    /// <summary>Gives an element the ribbon, which is set by the ribbon that contains it.</summary>
    /// <param name="element">The element.</param>
    /// <param name="ribbon">The ribbon.</param>
    internal static void SetRibbon(DependencyObject element, WpfRibbon ribbon) =>
        _ = typeof(RibbonControlService).GetMethod(nameof(SetRibbon), BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [element, ribbon]);

    /// <summary>Reads an internal property of an object.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="instance">The object.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    internal static T GetInternal<T>(object instance, string name) => (T)instance.GetType().GetProperty(name, Internal | BindingFlags.Public)!.GetValue(instance)!;

    /// <summary>Calls an internal method of an object.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="name">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    internal static object? Call(object instance, string name, params object?[] arguments)
    {
        var type = instance.GetType();
        while (type.GetMethod(name, Internal | BindingFlags.Public | BindingFlags.DeclaredOnly) is null)
        {
            type = type.BaseType!;
        }

        return type.GetMethod(name, Internal | BindingFlags.Public | BindingFlags.DeclaredOnly)!.Invoke(instance, arguments);
    }

    /// <summary>
    /// Runs a test on a thread of its own: dispatchers belong to a thread, so the test starts with fresh ones, and nothing an earlier test left queued
    /// on a shared thread reaches it.
    /// </summary>
    /// <param name="body">The test.</param>
    /// <returns>The task that completes when the test did.</returns>
    internal static Task OnFreshThread(Func<Task> body) =>
        Task.Factory.StartNew(body, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap();

    /// <summary>Shows an element in a window of a size, so that it is visible and laid out as it is in an application.</summary>
    /// <param name="content">The element.</param>
    /// <param name="width">The width of the window.</param>
    /// <param name="height">The height of the window.</param>
    /// <returns>The window; the caller closes it.</returns>
    internal static Window Show(FrameworkElement content, double width, double height)
    {
        Window window = new() { Content = content, Width = width, Height = height };
        window.Show();
        KeyTipScene.Pump();
        window.UpdateLayout();
        return window;
    }

    /// <summary>Shows elements in a panel of tab headers that hosts them as the items of an items control, in a window of a size.</summary>
    /// <param name="width">The width of the window.</param>
    /// <param name="height">The height of the window.</param>
    /// <param name="children">The elements.</param>
    /// <returns>The window, which the caller closes, and the panel.</returns>
    internal static (Window Window, RibbonTabHeadersPanel Panel) ShowHeaders(double width, double height, params UIElement[] children)
    {
        ItemsControl items = new() { ItemsPanel = new(new FrameworkElementFactory(typeof(RibbonTabHeadersPanel))) };
        foreach (var child in children)
        {
            _ = items.Items.Add(child);
        }

        var window = Show(items, width, height);
        var panel = (RibbonTabHeadersPanel)VisualTreeHelper.GetParent(children[0])!;
        panel.InvalidateMeasure();
        window.UpdateLayout();
        return (window, panel);
    }

    /// <summary>Activates the default style of a control and applies its template.</summary>
    /// <typeparam name="T">The type of the control.</typeparam>
    /// <param name="control">The control to prepare.</param>
    /// <returns>The same control, with its template applied.</returns>
    internal static T Prepare<T>(T control)
        where T : Control
    {
        control.UpdateDefaultStyle();
        _ = control.ApplyTemplate();
        return control;
    }

    /// <summary>Finds a named element of the template of a control.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="control">The control.</param>
    /// <param name="name">The name of the element.</param>
    /// <returns>The element.</returns>
    internal static T Find<T>(Control control, string name)
        where T : FrameworkElement => (T)control.Template!.FindName(name, control)!;

    /// <summary>Gets the header of a tab.</summary>
    /// <param name="index">The position of the tab.</param>
    /// <returns>The header; null while it is not generated.</returns>
    internal RibbonTabHeader? HeaderAt(int index) => Headers.ItemContainerGenerator.ContainerFromIndex(index) as RibbonTabHeader;

    /// <summary>Lays out the window, which generates the tabs and their headers.</summary>
    internal void Layout()
    {
        KeyTipScene.Pump();
        _window.UpdateLayout();
        KeyTipScene.Pump();
        _window.UpdateLayout();
    }

    /// <summary>A ribbon with a template that presents its tabs and the tab header items control, which the ribbon finds by name.</summary>
    internal sealed class TestRibbon : WpfRibbon
    {
        /// <summary>The name the ribbon finds the tab header items control by.</summary>
        private const string HeadersName = "TabHeaderItemsControl";

        /// <summary>The name the ribbon finds the presenter of the tabs by.</summary>
        private const string PresenterName = "ItemsPresenter";

        /// <summary>The tab header items control.</summary>
        private readonly RibbonTabHeaderItemsControl _headers;

        /// <summary>Initializes a new instance of the <see cref="TestRibbon"/> class.</summary>
        /// <param name="headers">The tab header items control.</param>
        internal TestRibbon(RibbonTabHeaderItemsControl headers)
        {
            _headers = headers;
            Template = new(typeof(WpfRibbon)) { Factory = CreateTree };
        }

        /// <summary>Builds the tree of the template: the tab headers above the presenter of the tabs, with the names the ribbon looks for.</summary>
        /// <param name="owner">The ribbon.</param>
        /// <returns>The root.</returns>
        private Grid CreateTree(Control owner)
        {
            var grid = new Grid();
            var names = new NameScope();
            NameScope.SetNameScope(grid, names);
            grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) });
            var presenter = new ItemsPresenter { Name = PresenterName };
            names.RegisterName(PresenterName, presenter);
            Grid.SetRow(presenter, 1);
            _ = grid.Children.Add(presenter);
            _headers.Name = HeadersName;
            names.RegisterName(HeadersName, _headers);
            _ = grid.Children.Add(_headers);
            return grid;
        }
    }
}
