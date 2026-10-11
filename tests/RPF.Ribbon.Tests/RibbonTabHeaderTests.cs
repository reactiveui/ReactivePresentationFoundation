// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using static RPF.Ribbon.Tests.RibbonTabScene;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the header of a tab: its properties, its default style and states, and how it follows its tab and its ribbon.</summary>
[NotInParallel]
public sealed class RibbonTabHeaderTests
{
    /// <summary>A header of a tab.</summary>
    private const string Home = "Home";

    /// <summary>A header of a second tab.</summary>
    private const string Insert = "Insert";

    /// <summary>The header of a contextual tab group.</summary>
    private const string ToolsHeader = "Tools";

    /// <summary>The radius of the upper corners of the borders.</summary>
    private const double CornerSize = 3;

    /// <summary>The minimum height of a tab header.</summary>
    private const double MinHeight = 22;

    /// <summary>The distance in device independent pixels between the bottom of a header and its key tip.</summary>
    private const double KeyTipOffset = 3;

    /// <summary>The names of the parts of the template.</summary>
    private const string OuterBorderName = "PART_OuterBorder";

    /// <summary>The name of the inner border of the template.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The name of the root of the template.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The number of tabs whose headers do not fit the strip even when they are clipped to the least width.</summary>
    private const int ManyTabs = 40;

    /// <summary>The number of clicks of a double click.</summary>
    private const int DoubleClick = 2;

    /// <summary>The binding flags of the internal members.</summary>
    private const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>The color of the text of a disabled header.</summary>
    private static readonly Color DisabledColor = Color.FromRgb(0x9E, 0x9E, 0x9E);

    /// <summary>The margin of the default style.</summary>
    private static readonly Thickness DefaultMargin = new(0, 1, 0, 0);

    /// <summary>The padding of the default style.</summary>
    private static readonly Thickness DefaultPadding = new(9, 1, 9, 0);

