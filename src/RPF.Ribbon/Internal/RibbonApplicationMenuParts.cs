// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>
/// Builds the parts the templates of the application menu items and the application split menu items have in common: the image, the check mark,
/// the popup of the submenu, and the triggers of the drop down. WPF reads these from its theme dictionary.
/// </summary>
internal static class RibbonApplicationMenuParts
{
    /// <summary>The name of the border around the popup, which shows the colors of the ribbon.</summary>
    internal const string PopupBorderName = "PopupBorder";

    /// <summary>The name of the border over the popup border, which lightens it.</summary>
    internal const string PopupOverlayBorderName = "PopupOverlayBorder";

    /// <summary>The name of the border around the popup of the items of the second and third level of a split item.</summary>
    internal const string MenuBorderName = "MenuBorder";

    /// <summary>The name of the image of the item.</summary>
    internal const string ImageName = "Image";

    /// <summary>The name of the border around the check mark.</summary>
    internal const string CheckMarkBorderName = "CheckMarkBorder";

    /// <summary>The name of the check mark.</summary>
    internal const string CheckMarkName = "CheckMark";

    /// <summary>The name of the chrome that draws the shadow of the popup.</summary>
    internal const string ShadowName = "Shadow";

    /// <summary>The name of the canvas that keeps the background in place behind scrolled items.</summary>
    internal const string BackgroundCanvasName = "BackgroundCanvas";

    /// <summary>The name of the border that holds the thumb that resizes the drop down.</summary>
    internal const string ResizeControlName = "ResizeControl";

    /// <summary>The name of the rectangle that repeats the outer border behind the items.</summary>
    internal const string OpaqueRectName = "OpaqueRect";

    /// <summary>The name of the rectangle that repeats the inner border behind the items.</summary>
    internal const string OverlayRectName = "OverlayRect";

    /// <summary>The name of the rectangle that lightens the popup behind the items.</summary>
    internal const string InnerOverlayRectName = "InnerOverlayRect";

    /// <summary>The name of the group the icon columns of the items of a menu share their width in.</summary>
    internal const string IconColumnGroup = "MenuItemIconColumnGroup";

    /// <summary>The radius of the corners.</summary>
    internal const double Corner = 2;

    /// <summary>The opacity of the parts of a disabled item.</summary>
    internal const double DisabledOpacity = 0.5;

    /// <summary>The width and height of the image of an item of the first and the second level.</summary>
    internal const double LargeImageSize = 32;

    /// <summary>The width and height of the image of an item of the third level.</summary>
    internal const double SmallImageSize = 16;

    /// <summary>The width and height of the border around the check mark of an item of the first and the second level.</summary>
    internal const double LargeCheckMarkBorderSize = 30;

    /// <summary>The width and height of the border around the check mark of an item of the third level.</summary>
    internal const double SmallCheckMarkBorderSize = 20;

    /// <summary>The width of the column of the images of an item of the second level.</summary>
    internal const double MiddleIconColumnWidth = 44;

    /// <summary>The smallest width of the header column of an item of the first level.</summary>
    internal const double TopHeaderColumnMinWidth = 44;

    /// <summary>The width of the column of the arrow of an item of the first and the second level.</summary>
    internal const double ArrowColumnWidth = 22;

    /// <summary>The smallest width of the column of the images of an item of the third level.</summary>
    internal const double SubIconColumnMinWidth = 24;

    /// <summary>The width of the spacing column of an item of the third level.</summary>
    internal const double SubSpacingColumnWidth = 4;

    /// <summary>The width of the column after the header of an item of the third level.</summary>
    internal const double SubTrailingColumnWidth = 37;

    /// <summary>The width of the column of the arrow of an item of the third level.</summary>
    internal const double SubArrowColumnWidth = 17;

    /// <summary>The data of the geometry of the check mark.</summary>
    private const string CheckMarkData = "M 0,5.1 L 1.7,5.2 L 3.4,7.1 L 8,0.4 L 9.2,0 L 3.3,10.8 Z";

    /// <summary>The data of the geometry of the check mark in high contrast.</summary>
    private const string HighContrastCheckMarkData = "M10,1.2L4.5,7.3 1.5,5 1.5,7.5 4.5,10 4.5,10 10,4Z";

