// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Media;
using static RPF.Ribbon.Tests.RibbonApplicationMenuScene;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the application split menu item of the ribbon: its level, its containers, its default style with a template for each level, its parts and its key tips.</summary>
[NotInParallel]
public sealed class RibbonApplicationSplitMenuItemTests
{
    /// <summary>A header.</summary>
    private const string Header = "Save As";

    /// <summary>A plain item.</summary>
    private const string Plain = "plain";

    /// <summary>The name of the grid of the template.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the button of the header.</summary>
    private const string HeaderName = "PART_HeaderButton";

    /// <summary>The name of the toggle button that opens the submenu.</summary>
    private const string ArrowName = "PART_ArrowToggleButton";

    /// <summary>The name of the border behind the header button.</summary>
    private const string LeftName = "HighlightLeftBorder";

    /// <summary>The name of the border behind the arrow button.</summary>
    private const string RightName = "HighlightRightBorder";

    /// <summary>The name of the overlay of the border behind the arrow button.</summary>
    private const string RightOverlayName = "HighlightRightBorderOverlay";

    /// <summary>The name of the overlay of the border behind the header button.</summary>
    private const string LeftOverlayName = "HighlightLeftBorderOverlay";

    /// <summary>The name of the image.</summary>
    private const string ImageName = "Image";

    /// <summary>The name of the border around the check mark.</summary>
    private const string CheckMarkBorderName = "CheckMarkBorder";

    /// <summary>The name of the popup.</summary>
    private const string PopupName = "PART_Popup";

    /// <summary>The initial delay of the tooltip of a ribbon control.</summary>
    private const int ShowDelay = 900;

    /// <summary>The large size of the image.</summary>
    private const double LargeImage = 32;

    /// <summary>The small size of the image.</summary>
    private const double SmallImage = 16;

    /// <summary>The number of columns of the first and the second level.</summary>
    private const int ColumnCount = 3;

    /// <summary>The number of columns of the third level.</summary>
    private const int SubColumnCount = 5;

    /// <summary>The number of columns of the header of the third level.</summary>
    private const int SubHeaderSpan = 4;

    /// <summary>The opacity of the parts of a disabled item.</summary>
    private const double DisabledOpacity = 0.5;

    /// <summary>The offset of the key tip of the header from the left edge of the item.</summary>
    private const double KeyTipOffset = 20;

    /// <summary>The time the submenu of a top level item is kept open after the selection moved, in milliseconds.</summary>
    private const int CloseBuffer = 100;

    /// <summary>The area the tests measure in.</summary>
    private const double Area = 400;

    /// <summary>The number of columns the header spans on the first and the second level.</summary>
    private const int HeaderSpan = 2;

    /// <summary>The size of the small border around the check mark.</summary>
    private const double SmallCheckMark = 20;

    /// <summary>The index of the separator among the items of the tests of the containers.</summary>
    private const int SeparatorIndex = 2;

    /// <summary>The index of the gallery among the items of the tests of the containers.</summary>
    private const int GalleryIndex = 3;

    /// <summary>The index of the plain item among the items of the tests of the containers.</summary>
    private const int PlainIndex = 4;

    /// <summary>The width of the column of the images of the second level.</summary>
    private const double MiddleIconWidth = 44;

    /// <summary>The width of the column of the images of the second level.</summary>
    private static readonly GridLength MiddleIconLength = new(MiddleIconWidth);

    /// <summary>The margin of the large image of the first level.</summary>
    private static readonly Thickness LargeMargin = new(6, 4, 6, 4);

    /// <summary>The margin of the large image of the second level.</summary>
    private static readonly Thickness MiddleMargin = new(4, 3, 6, 1);

    /// <summary>The padding of the header.</summary>
    private static readonly Thickness ItemPadding = new(3, 2, 3, 2);

    /// <summary>A margin of one unit on every side.</summary>
    private static readonly Thickness UnitMargin = new(1);

    /// <summary>Verifies the level is read only and starts at the top, and the item is a split menu item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LevelIsReadOnlyAndStartsAtTop()
    {
        var item = new RibbonApplicationSplitMenuItem();

        await Assert.That(RibbonApplicationSplitMenuItem.LevelProperty.ReadOnly).IsTrue();
        await Assert.That(item.Level).IsEqualTo(RibbonApplicationMenuItemLevel.Top);
        await Assert.That(item).IsAssignableTo<RibbonSplitMenuItem>();
    }

