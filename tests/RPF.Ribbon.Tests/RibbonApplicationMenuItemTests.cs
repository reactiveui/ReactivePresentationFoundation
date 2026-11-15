// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Documents;
using System.Windows.Media;
using static RPF.Ribbon.Tests.RibbonApplicationMenuScene;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the application menu item of the ribbon: its level, its containers, its default style with a template for each level, its states and its key tips.</summary>
[NotInParallel]
public sealed class RibbonApplicationMenuItemTests
{
    /// <summary>A header.</summary>
    private const string Header = "Save";

    /// <summary>A plain item.</summary>
    private const string Plain = "plain";

    /// <summary>The name of the root of the template of the first level, and the border of the others.</summary>
    private const string BorderName = "Border";

    /// <summary>The name of the root of the template of the second and third level.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the image.</summary>
    private const string ImageName = "Image";

    /// <summary>The name of the border around the check mark.</summary>
    private const string CheckMarkBorderName = "CheckMarkBorder";

    /// <summary>The name of the check mark.</summary>
    private const string CheckMarkName = "CheckMark";

    /// <summary>The name of the arrow.</summary>
    private const string ArrowName = "Arrow";

    /// <summary>The name of the popup of the template.</summary>
    private const string PopupName = "PART_Popup";

    /// <summary>The initial delay of the tooltip of a ribbon control.</summary>
    private const int ShowDelay = 900;

    /// <summary>The width of the large image.</summary>
    private const double LargeImage = 32;

    /// <summary>The width of the small image.</summary>
    private const double SmallImage = 16;

    /// <summary>The size of the large border around the check mark.</summary>
    private const double LargeCheckMark = 30;

    /// <summary>The size of the small border around the check mark.</summary>
    private const double SmallCheckMark = 20;

    /// <summary>The width of the column of the arrow.</summary>
    private const double ArrowColumnWidth = 22;

    /// <summary>The smallest width of the column of the header of the first level.</summary>
    private const double HeaderMinWidth = 44;

    /// <summary>The number of columns of the first and the second level.</summary>
    private const int ColumnCount = 3;

    /// <summary>The number of columns of the third level.</summary>
    private const int SubColumnCount = 5;

    /// <summary>The opacity of the parts of a disabled item.</summary>
    private const double DisabledOpacity = 0.5;

    /// <summary>The offset of the key tip of an item from its left edge.</summary>
    private const double KeyTipOffset = 20;

    /// <summary>The time the submenu of a top level item is kept open after the selection moved, in milliseconds.</summary>
    private const int CloseBuffer = 100;

    /// <summary>The area the tests measure in.</summary>
    private const double Area = 400;

    /// <summary>The index of the gallery among the items of the tests of the containers.</summary>
    private const int GalleryIndex = 2;

    /// <summary>The index of the plain item among the items of the tests of the containers.</summary>
    private const int PlainIndex = 3;

    /// <summary>The index of the split item among the items of the tests of the containers.</summary>
    private const int SplitIndex = 4;

    /// <summary>The index of the plain item that is wrapped, among the items of the test of the levels.</summary>
    private const int WrappedIndex = 2;

    /// <summary>The number of types of roots of container templates that are refused.</summary>
    private const int RejectedTypes = 2;

    /// <summary>The index of the column of the arrow of the first and the second level.</summary>
    private const int ArrowColumn = 2;

    /// <summary>The index of the column of the header of the third level.</summary>
    private const int SubHeaderColumn = 2;

    /// <summary>The smallest width of the column of the images of the third level.</summary>
    private const double SubIconMinWidth = 24;

    /// <summary>The width of the spacing column of the third level.</summary>
    private const double SubSpacing = 4;

    /// <summary>The offset of the popup of the lower levels.</summary>
    private const double PopupOffset = -1;

    /// <summary>The index of the plain menu item among the items of the tests of the containers.</summary>
    private const int MenuItemIndex = 5;

    /// <summary>The width of the column of the arrow.</summary>
    private static readonly GridLength ArrowLength = new(ArrowColumnWidth);

