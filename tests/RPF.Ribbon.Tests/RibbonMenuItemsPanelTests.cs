// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the panel that stacks the items of a ribbon menu and shares the space left over among its galleries.</summary>
public sealed class RibbonMenuItemsPanelTests
{
    /// <summary>The width the panel is laid out in.</summary>
    private const double AvailableWidth = 200;

    /// <summary>The height the panel is laid out in.</summary>
    private const double AvailableHeight = 300;

    /// <summary>The height of an ordinary item.</summary>
    private const double ItemHeight = 20;

    /// <summary>The number of elements in the tests that share something.</summary>
    private const int Pair = 2;

    /// <summary>The width of an ordinary item.</summary>
    private const double ItemWidth = 80;

    /// <summary>Verifies the panel stacks its children in a column like its base while nothing is registered for star layout.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StacksItsChildrenWithoutStarLayoutProviders()
    {
        var first = CreateItem();
        var second = CreateItem();
        var panel = new RibbonMenuItemsPanel();
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);

        Layout(panel);

        await Assert.That(panel.Orientation).IsEqualTo(Orientation.Vertical);
        await Assert.That(panel.IsStarLayoutPass).IsFalse();
        await Assert.That(panel.DesiredSize).IsEqualTo(new(ItemWidth, ItemHeight * Pair));
        await Assert.That(VisualTreeHelper.GetOffset(second).Y).IsEqualTo(ItemHeight);
    }

    /// <summary>Verifies a registered provider is measured again with the space the other items leave, and arranged over it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GivesTheSpaceLeftOverToAStarLayoutProvider()
    {
        var first = CreateItem();
        var last = CreateItem();
        var panel = new RibbonMenuItemsPanel();
        var star = new StarLayoutElement { Panel = panel };
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(star);
        _ = panel.Children.Add(last);
        panel.RegisterStarLayoutProvider(star);
        const double Surplus = AvailableHeight - (ItemHeight * Pair) - StarLayoutElement.ContentHeight;

        Layout(panel);

        await Assert.That(star.StarMeasures).IsEqualTo(1);
        await Assert.That(star.StarConstraint).IsEqualTo(new(AvailableWidth, StarLayoutElement.ContentHeight + Surplus));
        await Assert.That(panel.IsStarLayoutPass).IsFalse();
        await Assert.That(panel.DesiredSize).IsEqualTo(new(ItemWidth, AvailableHeight));
        await Assert.That(star.RenderSize).IsEqualTo(new(AvailableWidth, StarLayoutElement.ContentHeight + Surplus));
        await Assert.That(VisualTreeHelper.GetOffset(last).Y).IsEqualTo(AvailableHeight - ItemHeight);
    }

    /// <summary>Verifies several providers share the space left over equally.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SharesTheSpaceLeftOverEqually()
    {
        var panel = new RibbonMenuItemsPanel();
        var first = new StarLayoutElement { Panel = panel };
        var second = new StarLayoutElement { Panel = panel };
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        panel.RegisterStarLayoutProvider(first);
        panel.RegisterStarLayoutProvider(second);

        Layout(panel);

        await Assert.That(first.RenderSize.Height).IsEqualTo(AvailableHeight / Pair);
        await Assert.That(second.RenderSize.Height).IsEqualTo(AvailableHeight / Pair);
        await Assert.That(VisualTreeHelper.GetOffset(second).Y).IsEqualTo(AvailableHeight / Pair);
    }

    /// <summary>Verifies the panel announces each layout pass, and drops a provider that was unregistered or whose element is not a child.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DropsProvidersThatLeft()
    {
        var panel = new RibbonMenuItemsPanel();
        var removed = new StarLayoutElement { Panel = panel };
        var stranger = new StarLayoutElement { Panel = panel, Target = new Border() };
        _ = panel.Children.Add(removed);
        _ = panel.Children.Add(CreateItem());
        panel.RegisterStarLayoutProvider(removed);
        panel.RegisterStarLayoutProvider(removed);
        panel.RegisterStarLayoutProvider(stranger);
        Layout(panel);
        var announced = removed.Announced;
        var announcedToStranger = stranger.Announced;

        panel.UnregisterStarLayoutProvider(removed);
        panel.UnregisterStarLayoutProvider(removed);
        var invalidated = !panel.IsMeasureValid;
        Layout(panel);

        await Assert.That(announced).IsEqualTo(Pair);
        await Assert.That(announcedToStranger).IsEqualTo(Pair);
        await Assert.That(invalidated).IsTrue();
        await Assert.That(removed.Announced).IsEqualTo(announced);
        await Assert.That(stranger.Announced).IsEqualTo(announcedToStranger);
        await Assert.That(stranger.StarMeasures).IsEqualTo(0);
        await Assert.That(panel.DesiredSize.Height).IsEqualTo(StarLayoutElement.ContentHeight + ItemHeight);
    }

    /// <summary>Verifies a provider is required to register or unregister.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RejectsAMissingProvider()
    {
        var panel = new RibbonMenuItemsPanel();

        await Assert.That(() => panel.RegisterStarLayoutProvider(null)).Throws<ArgumentNullException>();
        await Assert.That(() => panel.UnregisterStarLayoutProvider(null)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies a ribbon menu item hosts its items in the panel when its items panel template describes it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HostsTheItemsOfARibbonMenuItem()
    {
        FrameworkElementFactoryTypeRegistry.Register(typeof(RibbonMenuItemsPanel));
        var child = new RibbonMenuItem();
        var parent = new RibbonMenuItem { ItemsPanel = new(new(typeof(RibbonMenuItemsPanel))) };
        _ = parent.Items.Add(child);

        var container = parent.ItemContainerGenerator.ContainerFromIndex(0);
        var host = VisualTreeHelper.GetParent(child) as RibbonMenuItemsPanel;

        await Assert.That(container).IsSameReferenceAs(child);
        await Assert.That(host).IsNotNull();
        await Assert.That(host!.IsItemsHost).IsTrue();
        await Assert.That(ItemsControl.GetItemsOwner(host)).IsSameReferenceAs(parent);
    }

    /// <summary>Creates an ordinary item of a fixed size.</summary>
    /// <returns>The item.</returns>
    private static Border CreateItem() => new() { Width = ItemWidth, Height = ItemHeight, HorizontalAlignment = HorizontalAlignment.Left };

    /// <summary>Measures and arranges a panel in the available area.</summary>
    /// <param name="panel">The panel.</param>
    private static void Layout(RibbonMenuItemsPanel panel)
    {
        panel.Measure(new(AvailableWidth, AvailableHeight));
        panel.Arrange(new(0, 0, AvailableWidth, AvailableHeight));
    }
}
