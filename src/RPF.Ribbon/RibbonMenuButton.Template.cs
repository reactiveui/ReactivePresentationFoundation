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

/// <content>Builds the default style of the button, which WPF reads from its theme dictionary.</content>
public partial class RibbonMenuButton
{
    /// <summary>The name of the grid that holds the whole button, which sets the foreground of its text.</summary>
    private const string MainGridName = "MainGrid";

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

    /// <summary>The data of the geometry of the arrow of the button.</summary>
    private const string ArrowData = "M 0 0 L 2.5 3 L 5 0 Z";

    /// <summary>The radius of the corners.</summary>
    private const double Corner = 2;

    /// <summary>The space the shadow takes on the right and below the popup.</summary>
    private const double ShadowSize = 5;

    /// <summary>The smallest width of the column of the icons.</summary>
    private const double IconColumnMinWidth = 22;

    /// <summary>The width of the column of the submenu arrows.</summary>
    private const double ArrowColumnWidth = 14;

    /// <summary>The index of the row of the resize control.</summary>
    private const int ResizeRow = 2;

    /// <summary>The number of columns the line of a separator spans.</summary>
    private const int LineColumns = 2;

    /// <summary>The second stop of the highlight of the side bar.</summary>
    private const double SideBarSecondStop = 0.4;

    /// <summary>The third stop of the highlight of the side bar.</summary>
    private const double SideBarThirdStop = 0.8;

    /// <summary>The geometry of the arrow of the button.</summary>
    private static readonly Geometry ArrowGeometry = CreateGeometry(ArrowData);

    /// <summary>The key of the style a menu gives the scroll viewer around its items.</summary>
    private static readonly ComponentResourceKey MenuScrollViewerKey = new(typeof(FrameworkElement), "MenuScrollViewer");

    /// <summary>The brush that lightens the side bar from the left to the right.</summary>
    private static readonly Brush SideBarHighlight = CreateSideBarHighlight();