    /// <summary>The smallest width of the header column.</summary>
    private static readonly GridLength HeaderLength = new(HeaderMinWidth);

    /// <summary>The width of the spacing column of the third level.</summary>
    private static readonly GridLength SpacingLength = new(SubSpacing);

    /// <summary>The margin of the large image.</summary>
    private static readonly Thickness LargeMargin = new(6, 4, 6, 4);

    /// <summary>The padding of the header.</summary>
    private static readonly Thickness ItemPadding = new(3, 2, 3, 2);

    /// <summary>The margin of the arrow of the third level.</summary>
    private static readonly Thickness SubArrowMargin = new(4, 0, 0, 0);

    /// <summary>A margin of one unit on every side.</summary>
    private static readonly Thickness UnitMargin = new(1);

    /// <summary>The radius of the corners.</summary>
    private static readonly CornerRadius Corner = new(2);

    /// <summary>Verifies the level is read only and starts at the top.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LevelIsReadOnlyAndStartsAtTop()
    {
        var item = new RibbonApplicationMenuItem();

        await Assert.That(RibbonApplicationMenuItem.LevelProperty.ReadOnly).IsTrue();
        await Assert.That(item.Level).IsEqualTo(RibbonApplicationMenuItemLevel.Top);
        await Assert.That(item).IsAssignableTo<RibbonMenuItem>();
    }

    /// <summary>Verifies the containers: the application items, the separators and the galleries are their own, anything else is wrapped in an application menu item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemsGetApplicationContainers()
    {
        var item = Prepare(new RibbonApplicationMenuItem { Header = Header });
        _ = item.Items.Add(new RibbonApplicationMenuItem { Header = "a" });
        _ = item.Items.Add(new RibbonSeparator());
        _ = item.Items.Add(new RibbonGallery());
        _ = item.Items.Add(Plain);
        _ = item.Items.Add(new RibbonApplicationSplitMenuItem());
        _ = item.Items.Add(new RibbonMenuItem());
        item.Measure(new(Area, Area));
        var generator = item.ItemContainerGenerator;
        var containers = new List<DependencyObject?>();
        for (var i = 0; i < item.Items.Count; i++)
        {
            containers.Add(generator.ContainerFromIndex(i));
        }

        var wrapped = (RibbonApplicationMenuItem)containers[PlainIndex]!;
        var wrappedMenuItem = (RibbonApplicationMenuItem)containers[MenuItemIndex]!;

        await Assert.That(containers[0]).IsTypeOf<RibbonApplicationMenuItem>();
        await Assert.That(containers[1]).IsTypeOf<RibbonSeparator>();
        await Assert.That(containers[GalleryIndex]).IsTypeOf<RibbonGallery>();
        await Assert.That(wrapped.Header).IsEqualTo(Plain);
        await Assert.That(containers[SplitIndex]).IsTypeOf<RibbonApplicationSplitMenuItem>();
        await Assert.That(wrappedMenuItem).IsNotSameReferenceAs(item.Items[MenuItemIndex]);
        await Assert.That(item.HasGallery).IsTrue();
    }

    /// <summary>Verifies the level of an item follows its nesting: the items of a top level item are in the middle, theirs are below.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LevelsFollowTheNesting()
    {
        var top = Prepare(new RibbonApplicationMenuItem { Header = Header });
        var middle = new RibbonApplicationMenuItem { Header = "a" };
        var split = new RibbonApplicationSplitMenuItem { Header = "b" };
        var sub = new RibbonApplicationMenuItem { Header = "c" };
        var subSplit = new RibbonApplicationSplitMenuItem { Header = "d" };
        _ = middle.Items.Add(sub);
        _ = middle.Items.Add(subSplit);
        _ = top.Items.Add(middle);
        _ = top.Items.Add(split);
        _ = top.Items.Add(Plain);
        top.Measure(new(Area, Area));
        middle.Measure(new(Area, Area));
        _ = middle.ItemContainerGenerator.ContainerFromIndex(1);
        var wrapped = (RibbonApplicationMenuItem)top.ItemContainerGenerator.ContainerFromIndex(WrappedIndex)!;

        await Assert.That(top.Level).IsEqualTo(RibbonApplicationMenuItemLevel.Top);
        await Assert.That(middle.Level).IsEqualTo(RibbonApplicationMenuItemLevel.Middle);
        await Assert.That(split.Level).IsEqualTo(RibbonApplicationMenuItemLevel.Middle);
        await Assert.That(wrapped.Level).IsEqualTo(RibbonApplicationMenuItemLevel.Middle);
        await Assert.That(sub.Level).IsEqualTo(RibbonApplicationMenuItemLevel.Sub);
        await Assert.That(subSplit.Level).IsEqualTo(RibbonApplicationMenuItemLevel.Sub);
    }

