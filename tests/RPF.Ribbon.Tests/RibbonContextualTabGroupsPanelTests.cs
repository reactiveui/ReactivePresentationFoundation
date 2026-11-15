// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;
using static RPF.Ribbon.Tests.RibbonTabScene;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the panel of the headers of the contextual tab groups: how it sizes and places the groups, and how it clips them.</summary>
[NotInParallel]
public sealed class RibbonContextualTabGroupsPanelTests
{
    /// <summary>The header of a group.</summary>
    private const string Tools = "Tools";

    /// <summary>The header of another group.</summary>
    private const string Pictures = "Art";

    /// <summary>The header of a tab.</summary>
    private const string Format = "Format";

    /// <summary>The header of another tab.</summary>
    private const string Design = "Design";

    /// <summary>The header of a tab of the second group.</summary>
    private const string Layout = "Layout";

    /// <summary>The header of a regular tab.</summary>
    private const string Home = "Home";

    /// <summary>A header that is far wider than the headers of the tabs of its group.</summary>
    private const string LongHeader = "A contextual tab group whose header is much longer than its tab";

    /// <summary>The width the panel is measured with when it is to clip the groups.</summary>
    private const double Narrow = 10;

    /// <summary>The height the panel is measured with.</summary>
    private const double PanelHeight = 40;

    /// <summary>The left padding a tab header has before a group asks for more.</summary>
    private const double DefaultPaddingLeft = 9;

    /// <summary>The precision of a comparison of widths.</summary>
    private const double Precision = 0.001;

    /// <summary>Half the thickness of the pen of the separators, which the bounds of a line include.</summary>
    private const double HalfPen = 0.5;

    /// <summary>The number of lines the separators of two groups are.</summary>
    private const int LinesOfTwoGroups = 3;

    /// <summary>The name of the property that tells whether the label shows as a tooltip.</summary>
    private const string ShowLabelToolTipName = "ShowLabelToolTip";

    /// <summary>The name of the property of the panel that hosts the items.</summary>
    private const string HostName = "InternalItemsHost";

    /// <summary>The name of the property of the width of the tab headers of a group.</summary>
    private const string TabsWidthName = "TabsDesiredWidth";

    /// <summary>The name of the property of the width a group was arranged with.</summary>
    private const string ArrangeWidthName = "ArrangeWidth";

    /// <summary>The index of the header of the first tab of a group in the tests with one regular tab and two tabs of a group.</summary>
    private const int SecondHeader = 2;

