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
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using static RPF.Ribbon.Tests.RibbonTabScene;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the tab of the ribbon: its properties, its default style, its groups and how it follows its ribbon and its header.</summary>
[NotInParallel]
public sealed class RibbonTabTests
{
    /// <summary>A header of a tab.</summary>
    private const string Home = "Home";

    /// <summary>A header of a second tab.</summary>
    private const string Insert = "Insert";

    /// <summary>The header of a contextual tab group.</summary>
    private const string GroupHeader = "Table Tools";

    /// <summary>The thickness of the lines beside the header of a tab.</summary>
    private const double LineThickness = 2;

    /// <summary>The left edge of the header in a test that moves the lines.</summary>
    private const double HeaderLeft = 40;

    /// <summary>The right edge of the header in a test that moves the lines.</summary>
    private const double HeaderRight = 120;

    /// <summary>The number of events the selection raises.</summary>
    private const int EventCount = 2;

    /// <summary>The name of the line left of the header.</summary>
    private const string LeftLineName = "OuterLeftLine";

    /// <summary>The name of the line right of the header.</summary>
    private const string RightLineName = "OuterRightLine";

    /// <summary>The name of the scroll viewer of the template.</summary>
    private const string ScrollViewerName = "ScrollViewer";

    /// <summary>The binding flags of the internal members.</summary>
    private const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>Verifies the properties of the tab share the dependency properties of WPF, and have the defaults of WPF.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task HasTheDefaultsOfWpf() => OnFreshThread(static async () =>
    {
            var tab = new RibbonTab();

            await Assert.That(RibbonTab.IsSelectedProperty).IsSameReferenceAs(Selector.IsSelectedProperty);
            await Assert.That(RibbonTab.RibbonProperty).IsSameReferenceAs(RibbonControlService.RibbonProperty);
            await Assert.That(RibbonTab.KeyTipProperty).IsSameReferenceAs(KeyTipService.KeyTipProperty);
            await Assert.That(tab.IsSelected).IsFalse();
            await Assert.That(tab.Focusable).IsFalse();
            await Assert.That(tab.Visibility).IsEqualTo(Visibility.Visible);
            await Assert.That(tab.GroupSizeReductionOrder).IsNull();
            await Assert.That(tab.ContextualTabGroupHeader).IsNull();
            await Assert.That(tab.ContextualTabGroup).IsNull();
            await Assert.That(tab.HeaderStyle).IsNull();
            await Assert.That(tab.Ribbon).IsNull();
            await Assert.That(tab.TabHeaderLeft).IsEqualTo(0.0);
            await Assert.That(tab.TabHeaderRight).IsEqualTo(0.0);
            await Assert.That(tab.KeyTip).IsNull();
            await Assert.That(AutomationProperties.GetIsOffscreenBehavior(tab)).IsEqualTo(IsOffscreenBehavior.FromClip);
            await Assert.That((bool)RibbonTab.IsSelectedProperty.GetMetadata(typeof(RibbonTab)).DefaultValue).IsFalse();
    });