    /// <summary>Verifies the style of the items applies to the application menu items, not to the separators, the galleries and the split items.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemContainerStyleAppliesToApplicationMenuItemsOnly()
    {
        var owner = new RibbonApplicationMenuItem();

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
        FrameworkElementFactoryTypeRegistry.Register(typeof(RibbonSeparator));
        FrameworkElementFactoryTypeRegistry.Register(typeof(RibbonMenuItem));
        var accepting = new RibbonApplicationMenuItem { UsesItemContainerTemplate = true, ItemContainerTemplateSelector = new FixedSelector(typeof(RibbonSeparator)) };
        _ = accepting.Items.Add(Plain);
        var container = accepting.ItemContainerGenerator.ContainerFromIndex(0);
        var messages = new List<string>();
        foreach (var rejectedType in new[] { typeof(Button), typeof(RibbonMenuItem) })
        {
            var rejecting = new RibbonApplicationMenuItem { UsesItemContainerTemplate = true, ItemContainerTemplateSelector = new FixedSelector(rejectedType) };
            _ = rejecting.Items.Add(Plain);
            try
            {
                _ = rejecting.ItemContainerGenerator.ContainerFromIndex(0);
            }
            catch (InvalidOperationException exception)
            {
                messages.Add(exception.Message);
            }
        }

        await Assert.That(container).IsTypeOf<RibbonSeparator>();
        await Assert.That(messages.Count).IsEqualTo(RejectedTypes);
        await Assert.That(messages[0]).Contains(nameof(RibbonApplicationMenuItem));
        await Assert.That(messages[0]).Contains(nameof(RibbonApplicationSplitMenuItem));
    }