    /// <summary>Verifies the containers: the application items, the separators and the galleries are their own, anything else is wrapped in an application menu item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemsGetApplicationContainers()
    {
        var item = Prepare(new RibbonApplicationSplitMenuItem { Header = Header });
        _ = item.Items.Add(new RibbonApplicationMenuItem());
        _ = item.Items.Add(new RibbonApplicationSplitMenuItem());
        _ = item.Items.Add(new RibbonSeparator());
        _ = item.Items.Add(new RibbonGallery());
        _ = item.Items.Add(Plain);
        item.Measure(new(Area, Area));
        var generator = item.ItemContainerGenerator;

        await Assert.That(generator.ContainerFromIndex(0)).IsTypeOf<RibbonApplicationMenuItem>();
        await Assert.That(generator.ContainerFromIndex(1)).IsTypeOf<RibbonApplicationSplitMenuItem>();
        await Assert.That(generator.ContainerFromIndex(SeparatorIndex)).IsTypeOf<RibbonSeparator>();
        await Assert.That(generator.ContainerFromIndex(GalleryIndex)).IsTypeOf<RibbonGallery>();
        var wrapped = (RibbonApplicationMenuItem)generator.ContainerFromIndex(PlainIndex)!;
        await Assert.That(wrapped.Header).IsEqualTo(Plain);
        await Assert.That(item.HasGallery).IsTrue();
    }

    /// <summary>Verifies the level of the items of an item follows its nesting.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LevelsFollowTheNesting()
    {
        var top = Prepare(new RibbonApplicationSplitMenuItem { Header = Header });
        var middle = new RibbonApplicationSplitMenuItem { Header = "a" };
        var middleItem = new RibbonApplicationMenuItem { Header = "b" };
        var sub = new RibbonApplicationMenuItem { Header = "c" };
        _ = middle.Items.Add(sub);
        _ = top.Items.Add(middle);
        _ = top.Items.Add(middleItem);
        top.Measure(new(Area, Area));
        middle.Measure(new(Area, Area));
        _ = middle.ItemContainerGenerator.ContainerFromIndex(0);

        await Assert.That(middle.Level).IsEqualTo(RibbonApplicationMenuItemLevel.Middle);
        await Assert.That(middleItem.Level).IsEqualTo(RibbonApplicationMenuItemLevel.Middle);
        await Assert.That(sub.Level).IsEqualTo(RibbonApplicationMenuItemLevel.Sub);
    }

    /// <summary>Verifies the style of the items applies to the application menu items, not to the separators, the galleries and the split items.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemContainerStyleAppliesToApplicationMenuItemsOnly()
    {
        var owner = new RibbonApplicationSplitMenuItem();

        await Assert.That(AppliesItemContainerStyle(owner, new RibbonApplicationMenuItem())).IsTrue();
        await Assert.That(AppliesItemContainerStyle(owner, new RibbonApplicationSplitMenuItem())).IsFalse();
        await Assert.That(AppliesItemContainerStyle(owner, new RibbonSeparator())).IsFalse();
        await Assert.That(AppliesItemContainerStyle(owner, new RibbonGallery())).IsFalse();
    }

    /// <summary>Verifies a container made from a template must be an application menu item, a split item, a separator or a gallery.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ContainerTemplateMustProduceAnApplicationContainer()
    {
        FrameworkElementFactoryTypeRegistry.Register(typeof(Button));
        FrameworkElementFactoryTypeRegistry.Register(typeof(RibbonApplicationSplitMenuItem));
        var accepting = new RibbonApplicationSplitMenuItem { UsesItemContainerTemplate = true, ItemContainerTemplateSelector = new FixedSelector(typeof(RibbonApplicationSplitMenuItem)) };
        _ = accepting.Items.Add(Plain);
        var container = accepting.ItemContainerGenerator.ContainerFromIndex(0);
        var rejecting = new RibbonApplicationSplitMenuItem { UsesItemContainerTemplate = true, ItemContainerTemplateSelector = new FixedSelector(typeof(Button)) };
        _ = rejecting.Items.Add(Plain);
        string? message = null;
        try
        {
            _ = rejecting.ItemContainerGenerator.ContainerFromIndex(0);
        }
        catch (InvalidOperationException exception)
        {
            message = exception.Message;
        }

        await Assert.That(container).IsTypeOf<RibbonApplicationSplitMenuItem>();
        await Assert.That(message).Contains(nameof(RibbonApplicationSplitMenuItem));
    }

