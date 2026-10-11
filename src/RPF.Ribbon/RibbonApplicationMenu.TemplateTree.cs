// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Automation;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;
using static System.Windows.Controls.Ribbon.RibbonApplicationMenuParts;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the trees of the template of the menu, the style of its toggle buttons and the style of its separators.</content>
public partial class RibbonApplicationMenu
{
    /// <summary>The height of the header row of the popup, which the toggle button of the popup is in.</summary>
    private const double HeaderHeight = 24;

    /// <summary>The width of the column of the auxiliary pane.</summary>
    private const double AuxiliaryPaneWidth = 300;

    /// <summary>The width of the border between the items pane and the auxiliary pane.</summary>
    private const double DividerWidth = 2;

    /// <summary>The smallest height of the content of the footer pane.</summary>
    private const double FooterMinHeight = 12;

    /// <summary>The offset of the toggle button of the popup from the top of the popup, which puts it over the toggle button of the menu.</summary>
    private const double PopupToggleButtonTop = -24;

    /// <summary>The offset of the toggle button of the popup from the left edge of the popup.</summary>
    private const double PopupToggleButtonLeft = 3;

    /// <summary>The size of the image of the toggle button.</summary>
    private const double ToggleImageSize = 16;

    /// <summary>The thickness of the stroke of the arrow of the toggle button.</summary>
    private const double ArrowStrokeThickness = 0.5;

    /// <summary>The index of the column of the auxiliary pane.</summary>
    private const int AuxiliaryColumn = 2;

    /// <summary>The number of columns the line of a separator spans.</summary>
    private const int LineColumns = 2;

    /// <summary>The smallest width of the header column of a separator without a label.</summary>
    private const double LineColumnMinWidth = 44;

    /// <summary>The width of the column of the arrow of a separator without a label.</summary>
    private const double LineArrowColumnWidth = 22;

    /// <summary>The margin of the content of the footer pane.</summary>
    private static readonly Thickness FooterMargin = new(2);

