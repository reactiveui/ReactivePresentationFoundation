// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the menu, which WPF reads from its theme dictionary.</content>
public partial class RibbonContextMenu
{
    /// <summary>The name of the chrome that draws the shadow.</summary>
    private const string ShadowName = "Shadow";

    /// <summary>The name of the outer border, which has the colors of the ribbon.</summary>
    private const string ResizeBorderName = "PART_ResizeBorder";

    /// <summary>The name of the border that lightens the colors of the ribbon.</summary>
    private const string InnerBorderName = "SubMenuInnerBorder";

    /// <summary>The name of the scroll viewer around the items.</summary>
    private const string ScrollViewerName = "SubMenuScrollViewer";

    /// <summary>The name of the canvas that keeps the background in place behind scrolled items.</summary>
    private const string BackgroundCanvasName = "BackgroundCanvas";

    /// <summary>The name of the rectangle that repeats the outer border behind the items.</summary>
    private const string OpaqueRectName = "OpaqueRect";

    /// <summary>The name of the rectangle that repeats the inner border behind the items.</summary>
    private const string OverlayRectName = "OverlayRect";

    /// <summary>The name of the presenter of the items.</summary>
    private const string ItemsPresenterName = "ItemsPresenter";

    /// <summary>The name of the border around the label of a separator.</summary>
    private const string SeparatorBorderName = "MainBorder";

    /// <summary>The name of the border that lightens the label of a separator.</summary>
    private const string SeparatorOverlayName = "Overlay";

    /// <summary>The name of the text block that shows the label of a separator.</summary>
    private const string SeparatorTextName = "Text";

    /// <summary>The name of the border below the icons beside a separator without a label.</summary>
    private const string SideBarBorderName = "SideBarBorder";

    /// <summary>The name of the border that lightens the side bar.</summary>
    private const string SideBarOverlayName = "SideBarOverlay";

    /// <summary>The name of the line of a separator without a label.</summary>
    private const string SeparatorLineName = "Line";

    /// <summary>The name of the group the icon columns of the items of a menu share their width in.</summary>
    private const string IconColumnGroup = "MenuItemIconColumnGroup";

    /// <summary>The radius of the corners of the menu.</summary>
    private const double Corner = 2;

    /// <summary>The space the shadow takes on the right and below the menu.</summary>
    private const double ShadowSize = 5;

    /// <summary>The smallest width of the column of the icons.</summary>
    private const double IconColumnMinWidth = 22;

    /// <summary>The width of the column of the submenu arrows.</summary>
    private const double ArrowColumnWidth = 14;

    /// <summary>The number of columns the line of a separator spans.</summary>
    private const int LineColumns = 2;

    /// <summary>The color of the shadow.</summary>
    private static readonly Color ShadowColor = Color.FromArgb(0x71, 0x00, 0x00, 0x00);

    /// <summary>The key of the style a menu gives the scroll viewer around its items.</summary>
    private static readonly ComponentResourceKey MenuScrollViewerKey = new(typeof(FrameworkElement), "MenuScrollViewer");

    /// <summary>The margin of the label of a separator.</summary>
    private static readonly Thickness SeparatorTextMargin = new(2, 1, 2, 1);

    /// <summary>The margin of the line of a separator.</summary>
    private static readonly Thickness SeparatorLineMargin = new(2, 0, 0, 0);

    /// <summary>The margin that lets the side bar of a separator touch the side bars of its neighbors.</summary>
    private static readonly Thickness SideBarMargin = new(0, -1, 0, -1);

