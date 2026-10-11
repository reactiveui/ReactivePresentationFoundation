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

/// <content>Builds the trees of the templates of the item and the styles of the buttons in them.</content>
public partial class RibbonSplitMenuItem
{
    /// <summary>Builds the tree of the default template: the header button, the arrow button and the popup.</summary>
    /// <param name="owner">The item.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner) => CreateTemplateTree(owner, false);

    /// <summary>Builds the tree of a template.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="isCheckable">True when the header button is a toggle button.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner, bool isCheckable)
    {
        var mainGrid = new Grid { SnapsToDevicePixels = true, Margin = new(1) };
        var names = TemplateTree.CreateNames(mainGrid);
        _ = TemplateTree.Named(names, MainGridName, mainGrid);
        mainGrid.ColumnDefinitions.Add(new() { MinWidth = IconColumnMinWidth, Width = GridLength.Auto, SharedSizeGroup = IconColumnGroup });
        mainGrid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        mainGrid.ColumnDefinitions.Add(new() { Width = new(ArrowColumnWidth) });
        _ = mainGrid.Children.Add(CreateHighlightBorder(owner, names, HighlightLeftBorderName, new(Corner, 0, 0, Corner), 0, HeaderColumns));
        _ = mainGrid.Children.Add(CreateOverlayBorder(names, HighlightLeftBorderOverlayName, new(Corner, 0, 0, Corner), 0, HeaderColumns));
        _ = mainGrid.Children.Add(CreateSideBar(owner, names));
        _ = mainGrid.Children.Add(isCheckable ? CreateHeaderToggleButton(owner, names) : CreateHeaderButton(owner, names));
        var rightBorder = CreateHighlightBorder(owner, names, HighlightRightBorderName, new(0, Corner, Corner, 0), ArrowColumn, 1);
        rightBorder.Child = CreateArrowButton(owner, names);
        _ = mainGrid.Children.Add(rightBorder);
        _ = mainGrid.Children.Add(CreateOverlayBorder(names, HighlightRightBorderOverlayName, new(0, Corner, Corner, 0), ArrowColumn, 1));
        _ = mainGrid.Children.Add(CreatePopup(owner, names, mainGrid));
        return mainGrid;
    }

    /// <summary>Builds the tree of the template of a checkable item: the header button is a toggle button.</summary>
    /// <param name="owner">The item.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateCheckableTemplateTree(Control owner) => CreateTemplateTree(owner, true);

