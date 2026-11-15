// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;
using System.Windows.Media;
using static RPF.Ribbon.Tests.RibbonTabScene;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the contextual tab group: its defaults, its default style, its tabs, its mouse handling and its automation peer.</summary>
[NotInParallel]
public sealed class RibbonContextualTabGroupTests
{
    /// <summary>The header of a group.</summary>
    private const string Tools = "Tools";

    /// <summary>The header of a tab.</summary>
    private const string Format = "Format";

    /// <summary>The header of another tab.</summary>
    private const string Design = "Design";

    /// <summary>The header of a regular tab.</summary>
    private const string Home = "Home";

    /// <summary>The name of the border around a group.</summary>
    private const string OuterBorderName = "OuterBorder";

    /// <summary>The name of the border around the header of a group.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The radius of the upper corners of the borders.</summary>
    private const double Corner = 2;

    /// <summary>The width a group is measured with.</summary>
    private const double GroupWidth = 200;

    /// <summary>The height a group is measured with.</summary>
    private const double GroupHeight = 60;

    /// <summary>The position of the pointer inside a group.</summary>
    private const double Pointer = 4;

    /// <summary>The number of stops of the light on the header.</summary>
    private const int StopCount = 2;

    /// <summary>The number the header shows in the test of the string format.</summary>
    private const int Number = 5;

    /// <summary>The number of clicks of a double click.</summary>
    private const int DoubleClick = 2;

    /// <summary>The padding of the group in the test of the style.</summary>
    private const double Pad = 3;

    /// <summary>The middle of the unit square.</summary>
    private const double Middle = 0.5;

    /// <summary>The name of the property that tells whether the label shows as a tooltip.</summary>
    private const string ShowLabelToolTipName = "ShowLabelToolTip";

    /// <summary>The name of the method that prepares a group for an item.</summary>
    private const string PrepareName = "PrepareTabGroupHeader";

    /// <summary>The name of the property of the first visible tab.</summary>
    private const string FirstVisibleTabName = "FirstVisibleTab";

    /// <summary>Verifies the defaults of WPF: the group is collapsed, takes no focus and has no header.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task HasTheDefaultsOfWpf() => OnFreshThread(static async () =>
    {
        var group = new RibbonContextualTabGroup();
        var offscreen = AutomationProperties.GetIsOffscreenBehavior(group);

        await Assert.That(group.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(group.Focusable).IsFalse();
        await Assert.That(group.Header).IsNull();
        await Assert.That(group.HeaderTemplate).IsNull();
        await Assert.That(group.HeaderTemplateSelector).IsNull();
        await Assert.That(group.HeaderStringFormat).IsNull();
        await Assert.That(group.Ribbon).IsNull();
        await Assert.That(offscreen).IsEqualTo(IsOffscreenBehavior.FromClip);
        await Assert.That(RibbonContextualTabGroup.RibbonProperty).IsSameReferenceAs(RibbonControlService.RibbonProperty);
    });

