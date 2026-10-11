// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using static RPF.Ribbon.Tests.RibbonTabScene;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the ribbon: its properties, its default style, its tabs and their selection, its headers and its contextual tab groups.</summary>
[NotInParallel]
public sealed class RibbonTests
{
    /// <summary>A header of a tab.</summary>
    private const string Home = "Home";

    /// <summary>A header of a second tab.</summary>
    private const string Insert = "Insert";

    /// <summary>A header of a third tab.</summary>
    private const string View = "View";

    /// <summary>The header of a contextual tab group.</summary>
    private const string Tools = "Tools";

    /// <summary>The name of the part that shows the headers of the tabs.</summary>
    private const string TabHeadersName = "TabHeaderItemsControl";

    /// <summary>The name of the property that holds the headers of the tabs.</summary>
    private const string HeaderSourceName = "TabHeaderItemsSource";

    /// <summary>The name of the part that shows the headers of the contextual tab groups.</summary>
    private const string GroupHeadersName = "PART_ContextualTabGroupItemsControl";

    /// <summary>The name of the property that holds the control that shows the headers of the contextual tab groups.</summary>
    private const string GroupHeadersPropertyName = "ContextualTabGroupItemsControl";

    /// <summary>The name of the part that lays out the title bar.</summary>
    private const string TitlePanelName = "PART_TitlePanel";

    /// <summary>The name of the part that shows the title.</summary>
    private const string TitleHostName = "PART_TitleHost";

    /// <summary>The name of the part that hosts the quick access toolbar above the ribbon.</summary>
    private const string QatTopHostName = "QatTopHost";

    /// <summary>The name of the part that hosts the help pane.</summary>
    private const string HelpPaneName = "PART_HelpPane";

    /// <summary>The name of the popup that shows the groups of a minimized ribbon.</summary>
    private const string PopupName = "PART_ITEMSPRESENTERPOPUP";

    /// <summary>The name of the presenter of the tabs.</summary>
    private const string PresenterName = "ItemsPresenter";

    /// <summary>The name of the border that draws the background of the ribbon.</summary>
    private const string BackgroundBorderName = "BackgroundBorder";

    /// <summary>The name of the part that hosts the quick access toolbar below the ribbon.</summary>
    private const string QatBottomHostName = "QatBottomHost";

    /// <summary>The name of the presenter of the application menu.</summary>
    private const string ApplicationMenuHostName = "applicationMenu";

    /// <summary>The number of tabs of the larger scenes.</summary>
    private const int ThreeTabs = 3;

    /// <summary>The position of the last of three tabs.</summary>
    private const int LastTab = 2;

    /// <summary>The number of tabs after one was removed.</summary>
    private const int TwoTabs = 2;

    /// <summary>The width of the content of the help pane.</summary>
    private const double HelpWidth = 40;

    /// <summary>The height of the content of the help pane.</summary>
    private const double HelpHeight = 10;

    /// <summary>The height of the groups of the ribbon.</summary>
    private const double GroupsHeight = 91;

    /// <summary>The red value of the default background.</summary>
    private const byte BackgroundRed = 0xDF;

    /// <summary>The green value of the default background.</summary>
    private const byte BackgroundGreen = 0xE9;

    /// <summary>The blue value of the default background.</summary>
    private const byte BackgroundBlue = 0xF5;

