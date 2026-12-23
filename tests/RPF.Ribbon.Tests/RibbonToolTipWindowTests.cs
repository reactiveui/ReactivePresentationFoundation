// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Media;
using RPF.Presentation;

namespace RPF.Ribbon.Tests;

/// <summary>Opens ribbon tooltips for controls in a shown window, which is presented by a host without an operating system window.</summary>
[NotInParallel]
public sealed class RibbonToolTipWindowTests
{
    /// <summary>The title of the tooltips.</summary>
    private const string Title = "Paste";

    /// <summary>The description of the tooltips.</summary>
    private const string Description = "Paste the contents of the clipboard.";

    /// <summary>The width of the window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 150;

    /// <summary>The width of the placement target.</summary>
    private const double TargetWidth = 60;

    /// <summary>The height of the placement target.</summary>
    private const double TargetHeight = 22;

    /// <summary>The place of the mouse pointer over the target, on both axes.</summary>
    private const double Pointer = 10;

    /// <summary>The width of a tooltip with an image.</summary>
    private const double WidthWithImage = 318;

    /// <summary>The width of a tooltip without an image.</summary>
    private const double WidthWithoutImage = 210;

    /// <summary>
    /// Verifies the tooltip of a control in a ribbon group opens with the custom placement, below the root of the window, which stands
    /// in for the ribbon, with a gap of one pixel, and that a tooltip with only a title is as small as its title.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToolTipOfAGroupedControlOpensBelowTheRibbon()
    {
        var grouped = CreateTarget();
        var group = new RibbonGroup();
        _ = group.Items.Add(grouped);
        var window = new Window { Content = group, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        KeyTipScene.Pump();
        window.UpdateLayout();
        PopupPresentationRuntime.NotifyPointerMoved(window, new(Pointer, Pointer));
        var toolTip = new RibbonToolTip { Title = Title, PlacementTarget = grouped };
        toolTip.UpdateDefaultStyle();
        _ = toolTip.ApplyTemplate();

        toolTip.IsOpen = true;
        var host = RibbonTestSetup.Hosts.FindOwned(window)!;
        var groupedLeft = grouped.TransformToAncestor(window).Transform(default).X;
        var opened = (toolTip.IsOpen, host.IsOpen, toolTip.IsPlacementTargetInRibbonGroup, toolTip.Placement);
        var bounds = host.PopupBounds;
        var width = toolTip.ActualWidth;
        toolTip.IsOpen = false;
        var closed = (toolTip.IsOpen, host.IsOpen);
        window.Close();

        await Assert.That(opened).IsEqualTo((true, true, true, PlacementMode.Custom));
        await Assert.That((bounds.X, bounds.Y)).IsEqualTo((TestWindowHost.OriginX + groupedLeft, TestWindowHost.OriginY + WindowHeight + 1));
        await Assert.That(bounds.Width).IsEqualTo(width);
        await Assert.That(width).IsLessThan(WidthWithoutImage);
        await Assert.That(closed).IsEqualTo((false, false));
    }

    /// <summary>
    /// Verifies the tooltip of a control outside a ribbon group opens with the placement of its style, at the width its content asks
    /// for, and takes the default style without being asked to.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToolTipOfAnUngroupedControlOpensAtTheMouse()
    {
        var target = CreateTarget();
        var window = new Window { Content = target, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        PopupPresentationRuntime.NotifyPointerMoved(window, new(Pointer, Pointer));
        var toolTip = new RibbonToolTip { Title = Title, Description = Description, ImageSource = new DrawingImage(), PlacementTarget = target };

        toolTip.IsOpen = true;
        var host = RibbonTestSetup.Hosts.FindOwned(window)!;
        var opened = (toolTip.IsOpen, toolTip.IsPlacementTargetInRibbonGroup, toolTip.Placement);
        var bounds = host.PopupBounds;
        var description = ((TextBlock)toolTip.Template!.FindName(nameof(Description), toolTip)!).Text;
        toolTip.IsOpen = false;
        window.Close();

        await Assert.That(opened).IsEqualTo((true, false, PlacementMode.Mouse));
        await Assert.That(bounds.Width).IsEqualTo(WidthWithImage);
        await Assert.That(bounds.X).IsEqualTo(TestWindowHost.OriginX + Pointer);
        await Assert.That(bounds.Y).IsGreaterThan(TestWindowHost.OriginY + Pointer);
        await Assert.That(bounds.Height).IsGreaterThan(0);
        await Assert.That(description).IsEqualTo(Description);
    }

    /// <summary>Verifies a ribbon button that takes the keyboard focus in a shown window shows the focused brushes, and gives them up with the focus.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FocusedButtonShowsTheFocusedBrushes()
    {
        var button = new RibbonButton { Label = Title, Background = Brushes.Red, FocusedBackground = Brushes.Orange, FocusedBorderBrush = Brushes.Brown };
        var other = new Button();
        var panel = new StackPanel();
        _ = panel.Children.Add(button);
        _ = panel.Children.Add(other);
        var window = new Window { Content = panel, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        var outer = (Border)button.Template!.FindName("OuterBorder", button)!;
        var unfocused = outer.Background;

        var took = button.Focus();
        var focused = (button.IsKeyboardFocused, outer.Background, outer.BorderBrush);
        _ = other.Focus();
        var released = outer.Background;
        window.Close();

        await Assert.That(unfocused).IsSameReferenceAs(Brushes.Red);
        await Assert.That(took).IsTrue();
        await Assert.That(focused).IsEqualTo((true, Brushes.Orange, Brushes.Brown));
        await Assert.That(released).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>Creates a placement target at the top left of its parent.</summary>
    /// <returns>The target.</returns>
    private static Button CreateTarget() =>
        new() { Width = TargetWidth, Height = TargetHeight, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
}
