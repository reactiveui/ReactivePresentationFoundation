// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shell;
using Microsoft.Windows.Themes;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the quick access toolbar of the ribbon: its properties, its default style and template, its containers and its overflow.</summary>
public sealed class RibbonQuickAccessToolBarTests
{
    /// <summary>The width of a toolbar that holds two buttons.</summary>
    private const double TwoButtons = 130;

    /// <summary>The width of a toolbar that holds all the buttons of a test.</summary>
    private const double Wide = 400;

    /// <summary>The number of buttons the narrow toolbars of the tests overflow with.</summary>
    private const int Three = 3;

    /// <summary>The width of the overflow button.</summary>
    private const double OverflowButtonWidth = 12;

    /// <summary>The width of the arrows on the overflow button.</summary>
    private const double ArrowsWidth = 7;

    /// <summary>The height of the arrows on the overflow button.</summary>
    private const double ArrowsHeight = 5;

    /// <summary>The blur radius of the glow of the toolbar.</summary>
    private const double GlowRadius = 15;

    /// <summary>The radius of the corners of the overflow popup.</summary>
    private const double PopupCorner = 2;

    /// <summary>The last column of the grid of the toolbar.</summary>
    private const int LastColumn = 2;

    /// <summary>The space the shadow of the popup takes on the right and below.</summary>
    private const double ShadowSize = 5;

    /// <summary>The top margin of the toolbar.</summary>
    private const double TopMargin = -0.5;

    /// <summary>The bottom margin of the toolbar.</summary>
    private const double BottomMargin = -1.4;

    /// <summary>The margin on both sides of the controls while the toolbar is below the ribbon.</summary>
    private const double MainPanelMargin = 2;

    /// <summary>The default identifier of a control in the toolbar.</summary>
    private const string Identifier = "Paste";

    /// <summary>The tooltip title of the overflow button.</summary>
    private const string OverflowToolTip = "More controls";

    /// <summary>The key tip of the overflow button.</summary>
    private const string OverflowKeyTip = "00";

    /// <summary>Verifies the toolbar shares the ribbon property of the service and starts without overflow, closed and unfocusable.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesHaveTheDefaultsOfWpf()
    {
        var qat = new RibbonQuickAccessToolBar();

        await Assert.That(RibbonQuickAccessToolBar.RibbonProperty).IsSameReferenceAs(RibbonControlService.RibbonProperty);
        await Assert.That(qat.HasOverflowItems).IsFalse();
        await Assert.That(qat.IsOverflowOpen).IsFalse();
        await Assert.That(qat.CustomizeMenuButton).IsNull();
        await Assert.That(qat.Ribbon).IsNull();
        await Assert.That(qat.Focusable).IsFalse();
        await Assert.That(KeyboardNavigation.GetDirectionalNavigation(qat)).IsEqualTo(KeyboardNavigationMode.Local);
        await Assert.That(RibbonQuickAccessToolBar.HasOverflowItemsProperty.ReadOnly).IsTrue();
        await Assert.That(RibbonQuickAccessToolBar.IsOverflowItemProperty.ReadOnly).IsTrue();
        await Assert.That(RibbonQuickAccessToolBar.IsOverflowOpenProperty.ReadOnly).IsFalse();
    }