    /// <summary>Verifies the defaults of WPF: nothing is minimized or collapsed, the toolbar is on top, and the ribbon is a focus scope that keeps the keyboard inside.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task HasTheDefaultsOfWpf() => OnFreshThread(static async () =>
    {
        var ribbon = new WpfRibbon();
        var states = (ribbon.IsMinimized, ribbon.IsCollapsed, ribbon.IsDropDownOpen, ribbon.IsHostedInRibbonWindow, ribbon.ShowQuickAccessToolBarOnTop);
        var content = new object?[] { ribbon.Title, ribbon.TitleTemplate, ribbon.HelpPaneContent, ribbon.HelpPaneContentTemplate, ribbon.ApplicationMenu, ribbon.QuickAccessToolBar };
        var sources = new object?[] { ribbon.ContextualTabGroupsSource, ribbon.ContextualTabGroupStyle, ribbon.ContextualTabGroupHeaderTemplate, ribbon.TabHeaderStyle, ribbon.TabHeaderTemplate };
        var navigation = (FocusManager.GetIsFocusScope(ribbon), KeyboardNavigation.GetDirectionalNavigation(ribbon), KeyboardNavigation.GetTabNavigation(ribbon));

        await Assert.That(states).IsEqualTo((false, false, false, false, true));
        await Assert.That(CountSet(content)).IsEqualTo(0);
        await Assert.That(CountSet(sources)).IsEqualTo(0);
        await Assert.That(ribbon.ContextualTabGroups.Count).IsEqualTo(0);
        await Assert.That(ribbon.WindowIconVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(ribbon.ContextualTabGroups).IsSameReferenceAs(ribbon.ContextualTabGroups);
        await Assert.That(RibbonControlService.GetRibbon(ribbon)).IsSameReferenceAs(ribbon);
        await Assert.That(navigation).IsEqualTo((true, KeyboardNavigationMode.Contained, KeyboardNavigationMode.Cycle));
    });

