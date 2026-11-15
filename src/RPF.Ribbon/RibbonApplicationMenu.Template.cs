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
using static System.Windows.Controls.Ribbon.RibbonApplicationMenuParts;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the menu, which WPF reads from its theme dictionary.</content>
public partial class RibbonApplicationMenu
{
    /// <summary>The name of the grid that holds the toggle button, the popup and the border that places the popup, which sets the foreground of the text.</summary>
    private const string OuterGridName = "OuterGrid";

    /// <summary>The name of the border at the bottom of the toggle button that the popup is placed at.</summary>
    private const string CenterBorderName = "CenterBorder";

    /// <summary>The name of the border behind the toggle button in the popup.</summary>
    private const string HeaderBorderName = "HeaderBorder";

    /// <summary>The name of the border over the header border, which lightens it.</summary>
    private const string HeaderOverlayBorderName = "HeaderOverlayBorder";

    /// <summary>The name of the border around the items pane.</summary>
    private const string MainPaneBorderName = "MainPaneBorder";

    /// <summary>The name of the border between the items pane and the auxiliary pane.</summary>
    private const string VerticalBorderName = "VerticalBorder";

    /// <summary>The name of the border over the vertical border, which lightens it.</summary>
    private const string VerticalOverlayBorderName = "VerticalOverlayBorder";

    /// <summary>The name of the border around the footer pane.</summary>
    private const string FooterBorderName = "FooterBorder";

    /// <summary>The name of the border over the footer pane, which lightens it.</summary>
    private const string FooterBackgroundOverlayBorderName = "FooterBackgroundOverlayBorder";

    /// <summary>The name of the border at the top of the popup.</summary>
    private const string FooterOverlayBorderName = "FooterOverlayBorder";

    /// <summary>The name of the border around the label of a separator.</summary>
    private const string SeparatorBorderName = "MainBorder";

    /// <summary>The name of the border that lightens the label of a separator.</summary>
    private const string SeparatorOverlayName = "Overlay";

    /// <summary>The name of the text block that shows the label of a separator.</summary>
    private const string SeparatorTextName = "Text";

    /// <summary>The name of the grid of a separator without a label.</summary>
    private const string SeparatorGridName = "Grid";

    /// <summary>The name of the line of a separator without a label.</summary>
    private const string SeparatorLineName = "Line";

    /// <summary>The name of the outer border of the toggle button.</summary>
    private const string OuterBorderName = "OuterBorder";

    /// <summary>The name of the border of the toggle button that lightens it.</summary>
    private const string MiddleBorderName = "MiddleBorder";

    /// <summary>The name of the border inside the middle border of the toggle button.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The name of the arrow of the toggle button.</summary>
    private const string DownArrowName = "DownArrow";

    /// <summary>The data of the geometry of the arrow of the toggle button.</summary>
    private const string DownArrowData = "M 0 0 L 2.25 3 L 4.5 0 Z";

    /// <summary>The height of the toggle button.</summary>
    private const double ButtonHeight = 23;

    /// <summary>The width of the toggle button.</summary>
    private const double ButtonWidth = 56;

    /// <summary>The offset of the middle stop of the gradients that lighten the toggle button.</summary>
    private const double GradientMiddle = 0.5;

    /// <summary>The offset of the second stop of the gradient that lightens the footer pane.</summary>
    private const double FooterSecondStop = 0.2;

    /// <summary>The offset of the third stop of the gradient that lightens the footer pane.</summary>
    private const double FooterThirdStop = 0.4;

    /// <summary>The offset of the fourth stop of the gradient that lightens the footer pane.</summary>
    private const double FooterFourthStop = 0.6;

    /// <summary>The offset of the fifth stop of the gradient that lightens the footer pane.</summary>
    private const double FooterFifthStop = 0.8;

    /// <summary>The offset of the second stop of the gradient that lightens the label of a separator.</summary>
    private const double LabelSecondStop = 0.4;

