// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the item, which WPF reads from its theme dictionary.</content>
public partial class RibbonMenuItem
{
    /// <summary>The name of the grid that holds the whole item, which sets the foreground of its text.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the border around the item.</summary>
    private const string BorderName = "Border";

    /// <summary>The name of the grid that lightens the side bar.</summary>
    private const string SideBarOverlayName = "SideBarOverlay";

    /// <summary>The name of the image of the item.</summary>
    private const string ImageName = "Image";

    /// <summary>The name of the border around the check mark.</summary>
    private const string CheckMarkBorderName = "CheckMarkBorder";

    /// <summary>The name of the check mark.</summary>
    private const string CheckMarkName = "CheckMark";

    /// <summary>The name of the arrow that shows the item has a submenu.</summary>
    private const string ArrowName = "Arrow";

    /// <summary>The name of the chrome that draws the shadow of the popup.</summary>
    private const string ShadowName = "Shadow";

    /// <summary>The name of the border around the popup.</summary>
    private const string MenuBorderName = "MenuBorder";

    /// <summary>The name of the border that lightens the popup.</summary>
    private const string SubMenuInnerBorderName = "SubMenuInnerBorder";

    /// <summary>The name of the canvas that keeps the background in place behind scrolled items.</summary>
    private const string BackgroundCanvasName = "BackgroundCanvas";

    /// <summary>The name of the rectangle that repeats the outer border behind the items.</summary>
    private const string OpaqueRectName = "OpaqueRect";

    /// <summary>The name of the rectangle that repeats the inner border behind the items.</summary>
    private const string OverlayRectName = "OverlayRect";

    /// <summary>The name of the border that holds the thumb that resizes the drop down.</summary>
    private const string ResizeControlName = "ResizeControl";

    /// <summary>The name of the group the icon columns of the items of a menu share their width in.</summary>
    private const string IconColumnGroup = "MenuItemIconColumnGroup";

    /// <summary>The data of the geometry of the check mark.</summary>
    private const string CheckMarkData = "M 0,5.1 L 1.7,5.2 L 3.4,7.1 L 8,0.4 L 9.2,0 L 3.3,10.8 Z";

    /// <summary>The data of the geometry of the check mark in high contrast.</summary>
    private const string HighContrastCheckMarkData = "M10,1.2L4.5,7.3 1.5,5 1.5,7.5 4.5,10 4.5,10 10,4Z";

    /// <summary>The data of the geometry of the arrow of a submenu.</summary>
    private const string ArrowData = "M 0,0 L 4,3.5 L 0,7 Z";

    /// <summary>The radius of the corners.</summary>
    private const double Corner = 2;

    /// <summary>The smallest width of the column of the images.</summary>
    private const double IconColumnMinWidth = 22;

    /// <summary>The index of the column of the arrows.</summary>
    private const int ArrowColumn = 2;

    /// <summary>The width of the column of the arrows.</summary>
    private const double ArrowColumnWidth = 14;

    /// <summary>The width and height of the image.</summary>
    private const double ImageSize = 16;

    /// <summary>The width and height of the border around the check mark.</summary>
    private const double CheckMarkBorderSize = 20;

    /// <summary>The opacity of the parts of a disabled item.</summary>
    private const double DisabledOpacity = 0.5;

    /// <summary>The space the shadow takes on the right and below the popup.</summary>
    private const double ShadowSize = 5;

    /// <summary>The first stop of the highlight of the side bar.</summary>
    private const double SideBarSecondStop = 0.4;

    /// <summary>The second stop of the highlight of the side bar.</summary>
    private const double SideBarThirdStop = 0.8;

    /// <summary>The geometry of the check mark.</summary>
    private static readonly Geometry CheckMarkGeometry = CreateGeometry(CheckMarkData);

    /// <summary>The geometry of the check mark in high contrast.</summary>
    private static readonly Geometry HighContrastCheckMarkGeometry = CreateGeometry(HighContrastCheckMarkData);

    /// <summary>The geometry of the arrow of a submenu.</summary>
    private static readonly Geometry ArrowGeometry = CreateGeometry(ArrowData);

    /// <summary>The key of the style a menu gives the scroll viewer around its items.</summary>
    private static readonly ComponentResourceKey MenuScrollViewerKey = new(typeof(FrameworkElement), "MenuScrollViewer");

    /// <summary>The brush that lightens the side bar from the left to the right.</summary>
    private static readonly Brush SideBarHighlight = CreateSideBarHighlight();

