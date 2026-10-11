// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the container of the items of a ribbon group and the presenter of its content.</summary>
public sealed class RibbonControlTests
{
    /// <summary>The side of the area the controls are laid out in.</summary>
    private const double Available = 500;

    /// <summary>A width in pixels.</summary>
    private const double PixelWidth = 120;

    /// <summary>A smallest width in pixels.</summary>
    private const double SmallestWidth = 50;

    /// <summary>A largest width in pixels.</summary>
    private const double LargestWidth = 200;

    /// <summary>The name of the template part that presents the content.</summary>
    private const string PresenterPart = "PART_ContentPresenter";

    /// <summary>The name of the internal setter a control group places its containers with.</summary>
    private const string ControlGroupSetter = "SetIsInControlGroup";

    /// <summary>The name of the internal setter the quick access toolbar places its containers with.</summary>
    private const string ToolBarSetter = "SetIsInQuickAccessToolBar";

    /// <summary>Verifies the control shares the properties of the ribbon control service, has no size of its own and takes no focus.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesAreTheServiceProperties()
    {
        var control = new RibbonControl();
        var presenter = new RibbonContentPresenter();

        await Assert.That(RibbonControl.ControlSizeDefinitionProperty).IsSameReferenceAs(RibbonControlService.ControlSizeDefinitionProperty);
        await Assert.That(RibbonControl.IsInControlGroupProperty).IsSameReferenceAs(RibbonControlService.IsInControlGroupProperty);
        await Assert.That(RibbonControl.IsInQuickAccessToolBarProperty).IsSameReferenceAs(RibbonControlService.IsInQuickAccessToolBarProperty);
        await Assert.That(RibbonContentPresenter.ControlSizeDefinitionProperty).IsSameReferenceAs(RibbonControlService.ControlSizeDefinitionProperty);
        await Assert.That(control.ControlSizeDefinition).IsNull();
        await Assert.That(presenter.ControlSizeDefinition).IsNull();
        await Assert.That(control.IsInControlGroup).IsFalse();
        await Assert.That(control.IsInQuickAccessToolBar).IsFalse();
        await Assert.That(control.Focusable).IsFalse();
    }

    /// <summary>Verifies the default template presents the content, and the size of the container reaches the presenter and the content.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SizeIsHandedDownToTheContent()
    {
        var button = new Button();
        var control = Create(new() { Content = button });
        var presenter = FindPresenter(control);
        var size = new RibbonControlSizeDefinition { IsLabelVisible = false };
        var ownSize = RibbonControlService.GetControlSizeDefinition(button);

        control.ControlSizeDefinition = size;

        await Assert.That(presenter.Content).IsSameReferenceAs(button);
        await Assert.That(VisualTreeHelper.GetChild(control, 0)).IsSameReferenceAs(presenter);
        await Assert.That(ownSize).IsNotSameReferenceAs(size);
        await Assert.That(presenter.ControlSizeDefinition).IsSameReferenceAs(size);
        await Assert.That(RibbonControlService.GetControlSizeDefinition(button)).IsSameReferenceAs(size);
    }

    /// <summary>Verifies a container in a control group tells its content, and one in the quick access toolbar gives the content the size it has there.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PlacementIsHandedDownToTheContent()
    {
        var grouped = new Button();
        var groupControl = Create(new() { Content = grouped });
        var toolBarSize = new RibbonControlSizeDefinition { IsLabelVisible = false };
        var inToolBar = new Button();
        RibbonControlService.SetQuickAccessToolBarControlSizeDefinition(inToolBar, toolBarSize);
        var toolBarControl = Create(new() { Content = inToolBar, ControlSizeDefinition = new() });

        SetPlacement(groupControl, ControlGroupSetter);
        SetPlacement(toolBarControl, ToolBarSetter);

        await Assert.That(groupControl.IsInControlGroup).IsTrue();
        await Assert.That(FindPresenter(groupControl).IsInControlGroup).IsTrue();
        await Assert.That(RibbonControlService.GetIsInControlGroup(grouped)).IsTrue();
        await Assert.That(RibbonControlService.GetIsInQuickAccessToolBar(grouped)).IsFalse();
        await Assert.That(FindPresenter(toolBarControl).IsInQuickAccessToolBar).IsTrue();
        await Assert.That(RibbonControlService.GetIsInQuickAccessToolBar(inToolBar)).IsTrue();
        await Assert.That(RibbonControlService.GetControlSizeDefinition(inToolBar)).IsSameReferenceAs(toolBarSize);
    }

