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
using System.Windows.Shapes;
using Microsoft.Windows.Themes;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the menu item of the ribbon: its properties, container generation, default style and template.</summary>
[NotInParallel]
public sealed class RibbonMenuItemTests
{
    /// <summary>A header.</summary>
    private const string Header = "Paste";

    /// <summary>A key tip.</summary>
    private const string KeyTip = "V";

    /// <summary>The title of a tooltip.</summary>
    private const string ToolTipTitle = "Paste (Ctrl+V)";

    /// <summary>The name of the border around the item.</summary>
    private const string BorderName = "Border";

    /// <summary>The name of the check mark.</summary>
    private const string CheckMarkName = "CheckMark";

    /// <summary>The name of the border around the check mark.</summary>
    private const string CheckMarkBorderName = "CheckMarkBorder";

    /// <summary>The name of the image.</summary>
    private const string ImageName = "Image";

    /// <summary>The name of the arrow of a submenu.</summary>
    private const string ArrowName = "Arrow";

    /// <summary>The name of the grid that holds the whole item.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the border that holds the thumb that resizes the drop down.</summary>
    private const string ResizeControlName = "ResizeControl";

    /// <summary>The name of the grid that lightens the side bar.</summary>
    private const string SideBarOverlayName = "SideBarOverlay";

    /// <summary>The initial delay of the tooltip of a ribbon control.</summary>
    private const int ShowDelay = 900;

    /// <summary>The padding of the header.</summary>
    private const double HeaderPadding = 3;

    /// <summary>The padding above and below the header.</summary>
    private const double HeaderPaddingVertical = 2;

    /// <summary>The margin of the presenter of the items.</summary>
    private const double PresenterMargin = 2;

    /// <summary>An item that is not its own container.</summary>
    private const string Plain = "plain";

    /// <summary>The opacity of the parts of a disabled item.</summary>
    private const double DisabledOpacity = 0.5;

    /// <summary>The index of the gallery among the items of the tests of the containers.</summary>
    private const int GalleryIndex = 2;

    /// <summary>The number of items of the submenu in the tests of the containers.</summary>
    private const int ItemCount = 3;

    /// <summary>The side of the area an item is laid out in.</summary>
    private const double Area = 400;

    /// <summary>Verifies the item shares the properties of the ribbon control service and the key tip service, and its defaults.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertiesAreTheServiceProperties()
    {
        var item = new RibbonMenuItem { KeyTip = KeyTip, ToolTipTitle = ToolTipTitle };

        await Assert.That(RibbonMenuItem.KeyTipProperty).IsSameReferenceAs(KeyTipService.KeyTipProperty);
        await Assert.That(RibbonMenuItem.ToolTipTitleProperty).IsSameReferenceAs(RibbonControlService.ToolTipTitleProperty);
        await Assert.That(RibbonMenuItem.MouseOverBackgroundProperty).IsSameReferenceAs(RibbonControlService.MouseOverBackgroundProperty);
        await Assert.That(RibbonMenuItem.CheckedBorderBrushProperty).IsSameReferenceAs(RibbonControlService.CheckedBorderBrushProperty);
        await Assert.That(RibbonMenuItem.QuickAccessToolBarIdProperty).IsSameReferenceAs(RibbonControlService.QuickAccessToolBarIdProperty);
        await Assert.That(RibbonMenuItem.CanUserResizeVerticallyProperty).IsSameReferenceAs(RibbonMenuButton.CanUserResizeVerticallyProperty);
        await Assert.That(RibbonMenuItem.DropDownHeightProperty).IsSameReferenceAs(RibbonMenuButton.DropDownHeightProperty);
        await Assert.That(RibbonMenuItem.HasGalleryProperty).IsSameReferenceAs(RibbonMenuButton.HasGalleryProperty);
        await Assert.That(KeyTipService.GetKeyTip(item)).IsEqualTo(KeyTip);
        await Assert.That(RibbonControlService.GetToolTipTitle(item)).IsEqualTo(ToolTipTitle);
        await Assert.That(item.CanAddToQuickAccessToolBarDirectly).IsTrue();
        await Assert.That(item.HasGallery).IsFalse();
        await Assert.That(item.IsDropDownPositionedLeft).IsFalse();
        await Assert.That(item.CanUserResizeHorizontally).IsFalse();
        await Assert.That(item.CanUserResizeVertically).IsFalse();
        await Assert.That(double.IsNaN(item.DropDownHeight)).IsTrue();
        await Assert.That(item.Ribbon).IsNull();
    }