    /// <summary>Verifies the default style: a transparent item with the brushes of its states from its ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleIsTheOneOfTheTheme()
    {
        var ribbon = new WpfRibbon { MouseOverBackground = Brushes.Orange, CheckedBorderBrush = Brushes.Brown };
        var item = Prepare(new RibbonApplicationMenuItem { Header = Header });
        SetRibbon(item, ribbon);

        await Assert.That(item.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(item.BorderBrush).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(item.BorderThickness).IsEqualTo(UnitMargin);
        await Assert.That(item.FocusVisualStyle).IsNull();
        await Assert.That(item.Padding).IsEqualTo(ItemPadding);
        await Assert.That(item.MouseOverBackground).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(item.CheckedBorderBrush).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(ToolTipService.GetInitialShowDelay(item)).IsEqualTo(ShowDelay);
    }

    /// <summary>Verifies the template of the first level has a border as its root, three columns, the large image, and a popup that is placed relative to its target.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TopLevelTemplateHasABorderAsRoot()
    {
        var item = Prepare(new RibbonApplicationMenuItem { Header = Header });
        var border = Find<Border>(item, BorderName);
        var grid = (Grid)border.Child!;
        var image = Find<Image>(item, ImageName);
        var checkBorder = Find<Border>(item, CheckMarkBorderName);
        var arrow = Find<System.Windows.Shapes.Path>(item, ArrowName);
        var popup = Find<Popup>(item, PopupName);
        var presenter = FindPresenter(grid);

        await Assert.That(VisualTreeHelper.GetParent(border)).IsSameReferenceAs(item);
        await Assert.That(item.Template!.FindName(MainGridName, item)).IsNull();
        await Assert.That(grid.ColumnDefinitions.Count).IsEqualTo(ColumnCount);
        await Assert.That(grid.ColumnDefinitions[0].Width).IsEqualTo(GridLength.Auto);
        await Assert.That(grid.ColumnDefinitions[0].SharedSizeGroup).IsEqualTo("MenuItemIconColumnGroup");
        await Assert.That(grid.ColumnDefinitions[1].MinWidth).IsEqualTo(HeaderMinWidth);
        await Assert.That(grid.ColumnDefinitions[ArrowColumn].Width).IsEqualTo(ArrowLength);
        await Assert.That((image.Width, image.Height, image.Margin)).IsEqualTo((LargeImage, LargeImage, LargeMargin));
        await Assert.That((checkBorder.Width, checkBorder.Height)).IsEqualTo((LargeCheckMark, LargeCheckMark));
        await Assert.That(checkBorder.Visibility).IsEqualTo(Visibility.Hidden);
        await Assert.That(Grid.GetColumn(arrow)).IsEqualTo(ArrowColumn);
        await Assert.That(Grid.GetColumn(presenter)).IsEqualTo(1);
        await Assert.That(popup.Placement).IsEqualTo(PlacementMode.Relative);
        await Assert.That(item.Template.FindName("InnerOverlayRect", item)).IsNull();
        await Assert.That(border.CornerRadius).IsEqualTo(Corner);
    }

    /// <summary>Verifies the template of the second level has a grid as its root, a column of images of a fixed width, and a popup with a custom placement.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MiddleLevelTemplateHasAGridAsRoot()
    {
        var item = new RibbonApplicationMenuItem { Header = Header };
        SetLevel(item, RibbonApplicationMenuItemLevel.Middle);
        _ = Prepare(item);
        var main = Find<Grid>(item, MainGridName);
        var grid = (Grid)Find<Border>(item, BorderName).Child!;
        var image = Find<Image>(item, ImageName);
        var popup = Find<Popup>(item, PopupName);

        await Assert.That(VisualTreeHelper.GetParent(main)).IsSameReferenceAs(item);
        await Assert.That(grid.ColumnDefinitions.Count).IsEqualTo(ColumnCount);
        await Assert.That(grid.ColumnDefinitions[0].Width).IsEqualTo(HeaderLength);
        await Assert.That((image.Width, image.Margin)).IsEqualTo((LargeImage, LargeMargin));
        await Assert.That(popup.Placement).IsEqualTo(PlacementMode.Custom);
        await Assert.That(popup.VerticalOffset).IsEqualTo(PopupOffset);
        await Assert.That(item.Template!.FindName("InnerOverlayRect", item)).IsNotNull();
    }

    /// <summary>Verifies the template of the third level has five columns, the small image and its arrow in the last column.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SubLevelTemplateHasSmallParts()
    {
        var item = new RibbonApplicationMenuItem { Header = Header };
        SetLevel(item, RibbonApplicationMenuItemLevel.Sub);
        _ = Prepare(item);
        var grid = (Grid)Find<Border>(item, BorderName).Child!;
        var image = Find<Image>(item, ImageName);
        var checkBorder = Find<Border>(item, CheckMarkBorderName);
        var arrow = Find<System.Windows.Shapes.Path>(item, ArrowName);
        var presenter = FindPresenter(grid);

        await Assert.That(grid.ColumnDefinitions.Count).IsEqualTo(SubColumnCount);
        await Assert.That(grid.ColumnDefinitions[0].MinWidth).IsEqualTo(SubIconMinWidth);
        await Assert.That(grid.ColumnDefinitions[1].Width).IsEqualTo(SpacingLength);
        await Assert.That((image.Width, image.Height, image.Margin)).IsEqualTo((SmallImage, SmallImage, UnitMargin));
        await Assert.That((checkBorder.Width, checkBorder.Height)).IsEqualTo((SmallCheckMark, SmallCheckMark));
        await Assert.That(Grid.GetColumn(presenter)).IsEqualTo(SubHeaderColumn);
        await Assert.That(Grid.GetColumn(arrow)).IsEqualTo(SubColumnCount);
        await Assert.That(arrow.Margin).IsEqualTo(SubArrowMargin);
    }

    /// <summary>Verifies the template follows a change of the level of the item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateFollowsTheLevel()
    {
        var item = Prepare(new RibbonApplicationMenuItem { Header = Header });
        var top = item.Template;

        SetLevel(item, RibbonApplicationMenuItemLevel.Sub);
        _ = item.ApplyTemplate();
        var sub = item.Template;
        SetLevel(item, RibbonApplicationMenuItemLevel.Middle);
        _ = item.ApplyTemplate();
        var middle = item.Template;

        await Assert.That(sub).IsNotSameReferenceAs(top);
        await Assert.That(middle).IsNotSameReferenceAs(top);
        await Assert.That(middle).IsNotSameReferenceAs(sub);
    }

    /// <summary>Verifies the header, the image and the padding are shown by the template.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateShowsTheHeaderAndTheImage()
    {
        var source = new DrawingImage();
        var item = Prepare(new RibbonApplicationMenuItem { Header = Header, ImageSource = source });
        var border = Find<Border>(item, BorderName);
        var presenter = FindPresenter((Grid)border.Child!);
        var image = Find<Image>(item, ImageName);

        await Assert.That(presenter.Content).IsEqualTo(Header);
        await Assert.That(presenter.Margin).IsEqualTo(item.Padding);
        await Assert.That(presenter.RecognizesAccessKey).IsTrue();
        await Assert.That(image.Source).IsSameReferenceAs(source);
    }

    /// <summary>Verifies the image collapses without a source, the arrow shows with items, and a checked item shows its check mark.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ImageArrowAndCheckMarkFollowTheItem()
    {
        var item = Prepare(new RibbonApplicationMenuItem { Header = Header });
        var image = Find<Image>(item, ImageName);
        var arrow = Find<System.Windows.Shapes.Path>(item, ArrowName);
        var checkBorder = Find<Border>(item, CheckMarkBorderName);
        var mark = Find<System.Windows.Shapes.Path>(item, CheckMarkName);
        var empty = (image.Visibility, arrow.Visibility);

        item.ImageSource = new DrawingImage();
        _ = item.Items.Add(new RibbonApplicationMenuItem());
        var populated = (image.Visibility, arrow.Visibility);
        item.IsCheckable = true;
        var checkable = arrow.Visibility;
        item.IsChecked = true;
        var isChecked = (image.Visibility, checkBorder.Visibility, mark.Visibility);

        await Assert.That(empty).IsEqualTo((Visibility.Collapsed, Visibility.Collapsed));
        await Assert.That(populated).IsEqualTo((Visibility.Visible, Visibility.Visible));
        await Assert.That(checkable).IsEqualTo(Visibility.Hidden);
        await Assert.That(isChecked).IsEqualTo((Visibility.Hidden, Visibility.Visible, Visibility.Visible));
    }

    /// <summary>Verifies a highlighted and a pressed item take the colors of the ribbon for their border, and a disabled item dims its parts and its text.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StatesChangeTheColors()
    {
        var item = Prepare(new RibbonApplicationMenuItem { Header = Header, ImageSource = new DrawingImage() });
        item.MouseOverBackground = Brushes.Orange;
        item.MouseOverBorderBrush = Brushes.Red;
        item.PressedBackground = Brushes.Green;
        item.PressedBorderBrush = Brushes.Blue;
        _ = item.Items.Add(new RibbonApplicationMenuItem());
        var border = Find<Border>(item, BorderName);
        var image = Find<Image>(item, ImageName);
        var arrow = Find<System.Windows.Shapes.Path>(item, ArrowName);

        SetHighlighted(item, true);
        var highlighted = (border.Background, border.BorderBrush);
        SetPressed(item, true);
        var pressed = (border.Background, border.BorderBrush);
        item.IsEnabled = false;
        var disabled = (image.Opacity, arrow.Opacity, ((SolidColorBrush)TextElement.GetForeground(border)).Color);

        await Assert.That(highlighted.Background).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(highlighted.BorderBrush).IsSameReferenceAs(Brushes.Red);
        await Assert.That(pressed.Background).IsSameReferenceAs(Brushes.Green);
        await Assert.That(pressed.BorderBrush).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(disabled).IsEqualTo((DisabledOpacity, DisabledOpacity, Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E)));
    }

