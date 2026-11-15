// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the panel that lays out the groups of a ribbon tab, resizes them to fit the width, and shares the width left over among star sized columns.</summary>
[NotInParallel]
public sealed class RibbonGroupsPanelTests
{
    /// <summary>The height the panel is laid out in.</summary>
    private const double Height = 200;

    /// <summary>The part of the width the groups need that the narrow tests offer.</summary>
    private const double NarrowShare = 0.4;

    /// <summary>The number of times a width of a group is changed.</summary>
    private const double Doubled = 2;

    /// <summary>The number of groups in the tests that resize groups.</summary>
    private const int GroupCount = 3;

    /// <summary>The number of layout passes that let the sizes of the groups settle.</summary>
    private const int Passes = 2;

    /// <summary>The number of buttons in a group.</summary>
    private const int ButtonCount = 4;

    /// <summary>The width of a group that is changed in the tests that measure again.</summary>
    private const double FixedWidth = 100;

    /// <summary>The width the panel is given in the tests that share the width left over.</summary>
    private const double WideWidth = 400;

    /// <summary>The smallest width of the first star sized column.</summary>
    private const double FirstMin = 40;

    /// <summary>The largest width of the first star sized column.</summary>
    private const double FirstMax = 100;

    /// <summary>The smallest width of the second star sized column.</summary>
    private const double SecondMin = 20;

    /// <summary>The largest width of the second star sized column.</summary>
    private const double SecondMax = 200;

    /// <summary>The share of the second star sized column.</summary>
    private const double SecondWeight = 3;

