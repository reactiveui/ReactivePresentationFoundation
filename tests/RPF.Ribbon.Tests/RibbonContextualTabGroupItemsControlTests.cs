// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;
using static RPF.Ribbon.Tests.RibbonTabScene;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the items control that hosts the headers of the contextual tab groups: its defaults, containers, template, property transfer and peers.</summary>
[NotInParallel]
public sealed class RibbonContextualTabGroupItemsControlTests
{
    /// <summary>The header of a group.</summary>
    private const string Tools = "Tools";

    /// <summary>The header of another group.</summary>
    private const string Pictures = "Art";

    /// <summary>The header of a third group.</summary>
    private const string Charts = "Charts";

    /// <summary>The header of a tab.</summary>
    private const string Format = "Format";

    /// <summary>The header of another tab.</summary>
    private const string Design = "Design";

    /// <summary>The header of a regular tab.</summary>
    private const string Home = "Home";

    /// <summary>The number of groups in the tests with three groups.</summary>
    private const int ThreeGroups = 3;

    /// <summary>The width of the window the control is shown in.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the window the control is shown in.</summary>
    private const double WindowHeight = 100;

    /// <summary>The name of the property that collapses the control.</summary>
    private const string ForceCollapseName = "ForceCollapse";

    /// <summary>The name of the property of the last group that has a visible tab.</summary>
    private const string LastHeaderName = "LastContextualTabHeader";

    /// <summary>The name of the property of the first group that has a visible tab.</summary>
    private const string FirstHeaderName = "FirstContextualTabHeader";