    /// <summary>Verifies the image of the item in the quick access toolbar is the image of the item until it is set.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task QuickAccessToolBarImageFollowsTheImage()
    {
        var image = new DrawingImage();
        var toolBarImage = new DrawingImage();
        var item = new RibbonMenuItem { ImageSource = image };

        var followed = item.QuickAccessToolBarImageSource;
        item.QuickAccessToolBarImageSource = toolBarImage;
        var own = item.QuickAccessToolBarImageSource;
        item.ClearValue(RibbonMenuItem.QuickAccessToolBarImageSourceProperty);
        var cleared = item.QuickAccessToolBarImageSource;

        await Assert.That(followed).IsSameReferenceAs(image);
        await Assert.That(own).IsSameReferenceAs(toolBarImage);
        await Assert.That(cleared).IsSameReferenceAs(image);
    }

    /// <summary>Verifies the default style takes the brushes of its states from the ribbon, and has the colors and the padding of the theme.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultStyleIsTheOneOfTheTheme()
    {
        var ribbon = new WpfRibbon { MouseOverBackground = Brushes.Orange, PressedBorderBrush = Brushes.Brown, CheckedBackground = Brushes.Green };
        var item = Prepare(new RibbonMenuItem());

        SetRibbon(item, ribbon);

        await Assert.That(item.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(item.BorderBrush).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(item.BorderThickness.Left).IsEqualTo(1);
        await Assert.That((item.Padding.Left, item.Padding.Top, item.Padding.Right, item.Padding.Bottom)).IsEqualTo((HeaderPadding, HeaderPaddingVertical, HeaderPadding, HeaderPaddingVertical));
        await Assert.That(item.FocusVisualStyle).IsNull();
        await Assert.That(item.MouseOverBackground).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(item.PressedBorderBrush).IsSameReferenceAs(Brushes.Brown);
        await Assert.That(item.CheckedBackground).IsSameReferenceAs(Brushes.Green);
        await Assert.That(ToolTipService.GetInitialShowDelay(item)).IsEqualTo(ShowDelay);
    }

    /// <summary>Verifies the template has the parts the item looks for, and the popup is the popup of the submenu.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateHasTheNamedParts()
    {
        var item = Prepare(new RibbonMenuItem { Header = Header });
        var popup = Find<Popup>(item, "PART_Popup");
        var scrollViewer = Find<ScrollViewer>(item, "PART_SubMenuScrollViewer");
        var thumb = Find<Thumb>(item, "PART_ResizeThumb");
        var sideBar = Find<Border>(item, "PART_SideBarBorder");
        var presenter = Find<ItemsPresenter>(item, nameof(ItemsPresenter));
        var shadow = Find<SystemDropShadowChrome>(item, "Shadow");

        await Assert.That(popup.AllowsTransparency).IsTrue();
        await Assert.That(popup.Placement).IsEqualTo(PlacementMode.Custom);
        await Assert.That(popup.VerticalOffset).IsEqualTo(-1);
        await Assert.That(popup.Focusable).IsFalse();
        await Assert.That(popup.Child).IsSameReferenceAs(shadow);
        await Assert.That(KeyTipService.GetIsKeyTipScope(shadow)).IsTrue();
        await Assert.That(scrollViewer).IsNotNull();
        await Assert.That(thumb).IsNotNull();
        await Assert.That((sideBar.BorderThickness.Left, sideBar.BorderThickness.Right)).IsEqualTo((0.0, 1.0));
        await Assert.That(presenter.Margin.Left).IsEqualTo(PresenterMargin);
        await Assert.That(Internal<UIElement>(item, "SideBarBorder")).IsSameReferenceAs(sideBar);
    }

    /// <summary>Verifies the item shows its image, the check mark of a checked item in place of the image, and the arrow of an item with a submenu.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ImageCheckMarkAndArrowFollowTheState()
    {
        var item = Prepare(new RibbonMenuItem { Header = Header, ImageSource = new DrawingImage() });
        var image = Find<Image>(item, ImageName);
        var checkMark = Find<System.Windows.Shapes.Path>(item, CheckMarkName);
        var checkMarkBorder = Find<Border>(item, CheckMarkBorderName);
        var arrow = Find<System.Windows.Shapes.Path>(item, ArrowName);
        var initial = (image.Visibility, checkMark.Visibility, checkMarkBorder.Visibility, arrow.Visibility);

        item.IsChecked = true;
        var checkedState = (image.Visibility, checkMark.Visibility, checkMarkBorder.Visibility);
        item.IsChecked = false;
        _ = item.Items.Add(new RibbonMenuItem());
        var withItems = arrow.Visibility;
        item.IsCheckable = true;
        var checkable = arrow.Visibility;
        item.ClearValue(RibbonMenuItem.ImageSourceProperty);
        var withoutImage = image.Visibility;

        await Assert.That(initial).IsEqualTo((Visibility.Visible, Visibility.Hidden, Visibility.Hidden, Visibility.Collapsed));
        await Assert.That(checkedState).IsEqualTo((Visibility.Hidden, Visibility.Visible, Visibility.Visible));
        await Assert.That(withItems).IsEqualTo(Visibility.Visible);
        await Assert.That(checkable).IsEqualTo(Visibility.Hidden);
        await Assert.That(withoutImage).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>Verifies a disabled item dims its image, check mark and arrow, and draws its text in gray.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisabledItemIsDimmed()
    {
        var item = Prepare(new RibbonMenuItem { Header = Header, IsEnabled = false });
        var image = Find<Image>(item, ImageName);
        var arrow = Find<System.Windows.Shapes.Path>(item, ArrowName);
        var checkMarkBorder = Find<Border>(item, CheckMarkBorderName);
        var main = Find<Grid>(item, MainGridName);

        var disabled = (image.Opacity, arrow.Opacity, checkMarkBorder.Opacity, TextElement.GetForeground(main));
        item.IsEnabled = true;

        await Assert.That(disabled.Item1).IsEqualTo(DisabledOpacity);
        await Assert.That(disabled.Item2).IsEqualTo(DisabledOpacity);
        await Assert.That(disabled.Item3).IsEqualTo(DisabledOpacity);
        await Assert.That(((SolidColorBrush)disabled.Item4).Color).IsEqualTo(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));
        await Assert.That(image.Opacity).IsEqualTo(1.0);
    }

    /// <summary>Verifies a highlighted item takes the brushes of the mouse over state and a pressed item those of the pressed state, and the side bar loses its colors.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HighlightedAndPressedItemsTakeTheirBrushes()
    {
        var item = Prepare(new RibbonMenuItem { Header = Header, MouseOverBackground = Brushes.Orange, MouseOverBorderBrush = Brushes.Red });
        item.PressedBackground = Brushes.Green;
        item.PressedBorderBrush = Brushes.Blue;
        var border = Find<Border>(item, BorderName);
        var sideBar = Find<Border>(item, "PART_SideBarBorder");
        var overlay = Find<Grid>(item, SideBarOverlayName);
        var initial = (border.Background, Overlay: overlay.Background is LinearGradientBrush);

        SetRibbonIsSelected(item, true);
        var highlighted = (item.IsHighlighted, Fill: border.Background, Edge: border.BorderBrush, SideBar: sideBar.Background, Overlay: overlay.Background);
        SetRibbonIsSelected(item, false);
        SetPressed(item, true);
        var pressed = (Fill: border.Background, Edge: border.BorderBrush, SideBar: sideBar.BorderBrush);

        await Assert.That(initial.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(initial.Overlay).IsTrue();
        await Assert.That(highlighted.IsHighlighted).IsTrue();
        await Assert.That(highlighted.Fill).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(highlighted.Edge).IsSameReferenceAs(Brushes.Red);
        await Assert.That(highlighted.SideBar).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(highlighted.Overlay).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(pressed.Fill).IsSameReferenceAs(Brushes.Green);
        await Assert.That(pressed.Edge).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(pressed.SideBar).IsSameReferenceAs(Brushes.Transparent);
    }

    /// <summary>Verifies the drop down resize control shows for a gallery that can be resized: with a thumb for both directions, or one for the height only.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ResizeControlShowsForAResizableGallery()
    {
        var item = Prepare(new RibbonMenuItem { Header = Header });
        _ = item.Items.Add(new RibbonGallery());
        item.Measure(new(Area, Area));
        var control = Find<Border>(item, ResizeControlName);
        var thumb = Find<Thumb>(item, "PART_ResizeThumb");
        var none = control.Visibility;
        var defaultStyle = thumb.Style;

        item.CanUserResizeVertically = true;
        var vertical = (control.Visibility, thumb.Style);
        item.CanUserResizeHorizontally = true;
        var both = (control.Visibility, thumb.Style);
        item.CanUserResizeVertically = false;
        var horizontalOnly = control.Visibility;

        await Assert.That(none).IsEqualTo(Visibility.Collapsed);
        await Assert.That(vertical.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(vertical.Style).IsNotSameReferenceAs(defaultStyle);
        await Assert.That(both.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(both.Style).IsSameReferenceAs(defaultStyle);
        await Assert.That(horizontalOnly).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>Verifies the containers: menu items, separators and galleries are their own, anything else is wrapped in a menu item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ItemsGetContainers()
    {
        var item = Prepare(new RibbonMenuItem { Header = Header });
        _ = item.Items.Add(new RibbonMenuItem { Header = "a" });
        _ = item.Items.Add(new RibbonSeparator());
        _ = item.Items.Add(new RibbonGallery());
        _ = item.Items.Add(Plain);
        item.Measure(new(Area, Area));
        var generator = item.ItemContainerGenerator;

        var types = new[] { generator.ContainerFromIndex(0), generator.ContainerFromIndex(1), generator.ContainerFromIndex(GalleryIndex), generator.ContainerFromIndex(ItemCount) };
        var wrapped = (RibbonMenuItem)types[ItemCount]!;

        await Assert.That(types[0]).IsTypeOf<RibbonMenuItem>();
        await Assert.That(types[1]).IsTypeOf<RibbonSeparator>();
        await Assert.That(types[GalleryIndex]).IsTypeOf<RibbonGallery>();
        await Assert.That(wrapped.Header).IsEqualTo(Plain);
        await Assert.That(item.HasGallery).IsTrue();
    }

    /// <summary>Verifies the item has a gallery while one of its containers is a gallery, and the properties of the drop down need one once the containers are generated.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GalleryContainersSetHasGallery()
    {
        var item = Prepare(new RibbonMenuItem { Header = Header, CanUserResizeVertically = true, DropDownHeight = Area });
        var gallery = new RibbonGallery();
        _ = item.Items.Add(gallery);
        item.Measure(new(Area, Area));
        var withGallery = (item.HasGallery, item.CanUserResizeVertically, item.DropDownHeight);

        item.Items.Remove(gallery);
        item.Measure(new(Area, Area));
        var without = (item.HasGallery, item.CanUserResizeVertically, double.IsNaN(item.DropDownHeight));

        await Assert.That(withGallery).IsEqualTo((true, true, Area));
        await Assert.That(without).IsEqualTo((false, false, true));
    }

    /// <summary>Verifies a container that is not a menu item, a separator or a gallery is refused, when the item takes its containers from templates.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ContainerTemplateMustProduceARibbonContainer()
    {
        FrameworkElementFactoryTypeRegistry.Register(typeof(Button));
        FrameworkElementFactoryTypeRegistry.Register(typeof(RibbonSeparator));
        var accepting = new RibbonMenuItem { UsesItemContainerTemplate = true, ItemContainerTemplateSelector = new FixedSelector(typeof(RibbonSeparator)) };
        _ = accepting.Items.Add(Plain);
        var container = accepting.ItemContainerGenerator.ContainerFromIndex(0);
        var rejecting = new RibbonMenuItem { UsesItemContainerTemplate = true, ItemContainerTemplateSelector = new FixedSelector(typeof(Button)) };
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

        await Assert.That(container).IsTypeOf<RibbonSeparator>();
        await Assert.That(message).Contains(nameof(RibbonMenuItem));
    }

    /// <summary>Verifies a separator in the items gets the style of separators of the menu.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SeparatorsGetTheMenuSeparatorStyle()
    {
        var item = Prepare(new RibbonMenuItem { Header = Header });
        var separator = new RibbonSeparator();
        _ = item.Items.Add(separator);
        item.Measure(new(Area, Area));

        await Assert.That(Internal<object>(separator, "DefaultStyleKeyInternal")).IsEqualTo(MenuItem.SeparatorStyleKey);
        await Assert.That(separator.Focusable).IsFalse();
    }

    /// <summary>Verifies the role of the item is kept by the menu item from its items control and its items, as upstream does.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RoleDependsOnTheItemsControlAndTheItems()
    {
        var menu = new Menu();
        var leaf = new RibbonMenuItem();
        var header = new RibbonMenuItem { Header = Header };
        _ = header.Items.Add(new RibbonMenuItem());
        _ = menu.Items.Add(leaf);
        _ = menu.Items.Add(header);
        menu.Measure(new(Area, Area));
        var button = Prepare(new RibbonMenuButton());
        _ = button.Items.Add(new RibbonMenuItem());
        _ = button.Items.Add(new RibbonMenuItem { Items = { new RibbonMenuItem() } });
        button.Measure(new(Area, Area));
        var parent = Prepare(new RibbonMenuItem());
        _ = parent.Items.Add(new RibbonMenuItem());
        _ = parent.Items.Add(new RibbonMenuItem { Items = { new RibbonMenuItem() } });
        parent.Measure(new(Area, Area));
        var inContextMenu = new RibbonMenuItem();
        var contextMenu = new RibbonContextMenu();
        _ = contextMenu.Items.Add(inContextMenu);
        contextMenu.Measure(new(Area, Area));
        var checkable = new RibbonMenuItem { IsCheckable = true, Items = { new RibbonMenuItem() } };
        _ = menu.Items.Add(checkable);
        menu.Measure(new(Area, Area));

        await Assert.That(Role(leaf)).IsEqualTo(MenuItemRole.TopLevelItem);
        await Assert.That(Role(header)).IsEqualTo(MenuItemRole.TopLevelHeader);
        await Assert.That(Role((RibbonMenuItem)parent.ItemContainerGenerator.ContainerFromIndex(0)!)).IsEqualTo(MenuItemRole.SubmenuItem);
        await Assert.That(Role((RibbonMenuItem)parent.ItemContainerGenerator.ContainerFromIndex(1)!)).IsEqualTo(MenuItemRole.SubmenuHeader);
        await Assert.That(Role((RibbonMenuItem)button.ItemContainerGenerator.ContainerFromIndex(0)!)).IsEqualTo(MenuItemRole.TopLevelItem);
        await Assert.That(Role((RibbonMenuItem)button.ItemContainerGenerator.ContainerFromIndex(1)!)).IsEqualTo(MenuItemRole.TopLevelHeader);
        await Assert.That(Role(inContextMenu)).IsEqualTo(MenuItemRole.SubmenuItem);
        await Assert.That(Role(checkable)).IsEqualTo(MenuItemRole.TopLevelItem);
    }

    /// <summary>Reads an internal property of an item.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="item">The item.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    private static T Internal<T>(object item, string name) => (T)item.GetType().GetProperty(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(item)!;

    /// <summary>Selects an item the way a focus or the mouse does.</summary>
    /// <param name="item">The item.</param>
    /// <param name="value">Whether it is selected.</param>
    private static void SetRibbonIsSelected(RibbonMenuItem item, bool value) =>
        typeof(RibbonMenuItem).GetProperty("RibbonIsSelected", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(item, value);

    /// <summary>Gets the role of an item.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The role.</returns>
    private static MenuItemRole Role(RibbonMenuItem item) => item.Role;

    /// <summary>Makes an item part of a ribbon.</summary>
    /// <param name="element">The item.</param>
    /// <param name="ribbon">The ribbon.</param>
    private static void SetRibbon(DependencyObject element, WpfRibbon ribbon) =>
        _ = typeof(RibbonControlService).GetMethod(nameof(SetRibbon), BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [element, ribbon]);

    /// <summary>Makes an item pressed the way the mouse does.</summary>
    /// <param name="item">The item.</param>
    /// <param name="value">Whether it is pressed.</param>
    private static void SetPressed(RibbonMenuItem item, bool value) =>
        typeof(MenuItem).GetProperty(nameof(MenuItem.IsPressed))!.GetSetMethod(true)!.Invoke(item, [value]);

    /// <summary>Gives a menu item or button its default style and builds the visual tree of its template.</summary>
    /// <typeparam name="T">The type of the menu item or menu button.</typeparam>
    /// <param name="control">The menu item or menu button.</param>
    /// <returns>The same control, with its template applied.</returns>
    private static T Prepare<T>(T control)
        where T : Control
    {
        control.UpdateDefaultStyle();
        _ = control.ApplyTemplate();
        return control;
    }

    /// <summary>Finds a part of the template of an item.</summary>
    /// <typeparam name="T">The type of the part.</typeparam>
    /// <param name="item">The item.</param>
    /// <param name="name">The name of the part.</param>
    /// <returns>The part.</returns>
    private static T Find<T>(RibbonMenuItem item, string name)
        where T : FrameworkElement => (T)item.Template!.FindName(name, item)!;

    /// <summary>Selects a template with a root of one type for every item.</summary>
    /// <param name="rootType">The type of the root.</param>
    private sealed class FixedSelector(Type rootType) : ItemContainerTemplateSelector
    {
        /// <inheritdoc/>
        public override DataTemplate SelectTemplate(object item, ItemsControl parentItemsControl)
        {
            var template = new DataTemplate { VisualTree = new(rootType) };
            template.Seal();
            return template;
        }
    }
}