    /// <summary>The brush that lightens the popup.</summary>
    private static readonly Brush PopupHighlight = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xF0, 0xFF, 0xFF, 0xFF));

    /// <summary>The foreground of the text of a disabled button.</summary>
    private static readonly Brush DisabledForeground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));

    /// <summary>The color of the shadow of the popup.</summary>
    private static readonly Color ShadowColor = Color.FromArgb(0x71, 0x00, 0x00, 0x00);

    /// <summary>The padding of the button.</summary>
    private static readonly Thickness ButtonPadding = new(2, 0, 2, 0);

    /// <summary>The margin of the image of the toggle button.</summary>
    private static readonly Thickness LargeImageMargin = new(1, 1, 1, 2);

    /// <summary>The margin of the label of a separator.</summary>
    private static readonly Thickness SeparatorTextMargin = new(2, 1, 2, 1);

    /// <summary>The margin of the line of a separator.</summary>
    private static readonly Thickness SeparatorLineMargin = new(2, 0, 0, 0);

    /// <summary>The margin that lets the side bar of a separator touch the side bars of its neighbors.</summary>
    private static readonly Thickness SideBarMargin = new(0, -1, 0, -1);

    /// <summary>
    /// Creates the style of a separator in the menu: with a label it shows the label on the colors of the ribbon, without one it is a
    /// line beside the column of the icons. The combo box, which has the same style of separators, takes it from here.
    /// </summary>
    /// <returns>The style.</returns>
    internal static Style CreateMenuSeparatorStyle()
    {
        var style = new Style(typeof(RibbonSeparator));
        style.Setters.Add(new Setter(OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(FocusableProperty, false));
        style.Setters.Add(new Setter(BorderBrushProperty, CreateButtonRibbonBinding(Ribbon.BorderBrushProperty)));
        style.Setters.Add(new Setter(BackgroundProperty, CreateButtonRibbonBinding(Ribbon.BackgroundProperty)));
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
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SideBarBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), SideBarBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SideBarOverlayName),
            new Setter(Shape.StrokeProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), SeparatorLineName)));
        var withoutLabel = new Trigger { Property = RibbonSeparator.LabelProperty, Value = null };
        withoutLabel.Setters.Add(new Setter(TemplateProperty, lineTemplate));
        style.Triggers.Add(withoutLabel);
        return style;
    }

    /// <summary>Creates the default style: a transparent button whose template takes the colors of the ribbon.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonMenuButton));
        style.Resources.Add(MenuItem.SeparatorStyleKey, CreateMenuSeparatorStyle());
        RibbonResizeThumbStyles.AddTo(style.Resources);
        style.Setters.Add(new Setter(BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(PaddingProperty, ButtonPadding));
        style.Setters.Add(new Setter(MouseOverBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBorderBrushProperty)));
        style.Setters.Add(new Setter(MouseOverBackgroundProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBackgroundProperty)));
        style.Setters.Add(new Setter(PressedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.PressedBorderBrushProperty)));
        style.Setters.Add(new Setter(PressedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.PressedBackgroundProperty)));
        style.Setters.Add(new Setter(FocusedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.FocusedBorderBrushProperty)));
        style.Setters.Add(new Setter(FocusedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.FocusedBackgroundProperty)));
        TemplateTree.AddToolTipTiming(style);
        style.Setters.Add(new Setter(RibbonTwoLineText.PathDataProperty, ArrowGeometry));
        style.Setters.Add(new Setter(
            QuickAccessToolBarControlSizeDefinitionProperty,
            RibbonControlSizeDefinition.GetFrozenControlSizeDefinition(RibbonImageSize.Small, false)));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        style.Triggers.Add(TemplateTree.CreateTrigger(IsDropDownOpenProperty, true, new Setter(ToolTipService.IsEnabledProperty, false)));
        return style;
    }

    /// <summary>Creates the default template with the triggers for scrolling, galleries, resizing, the shadow and high contrast.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonMenuButton)) { Factory = CreateTemplateTree };
        AddDropDownTriggers(template.Triggers);
        AddHighContrastTriggers(template.Triggers);
        return template;
    }

    /// <summary>Adds the triggers for the scrolling, the galleries, the resizing and the shadow of the drop down.</summary>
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
        triggers.Add(TemplateTree.CreateDataTrigger(TemplateTree.SelfBinding(IsInQuickAccessToolBarProperty), true, new Setter(HeightProperty, double.NaN, ToggleButtonTemplatePartName)));
        triggers.Add(TemplateTree.CreateTrigger(IsEnabledProperty, false, new Setter(TextElement.ForegroundProperty, DisabledForeground, MainGridName)));
        triggers.Add(TemplateTree.CreateTrigger(
            HasGalleryProperty,
            true,
            new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled, SubMenuScrollViewerTemplatePartName),
            new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled, SubMenuScrollViewerTemplatePartName)));
        triggers.Add(TemplateTree.CreateMultiTrigger(
            [(CanUserResizeHorizontallyProperty, true), (CanUserResizeVerticallyProperty, true)],
            new Setter(VisibilityProperty, Visibility.Visible, ResizeControlName)));
        triggers.Add(TemplateTree.CreateMultiTrigger(
            [(CanUserResizeHorizontallyProperty, false), (CanUserResizeVerticallyProperty, true)],
            new Setter(VisibilityProperty, Visibility.Visible, ResizeControlName),
            new Setter(StyleProperty, new DynamicResourceExtension(RibbonResizeThumbStyles.VerticalKey), ResizeThumbTemplatePartName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsDropDownPositionedAboveProperty,
            true,
            new Setter(Grid.RowProperty, 0, ResizeControlName),
            new Setter(Border.BorderThicknessProperty, new Thickness(0, 0, 0, 1), ResizeControlName)));
        triggers.Add(TemplateTree.CreateMultiTrigger(
            [(IsDropDownPositionedAboveProperty, true), (CanUserResizeHorizontallyProperty, true), (CanUserResizeVerticallyProperty, true)],
            new Setter(StyleProperty, new DynamicResourceExtension(RibbonResizeThumbStyles.TopRightKey), ResizeThumbTemplatePartName)));
        triggers.Add(TemplateTree.CreateTrigger(HasItemsProperty, false, new Setter(RibbonTwoLineText.PathDataProperty, null, ToggleButtonTemplatePartName)));
        var shadow = new Trigger { SourceName = PopupTemplatePartName, Property = Popup.HasDropShadowProperty, Value = true };
        shadow.Setters.Add(new Setter(MarginProperty, new Thickness(0, 0, ShadowSize, ShadowSize), ShadowName));
        shadow.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ShadowColor, ShadowName));
        triggers.Add(shadow);
        var closed = new Trigger { SourceName = PopupTemplatePartName, Property = Popup.IsOpenProperty, Value = false };
        closed.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, PopupTemplatePartName));
        triggers.Add(closed);
    }

    /// <summary>Adds the triggers for high contrast, which replace the colors of the ribbon with the colors of the system.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddHighContrastTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(VisibilityProperty, Visibility.Collapsed, BackgroundCanvasName),
            new Setter(SystemDropShadowChrome.ColorProperty, Colors.Transparent, ShadowName),
            new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, PopupTemplatePartName),
            new Setter(ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), SubMenuScrollViewerTemplatePartName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), MenuBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), MenuBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), MenuBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), ResizeControlName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), ResizeControlName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SubMenuInnerBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), SubMenuInnerBorderName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), MainGridName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsEnabledProperty), false), (SystemParametersProxy.CreateHighContrastBinding(), true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), MainGridName)));
    }

    /// <summary>Creates a binding to a scroll offset of the scroll viewer around the items.</summary>
    /// <param name="offsetProperty">The offset property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateScrollOffsetBinding(DependencyProperty offsetProperty) =>
        new() { ElementName = SubMenuScrollViewerTemplatePartName, Path = new(offsetProperty) };

    /// <summary>Creates a binding to a property of the nearest button above the element the binding is evaluated for.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateButtonRibbonBinding(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(RibbonMenuButton), 1), Path = new("(0).(1)", RibbonProperty, property) };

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

    /// <summary>Builds the tree of the default template: the toggle button with the popup of the drop down.</summary>
    /// <param name="owner">The button.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner)
    {
        var mainGrid = new Grid { SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(mainGrid);
        _ = TemplateTree.Named(names, MainGridName, mainGrid);
        mainGrid.ColumnDefinitions.Add(new());
        mainGrid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        _ = mainGrid.Children.Add(CreateToggleButton(owner, names));
        _ = mainGrid.Children.Add(CreatePopup(owner, names, mainGrid));
        return mainGrid;
    }

    /// <summary>Builds the toggle button that opens the drop down, which takes the properties of the button.</summary>
    /// <param name="owner">The button.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The toggle button.</returns>
    private static RibbonToggleButton CreateToggleButton(Control owner, NameScope names)
    {
        // The default style of the toggle button applies; the style of the application does not, which the style of WPF stops with a null style.
        var toggle = TemplateTree.Named(names, ToggleButtonTemplatePartName, new RibbonToggleButton { CornerRadius = new(Corner), ClickMode = ClickMode.Press });
        toggle.FocusVisualStyle = null;
        toggle.Resources.Add(TemplateTree.LargeImageMarginKey, LargeImageMargin);
        TemplateTree.Bind(toggle, RibbonTwoLineText.PathDataProperty, owner, RibbonTwoLineText.PathDataProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.LabelProperty, owner, LabelProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.LargeImageSourceProperty, owner, LargeImageSourceProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.SmallImageSourceProperty, owner, SmallImageSourceProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.ControlSizeDefinitionProperty, owner, ControlSizeDefinitionProperty);
        TemplateTree.Bind(toggle, BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(toggle, BorderThicknessProperty, owner, BorderThicknessProperty);
        TemplateTree.Bind(toggle, BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.MouseOverBorderBrushProperty, owner, MouseOverBorderBrushProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.MouseOverBackgroundProperty, owner, MouseOverBackgroundProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.CheckedBorderBrushProperty, owner, PressedBorderBrushProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.CheckedBackgroundProperty, owner, PressedBackgroundProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.FocusedBorderBrushProperty, owner, FocusedBorderBrushProperty);
        TemplateTree.Bind(toggle, RibbonToggleButton.FocusedBackgroundProperty, owner, FocusedBackgroundProperty);
        TemplateTree.Bind(toggle, HorizontalContentAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        TemplateTree.Bind(toggle, PaddingProperty, owner, PaddingProperty);
        _ = toggle.SetTemplateBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { RelativeSource = new(RelativeSourceMode.TemplatedParent), Path = new(IsDropDownOpenProperty), Mode = BindingMode.TwoWay });
        return toggle;
    }

    /// <summary>Builds the popup of the drop down.</summary>
    /// <param name="owner">The button.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="placementTarget">The element the popup opens below.</param>
    /// <returns>The popup.</returns>
    private static Popup CreatePopup(Control owner, NameScope names, FrameworkElement placementTarget)
    {
        var popup = TemplateTree.Named(names, PopupTemplatePartName, new Popup
        {
            HorizontalOffset = 1,
            VerticalOffset = -1,
            AllowsTransparency = true,
            Placement = PlacementMode.Bottom,
            PlacementTarget = placementTarget,
            Focusable = false,
        });
        popup.SetTemplateResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        _ = popup.SetTemplateBinding(Popup.IsOpenProperty, TemplateTree.TemplatedParentBinding(IsDropDownOpenProperty));
        var shadow = TemplateTree.Named(names, ShadowName, new SystemDropShadowChrome());
        shadow.SetTemplateValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        KeyTipService.SetIsKeyTipScope(shadow, true);
        RenderOptions.SetClearTypeHint(shadow, ClearTypeHint.Enabled);
        shadow.Child = CreateMenuBorder(owner, names);
        popup.Child = shadow;
        return popup;
    }

    /// <summary>Builds the borders of the popup around the items and the resize control.</summary>
    /// <param name="owner">The button.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The outer border.</returns>
    private static Border CreateMenuBorder(Control owner, NameScope names)
    {
        var menuBorder = TemplateTree.Named(names, MenuBorderName, new Border());
        menuBorder.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        _ = menuBorder.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BorderBrushProperty));
        _ = menuBorder.SetTemplateBinding(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BackgroundProperty));
        TemplateTree.Bind(menuBorder, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        var innerBorder = TemplateTree.Named(names, SubMenuInnerBorderName, new Border { BorderThickness = default });
        innerBorder.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        innerBorder.SetTemplateValue(Border.BackgroundProperty, PopupHighlight);
        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new());
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        _ = grid.Children.Add(CreateScrollViewer(names, menuBorder, innerBorder));
        _ = grid.Children.Add(CreateResizeControl(names));
        innerBorder.Child = grid;
        menuBorder.Child = innerBorder;
        return menuBorder;
    }

    /// <summary>Builds the scroll viewer around the items, with the canvas that keeps the background in place.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="menuBorder">The outer border of the popup.</param>
    /// <param name="innerBorder">The inner border of the popup.</param>
    /// <returns>The scroll viewer.</returns>
    private static ScrollViewer CreateScrollViewer(NameScope names, Border menuBorder, Border innerBorder)
    {
        var scrollViewer = TemplateTree.Named(names, SubMenuScrollViewerTemplatePartName, new ScrollViewer { Margin = new(1) });
        Grid.SetRow(scrollViewer, 1);
        scrollViewer.SetTemplateResourceReference(StyleProperty, MenuScrollViewerKey);
        var presenter = TemplateTree.Named(names, ItemsPresenterTemplatePartName, new ItemsPresenter());
        KeyboardNavigation.SetTabNavigation(presenter, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetDirectionalNavigation(presenter, KeyboardNavigationMode.Cycle);
        Grid.SetIsSharedSizeScope(presenter, true);
        var content = new Grid();
        RenderOptions.SetClearTypeHint(content, ClearTypeHint.Enabled);
        _ = content.Children.Add(CreateBackgroundCanvas(names, menuBorder, innerBorder));
        _ = content.Children.Add(presenter);
        scrollViewer.Content = content;
        return scrollViewer;
    }

    /// <summary>Builds the canvas that repeats the borders of the popup behind the items, so the background does not scroll with them.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="menuBorder">The outer border of the popup.</param>
    /// <param name="innerBorder">The inner border of the popup.</param>
    /// <returns>The canvas.</returns>
    private static Canvas CreateBackgroundCanvas(NameScope names, Border menuBorder, Border innerBorder)
    {
        var canvas = TemplateTree.Named(names, BackgroundCanvasName, new Canvas
        {
            Height = 0,
            Width = 0,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        });
        _ = canvas.Children.Add(CreateBackgroundRectangle(names, OpaqueRectName, menuBorder));
        _ = canvas.Children.Add(CreateBackgroundRectangle(names, OverlayRectName, innerBorder));
        return canvas;
    }

    /// <summary>Builds a rectangle with the size and the background of a border.</summary>
    /// <param name="names">The name scope of the tree.</param>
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

    /// <summary>Builds the border with the thumb that resizes the drop down, which is shown for a gallery that can be resized.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border.</returns>
    private static Border CreateResizeControl(NameScope names)
    {
        var control = TemplateTree.Named(names, ResizeControlName, new Border());
        control.SetTemplateValue(Grid.RowProperty, ResizeRow);
        control.SetTemplateValue(Border.BorderThicknessProperty, new Thickness(0, 1, 0, 0));
        control.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        control.SetTemplateValue(Border.BackgroundProperty, RibbonResizeThumbStyles.BarBackground);
        _ = control.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BorderBrushProperty));
        var thumb = TemplateTree.Named(names, ResizeThumbTemplatePartName, new Thumb());
        thumb.SetTemplateResourceReference(StyleProperty, RibbonResizeThumbStyles.BottomRightKey);
        control.Child = thumb;
        return control;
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
        overlay.SetTemplateValue(Border.BackgroundProperty, SideBarHighlight);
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
        overlay.SetTemplateValue(Border.BackgroundProperty, SideBarHighlight);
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