    /// <summary>Verifies content that leaves the container loses what it was handed, and the content that replaces it gets it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReplacedContentGivesTheSettingsBack()
    {
        var first = new Button();
        var second = new Button();
        var size = new RibbonControlSizeDefinition { IsLabelVisible = false };
        var control = Create(new() { Content = first, ControlSizeDefinition = size });
        var handed = RibbonControlService.GetControlSizeDefinition(first);

        control.Content = second;
        Layout(control);

        await Assert.That(handed).IsSameReferenceAs(size);
        await Assert.That(RibbonControlService.GetControlSizeDefinition(first)).IsNotSameReferenceAs(size);
        await Assert.That(RibbonControlService.GetControlSizeDefinition(second)).IsSameReferenceAs(size);
    }

    /// <summary>Verifies the default style gives the container the widths of its size that are given in pixels, and lets go of them otherwise.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WidthsInPixelsBecomeTheWidthsOfTheControl()
    {
        var size = new RibbonControlSizeDefinition { Width = new(PixelWidth), MinWidth = new(SmallestWidth), MaxWidth = new(LargestWidth) };
        var control = Create(new() { Content = new Button(), ControlSizeDefinition = size });
        var width = control.Width;
        var smallest = control.MinWidth;
        var largest = control.MaxWidth;

        size.Width = RibbonControlLength.Auto;
        size.MinWidth = new(1, RibbonControlLengthUnitType.Item);
        var automatic = control.Width;
        var unbounded = control.MinWidth;
        control.ControlSizeDefinition = null;

        await Assert.That(width).IsEqualTo(PixelWidth);
        await Assert.That(smallest).IsEqualTo(SmallestWidth);
        await Assert.That(largest).IsEqualTo(LargestWidth);
        await Assert.That(double.IsNaN(automatic)).IsTrue();
        await Assert.That(unbounded).IsEqualTo(0);
        await Assert.That(double.IsPositiveInfinity(control.MaxWidth)).IsTrue();
    }

    /// <summary>Verifies the automation peer reports the type of the control it belongs to.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerReportsTheTypeOfTheControl()
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(new RibbonControl())!;

        await Assert.That(peer).IsTypeOf<RibbonControlAutomationPeer>();
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonControl));
        await Assert.That(new RibbonControlAutomationPeer(new DerivedControl()).GetClassName()).IsEqualTo(nameof(DerivedControl));
    }

    /// <summary>Activates the default style of a container, applies its template and lays it out, which presents its content.</summary>
    /// <param name="control">The container to prepare.</param>
    /// <returns>The same container, laid out.</returns>
    private static RibbonControl Create(RibbonControl control)
    {
        control.UpdateDefaultStyle();
        _ = control.ApplyTemplate();
        Layout(control);
        return control;
    }

    /// <summary>Measures and arranges a container.</summary>
    /// <param name="control">The container.</param>
    private static void Layout(RibbonControl control)
    {
        control.Measure(new(Available, Available));
        control.Arrange(new(0, 0, Available, Available));
    }

    /// <summary>Finds the content presenter of the default template.</summary>
    /// <param name="control">The container.</param>
    /// <returns>The presenter.</returns>
    private static RibbonContentPresenter FindPresenter(RibbonControl control) => (RibbonContentPresenter)control.Template!.FindName(PresenterPart, control)!;

    /// <summary>Places a container the way the control group or the quick access toolbar it is in does.</summary>
    /// <param name="control">The container.</param>
    /// <param name="setter">The name of the setter of the ribbon control service.</param>
    private static void SetPlacement(RibbonControl control, string setter) =>
        _ = typeof(RibbonControlService).GetMethod(setter, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [control, true]);

    /// <summary>A container of a derived type.</summary>
    private sealed class DerivedControl : RibbonControl;
}