    /// <summary>Builds a border behind a part of the item that shows the highlight of the part, with the background and border brush of the item.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="name">The name of the border.</param>
    /// <param name="corners">The radius of the corners.</param>
    /// <param name="column">The column of the border.</param>
    /// <param name="columnSpan">The number of columns of the border.</param>
    /// <returns>The border.</returns>
    private static Border CreateHighlightBorder(Control owner, NameScope names, string name, CornerRadius corners, int column, int columnSpan)
    {
        var border = TemplateTree.Named(names, name, new Border());
        border.SetTemplateValue(Border.CornerRadiusProperty, corners);
        Grid.SetColumn(border, column);
        Grid.SetColumnSpan(border, columnSpan);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, BackgroundProperty);
        return border;
    }

    /// <summary>Builds a transparent border over a part of the item, which lightens the part the mouse is not over.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="name">The name of the border.</param>
    /// <param name="corners">The radius of the corners.</param>
    /// <param name="column">The column of the border.</param>
    /// <param name="columnSpan">The number of columns of the border.</param>
    /// <returns>The border.</returns>
    private static Border CreateOverlayBorder(NameScope names, string name, CornerRadius corners, int column, int columnSpan)
    {
        var border = TemplateTree.Named(names, name, new Border { BorderBrush = Brushes.Transparent });
        border.SetTemplateValue(Border.CornerRadiusProperty, corners);
        border.SetTemplateValue(Border.BackgroundProperty, Brushes.Transparent);
        Grid.SetColumn(border, column);
        Grid.SetColumnSpan(border, columnSpan);
        return border;
    }

    /// <summary>Builds the side bar: the image and the check mark.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The side bar.</returns>
    private static Border CreateSideBar(Control owner, NameScope names)
    {
        var sideBar = TemplateTree.Named(names, SideBarBorderTemplatePartName, new Border { Margin = SideBarMargin, BorderThickness = new(0, 0, 1, 0) });
        _ = sideBar.SetTemplateBinding(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BackgroundProperty));
        _ = sideBar.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BorderBrushProperty));
        var overlay = TemplateTree.Named(names, SideBarOverlayName, new Grid());
        overlay.SetTemplateValue(Panel.BackgroundProperty, SideBarHighlight);
        var image = TemplateTree.Named(names, ImageName, new Image
        {
            Width = ImageSize,
            Height = ImageSize,
            Margin = ImageMargin,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        TemplateTree.Bind(image, Image.SourceProperty, owner, ImageSourceProperty);
        _ = overlay.Children.Add(image);
        _ = overlay.Children.Add(CreateCheckMarkBorder(owner, names));
        sideBar.Child = overlay;
        return sideBar;
    }

    /// <summary>Builds the border around the check mark, which is hidden until the item is checked.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreateCheckMarkBorder(Control owner, NameScope names)
    {
        var border = TemplateTree.Named(names, CheckMarkBorderName, new Border
        {
            BorderThickness = new(1),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new(1),
            Width = CheckMarkBorderSize,
            Height = CheckMarkBorderSize,
        });
        border.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        border.SetTemplateValue(VisibilityProperty, Visibility.Hidden);
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, CheckedBackgroundProperty);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, CheckedBorderBrushProperty);
        var checkMark = TemplateTree.Named(names, CheckMarkName, new Shapes.Path
        {
            Margin = CheckMarkMargin,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            FlowDirection = FlowDirection.LeftToRight,
        });
        checkMark.SetTemplateValue(VisibilityProperty, Visibility.Hidden);
        checkMark.SetTemplateValue(Shapes.Path.DataProperty, CheckMarkGeometry);
        TemplateTree.Bind(checkMark, Shape.FillProperty, owner, ForegroundProperty);
        border.Child = checkMark;
        return border;
    }

    /// <summary>Builds the button of the header, which clicks the item.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The button.</returns>
    private static RibbonButton CreateHeaderButton(Control owner, NameScope names)
    {
        var button = TemplateTree.Named(names, HeaderButtonTemplatePart, new RibbonButton());
        button.SetTemplateResourceReference(StyleProperty, HeaderButtonStyleKey);
        TemplateTree.Bind(button, ContentControl.ContentProperty, owner, HeaderProperty);
        TemplateTree.Bind(button, ContentControl.ContentTemplateProperty, owner, HeaderTemplateProperty);
        TemplateTree.Bind(button, ContentControl.ContentTemplateSelectorProperty, owner, HeaderTemplateSelectorProperty);
        TemplateTree.Bind(button, ContentControl.ContentStringFormatProperty, owner, HeaderStringFormatProperty);
        TemplateTree.Bind(button, RibbonButton.SmallImageSourceProperty, owner, ImageSourceProperty);
        TemplateTree.Bind(button, ButtonBase.CommandProperty, owner, CommandProperty);
        TemplateTree.Bind(button, ButtonBase.CommandParameterProperty, owner, CommandParameterProperty);
        TemplateTree.Bind(button, ButtonBase.CommandTargetProperty, owner, CommandTargetProperty);
        TemplateTree.Bind(button, RibbonButton.ToolTipTitleProperty, owner, ToolTipTitleProperty);
        TemplateTree.Bind(button, RibbonButton.ToolTipDescriptionProperty, owner, ToolTipDescriptionProperty);
        TemplateTree.Bind(button, RibbonButton.ToolTipImageSourceProperty, owner, ToolTipImageSourceProperty);
        TemplateTree.Bind(button, RibbonButton.ToolTipFooterTitleProperty, owner, ToolTipFooterTitleProperty);
        TemplateTree.Bind(button, RibbonButton.ToolTipFooterDescriptionProperty, owner, ToolTipFooterDescriptionProperty);
        TemplateTree.Bind(button, RibbonButton.ToolTipFooterImageSourceProperty, owner, ToolTipFooterImageSourceProperty);
        TemplateTree.Bind(button, KeyTipService.KeyTipProperty, owner, HeaderKeyTipProperty);
        TemplateTree.Bind(button, RibbonControlService.QuickAccessToolBarIdProperty, owner, HeaderQuickAccessToolBarIdProperty);
        TemplateTree.Bind(button, PaddingProperty, owner, PaddingProperty);
        button.Background = Brushes.Transparent;
        button.Focusable = false;
        button.SetTemplateValue(RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty, true);
        Grid.SetColumnSpan(button, HeaderColumns);
        return button;
    }

    /// <summary>Builds the toggle button of the header of a checkable item, which checks the item.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The toggle button.</returns>
    private static RibbonToggleButton CreateHeaderToggleButton(Control owner, NameScope names)
    {
        var button = TemplateTree.Named(names, HeaderButtonTemplatePart, new RibbonToggleButton());
        button.SetTemplateResourceReference(StyleProperty, HeaderToggleButtonStyleKey);
        TemplateTree.Bind(button, ContentControl.ContentProperty, owner, HeaderProperty);
        TemplateTree.Bind(button, ContentControl.ContentTemplateProperty, owner, HeaderTemplateProperty);
        TemplateTree.Bind(button, ContentControl.ContentTemplateSelectorProperty, owner, HeaderTemplateSelectorProperty);
        TemplateTree.Bind(button, ContentControl.ContentStringFormatProperty, owner, HeaderStringFormatProperty);
        TemplateTree.Bind(button, RibbonToggleButton.SmallImageSourceProperty, owner, ImageSourceProperty);
        TemplateTree.Bind(button, ButtonBase.CommandProperty, owner, CommandProperty);
        TemplateTree.Bind(button, ButtonBase.CommandParameterProperty, owner, CommandParameterProperty);
        TemplateTree.Bind(button, ButtonBase.CommandTargetProperty, owner, CommandTargetProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipTitleProperty, owner, ToolTipTitleProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipDescriptionProperty, owner, ToolTipDescriptionProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipImageSourceProperty, owner, ToolTipImageSourceProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipFooterTitleProperty, owner, ToolTipFooterTitleProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipFooterDescriptionProperty, owner, ToolTipFooterDescriptionProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipFooterImageSourceProperty, owner, ToolTipFooterImageSourceProperty);
        TemplateTree.Bind(button, KeyTipService.KeyTipProperty, owner, HeaderKeyTipProperty);
        TemplateTree.Bind(button, RibbonControlService.QuickAccessToolBarIdProperty, owner, HeaderQuickAccessToolBarIdProperty);
        TemplateTree.Bind(button, PaddingProperty, owner, PaddingProperty);
        button.Background = Brushes.Transparent;
        button.Focusable = false;
        button.SetTemplateValue(RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty, true);
        Grid.SetColumnSpan(button, HeaderColumns);
        return button;
    }

    /// <summary>Builds the toggle button that opens the submenu.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The toggle button.</returns>
    private static RibbonToggleButton CreateArrowButton(Control owner, NameScope names)
    {
        var button = TemplateTree.Named(names, ArrowButtonTemplatePart, new RibbonToggleButton { Focusable = false, BorderThickness = new(1, 0, 0, 0) });
        button.SetTemplateValue(BackgroundProperty, Brushes.Transparent);
        button.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        button.SetTemplateResourceReference(StyleProperty, ArrowButtonStyleKey);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipTitleProperty, owner, DropDownToolTipTitleProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipDescriptionProperty, owner, DropDownToolTipDescriptionProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipImageSourceProperty, owner, DropDownToolTipImageSourceProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipFooterTitleProperty, owner, DropDownToolTipFooterTitleProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipFooterDescriptionProperty, owner, DropDownToolTipFooterDescriptionProperty);
        TemplateTree.Bind(button, RibbonToggleButton.ToolTipFooterImageSourceProperty, owner, DropDownToolTipFooterImageSourceProperty);
        _ = button.SetTemplateBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { RelativeSource = new(RelativeSourceMode.TemplatedParent), Path = new(IsSubmenuOpenProperty), Mode = BindingMode.TwoWay });
        return button;
    }

    /// <summary>Creates the style of the button of the header, whose template is the header presenter beside the column of the images.</summary>
    /// <typeparam name="T">The type of the button.</typeparam>
    /// <returns>The style.</returns>
    private static Style CreateHeaderStyle<T>()
        where T : ButtonBase
    {
        var style = new Style(typeof(T));
        style.Setters.Add(new Setter(TemplateProperty, new ControlTemplate(typeof(T)) { Factory = CreateHeaderButtonTree }));
        return style;
    }

    /// <summary>Builds the tree of the template of the button of the header.</summary>
    /// <param name="owner">The button.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateHeaderButtonTree(Control owner)
    {
        var grid = new Grid { SnapsToDevicePixels = true };
        TemplateTree.Bind(grid, Panel.BackgroundProperty, owner, BackgroundProperty);
        grid.ColumnDefinitions.Add(new() { MinWidth = IconColumnMinWidth, Width = GridLength.Auto, SharedSizeGroup = IconColumnGroup });
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        var presenter = new ContentPresenter { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, RecognizesAccessKey = true };
        Grid.SetColumn(presenter, 1);
        TemplateTree.Bind(presenter, MarginProperty, owner, PaddingProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentProperty, owner, ContentControl.ContentProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateProperty, owner, ContentControl.ContentTemplateProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateSelectorProperty, owner, ContentControl.ContentTemplateSelectorProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentStringFormatProperty, owner, ContentControl.ContentStringFormatProperty);
        _ = grid.Children.Add(presenter);
        return grid;
    }

    /// <summary>Creates the style of the arrow button: a click opens the submenu on the press, and the template draws the arrow.</summary>
    /// <returns>The style.</returns>
    private static Style CreateArrowButtonStyle()
    {
        var style = new Style(typeof(RibbonToggleButton));
        TemplateTree.AddToolTipTiming(style);
        style.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Press));
        style.Setters.Add(new Setter(TemplateProperty, new ControlTemplate(typeof(RibbonToggleButton)) { Factory = CreateArrowButtonTree }));
        return style;
    }

    /// <summary>Builds the tree of the template of the arrow button.</summary>
    /// <param name="owner">The button.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateArrowButtonTree(Control owner)
    {
        var grid = new Grid { SnapsToDevicePixels = true };
        var border = new Border();
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(border, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        _ = grid.Children.Add(border);
        var arrow = new Shapes.Path { Data = ArrowGeometry, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        TemplateTree.Bind(arrow, Shape.FillProperty, owner, ForegroundProperty);
        _ = grid.Children.Add(arrow);
        return grid;
    }

    /// <summary>Builds the popup of the submenu.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="placementTarget">The element the popup is placed at.</param>
    /// <returns>The popup.</returns>
    private static Popup CreatePopup(Control owner, NameScope names, FrameworkElement placementTarget)
    {
        var popup = TemplateTree.Named(names, PopupTemplatePartName, new Popup
        {
            AllowsTransparency = true,
            VerticalOffset = -1,
            Placement = PlacementMode.Custom,
            PlacementTarget = placementTarget,
            Focusable = false,
        });
        popup.SetTemplateResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        _ = popup.SetTemplateBinding(Popup.IsOpenProperty, TemplateTree.TemplatedParentBinding(IsSubmenuOpenProperty));
        var shadow = TemplateTree.Named(names, ShadowName, new SystemDropShadowChrome());
        shadow.SetTemplateValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        KeyTipService.SetIsKeyTipScope(shadow, true);
        RenderOptions.SetClearTypeHint(shadow, ClearTypeHint.Enabled);
        shadow.Child = CreateMenuBorder(owner, names);
        popup.Child = shadow;
        return popup;
    }

    /// <summary>Builds the borders of the popup around the items and the resize control.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The outer border.</returns>
    private static Border CreateMenuBorder(Control owner, NameScope names)
    {
        var menuBorder = TemplateTree.Named(names, MenuBorderName, new Border());
        menuBorder.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        _ = menuBorder.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BorderBrushProperty));
        _ = menuBorder.SetTemplateBinding(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BackgroundProperty));
        TemplateTree.Bind(menuBorder, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        var innerBorder = TemplateTree.Named(names, SubMenuInnerBorderName, new Border());
        innerBorder.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        innerBorder.SetTemplateValue(Border.BackgroundProperty, PopupHighlight);
        var grid = new Grid();
        grid.RowDefinitions.Add(new());
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        _ = grid.Children.Add(CreateScrollViewer(names, menuBorder));
        _ = grid.Children.Add(CreateResizeControl(names));
        innerBorder.Child = grid;
        menuBorder.Child = innerBorder;
        return menuBorder;
    }

    /// <summary>Builds the scroll viewer around the items, with the canvas that keeps the background in place.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="menuBorder">The outer border of the popup.</param>
    /// <returns>The scroll viewer.</returns>
    private static ScrollViewer CreateScrollViewer(NameScope names, Border menuBorder)
    {
        var scrollViewer = TemplateTree.Named(names, SubMenuScrollViewerTemplatePartName, new ScrollViewer());
        scrollViewer.SetTemplateResourceReference(StyleProperty, MenuScrollViewerKey);
        var presenter = TemplateTree.Named(names, ItemsPresenterTemplatePartName, new ItemsPresenter { Margin = ItemsMargin });
        KeyboardNavigation.SetTabNavigation(presenter, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetDirectionalNavigation(presenter, KeyboardNavigationMode.Cycle);
        Grid.SetIsSharedSizeScope(presenter, true);
        var content = new Grid();
        RenderOptions.SetClearTypeHint(content, ClearTypeHint.Enabled);
        _ = content.Children.Add(CreateBackgroundCanvas(names, menuBorder));
        _ = content.Children.Add(presenter);
        scrollViewer.Content = content;
        return scrollViewer;
    }

    /// <summary>Builds the canvas that repeats the borders of the popup behind the items, so the background does not scroll with them.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="menuBorder">The outer border of the popup.</param>
    /// <returns>The canvas.</returns>
    private static Canvas CreateBackgroundCanvas(NameScope names, Border menuBorder)
    {
        var canvas = TemplateTree.Named(names, BackgroundCanvasName, new Canvas
        {
            Height = 0,
            Width = 0,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        });
        var opaque = TemplateTree.Named(names, OpaqueRectName, new Rectangle { RadiusX = Corner, RadiusY = Corner });
        TemplateTree.Bind(opaque, Shape.FillProperty, menuBorder, Border.BackgroundProperty);
        var overlay = TemplateTree.Named(names, OverlayRectName, new Rectangle { RadiusX = Corner, RadiusY = Corner, Fill = PopupHighlight });
        TemplateTree.Bind(opaque, HeightProperty, menuBorder, ActualHeightProperty);
        TemplateTree.Bind(opaque, WidthProperty, menuBorder, ActualWidthProperty);
        TemplateTree.Bind(overlay, HeightProperty, menuBorder, ActualHeightProperty);
        TemplateTree.Bind(overlay, WidthProperty, menuBorder, ActualWidthProperty);
        _ = canvas.Children.Add(opaque);
        _ = canvas.Children.Add(overlay);
        return canvas;
    }

    /// <summary>Builds the border below the items with the thumb that resizes the drop down, which is shown for a gallery that can be resized.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreateResizeControl(NameScope names)
    {
        var control = TemplateTree.Named(names, ResizeControlName, new Border { BorderThickness = new(0, 1, 0, 0) });
        Grid.SetRow(control, 1);
        control.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        control.SetTemplateValue(Border.BackgroundProperty, RibbonResizeThumbStyles.BarBackground);
        _ = control.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BorderBrushProperty));
        var thumb = TemplateTree.Named(names, ResizeThumbTemplatePartName, new Thumb());
        thumb.SetTemplateResourceReference(StyleProperty, RibbonResizeThumbStyles.BottomRightKey);
        control.Child = thumb;
        return control;
    }
}
