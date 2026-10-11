// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the group that shows ribbon controls side by side.</summary>
public sealed class RibbonControlGroupTests
{
    /// <summary>The side of the area the group is laid out in.</summary>
    private const double Available = 500;

    /// <summary>The time in milliseconds before the tooltip of a ribbon control opens.</summary>
    private const int InitialShowDelay = 900;

    /// <summary>The time in milliseconds the tooltip of a ribbon control stays open.</summary>
    private const int ShowDuration = 20_000;

    /// <summary>The radius of the corners of the border of the group.</summary>
    private const double CornerRadius = 2;

    /// <summary>A position in a set.</summary>
    private const int Position = 2;

    /// <summary>The value of a position in a set that was not given.</summary>
    private const int Unset = -1;

    /// <summary>A label.</summary>
    private const string Label = "Paste";

    /// <summary>Verifies the group shares the properties of the ribbon control service and the default style gives it the look of WPF's theme.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleIsTheOneOfTheTheme()
    {
        var group = Create(new());
        var border = (Border)group.Template!.FindName("MainBorder", group)!;
        group.BorderBrush = Brushes.Red;

        await Assert.That(RibbonControlGroup.ControlSizeDefinitionProperty).IsSameReferenceAs(RibbonControlService.ControlSizeDefinitionProperty);
        await Assert.That(RibbonControlGroup.RibbonProperty).IsSameReferenceAs(RibbonControlService.RibbonProperty);
        await Assert.That(group.Focusable).IsFalse();
        await Assert.That(group.HorizontalAlignment).IsEqualTo(HorizontalAlignment.Center);
        await Assert.That(group.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(ToolTipService.GetInitialShowDelay(group)).IsEqualTo(InitialShowDelay);
        await Assert.That(ToolTipService.GetShowDuration(group)).IsEqualTo(ShowDuration);
        await Assert.That(ToolTipService.GetBetweenShowDelay(group)).IsEqualTo(0);
        await Assert.That(VisualTreeHelper.GetChild(group, 0)).IsSameReferenceAs(border);
        await Assert.That(border.Child).IsTypeOf<ItemsPresenter>();
        await Assert.That(border.BorderThickness.Left).IsEqualTo(1);
        await Assert.That(border.BorderThickness.Right).IsEqualTo(0);
        await Assert.That(border.CornerRadius.TopLeft).IsEqualTo(CornerRadius);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>Verifies the group takes the brush of its border from its ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BorderBrushComesFromTheRibbon()
    {
        var ribbon = new System.Windows.Controls.Ribbon.Ribbon { BorderBrush = Brushes.Blue };
        var group = Create(new());

        _ = typeof(RibbonControlService).GetMethod("SetRibbon", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [group, ribbon]);

        await Assert.That(group.Ribbon).IsSameReferenceAs(ribbon);
        await Assert.That(group.BorderBrush).IsSameReferenceAs(Brushes.Blue);
    }

    /// <summary>Verifies the items are laid out side by side in ribbon control containers that know they are in a control group.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemsAreWrappedInRibbonControls()
    {
        var button = new Button();
        var own = new RibbonControl();
        var group = new RibbonControlGroup();
        _ = group.Items.Add(button);
        _ = group.Items.Add(own);
        _ = Create(group);
        var container = group.ItemContainerGenerator.ContainerFromIndex(0) as RibbonControl;
        var panel = container is null ? null : VisualTreeHelper.GetParent(container) as StackPanel;

        await Assert.That(container).IsNotNull();
        await Assert.That(container!.Content).IsSameReferenceAs(button);
        await Assert.That(container.IsInControlGroup).IsTrue();
        await Assert.That(group.ItemContainerGenerator.ContainerFromIndex(1)).IsSameReferenceAs(own);
        await Assert.That(own.IsInControlGroup).IsTrue();
        await Assert.That(panel).IsNotNull();
        await Assert.That(panel!.Orientation).IsEqualTo(Orientation.Horizontal);
    }

    /// <summary>Verifies the size of the group reaches its containers and their content, when they are created and when the size changes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SizeOfTheGroupReachesItsControls()
    {
        var button = new Button();
        var first = new RibbonControlSizeDefinition { IsLabelVisible = false };
        var second = new RibbonControlSizeDefinition { ImageSize = RibbonImageSize.Small };
        var group = new RibbonControlGroup { ControlSizeDefinition = first };
        _ = group.Items.Add(button);
        _ = Create(group);
        var container = (RibbonControl)group.ItemContainerGenerator.ContainerFromIndex(0)!;
        var initial = container.ControlSizeDefinition;

        group.ControlSizeDefinition = second;
        Layout(group);

        await Assert.That(initial).IsSameReferenceAs(first);
        await Assert.That(container.ControlSizeDefinition).IsSameReferenceAs(second);
        await Assert.That(RibbonControlService.GetControlSizeDefinition(button)).IsSameReferenceAs(second);
    }

    /// <summary>Verifies a container that is no longer needed loses what the group gave it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RemovedItemLeavesTheGroup()
    {
        var own = new RibbonControl();
        var group = new RibbonControlGroup { ControlSizeDefinition = new() };
        _ = group.Items.Add(own);
        _ = Create(group);
        var inGroup = own.IsInControlGroup;

        group.Items.Remove(own);
        Layout(group);

        await Assert.That(inGroup).IsTrue();
        await Assert.That(own.IsInControlGroup).IsFalse();
        await Assert.That(own.ControlSizeDefinition).IsNull();
    }

    /// <summary>Verifies a group without a size shows the largest image and the label any of its controls shows by default.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultSizeCoversTheControlsOfTheGroup()
    {
        var labeled = new Button();
        RibbonControlService.SetLabel(labeled, Label);
        var pictured = new Button();
        RibbonControlService.SetLargeImageSource(pictured, new DrawingImage());
        var group = new RibbonControlGroup();
        var empty = RibbonControlService.GetDefaultControlSizeDefinition(Create(new()));
        _ = group.Items.Add(labeled);
        _ = group.Items.Add(pictured);
        _ = Create(group);

        group.CoerceValue(RibbonControlService.DefaultControlSizeDefinitionProperty);
        var size = RibbonControlService.GetDefaultControlSizeDefinition(group);

        await Assert.That(empty).IsNull();
        await Assert.That(size).IsNotNull();
        await Assert.That(size!.ImageSize).IsEqualTo(RibbonImageSize.Large);
        await Assert.That(size.IsLabelVisible).IsTrue();
        await Assert.That(size.IsFrozen).IsTrue();
    }

    /// <summary>Verifies the automation peers: the group is a group, and each item is a list item named after the type of its container.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeersDescribeTheGroupAndItsItems()
    {
        var group = new RibbonControlGroup();
        _ = group.Items.Add(new Button());
        _ = Create(group);
        var peer = UIElementAutomationPeer.CreatePeerForElement(group)!;
        var children = peer.GetChildren();

        await Assert.That(peer).IsTypeOf<RibbonControlGroupAutomationPeer>();
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonControlGroup));
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Group);
        await Assert.That(children).IsNotNull();
        await Assert.That(children![0]).IsTypeOf<RibbonControlDataAutomationPeer>();
        await Assert.That(children[0].GetAutomationControlType()).IsEqualTo(AutomationControlType.ListItem);
        await Assert.That(children[0].GetClassName()).IsEqualTo(nameof(RibbonControl));
    }

    /// <summary>Verifies the container answers UI Automation for the position of its item in the set, until the item leaves the group.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ContainerAnswersForThePositionOfItsItem()
    {
        var button = new Button();
        var group = new RibbonControlGroup();
        _ = group.Items.Add(button);
        _ = Create(group);
        var container = (RibbonControl)group.ItemContainerGenerator.ContainerFromIndex(0)!;
        AutomationProperties.SetPositionInSet(container, Position);
        var peer = UIElementAutomationPeer.CreatePeerForElement(button)!;
        var inGroup = peer.GetPositionInSet();

        group.Items.Remove(button);
        Layout(group);

        await Assert.That(inGroup).IsEqualTo(Position);
        await Assert.That(peer.GetPositionInSet()).IsEqualTo(Unset);
    }

    /// <summary>Activates the default style of a group, applies its template and lays it out, which creates its containers.</summary>
    /// <param name="group">The group to prepare.</param>
    /// <returns>The same group, laid out.</returns>
    private static RibbonControlGroup Create(RibbonControlGroup group)
    {
        group.UpdateDefaultStyle();
        _ = group.ApplyTemplate();
        Layout(group);
        return group;
    }

    /// <summary>Measures and arranges a group.</summary>
    /// <param name="group">The group.</param>
    private static void Layout(RibbonControlGroup group)
    {
        group.Measure(new(Available, Available));
        group.Arrange(new(0, 0, Available, Available));
    }
}