    /// <summary>The offset of the third stop of the gradient that lightens the label of a separator.</summary>
    private const double LabelThirdStop = 0.8;

    /// <summary>The offset of the white stop of the foreground of the toggle button.</summary>
    private const double ButtonForegroundStop = 0.4;

    /// <summary>The scale of the arrow of the toggle button.</summary>
    private const double ArrowScale = 1.5;

    /// <summary>The index of the row of the resize control.</summary>
    private const int ResizeRow = 2;

    /// <summary>The key of the style a menu gives the scroll viewer around its items.</summary>
    private static readonly ComponentResourceKey MenuScrollViewerKey = new(typeof(FrameworkElement), "MenuScrollViewer");

    /// <summary>The key of the style of the toggle buttons.</summary>
    private static readonly ComponentResourceKey ToggleButtonStyleKey = new(typeof(RibbonApplicationMenu), "ToggleButtonStyle");

    /// <summary>The color of the toggle button and the popup.</summary>
    private static readonly Brush AccentBrush = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0x11, 0x4E, 0xAF));

    /// <summary>The brush that tints a border of the popup.</summary>
    private static readonly Brush BorderTint = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF));

    /// <summary>The brush that lightens the background of the items pane.</summary>
    private static readonly Brush PaneBackground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xB8, 0xFF, 0xFF, 0xFF));

    /// <summary>The brush that lightens the toggle button from the top to the bottom.</summary>
    private static readonly Brush ButtonHighlight = CreateGradient(0, (0x90, 0), (0x30, GradientMiddle), (0x00, GradientMiddle), (0x70, 1));

    /// <summary>The brush of the inner border of the toggle button.</summary>
    private static readonly Brush ButtonInnerHighlight = CreateGradient(0, (0x60, 0), (0x20, GradientMiddle), (0x00, GradientMiddle), (0x00, 1));

    /// <summary>The brush that lightens the toggle button while the mouse is over it or it has the focus.</summary>
    private static readonly Brush ButtonHoverHighlight = CreateGradient(0, (0xA0, 0), (0x60, GradientMiddle), (0x00, GradientMiddle), (0xD0, 1));

    /// <summary>The brush of the inner border of the toggle button while the mouse is over it or it has the focus.</summary>
    private static readonly Brush ButtonHoverInnerHighlight = CreateGradient(0, (0x90, 0), (0x20, GradientMiddle), (0x00, GradientMiddle), (0x00, 1));

    /// <summary>The brush that lightens the footer pane.</summary>
    private static readonly Brush FooterHighlight = CreateGradient(0, (0xA0, 0), (0x90, FooterSecondStop), (0x80, FooterThirdStop), (0x50, FooterFourthStop), (0x00, FooterFifthStop), (0x30, 1));

    /// <summary>The brush that lightens the label of a separator from the left to the right.</summary>
    private static readonly Brush LabelHighlight = CreateGradient(1, (0xA0, 0), (0x80, LabelSecondStop), (0x0A, LabelThirdStop), (0x08, 1));

    /// <summary>The foreground of the toggle button.</summary>
    private static readonly Brush ButtonForeground = CreateButtonForeground();

    /// <summary>The geometry of the arrow of the toggle button.</summary>
    private static readonly Geometry DownArrowGeometry = CreateDownArrowGeometry();

    /// <summary>The scale of the arrow of the toggle button.</summary>
    private static readonly Transform DownArrowTransform = CreateDownArrowTransform();

    /// <summary>The margin of the border that places the popup.</summary>
    private static readonly Thickness CenterBorderMargin = new(-1, -1, 0, 0);

    /// <summary>The margin of the label of a separator.</summary>
    private static readonly Thickness SeparatorTextMargin = new(2, 1, 2, 1);

    /// <summary>The margin of the image of the toggle button.</summary>
    private static readonly Thickness ImageMargin = new(0, -0.5, 0, 0);

    /// <summary>The margin of the arrow of the toggle button.</summary>
    private static readonly Thickness ArrowMargin = new(3.5, 0, 0, 0);

    /// <summary>Creates the default style: a button that opens a popup with the items, the auxiliary pane and the footer pane.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonApplicationMenu));
        style.Resources.Add(MenuItem.SeparatorStyleKey, CreateSeparatorStyle());
        style.Resources.Add(ToggleButtonStyleKey, CreateToggleButtonStyle());
        RibbonResizeThumbStyles.AddTo(style.Resources);
        style.Setters.Add(new Setter(BorderBrushProperty, AccentBrush));
        style.Setters.Add(new Setter(BackgroundProperty, AccentBrush));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(HeightProperty, ButtonHeight));
        style.Setters.Add(new Setter(WidthProperty, ButtonWidth));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        style.Triggers.Add(TemplateTree.CreateTrigger(IsDropDownOpenProperty, true, new Setter(ToolTipService.IsEnabledProperty, false)));
        return style;
    }

    /// <summary>Creates the default template with the triggers for scrolling, galleries, resizing, the shadow and high contrast.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonApplicationMenu)) { Factory = CreateTemplateTree };
        AddDropDownTriggers(template.Triggers, false, false);
        template.Triggers.Add(TemplateTree.CreateTrigger(
            IsDropDownPositionedAboveProperty,
            true,
            new Setter(Grid.RowProperty, 0, ResizeControlName),
            new Setter(Border.BorderThicknessProperty, new Thickness(0, 0, 0, 1), ResizeControlName)));
        template.Triggers.Add(TemplateTree.CreateMultiTrigger(
            [(IsDropDownPositionedAboveProperty, true), (CanUserResizeHorizontallyProperty, true), (CanUserResizeVerticallyProperty, true)],
            new Setter(FrameworkElement.StyleProperty, new DynamicResourceExtension(RibbonResizeThumbStyles.TopRightKey), RibbonMenuItem.ResizeThumbTemplatePartName)));
        AddPopupTriggers(template.Triggers);
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(VisibilityProperty, Visibility.Collapsed, BackgroundCanvasName),
            new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, PopupTemplateName),
            new Setter(SystemDropShadowChrome.ColorProperty, Colors.Transparent, ShadowName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), OuterGridName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), PopupBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), PopupBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), PopupBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), HeaderBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), HeaderBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, HeaderOverlayBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, HeaderOverlayBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), HeaderOverlayBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, MainPaneBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SubmenuTemplateName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey), VerticalBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, VerticalBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, VerticalOverlayBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), FooterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), FooterBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, FooterOverlayBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), FooterOverlayBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, FooterBackgroundOverlayBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), FooterBackgroundOverlayBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), ResizeControlName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), ResizeControlName)));
        return template;
    }

    /// <summary>Creates the style of the toggle buttons: the button of the menu and the button that overlays it in the popup.</summary>
    /// <returns>The style.</returns>
    private static Style CreateToggleButtonStyle()
    {
        var style = new Style(typeof(RibbonToggleButton));
        style.Setters.Add(new Setter(BorderBrushProperty, AccentBrush));
        style.Setters.Add(new Setter(BackgroundProperty, AccentBrush));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(ForegroundProperty, ButtonForeground));
        style.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Press));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(FocusManager.IsFocusScopeProperty, false));
        style.Setters.Add(new Setter(VerticalAlignmentProperty, VerticalAlignment.Bottom));
        TemplateTree.AddToolTipTiming(style);
        var template = new ControlTemplate(typeof(RibbonToggleButton)) { Factory = CreateToggleButtonTree };
        var highlight = new Setter[]
        {
            new(Border.BorderBrushProperty, BorderTint, MiddleBorderName),
            new(Border.BackgroundProperty, ButtonHoverHighlight, MiddleBorderName),
            new(Border.BorderBrushProperty, ButtonHoverInnerHighlight, InnerBorderName),
        };
        template.Triggers.Add(TemplateTree.CreateMultiTrigger([(UIElement.IsKeyboardFocusedProperty, true), (ToggleButton.IsCheckedProperty, false)], highlight));
        template.Triggers.Add(TemplateTree.CreateMultiTrigger([(UIElement.IsMouseOverProperty, true), (ToggleButton.IsCheckedProperty, false)], highlight));
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey), OuterBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), OuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), OuterBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, MiddleBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, MiddleBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), MiddleBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, InnerBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, InnerBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), InnerBorderName),
            new Setter(Shape.StrokeProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), DownArrowName),
            new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey), DownArrowName)));
        style.Setters.Add(new Setter(TemplateProperty, template));
        return style;
    }

    /// <summary>
    /// Creates the style of a separator in the menu: with a label it shows the label on the colors of the ribbon, without one it is a
    /// line across the header and arrow columns.
    /// </summary>
    /// <returns>The style.</returns>
    private static Style CreateSeparatorStyle()
    {
        var style = new Style(typeof(RibbonSeparator));
        style.Setters.Add(new Setter(OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(FocusableProperty, false));
        style.Setters.Add(new Setter(BorderBrushProperty, CreateMenuRibbonBinding(Ribbon.BorderBrushProperty)));
        style.Setters.Add(new Setter(BackgroundProperty, CreateMenuRibbonBinding(Ribbon.BackgroundProperty)));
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
            new Setter(Shape.StrokeProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), SeparatorLineName),
            new Setter(MarginProperty, default(Thickness), SeparatorGridName)));
        var withoutLabel = new Trigger { Property = RibbonSeparator.LabelProperty, Value = null };
        withoutLabel.Setters.Add(new Setter(TemplateProperty, lineTemplate));
        style.Triggers.Add(withoutLabel);
        return style;
    }

    /// <summary>Creates a binding to a property of the ribbon of the nearest menu above the element the binding is evaluated for.</summary>
    /// <param name="property">The property of the ribbon.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateMenuRibbonBinding(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(RibbonApplicationMenu), 1), Path = new("(0).(1)", RibbonProperty, property) };

    /// <summary>Creates a frozen gradient from the top to the bottom, or from the left to the right.</summary>
    /// <param name="direction">0 for a gradient from the top to the bottom, 1 from the left to the right.</param>
    /// <param name="stops">The alpha values of the white color with their offsets.</param>
    /// <returns>The brush.</returns>
    private static LinearGradientBrush CreateGradient(int direction, params (byte Alpha, double Offset)[] stops)
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = direction == 0 ? new(0, 1) : new(1, 0) };
        foreach (var (alpha, offset) in stops)
        {
            // A stop with no alpha is the color transparent, which is not white without alpha.
            brush.GradientStops.Add(new(alpha == 0 ? Colors.Transparent : Color.FromArgb(alpha, 0xFF, 0xFF, 0xFF), offset));
        }

        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the foreground of the toggle button: a radial gradient from gray to white.</summary>
    /// <returns>The frozen brush.</returns>
    private static RadialGradientBrush CreateButtonForeground()
    {
        var brush = new RadialGradientBrush();
        brush.GradientStops.Add(new(Colors.LightGray, 0));
        brush.GradientStops.Add(new(Colors.White, ButtonForegroundStop));
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the geometry of the arrow of the toggle button.</summary>
    /// <returns>The frozen geometry.</returns>
    private static Geometry CreateDownArrowGeometry()
    {
        var geometry = Geometry.Parse(DownArrowData);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Creates the scale of the arrow of the toggle button.</summary>
    /// <returns>The frozen transform.</returns>
    private static ScaleTransform CreateDownArrowTransform()
    {
        var transform = new ScaleTransform(ArrowScale, ArrowScale);
        transform.Freeze();
        return transform;
    }
}
