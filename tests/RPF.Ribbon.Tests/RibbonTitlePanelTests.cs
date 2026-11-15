// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using static RPF.Ribbon.Tests.RibbonContextualScene;
using static RPF.Ribbon.Tests.RibbonTabScene;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the panel of the title bar: how it places the quick access toolbar, the headers of the contextual tab groups and the title.</summary>
[NotInParallel]
public sealed class RibbonTitlePanelTests
{
    /// <summary>The header of a group.</summary>
    private const string Tools = "Tools";

    /// <summary>The header of a regular tab, which is long, so that the groups start far to the right.</summary>
    private const string RegularHeader = "Regular tab";

    /// <summary>The header of a tab of the group.</summary>
    private const string Format = "Format";

    /// <summary>The number of regular tabs that push the groups far to the right.</summary>
    private const int RegularTabs = 4;

    /// <summary>The height of the panel in the tests without a scene.</summary>
    private const double PanelHeight = 50;

    /// <summary>The width the panel is measured with, wide enough for everything.</summary>
    private const double Wide = 300;

    /// <summary>The width the panel is measured with, narrower than the toolbar and the title together.</summary>
    private const double Tight = 120;

    /// <summary>The space the panel keeps for the title when it shortens the toolbar.</summary>
    private const double KeptForTitle = 80;