    /// <summary>Verifies the panel has the properties of WPF, and takes no space without a ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task HasTheDefaultsOfWpf() => OnFreshThread(static async () =>
    {
        var panel = new RibbonContextualTabGroupsPanel();
        panel.Measure(new(double.PositiveInfinity, PanelHeight));

        await Assert.That(RibbonContextualTabGroupsPanel.RibbonProperty).IsSameReferenceAs(RibbonControlService.RibbonProperty);
        await Assert.That(panel.Ribbon).IsNull();
        await Assert.That(panel.DesiredSize).IsEqualTo(default(Size));
        await Assert.That(GetInternal<bool>(panel, "WaitingForMeasure")).IsFalse();
    });

    /// <summary>Verifies each group is as wide as the headers of its tabs, and the panel as wide as the groups.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task AGroupIsAsWideAsItsTabHeaders() => OnFreshThread(static async () =>
    {
        var tools = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        using var scene = RibbonContextualScene.Create(
            [new() { Header = Home }, new() { Header = Format, ContextualTabGroupHeader = Tools }, new() { Header = Design, ContextualTabGroupHeader = Tools }],
            tools);
        var headersWidth = scene.Ribbon.Headers.ItemContainerGenerator.ContainerFromIndex(1) is RibbonTabHeader { } first
            && scene.Ribbon.Headers.ItemContainerGenerator.ContainerFromIndex(SecondHeader) is RibbonTabHeader { } second
            ? first.DesiredSize.Width + second.DesiredSize.Width
            : -1.0;
        var panel = GetInternal<Panel>(scene.Ribbon.GroupHeaders, HostName);

        await Assert.That(GetInternal<double>(tools, TabsWidthName)).IsEqualTo(headersWidth);
        await Assert.That(GetInternal<double>(tools, ArrangeWidthName)).IsEqualTo(headersWidth);
        await Assert.That(tools.ActualWidth).IsEqualTo(headersWidth);
        await Assert.That(panel.DesiredSize.Width).IsEqualTo(headersWidth);
        await Assert.That(GetInternal<double>(tools, "ArrangeX")).IsEqualTo(0.0);
    });

    /// <summary>Verifies the groups are arranged one after the other, each at the bottom of the panel, and a group without a visible tab takes no space.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task GroupsAreArrangedOneAfterTheOther() => OnFreshThread(static async () =>
    {
        var tools = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        var pictures = new RibbonContextualTabGroup { Header = Pictures, Visibility = Visibility.Visible };
        var empty = new RibbonContextualTabGroup { Header = "Empty", Visibility = Visibility.Visible };
        using var scene = RibbonContextualScene.Create(
            [new() { Header = Home }, new() { Header = Format, ContextualTabGroupHeader = Tools }, new() { Header = Layout, ContextualTabGroupHeader = Pictures }],
            tools,
            empty,
            pictures);
        var panel = GetInternal<Panel>(scene.Ribbon.GroupHeaders, HostName);
        var toolsWidth = GetInternal<double>(tools, ArrangeWidthName);
        var picturesX = GetInternal<double>(pictures, "ArrangeX");
        var emptyState = (GetInternal<double>(empty, ArrangeWidthName), empty.ActualWidth);
        var picturesOffset = pictures.TransformToAncestor(panel).Transform(default);
        var toolsOffset = tools.TransformToAncestor(panel).Transform(default);

        await Assert.That(toolsWidth).IsGreaterThan(0.0);
        await Assert.That(picturesX).IsEqualTo(toolsWidth);
        await Assert.That(picturesOffset.X).IsEqualTo(toolsWidth);
        await Assert.That(toolsOffset.Y).IsEqualTo(panel.ActualHeight - tools.DesiredSize.Height);
        await Assert.That(emptyState).IsEqualTo((0.0, 0.0));
    });

    /// <summary>Verifies a collapsed group takes no space, and the group becomes as wide as its tabs once it is shown.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ACollapsedGroupTakesNoSpace() => OnFreshThread(static async () =>
    {
        var tools = new RibbonContextualTabGroup { Header = Tools };
        using var scene = RibbonContextualScene.Create([new() { Header = Home }, new() { Header = Format, ContextualTabGroupHeader = Tools }], tools);
        var collapsed = (GetInternal<double>(tools, ArrangeWidthName), tools.DesiredSize.Width);
        tools.Visibility = Visibility.Visible;
        scene.Layout();
        var shown = GetInternal<double>(tools, ArrangeWidthName);

        await Assert.That(collapsed.Item1).IsEqualTo(0.0);
        await Assert.That(shown).IsGreaterThan(0.0);
    });

    /// <summary>Verifies a group that does not fit is clipped on the right, and later groups get what is left.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task GroupsThatDoNotFitAreClipped() => OnFreshThread(static async () =>
    {
        var tools = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        var pictures = new RibbonContextualTabGroup { Header = Pictures, Visibility = Visibility.Visible };
        using var scene = RibbonContextualScene.Create(
            [new() { Header = Home }, new() { Header = Format, ContextualTabGroupHeader = Tools }, new() { Header = Layout, ContextualTabGroupHeader = Pictures }],
            tools,
            pictures);
        var panel = GetInternal<Panel>(scene.Ribbon.GroupHeaders, HostName);
        var toolsWidth = GetInternal<double>(tools, TabsWidthName);
        panel.Measure(new(toolsWidth + Narrow, PanelHeight));
        var clipped = (GetInternal<double>(tools, ArrangeWidthName), GetInternal<double>(pictures, ArrangeWidthName), panel.DesiredSize.Width);
        panel.Measure(new(Narrow, PanelHeight));
        var firstClipped = (GetInternal<double>(tools, ArrangeWidthName), GetInternal<double>(pictures, ArrangeWidthName));

        await Assert.That(clipped).IsEqualTo((toolsWidth, Narrow, toolsWidth + Narrow));
        await Assert.That(firstClipped).IsEqualTo((Narrow, 0.0));
    });

    /// <summary>Verifies the label of a group whose header is cut off shows as a tooltip, and the tooltip goes when the header fits.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ACutOffHeaderShowsItsLabelAsATooltip() => OnFreshThread(static async () =>
    {
        var tools = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        using var scene = RibbonContextualScene.Create([new() { Header = Home }, new() { Header = Format, ContextualTabGroupHeader = Tools }], tools);
        var panel = GetInternal<Panel>(scene.Ribbon.GroupHeaders, HostName);
        panel.Measure(new(double.PositiveInfinity, PanelHeight));
        var fits = GetInternal<bool>(tools, ShowLabelToolTipName);
        panel.Measure(new(Narrow, PanelHeight));
        var narrow = GetInternal<bool>(tools, ShowLabelToolTipName);
        panel.Measure(new(double.PositiveInfinity, PanelHeight));
        var wide = GetInternal<bool>(tools, ShowLabelToolTipName);
        tools.Header = LongHeader;
        panel.Measure(new(double.PositiveInfinity, PanelHeight));
        var longHeader = GetInternal<bool>(tools, ShowLabelToolTipName);

        await Assert.That(fits).IsFalse();
        await Assert.That(narrow).IsTrue();
        await Assert.That(wide).IsFalse();
        await Assert.That(longHeader).IsTrue();
    });

    /// <summary>Verifies a group whose header is wider than the headers of its tabs asks the panel of the tab headers to pad them, while it has room.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task AWideHeaderAsksTheTabHeadersForPadding() => OnFreshThread(static async () =>
    {
        var tools = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        using var scene = RibbonContextualScene.Create(
            [new() { Header = Home }, new() { Header = Format, ContextualTabGroupHeader = Tools }, new() { Header = Design, ContextualTabGroupHeader = Tools }],
            tools);
        var panel = GetInternal<Panel>(scene.Ribbon.GroupHeaders, HostName);
        var headersPanel = GetInternal<Panel>(scene.Ribbon.Headers, HostName);
        var tabs = GetInternal<double>(tools, TabsWidthName);
        panel.Measure(new(double.PositiveInfinity, PanelHeight));
        var untouched = headersPanel.IsMeasureValid;
        tools.Header = LongHeader;
        panel.InvalidateMeasure();
        panel.Measure(new(double.PositiveInfinity, PanelHeight));
        var ideal = GetInternal<double>(tools, "IdealDesiredWidth");
        var asked = headersPanel.IsMeasureValid;

        await Assert.That(untouched).IsTrue();
        await Assert.That(ideal).IsGreaterThan(tabs);
        await Assert.That(asked).IsFalse();
    });

    /// <summary>Verifies a group whose header is wider than the headers of its tabs settles: the tab headers take the padding and the layout becomes valid.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task AWiderHeaderThanItsTabsSettles() => OnFreshThread(static async () =>
    {
        var pictures = new RibbonContextualTabGroup { Header = LongHeader, Visibility = Visibility.Visible };
        using var scene = RibbonContextualScene.Create([new() { Header = Home }, new() { Header = Layout, ContextualTabGroupHeader = LongHeader }], pictures);
        var headersValid = scene.Ribbon.Headers.IsMeasureValid;
        var height = scene.Ribbon.Headers.ActualHeight;
        var header = (RibbonTabHeader)scene.Ribbon.Headers.ItemContainerGenerator.ContainerFromIndex(1)!;
        var padded = header.Padding.Left > DefaultPaddingLeft;

        await Assert.That(headersValid).IsTrue();
        await Assert.That(height).IsGreaterThan(0.0);
        await Assert.That(padded).IsTrue();
    });

    /// <summary>Verifies the panel shows no groups while the ribbon is collapsed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ACollapsedRibbonShowsNoGroups() => OnFreshThread(static async () =>
    {
        var tools = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        using var scene = RibbonContextualScene.Create([new() { Header = Home }, new() { Header = Format, ContextualTabGroupHeader = Tools }], tools);
        var panel = GetInternal<Panel>(scene.Ribbon.GroupHeaders, HostName);
        var shown = panel.DesiredSize.Width;
        scene.Ribbon.IsCollapsed = true;
        panel.InvalidateMeasure();
        panel.Measure(new(double.PositiveInfinity, PanelHeight));
        var collapsed = panel.DesiredSize;

        await Assert.That(shown).IsGreaterThan(0.0);
        await Assert.That(collapsed).IsEqualTo(default(Size));
    });

    /// <summary>Verifies the panel measures the panel of the tab headers again while it waits for this panel to be measured.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task WaitingForTheMeasureInvalidatesTheTabHeaders() => OnFreshThread(static async () =>
    {
        var tools = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        using var scene = RibbonContextualScene.Create([new() { Header = Home }, new() { Header = Format, ContextualTabGroupHeader = Tools }], tools);
        var panel = (RibbonContextualTabGroupsPanel)GetInternal<Panel>(scene.Ribbon.GroupHeaders, HostName);
        var headersPanel = GetInternal<Panel>(scene.Ribbon.Headers, HostName);
        var valid = headersPanel.IsMeasureValid;
        panel.InvalidateMeasure();
        panel.Measure(new(double.PositiveInfinity, PanelHeight));
        var withoutWaiting = headersPanel.IsMeasureValid;
        typeof(RibbonContextualTabGroupsPanel).GetProperty("WaitingForMeasure", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(panel, true);
        panel.InvalidateMeasure();
        panel.Measure(new(double.PositiveInfinity, PanelHeight));
        var waiting = headersPanel.IsMeasureValid;

        await Assert.That(valid).IsTrue();
        await Assert.That(withoutWaiting).IsTrue();
        await Assert.That(waiting).IsFalse();
    });

    /// <summary>Verifies the panel draws a line to the left of the first group and to the right of each group, in the border color of the ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task SeparatorsAreDrawnBetweenTheGroups() => OnFreshThread(static async () =>
    {
        var tools = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        var pictures = new RibbonContextualTabGroup { Header = Pictures, Visibility = Visibility.Visible };
        using var scene = RibbonContextualScene.Create(
            [new() { Header = Home }, new() { Header = Format, ContextualTabGroupHeader = Tools }, new() { Header = Layout, ContextualTabGroupHeader = Pictures }],
            tools,
            pictures);
        var panel = GetInternal<Panel>(scene.Ribbon.GroupHeaders, HostName);
        scene.Ribbon.BorderBrush = null;
        var withoutBrush = Render(panel).Count;
        scene.Ribbon.BorderBrush = Brushes.Gray;
        var lines = Render(panel);
        var firstX = lines[0].X;

        await Assert.That(lines.Count - withoutBrush).IsEqualTo(LinesOfTwoGroups);
        await Assert.That(firstX).IsEqualTo(-HalfPen);
    });

    /// <summary>Renders what the panel draws on its own into a drawing, and gives the bounds of each line.</summary>
    /// <param name="panel">The panel.</param>
    /// <returns>The bounds of the lines.</returns>
    private static List<Rect> Render(Panel panel)
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            _ = typeof(RibbonContextualTabGroupsPanel).GetMethod("OnRender", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(panel, [context]);
        }

        List<Rect> bounds = [];
        if (visual.Drawing is { } drawing)
        {
            foreach (var child in drawing.Children)
            {
                bounds.Add(child.Bounds);
            }
        }

        return bounds;
    }
}