    /// <summary>The brush that lightens the popup.</summary>
    private static readonly Brush PopupHighlight = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xF0, 0xFF, 0xFF, 0xFF));

    /// <summary>The foreground of the text of a disabled item.</summary>
    private static readonly Brush DisabledForeground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));

    /// <summary>The color of the shadow of the popup.</summary>
    private static readonly Color ShadowColor = Color.FromArgb(0x71, 0x00, 0x00, 0x00);

    /// <summary>The padding of the header.</summary>
    private static readonly Thickness ItemPadding = new(3, 2, 3, 2);

    /// <summary>The margin of the presenter of the items.</summary>
    private static readonly Thickness ItemsMargin = new(2);

    /// <summary>The margin of the image.</summary>
    private static readonly Thickness ImageMargin = new(4, 3, 6, 1);

    /// <summary>The margin of the check mark.</summary>
    private static readonly Thickness CheckMarkMargin = new(4, 0, 6, 0);

    /// <summary>The margin that lets the side bar touch the side bars of the neighbors.</summary>
    private static readonly Thickness SideBarMargin = new(0, -1, 0, -1);

    /// <summary>Creates the default style: a transparent item whose template takes the colors of the ribbon.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonMenuItem));
        RibbonResizeThumbStyles.AddTo(style.Resources);
        style.Setters.Add(new Setter(HorizontalContentAlignmentProperty, CreateItemsControlBinding(HorizontalContentAlignmentProperty)));
        style.Setters.Add(new Setter(VerticalContentAlignmentProperty, CreateItemsControlBinding(VerticalContentAlignmentProperty)));
        style.Setters.Add(new Setter(BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(PaddingProperty, ItemPadding));
        style.Setters.Add(new Setter(MouseOverBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBorderBrushProperty)));
        style.Setters.Add(new Setter(MouseOverBackgroundProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBackgroundProperty)));
        style.Setters.Add(new Setter(PressedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.PressedBorderBrushProperty)));
        style.Setters.Add(new Setter(PressedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.PressedBackgroundProperty)));
        style.Setters.Add(new Setter(CheckedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.CheckedBorderBrushProperty)));
        style.Setters.Add(new Setter(CheckedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.CheckedBackgroundProperty)));

        // The focused brushes are used when the control is added to the quick access tool bar.
        style.Setters.Add(new Setter(RibbonControlService.FocusedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.FocusedBorderBrushProperty)));
        style.Setters.Add(new Setter(RibbonControlService.FocusedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.FocusedBackgroundProperty)));
        TemplateTree.AddToolTipTiming(style);
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        return style;
    }

    /// <summary>Creates the default template with the triggers for scrolling, galleries, resizing, states and high contrast.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonMenuItem)) { Factory = CreateTemplateTree };
        AddDropDownTriggers(template.Triggers);
        AddStateTriggers(template.Triggers);
        AddHighContrastTriggers(template.Triggers);
        return template;
    }

    /// <summary>Adds the triggers for the scrolling, the galleries and the resizing of the drop down.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddDropDownTriggers(TriggerCollection triggers)
    {
        // The background stays in place while the items are scrolled by pixels.
        var scrolling = new Trigger { SourceName = SubMenuScrollViewerTemplatePartName, Property = ScrollViewer.CanContentScrollProperty, Value = false };
        scrolling.Setters.Add(new Setter(Canvas.TopProperty, CreateScrollOffsetBinding(ScrollViewer.VerticalOffsetProperty), OpaqueRectName));
        scrolling.Setters.Add(new Setter(Canvas.LeftProperty, CreateScrollOffsetBinding(ScrollViewer.HorizontalOffsetProperty), OpaqueRectName));
        scrolling.Setters.Add(new Setter(Canvas.TopProperty, CreateScrollOffsetBinding(ScrollViewer.VerticalOffsetProperty), OverlayRectName));
        scrolling.Setters.Add(new Setter(Canvas.LeftProperty, CreateScrollOffsetBinding(ScrollViewer.HorizontalOffsetProperty), OverlayRectName));
        triggers.Add(scrolling);
        triggers.Add(TemplateTree.CreateTrigger(
            HasGalleryProperty,
            true,
            new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled, SubMenuScrollViewerTemplatePartName),
            new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled, SubMenuScrollViewerTemplatePartName)));
        triggers.Add(TemplateTree.CreateMultiTrigger([(HasItemsProperty, true), (IsCheckableProperty, false)], new Setter(VisibilityProperty, Visibility.Visible, ArrowName)));
        triggers.Add(TemplateTree.CreateMultiTrigger(
            [(CanUserResizeHorizontallyProperty, true), (CanUserResizeVerticallyProperty, true)],
            new Setter(VisibilityProperty, Visibility.Visible, ResizeControlName)));
        triggers.Add(TemplateTree.CreateMultiTrigger(
            [(CanUserResizeHorizontallyProperty, false), (CanUserResizeVerticallyProperty, true)],
            new Setter(VisibilityProperty, Visibility.Visible, ResizeControlName),
            new Setter(StyleProperty, new DynamicResourceExtension(RibbonResizeThumbStyles.VerticalKey), ResizeThumbTemplatePartName)));
        triggers.Add(TemplateTree.CreateMultiTrigger(
            [(IsDropDownPositionedLeftProperty, true), (CanUserResizeHorizontallyProperty, true), (CanUserResizeVerticallyProperty, true)],
            new Setter(StyleProperty, new DynamicResourceExtension(RibbonResizeThumbStyles.BottomLeftKey), ResizeThumbTemplatePartName)));
    }

    /// <summary>Adds the triggers for the image, the check mark, the shadow and the states of the item.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddStateTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateTrigger(ImageSourceProperty, null, new Setter(VisibilityProperty, Visibility.Collapsed, ImageName)));
        triggers.Add(TemplateTree.CreateTrigger(IsCheckableProperty, true, new Setter(VisibilityProperty, Visibility.Hidden, ArrowName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsCheckedProperty,
            true,
            new Setter(VisibilityProperty, Visibility.Visible, CheckMarkName),
            new Setter(VisibilityProperty, Visibility.Visible, CheckMarkBorderName),
            new Setter(VisibilityProperty, Visibility.Hidden, ImageName)));
        triggers.Add(new Trigger { SourceName = PopupTemplatePartName, Property = Popup.HasDropShadowProperty, Value = true });
        var shadow = (Trigger)triggers[^1];
        shadow.Setters.Add(new Setter(MarginProperty, new Thickness(0, 0, ShadowSize, ShadowSize), ShadowName));
        shadow.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ShadowColor, ShadowName));
        triggers.Add(new Trigger { SourceName = PopupTemplatePartName, Property = Popup.IsOpenProperty, Value = false });
        ((Trigger)triggers[^1]).Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, PopupTemplatePartName));
        triggers.Add(CreateStateTrigger(IsHighlightedProperty, MouseOverBackgroundProperty, MouseOverBorderBrushProperty));
        triggers.Add(CreateStateTrigger(IsPressedProperty, PressedBackgroundProperty, PressedBorderBrushProperty));
        triggers.Add(TemplateTree.CreateTrigger(
            IsEnabledProperty,
            false,
            new Setter(OpacityProperty, DisabledOpacity, ImageName),
            new Setter(OpacityProperty, DisabledOpacity, CheckMarkBorderName),
            new Setter(OpacityProperty, DisabledOpacity, ArrowName),
            new Setter(TextElement.ForegroundProperty, DisabledForeground, MainGridName)));
    }

    /// <summary>Adds the triggers for high contrast, which replace the colors of the ribbon with the colors of the system.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddHighContrastTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(VisibilityProperty, Visibility.Collapsed, BackgroundCanvasName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), MainGridName),
            new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), ArrowName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), BorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, BorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, BorderName),
            new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), CheckMarkName),
            new Setter(Shapes.Path.DataProperty, HighContrastCheckMarkGeometry, CheckMarkName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), CheckMarkBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), CheckMarkBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.WindowFrameBrushKey), CheckMarkBorderName),
            new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, PopupTemplatePartName),
            new Setter(SystemDropShadowChrome.ColorProperty, Colors.Transparent, ShadowName),
            new Setter(Panel.BackgroundProperty, Brushes.Transparent, SideBarOverlayName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SideBarBorderTemplatePartName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), SideBarBorderTemplatePartName),
            new Setter(ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), SubMenuScrollViewerTemplatePartName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SubMenuInnerBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), SubMenuInnerBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), MenuBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), MenuBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), ResizeControlName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), ResizeControlName)));
        var highContrast = SystemParametersProxy.CreateHighContrastBinding();
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsHighlightedProperty), true), (highContrast, true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), MainGridName),
            new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), ArrowName),
            new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), CheckMarkName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), BorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), BorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, SideBarBorderTemplatePartName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsPressedProperty), true), (highContrast, true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), MainGridName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), BorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), BorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, SideBarBorderTemplatePartName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsEnabledProperty), false), (highContrast, true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), MainGridName),
            new Setter(OpacityProperty, 1.0, ArrowName),
            new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), ArrowName),
            new Setter(OpacityProperty, 1.0, CheckMarkBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), CheckMarkBorderName),
            new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), CheckMarkName)));
    }

    /// <summary>Creates the trigger that gives the item the colors of a state, and takes the colors of the side bar away.</summary>
    /// <param name="state">The property of the state.</param>
    /// <param name="background">The property of the background of the state.</param>
    /// <param name="borderBrush">The property of the border brush of the state.</param>
    /// <returns>The trigger.</returns>
    private static Trigger CreateStateTrigger(DependencyProperty state, DependencyProperty background, DependencyProperty borderBrush) =>
        TemplateTree.CreateTrigger(
            state,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(background), BorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(borderBrush), BorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, SideBarBorderTemplatePartName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SideBarBorderTemplatePartName),
            new Setter(Panel.BackgroundProperty, Brushes.Transparent, SideBarOverlayName));

    /// <summary>Creates a binding to a property of the nearest items control above the item.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateItemsControlBinding(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(ItemsControl), 1), Path = new(property) };

    /// <summary>Creates a binding to a scroll offset of the scroll viewer around the items.</summary>
    /// <param name="offsetProperty">The offset property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateScrollOffsetBinding(DependencyProperty offsetProperty) =>
        new() { ElementName = SubMenuScrollViewerTemplatePartName, Path = new(offsetProperty) };

    /// <summary>Creates a frozen geometry.</summary>
    /// <param name="data">The path data.</param>
    /// <returns>The geometry.</returns>
    private static Geometry CreateGeometry(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Creates the brush that lightens the side bar from the left to the right.</summary>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateSideBarHighlight()
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(1, 0) };
        brush.GradientStops.Add(new(Color.FromArgb(0xA0, 0xFF, 0xFF, 0xFF), 0));
        brush.GradientStops.Add(new(Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF), SideBarSecondStop));
        brush.GradientStops.Add(new(Color.FromArgb(0x0A, 0xFF, 0xFF, 0xFF), SideBarThirdStop));
        brush.GradientStops.Add(new(Color.FromArgb(0x08, 0xFF, 0xFF, 0xFF), 1));
        brush.Freeze();
        return brush;
    }

    /// <summary>Builds the tree of the default template: the item with its popup.</summary>
    /// <param name="owner">The item.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner)
    {
        var mainGrid = new Grid { SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(mainGrid);
        _ = TemplateTree.Named(names, MainGridName, mainGrid);
        _ = mainGrid.Children.Add(CreateItemBorder(owner, names));
        _ = mainGrid.Children.Add(CreatePopup(owner, names, mainGrid));
        return mainGrid;
    }

    /// <summary>Builds the border around the item with its columns: the side bar, the header and the arrow.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreateItemBorder(Control owner, NameScope names)
    {
        var border = TemplateTree.Named(names, BorderName, new Border());
        border.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(border, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, BorderBrushProperty);
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { MinWidth = IconColumnMinWidth, Width = GridLength.Auto, SharedSizeGroup = IconColumnGroup });
        grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = new(ArrowColumnWidth) });
        _ = grid.Children.Add(CreateSideBar(owner, names));
        _ = grid.Children.Add(CreateHeaderPresenter(owner));
        _ = grid.Children.Add(CreateArrow(owner, names));
        border.Child = grid;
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

    /// <summary>Builds the presenter of the header.</summary>
    /// <param name="owner">The item.</param>
    /// <returns>The presenter.</returns>
    private static ContentPresenter CreateHeaderPresenter(Control owner)
    {
        var presenter = new ContentPresenter { VerticalAlignment = VerticalAlignment.Center, RecognizesAccessKey = true };
        Grid.SetColumn(presenter, 1);
        TemplateTree.Bind(presenter, MarginProperty, owner, PaddingProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentProperty, owner, HeaderProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateProperty, owner, HeaderTemplateProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateSelectorProperty, owner, HeaderTemplateSelectorProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentStringFormatProperty, owner, HeaderStringFormatProperty);
        return presenter;
    }

    /// <summary>Builds the arrow that shows the item has a submenu.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The arrow.</returns>
    private static Shapes.Path CreateArrow(Control owner, NameScope names)
    {
        var arrow = TemplateTree.Named(names, ArrowName, new Shapes.Path { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Data = ArrowGeometry });
        arrow.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        Grid.SetColumn(arrow, ArrowColumn);
        TemplateTree.Bind(arrow, Shape.FillProperty, owner, ForegroundProperty);
        return arrow;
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
        foreach (var rectangle in new[] { opaque, overlay })
        {
            TemplateTree.Bind(rectangle, HeightProperty, menuBorder, ActualHeightProperty);
            TemplateTree.Bind(rectangle, WidthProperty, menuBorder, ActualWidthProperty);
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