    /// <summary>Verifies the panel has the properties of WPF, and takes no space without a ribbon or without children.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task HasTheDefaultsOfWpf() => OnFreshThread(static async () =>
    {
        var panel = new RibbonTitlePanel();
        _ = panel.Children.Add(new Border { Width = QatWidth, Height = QatHeight });
        panel.Measure(new(Wide, PanelHeight));
        panel.Arrange(new(0, 0, Wide, PanelHeight));

        await Assert.That(RibbonTitlePanel.RibbonProperty).IsSameReferenceAs(RibbonControlService.RibbonProperty);
        await Assert.That(panel.Ribbon).IsNull();
        await Assert.That(panel.DesiredSize).IsEqualTo(default(Size));
        await Assert.That(new RibbonTitlePanel().Children.Count).IsEqualTo(0);
    });

    /// <summary>Verifies the toolbar is placed at the left and the title next to it, while there is room for both.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheTitleFollowsTheToolbar() => OnFreshThread(static async () =>
    {
        var (panel, qat, title) = CreatePanel();
        panel.Measure(new(Wide, PanelHeight));
        panel.Arrange(new(0, 0, Wide, PanelHeight));
        Size expected = new(QatWidth + TitleWidth, Math.Max(QatHeight, TitleHeight));
        Point titleOrigin = new(QatWidth, 0);
        var desired = panel.DesiredSize;

        await Assert.That(desired).IsEqualTo(expected);
        await Assert.That(qat.TransformToAncestor(panel).Transform(default)).IsEqualTo(default(Point));
        await Assert.That(title.TransformToAncestor(panel).Transform(default)).IsEqualTo(titleOrigin);
        await Assert.That(qat.DesiredSize.Width).IsEqualTo(QatWidth);
        await Assert.That(title.DesiredSize.Width).IsEqualTo(TitleWidth);
    });

    /// <summary>Verifies the toolbar is shortened and the title shrinks, when the space is less than what both need.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ThereIsLessSpaceThanBothNeed() => OnFreshThread(static async () =>
    {
        var (panel, qat, title) = CreatePanel();
        panel.Measure(new(Tight, PanelHeight));
        panel.Arrange(new(0, 0, Tight, PanelHeight));
        var state = (qat.DesiredSize.Width, title.DesiredSize.Width, panel.DesiredSize.Width);

        await Assert.That(state).IsEqualTo((KeptForTitle, Tight - KeptForTitle, Tight));
        await Assert.That(title.TransformToAncestor(panel).Transform(default).X).IsEqualTo(KeptForTitle);
    });

    /// <summary>Verifies a collapsed toolbar takes no space and the title is placed at the left.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ACollapsedToolbarTakesNoSpace() => OnFreshThread(static async () =>
    {
        var (panel, qat, title) = CreatePanel();
        qat.Visibility = Visibility.Collapsed;
        panel.Measure(new(Wide, PanelHeight));
        panel.Arrange(new(0, 0, Wide, PanelHeight));

        await Assert.That(panel.DesiredSize.Width).IsEqualTo(TitleWidth);
        await Assert.That(title.TransformToAncestor(panel).Transform(default).X).IsEqualTo(0.0);
    });

    /// <summary>Verifies the groups are placed above the headers of their tabs, and the title goes to the left of them when it fits there.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheGroupsAreAboveTheirTabs() => OnFreshThread(static async () =>
    {
        var tools = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        var format = new RibbonTab { Header = Format, ContextualTabGroupHeader = Tools };
        using var scene = Create(CreateTabs(format), tools);
        var ribbon = scene.Ribbon;
        var tabHeader = (RibbonTabHeader)ribbon.Headers.ItemContainerGenerator.ContainerFromIndex(RegularTabs)!;
        var headerX = tabHeader.TransformToAncestor(ribbon).Transform(default).X;
        var groupX = tools.TransformToAncestor(ribbon).Transform(default).X;
        var titleX = ribbon.TitleBox.TransformToAncestor(ribbon).Transform(default).X;
        var qatX = ribbon.Qat.TransformToAncestor(ribbon).Transform(default).X;
        var groupsOffset = ribbon.GroupHeaders.TransformToAncestor(ribbon.TitlePanel).Transform(default);

        await Assert.That(Math.Abs(groupX - (headerX - tabHeader.Margin.Left))).IsLessThan(1.0);
        await Assert.That(groupsOffset.Y).IsEqualTo(ribbon.TitlePanel.ActualHeight - ribbon.GroupHeaders.DesiredSize.Height);
        await Assert.That(qatX).IsEqualTo(0.0);
        await Assert.That(titleX).IsEqualTo(QatWidth);
        await Assert.That(ribbon.TitlePanel.ActualHeight).IsGreaterThan(0.0);
    });

    /// <summary>Verifies the title is placed to the right of the groups when it does not fit to the left of them.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheTitleGoesToTheRightOfTheGroupsWhenItDoesNotFit() => OnFreshThread(static async () =>
    {
        var tools = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        var format = new RibbonTab { Header = Format, ContextualTabGroupHeader = Tools };
        using var scene = Create([new() { Header = "Home" }, format], tools);
        var ribbon = scene.Ribbon;
        var titleX = ribbon.TitleBox.TransformToAncestor(ribbon.TitlePanel).Transform(default).X;
        var groupsRight = ribbon.GroupHeaders.TransformToAncestor(ribbon.TitlePanel).Transform(default).X + ribbon.GroupHeaders.DesiredSize.Width;

        await Assert.That(titleX).IsEqualTo(Math.Max(groupsRight, QatWidth));
    });

    /// <summary>Verifies the groups are left out while the items control of the groups is collapsed, as it is while the tab headers scroll.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task CollapsedGroupsTakeNoPartInTheLayout() => OnFreshThread(static async () =>
    {
        var tools = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        var format = new RibbonTab { Header = Format, ContextualTabGroupHeader = Tools };
        using var scene = Create(CreateTabs(format), tools);
        var withGroups = scene.Ribbon.TitlePanel.DesiredSize.Width;
        var groupsWidth = scene.Ribbon.GroupHeaders.DesiredSize.Width;
        typeof(RibbonContextualTabGroupItemsControl).GetProperty("ForceCollapse", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(scene.Ribbon.GroupHeaders, true);
        scene.Layout();
        var withoutGroups = scene.Ribbon.TitlePanel.DesiredSize.Width;
        var titleX = scene.Ribbon.TitleBox.TransformToAncestor(scene.Ribbon.TitlePanel).Transform(default).X;

        await Assert.That(withGroups).IsEqualTo(QatWidth + TitleWidth + groupsWidth);
        await Assert.That(groupsWidth).IsGreaterThan(0.0);
        await Assert.That(withoutGroups).IsEqualTo(QatWidth + TitleWidth);
        await Assert.That(titleX).IsEqualTo(QatWidth);
        await Assert.That(scene.Ribbon.GroupHeaders.Visibility).IsEqualTo(Visibility.Collapsed);
    });

    /// <summary>Creates tabs: many regular ones, which push the contextual tabs to the right, and the tabs given.</summary>
    /// <param name="contextual">The contextual tabs.</param>
    /// <returns>The tabs.</returns>
    private static RibbonTab[] CreateTabs(params RibbonTab[] contextual)
    {
        var tabs = new RibbonTab[RegularTabs + contextual.Length];
        for (var i = 0; i < RegularTabs; i++)
        {
            tabs[i] = new() { Header = RegularHeader };
        }

        contextual.CopyTo(tabs, RegularTabs);
        return tabs;
    }

    /// <summary>Creates a panel in the title bar of a ribbon, without groups, with a toolbar and a title.</summary>
    /// <returns>The panel, the toolbar and the title.</returns>
    private static (RibbonTitlePanel Panel, Border Qat, Border Title) CreatePanel()
    {
        var ribbon = new WpfRibbon();
        var panel = new RibbonTitlePanel();
        var qat = new Border { Width = QatWidth, Height = QatHeight };
        var title = new Border { Width = TitleWidth, Height = TitleHeight, MinWidth = TitleMinWidth };
        _ = panel.Children.Add(qat);
        _ = panel.Children.Add(title);
        SetRibbon(panel, ribbon);
        typeof(WpfRibbon).GetProperty("QatTopHost", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(ribbon, qat);
        typeof(WpfRibbon).GetProperty("TitleHost", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(ribbon, title);
        return (panel, qat, title);
    }
}