    /// <summary>Builds the tree of the default template: the toggle button, the border the popup is placed at, and the popup.</summary>
    /// <param name="owner">The menu.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner)
    {
        var outerGrid = new Grid { Focusable = false, SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(outerGrid);
        _ = TemplateTree.Named(names, OuterGridName, outerGrid);
        _ = outerGrid.Children.Add(CreateToggleButton(owner, names));
        var centerBorder = TemplateTree.Named(names, CenterBorderName, new Border
        {
            Height = 1,
            Margin = CenterBorderMargin,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Top,
        });
        _ = outerGrid.Children.Add(centerBorder);
        _ = outerGrid.Children.Add(CreatePopup(owner, names, centerBorder));
        return outerGrid;
    }

    /// <summary>Builds the toggle button that opens the popup, which takes the properties of the menu.</summary>
    /// <param name="owner">The menu.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The toggle button.</returns>
    private static RibbonToggleButton CreateToggleButton(Control owner, NameScope names)
    {
        var toggle = TemplateTree.Named(names, ToggleButtonTemplatePartName, new RibbonToggleButton());
        toggle.SetTemplateResourceReference(StyleProperty, ToggleButtonStyleKey);
        TemplateTree.Bind(toggle, BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(toggle, BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(toggle, BorderThicknessProperty, owner, BorderThicknessProperty);
        TemplateTree.Bind(toggle, FocusVisualStyleProperty, owner, FocusVisualStyleProperty);
        TemplateTree.Bind(toggle, HeightProperty, owner, HeightProperty);
        TemplateTree.Bind(toggle, WidthProperty, owner, WidthProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.ToolTipTitleProperty, owner, ToolTipTitleProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.ToolTipDescriptionProperty, owner, ToolTipDescriptionProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.ToolTipImageSourceProperty, owner, ToolTipImageSourceProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.ToolTipFooterTitleProperty, owner, ToolTipFooterTitleProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.ToolTipFooterDescriptionProperty, owner, ToolTipFooterDescriptionProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.ToolTipFooterImageSourceProperty, owner, ToolTipFooterImageSourceProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.SmallImageSourceProperty, owner, SmallImageSourceProperty);
        _ = toggle.SetTemplateBinding(ToggleButton.IsCheckedProperty, CreateDropDownOpenBinding());
        return toggle;
    }

    /// <summary>Creates the binding that makes a toggle button checked while the drop down is open, and opens or closes the drop down when it is toggled.</summary>
    /// <returns>The binding.</returns>
    private static Binding CreateDropDownOpenBinding() =>
        new() { RelativeSource = new(RelativeSourceMode.TemplatedParent), Path = new(IsDropDownOpenProperty), Mode = BindingMode.TwoWay };

    /// <summary>Builds the popup: the shadow, the borders, the header with the toggle button over the button of the menu, the panes and the footer.</summary>
    /// <param name="owner">The menu.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="placementTarget">The element the popup is placed at.</param>
    /// <returns>The popup.</returns>
    private static Popup CreatePopup(Control owner, NameScope names, FrameworkElement placementTarget)
    {
        var popup = TemplateTree.Named(names, PopupTemplateName, new Popup
        {
            PlacementTarget = placementTarget,
            AllowsTransparency = true,
            SnapsToDevicePixels = true,
        });
        popup.SetTemplateResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        _ = popup.SetTemplateBinding(Popup.IsOpenProperty, TemplateTree.TemplatedParentBinding(IsDropDownOpenProperty));
        var shadow = TemplateTree.Named(names, ShadowName, new SystemDropShadowChrome());
        shadow.SetTemplateValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        KeyTipService.SetIsKeyTipScope(shadow, true);
        RenderOptions.SetClearTypeHint(shadow, ClearTypeHint.Enabled);
        var grid = new Grid();
        _ = grid.Children.Add(CreatePopupBorder(owner, names));
        var canvas = new Canvas();
        _ = canvas.Children.Add(CreatePopupToggleButton(owner, names));
        _ = grid.Children.Add(canvas);
        shadow.Child = grid;
        popup.Child = shadow;
        return popup;
    }

    /// <summary>Builds the toggle button of the popup, which is placed over the toggle button of the menu when the popup opens.</summary>
    /// <param name="owner">The menu.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The toggle button.</returns>
    private static RibbonToggleButton CreatePopupToggleButton(Control owner, NameScope names)
    {
        var toggle = TemplateTree.Named(names, PopupToggleButtonTemplateName, new RibbonToggleButton { Focusable = false });
        toggle.SetTemplateResourceReference(StyleProperty, ToggleButtonStyleKey);
        Canvas.SetTop(toggle, PopupToggleButtonTop);
        Canvas.SetLeft(toggle, PopupToggleButtonLeft);
        TemplateTree.Bind(toggle, AutomationProperties.NameProperty, owner, AutomationProperties.NameProperty);
        TemplateTree.Bind(toggle, BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(toggle, BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(toggle, BorderThicknessProperty, owner, BorderThicknessProperty);
        TemplateTree.Bind(toggle, HeightProperty, owner, HeightProperty);
        TemplateTree.Bind(toggle, WidthProperty, owner, WidthProperty);
        _ = toggle.SetTemplateBinding(ToggleButton.IsCheckedProperty, CreateDropDownOpenBinding());
        return toggle;
    }

    /// <summary>Builds the border around the popup with the header, the panes and the footer.</summary>
    /// <param name="owner">The menu.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreatePopupBorder(Control owner, NameScope names)
    {
        var popupBorder = TemplateTree.Named(names, PopupBorderName, new Border { BorderThickness = new(1) });
        popupBorder.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        SetRibbonBrushes(popupBorder);
        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = new(HeaderHeight) });
        grid.RowDefinitions.Add(new());
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        _ = grid.Children.Add(CreateHeaderBorder(names));
        _ = grid.Children.Add(CreateHeaderOverlayBorder(names));
        _ = grid.Children.Add(CreatePanes(owner, names));
        _ = grid.Children.Add(CreateFooterBorder(owner, names));
        _ = grid.Children.Add(CreateFooterOverlayBorder(names));
        popupBorder.Child = grid;
        return popupBorder;
    }

    /// <summary>Gives a border the border brush and the background of the ribbon of the menu.</summary>
    /// <param name="border">The border.</param>
    private static void SetRibbonBrushes(Border border)
    {
        _ = border.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BorderBrushProperty));
        _ = border.SetTemplateBinding(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BackgroundProperty));
    }