    /// <summary>Verifies a group is never hidden, only collapsed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task HiddenBecomesCollapsed() => OnFreshThread(static async () =>
    {
        var group = new RibbonContextualTabGroup { Visibility = Visibility.Hidden };
        var hidden = group.Visibility;
        group.Visibility = Visibility.Visible;
        var visible = group.Visibility;

        await Assert.That(hidden).IsEqualTo(Visibility.Collapsed);
        await Assert.That(visible).IsEqualTo(Visibility.Visible);
    });

    /// <summary>Verifies the header becomes a logical child of the group, and leaves when the header changes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheHeaderIsALogicalChild() => OnFreshThread(static async () =>
    {
        var first = new TextBlock { Text = Tools };
        var second = new TextBlock { Text = Format };
        var group = new RibbonContextualTabGroup { Header = first };
        var firstParent = LogicalTreeHelper.GetParent(first);
        group.Header = second;
        var firstAfter = LogicalTreeHelper.GetParent(first);
        var secondAfter = LogicalTreeHelper.GetParent(second);

        await Assert.That(firstParent).IsSameReferenceAs(group);
        await Assert.That(firstAfter).IsNull();
        await Assert.That(secondAfter).IsSameReferenceAs(group);
    });

    /// <summary>Verifies the default style: the group is as high as a window caption, and its template has two rounded borders around the header.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheDefaultStyleBuildsTheBorders() => OnFreshThread(static async () =>
    {
        var group = Prepare(new RibbonContextualTabGroup { Header = Tools, Background = Brushes.Red, Padding = new(Pad), BorderBrush = Brushes.Blue, BorderThickness = new(1) });
        var outer = Find<Border>(group, OuterBorderName);
        var inner = Find<Border>(group, InnerBorderName);
        var light = inner.Background as RadialGradientBrush;
        CornerRadius corners = new(Corner, Corner, 0, 0);
        Thickness border = new(1);
        Thickness padding = new(Pad);
        Thickness innerBorder = new(1, 1, 1, Corner);
        Point middle = new(Middle, 1);

        await Assert.That(group.Height).IsEqualTo(SystemParameters.WindowCaptionHeight);
        await Assert.That(TextBlock.GetTextAlignment(group)).IsEqualTo(TextAlignment.Center);
        await Assert.That(group.FocusVisualStyle).IsNull();
        await Assert.That(group.Focusable).IsFalse();
        await Assert.That(outer.Background).IsSameReferenceAs(Brushes.Red);
        await Assert.That(outer.BorderBrush).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(outer.BorderThickness).IsEqualTo(border);
        await Assert.That(outer.Padding).IsEqualTo(padding);
        await Assert.That(outer.CornerRadius).IsEqualTo(corners);
        await Assert.That(inner.BorderBrush).IsSameReferenceAs(Brushes.Red);
        await Assert.That(inner.BorderThickness).IsEqualTo(innerBorder);
        await Assert.That(inner.CornerRadius).IsEqualTo(corners);
        await Assert.That(light).IsNotNull();
        await Assert.That(light!.IsFrozen).IsTrue();
        await Assert.That(light.GradientStops.Count).IsEqualTo(StopCount);
        await Assert.That(light.GradientOrigin).IsEqualTo(middle);
        await Assert.That(light.Center).IsEqualTo(middle);
        await Assert.That(light.RadiusY).IsEqualTo(1.0);
    });

    /// <summary>Verifies the borders follow the background of the group.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheBordersFollowTheBackground() => OnFreshThread(static async () =>
    {
        var group = Prepare(new RibbonContextualTabGroup { Background = Brushes.Red });
        var outer = Find<Border>(group, OuterBorderName);
        var inner = Find<Border>(group, InnerBorderName);
        group.Background = Brushes.Green;
        await Assert.That(outer.Background).IsSameReferenceAs(Brushes.Green);
        await Assert.That(inner.BorderBrush).IsSameReferenceAs(Brushes.Green);
    });

    /// <summary>Verifies a header that is text shows in a text block that is trimmed with an ellipsis.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task AStringHeaderShowsAsTrimmedText() => OnFreshThread(static async () =>
    {
        var group = Prepare(new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible });
        group.Measure(new(GroupWidth, GroupHeight));
        group.Arrange(new(0, 0, GroupWidth, GroupHeight));
        var text = FindText(group);

        await Assert.That(text).IsNotNull();
        await Assert.That(text!.Text).IsEqualTo(Tools);
        await Assert.That(text.TextTrimming).IsEqualTo(TextTrimming.CharacterEllipsis);
    });

    /// <summary>Verifies a header that is not text is shown with the string format, and a header template replaces the text.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheHeaderTemplateAndTheFormatShowTheHeader() => OnFreshThread(static async () =>
    {
        var formatted = Prepare(new RibbonContextualTabGroup { Header = Number, HeaderStringFormat = "N{0}", Visibility = Visibility.Visible });
        formatted.Measure(new(GroupWidth, GroupHeight));
        formatted.Arrange(new(0, 0, GroupWidth, GroupHeight));
        var templated = Prepare(new RibbonContextualTabGroup
        {
            Header = Tools,
            Visibility = Visibility.Visible,
            HeaderTemplate = new DataTemplate { Factory = static _ => new Border { Tag = "Templated" } },
        });
        templated.Measure(new(GroupWidth, GroupHeight));
        templated.Arrange(new(0, 0, GroupWidth, GroupHeight));

        await Assert.That(FindText(formatted)?.Text).IsEqualTo("N5");
        await Assert.That(FindFirstOf<Border>(templated, static border => Equals(border.Tag, "Templated"))).IsNotNull();
    });

    /// <summary>Verifies the label of the group shows as a tooltip on request, and is removed again.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheLabelCanShowAsATooltip() => OnFreshThread(static async () =>
    {
        var group = Prepare(new RibbonContextualTabGroup { Header = Tools });
        group.Measure(new(GroupWidth, GroupHeight));
        var before = GetInternal<bool>(group, ShowLabelToolTipName);
        SetInternal(group, ShowLabelToolTipName, true);
        var shown = GetInternal<bool>(group, ShowLabelToolTipName);
        var tip = ((FrameworkElement)VisualTreeHelper.GetChild(group, 0)).ToolTip as RibbonToolTip;
        SetInternal(group, ShowLabelToolTipName, false);
        var after = GetInternal<bool>(group, ShowLabelToolTipName);

        await Assert.That(before).IsFalse();
        await Assert.That(shown).IsTrue();
        await Assert.That(tip?.Title).IsEqualTo(Tools);
        await Assert.That(after).IsFalse();
    });

    /// <summary>Verifies a header and the format of an item copied by the items control only fill what the group has not set itself.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task PreparingCopiesTheHeaderOnlyWhenItIsNotSet() => OnFreshThread(static async () =>
    {
        var template = new DataTemplate();
        var empty = new RibbonContextualTabGroup();
        var own = new RibbonContextualTabGroup { Header = Format };
        _ = Call(empty, PrepareName, Tools, template, null, "{0}!");
        _ = Call(own, PrepareName, Tools, null, null, null);
        var self = new RibbonContextualTabGroup { Header = Design };
        _ = Call(self, PrepareName, self, template, null, null);

        await Assert.That(empty.Header).IsEqualTo(Tools);
        await Assert.That(empty.HeaderTemplate).IsSameReferenceAs(template);
        await Assert.That(empty.HeaderStringFormat).IsEqualTo("{0}!");
        await Assert.That(own.Header).IsEqualTo(Format);
        await Assert.That(own.HeaderTemplate).IsNull();
        await Assert.That(self.HeaderTemplate).IsNull();
    });

    /// <summary>Verifies the tabs of a group are the contextual tabs with its header, the group is given to them, and the first visible one is found.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheGroupFindsItsTabs() => OnFreshThread(static async () =>
    {
        var group = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        var first = new RibbonTab { Header = Format, ContextualTabGroupHeader = Tools };
        var second = new RibbonTab { Header = Design, ContextualTabGroupHeader = Tools };
        var other = new RibbonTab { Header = "Other", ContextualTabGroupHeader = "Another" };
        var regular = new RibbonTab { Header = Home };
        using var scene = RibbonContextualScene.Create([regular, first, second, other], group);
        var tabs = new List<RibbonTab>(GetInternal<IEnumerable<RibbonTab>>(group, "Tabs"));
        var firstVisible = GetInternal<RibbonTab?>(group, FirstVisibleTabName);
        first.Visibility = Visibility.Collapsed;
        var afterCollapse = GetInternal<RibbonTab?>(group, FirstVisibleTabName);
        second.Visibility = Visibility.Collapsed;
        var none = GetInternal<RibbonTab?>(group, FirstVisibleTabName);

        await Assert.That(tabs.Count).IsEqualTo(StopCount);
        await Assert.That(tabs[0]).IsSameReferenceAs(first);
        await Assert.That(tabs[1]).IsSameReferenceAs(second);
        await Assert.That(firstVisible).IsSameReferenceAs(first);
        await Assert.That(afterCollapse).IsSameReferenceAs(second);
        await Assert.That(none).IsNull();
        await Assert.That(group.Ribbon).IsSameReferenceAs(scene.Ribbon);
    });

    /// <summary>Verifies the tabs of a group show only while the group is visible, and follow the group when it changes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheTabsFollowTheVisibilityOfTheGroup() => OnFreshThread(static async () =>
    {
        var group = new RibbonContextualTabGroup { Header = Tools };
        var tab = new RibbonTab { Header = Format, ContextualTabGroupHeader = Tools };
        using var scene = RibbonContextualScene.Create([new RibbonTab { Header = Home }, tab], group);
        var collapsed = tab.Visibility;
        group.Visibility = Visibility.Visible;
        var visible = tab.Visibility;
        group.Visibility = Visibility.Hidden;
        var hidden = tab.Visibility;

        await Assert.That(collapsed).IsEqualTo(Visibility.Collapsed);
        await Assert.That(visible).IsEqualTo(Visibility.Visible);
        await Assert.That(hidden).IsEqualTo(Visibility.Collapsed);
    });

    /// <summary>Verifies the group gives itself to a tab when its header is set later, and takes itself off the tabs when it is cleared.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheGroupFollowsTheHeaderAndClearing() => OnFreshThread(static async () =>
    {
        var group = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        var tab = new RibbonTab { Header = Format };
        using var scene = RibbonContextualScene.Create([new RibbonTab { Header = Home }, tab], group);
        var before = tab.ContextualTabGroup;
        tab.ContextualTabGroupHeader = Tools;
        var given = tab.ContextualTabGroup;
        _ = Call(group, "ClearTabGroupHeader");
        var clearedGroup = tab.ContextualTabGroup;

        await Assert.That(before).IsNull();
        await Assert.That(given).IsSameReferenceAs(group);
        await Assert.That(clearedGroup).IsNull();
    });

    /// <summary>Verifies a click on the group selects its first visible tab, and opens a minimized ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task AClickSelectsTheFirstTabOfTheGroup() => OnFreshThread(static async () =>
    {
        var group = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        var home = new RibbonTab { Header = Home, IsSelected = true };
        var format = new RibbonTab { Header = Format, ContextualTabGroupHeader = Tools };
        var design = new RibbonTab { Header = Design, ContextualTabGroupHeader = Tools };
        using var scene = RibbonContextualScene.Create([home, format, design], group);
        scene.Ribbon.IsMinimized = true;

        Move(group, new(Pointer, Pointer));
        var pressed = Press(group, MouseButton.Left, true);
        var captured = group.IsMouseCaptured;
        _ = Press(group, MouseButton.Left, false);
        var state = (scene.Ribbon.IsMinimized, format.IsSelected, design.IsSelected, home.IsSelected, group.IsMouseCaptured);

        await Assert.That(pressed).IsTrue();
        await Assert.That(captured).IsTrue();
        await Assert.That(state).IsEqualTo((false, true, false, false, false));
    });

    /// <summary>Verifies a click whose button is released away from the group selects nothing.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task AClickReleasedAwayDoesNotSelect() => OnFreshThread(static async () =>
    {
        var group = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        var home = new RibbonTab { Header = Home, IsSelected = true };
        var format = new RibbonTab { Header = Format, ContextualTabGroupHeader = Tools };
        using var scene = RibbonContextualScene.Create([home, format], group);

        Move(group, new(Pointer, Pointer));
        _ = Press(group, MouseButton.Left, true);
        Move(scene.Ribbon.Headers, new(Pointer, Pointer));
        var overGroup = group.IsMouseOver;
        Release(group);

        await Assert.That(overGroup).IsFalse();
        await Assert.That(format.IsSelected).IsFalse();
        await Assert.That(home.IsSelected).IsTrue();
        await Assert.That(group.IsMouseCaptured).IsFalse();
    });

    /// <summary>Verifies a double click maximizes the ribbon window, and restores it with the next one.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ADoubleClickMaximizesAndRestoresTheWindow() => OnFreshThread(static async () =>
    {
        var group = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        RibbonWindow window = new() { Content = group, Width = GroupWidth, Height = GroupHeight };
        window.Show();
        window.UpdateLayout();
        var before = window.WindowState;

        var first = DoubleClickOn(group);
        var maximized = window.WindowState;
        var second = DoubleClickOn(group);
        var restored = window.WindowState;
        window.Close();

        await Assert.That(before).IsEqualTo(WindowState.Normal);
        await Assert.That(first.Handled).IsTrue();
        await Assert.That(maximized).IsEqualTo(WindowState.Maximized);
        await Assert.That(second.Handled).IsTrue();
        await Assert.That(restored).IsEqualTo(WindowState.Normal);
    });

    /// <summary>Verifies a right click opens the system menu of the ribbon window.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ARightClickShowsTheSystemMenu() => OnFreshThread(static async () =>
    {
        var group = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        RibbonWindow window = new() { Content = group, Width = GroupWidth, Height = GroupHeight };
        window.Show();
        window.UpdateLayout();
        var before = window.OwnedWindows.Count;

        Move(group, new(Pointer, Pointer));
        _ = Press(group, MouseButton.Right, true);
        _ = Press(group, MouseButton.Right, false);
        var after = window.OwnedWindows.Count;
        window.Close();

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(after).IsEqualTo(1);
    });

    /// <summary>Verifies the automation peer of the group: its class name and its name, which comes from the header.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ThePeerNamesTheGroupAfterItsHeader() => OnFreshThread(static async () =>
    {
        var plain = new RibbonContextualTabGroup { Header = Tools };
        var element = new RibbonContextualTabGroup { Header = new TextBlock { Text = Format } };
        var named = new RibbonContextualTabGroup { Header = Tools };
        AutomationProperties.SetName(named, Design);
        var empty = new RibbonContextualTabGroup();
        var peer = UIElementAutomationPeer.CreatePeerForElement(plain);

        await Assert.That(peer).IsTypeOf<RibbonContextualTabGroupAutomationPeer>();
        await Assert.That(peer!.GetClassName()).IsEqualTo(nameof(RibbonContextualTabGroup));
        await Assert.That(peer.GetName()).IsEqualTo(Tools);
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(element)!.GetName()).IsEqualTo(Format);
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(named)!.GetName()).IsEqualTo(Design);
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(empty)!.GetName()).IsEqualTo(string.Empty);
    });

    /// <summary>Sets an internal property of an object.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="name">The name of the property.</param>
    /// <param name="value">The value.</param>
    private static void SetInternal(object instance, string name, object value) =>
        instance.GetType().GetProperty(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(instance, value);

    /// <summary>Moves the pointer over an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="position">The position in the element.</param>
    private static void Move(UIElement element, Point position) =>
        _ = typeof(UIElement).GetMethod("RaiseMouseMove", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(element, [position]);

    /// <summary>Presses or releases a button of the mouse on an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="button">The button.</param>
    /// <param name="pressed">Whether the button is pressed.</param>
    /// <returns>Whether the element captured the mouse, which it does for a press.</returns>
    private static bool Press(UIElement element, MouseButton button, bool pressed)
    {
        _ = typeof(UIElement).GetMethod("RaiseButtonTransition", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(element, [button, new Point(Pointer, Pointer), pressed]);
        return element.IsMouseCaptured;
    }

    /// <summary>Raises the release of the left button on an element, as it is when the mouse was captured and has moved away.</summary>
    /// <param name="element">The element.</param>
    private static void Release(UIElement element) =>
        element.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = UIElement.MouseUpEvent, Source = element });

    /// <summary>Raises a double click of the left button on an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The event data.</returns>
    private static MouseButtonEventArgs DoubleClickOn(UIElement element)
    {
        var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = UIElement.MouseDownEvent, Source = element };
        typeof(MouseButtonEventArgs).GetProperty(nameof(MouseButtonEventArgs.ClickCount))!.SetValue(args, DoubleClick);
        element.RaiseEvent(args);
        return args;
    }

    /// <summary>Finds the text block that shows the header of a group.</summary>
    /// <param name="group">The group.</param>
    /// <returns>The text block; null when there is none.</returns>
    private static TextBlock? FindText(RibbonContextualTabGroup group) => FindFirstOf<TextBlock>(group, static _ => true);

    /// <summary>Finds the first element of a type below an element, in the order of the visual tree.</summary>
    /// <typeparam name="T">The type.</typeparam>
    /// <param name="root">The element.</param>
    /// <param name="match">The condition the element has to meet.</param>
    /// <returns>The element; null when there is none.</returns>
    private static T? FindFirstOf<T>(DependencyObject root, Func<T, bool> match)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T found && match(found))
            {
                return found;
            }

            if (FindFirstOf(child, match) is { } deeper)
            {
                return deeper;
            }
        }

        return null;
    }
}