    /// <summary>The binding flags of the internal members.</summary>
    private const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>Verifies the panel is always horizontal, is no star layout pass until it measures stars, and checks the providers it registers.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task IsHorizontalAndChecksItsProviders()
    {
        var panel = new RibbonGroupsPanel { Orientation = Orientation.Vertical };
        var provider = new Provider(new(), FirstMin, FirstMax, 1);
        var onlyBase = new BaseProvider();

        panel.RegisterStarLayoutProvider(provider);
        panel.RegisterStarLayoutProvider(provider);
        panel.UnregisterStarLayoutProvider(provider);

        await Assert.That(panel.Orientation).IsEqualTo(Orientation.Horizontal);
        await Assert.That(panel.IsStarLayoutPass).IsFalse();
        await Assert.That(() => panel.RegisterStarLayoutProvider(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => panel.UnregisterStarLayoutProvider(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => panel.RegisterStarLayoutProvider(onlyBase)).Throws<ArgumentException>();
        await Assert.That(() => panel.UnregisterStarLayoutProvider(onlyBase)).Throws<ArgumentException>();
    }

    /// <summary>Verifies the width left over is shared among the star sized columns of the groups: the columns get the same width for each unit of their share, within their limits.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SharesTheWidthLeftOverAmongStarSizedColumns()
    {
        var first = new Provider(new(), FirstMin, FirstMax, 1);
        var second = new Provider(new(), SecondMin, SecondMax, SecondWeight);
        GroupTab tab = new();
        tab.Measure(new(WideWidth, Height));
        var panel = FindPanel(tab);
        panel.RegisterStarLayoutProvider(first);
        panel.RegisterStarLayoutProvider(second);

        panel.InvalidateMeasure();
        panel.Measure(new(WideWidth, Height));

        await Assert.That(first.Info.AllocatedStarWidth).IsEqualTo(FirstMax);
        await Assert.That(second.Info.AllocatedStarWidth).IsEqualTo(SecondMax);
        await Assert.That(first.Completed).IsGreaterThan(0);
        await Assert.That(second.Completed).IsGreaterThan(0);
        await Assert.That(first.Initialized).IsGreaterThan(0);
        await Assert.That(panel.IsStarLayoutPass).IsFalse();
    }

    /// <summary>Verifies the groups of a tab shrink from the right when the width is not enough, and grow back when it is.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ResizesTheGroupsToFitTheWidth()
    {
        var tab = ShowTab();
        var panel = FindPanel(tab);
        var fullWidth = Measure(tab, panel, double.PositiveInfinity).Width;
        var wide = (Collapsed(tab), panel.DesiredSize.Width);

        var narrow = Measure(tab, panel, fullWidth * NarrowShare);
        var shrunk = Collapsed(tab);
        var firstStillLarge = Describe(tab, 0);

        _ = Measure(tab, panel, fullWidth + 1);
        var restored = Collapsed(tab);

        await Assert.That(wide.Item1).IsEqualTo(0);
        await Assert.That(narrow.Width).IsLessThanOrEqualTo(fullWidth * NarrowShare);
        await Assert.That(shrunk).IsGreaterThan(0);
        await Assert.That(firstStillLarge).IsEqualTo("L+");
        await Assert.That(restored).IsEqualTo(0);
    }

    /// <summary>Verifies a group that changes its width makes the panel measure again later.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MeasuresAgainWhenAGroupChangesItsWidth()
    {
        CountingPanel panel = new();
        var group = new RibbonGroup { Width = FixedWidth };
        _ = panel.Children.Add(group);
        panel.Measure(new(WideWidth, Height));
        panel.Arrange(new(0, 0, WideWidth, Height));
        KeyTipScene.Pump();
        var settled = panel.Measures;

        // The width did not change.
        NotifyWidthChanged(panel, group, FixedWidth);
        KeyTipScene.Pump();
        var unchanged = panel.Measures;

        group.Width = FixedWidth * Doubled;
        group.Measure(new(WideWidth, Height));
        group.Arrange(new(0, 0, FixedWidth * Doubled, Height));
        NotifyWidthChanged(panel, group, FixedWidth);
        KeyTipScene.Pump();
        var changed = panel.Measures;

        await Assert.That(unchanged).IsEqualTo(settled);
        await Assert.That(changed).IsGreaterThan(unchanged);
    }

    /// <summary>Tells a panel that a group changed its width.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="group">The group.</param>
    /// <param name="originalWidth">The width of the group before the change.</param>
    private static void NotifyWidthChanged(RibbonGroupsPanel panel, RibbonGroup group, double originalWidth) =>
        _ = typeof(RibbonGroupsPanel).GetMethod("OnChildGroupRenderSizeChanged", Internal)!.Invoke(panel, [group, originalWidth]);

    /// <summary>Measures the tab with a width, lets the sizes of its groups settle, and measures once more.</summary>
    /// <param name="tab">The tab.</param>
    /// <param name="panel">The panel of the groups.</param>
    /// <param name="width">The width.</param>
    /// <returns>The desired size of the panel.</returns>
    private static Size Measure(UIElement tab, UIElement panel, double width)
    {
        for (var pass = 0; pass < Passes; pass++)
        {
            tab.Measure(new(width, Height));
            tab.Arrange(new(0, 0, double.IsInfinity(width) ? tab.DesiredSize.Width : width, Height));
            KeyTipScene.Pump();
        }

        return panel.DesiredSize;
    }

    /// <summary>Shows a tab with groups of buttons, which generates its own group containers.</summary>
    /// <returns>The tab.</returns>
    private static GroupTab ShowTab()
    {
        var tab = new GroupTab();
        for (var i = 0; i < GroupCount; i++)
        {
            var group = new RibbonGroup { Header = "Group" };
            for (var j = 0; j < ButtonCount; j++)
            {
                _ = group.Items.Add(new RibbonButton { Label = "Button", LargeImageSource = new DrawingImage() });
            }

            _ = tab.Items.Add(group);
        }

        tab.Measure(new(WideWidth, Height));
        tab.Arrange(new(0, 0, WideWidth, Height));
        KeyTipScene.Pump();
        return tab;
    }

    /// <summary>Finds the panel of the groups of a tab.</summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The panel.</returns>
    private static RibbonGroupsPanel FindPanel(GroupTab tab) => (RibbonGroupsPanel)VisualTreeHelper.GetChild(VisualTreeHelper.GetChild(tab, 0), 0);

    /// <summary>Counts the collapsed groups of a tab.</summary>
    /// <param name="tab">The tab.</param>
    /// <returns>The number of groups that are collapsed.</returns>
    private static int Collapsed(GroupTab tab)
    {
        var count = 0;
        for (var i = 0; i < tab.Items.Count; i++)
        {
            if (((RibbonGroup)tab.ItemContainerGenerator.ContainerFromIndex(i)!).IsCollapsed)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Describes the size of the first control of a group of a tab.</summary>
    /// <param name="tab">The tab.</param>
    /// <param name="groupIndex">The index of the group.</param>
    /// <returns>L or S for the image and + when the label shows.</returns>
    private static string Describe(GroupTab tab, int groupIndex)
    {
        var group = (RibbonGroup)tab.ItemContainerGenerator.ContainerFromIndex(groupIndex)!;
        var container = group.ItemContainerGenerator.ContainerFromIndex(0)!;
        var size = RibbonControlService.GetControlSizeDefinition(container);
        return $"{(size.ImageSize == RibbonImageSize.Large ? "L" : "S")}{(size.IsLabelVisible ? "+" : "-")}";
    }

    /// <summary>A panel of groups that counts how often it is measured.</summary>
    private sealed class CountingPanel : RibbonGroupsPanel
    {
        /// <summary>Gets the number of times the panel was measured.</summary>
        public int Measures { get; private set; }

        /// <summary>Counts the measure.</summary>
        /// <param name="availableSize">The space offered.</param>
        /// <returns>The size the groups need.</returns>
        protected override Size MeasureCore(Size availableSize)
        {
            Measures++;
            return base.MeasureCore(availableSize);
        }
    }

    /// <summary>A tab that shows its groups in a panel of groups, and prepares them the way the tab of WPF does.</summary>
    private sealed class GroupTab : RibbonTab
    {
        /// <summary>Initializes a new instance of the <see cref="GroupTab"/> class.</summary>
        public GroupTab()
        {
            Template = new(typeof(RibbonTab)) { Factory = static _ => new ItemsPresenter() };
            ItemsPanel = new(new FrameworkElementFactory(typeof(RibbonGroupsPanel)));
        }

        /// <summary>Tells that a group is its own container.</summary>
        /// <param name="item">The item.</param>
        /// <returns>Whether the item is a group.</returns>
        protected override bool IsItemItsOwnContainerOverride(object item) => item is RibbonGroup;

        /// <summary>Creates a group as the container of an item.</summary>
        /// <returns>The container.</returns>
        protected override DependencyObject GetContainerForItemOverride() => new RibbonGroup();

        /// <summary>Prepares the group.</summary>
        /// <param name="element">The container.</param>
        /// <param name="item">The item.</param>
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);
            _ = typeof(RibbonGroup).GetMethod("PrepareRibbonGroup", Internal)!.Invoke(element, null);
        }
    }

        /// <summary>A provider that is no <see cref="IProvideStarLayoutInfo"/>.</summary>
    private sealed class BaseProvider : IProvideStarLayoutInfoBase
    {
        /// <summary>Gets the target element.</summary>
        public UIElement TargetElement => new();

        /// <summary>Does nothing.</summary>
        public void OnInitializeLayout()
        {
        }
    }

    /// <summary>A provider of one column that takes a share of the width.</summary>
    private sealed class Provider : IProvideStarLayoutInfo
    {
        /// <summary>Initializes a new instance of the <see cref="Provider"/> class.</summary>
        /// <param name="target">The group the column belongs to.</param>
        /// <param name="minWidth">The smallest width.</param>
        /// <param name="maxWidth">The largest width.</param>
        /// <param name="weight">The share.</param>
        public Provider(RibbonGroup target, double minWidth, double maxWidth, double weight)
        {
            TargetElement = target;
            Info = new() { RequestedStarMinWidth = minWidth, RequestedStarMaxWidth = maxWidth, RequestedStarWeight = weight };
        }

        /// <summary>Gets the column.</summary>
        public StarLayoutInfo Info { get; }

        /// <summary>Gets the number of layout passes the panel announced.</summary>
        public int Initialized { get; private set; }

        /// <summary>Gets the number of times the panel completed an allocation.</summary>
        public int Completed { get; private set; }

        /// <summary>Gets the columns.</summary>
        public IEnumerable<StarLayoutInfo> StarLayoutCombinations => [Info];

        /// <summary>Gets the group the column belongs to.</summary>
        public UIElement TargetElement { get; }

        /// <summary>Counts an announced layout pass.</summary>
        public void OnInitializeLayout() => Initialized++;

        /// <summary>Counts a completed allocation.</summary>
        public void OnStarSizeAllocationCompleted() => Completed++;
    }
}