    /// <summary>Verifies the defaults of WPF: the control takes no focus and hosts its items in the panel of the contextual tab groups.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task HasTheDefaultsOfWpf() => OnFreshThread(static async () =>
    {
        var control = new RibbonContextualTabGroupItemsControl();
        var panel = control.ItemsPanel.LoadContent();

        await Assert.That(control.Focusable).IsFalse();
        await Assert.That(control.Ribbon).IsNull();
        await Assert.That(panel).IsTypeOf<RibbonContextualTabGroupsPanel>();
        await Assert.That(RibbonContextualTabGroupItemsControl.RibbonProperty).IsSameReferenceAs(RibbonControlService.RibbonProperty);
        await Assert.That(control.ItemTemplate).IsNull();
        await Assert.That(control.ItemContainerStyle).IsNull();
    });

    /// <summary>Verifies the default template shows the groups in a border with the background of the control.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheTemplateShowsTheItemsInABorder() => OnFreshThread(static async () =>
    {
        var control = Prepare(new RibbonContextualTabGroupItemsControl { Background = Brushes.Red });
        var border = (Border)VisualTreeHelper.GetChild(control, 0);
        var first = border.Background;
        control.Background = Brushes.Green;
        var second = border.Background;

        await Assert.That(border.Child).IsTypeOf<ItemsPresenter>();
        await Assert.That(first).IsSameReferenceAs(Brushes.Red);
        await Assert.That(second).IsSameReferenceAs(Brushes.Green);
    });

    /// <summary>Verifies a group is its own container, and anything else gets a group as its container, which shows it as its header.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ItemsGetGroupsAsContainers() => OnFreshThread(static async () =>
    {
        var own = new RibbonContextualTabGroup { Header = Tools };
        var control = new RibbonContextualTabGroupItemsControl { ItemsSource = new object[] { own, Pictures, Charts } };
        var window = Show(control, WindowWidth, WindowHeight);
        var containers = new List<DependencyObject?>();
        for (var i = 0; i < ThreeGroups; i++)
        {
            containers.Add(control.ItemContainerGenerator.ContainerFromIndex(i));
        }

        var headers = (((RibbonContextualTabGroup)containers[1]!).Header, ((RibbonContextualTabGroup)containers[2]!).Header);
        window.Close();

        await Assert.That(containers[0]).IsSameReferenceAs(own);
        await Assert.That(containers[1]).IsTypeOf<RibbonContextualTabGroup>();
        await Assert.That(headers).IsEqualTo((Pictures, Charts));
    });

    /// <summary>Verifies the item template, the selector and the string format of the control reach the groups it generates.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheGroupsTakeTheItemTemplateAndTheFormat() => OnFreshThread(static async () =>
    {
        var template = new DataTemplate();
        var control = new RibbonContextualTabGroupItemsControl { ItemsSource = new object[] { Pictures }, ItemTemplate = template, ItemStringFormat = "{0}!" };
        var window = Show(control, WindowWidth, WindowHeight);
        var group = (RibbonContextualTabGroup)control.ItemContainerGenerator.ContainerFromIndex(0)!;
        var state = (group.HeaderTemplate, group.HeaderStringFormat, group.Header);
        window.Close();

        await Assert.That(state.HeaderTemplate).IsSameReferenceAs(template);
        await Assert.That(state.HeaderStringFormat).IsEqualTo("{0}!");
        await Assert.That(state.Header).IsEqualTo(Pictures);
    });

    /// <summary>Verifies the panel of the groups registers itself as the host of the items, and is forgotten when the template changes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ThePanelIsRegisteredAsTheHost() => OnFreshThread(static async () =>
    {
        var control = new RibbonContextualTabGroupItemsControl { ItemsSource = new object[] { Pictures } };
        var window = Show(control, WindowWidth, WindowHeight);
        var host = GetInternal<Panel?>(control, "InternalItemsHost");
        control.Template = new(typeof(RibbonContextualTabGroupItemsControl)) { Factory = static _ => new Border() };
        _ = control.ApplyTemplate();
        var afterChange = GetInternal<Panel?>(control, "InternalItemsHost");
        window.Close();

        await Assert.That(host).IsTypeOf<RibbonContextualTabGroupsPanel>();
        await Assert.That(afterChange).IsNull();
    });

    /// <summary>Verifies forcing the control to collapse collapses it, whatever its visibility is, and ends when it is not forced any longer.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ForceCollapseCollapsesTheControl() => OnFreshThread(static async () =>
    {
        var control = new RibbonContextualTabGroupItemsControl();
        var before = control.Visibility;
        SetInternal(control, ForceCollapseName, true);
        var forced = (control.Visibility, GetInternal<bool>(control, ForceCollapseName));
        control.Visibility = Visibility.Visible;
        var stillForced = control.Visibility;
        SetInternal(control, ForceCollapseName, false);
        var released = control.Visibility;

        await Assert.That(before).IsEqualTo(Visibility.Visible);
        await Assert.That(forced).IsEqualTo((Visibility.Collapsed, true));
        await Assert.That(stillForced).IsEqualTo(Visibility.Collapsed);
        await Assert.That(released).IsEqualTo(Visibility.Visible);
    });

    /// <summary>Verifies the item template and the container style of the ribbon reach the control while it has none of its own, and its own win.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheRibbonGivesTheItemTemplateAndTheContainerStyle() => OnFreshThread(static async () =>
    {
        var ribbonTemplate = new DataTemplate();
        var ownTemplate = new DataTemplate();
        var ribbonStyle = new Style(typeof(RibbonContextualTabGroup));
        var ribbon = new WpfRibbon { ContextualTabGroupHeaderTemplate = ribbonTemplate, ContextualTabGroupStyle = ribbonStyle };
        var control = new RibbonContextualTabGroupItemsControl();
        SetRibbon(control, ribbon);
        Notify(control, WpfRibbon.ContextualTabGroupHeaderTemplateProperty, ribbonTemplate);
        Notify(control, WpfRibbon.ContextualTabGroupStyleProperty, ribbonStyle);
        var fromRibbon = (control.ItemTemplate, control.ItemContainerStyle);
        control.ItemTemplate = ownTemplate;
        var own = control.ItemTemplate;

        await Assert.That(fromRibbon.ItemTemplate).IsSameReferenceAs(ribbonTemplate);
        await Assert.That(fromRibbon.ItemContainerStyle).IsSameReferenceAs(ribbonStyle);
        await Assert.That(own).IsSameReferenceAs(ownTemplate);
    });

    /// <summary>Verifies applying the template takes the item template of the ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ApplyingTheTemplateSyncsWithTheRibbon() => OnFreshThread(static async () =>
    {
        var ribbonTemplate = new DataTemplate();
        var ribbon = new WpfRibbon { ContextualTabGroupHeaderTemplate = ribbonTemplate };
        var control = new RibbonContextualTabGroupItemsControl();
        SetRibbon(control, ribbon);
        control.UpdateDefaultStyle();
        _ = control.ApplyTemplate();

        await Assert.That(control.ItemTemplate).IsSameReferenceAs(ribbonTemplate);
    });

    /// <summary>Verifies the group of a header is found, and the first and last groups that have a visible tab are the ends.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheGroupsAreFoundByHeaderAndAtTheEnds() => OnFreshThread(static async () =>
    {
        var tools = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        var pictures = new RibbonContextualTabGroup { Header = Pictures, Visibility = Visibility.Visible };
        var charts = new RibbonContextualTabGroup { Header = Charts, Visibility = Visibility.Visible };
        var tabs = new[]
        {
            new RibbonTab { Header = Home },
            new RibbonTab { Header = Format, ContextualTabGroupHeader = Pictures },
            new RibbonTab { Header = Design, ContextualTabGroupHeader = Charts },
        };
        using var scene = RibbonContextualScene.Create(tabs, tools, pictures, charts);
        var control = scene.Ribbon.GroupHeaders;
        var found = (Call(control, "FindHeader", Pictures), Call(control, "FindHeader", "None"));
        var ends = (GetInternal<RibbonContextualTabGroup?>(control, FirstHeaderName), GetInternal<RibbonContextualTabGroup?>(control, LastHeaderName));
        tabs[2].Visibility = Visibility.Collapsed;
        var withoutLast = GetInternal<RibbonContextualTabGroup?>(control, LastHeaderName);
        pictures.Visibility = Visibility.Collapsed;
        var none = (GetInternal<RibbonContextualTabGroup?>(control, FirstHeaderName), GetInternal<RibbonContextualTabGroup?>(control, LastHeaderName));

        await Assert.That(found.Item1).IsSameReferenceAs(pictures);
        await Assert.That(found.Item2).IsNull();
        await Assert.That(ends.Item1).IsSameReferenceAs(pictures);
        await Assert.That(ends.Item2).IsSameReferenceAs(charts);
        await Assert.That(withoutLast).IsSameReferenceAs(pictures);
        await Assert.That(none).IsEqualTo((null, null));
    });

    /// <summary>Verifies the groups are given to the tabs while they are generated, so the tabs know their group.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task GeneratingTheGroupsGivesThemToTheTabs() => OnFreshThread(static async () =>
    {
        var tools = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        var tab = new RibbonTab { Header = Format, ContextualTabGroupHeader = Tools };
        using var scene = RibbonContextualScene.Create([new RibbonTab { Header = Home }, tab], tools);

        await Assert.That(tab.ContextualTabGroup).IsSameReferenceAs(tools);
        await Assert.That(tab.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(scene.Ribbon.Headers.ItemContainerGenerator.ContainerFromIndex(1)).IsTypeOf<RibbonTabHeader>();
    });

    /// <summary>Verifies the automation peer of the control: it does not scroll, and its items are the groups.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ThePeersExposeTheGroups() => OnFreshThread(static async () =>
    {
        var tools = new RibbonContextualTabGroup { Header = Tools, Visibility = Visibility.Visible };
        var format = new RibbonTab { Header = Format, ContextualTabGroupHeader = Tools };
        var home = new RibbonTab { Header = Home, IsSelected = true };
        using var scene = RibbonContextualScene.Create([home, format], tools);
        scene.Ribbon.IsMinimized = true;
        var control = scene.Ribbon.GroupHeaders;
        var peer = UIElementAutomationPeer.CreatePeerForElement(control) as RibbonContextualTabGroupItemsControlAutomationPeer;
        var itemPeers = peer!.GetChildren();
        var dataPeer = new RibbonContextualTabGroupDataAutomationPeer(tools, peer);
        var invoke = (IInvokeProvider)dataPeer.GetPattern(PatternInterface.Invoke)!;
        invoke.Invoke();
        await Assert.That(peer.GetPattern(PatternInterface.Scroll)).IsNull();
        await Assert.That(peer.GetClassName()).IsEqualTo("ItemsControl");
        await Assert.That(itemPeers.Count).IsEqualTo(1);
        await Assert.That(dataPeer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Header);
        await Assert.That(dataPeer.IsContentElement()).IsFalse();
        await Assert.That(dataPeer.GetClassName()).IsEqualTo(nameof(RibbonContextualTabGroup));
        await Assert.That(dataPeer.GetPattern(PatternInterface.Value)).IsNull();
        await Assert.That(dataPeer.GetPattern(PatternInterface.Invoke)).IsSameReferenceAs(dataPeer);
        await Assert.That(format.IsSelected).IsTrue();
        await Assert.That(scene.Ribbon.IsMinimized).IsFalse();
        await Assert.That(itemPeers[0]).IsTypeOf<RibbonContextualTabGroupDataAutomationPeer>();
    });

    /// <summary>Tells the control a property of the ribbon changed, as the ribbon does.</summary>
    /// <param name="control">The control.</param>
    /// <param name="property">The property of the ribbon.</param>
    /// <param name="value">The new value.</param>
    private static void Notify(RibbonContextualTabGroupItemsControl control, DependencyProperty property, object value) =>
        _ = Call(control, "NotifyPropertyChanged", new DependencyPropertyChangedEventArgs(property, null, value));

    /// <summary>Sets an internal property of an object.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="name">The name of the property.</param>
    /// <param name="value">The value.</param>
    private static void SetInternal(object instance, string name, object value) =>
        instance.GetType().GetProperty(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(instance, value);
}