    /// <summary>Verifies the properties of the ribbon read what was set, and the dependency properties carry the names and defaults of WPF.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task PropertiesReadWhatWasSet() => OnFreshThread(static async () =>
    {
        var ribbon = new WpfRibbon { Title = Home, HelpPaneContent = Insert, WindowIconVisibility = Visibility.Collapsed, ShowQuickAccessToolBarOnTop = false };
        DataTemplate template = new();
        Style style = new();
        ribbon.TitleTemplate = template;
        ribbon.HelpPaneContentTemplate = template;
        ribbon.TabHeaderStyle = style;
        ribbon.TabHeaderTemplate = template;
        ribbon.ContextualTabGroupStyle = style;
        ribbon.ContextualTabGroupHeaderTemplate = template;
        ribbon.CheckedBackground = Brushes.Red;
        ribbon.CheckedBorderBrush = Brushes.Green;
        ribbon.FocusedBackground = Brushes.Blue;
        ribbon.FocusedBorderBrush = Brushes.Gray;
        ribbon.MouseOverBackground = Brushes.Orange;
        ribbon.MouseOverBorderBrush = Brushes.Black;
        ribbon.PressedBackground = Brushes.White;
        ribbon.PressedBorderBrush = Brushes.Beige;
        var text = (ribbon.Title, ribbon.HelpPaneContent, ribbon.WindowIconVisibility, ribbon.ShowQuickAccessToolBarOnTop);
        var templates = (ribbon.TitleTemplate, ribbon.HelpPaneContentTemplate, ribbon.TabHeaderTemplate, ribbon.ContextualTabGroupHeaderTemplate);
        var styles = (ribbon.TabHeaderStyle, ribbon.ContextualTabGroupStyle);
        var brushes = (ribbon.CheckedBackground, ribbon.CheckedBorderBrush, ribbon.FocusedBackground, ribbon.FocusedBorderBrush);
        var states = (ribbon.MouseOverBackground, ribbon.MouseOverBorderBrush, ribbon.PressedBackground, ribbon.PressedBorderBrush);
        var names = (WpfRibbon.IsMinimizedProperty.Name, WpfRibbon.IsHostedInRibbonWindowProperty.Name, WpfRibbon.IsHostedInRibbonWindowProperty.ReadOnly, WpfRibbon.TitleProperty.PropertyType);

        await Assert.That(text).IsEqualTo((Home, Insert, Visibility.Collapsed, false));
        await Assert.That(templates).IsEqualTo((template, template, template, template));
        await Assert.That(styles).IsEqualTo((style, style));
        await Assert.That(brushes).IsEqualTo((Brushes.Red, Brushes.Green, Brushes.Blue, Brushes.Gray));
        await Assert.That(states).IsEqualTo((Brushes.Orange, Brushes.Black, Brushes.White, Brushes.Beige));
        await Assert.That(names).IsEqualTo((nameof(WpfRibbon.IsMinimized), nameof(WpfRibbon.IsHostedInRibbonWindow), true, typeof(object)));
    });

    /// <summary>Verifies the default style gives the ribbon the colors of the theme, the menu font and the system text color.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task DefaultStyleHasTheColorsAndFontOfTheTheme() => OnFreshThread(static async () =>
    {
        var ribbon = Prepare(new WpfRibbon());
        var background = (ribbon.Background as SolidColorBrush)?.Color;
        var hot = ribbon.MouseOverBorderBrush as SolidColorBrush;
        var pressed = ribbon.PressedBorderBrush as SolidColorBrush;
        var states = (ribbon.MouseOverBackground is LinearGradientBrush, ribbon.PressedBackground is LinearGradientBrush);
        var checkedStates = (ribbon.CheckedBackground is LinearGradientBrush, ribbon.FocusedBackground is LinearGradientBrush);
        var font = (ribbon.FontSize, ribbon.FontFamily, ribbon.FontWeight, ribbon.FontStyle);

        await Assert.That(background).IsEqualTo(Color.FromRgb(BackgroundRed, BackgroundGreen, BackgroundBlue));
        await Assert.That(hot?.Color).IsEqualTo(Color.FromRgb(0xFF, 0xB7, 0x00));
        await Assert.That(pressed?.Color).IsEqualTo(Color.FromRgb(0xC2, 0x9B, 0x29));
        await Assert.That(ribbon.CheckedBorderBrush).IsSameReferenceAs(ribbon.PressedBorderBrush);
        await Assert.That(ribbon.FocusedBorderBrush).IsSameReferenceAs(ribbon.MouseOverBorderBrush);
        await Assert.That(ribbon.FocusedBackground).IsSameReferenceAs(ribbon.MouseOverBackground);
        await Assert.That(states).IsEqualTo((true, true));
        await Assert.That(checkedStates).IsEqualTo((true, true));
        await Assert.That(font).IsEqualTo((SystemFonts.MenuFontSize, SystemFonts.MenuFontFamily, SystemFonts.MenuFontWeight, SystemFonts.MenuFontStyle));
        await Assert.That(ribbon.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(ribbon.FocusVisualStyle).IsNull();
    });

    /// <summary>Verifies the template has the parts WPF has, and the ribbon finds the ones it asks for.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TemplateHasItsParts() => OnFreshThread(static async () =>
    {
        var ribbon = Prepare(new WpfRibbon());
        var parts = (
            Find<Border>(ribbon, BackgroundBorderName) is not null,
            Find<Popup>(ribbon, PopupName) is not null,
            Find<ItemsPresenter>(ribbon, PresenterName) is not null,
            Find<RibbonTabHeaderItemsControl>(ribbon, TabHeadersName) is not null,
            Find<ContentPresenter>(ribbon, HelpPaneName) is not null,
            Find<Border>(ribbon, QatBottomHostName) is not null);
        var found = (
            GetInternal<object>(ribbon, nameof(RibbonTabHeaderItemsControl)),
            GetInternal<object>(ribbon, GroupHeadersPropertyName),
            GetInternal<object>(ribbon, nameof(RibbonTitlePanel)),
            GetInternal<object>(ribbon, "TitleHost"),
            GetInternal<object>(ribbon, QatTopHostName),
            GetInternal<object>(ribbon, "HelpPaneHost"),
            GetInternal<object>(ribbon, "ItemsPresenterPopup"));
        var same = (
            ReferenceEquals(found.Item1, Find<RibbonTabHeaderItemsControl>(ribbon, TabHeadersName)),
            ReferenceEquals(found.Item2, Find<RibbonContextualTabGroupItemsControl>(ribbon, GroupHeadersName)),
            ReferenceEquals(found.Item3, Find<RibbonTitlePanel>(ribbon, TitlePanelName)),
            ReferenceEquals(found.Item4, Find<ContentPresenter>(ribbon, TitleHostName)),
            ReferenceEquals(found.Item5, Find<Grid>(ribbon, QatTopHostName)),
            ReferenceEquals(found.Item6, Find<ContentPresenter>(ribbon, HelpPaneName)),
            ReferenceEquals(found.Item7, Find<Popup>(ribbon, PopupName)));

        await Assert.That(parts).IsEqualTo((true, true, true, true, true, true));
        await Assert.That(same).IsEqualTo((true, true, true, true, true, true, true));
    });

    /// <summary>Verifies the template shows the title, the help pane and the application menu from the properties of the ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TemplateShowsTheTitleHelpPaneAndMenu() => OnFreshThread(static async () =>
    {
        var menu = new RibbonApplicationMenu();
        var ribbon = Prepare(new WpfRibbon { Title = Home, HelpPaneContent = Insert, ApplicationMenu = menu });
        var title = Find<ContentPresenter>(ribbon, TitleHostName);
        var help = Find<ContentPresenter>(ribbon, HelpPaneName);
        var host = Find<ContentPresenter>(ribbon, ApplicationMenuHostName);
        var shown = (title.Content, help.Content, host.Content);
        ribbon.Title = Insert;
        ribbon.HelpPaneContent = Home;
        var changed = (title.Content, help.Content);

        await Assert.That(shown).IsEqualTo((Home, Insert, menu));
        await Assert.That(changed).IsEqualTo((Insert, Home));
    });

    /// <summary>Verifies the ribbon makes tabs of its items: a tab is its own container, and any other item gets one.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TabsAreTheContainersOfTheItems() => OnFreshThread(static async () =>
    {
        var ribbon = new WpfRibbon { ItemsSource = new[] { new TabItemData(Home), new TabItemData(Insert) } };
        using var scene = RibbonScene.Show(ribbon);
        var tab = new RibbonTab();
        var generated = ribbon.ItemContainerGenerator.ContainerFromIndex(0);
        var created = Call(ribbon, "GetContainerForItemOverride");
        var own = (bool)Call(ribbon, "IsItemItsOwnContainerOverride", tab)!;
        var foreign = (bool)Call(ribbon, "IsItemItsOwnContainerOverride", Home)!;

        await Assert.That(generated).IsTypeOf<RibbonTab>();
        await Assert.That(created).IsTypeOf<RibbonTab>();
        await Assert.That(own).IsTrue();
        await Assert.That(foreign).IsFalse();
    });

    /// <summary>Verifies the first visible tab that is not contextual is selected once the tabs are generated, and the selection keeps the tabs in step.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheFirstVisibleTabIsSelected() => OnFreshThread(static async () =>
    {
        var hidden = new RibbonTab { Header = Home, Visibility = Visibility.Collapsed };
        var second = new RibbonTab { Header = Insert };
        var third = new RibbonTab { Header = View };
        using var scene = RibbonScene.Create(hidden, second, third);
        var ribbon = scene.Ribbon;
        var initial = (ribbon.SelectedIndex, hidden.IsSelected, second.IsSelected, third.IsSelected);
        ribbon.SelectedIndex = LastTab;
        var moved = (ribbon.SelectedIndex, second.IsSelected, third.IsSelected, ribbon.SelectedItem);
        second.IsSelected = true;
        var viaTab = (ribbon.SelectedIndex, second.IsSelected, third.IsSelected);

        await Assert.That(initial).IsEqualTo((1, false, true, false));
        await Assert.That(moved).IsEqualTo((LastTab, false, true, third));
        await Assert.That(viaTab).IsEqualTo((1, true, false));
    });

    /// <summary>Verifies a contextual tab is selected only when no other tab is visible.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task AContextualTabIsSelectedLast() => OnFreshThread(static async () =>
    {
        var contextual = new RibbonTab { Header = Tools, ContextualTabGroupHeader = Tools };
        var plain = new RibbonTab { Header = Home };
        using var scene = RibbonScene.Create(contextual, plain);
        var ribbon = scene.Ribbon;
        var preferred = (ribbon.SelectedIndex, contextual.IsSelected, plain.IsSelected);
        ribbon.Items.Remove(plain);
        scene.Layout();
        var only = ribbon.SelectedIndex;

        await Assert.That(preferred).IsEqualTo((1, false, true));
        await Assert.That(only).IsEqualTo(-1);
    });

    /// <summary>Verifies removing the selected tab selects the first visible tab again, and clearing the selection of a hidden tab selects the next one.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task RemovingTheSelectedTabSelectsAnother() => OnFreshThread(static async () =>
    {
        var first = new RibbonTab { Header = Home };
        var second = new RibbonTab { Header = Insert };
        using var scene = RibbonScene.Create(first, second);
        var ribbon = scene.Ribbon;
        ribbon.Items.Remove(first);
        scene.Layout();
        var afterRemoval = (ribbon.SelectedIndex, second.IsSelected, ribbon.Items.Count);
        second.Visibility = Visibility.Collapsed;
        _ = ribbon.Items.Add(first);
        scene.Layout();
        _ = Call(ribbon, "ResetSelection");
        var afterReset = (ribbon.SelectedIndex, first.IsSelected);

        await Assert.That(afterRemoval).IsEqualTo((0, true, 1));
        await Assert.That(afterReset).IsEqualTo((1, true));
    });

    /// <summary>Verifies the headers of the tabs follow the tabs: a tab without a header has a space, and the collection follows a removal.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheHeaderCollectionFollowsTheTabs() => OnFreshThread(static async () =>
    {
        var first = new RibbonTab { Header = Home };
        var second = new RibbonTab();
        var third = new RibbonTab { Header = View };
        using var scene = RibbonScene.Create(first, second, third);
        var ribbon = scene.Ribbon;
        var source = GetInternal<ObservableCollection<object>>(ribbon, HeaderSourceName);
        var headers = GetInternal<RibbonTabHeaderItemsControl>(ribbon, nameof(RibbonTabHeaderItemsControl));
        var initial = (source.Count, source[0], source[1].ToString(), source[2], headers.Items.Count);
        second.Header = Insert;
        scene.Layout();
        var renamed = (source[1], (headers.ItemContainerGenerator.ContainerFromIndex(1) as RibbonTabHeader)?.Content);
        ribbon.Items.Remove(first);
        scene.Layout();
        var removed = (source.Count, source[0], source[1]);

        await Assert.That(initial).IsEqualTo((ThreeTabs, Home, " ", View, ThreeTabs));
        await Assert.That(renamed).IsEqualTo((Insert, Insert));
        await Assert.That(removed).IsEqualTo((TwoTabs, Insert, View));
    });

    /// <summary>Verifies the tab header style and template of the ribbon reach the tabs, and a tab keeps its own.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TabHeaderStyleAndTemplateReachTheTabs() => OnFreshThread(static async () =>
    {
        var first = new RibbonTab { Header = Home };
        var second = new RibbonTab { Header = Insert };
        using var scene = RibbonScene.Create(first, second);
        var style = new Style(typeof(RibbonTabHeader));
        var template = new DataTemplate();
        var own = new DataTemplate();
        second.HeaderTemplate = own;
        scene.Ribbon.TabHeaderStyle = style;
        scene.Ribbon.TabHeaderTemplate = template;
        var reached = (first.HeaderStyle, second.HeaderStyle, first.HeaderTemplate, second.HeaderTemplate);

        await Assert.That(reached).IsEqualTo((style, style, template, own));
    });

    /// <summary>Verifies the contextual tab groups and their source cannot be used together, in either order.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task GroupsAndTheirSourceExcludeEachOther() => OnFreshThread(static async () =>
    {
        var withGroups = new WpfRibbon();
        withGroups.ContextualTabGroups.Add(new RibbonContextualTabGroup { Header = Tools });
        var sourceFails = Throws(() => withGroups.ContextualTabGroupsSource = new List<RibbonContextualTabGroup>());
        var withSource = new WpfRibbon { ContextualTabGroupsSource = new List<RibbonContextualTabGroup>() };
        var groupFails = Throws(() => withSource.ContextualTabGroups.Add(new RibbonContextualTabGroup { Header = Tools }));

        await Assert.That(sourceFails).IsTrue();
        await Assert.That(groupFails).IsTrue();
    });

    /// <summary>Verifies the headers of the contextual tab groups show the groups of the ribbon, or their source, and follow the source.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheGroupHeadersShowTheGroupsOrTheirSource() => OnFreshThread(static async () =>
    {
        var plain = new WpfRibbon();
        var group = new RibbonContextualTabGroup { Header = Tools };
        plain.ContextualTabGroups.Add(group);
        _ = Prepare(plain);
        var fromGroups = GetInternal<RibbonContextualTabGroupItemsControl>(plain, nameof(RibbonContextualTabGroupItemsControl).Replace("Ribbon", string.Empty, StringComparison.Ordinal)).ItemsSource;
        ObservableCollection<RibbonContextualTabGroup> source = [new() { Header = Tools }];
        var bound = Prepare(new WpfRibbon { ContextualTabGroupsSource = source });
        var control = GetInternal<RibbonContextualTabGroupItemsControl>(bound, "ContextualTabGroupItemsControl");
        var fromSource = control.ItemsSource;
        var other = new List<RibbonContextualTabGroup> { new() { Header = View } };
        bound.ContextualTabGroupsSource = other;
        var replaced = control.ItemsSource;
        var applies = (control.ItemTemplate, control.ItemContainerStyle);
        var style = new Style(typeof(RibbonContextualTabGroup));
        bound.ContextualTabGroupStyle = style;

        await Assert.That(fromGroups).IsSameReferenceAs(plain.ContextualTabGroups);
        await Assert.That(fromSource).IsSameReferenceAs(source);
        await Assert.That(replaced).IsSameReferenceAs(other);
        await Assert.That(applies).IsEqualTo((null, null));
        await Assert.That(control.ItemContainerStyle).IsSameReferenceAs(style);
    });

    /// <summary>Verifies the quick access toolbar and the application menu are logical children of the ribbon, and a loaded ribbon gets the default ones.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheToolBarAndTheMenuAreLogicalChildren() => OnFreshThread(static async () =>
    {
        var ribbon = new WpfRibbon();
        var toolBar = new RibbonQuickAccessToolBar();
        var menu = new RibbonApplicationMenu();
        ribbon.QuickAccessToolBar = toolBar;
        ribbon.ApplicationMenu = menu;
        List<object> children = [];
        foreach (var child in LogicalTreeHelper.GetChildren(ribbon))
        {
            children.Add(child);
        }

        var parents = (ReferenceEquals(toolBar.Parent, ribbon), ReferenceEquals(menu.Parent, ribbon));
        ribbon.QuickAccessToolBar = null;
        ribbon.ApplicationMenu = null;
        var released = (toolBar.Parent is null, menu.Parent is null);
        using var scene = RibbonScene.Create(new RibbonTab { Header = Home });

        await Assert.That(children).Contains(toolBar);
        await Assert.That(children).Contains(menu);
        await Assert.That(parents).IsEqualTo((true, true));
        await Assert.That(released).IsEqualTo((true, true));
        await Assert.That(scene.Ribbon.QuickAccessToolBar).IsNotNull();
        await Assert.That(scene.Ribbon.ApplicationMenu).IsNotNull();
    });

    /// <summary>Verifies a toolbar below the ribbon moves out of the title bar, and an empty toolbar hides its places.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheToolBarMovesBelowTheRibbon() => OnFreshThread(static async () =>
    {
        var toolBar = new RibbonQuickAccessToolBar();
        using var scene = RibbonScene.Create(new RibbonTab { Header = Home });
        var ribbon = scene.Ribbon;
        ribbon.QuickAccessToolBar = toolBar;
        _ = toolBar.Items.Add(new RibbonButton());
        scene.Layout();
        var top = Find<ContentPresenter>(ribbon, "QatTopHostContentPresenter");
        var bottom = Find<ContentPresenter>(ribbon, "QatBottomHostContentPresenter");
        var host = Find<Grid>(ribbon, QatTopHostName);
        var bottomHost = Find<Border>(ribbon, QatBottomHostName);
        var above = (top.Content == toolBar, bottom.Content is null, host.Visibility);
        ribbon.ShowQuickAccessToolBarOnTop = false;
        scene.Layout();
        var below = (top.Content is null, bottom.Content == toolBar, host.Visibility);
        var bottomShown = bottomHost.Visibility;
        toolBar.Items.Clear();
        scene.Layout();
        var empty = (host.Visibility, bottomHost.Visibility);

        await Assert.That(above).IsEqualTo((true, true, Visibility.Visible));
        await Assert.That(below).IsEqualTo((true, true, Visibility.Collapsed));
        await Assert.That(bottomShown).IsEqualTo(Visibility.Visible);
        await Assert.That(empty).IsEqualTo((Visibility.Collapsed, Visibility.Collapsed));
    });

    /// <summary>Verifies the groups have a fixed height and the tabs are shown in the presenter of the template.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheTabsShowInTheGroupsBorder() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = Home }, new RibbonTab { Header = Insert });
        var ribbon = scene.Ribbon;
        var groups = Find<Border>(ribbon, "groupsBorder");
        var host = Find<ContentControl>(ribbon, "mainItemsPresenterHost");
        var panel = VisualTreeHelper.GetParent(ribbon.ItemContainerGenerator.ContainerFromIndex(0)!);
        var layout = (groups.Height, host.Content == groups, panel is RibbonTabsPanel);

        await Assert.That(layout).IsEqualTo((GroupsHeight, true, true));
    });

    /// <summary>Verifies the help pane content shows to the right of the tab headers.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheHelpPaneShowsRightOfTheHeaders() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = Home });
        scene.Ribbon.HelpPaneContent = new Border { Width = HelpWidth, Height = HelpHeight };
        scene.Layout();
        var help = Find<ContentPresenter>(scene.Ribbon, HelpPaneName);
        var headers = GetInternal<RibbonTabHeaderItemsControl>(scene.Ribbon, nameof(RibbonTabHeaderItemsControl));
        var right = help.TranslatePoint(default, scene.Ribbon).X >= headers.TranslatePoint(default, scene.Ribbon).X + headers.ActualWidth;
        var edge = help.TranslatePoint(new(help.ActualWidth, 0), scene.Ribbon).X;

        await Assert.That(right).IsTrue();
        await Assert.That(edge).IsEqualTo(scene.Ribbon.ActualWidth);
    });

    /// <summary>Counts the values that are set.</summary>
    /// <param name="values">The values.</param>
    /// <returns>The number of values that are not null.</returns>
    private static int CountSet(object?[] values)
    {
        var count = 0;
        foreach (var value in values)
        {
            if (value is not null)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Runs an action and tells whether it threw the exception of an invalid operation.</summary>
    /// <param name="action">The action.</param>
    /// <returns>Whether the exception was thrown.</returns>
    private static bool Throws(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>The data of a tab.</summary>
    /// <param name="Name">The name of the tab.</param>
    private sealed record TabItemData(string Name);
}