    /// <summary>Verifies the foreground of the text of the second level is set on its grid, not on its border.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisabledForegroundIsOnTheGridOfLowerLevels()
    {
        var item = new RibbonApplicationMenuItem { Header = Header };
        SetLevel(item, RibbonApplicationMenuItemLevel.Middle);
        _ = Prepare(item);
        var main = Find<Grid>(item, MainGridName);

        item.IsEnabled = false;

        await Assert.That(((SolidColorBrush)TextElement.GetForeground(main)).Color).IsEqualTo(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));
    }

    /// <summary>Verifies the top level item that opens a submenu waits an additional time before it closes it, and the other items do not.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OnlyTopLevelItemsWithSubmenusDelayTheClosing()
    {
        var top = new RibbonApplicationMenuItem { Header = Header };
        var withoutItems = CloseBufferOf(top);
        _ = top.Items.Add(new RibbonApplicationMenuItem());
        var withItems = CloseBufferOf(top);
        var middle = new RibbonApplicationMenuItem { Header = Header };
        SetLevel(middle, RibbonApplicationMenuItemLevel.Middle);
        _ = middle.Items.Add(new RibbonApplicationMenuItem());

        await Assert.That(withoutItems).IsEqualTo(0);
        await Assert.That(withItems).IsEqualTo(CloseBuffer);
        await Assert.That(CloseBufferOf(middle)).IsEqualTo(0);
    }

    /// <summary>Verifies the key tip is placed at the left edge of the item, and only for the key tip of the item itself.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipIsAtTheLeftEdge()
    {
        var item = Prepare(new RibbonApplicationMenuItem { Header = Header });
        var own = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = item };
        item.RaiseEvent(own);
        var foreign = new ActivatingKeyTipEventArgs { RoutedEvent = KeyTipService.ActivatingKeyTipEvent, Source = Find<Image>(item, ImageName) };
        var before = (foreign.KeyTipHorizontalPlacement, foreign.KeyTipHorizontalOffset);
        item.RaiseEvent(foreign);

        await Assert.That(own.KeyTipHorizontalPlacement).IsEqualTo(KeyTipHorizontalPlacement.KeyTipLeftAtTargetLeft);
        await Assert.That(own.KeyTipVerticalPlacement).IsEqualTo(KeyTipVerticalPlacement.KeyTipTopAtTargetCenter);
        await Assert.That(own.KeyTipHorizontalOffset).IsEqualTo(KeyTipOffset);
        await Assert.That(own.KeyTipVerticalOffset).IsEqualTo(0);
        await Assert.That((foreign.KeyTipHorizontalPlacement, foreign.KeyTipHorizontalOffset)).IsEqualTo(before);
    }

    /// <summary>Verifies the item has the peer of a menu item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemCreatesItsPeer()
    {
        var item = new RibbonApplicationMenuItem();

        await Assert.That(System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(item)).IsTypeOf<System.Windows.Automation.Peers.RibbonMenuItemAutomationPeer>();
    }

    /// <summary>Makes an item part of a ribbon.</summary>
    /// <param name="element">The item.</param>
    /// <param name="ribbon">The ribbon.</param>
    private static void SetRibbon(DependencyObject element, WpfRibbon ribbon) =>
        _ = typeof(RibbonControlService).GetMethod(nameof(SetRibbon), BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [element, ribbon]);
}