    /// <summary>Verifies the default style: a transparent item whose tooltip is off, because its two parts have tooltips of their own.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleIsTheOneOfTheTheme()
    {
        var item = Prepare(new RibbonApplicationSplitMenuItem { Header = Header });

        await Assert.That(item.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(item.BorderBrush).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(item.BorderThickness).IsEqualTo(UnitMargin);
        await Assert.That(item.FocusVisualStyle).IsNull();
        await Assert.That(item.Padding).IsEqualTo(ItemPadding);
        await Assert.That(ToolTipService.GetInitialShowDelay(item)).IsEqualTo(ShowDelay);
        await Assert.That(ToolTipService.GetIsEnabled(item)).IsFalse();
    }

    /// <summary>Verifies the template of the first level: three columns, the large image, no side bar, and a popup with two borders that is placed relative to its target.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TopLevelTemplateHasTheTwoPartsAndTwoBorders()
    {
        var item = Prepare(new RibbonApplicationSplitMenuItem { Header = Header, ImageSource = new DrawingImage(), HeaderKeyTip = "S" });
        var main = Find<Grid>(item, MainGridName);
        var header = Find<RibbonButton>(item, HeaderName);
        var arrow = Find<RibbonToggleButton>(item, ArrowName);
        var image = Find<Image>(item, ImageName);
        var popup = Find<Popup>(item, PopupName);

        await Assert.That(main.ColumnDefinitions.Count).IsEqualTo(ColumnCount);
        await Assert.That(main.ColumnDefinitions[1].MinWidth).IsEqualTo(MiddleIconWidth);
        await Assert.That(main.Margin).IsEqualTo(UnitMargin);
        await Assert.That(Grid.GetColumnSpan(header)).IsEqualTo(HeaderSpan);
        await Assert.That(header.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Left);
        await Assert.That(header.Content).IsEqualTo(Header);
        await Assert.That(header.SmallImageSource).IsSameReferenceAs(item.ImageSource);
        await Assert.That(KeyTipService.GetKeyTip(header)).IsEqualTo("S");
        await Assert.That(arrow.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That((image.Width, image.Margin)).IsEqualTo((LargeImage, LargeMargin));
        await Assert.That(item.Template!.FindName("PART_SideBarBorder", item)).IsNull();
        await Assert.That(popup.Placement).IsEqualTo(PlacementMode.Relative);
        await Assert.That(item.Template.FindName("PopupBorder", item)).IsNotNull();
        await Assert.That(item.Template.FindName("MenuBorder", item)).IsNull();
        await Assert.That(Internal<ButtonBase>(item, "HeaderButton")).IsSameReferenceAs(header);
        await Assert.That(Internal<RibbonToggleButton>(item, "ArrowToggleButton")).IsSameReferenceAs(arrow);
    }

    /// <summary>Verifies the template of the second level: a column of images of a fixed width, a smaller margin of the image, and a popup with one border and a custom placement.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MiddleLevelTemplateHasOneBorderAroundItsPopup()
    {
        var item = new RibbonApplicationSplitMenuItem { Header = Header };
        SetLevel(item, RibbonApplicationMenuItemLevel.Middle);
        _ = Prepare(item);
        var main = Find<Grid>(item, MainGridName);
        var image = Find<Image>(item, ImageName);
        var popup = Find<Popup>(item, PopupName);

        await Assert.That(main.ColumnDefinitions.Count).IsEqualTo(ColumnCount);
        await Assert.That(main.ColumnDefinitions[0].Width).IsEqualTo(MiddleIconLength);
        await Assert.That((image.Width, image.Margin)).IsEqualTo((LargeImage, MiddleMargin));
        await Assert.That(popup.Placement).IsEqualTo(PlacementMode.Custom);
        await Assert.That(item.Template!.FindName("MenuBorder", item)).IsNotNull();
        await Assert.That(item.Template.FindName("PopupBorder", item)).IsNull();
        await Assert.That(item.Template.FindName("InnerOverlayRect", item)).IsNotNull();
    }

    /// <summary>Verifies the template of the third level: five columns, the small image, and the parts spanning four columns.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SubLevelTemplateHasFiveColumns()
    {
        var item = new RibbonApplicationSplitMenuItem { Header = Header };
        SetLevel(item, RibbonApplicationMenuItemLevel.Sub);
        _ = Prepare(item);
        var main = Find<Grid>(item, MainGridName);
        var header = Find<RibbonButton>(item, HeaderName);
        var left = Find<Border>(item, LeftName);
        var right = Find<Border>(item, RightName);
        var image = Find<Image>(item, ImageName);
        var checkBorder = Find<Border>(item, CheckMarkBorderName);

        await Assert.That(main.ColumnDefinitions.Count).IsEqualTo(SubColumnCount);
        await Assert.That(Grid.GetColumnSpan(header)).IsEqualTo(SubHeaderSpan);
        await Assert.That(Grid.GetColumnSpan(left)).IsEqualTo(SubHeaderSpan);
        await Assert.That(Grid.GetColumn(right)).IsEqualTo(SubHeaderSpan);
        await Assert.That((image.Width, image.Margin)).IsEqualTo((SmallImage, UnitMargin));
        await Assert.That(checkBorder.Width).IsEqualTo(SmallCheckMark);
    }

    /// <summary>Verifies the header of a checkable item is a toggle button on each of the three levels.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CheckableItemsHaveAToggleButtonAsHeader()
    {
        var headers = new List<ButtonBase>();
        foreach (var level in new[] { RibbonApplicationMenuItemLevel.Top, RibbonApplicationMenuItemLevel.Middle, RibbonApplicationMenuItemLevel.Sub })
        {
            var item = new RibbonApplicationSplitMenuItem { Header = Header, IsCheckable = true, ImageSource = new DrawingImage() };
            SetLevel(item, level);
            _ = Prepare(item);
            item.IsChecked = true;
            headers.Add(Find<ButtonBase>(item, HeaderName));
            await Assert.That(Find<Border>(item, CheckMarkBorderName).Visibility).IsEqualTo(Visibility.Visible);
            await Assert.That(Find<Image>(item, ImageName).Visibility).IsEqualTo(Visibility.Hidden);
        }

        foreach (var header in headers)
        {
            await Assert.That(header).IsTypeOf<RibbonToggleButton>();
            await Assert.That(((RibbonToggleButton)header).IsChecked).IsTrue();
        }
    }

    /// <summary>Verifies the arrow button shows only while the item has items.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ArrowButtonShowsWithItems()
    {
        var item = Prepare(new RibbonApplicationSplitMenuItem { Header = Header });
        var arrow = Find<RibbonToggleButton>(item, ArrowName);
        var without = arrow.Visibility;

        _ = item.Items.Add(new RibbonApplicationMenuItem());

        await Assert.That(without).IsEqualTo(Visibility.Collapsed);
        await Assert.That(arrow.Visibility).IsEqualTo(Visibility.Visible);
    }

    /// <summary>Verifies the highlight colors go to the parts, and the overlays lighten the part the mouse is not over.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HighlightColorsGoToTheParts()
    {
        var item = new RibbonApplicationSplitMenuItem { Header = Header };
        _ = item.Items.Add(new RibbonApplicationMenuItem());
        var window = new Window { Content = item, Width = Area, Height = Area };
        window.Show();
        RibbonMenuScene.Pump();
        item.MouseOverBackground = Brushes.Orange;
        item.MouseOverBorderBrush = Brushes.Red;
        item.PressedBackground = Brushes.Green;
        var left = Find<Border>(item, LeftName);
        var right = Find<Border>(item, RightName);
        var rightOverlay = Find<Border>(item, RightOverlayName);
        var leftOverlay = Find<Border>(item, LeftOverlayName);

        SetHighlighted(item, true);
        var highlighted = (Left: left.Background, Right: right.Background, Edge: right.BorderBrush, RightOverlay: rightOverlay.Background, LeftOverlay: leftOverlay.Background);
        item.IsSubmenuOpen = true;
        var open = rightOverlay.Background;
        SetPressed(item, true);
        var pressed = (left.Background, right.Background);
        window.Close();

        await Assert.That(highlighted.Left).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(highlighted.Right).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(highlighted.Edge).IsSameReferenceAs(Brushes.Red);
        await Assert.That(((SolidColorBrush)highlighted.RightOverlay!).Color).IsEqualTo(Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF));
        await Assert.That(((SolidColorBrush)highlighted.LeftOverlay!).Color).IsEqualTo(Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF));
        await Assert.That(open).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(pressed.Item1).IsSameReferenceAs(Brushes.Green);
        await Assert.That(pressed.Item2).IsSameReferenceAs(Brushes.Green);
    }