    /// <summary>Verifies the key tip round-trips, and the tab raises the selected and unselected events as it is selected.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task RaisesTheSelectionEvents() => OnFreshThread(static async () =>
    {
            var tab = new RibbonTab { KeyTip = "H" };
            var events = new List<string>();
            tab.AddHandler(Selector.SelectedEvent, new RoutedEventHandler((_, _) => events.Add("selected")));
            tab.AddHandler(Selector.UnselectedEvent, new RoutedEventHandler((_, _) => events.Add("unselected")));

            tab.IsSelected = true;
            tab.IsSelected = false;
            var keyTip = (tab.KeyTip, KeyTipService.GetKeyTip(tab));

            await Assert.That(keyTip).IsEqualTo(("H", "H"));
            await Assert.That(events.Count).IsEqualTo(EventCount);
            await Assert.That(events[0]).IsEqualTo("selected");
            await Assert.That(events[1]).IsEqualTo("unselected");
    });

    /// <summary>Verifies a group is its own container, and any other item is wrapped in a new group.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task GeneratesGroupsAsContainers() => OnFreshThread(static async () =>
    {
            var tab = new RibbonTab { Template = new(typeof(RibbonTab)) { Factory = static _ => new ItemsPresenter() } };
            var group = new RibbonGroup { Header = Home };
            _ = tab.Items.Add(group);
            _ = tab.Items.Add("text");
            tab.Measure(new(Width, Height));

            var first = tab.ItemContainerGenerator.ContainerFromIndex(0);
            var second = tab.ItemContainerGenerator.ContainerFromIndex(1);
            var host = VisualTreeHelper.GetParent(group);

            await Assert.That(first).IsSameReferenceAs(group);
            await Assert.That(host).IsTypeOf<RibbonGroupsPanel>();
            await Assert.That(second).IsTypeOf<RibbonGroup>();
    });

    /// <summary>Verifies the default style makes the tab a key tip scope, shows its groups only while it is selected and draws a line beside its header.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task DefaultStyleShowsTheGroupsOnlyWhileSelected() => OnFreshThread(static async () =>
    {
            var tab = Prepare(new RibbonTab());
            var grid = Find<Grid>(tab, "MainGrid");
            var left = Find<Line>(tab, LeftLineName);
            var right = Find<Line>(tab, RightLineName);
            var scroll = Find<ScrollViewer>(tab, ScrollViewerName);
            var hidden = grid.Visibility;
            tab.IsSelected = true;
            var shown = grid.Visibility;
            var presenter = Find<ItemsPresenter>(tab, nameof(ItemsPresenter));
            var canvas = Find<Canvas>(tab, "BackgroundCanvas");
            var scrolling = (scroll.HorizontalScrollBarVisibility, scroll.VerticalScrollBarVisibility, scroll.CanContentScroll);

            await Assert.That(KeyTipService.GetIsKeyTipScope(tab)).IsTrue();
            await Assert.That(hidden).IsEqualTo(Visibility.Collapsed);
            await Assert.That(shown).IsEqualTo(Visibility.Visible);
            await Assert.That(grid.ClipToBounds).IsTrue();
            await Assert.That((left.StrokeThickness, right.StrokeThickness)).IsEqualTo((LineThickness, LineThickness));
            await Assert.That(scrolling).IsEqualTo((ScrollBarVisibility.Auto, ScrollBarVisibility.Disabled, true));
            await Assert.That(presenter).IsNotNull();
            await Assert.That(canvas.Width).IsEqualTo(0.0);
    });

    /// <summary>Verifies the lines beside the header follow the edges of the header of the tab and the width of the tab.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheLinesFollowTheEdgesOfTheHeader() => OnFreshThread(static async () =>
    {
            var tab = Prepare(new RibbonTab { IsSelected = true });
            var left = Find<Line>(tab, LeftLineName);
            var right = Find<Line>(tab, RightLineName);
            typeof(RibbonTab).GetProperty(nameof(RibbonTab.TabHeaderLeft))!.SetValue(tab, HeaderLeft);
            typeof(RibbonTab).GetProperty(nameof(RibbonTab.TabHeaderRight))!.SetValue(tab, HeaderRight);
            tab.Measure(new(Width, Height));
            tab.Arrange(new(0, 0, Width, Height));
            tab.UpdateLayout();
            var lines = (left.X1, left.X2, right.X1, right.X2);

            await Assert.That(lines).IsEqualTo((0.0, HeaderLeft, HeaderRight, Width));
    });

    /// <summary>Verifies the lines have the border color of the ribbon, and the color of the contextual tab group when there is one.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheLinesTakeTheColorOfTheRibbonOrOfTheGroup() => OnFreshThread(static async () =>
    {
            var tab = new RibbonTab { Header = Home, IsSelected = true };
            using var scene = Create(tab);
            scene.Ribbon.BorderBrush = Brushes.Gray;
            var left = Find<Line>(tab, LeftLineName);
            var plain = left.Stroke;
            var group = new RibbonContextualTabGroup { Background = Brushes.Orange };
            tab.ContextualTabGroupHeader = GroupHeader;
            SetContextualTabGroup(tab, group);
            var contextual = left.Stroke;

            await Assert.That(plain).IsSameReferenceAs(Brushes.Gray);
            await Assert.That(contextual).IsSameReferenceAs(Brushes.Orange);
    });

    /// <summary>Verifies the tab follows the visibility of its contextual tab group: without the group of its header it is collapsed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ATabOfAMissingGroupIsCollapsed() => OnFreshThread(static async () =>
    {
            var tab = new RibbonTab { Header = Home };
            using var scene = Create(tab);
            tab.ContextualTabGroupHeader = GroupHeader;
            var withoutGroup = (tab.Visibility, GetInternal<bool>(tab, nameof(RibbonTabHeader.IsContextualTab)), scene.HeaderAt(0)!.Visibility);
            var group = new RibbonContextualTabGroup { Header = GroupHeader, Visibility = Visibility.Visible };
            typeof(RibbonTab).GetProperty(nameof(RibbonTab.ContextualTabGroup))!.SetValue(tab, group);
            tab.CoerceValue(UIElement.VisibilityProperty);
            var withGroup = (Visible: tab.Visibility, Group: tab.ContextualTabGroup);
            group.Visibility = Visibility.Collapsed;
            tab.CoerceValue(UIElement.VisibilityProperty);
            var hiddenGroup = (tab.Visibility, scene.HeaderAt(0)!.Visibility);

            await Assert.That(withoutGroup).IsEqualTo((Visibility.Collapsed, true, Visibility.Collapsed));
            await Assert.That(withGroup.Visible).IsEqualTo(Visibility.Visible);
            await Assert.That(withGroup.Group).IsSameReferenceAs(group);
            await Assert.That(hiddenGroup).IsEqualTo((Visibility.Collapsed, Visibility.Collapsed));
    });

    /// <summary>Verifies the header of a tab follows the tab: its header, enabled state, visibility, selection and key tip.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheHeaderFollowsTheTab() => OnFreshThread(static async () =>
    {
            var first = new RibbonTab { Header = Home, KeyTip = "H" };
            var second = new RibbonTab { Header = Insert };
            using var scene = Create(first, second);
            var header = scene.HeaderAt(0)!;
            var initial = (header.Content, KeyTipService.GetKeyTip(header), header.IsEnabled, header.Visibility, header.IsRibbonTabSelected, GetInternal<RibbonTab>(header, nameof(RibbonTab)));
            first.Header = Insert;
            scene.Layout();
            header = scene.HeaderAt(0)!;
            first.KeyTip = "I";
            first.IsEnabled = false;
            first.Visibility = Visibility.Collapsed;
            first.IsSelected = true;
            var changed = (header.Content, KeyTipService.GetKeyTip(header), header.IsEnabled, header.Visibility, header.IsRibbonTabSelected);

            await Assert.That(initial).IsEqualTo((Home, "H", true, Visibility.Visible, true, first));
            await Assert.That(changed).IsEqualTo((Insert, "I", false, Visibility.Collapsed, true));
    });

    /// <summary>Verifies the selection of the ribbon moves to another tab when the selected tab is hidden.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task HidingTheSelectedTabSelectsAnotherOne() => OnFreshThread(static async () =>
    {
            var first = new RibbonTab { Header = Home };
            var second = new RibbonTab { Header = Insert };
            using var scene = Create(first, second);
            scene.Ribbon.SelectedIndex = 0;
            var selected = (first.IsSelected, scene.Ribbon.SelectedIndex);
            first.Visibility = Visibility.Collapsed;
            var after = (first.IsSelected, second.IsSelected, scene.Ribbon.SelectedIndex);

            await Assert.That(selected).IsEqualTo((true, 0));
            await Assert.That(after).IsEqualTo((false, true, 1));
    });

    /// <summary>Verifies the style and the template of the header come from the tab, else from the ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheStyleAndTemplateOfTheHeaderComeFromTheTabOrTheRibbon() => OnFreshThread(static async () =>
    {
            var tab = new RibbonTab { Header = Home };
            using var scene = Create(tab);
            var header = scene.HeaderAt(0)!;
            var ribbonStyle = new Style(typeof(RibbonTabHeader));
            var tabStyle = new Style(typeof(RibbonTabHeader));
            var template = new DataTemplate();

            scene.Ribbon.TabHeaderStyle = ribbonStyle;
            scene.Ribbon.TabHeaderTemplate = template;
            var fromRibbon = (tab.HeaderStyle, header.ContentTemplate);
            tab.HeaderStyle = tabStyle;
            var fromTab = tab.HeaderStyle;
            tab.ClearValue(RibbonTab.HeaderStyleProperty);
            var back = tab.HeaderStyle;

            await Assert.That(fromRibbon.HeaderStyle).IsSameReferenceAs(ribbonStyle);
            await Assert.That(fromRibbon.ContentTemplate).IsSameReferenceAs(template);
            await Assert.That(fromTab).IsSameReferenceAs(tabStyle);
            await Assert.That(back).IsSameReferenceAs(ribbonStyle);
    });

    /// <summary>Verifies the key tip of the tab itself is hidden, as its header shows it, and a key tip event of another element is left alone.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheKeyTipOfTheTabIsHidden() => OnFreshThread(static async () =>
    {
            var tab = new RibbonTab { KeyTip = "H" };
            var own = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent };
            tab.RaiseEvent(own);
            var inner = new Button();
            var child = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = inner };
            tab.RaiseEvent(child);
            var accessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent };
            tab.RaiseEvent(accessed);

            await Assert.That(own.KeyTipVisibility).IsEqualTo(Visibility.Collapsed);
            await Assert.That(child.KeyTipVisibility).IsEqualTo(Visibility.Visible);
            await Assert.That(accessed.Handled).IsFalse();
    });

    /// <summary>Verifies the tab prepares and clears its groups: they know their ribbon, and clearing lets them be prepared again.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task PreparesAndClearsItsGroups() => OnFreshThread(static async () =>
    {
            var group = new RibbonGroup { Header = Home };
            var tab = new RibbonTab { Header = Home };
            _ = tab.Items.Add(group);
            using var scene = Create(tab);
            var generator = tab.ItemContainerGenerator;
            var prepared = generator.ContainerFromIndex(0);
            tab.Items.Clear();
            var count = tab.Items.Count;

            await Assert.That(prepared).IsSameReferenceAs(group);
            await Assert.That(count).IsEqualTo(0);
            await Assert.That(scene.Tabs.Length).IsEqualTo(1);
    });

    /// <summary>Verifies the groups of the tab do not take the item properties of the tab.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task GroupsKeepTheirOwnItemProperties() => OnFreshThread(static async () =>
    {
            var template = new DataTemplate();
            var tab = new RibbonTab { ItemTemplate = template, Template = new(typeof(RibbonTab)) { Factory = static _ => new ItemsPresenter() } };
            var group = new RibbonGroup();
            _ = tab.Items.Add(group);
            tab.Measure(new(Width, Height));
            var inherited = group.ItemTemplate;

            await Assert.That(inherited).IsNull();
    });

    /// <summary>Verifies the peer of the tab lists the header, and the groups only while the tab is selected, with the rectangle of the header while it is not.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ThePeerListsTheHeaderAndTheGroupsOfASelectedTab() => OnFreshThread(static async () =>
    {
            var group = new RibbonGroup { Header = Home };
            var first = new RibbonTab { Header = Home };
            _ = first.Items.Add(group);
            var second = new RibbonTab { Header = Insert };
            using var scene = Create(first, second);
            scene.Ribbon.SelectedIndex = 0;
            scene.Layout();
            var headersPeer = UIElementAutomationPeer.CreatePeerForElement(scene.Headers)!;
            _ = headersPeer.GetChildren();
            var selectedPeer = new RibbonTabAutomationPeer(first);
            var otherPeer = new RibbonTabAutomationPeer(second);
            var selectedChildren = selectedPeer.GetChildren();
            var otherChildren = otherPeer.GetChildren();
            var className = selectedPeer.GetClassName();
            var hasGroupPeer = false;
            foreach (var child in selectedChildren)
            {
                hasGroupPeer |= child is RibbonGroupDataAutomationPeer;
            }

            var otherBounds = otherPeer.GetBoundingRectangle();
            var headerBounds = new RibbonTabHeaderAutomationPeer(scene.HeaderAt(1)!).GetBoundingRectangle();

            await Assert.That(className).IsEqualTo(nameof(RibbonTab));
            await Assert.That(selectedChildren.Count).IsGreaterThanOrEqualTo(1);
            await Assert.That(otherChildren.Count).IsLessThanOrEqualTo(1);
            await Assert.That(otherBounds).IsEqualTo(headerBounds);
            await Assert.That(hasGroupPeer).IsTrue();
    });

    /// <summary>Verifies the visible bounding rectangle of a tab that is not selected is that of its header, and that of a selected tab is the one it has.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheVisibleBoundsOfATabThatIsNotSelectedAreThoseOfItsHeader() => OnFreshThread(static async () =>
    {
        var first = new RibbonTab { Header = Home };
        _ = first.Items.Add(new RibbonGroup { Header = Home });
        var second = new RibbonTab { Header = Insert };
        using var scene = Create(first, second);
        scene.Ribbon.SelectedIndex = 0;
        scene.Layout();
        var headersPeer = UIElementAutomationPeer.CreatePeerForElement(scene.Headers)!;
        _ = headersPeer.GetChildren();
        var selectedPeer = new RibbonTabAutomationPeer(first);
        var otherPeer = new RibbonTabAutomationPeer(second);
        _ = otherPeer.GetChildren();
        var headerPeer = new RibbonTabHeaderAutomationPeer(scene.HeaderAt(1)!);
        var method = typeof(AutomationPeer).GetMethod("GetVisibleBoundingRect", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var otherVisible = (Rect)method.Invoke(otherPeer, null)!;
        var headerVisible = (Rect)method.Invoke(headerPeer, null)!;
        var selectedVisible = (Rect)method.Invoke(selectedPeer, null)!;

        await Assert.That(otherVisible).IsEqualTo(headerVisible);
        await Assert.That(selectedVisible).IsEqualTo(selectedPeer.GetBoundingRectangle());
    });

    /// <summary>Verifies the data peer of a tab supports selection, expanding of a minimized ribbon and scrolling into view.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheDataPeerSupportsSelectionAndExpandCollapse() => OnFreshThread(static async () =>
    {
            var first = new RibbonTab { Header = Home };
            var second = new RibbonTab { Header = Insert };
            using var scene = Create(first, second);
            scene.Ribbon.SelectedIndex = 0;
            var ribbonPeer = new RibbonAutomationPeer(scene.Ribbon);
            var dataPeer = new RibbonTabDataAutomationPeer(second, ribbonPeer);
            var selection = (ISelectionItemProvider)dataPeer;
            var expand = (IExpandCollapseProvider)dataPeer;
            var notExpandable = dataPeer.GetPattern(PatternInterface.ExpandCollapse);
            var scrollable = dataPeer.GetPattern(PatternInterface.ScrollItem);
            var notMinimized = expand.ExpandCollapseState;
            var removeSelected = Catch(() => ((ISelectionItemProvider)new RibbonTabDataAutomationPeer(first, ribbonPeer)).RemoveFromSelection());
            var removeOther = Catch(() => selection.RemoveFromSelection());
            var addOther = Catch(() => selection.AddToSelection());
            var addSelected = Catch(() => ((ISelectionItemProvider)new RibbonTabDataAutomationPeer(first, ribbonPeer)).AddToSelection());
            scene.Ribbon.IsMinimized = true;
            var expandable = dataPeer.GetPattern(PatternInterface.ExpandCollapse);
            var closed = expand.ExpandCollapseState;
            expand.Expand();
            var opened = (expand.ExpandCollapseState, second.IsSelected, scene.Ribbon.IsDropDownOpen);
            expand.Collapse();
            var collapsedAgain = scene.Ribbon.IsDropDownOpen;
            var type = ((AutomationPeer)dataPeer).GetAutomationControlType();
            ((IScrollItemProvider)dataPeer).ScrollIntoView();

            await Assert.That(notExpandable).IsNull();
            await Assert.That(scrollable).IsSameReferenceAs(dataPeer);
            await Assert.That(notMinimized).IsEqualTo(ExpandCollapseState.Expanded);
            await Assert.That(expandable).IsSameReferenceAs(dataPeer);
            await Assert.That(closed).IsEqualTo(ExpandCollapseState.Collapsed);
            await Assert.That(opened).IsEqualTo((ExpandCollapseState.Expanded, true, true));
            await Assert.That(collapsedAgain).IsFalse();
            await Assert.That(type).IsEqualTo(AutomationControlType.TabItem);
            await Assert.That(removeSelected).IsTypeOf<InvalidOperationException>();
            await Assert.That(removeOther).IsNull();
            await Assert.That(addOther).IsTypeOf<InvalidOperationException>();
            await Assert.That(addSelected).IsNull();
    });

    /// <summary>Runs an action and returns what it threw.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The exception; null when there was none.</returns>
    private static InvalidOperationException? Catch(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
    }

    /// <summary>Gives a tab its contextual tab group, as its ribbon does.</summary>
    /// <param name="tab">The tab.</param>
    /// <param name="group">The group.</param>
    private static void SetContextualTabGroup(RibbonTab tab, RibbonContextualTabGroup group) =>
        typeof(RibbonTab).GetProperty(nameof(RibbonTab.ContextualTabGroup))!.SetValue(tab, group);
}