    /// <summary>The data of the geometry of the arrow of a submenu.</summary>
    private const string ArrowData = "M 0,0 L 4,3.5 L 0,7 Z";

    /// <summary>The scale of the check mark of an item of the first and the second level.</summary>
    private const double CheckMarkScale = 1.5;

    /// <summary>The space the shadow takes on the right and below the popup.</summary>
    private const double ShadowSize = 5;

    /// <summary>The offset of the popup of an item that is not on the first level, which lets it cover the border of the item.</summary>
    private const double PopupVerticalOffset = -1;

    /// <summary>The key of the style a menu gives the scroll viewer around its items.</summary>
    private static readonly ComponentResourceKey MenuScrollViewerKey = new(typeof(FrameworkElement), "MenuScrollViewer");

    /// <summary>The brush that tints the border of the popup.</summary>
    private static readonly Brush BorderTint = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF));

    /// <summary>The brush that lightens the background of the popup.</summary>
    private static readonly Brush BackgroundTint = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xB8, 0xFF, 0xFF, 0xFF));

    /// <summary>The brush that lightens the items of the popup.</summary>
    private static readonly Brush PopupHighlight = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xF0, 0xFF, 0xFF, 0xFF));

    /// <summary>The color of the shadow of the popup.</summary>
    private static readonly Color ShadowColor = Color.FromArgb(0x71, 0x00, 0x00, 0x00);

    /// <summary>The scale of the check mark of an item of the first and the second level.</summary>
    private static readonly Transform CheckMarkTransform = CreateCheckMarkTransform();

    /// <summary>The margin of the image of an item of the first and the second level.</summary>
    private static readonly Thickness LargeImageMargin = new(6, 4, 6, 4);

    /// <summary>The margin of the image of an item of the third level.</summary>
    private static readonly Thickness SmallImageMargin = new(1);

    /// <summary>The margin of the check mark.</summary>
    private static readonly Thickness CheckMarkMargin = new(4, 0, 6, 0);

    /// <summary>The margin of the presenter of the items.</summary>
    private static readonly Thickness ItemsMargin = new(2);

    /// <summary>Gets the geometry of the check mark.</summary>
    internal static Geometry CheckMarkGeometry { get; } = CreateGeometry(CheckMarkData);

    /// <summary>Gets the geometry of the check mark in high contrast.</summary>
    internal static Geometry HighContrastCheckMarkGeometry { get; } = CreateGeometry(HighContrastCheckMarkData);

    /// <summary>Gets the geometry of the arrow that shows an item has a submenu.</summary>
    internal static Geometry ArrowGeometry { get; } = CreateGeometry(ArrowData);

    /// <summary>Gets the foreground of the text of a disabled item.</summary>
    internal static Brush DisabledForeground { get; } = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));

    /// <summary>Builds the image of an item.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="isLarge">True for the image of the first and the second level.</param>
    /// <returns>The image.</returns>
    internal static Image CreateImage(Control owner, NameScope names, bool isLarge)
    {
        var size = isLarge ? LargeImageSize : SmallImageSize;
        var image = TemplateTree.Named(names, ImageName, new Image
        {
            Margin = isLarge ? LargeImageMargin : SmallImageMargin,
            Width = size,
            Height = size,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
        TemplateTree.Bind(image, Image.SourceProperty, owner, RibbonMenuItem.ImageSourceProperty);
        return image;
    }

    /// <summary>Builds the border around the check mark, which is hidden until the item is checked.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="isLarge">True for the check mark of the first and the second level, which is larger.</param>
    /// <returns>The border.</returns>
    internal static Border CreateCheckMarkBorder(Control owner, NameScope names, bool isLarge)
    {
        var size = isLarge ? LargeCheckMarkBorderSize : SmallCheckMarkBorderSize;
        var border = TemplateTree.Named(names, CheckMarkBorderName, new Border
        {
            BorderThickness = new(1),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new(1),
            Width = size,
            Height = size,
        });
        border.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        border.SetTemplateValue(UIElement.VisibilityProperty, Visibility.Hidden);
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, RibbonMenuItem.CheckedBackgroundProperty);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, RibbonMenuItem.CheckedBorderBrushProperty);
        var checkMark = TemplateTree.Named(names, CheckMarkName, new Shapes.Path
        {
            Margin = CheckMarkMargin,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            FlowDirection = FlowDirection.LeftToRight,
        });
        checkMark.SetTemplateValue(UIElement.VisibilityProperty, Visibility.Hidden);
        checkMark.SetTemplateValue(Shapes.Path.DataProperty, CheckMarkGeometry);
        TemplateTree.Bind(checkMark, Shape.FillProperty, owner, Control.ForegroundProperty);
        if (isLarge)
        {
            checkMark.RenderTransform = CheckMarkTransform;
        }

        border.Child = checkMark;
        return border;
    }

    /// <summary>Builds the popup of the submenu of an item.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="placementTarget">The element the popup is placed at when the application menu does not give it one.</param>
    /// <param name="options">The options of the popup.</param>
    /// <returns>The popup.</returns>
    internal static Popup CreatePopup(Control owner, NameScope names, FrameworkElement placementTarget, in PopupOptions options)
    {
        var popup = TemplateTree.Named(names, RibbonMenuItem.PopupTemplatePartName, new Popup
        {
            AllowsTransparency = true,
            Placement = options.IsRelative ? PlacementMode.Relative : PlacementMode.Custom,
            PlacementTarget = placementTarget,
            Focusable = false,
            SnapsToDevicePixels = true,
        });
        if (!options.IsRelative)
        {
            popup.VerticalOffset = PopupVerticalOffset;
        }

        popup.SetTemplateResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        _ = popup.SetTemplateBinding(Popup.IsOpenProperty, TemplateTree.TemplatedParentBinding(MenuItem.IsSubmenuOpenProperty));
        var shadow = TemplateTree.Named(names, ShadowName, new SystemDropShadowChrome());
        shadow.SetTemplateValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        KeyTipService.SetIsKeyTipScope(shadow, true);
        RenderOptions.SetClearTypeHint(shadow, ClearTypeHint.Enabled);
        shadow.Child = options.HasMenuBorder ? CreateMenuBorder(owner, names, options) : CreateOverlayBorders(owner, names, options);
        popup.Child = shadow;
        return popup;
    }

    /// <summary>Adds the columns of a level to a grid: the images, the header and the arrow.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="level">The level.</param>
    internal static void AddLevelColumns(Grid grid, RibbonApplicationMenuItemLevel level)
    {
        if (level == RibbonApplicationMenuItemLevel.Top)
        {
            grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto, SharedSizeGroup = IconColumnGroup });
            grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star), MinWidth = TopHeaderColumnMinWidth });
            grid.ColumnDefinitions.Add(new() { Width = new(ArrowColumnWidth) });
            return;
        }

        if (level == RibbonApplicationMenuItemLevel.Middle)
        {
            grid.ColumnDefinitions.Add(new() { Width = new(MiddleIconColumnWidth), SharedSizeGroup = IconColumnGroup });
            grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new() { Width = new(ArrowColumnWidth) });
            return;
        }

        grid.ColumnDefinitions.Add(new() { MinWidth = SubIconColumnMinWidth, Width = GridLength.Auto, SharedSizeGroup = IconColumnGroup });
        grid.ColumnDefinitions.Add(new() { Width = new(SubSpacingColumnWidth) });
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = new(SubTrailingColumnWidth) });
        grid.ColumnDefinitions.Add(new() { Width = new(SubArrowColumnWidth) });
    }

    /// <summary>Adds the triggers for the scrolling, the galleries and the resizing of the drop down.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    /// <param name="hasInnerOverlay">True when the canvas behind the items has the rectangle that lightens the popup.</param>
    /// <param name="hasLeftThumb">True when the thumb moves to the bottom left corner when the drop down is positioned to the left.</param>
    internal static void AddDropDownTriggers(TriggerCollection triggers, bool hasInnerOverlay, bool hasLeftThumb)
    {
        // The background stays in place while the items are scrolled by pixels.
        var scrolling = new Trigger { SourceName = RibbonMenuItem.SubMenuScrollViewerTemplatePartName, Property = ScrollViewer.CanContentScrollProperty, Value = false };
        AddScrollOffsetSetters(scrolling, OpaqueRectName);
        AddScrollOffsetSetters(scrolling, OverlayRectName);
        if (hasInnerOverlay)
        {
            AddScrollOffsetSetters(scrolling, InnerOverlayRectName);
        }

        triggers.Add(scrolling);
        triggers.Add(TemplateTree.CreateTrigger(
            RibbonMenuItem.HasGalleryProperty,
            true,
            new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled, RibbonMenuItem.SubMenuScrollViewerTemplatePartName),
            new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled, RibbonMenuItem.SubMenuScrollViewerTemplatePartName)));
        triggers.Add(TemplateTree.CreateMultiTrigger(
            [(RibbonMenuItem.CanUserResizeHorizontallyProperty, true), (RibbonMenuItem.CanUserResizeVerticallyProperty, true)],
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, ResizeControlName)));
        triggers.Add(TemplateTree.CreateMultiTrigger(
            [(RibbonMenuItem.CanUserResizeHorizontallyProperty, false), (RibbonMenuItem.CanUserResizeVerticallyProperty, true)],
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, ResizeControlName),
            new Setter(FrameworkElement.StyleProperty, new DynamicResourceExtension(RibbonResizeThumbStyles.VerticalKey), RibbonMenuItem.ResizeThumbTemplatePartName)));
        if (!hasLeftThumb)
        {
            return;
        }

        triggers.Add(TemplateTree.CreateMultiTrigger(
            [(RibbonMenuItem.IsDropDownPositionedLeftProperty, true), (RibbonMenuItem.CanUserResizeHorizontallyProperty, true), (RibbonMenuItem.CanUserResizeVerticallyProperty, true)],
            new Setter(FrameworkElement.StyleProperty, new DynamicResourceExtension(RibbonResizeThumbStyles.BottomLeftKey), RibbonMenuItem.ResizeThumbTemplatePartName)));
    }

    /// <summary>Adds the triggers for the shadow of the popup and its animation.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    internal static void AddPopupTriggers(TriggerCollection triggers)
    {
        var shadow = new Trigger { SourceName = RibbonMenuItem.PopupTemplatePartName, Property = Popup.HasDropShadowProperty, Value = true };
        shadow.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0, 0, ShadowSize, ShadowSize), ShadowName));
        shadow.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ShadowColor, ShadowName));
        triggers.Add(shadow);
        var closed = new Trigger { SourceName = RibbonMenuItem.PopupTemplatePartName, Property = Popup.IsOpenProperty, Value = false };
        closed.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, RibbonMenuItem.PopupTemplatePartName));
        triggers.Add(closed);
    }

    /// <summary>Adds the setters that move a rectangle of the background with the scroll offsets.</summary>
    /// <param name="trigger">The trigger.</param>
    /// <param name="rectangleName">The name of the rectangle.</param>
    private static void AddScrollOffsetSetters(Trigger trigger, string rectangleName)
    {
        trigger.Setters.Add(new Setter(Canvas.TopProperty, CreateScrollOffsetBinding(ScrollViewer.VerticalOffsetProperty), rectangleName));
        trigger.Setters.Add(new Setter(Canvas.LeftProperty, CreateScrollOffsetBinding(ScrollViewer.HorizontalOffsetProperty), rectangleName));
    }

    /// <summary>Creates a binding to a scroll offset of the scroll viewer around the items.</summary>
    /// <param name="offsetProperty">The offset property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateScrollOffsetBinding(DependencyProperty offsetProperty) =>
        new() { ElementName = RibbonMenuItem.SubMenuScrollViewerTemplatePartName, Path = new(offsetProperty) };

    /// <summary>Creates the scale of the check mark.</summary>
    /// <returns>The frozen transform.</returns>
    private static ScaleTransform CreateCheckMarkTransform()
    {
        var transform = new ScaleTransform(CheckMarkScale, CheckMarkScale);
        transform.Freeze();
        return transform;
    }

    /// <summary>Creates a frozen geometry.</summary>
    /// <param name="data">The path data.</param>
    /// <returns>The geometry.</returns>
    private static Geometry CreateGeometry(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Builds the borders of the popup of the first level: the border with the colors of the ribbon, and the border over it that lightens it.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="options">The options of the popup.</param>
    /// <returns>The root of the content of the popup.</returns>
    private static Grid CreateOverlayBorders(Control owner, NameScope names, in PopupOptions options)
    {
        var popupBorder = TemplateTree.Named(names, PopupBorderName, new Border());
        popupBorder.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        _ = popupBorder.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonMenuItem.RibbonProperty, Ribbon.BorderBrushProperty));
        _ = popupBorder.SetTemplateBinding(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(RibbonMenuItem.RibbonProperty, Ribbon.BackgroundProperty));
        TemplateTree.Bind(popupBorder, Border.BorderThicknessProperty, owner, Control.BorderThicknessProperty);
        var overlayBorder = TemplateTree.Named(names, PopupOverlayBorderName, new Border());
        overlayBorder.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        overlayBorder.SetTemplateValue(Border.BorderBrushProperty, BorderTint);
        overlayBorder.SetTemplateValue(Border.BackgroundProperty, BackgroundTint);
        TemplateTree.Bind(overlayBorder, Border.BorderThicknessProperty, owner, Control.BorderThicknessProperty);
        overlayBorder.Child = CreateContent(names, popupBorder, overlayBorder, options);
        var grid = new Grid();
        _ = grid.Children.Add(popupBorder);
        _ = grid.Children.Add(overlayBorder);
        return grid;
    }

    /// <summary>Builds the border of the popup of the second and third level of a split item, which has one border around the items.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="options">The options of the popup.</param>
    /// <returns>The border.</returns>
    private static Border CreateMenuBorder(Control owner, NameScope names, in PopupOptions options)
    {
        var menuBorder = TemplateTree.Named(names, MenuBorderName, new Border());
        menuBorder.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        _ = menuBorder.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonMenuItem.RibbonProperty, Ribbon.BorderBrushProperty));
        _ = menuBorder.SetTemplateBinding(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(RibbonMenuItem.RibbonProperty, Ribbon.BackgroundProperty));
        TemplateTree.Bind(menuBorder, Border.BorderThicknessProperty, owner, Control.BorderThicknessProperty);

        // WPF binds the rectangles behind the items to borders this template does not have, so the bindings find nothing and the rectangles keep no size.
        menuBorder.Child = CreateContent(names, null, null, options);
        return menuBorder;
    }

    /// <summary>Builds the scroll viewer around the items with the resize control below it.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="popupBorder">The border the rectangles behind the items take their size and background from; null when there is none.</param>
    /// <param name="overlayBorder">The border the overlay rectangle takes its background from; null when there is none.</param>
    /// <param name="options">The options of the popup.</param>
    /// <returns>The grid with the scroll viewer and the resize control.</returns>
    private static Grid CreateContent(NameScope names, Border popupBorder, Border overlayBorder, in PopupOptions options)
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new());
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var scrollViewer = TemplateTree.Named(names, RibbonMenuItem.SubMenuScrollViewerTemplatePartName, new ScrollViewer());
        scrollViewer.SetTemplateResourceReference(FrameworkElement.StyleProperty, MenuScrollViewerKey);
        if (options.ScrollsByItems)
        {
            scrollViewer.SetTemplateValue(ScrollViewer.CanContentScrollProperty, true);
        }

        if (options.IsHorizontalDisabled)
        {
            scrollViewer.SetTemplateValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        }

        var presenter = TemplateTree.Named(names, RibbonMenuItem.ItemsPresenterTemplatePartName, new ItemsPresenter { Margin = ItemsMargin });
        KeyboardNavigation.SetTabNavigation(presenter, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetDirectionalNavigation(presenter, KeyboardNavigationMode.Cycle);
        Grid.SetIsSharedSizeScope(presenter, true);
        var content = new Grid();
        RenderOptions.SetClearTypeHint(content, ClearTypeHint.Enabled);
        _ = content.Children.Add(CreateBackgroundCanvas(names, popupBorder, overlayBorder, options.HasInnerOverlay));
        _ = content.Children.Add(presenter);
        scrollViewer.Content = content;
        _ = grid.Children.Add(scrollViewer);
        _ = grid.Children.Add(CreateResizeControl(names));
        return grid;
    }

    /// <summary>Builds the canvas that repeats the borders of the popup behind the items, so the background does not scroll with them.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="popupBorder">The border the rectangles take their size and background from; null when there is none.</param>
    /// <param name="overlayBorder">The border the overlay rectangle takes its background from; null when there is none.</param>
    /// <param name="hasInnerOverlay">True when the canvas has the rectangle that lightens the popup.</param>
    /// <returns>The canvas.</returns>
    private static Canvas CreateBackgroundCanvas(NameScope names, Border popupBorder, Border overlayBorder, bool hasInnerOverlay)
    {
        var canvas = TemplateTree.Named(names, BackgroundCanvasName, new Canvas
        {
            Height = 0,
            Width = 0,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        });
        _ = canvas.Children.Add(CreateBackgroundRectangle(names, OpaqueRectName, popupBorder, popupBorder));
        _ = canvas.Children.Add(CreateBackgroundRectangle(names, OverlayRectName, popupBorder, overlayBorder));
        if (!hasInnerOverlay)
        {
            return canvas;
        }

        var inner = CreateBackgroundRectangle(names, InnerOverlayRectName, popupBorder, null);
        inner.Fill = PopupHighlight;
        _ = canvas.Children.Add(inner);
        return canvas;
    }

    /// <summary>Builds a rectangle with the size of a border and the background of another border.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="name">The name of the rectangle.</param>
    /// <param name="sizeBorder">The border whose size the rectangle takes; null for none.</param>
    /// <param name="fillBorder">The border whose background the rectangle takes; null for none.</param>
    /// <returns>The rectangle.</returns>
    private static Rectangle CreateBackgroundRectangle(NameScope names, string name, Border sizeBorder, Border fillBorder)
    {
        var rectangle = TemplateTree.Named(names, name, new Rectangle { RadiusX = Corner, RadiusY = Corner });
        if (sizeBorder is not null)
        {
            TemplateTree.Bind(rectangle, FrameworkElement.HeightProperty, sizeBorder, FrameworkElement.ActualHeightProperty);
            TemplateTree.Bind(rectangle, FrameworkElement.WidthProperty, sizeBorder, FrameworkElement.ActualWidthProperty);
        }

        if (fillBorder is not null)
        {
            TemplateTree.Bind(rectangle, Shape.FillProperty, fillBorder, Border.BackgroundProperty);
        }

        return rectangle;
    }

    /// <summary>Builds the border below the items with the thumb that resizes the drop down, which is shown for a gallery that can be resized.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreateResizeControl(NameScope names)
    {
        var control = TemplateTree.Named(names, ResizeControlName, new Border { BorderThickness = new(0, 1, 0, 0) });
        Grid.SetRow(control, 1);
        control.SetTemplateValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        control.SetTemplateValue(Border.BackgroundProperty, RibbonResizeThumbStyles.BarBackground);
        _ = control.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonMenuItem.RibbonProperty, Ribbon.BorderBrushProperty));
        var thumb = TemplateTree.Named(names, RibbonMenuItem.ResizeThumbTemplatePartName, new Thumb());
        thumb.SetTemplateResourceReference(FrameworkElement.StyleProperty, RibbonResizeThumbStyles.BottomRightKey);
        control.Child = thumb;
        return control;
    }

    /// <summary>The options of the popup of the submenu of an item.</summary>
    /// <param name="IsRelative">True when the popup is placed relative to its target, as the popup of an item of the first level is.</param>
    /// <param name="HasMenuBorder">True when the popup has one border around the items instead of the two borders of the popup of the first level.</param>
    /// <param name="HasInnerOverlay">True when the canvas behind the items has a rectangle that lightens the popup.</param>
    /// <param name="ScrollsByItems">True when the scroll viewer scrolls by items.</param>
    /// <param name="IsHorizontalDisabled">True when the scroll viewer has no horizontal scroll bar.</param>
    internal readonly record struct PopupOptions(bool IsRelative, bool HasMenuBorder, bool HasInnerOverlay, bool ScrollsByItems, bool IsHorizontalDisabled);
}