    /// <summary>Verifies a disabled item dims its arrow button and its parts.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisabledItemDimsItsArrow()
    {
        var item = Prepare(new RibbonApplicationSplitMenuItem { Header = Header });
        _ = item.Items.Add(new RibbonApplicationMenuItem());
        var arrow = Find<RibbonToggleButton>(item, ArrowName);

        item.IsEnabled = false;

        await Assert.That(arrow.Opacity).IsEqualTo(DisabledOpacity);
    }

    /// <summary>Verifies the top level item that opens a submenu waits an additional time before it closes it, and the other levels do not.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OnlyTopLevelItemsWithSubmenusDelayTheClosing()
    {
        var top = new RibbonApplicationSplitMenuItem { Header = Header };
        var withoutItems = CloseBufferOf(top);
        _ = top.Items.Add(new RibbonApplicationMenuItem());
        var withItems = CloseBufferOf(top);
        var sub = new RibbonApplicationSplitMenuItem { Header = Header };
        SetLevel(sub, RibbonApplicationMenuItemLevel.Sub);
        _ = sub.Items.Add(new RibbonApplicationMenuItem());

        await Assert.That(withoutItems).IsEqualTo(0);
        await Assert.That(withItems).IsEqualTo(CloseBuffer);
        await Assert.That(CloseBufferOf(sub)).IsEqualTo(0);
    }