    /// <summary>Creates the default style: a transparent menu whose template takes the colors of the ribbon of the placement target.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonContextMenu));
        style.Resources.Add(MenuItem.SeparatorStyleKey, CreateSeparatorStyle());
        style.Setters.Add(new Setter(BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        return style;
    }

    /// <summary>Creates the default template with the triggers for scrolling, galleries, the shadow and high contrast.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonContextMenu)) { Factory = CreateTemplateTree };

        // The background stays in place while the items are scrolled by pixels.
        var scrolling = new Trigger { SourceName = ScrollViewerName, Property = ScrollViewer.CanContentScrollProperty, Value = false };
        scrolling.Setters.Add(new Setter(Canvas.TopProperty, CreateScrollOffsetBinding(ScrollViewer.VerticalOffsetProperty), OpaqueRectName));
        scrolling.Setters.Add(new Setter(Canvas.LeftProperty, CreateScrollOffsetBinding(ScrollViewer.HorizontalOffsetProperty), OpaqueRectName));
        scrolling.Setters.Add(new Setter(Canvas.TopProperty, CreateScrollOffsetBinding(ScrollViewer.VerticalOffsetProperty), OverlayRectName));
        scrolling.Setters.Add(new Setter(Canvas.LeftProperty, CreateScrollOffsetBinding(ScrollViewer.HorizontalOffsetProperty), OverlayRectName));
        template.Triggers.Add(scrolling);
        template.Triggers.Add(TemplateTree.CreateTrigger(
            HasGalleryProperty,
            true,
            new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled, ScrollViewerName),
            new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled, ScrollViewerName)));
        template.Triggers.Add(TemplateTree.CreateTrigger(
            HasDropShadowProperty,
            true,
            new Setter(MarginProperty, new Thickness(0, 0, ShadowSize, ShadowSize), ShadowName),
            new Setter(SystemDropShadowChrome.ColorProperty, ShadowColor, ShadowName)));
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(VisibilityProperty, Visibility.Collapsed, BackgroundCanvasName),
            new Setter(SystemDropShadowChrome.ColorProperty, Colors.Transparent, ShadowName),
            new Setter(ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), ScrollViewerName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), ResizeBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), ResizeBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, InnerBorderName)));
        return template;
    }

    /// <summary>Creates a binding to a scroll offset of the scroll viewer around the items.</summary>
    /// <param name="offsetProperty">The offset property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateScrollOffsetBinding(DependencyProperty offsetProperty) => new() { ElementName = ScrollViewerName, Path = new(offsetProperty) };

    /// <summary>Creates a binding to a property of the ribbon of the placement target of a menu.</summary>
    /// <param name="menu">The menu; null for the nearest menu above the element the binding is evaluated for.</param>
    /// <param name="property">The property of the ribbon.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateRibbonBinding(Control menu, DependencyProperty property)
    {
        var binding = new Binding { Path = new(RibbonOfPlacementTargetPath, PlacementTargetProperty, RibbonControlService.RibbonProperty, property), Mode = BindingMode.OneWay };
        if (menu is null)
        {
            binding.RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(RibbonContextMenu), 1);
        }
        else
        {
            binding.Source = menu;
        }

        return binding;
    }

    /// <summary>Builds the tree of the default template.</summary>
    /// <param name="owner">The menu.</param>
    /// <returns>The root of the tree.</returns>
    private static SystemDropShadowChrome CreateTemplateTree(Control owner)
    {
        var shadow = new SystemDropShadowChrome { SnapsToDevicePixels = true };
        shadow.SetTemplateValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        RenderOptions.SetClearTypeHint(shadow, ClearTypeHint.Enabled);
        var names = TemplateTree.CreateNames(shadow);
        _ = TemplateTree.Named(names, ShadowName, shadow);

        var resizeBorder = TemplateTree.Named(names, ResizeBorderName, new Border { CornerRadius = new(Corner) });
        _ = resizeBorder.SetTemplateBinding(Border.BorderBrushProperty, CreateRibbonBinding(owner, BorderBrushProperty));
        _ = resizeBorder.SetTemplateBinding(Border.BackgroundProperty, CreateRibbonBinding(owner, BackgroundProperty));
        TemplateTree.Bind(resizeBorder, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        shadow.Child = resizeBorder;

        var innerBorder = TemplateTree.Named(names, InnerBorderName, new Border { BorderThickness = default, CornerRadius = new(Corner) });
        innerBorder.SetTemplateValue(Border.BackgroundProperty, TemplateTree.CreateFrozenBrush(Color.FromArgb(0xF0, 0xFF, 0xFF, 0xFF)));
        resizeBorder.Child = innerBorder;

        var scrollViewer = TemplateTree.Named(names, ScrollViewerName, new ScrollViewer { Margin = new(1) });
        scrollViewer.SetTemplateResourceReference(StyleProperty, MenuScrollViewerKey);

        // RPF has no menu scroll viewer style of its own yet. These are the scroll bar settings of the one of WPF.
        scrollViewer.SetTemplateValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        scrollViewer.SetTemplateValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        innerBorder.Child = scrollViewer;

        var presenter = TemplateTree.Named(names, ItemsPresenterName, new ItemsPresenter());
        KeyboardNavigation.SetTabNavigation(presenter, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetDirectionalNavigation(presenter, KeyboardNavigationMode.Cycle);
        Grid.SetIsSharedSizeScope(presenter, true);

        var grid = new Grid();
        RenderOptions.SetClearTypeHint(grid, ClearTypeHint.Enabled);
        _ = grid.Children.Add(CreateBackgroundCanvas(names, resizeBorder, innerBorder));
        _ = grid.Children.Add(presenter);
        scrollViewer.Content = grid;
        return shadow;
    }

    /// <summary>Builds the canvas that repeats the two borders of the menu behind the items, so the background does not scroll with them.</summary>
    /// <param name="names">The names of the template.</param>
    /// <param name="resizeBorder">The outer border.</param>
    /// <param name="innerBorder">The inner border.</param>
    /// <returns>The canvas.</returns>
    private static Canvas CreateBackgroundCanvas(NameScope names, Border resizeBorder, Border innerBorder)
    {
        var canvas = TemplateTree.Named(names, BackgroundCanvasName, new Canvas
        {
            Height = 0,
            Width = 0,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        });
        _ = canvas.Children.Add(CreateBackgroundRectangle(names, OpaqueRectName, resizeBorder));
        _ = canvas.Children.Add(CreateBackgroundRectangle(names, OverlayRectName, innerBorder));
        return canvas;
    }

    /// <summary>Builds a rectangle with the size and the background of a border.</summary>
    /// <param name="names">The names of the template.</param>
    /// <param name="name">The name of the rectangle.</param>
    /// <param name="border">The border.</param>
    /// <returns>The rectangle.</returns>
    private static Rectangle CreateBackgroundRectangle(NameScope names, string name, Border border)
    {
        var rectangle = TemplateTree.Named(names, name, new Rectangle { RadiusX = Corner, RadiusY = Corner });
        TemplateTree.Bind(rectangle, HeightProperty, border, ActualHeightProperty);
        TemplateTree.Bind(rectangle, WidthProperty, border, ActualWidthProperty);
        TemplateTree.Bind(rectangle, Shape.FillProperty, border, Border.BackgroundProperty);
        return rectangle;
    }

    /// <summary>
    /// Creates the style of a separator in the menu: with a label it shows the label on the colors of the ribbon, without one it is a
    /// line beside the column of the icons.
    /// </summary>
    /// <returns>The style.</returns>
    private static Style CreateSeparatorStyle()
    {
        var style = new Style(typeof(RibbonSeparator));
        style.Setters.Add(new Setter(OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(FocusableProperty, false));
        style.Setters.Add(new Setter(BorderBrushProperty, CreateRibbonBinding(null, BorderBrushProperty)));
        style.Setters.Add(new Setter(BackgroundProperty, CreateRibbonBinding(null, BackgroundProperty)));
        style.Setters.Add(new Setter(FontWeightProperty, FontWeights.Bold));
        var labelTemplate = new ControlTemplate(typeof(RibbonSeparator)) { Factory = CreateSeparatorLabelTree };
        labelTemplate.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), SeparatorTextName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SeparatorOverlayName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), SeparatorBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), SeparatorBorderName)));
        style.Setters.Add(new Setter(TemplateProperty, labelTemplate));
        var lineTemplate = new ControlTemplate(typeof(RibbonSeparator)) { Factory = CreateSeparatorLineTree };
        lineTemplate.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), SideBarBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SideBarBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SideBarOverlayName),
            new Setter(Shape.StrokeProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), SeparatorLineName)));
        var withoutLabel = new Trigger { Property = RibbonSeparator.LabelProperty, Value = null };
        withoutLabel.Setters.Add(new Setter(TemplateProperty, lineTemplate));
        style.Triggers.Add(withoutLabel);
        return style;
    }

    /// <summary>Creates the brush that lightens the colors of the ribbon from the left to the right.</summary>
    /// <returns>The brush.</returns>
    private static LinearGradientBrush CreateSideBarHighlight()
    {
        const double SecondStop = 0.4;
        const double ThirdStop = 0.8;
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(1, 0) };
        brush.GradientStops.Add(new(Color.FromArgb(0xA0, 0xFF, 0xFF, 0xFF), 0));
        brush.GradientStops.Add(new(Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF), SecondStop));
        brush.GradientStops.Add(new(Color.FromArgb(0x0A, 0xFF, 0xFF, 0xFF), ThirdStop));
        brush.GradientStops.Add(new(Color.FromArgb(0x08, 0xFF, 0xFF, 0xFF), 1));
        brush.Freeze();
        return brush;
    }

    /// <summary>Builds the tree of a separator with a label.</summary>
    /// <param name="owner">The separator.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateSeparatorLabelTree(Control owner)
    {
        var border = new Border { BorderThickness = new(0, 1, 0, 1) };
        var names = TemplateTree.CreateNames(border);
        _ = TemplateTree.Named(names, SeparatorBorderName, border);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, BackgroundProperty);
        var overlay = TemplateTree.Named(names, SeparatorOverlayName, new Border());
        overlay.SetTemplateValue(Border.BackgroundProperty, CreateSideBarHighlight());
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
        grid.ColumnDefinitions.Add(new() { MinWidth = IconColumnMinWidth, Width = GridLength.Auto, SharedSizeGroup = IconColumnGroup });
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = new(ArrowColumnWidth) });

        var sideBar = TemplateTree.Named(names, SideBarBorderName, new Border { BorderThickness = new(0, 0, 1, 0), Margin = SideBarMargin });
        TemplateTree.Bind(sideBar, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(sideBar, Border.BorderBrushProperty, owner, BorderBrushProperty);
        var overlay = TemplateTree.Named(names, SideBarOverlayName, new Border());
        overlay.SetTemplateValue(Border.BackgroundProperty, CreateSideBarHighlight());
        sideBar.Child = overlay;

        var line = TemplateTree.Named(names, SeparatorLineName, new Line { Margin = SeparatorLineMargin, X1 = 0, Y1 = 0, X2 = 1, Y2 = 0, StrokeThickness = 1, Stretch = Stretch.Fill });
        TemplateTree.Bind(line, Shape.StrokeProperty, owner, BorderBrushProperty);
        Grid.SetColumn(line, 1);
        Grid.SetColumnSpan(line, LineColumns);
        _ = grid.Children.Add(sideBar);
        _ = grid.Children.Add(line);
        return grid;
    }
}