    /// <summary>Verifies the properties of the header share the dependency properties of WPF, and have the defaults of WPF.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task HasTheDefaultsOfWpf() => OnFreshThread(static async () =>
    {
            var header = new RibbonTabHeader();

            await Assert.That(RibbonTabHeader.RibbonProperty).IsSameReferenceAs(RibbonControlService.RibbonProperty);
            await Assert.That(RibbonTabHeader.MouseOverBackgroundProperty).IsSameReferenceAs(RibbonControlService.MouseOverBackgroundProperty);
            await Assert.That(RibbonTabHeader.MouseOverBorderBrushProperty).IsSameReferenceAs(RibbonControlService.MouseOverBorderBrushProperty);
            await Assert.That(RibbonTabHeader.FocusedBackgroundProperty).IsSameReferenceAs(RibbonControlService.FocusedBackgroundProperty);
            await Assert.That(RibbonTabHeader.FocusedBorderBrushProperty).IsSameReferenceAs(RibbonControlService.FocusedBorderBrushProperty);
            await Assert.That(RibbonTabHeader.CheckedBackgroundProperty).IsSameReferenceAs(RibbonControlService.CheckedBackgroundProperty);
            await Assert.That(RibbonTabHeader.CheckedBorderBrushProperty).IsSameReferenceAs(RibbonControlService.CheckedBorderBrushProperty);
            await Assert.That(header.IsRibbonTabSelected).IsFalse();
            await Assert.That(header.IsContextualTab).IsFalse();
            await Assert.That(header.ContextualTabGroup).IsNull();
            await Assert.That(header.Ribbon).IsNull();
            await Assert.That(ToolTipService.GetShowOnDisabled(header)).IsTrue();
            await Assert.That(AutomationProperties.GetIsOffscreenBehavior(header)).IsEqualTo(IsOffscreenBehavior.FromClip);
            await Assert.That(GetInternal<RibbonTab>(header, nameof(RibbonTab))).IsNull();
    });

    /// <summary>Verifies the brushes of the states round-trip through the ribbon control service.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheBrushesRoundTrip() => OnFreshThread(static async () =>
    {
            var header = new RibbonTabHeader
            {
                MouseOverBackground = Brushes.Red,
                MouseOverBorderBrush = Brushes.Green,
                FocusedBackground = Brushes.Blue,
                FocusedBorderBrush = Brushes.Yellow,
                CheckedBackground = Brushes.Orange,
                CheckedBorderBrush = Brushes.Purple,
            };

            await Assert.That(RibbonControlService.GetMouseOverBackground(header)).IsSameReferenceAs(Brushes.Red);
            await Assert.That(RibbonControlService.GetMouseOverBorderBrush(header)).IsSameReferenceAs(Brushes.Green);
            await Assert.That(RibbonControlService.GetFocusedBackground(header)).IsSameReferenceAs(Brushes.Blue);
            await Assert.That(RibbonControlService.GetFocusedBorderBrush(header)).IsSameReferenceAs(Brushes.Yellow);
            await Assert.That(RibbonControlService.GetCheckedBackground(header)).IsSameReferenceAs(Brushes.Orange);
            await Assert.That(RibbonControlService.GetCheckedBorderBrush(header)).IsSameReferenceAs(Brushes.Purple);
    });

    /// <summary>Verifies the default style takes the colors from the ribbon, and the template has the parts of WPF.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task DefaultStyleTakesTheColorsOfTheRibbon() => OnFreshThread(static async () =>
    {
            // The first tab is selected, which the second is not.
            using var scene = Create(new RibbonTab { Header = Insert }, new RibbonTab { Header = Home });
            scene.Ribbon.Background = Brushes.Beige;
            scene.Ribbon.BorderBrush = Brushes.Gray;
            scene.Ribbon.MouseOverBorderBrush = Brushes.Red;
            scene.Ribbon.FocusedBorderBrush = Brushes.Blue;
            var header = scene.HeaderAt(1)!;
            var outer = Find<Border>(header, OuterBorderName);
            var inner = Find<Border>(header, InnerBorderName);
            var grid = Find<Grid>(header, MainGridName);
            var presenter = (ContentPresenter)VisualTreeHelper.GetChild(inner, 0);
            var checkedBackground = header.CheckedBackground as LinearGradientBrush;

            await Assert.That(header.Margin).IsEqualTo(DefaultMargin);
            await Assert.That(header.Padding).IsEqualTo(DefaultPadding);
            await Assert.That(header.MinHeight).IsEqualTo(MinHeight);
            await Assert.That(header.Background).IsSameReferenceAs(Brushes.Beige);
            await Assert.That(header.BorderBrush).IsSameReferenceAs(Brushes.Transparent);
            await Assert.That(header.CheckedBorderBrush).IsSameReferenceAs(Brushes.Gray);
            await Assert.That(header.MouseOverBorderBrush).IsSameReferenceAs(Brushes.Red);
            await Assert.That(header.FocusedBorderBrush).IsSameReferenceAs(Brushes.Blue);
            await Assert.That(header.FocusVisualStyle).IsNull();
            await Assert.That(checkedBackground).IsNotNull();
            await Assert.That(outer.Background).IsSameReferenceAs(Brushes.Beige);
            await Assert.That(outer.BorderThickness).IsEqualTo(new(1, 1, 1, 0));
            await Assert.That(outer.CornerRadius).IsEqualTo(new(CornerSize, CornerSize, 0, 0));
            await Assert.That(grid.SnapsToDevicePixels).IsTrue();
            await Assert.That(presenter.Content).IsEqualTo(Home);
            await Assert.That(presenter.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Center);
    });

    /// <summary>Verifies the header takes everything it shows from its tab, which is found through its position in the tab header items control.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheHeaderFindsItsTabAndTakesFromIt() => OnFreshThread(static async () =>
    {
            var first = new RibbonTab { Header = Home, KeyTip = "H" };
            var second = new RibbonTab { Header = Insert, IsEnabled = false, Visibility = Visibility.Collapsed };
            using var scene = Create(first, second);
            var header = scene.HeaderAt(1)!;
            var found = GetInternal<RibbonTab>(header, nameof(RibbonTab));
            var state = (header.Content, header.IsEnabled, header.Visibility, header.Ribbon);
            var other = scene.HeaderAt(0)!;
            var otherState = (KeyTipService.GetKeyTip(other), other.IsContextualTab, other.ContextualTabGroup);

            await Assert.That(found).IsSameReferenceAs(second);
            await Assert.That(state).IsEqualTo((Insert, false, Visibility.Collapsed, scene.Ribbon));
            await Assert.That(otherState.Item1).IsEqualTo("H");
            await Assert.That(otherState.IsContextualTab).IsFalse();
            await Assert.That(otherState.ContextualTabGroup).IsNull();
    });

    /// <summary>Verifies the header of a contextual tab reports it, and the group the tab has.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheHeaderOfAContextualTabReportsIt() => OnFreshThread(static async () =>
    {
            var tab = new RibbonTab { Header = Home };
            using var scene = Create(tab);
            var header = scene.HeaderAt(0)!;
            var group = new RibbonContextualTabGroup { Header = ToolsHeader };
            tab.ContextualTabGroupHeader = ToolsHeader;
            typeof(RibbonTab).GetProperty(nameof(RibbonTab.ContextualTabGroup))!.SetValue(tab, group);
            var state = (header.IsContextualTab, header.ContextualTabGroup);

            await Assert.That(state.IsContextualTab).IsTrue();
            await Assert.That(state.ContextualTabGroup).IsSameReferenceAs(group);
    });

    /// <summary>Verifies the border and the background of the header show the state of its tab: selected, minimized, contextual and disabled.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheStatesChangeTheBorderAndTheBackground() => OnFreshThread(static async () =>
    {
            var first = new RibbonTab { Header = Home };
            var second = new RibbonTab { Header = Insert };
            using var scene = Create(first, second);
            scene.Ribbon.BorderBrush = Brushes.Gray;
            scene.Ribbon.Background = Brushes.Beige;
            var header = scene.HeaderAt(0)!;
            var outer = Find<Border>(header, OuterBorderName);
            var inner = Find<Border>(header, InnerBorderName);
            var plainHeader = scene.HeaderAt(1)!;
            var plainOuter = Find<Border>(plainHeader, OuterBorderName);
            var plain = (Border: ColorOf(plainOuter.BorderBrush), Fill: ColorOf(plainOuter.Background), Inner: Find<Border>(plainHeader, InnerBorderName).BorderBrush);
            first.IsSelected = true;
            var selected = (Border: ColorOf(outer.BorderBrush), Fill: outer.Background, Inner: inner.BorderBrush);
            scene.Ribbon.IsMinimized = true;
            var minimized = (Border: ColorOf(outer.BorderBrush), Fill: ColorOf(outer.Background));
            scene.Ribbon.IsMinimized = false;
            var group = new RibbonContextualTabGroup { Background = Brushes.Orange };
            first.ContextualTabGroupHeader = ToolsHeader;
            typeof(RibbonTab).GetProperty(nameof(RibbonTab.ContextualTabGroup))!.SetValue(first, group);
            first.CoerceValue(UIElement.VisibilityProperty);
            first.IsSelected = true;
            scene.Layout();
            var contextual = (Border: ColorOf(outer.BorderBrush), Inner: inner.BorderBrush);
            first.IsEnabled = false;
            var foreground = ColorOf(TextElement.GetForeground(Find<Grid>(header, MainGridName)));

            await Assert.That(plain).IsEqualTo((Colors.Transparent, Colors.Beige, null));
            await Assert.That(selected.Border).IsEqualTo(Colors.Gray);
            await Assert.That(selected.Fill).IsTypeOf<LinearGradientBrush>();
            await Assert.That(selected.Inner).IsNull();
            await Assert.That(minimized).IsEqualTo((Colors.Transparent, Colors.Beige));
            await Assert.That(contextual.Border).IsEqualTo(Colors.Orange);
            await Assert.That(contextual.Inner).IsNotNull();
            await Assert.That(foreground).IsEqualTo(DisabledColor);
    });

    /// <summary>Verifies the key tip of the header is placed below it, and the header selects its tab and opens a minimized ribbon when the key tip is typed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task KeyTipIsPlacedBelowTheHeaderAndSelectsTheTab() => OnFreshThread(static async () =>
    {
            var first = new RibbonTab { Header = Home, KeyTip = "H" };
            var second = new RibbonTab { Header = Insert, KeyTip = "N" };
            using var scene = Create(first, second);
            var header = scene.HeaderAt(1)!;
            var args = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent };
            header.RaiseEvent(args);
            var placement = (args.KeyTipHorizontalPlacement, args.KeyTipVerticalPlacement, args.PlacementTarget, args.KeyTipVisibility);
            var offsetBelow = args.KeyTipVerticalOffset >= header.ActualHeight + KeyTipOffset;
            var foreign = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = new Button() };
            header.RaiseEvent(foreign);
            scene.Ribbon.IsMinimized = true;
            var accessed = new KeyTipAccessedEventArgs { RoutedEvent = KeyTipService.KeyTipAccessedEvent };
            header.RaiseEvent(accessed);
            var state = (second.IsSelected, scene.Ribbon.IsDropDownOpen, accessed.Handled);

            await Assert.That(placement).IsEqualTo((KeyTipHorizontalPlacement.KeyTipCenterAtTargetLeft, KeyTipVerticalPlacement.KeyTipCenterAtTargetTop, (UIElement)scene.Ribbon, Visibility.Visible));
            await Assert.That(offsetBelow).IsTrue();
            await Assert.That(foreign.KeyTipHorizontalPlacement).IsEqualTo(KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter);
            await Assert.That(state).IsEqualTo((true, true, true));
    });

    /// <summary>Verifies the key tip is hidden while the header is scrolled out of the tab header items control.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task KeyTipIsHiddenOutsideTheHeaders() => OnFreshThread(static async () =>
    {
            var tabs = new RibbonTab[ManyTabs];
            for (var i = 0; i < ManyTabs; i++)
            {
                tabs[i] = new RibbonTab { Header = Home + i, KeyTip = "H" };
            }

            using var scene = Create(tabs);
            var first = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent };
            var last = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent };
            scene.HeaderAt(0)!.RaiseEvent(first);
            scene.HeaderAt(ManyTabs - 1)!.RaiseEvent(last);

            await Assert.That(first.KeyTipVisibility).IsEqualTo(Visibility.Visible);
            await Assert.That(last.KeyTipVisibility).IsEqualTo(Visibility.Hidden);
    });

    /// <summary>Verifies a click on the header lets the ribbon select the tab, and a double click minimizes the ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ClicksSelectTheTabAndToggleTheMinimizedState() => OnFreshThread(static async () =>
    {
            var first = new RibbonTab { Header = Home };
            var second = new RibbonTab { Header = Insert };
            using var scene = Create(first, second);
            scene.Ribbon.SelectedIndex = 0;
            var header = scene.HeaderAt(1)!;
            var single = Click(header, 1);
            var selected = (scene.Ribbon.SelectedIndex, second.IsSelected, single.Handled);
            _ = Click(header, 1);
            _ = Click(header, DoubleClick);
            var minimized = scene.Ribbon.IsMinimized;
            _ = Click(header, DoubleClick);
            var restored = scene.Ribbon.IsMinimized;

            await Assert.That(selected).IsEqualTo((1, true, true));
            await Assert.That(minimized).IsTrue();
            await Assert.That(restored).IsFalse();
    });

    /// <summary>Verifies space and enter open the drop down of a minimized ribbon, and a ribbon that is not minimized takes the focus back.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task SpaceAndEnterOpenTheDropDown() => OnFreshThread(static async () =>
    {
            using var scene = Create(new RibbonTab { Header = Home }, new RibbonTab { Header = Insert });
            var header = scene.HeaderAt(0)!;
            var restored = KeyDown(header, Key.Space);
            scene.Ribbon.IsMinimized = true;
            var opened = KeyDown(header, Key.Enter);
            var dropDown = scene.Ribbon.IsDropDownOpen;
            var again = KeyDown(header, Key.Space);
            var other = KeyDown(header, Key.A);

            await Assert.That(restored.Handled).IsTrue();
            await Assert.That(opened.Handled).IsTrue();
            await Assert.That(dropDown).IsTrue();
            await Assert.That(again.Handled).IsFalse();
            await Assert.That(other.Handled).IsFalse();
    });

    /// <summary>Verifies the header keeps its initial padding as the most it has.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task RemembersItsInitialPadding() => OnFreshThread(static async () =>
    {
            var header = new RibbonTabHeader { Padding = new(DoubleClick) };
            var initial = GetInternal<Thickness>(header, nameof(DefaultPadding));
            header.Padding = default;
            var later = GetInternal<Thickness>(header, nameof(DefaultPadding));

            await Assert.That(initial).IsEqualTo(new(DoubleClick));
            await Assert.That(later).IsEqualTo(new(DoubleClick));
    });

    /// <summary>Verifies the peers of the header: the class names, the header control type, and no patterns.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ThePeersDescribeAHeader() => OnFreshThread(static async () =>
    {
            using var scene = Create(new RibbonTab { Header = Home });
            var header = scene.HeaderAt(0)!;
            var peer = new RibbonTabHeaderAutomationPeer(header);
            var created = UIElementAutomationPeer.CreatePeerForElement(header);
            var itemsPeer = (RibbonTabHeaderItemsControlAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(scene.Headers)!;
            var dataPeer = new RibbonTabHeaderDataAutomationPeer(scene.Tabs[0].Header, itemsPeer);
            var itemPeers = itemsPeer.GetChildren();
            var state = (peer.GetClassName(), created, dataPeer.GetAutomationControlType(), dataPeer.IsContentElement(), dataPeer.GetClassName(), dataPeer.GetPattern(PatternInterface.Invoke));

            await Assert.That(state.Item1).IsEqualTo(nameof(RibbonTabHeader));
            await Assert.That(state.created).IsTypeOf<RibbonTabHeaderAutomationPeer>();
            await Assert.That(state.Item3).IsEqualTo(AutomationControlType.Header);
            await Assert.That(state.Item4).IsFalse();
            await Assert.That(state.Item5).IsEqualTo(nameof(RibbonTabHeader));
            await Assert.That(state.Item6).IsNull();
            await Assert.That(itemPeers.Count).IsEqualTo(1);
    });

    /// <summary>Gets the color of a solid brush.</summary>
    /// <param name="brush">The brush.</param>
    /// <returns>The color; transparent for no brush.</returns>
    private static Color ColorOf(Brush? brush) => brush is SolidColorBrush solid ? solid.Color : Colors.Transparent;

    /// <summary>Raises a mouse press on a header with a number of clicks.</summary>
    /// <param name="header">The header.</param>
    /// <param name="clicks">The number of clicks.</param>
    /// <returns>The event data.</returns>
    private static MouseButtonEventArgs Click(RibbonTabHeader header, int clicks)
    {
        var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent, Source = header };
        typeof(MouseButtonEventArgs).GetProperty(nameof(MouseButtonEventArgs.ClickCount))!.SetValue(args, clicks);
        header.RaiseEvent(args);
        return args;
    }

    /// <summary>Raises a key press on a header.</summary>
    /// <param name="header">The header.</param>
    /// <param name="key">The key.</param>
    /// <returns>The event data.</returns>
    private static KeyEventArgs KeyDown(RibbonTabHeader header, Key key)
    {
        var args = new KeyEventArgs(key) { RoutedEvent = UIElement.KeyDownEvent, Source = header };
        header.RaiseEvent(args);
        return args;
    }
}