    /// <summary>Builds the border behind the toggle button of the popup, which has the border brush of the ribbon.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreateHeaderBorder(NameScope names)
    {
        var border = TemplateTree.Named(names, HeaderBorderName, new Border { BorderThickness = new(0, 0, 0, 1) });
        border.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner, Corner, 0, 0));
        border.SetTemplateValue(Border.BackgroundProperty, Brushes.Transparent);
        _ = border.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BorderBrushProperty));
        return border;
    }

    /// <summary>Builds the border over the header border, which lightens it.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreateHeaderOverlayBorder(NameScope names)
    {
        var border = TemplateTree.Named(names, HeaderOverlayBorderName, new Border { BorderThickness = new(0, 0, 0, 1) });
        border.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner, Corner, 0, 0));
        border.SetTemplateValue(Border.BorderBrushProperty, BorderTint);
        border.SetTemplateValue(Border.BackgroundProperty, ButtonHoverHighlight);
        return border;
    }

    /// <summary>Builds the grid with the items pane, the divider and the auxiliary pane.</summary>
    /// <param name="owner">The menu.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The grid.</returns>
    private static Grid CreatePanes(Control owner, NameScope names)
    {
        var grid = new Grid();
        Grid.SetRow(grid, 1);
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new() { Width = new(DividerWidth) });
        grid.ColumnDefinitions.Add(new() { Width = new(AuxiliaryPaneWidth) });
        var mainPane = TemplateTree.Named(names, MainPaneBorderName, new Border());
        mainPane.SetTemplateValue(Border.BackgroundProperty, PaneBackground);
        mainPane.Child = CreateItemsPane(names, mainPane);
        _ = grid.Children.Add(mainPane);
        _ = grid.Children.Add(CreateAuxiliaryPane(owner, names, mainPane));
        _ = grid.Children.Add(CreateDivider(names, VerticalBorderName, Brushes.White));
        _ = grid.Children.Add(CreateDivider(names, VerticalOverlayBorderName, Brushes.Transparent));
        return grid;
    }

    /// <summary>Builds the divider between the items pane and the auxiliary pane.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="name">The name of the border.</param>
    /// <param name="background">The background.</param>
    /// <returns>The border.</returns>
    private static Border CreateDivider(NameScope names, string name, Brush background)
    {
        var border = TemplateTree.Named(names, name, new Border { HorizontalAlignment = HorizontalAlignment.Left, Width = DividerWidth, BorderThickness = new(1, 0, 0, 0) });
        Grid.SetColumn(border, 1);
        border.SetTemplateValue(Border.BackgroundProperty, background);
        if (name == VerticalBorderName)
        {
            _ = border.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BorderBrushProperty));
            return border;
        }

        border.SetTemplateValue(Border.BorderBrushProperty, BorderTint);
        return border;
    }

    /// <summary>Builds the grid of the items pane: the scroll viewer around the items and the resize control below it.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="mainPane">The border around the pane, which the background rectangles follow.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateItemsPane(NameScope names, Border mainPane)
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new());
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var scrollViewer = TemplateTree.Named(names, RibbonMenuItem.SubMenuScrollViewerTemplatePartName, new ScrollViewer());
        Grid.SetRow(scrollViewer, 1);
        scrollViewer.SetTemplateValue(ScrollViewer.CanContentScrollProperty, true);
        scrollViewer.SetTemplateResourceReference(StyleProperty, MenuScrollViewerKey);
        var presenter = TemplateTree.Named(names, RibbonMenuItem.ItemsPresenterTemplatePartName, new ItemsPresenter());
        Grid.SetIsSharedSizeScope(presenter, true);
        var content = new Grid();
        RenderOptions.SetClearTypeHint(content, ClearTypeHint.Enabled);
        _ = content.Children.Add(CreateBackgroundCanvas(names, mainPane));
        _ = content.Children.Add(presenter);
        scrollViewer.Content = content;
        _ = grid.Children.Add(scrollViewer);
        _ = grid.Children.Add(CreateResizeControl(names));
        return grid;
    }

    /// <summary>Builds the canvas that repeats the background of the items pane behind the items, so the background does not scroll with them.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="mainPane">The border around the pane.</param>
    /// <returns>The canvas.</returns>
    private static Canvas CreateBackgroundCanvas(NameScope names, Border mainPane)
    {
        var canvas = TemplateTree.Named(names, BackgroundCanvasName, new Canvas
        {
            Height = 0,
            Width = 0,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        });
        foreach (var name in new[] { OpaqueRectName, OverlayRectName })
        {
            var rectangle = TemplateTree.Named(names, name, new Rectangle { RadiusX = Corner, RadiusY = Corner });
            TemplateTree.Bind(rectangle, HeightProperty, mainPane, ActualHeightProperty);
            TemplateTree.Bind(rectangle, WidthProperty, mainPane, ActualWidthProperty);
            TemplateTree.Bind(rectangle, Shape.FillProperty, mainPane, Border.BackgroundProperty);
            _ = canvas.Children.Add(rectangle);
        }

        return canvas;
    }

    /// <summary>Builds the border below the items with the thumb that resizes the drop down, which is shown for a gallery that can be resized.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreateResizeControl(NameScope names)
    {
        var control = TemplateTree.Named(names, ResizeControlName, new Border { BorderThickness = new(0, 1, 0, 0) });
        Grid.SetRow(control, ResizeRow);
        control.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        control.SetTemplateValue(Border.BackgroundProperty, RibbonResizeThumbStyles.BarBackground);
        _ = control.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BorderBrushProperty));
        var thumb = TemplateTree.Named(names, RibbonMenuItem.ResizeThumbTemplatePartName, new Thumb());
        thumb.SetTemplateResourceReference(StyleProperty, RibbonResizeThumbStyles.BottomRightKey);
        control.Child = thumb;
        return control;
    }

    /// <summary>Builds the placeholder of the submenus, which shows the content of the auxiliary pane while no submenu is open.</summary>
    /// <param name="owner">The menu.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="mainPane">The border around the items pane, whose height the placeholder takes.</param>
    /// <returns>The border.</returns>
    private static Border CreateAuxiliaryPane(Control owner, NameScope names, Border mainPane)
    {
        var placeholder = TemplateTree.Named(names, SubmenuTemplateName, new Border());
        Grid.SetColumn(placeholder, AuxiliaryColumn);
        TemplateTree.Bind(placeholder, HeightProperty, mainPane, ActualHeightProperty);
        placeholder.SetTemplateValue(Border.BackgroundProperty, BorderTint);
        var presenter = TemplateTree.Named(names, AuxiliaryPaneTemplateName, new ContentPresenter());
        TemplateTree.Bind(presenter, ContentPresenter.ContentProperty, owner, AuxiliaryPaneContentProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateProperty, owner, AuxiliaryPaneContentTemplateProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateSelectorProperty, owner, AuxiliaryPaneContentTemplateSelectorProperty);
        placeholder.Child = presenter;
        return placeholder;
    }

    /// <summary>Builds the border around the footer pane.</summary>
    /// <param name="owner">The menu.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreateFooterBorder(Control owner, NameScope names)
    {
        var footer = TemplateTree.Named(names, FooterBorderName, new Border { BorderThickness = new(0, 1, 0, 0) });
        Grid.SetRow(footer, ResizeRow);
        footer.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(0, 0, Corner, Corner));
        footer.SetTemplateValue(Border.BackgroundProperty, Brushes.Transparent);
        _ = footer.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BorderBrushProperty));
        var overlay = TemplateTree.Named(names, FooterBackgroundOverlayBorderName, new Border());
        overlay.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(0, 0, Corner, Corner));
        overlay.SetTemplateValue(Border.BackgroundProperty, FooterHighlight);
        overlay.BorderBrush = Brushes.Transparent;
        var presenter = TemplateTree.Named(names, FooterPaneTemplateName, new ContentPresenter { Margin = FooterMargin, MinHeight = FooterMinHeight });
        TemplateTree.Bind(presenter, ContentPresenter.ContentProperty, owner, FooterPaneContentProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateProperty, owner, FooterPaneContentTemplateProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateSelectorProperty, owner, FooterPaneContentTemplateSelectorProperty);
        overlay.Child = presenter;
        footer.Child = overlay;
        return footer;
    }

    /// <summary>Builds the border over the popup that lightens its edge.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreateFooterOverlayBorder(NameScope names)
    {
        // WPF does not give this border a row, so it is in the first row.
        var border = TemplateTree.Named(
            names,
            FooterOverlayBorderName,
            new Border { VerticalAlignment = VerticalAlignment.Stretch, HorizontalAlignment = HorizontalAlignment.Stretch, BorderThickness = new(0, 1, 0, 0) });
        border.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(0, 0, Corner, Corner));
        border.SetTemplateValue(Border.BorderBrushProperty, BorderTint);
        border.SetTemplateValue(Border.BackgroundProperty, Brushes.Transparent);
        return border;
    }

    /// <summary>Builds the tree of the template of the toggle buttons: the borders, the image of the menu and the arrow.</summary>
    /// <param name="owner">The toggle button.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateToggleButtonTree(Control owner)
    {
        var grid = new Grid { SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(grid);
        TemplateTree.Bind(grid, HeightProperty, owner, HeightProperty);
        TemplateTree.Bind(grid, WidthProperty, owner, WidthProperty);
        var outer = TemplateTree.Named(names, OuterBorderName, new Border { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch });
        outer.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(0, Corner, 0, 0));
        TemplateTree.Bind(outer, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(outer, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(outer, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        _ = grid.Children.Add(outer);
        var middle = TemplateTree.Named(names, MiddleBorderName, new Border { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch });
        middle.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(0, Corner, 0, 0));
        middle.SetTemplateValue(Border.BorderBrushProperty, Brushes.Transparent);
        middle.SetTemplateValue(Border.BackgroundProperty, ButtonHighlight);
        TemplateTree.Bind(middle, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        var inner = TemplateTree.Named(names, InnerBorderName, new Border { BorderThickness = new(1) });
        inner.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(0, Corner, 0, 0));
        inner.SetTemplateValue(Border.BorderBrushProperty, ButtonInnerHighlight);
        inner.SetTemplateValue(Border.BackgroundProperty, Brushes.Transparent);
        middle.Child = inner;
        _ = grid.Children.Add(middle);
        _ = grid.Children.Add(CreateToggleContent(owner, names));
        return grid;
    }

    /// <summary>Builds the image of the menu and the arrow next to it.</summary>
    /// <param name="owner">The toggle button.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The stack panel.</returns>
    private static StackPanel CreateToggleContent(Control owner, NameScope names)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var image = new Image
        {
            IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Width = ToggleImageSize,
            Height = ToggleImageSize,
            Margin = ImageMargin,
        };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
        RenderOptions.SetEdgeMode(image, EdgeMode.Aliased);
        _ = image.SetTemplateBinding(
            Image.SourceProperty,
            new Binding { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(RibbonApplicationMenu), 1), Path = new(SmallImageSourceProperty) });
        _ = panel.Children.Add(image);
        var arrow = TemplateTree.Named(names, DownArrowName, new Shapes.Path
        {
            Data = DownArrowGeometry,
            StrokeThickness = ArrowStrokeThickness,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = ArrowMargin,
            RenderTransform = DownArrowTransform,
        });
        arrow.SetTemplateValue(Shape.StrokeProperty, ButtonHighlight);
        TemplateTree.Bind(arrow, Shape.FillProperty, owner, ForegroundProperty);
        _ = panel.Children.Add(arrow);
        return panel;
    }

    /// <summary>Builds the tree of a separator with a label.</summary>
    /// <param name="owner">The separator.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateSeparatorLabelTree(Control owner)
    {
        var border = new Border { SnapsToDevicePixels = true, BorderThickness = new(0, 1, 0, 1) };
        var names = TemplateTree.CreateNames(border);
        _ = TemplateTree.Named(names, SeparatorBorderName, border);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, BackgroundProperty);
        var overlay = TemplateTree.Named(names, SeparatorOverlayName, new Border());
        overlay.SetTemplateValue(Border.BackgroundProperty, LabelHighlight);
        var text = TemplateTree.Named(names, SeparatorTextName, new TextBlock { Margin = SeparatorTextMargin });
        TemplateTree.Bind(text, TextBlock.TextProperty, owner, RibbonSeparator.LabelProperty);
        overlay.Child = text;
        border.Child = overlay;
        return border;
    }

    /// <summary>Builds the tree of a separator without a label.</summary>
    /// <param name="owner">The separator.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateSeparatorLineTree(Control owner)
    {
        var grid = new Grid { SnapsToDevicePixels = true, Margin = new(1) };
        var names = TemplateTree.CreateNames(grid);
        _ = TemplateTree.Named(names, SeparatorGridName, grid);
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto, SharedSizeGroup = IconColumnGroup });
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star), MinWidth = LineColumnMinWidth });
        grid.ColumnDefinitions.Add(new() { Width = new(LineArrowColumnWidth) });
        var line = TemplateTree.Named(names, SeparatorLineName, new Line { X1 = 0, Y1 = 0, X2 = 1, Y2 = 0, StrokeThickness = 1, Stretch = Stretch.Fill });
        TemplateTree.Bind(line, Shape.StrokeProperty, owner, BorderBrushProperty);
        Grid.SetColumn(line, 1);
        Grid.SetColumnSpan(line, LineColumns);
        _ = grid.Children.Add(line);
        return grid;
    }
}