    /// <summary>Verifies the key tip of the item is placed at its arrow button, the key tip of the header button at the left edge of the item, and an item without items shows no key tip.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipsAreAtTheTwoParts()
    {
        var item = Prepare(new RibbonApplicationSplitMenuItem { Header = Header });
        _ = item.Items.Add(new RibbonApplicationMenuItem());
        var header = Find<RibbonButton>(item, HeaderName);
        var arrow = Find<RibbonToggleButton>(item, ArrowName);
        var own = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = item };
        var headers = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = header };

        item.RaiseEvent(own);
        item.RaiseEvent(headers);
        var leaf = new RibbonApplicationSplitMenuItem();
        var none = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = leaf };
        leaf.RaiseEvent(none);

        await Assert.That(own.PlacementTarget).IsSameReferenceAs(arrow);
        await Assert.That(own.KeyTipHorizontalPlacement).IsEqualTo(KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter);
        await Assert.That(headers.PlacementTarget).IsSameReferenceAs(item);
        await Assert.That(headers.KeyTipHorizontalPlacement).IsEqualTo(KeyTipHorizontalPlacement.KeyTipLeftAtTargetLeft);
        await Assert.That(headers.KeyTipHorizontalOffset).IsEqualTo(KeyTipOffset);
        await Assert.That(none.KeyTipVisibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>Verifies a click of the header button clicks the item and runs its command.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HeaderClickClicksTheItem()
    {
        var item = Prepare(new RibbonApplicationSplitMenuItem { Header = Header });
        var clicks = 0;
        item.Click += (_, _) => clicks++;
        var header = Find<RibbonButton>(item, HeaderName);

        header.RaiseEvent(new(ButtonBase.ClickEvent, header));

        await Assert.That(clicks).IsEqualTo(1);
    }

    /// <summary>Verifies the item has the peer of a menu item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemCreatesItsPeer()
    {
        var item = new RibbonApplicationSplitMenuItem();

        await Assert.That(System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(item)).IsTypeOf<System.Windows.Automation.Peers.RibbonMenuItemAutomationPeer>();
    }
}