    /// <summary>Verifies the overflow is closed while no control is in it, even when it is asked to be open, and the attached property needs an element.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OverflowStaysClosedWithoutOverflowingControls()
    {
        var qat = RibbonQuickAccessToolBarScene.Create(1, Wide);
        var button = new Button();

        qat.IsOverflowOpen = true;

        await Assert.That(qat.IsOverflowOpen).IsFalse();
        await Assert.That(RibbonQuickAccessToolBar.GetIsOverflowItem(button)).IsFalse();
        await Assert.That(static () => RibbonQuickAccessToolBar.GetIsOverflowItem(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the toolbar wraps its items in ribbon controls that know they are in the toolbar, and uses a ribbon control as its own container.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemsAreWrappedInRibbonControls()
    {
        var button = new RibbonButton();
        var own = new RibbonControl();
        var qat = new RibbonQuickAccessToolBar();
        _ = qat.Items.Add(button);
        _ = qat.Items.Add(own);
        _ = RibbonQuickAccessToolBarScene.Prepare(qat, Wide);
        var container = qat.ItemContainerGenerator.ContainerFromIndex(0) as RibbonControl;
        var ownContainer = qat.ItemContainerGenerator.ContainerFromIndex(1);

        await Assert.That(container).IsNotNull();
        await Assert.That(container!.Content).IsSameReferenceAs(button);
        await Assert.That(container.IsInQuickAccessToolBar).IsTrue();
        await Assert.That(RibbonControlService.GetIsInQuickAccessToolBar(button)).IsTrue();
        await Assert.That(ownContainer).IsSameReferenceAs(own);
        await Assert.That(own.IsInQuickAccessToolBar).IsTrue();
    }

    /// <summary>Verifies a container that is no longer needed loses what the toolbar gave it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RemovedItemLeavesTheToolBar()
    {
        var own = new RibbonControl();
        var qat = new RibbonQuickAccessToolBar();
        _ = qat.Items.Add(own);
        _ = RibbonQuickAccessToolBarScene.Prepare(qat, Wide);
        var inToolBar = own.IsInQuickAccessToolBar;

        qat.Items.Remove(own);
        RibbonQuickAccessToolBarScene.Layout(qat, Wide);

        await Assert.That(inToolBar).IsTrue();
        await Assert.That(own.IsInQuickAccessToolBar).IsFalse();
    }

    /// <summary>Verifies the toolbar finds the controls that have a given identifier, among its items only.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToolBarKnowsTheIdentifiersOfItsControls()
    {
        var qat = new RibbonQuickAccessToolBar();
        var button = new RibbonButton();
        RibbonControlService.SetQuickAccessToolBarId(button, Identifier);
        _ = qat.Items.Add(button);
        _ = qat.Items.Add("text");

        var exists = RibbonQuickAccessToolBarScene.ContainsId(qat, Identifier);
        var missing = RibbonQuickAccessToolBarScene.ContainsId(qat, "Copy");

        await Assert.That(exists).IsTrue();
        await Assert.That(missing).IsFalse();
    }

    /// <summary>Verifies the default style: a toolbar as high as the caption of a window that takes its brushes from its ribbon, and is no hit test hole in the window chrome.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleIsTheOneOfTheTheme()
    {
        var ribbon = new WpfRibbon { Background = Brushes.Orange, BorderBrush = Brushes.Brown };
        var qat = RibbonQuickAccessToolBarScene.Create(0, Wide);

        RibbonQuickAccessToolBarScene.SetRibbon(qat, ribbon);

        await Assert.That(qat.Height).IsEqualTo(SystemParameters.CaptionHeight);
        await Assert.That(qat.Margin).IsEqualTo(new(Three, TopMargin, Three, BottomMargin));
        await Assert.That(WindowChrome.GetIsHitTestVisibleInChrome(qat)).IsTrue();
        await Assert.That(qat.Background).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(qat.BorderBrush).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(qat.Ribbon).IsSameReferenceAs(ribbon);
    }

    /// <summary>Verifies the template: a glowing grid with the controls, the customize menu and, in a column of its own, the overflow button with its arrows and popup.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateHasTheOverflowParts()
    {
        var qat = RibbonQuickAccessToolBarScene.Create(0, Wide);
        var root = (Grid)VisualTreeHelper.GetChild(qat, 0);
        var presenter = RibbonQuickAccessToolBarScene.Find<ItemsPresenter>(qat, RibbonQuickAccessToolBarScene.MainPanelName);
        var host = RibbonQuickAccessToolBarScene.Find<Grid>(qat, RibbonQuickAccessToolBarScene.OverflowButtonHostName);
        var button = RibbonQuickAccessToolBarScene.Find<RibbonToggleButton>(qat, RibbonQuickAccessToolBarScene.OverflowButtonName);
        var popup = RibbonQuickAccessToolBarScene.Find<Popup>(qat, RibbonQuickAccessToolBarScene.OverflowPopupName);
        var glow = (DropShadowEffect)root.Effect;
        var arrows = RibbonQuickAccessToolBarScene.FindArrows(host);
        var shadow = (SystemDropShadowChrome)popup.Child!;
        var border = (Border)shadow.Child!;
        var dock = (DockPanel)border.Child!;

        await Assert.That(root.SnapsToDevicePixels).IsTrue();
        await Assert.That(root.ColumnDefinitions.Count).IsEqualTo(Three);
        await Assert.That(root.ColumnDefinitions[1].Width).IsEqualTo(new(1));
        await Assert.That(root.ColumnDefinitions[2].Width).IsEqualTo(GridLength.Auto);
        await Assert.That((glow.Color, glow.BlurRadius, glow.ShadowDepth)).IsEqualTo((Colors.White, GlowRadius, 0));
        await Assert.That(root.Margin).IsEqualTo(qat.Margin);
        await Assert.That(Grid.GetColumn(presenter)).IsEqualTo(0);
        await Assert.That(Grid.GetColumn(host)).IsEqualTo(LastColumn);
        await Assert.That(host.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(button.Width).IsEqualTo(OverflowButtonWidth);
        await Assert.That(button.ClickMode).IsEqualTo(ClickMode.Press);
        await Assert.That(button.KeyTip).IsEqualTo(OverflowKeyTip);
        await Assert.That(button.ControlSizeDefinition.ImageSize).IsEqualTo(RibbonImageSize.Collapsed);
        await Assert.That(button.ControlSizeDefinition.IsLabelVisible).IsTrue();
        await Assert.That(button.ToolTipTitle).IsEqualTo(OverflowToolTip);
        await Assert.That((arrows.Width, arrows.Height, arrows.Stretch, arrows.IsHitTestVisible)).IsEqualTo((ArrowsWidth, ArrowsHeight, Stretch.Fill, false));
        await Assert.That(arrows.Fill).IsSameReferenceAs(qat.Foreground);
        await Assert.That(arrows.Stroke).IsSameReferenceAs(qat.Foreground);
        await Assert.That((popup.AllowsTransparency, popup.Placement, popup.Focusable)).IsEqualTo((true, PlacementMode.Bottom, false));
        await Assert.That(shadow.Focusable).IsTrue();
        await Assert.That(border.CornerRadius.TopLeft).IsEqualTo(PopupCorner);
        await Assert.That(border.BorderThickness.Left).IsEqualTo(1);
        await Assert.That(border.Padding).IsEqualTo(new(PopupCorner));
        await Assert.That(dock.Children[0]).IsTypeOf<RibbonQuickAccessToolBarOverflowPanel>();
        await Assert.That(KeyboardNavigation.GetTabNavigation(dock.Children[0])).IsEqualTo(KeyboardNavigationMode.Cycle);
        await Assert.That(KeyboardNavigation.GetDirectionalNavigation(dock.Children[0])).IsEqualTo(KeyboardNavigationMode.Cycle);
        await Assert.That(DockPanel.GetDock(dock.Children[1])).IsEqualTo(Dock.Right);
    }

    /// <summary>Verifies the popup and its border take their brushes from the toolbar, and the arrows follow its foreground.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PopupFollowsTheBrushesOfTheToolBar()
    {
        var qat = RibbonQuickAccessToolBarScene.Create(0, Wide);
        var border = RibbonQuickAccessToolBarScene.Find<Border>(qat, RibbonQuickAccessToolBarScene.PopupBorderName);
        var arrows = RibbonQuickAccessToolBarScene.FindArrows(RibbonQuickAccessToolBarScene.Find<Grid>(qat, RibbonQuickAccessToolBarScene.OverflowButtonHostName));

        qat.Background = Brushes.Orange;
        qat.BorderBrush = Brushes.Brown;
        qat.Foreground = Brushes.Green;

        await Assert.That(border.Background).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(arrows.Fill).IsSameReferenceAs(Brushes.Green);
    }

    /// <summary>Verifies the shadow of the popup is as large as the popup says its drop shadow is, and the popup closes without animation.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ShadowFollowsThePopup()
    {
        var qat = RibbonQuickAccessToolBarScene.Create(0, Wide);
        var popup = RibbonQuickAccessToolBarScene.Find<Popup>(qat, RibbonQuickAccessToolBarScene.OverflowPopupName);
        var shadow = RibbonQuickAccessToolBarScene.Find<SystemDropShadowChrome>(qat, RibbonQuickAccessToolBarScene.ShadowName);
        var expected = popup.HasDropShadow ? new Thickness(0, 0, ShadowSize, ShadowSize) : default;

        await Assert.That(shadow.Margin).IsEqualTo(expected);
        await Assert.That(popup.IsOpen).IsFalse();
        await Assert.That(popup.PopupAnimation).IsEqualTo(PopupAnimation.None);
    }

    /// <summary>Verifies the overflow button and its popup appear while controls overflow, and the customize menu moves from beside the controls into the popup.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OverflowButtonAppearsWhileControlsOverflow()
    {
        var customize = new RibbonMenuButton();
        var qat = new RibbonQuickAccessToolBar { CustomizeMenuButton = customize };
        for (var i = 0; i < Three; i++)
        {
            _ = qat.Items.Add(RibbonQuickAccessToolBarScene.CreateButton());
        }

        _ = RibbonQuickAccessToolBarScene.Prepare(qat, Wide);
        var host = RibbonQuickAccessToolBarScene.Find<Grid>(qat, RibbonQuickAccessToolBarScene.OverflowButtonHostName);
        var main = RibbonQuickAccessToolBarScene.Find<ContentPresenter>(qat, RibbonQuickAccessToolBarScene.MainCustomizeMenuHostName);
        var overflow = RibbonQuickAccessToolBarScene.Find<ContentPresenter>(qat, RibbonQuickAccessToolBarScene.OverflowCustomizeMenuHostName);
        var roomy = (host.Visibility, main.Content, overflow.Content);

        RibbonQuickAccessToolBarScene.Layout(qat, TwoButtons);
        var narrow = (host.Visibility, main.Content, overflow.Content);

        RibbonQuickAccessToolBarScene.Layout(qat, Wide);
        var roomyAgain = (host.Visibility, main.Content, overflow.Content);

        await Assert.That(roomy.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(roomy.Item2).IsSameReferenceAs(customize);
        await Assert.That(roomy.Item3).IsNull();
        await Assert.That(narrow.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(narrow.Item2).IsNull();
        await Assert.That(narrow.Item3).IsSameReferenceAs(customize);
        await Assert.That(roomyAgain.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(roomyAgain.Item2).IsSameReferenceAs(customize);
        await Assert.That(roomyAgain.Item3).IsNull();
    }

    /// <summary>Verifies the controls get a margin while the toolbar is below the ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ControlsHaveAMarginBelowTheRibbon()
    {
        var qat = new RibbonQuickAccessToolBar();
        var ribbon = new WpfRibbon { Template = new(typeof(WpfRibbon)) { Factory = _ => qat }, ShowQuickAccessToolBarOnTop = true };
        _ = ribbon.ApplyTemplate();
        _ = RibbonQuickAccessToolBarScene.Prepare(qat, Wide);
        var presenter = RibbonQuickAccessToolBarScene.Find<ItemsPresenter>(qat, RibbonQuickAccessToolBarScene.MainPanelName);
        var onTop = presenter.Margin;

        ribbon.ShowQuickAccessToolBarOnTop = false;
        var below = presenter.Margin;

        ribbon.ShowQuickAccessToolBarOnTop = true;

        await Assert.That(onTop).IsEqualTo(default(Thickness));
        await Assert.That(below).IsEqualTo(new(MainPanelMargin, 0, MainPanelMargin, 0));
        await Assert.That(presenter.Margin).IsEqualTo(default(Thickness));
    }

    /// <summary>Verifies the clone handlers are added to and removed from an element, and an element that raises no events is left alone.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CloneHandlersCanBeAddedAndRemoved()
    {
        var element = new Button();
        var calls = 0;
        RibbonQuickAccessToolBarCloneEventHandler handler = (_, e) =>
        {
            calls++;
            e.CloneInstance = new Button();
        };

        RibbonQuickAccessToolBar.AddCloneHandler(element, handler);
        var args = new RibbonQuickAccessToolBarCloneEventArgs(element);
        element.RaiseEvent(args);
        var cloned = args.CloneInstance;
        RibbonQuickAccessToolBar.RemoveCloneHandler(element, handler);
        element.RaiseEvent(new RibbonQuickAccessToolBarCloneEventArgs(element));
        RibbonQuickAccessToolBar.AddCloneHandler(new DependencyObjectStub(), handler);

        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(cloned).IsNotNull();
        await Assert.That(args.RoutedEvent).IsSameReferenceAs(RibbonQuickAccessToolBar.CloneEvent);
        await Assert.That(args.InstanceToBeCloned).IsSameReferenceAs(element);
    }

    /// <summary>A dependency object that is no element, which raises no routed events.</summary>
    private sealed class DependencyObjectStub : DependencyObject;
}
