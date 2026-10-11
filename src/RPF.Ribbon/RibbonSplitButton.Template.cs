// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using Microsoft.Windows.Themes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the button, which WPF reads from its theme dictionary: the button is a header button and a toggle button side by side or one above the other.</content>
public partial class RibbonSplitButton
{
    /// <summary>The name of the grid that holds the whole button.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the border that draws the background of the button.</summary>
    private const string OuterBorderName = "OuterBorder";

    /// <summary>The name of the border with the inner highlight.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The name of the panel that stacks the two parts.</summary>
    private const string StackPanelName = "StackPanel";

    /// <summary>The name of the border behind the toggle button, which shows the highlight when the header button is disabled.</summary>
    private const string UnderlayBorderName = "UnderlayBorder";

    /// <summary>The name of the border that draws the bottom edge of the checked state in high contrast.</summary>
    private const string OverlayBottomBorderName = "OverlayBottomBorder";

    /// <summary>The name of the border that draws the top edge of the checked state in high contrast.</summary>
    private const string OverlayTopBorderName = "OverlayTopBorder";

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

    /// <summary>The data of the geometry of the arrow of the toggle button.</summary>
    private const string ArrowData = "M 0 0 L 2.5 3 L 5 0 Z";

    /// <summary>The radius of the corners.</summary>
    private const double Corner = 2;

    /// <summary>The space the shadow takes on the right and below the popup.</summary>
    private const double ShadowSize = 5;

    /// <summary>The smallest width of a large button.</summary>
    private const double LargeMinWidth = 44;

    /// <summary>The height of the header button of a large button.</summary>
    private const double LargeHeaderHeight = 37;

    /// <summary>The height of the toggle button of a large button.</summary>
    private const double LargeToggleHeight = 29;

    /// <summary>The opacity of the underlay of the toggle button.</summary>
    private const double UnderlayOpacity = 0.5;

    /// <summary>The smallest width of the column of the images of a separator.</summary>
    private const double IconColumnMinWidth = 22;

    /// <summary>The width of the column of the arrows of a separator.</summary>
    private const double ArrowColumnWidth = 14;

    /// <summary>The number of columns the line of a separator spans.</summary>
    private const int LineColumns = 2;

    /// <summary>The row of the resize control below the items.</summary>
    private const int ResizeRow = 2;

    /// <summary>The first stop of the highlight of the side bar.</summary>
    private const double SideBarSecondStop = 0.4;

    /// <summary>The second stop of the highlight of the side bar.</summary>
    private const double SideBarThirdStop = 0.8;

    /// <summary>The height of the border that draws the bottom edge of the checked state in high contrast.</summary>
    private const double OverlayBottomHeight = 2;

    /// <summary>The first stop of the inner highlight.</summary>
    private const double InnerFirstStop = 0.19;

    /// <summary>The second stop of the inner highlight.</summary>
    private const double InnerSecondStop = 0.39;

    /// <summary>The third stop of the inner highlight.</summary>
    private const double InnerThirdStop = 0.79;

    /// <summary>The geometry of the arrow of the toggle button.</summary>
    private static readonly Geometry ArrowGeometry = CreateGeometry(ArrowData);

    /// <summary>The key of the style a menu gives the scroll viewer around its items.</summary>
    private static readonly ComponentResourceKey MenuScrollViewerKey = new(typeof(FrameworkElement), "MenuScrollViewer");

    /// <summary>The brush that lightens the side bar of a separator from the left to the right.</summary>
    private static readonly Brush SideBarHighlight = CreateSideBarHighlight();

    /// <summary>The brush that lightens the inner border of the button while the mouse is over it.</summary>
    private static readonly Brush InnerHighlight = CreateInnerHighlight();

    /// <summary>The brush that lightens the popup.</summary>
    private static readonly Brush PopupHighlight = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xF0, 0xFF, 0xFF, 0xFF));

    /// <summary>The foreground of the text of a disabled button.</summary>
    private static readonly Brush DisabledForeground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));

    /// <summary>The color of the shadow of the popup.</summary>
    private static readonly Color ShadowColor = Color.FromArgb(0x71, 0x00, 0x00, 0x00);

    /// <summary>The padding of the button.</summary>
    private static readonly Thickness ButtonPadding = new(2, 0, 2, 0);

    /// <summary>The margin of the large image of the header button.</summary>
    private static readonly Thickness LargeImageMargin = new(1, 1, 1, 0);

    /// <summary>The margin of the line of a separator.</summary>
    private static readonly Thickness SeparatorLineMargin = new(2, 0, 0, 0);

    /// <summary>The margin of the text of a separator.</summary>
    private static readonly Thickness SeparatorTextMargin = new(2, 1, 2, 1);

    /// <summary>The margin that lets the side bar of a separator touch the side bars of its neighbors.</summary>
    private static readonly Thickness SideBarMargin = new(0, -1, 0, -1);

    /// <summary>Creates the default style: a transparent button whose templates take the colors of the ribbon, and the template of a checkable button.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonSplitButton));
        style.Resources.Add(MenuItem.SeparatorStyleKey, CreateSeparatorStyle());
        RibbonResizeThumbStyles.AddTo(style.Resources);
        style.Setters.Add(new Setter(BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(PaddingProperty, ButtonPadding));
        style.Setters.Add(new Setter(MouseOverBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBorderBrushProperty)));
        style.Setters.Add(new Setter(MouseOverBackgroundProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBackgroundProperty)));
        style.Setters.Add(new Setter(PressedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.PressedBorderBrushProperty)));
        style.Setters.Add(new Setter(PressedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.PressedBackgroundProperty)));
        style.Setters.Add(new Setter(CheckedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.CheckedBorderBrushProperty)));
        style.Setters.Add(new Setter(CheckedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.CheckedBackgroundProperty)));
        style.Setters.Add(new Setter(FocusedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.FocusedBorderBrushProperty)));
        style.Setters.Add(new Setter(FocusedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.FocusedBackgroundProperty)));
        TemplateTree.AddToolTipTiming(style);
        style.Setters.Add(new Setter(ToolTipService.IsEnabledProperty, false));
        style.Setters.Add(new Setter(
            QuickAccessToolBarControlSizeDefinitionProperty,
            RibbonControlSizeDefinition.GetFrozenControlSizeDefinition(RibbonImageSize.Small, false)));
        style.Setters.Add(new Setter(TemplateProperty, CreateTemplate(false)));

        // The header part of a checkable button is a toggle button.
        style.Triggers.Add(TemplateTree.CreateTrigger(IsCheckableProperty, true, new Setter(TemplateProperty, CreateTemplate(true))));
        return style;
    }

    /// <summary>Creates a template with the triggers for the scrolling, the galleries, the sizes, the states and high contrast.</summary>
    /// <param name="isCheckable">True for the template of a checkable button, whose header part is a toggle button.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate(bool isCheckable)
    {
        var template = new ControlTemplate(typeof(RibbonSplitButton)) { Factory = isCheckable ? CreateCheckableTemplateTree : CreateTemplateTree };
        AddDropDownTriggers(template.Triggers);
        AddSizeTriggers(template.Triggers, isCheckable);
        AddStateTriggers(template.Triggers);
        AddDropDownResizeTriggers(template.Triggers);
        AddHighContrastTriggers(template.Triggers, isCheckable);
        return template;
    }

    /// <summary>Adds the triggers for the scrolling, the tooltips and the galleries.</summary>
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
            IsDropDownOpenProperty,
            true,
            new Setter(ToolTipService.IsEnabledProperty, false, HeaderButtonTemplatePartName),
            new Setter(ToolTipService.IsEnabledProperty, false, ToggleButtonTemplatePartName)));
        triggers.Add(TemplateTree.CreateTrigger(
            HasGalleryProperty,
            true,
            new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled, SubMenuScrollViewerTemplatePartName),
            new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled, SubMenuScrollViewerTemplatePartName)));
    }

    /// <summary>Adds the triggers that arrange the two parts for the size and the label position of the button.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    /// <param name="isCheckable">True when the header part is a toggle button, which fills the height of a large button.</param>
    private static void AddSizeTriggers(TriggerCollection triggers, bool isCheckable)
    {
        var imageSize = TemplateTree.SelfBinding(ControlSizeDefinitionProperty, RibbonControlSizeDefinition.ImageSizeProperty);
        var labelVisible = TemplateTree.SelfBinding(ControlSizeDefinitionProperty, RibbonControlSizeDefinition.IsLabelVisibleProperty);
        var labelPosition = TemplateTree.SelfBinding(LabelPositionProperty);
        var large = TemplateTree.CreateDataTrigger(
            imageSize,
            RibbonImageSize.Large,
            new Setter(MinWidthProperty, LargeMinWidth),
            new Setter(HeightProperty, LargeHeaderHeight, HeaderButtonTemplatePartName),
            new Setter(HeightProperty, LargeToggleHeight, ToggleButtonTemplatePartName),
            new Setter(RibbonTwoLineText.HasTwoLinesProperty, true, ToggleButtonTemplatePartName),
            new Setter(StackPanel.OrientationProperty, Orientation.Vertical, StackPanelName),
            new Setter(RibbonControlService.CornerRadiusProperty, new CornerRadius(Corner, Corner, 0, 0), HeaderButtonTemplatePartName),
            new Setter(RibbonControlService.CornerRadiusProperty, new CornerRadius(0, 0, Corner, Corner), ToggleButtonTemplatePartName));
        if (isCheckable)
        {
            large.Setters.Add(new Setter(VerticalContentAlignmentProperty, VerticalAlignment.Stretch, HeaderButtonTemplatePartName));
        }

        triggers.Add(large);
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(imageSize, RibbonImageSize.Large), (labelVisible, true)],
            Size(ToggleButtonTemplatePartName, RibbonImageSize.Collapsed, true)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(imageSize, RibbonImageSize.Small), (labelVisible, false)],
            Size(HeaderButtonTemplatePartName, RibbonImageSize.Small, false)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(imageSize, RibbonImageSize.Small), (labelVisible, true), (labelPosition, RibbonSplitButtonLabelPosition.DropDown)],
            Size(HeaderButtonTemplatePartName, RibbonImageSize.Small, false),
            Size(ToggleButtonTemplatePartName, RibbonImageSize.Collapsed, true)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(imageSize, RibbonImageSize.Small), (labelVisible, true), (labelPosition, RibbonSplitButtonLabelPosition.Header)],
            Size(HeaderButtonTemplatePartName, RibbonImageSize.Small, true)));
        triggers.Add(TemplateTree.CreateDataTrigger(
            TemplateTree.SelfBinding(IsInQuickAccessToolBarProperty),
            true,
            new Setter(HeightProperty, double.NaN, HeaderButtonTemplatePartName),
            new Setter(HeightProperty, double.NaN, ToggleButtonTemplatePartName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(imageSize, RibbonImageSize.Collapsed), (labelVisible, false)],
            Size(HeaderButtonTemplatePartName, RibbonImageSize.Collapsed, false)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(imageSize, RibbonImageSize.Collapsed), (labelVisible, true), (labelPosition, RibbonSplitButtonLabelPosition.DropDown)],
            Size(HeaderButtonTemplatePartName, RibbonImageSize.Collapsed, false),
            Size(ToggleButtonTemplatePartName, RibbonImageSize.Collapsed, true)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(imageSize, RibbonImageSize.Collapsed), (labelVisible, true), (labelPosition, RibbonSplitButtonLabelPosition.Header)],
            Size(HeaderButtonTemplatePartName, RibbonImageSize.Collapsed, true)));
    }

    /// <summary>Adds the triggers for the mouse, the focus, the checked state and the control group.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddStateTriggers(TriggerCollection triggers)
    {
        triggers.Add(CreateSourceTrigger(
            HeaderButtonTemplatePartName,
            IsMouseOverProperty,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(MouseOverBackgroundProperty), OuterBorderName),
            new Setter(Border.BackgroundProperty, InnerHighlight, InnerBorderName),
            new Setter(BorderBrushProperty, TemplateTree.TemplatedParentBinding(MouseOverBorderBrushProperty), ToggleButtonTemplatePartName)));
        triggers.Add(CreateMultiSourceTrigger(
            [(ToggleButtonTemplatePartName, IsMouseOverProperty, true), (HeaderButtonTemplatePartName, IsEnabledProperty, true)],
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(MouseOverBackgroundProperty), OuterBorderName),
            new Setter(Border.BackgroundProperty, InnerHighlight, InnerBorderName),
            new Setter(BorderBrushProperty, TemplateTree.TemplatedParentBinding(MouseOverBorderBrushProperty), HeaderButtonTemplatePartName)));
        triggers.Add(CreateSourceTrigger(
            ToggleButtonTemplatePartName,
            IsKeyboardFocusedProperty,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(FocusedBackgroundProperty), OuterBorderName),
            new Setter(BorderBrushProperty, TemplateTree.TemplatedParentBinding(FocusedBorderBrushProperty), HeaderButtonTemplatePartName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsCheckedProperty,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(CheckedBackgroundProperty), OuterBorderName),
            new Setter(BorderBrushProperty, TemplateTree.TemplatedParentBinding(CheckedBorderBrushProperty), ToggleButtonTemplatePartName)));
        triggers.Add(CreateSourceTrigger(
            ToggleButtonTemplatePartName,
            ToggleButton.IsCheckedProperty,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(CheckedBackgroundProperty), OuterBorderName),
            new Setter(Border.BackgroundProperty, InnerHighlight, InnerBorderName),
            new Setter(BorderBrushProperty, TemplateTree.TemplatedParentBinding(CheckedBorderBrushProperty), HeaderButtonTemplatePartName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsInControlGroupProperty,
            true,
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BorderBrushProperty), OuterBorderName),
            new Setter(Border.BorderThicknessProperty, new Thickness(0, 0, 1, 0), OuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), OuterBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), InnerBorderName),
            new Setter(RibbonControlService.CornerRadiusProperty, default(CornerRadius), ToggleButtonTemplatePartName),
            new Setter(RibbonControlService.CornerRadiusProperty, default(CornerRadius), HeaderButtonTemplatePartName)));
    }

    /// <summary>Adds the triggers for the resizing of the drop down, the shadow and the disabled states.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddDropDownResizeTriggers(TriggerCollection triggers)
    {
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
        triggers.Add(TemplateTree.CreateTrigger(
            HeaderQuickAccessToolBarIdProperty,
            null,
            new Setter(RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty, false, HeaderButtonTemplatePartName)));
        var shadow = new Trigger { SourceName = PopupTemplatePartName, Property = Popup.HasDropShadowProperty, Value = true };
        shadow.Setters.Add(new Setter(MarginProperty, new Thickness(0, 0, ShadowSize, ShadowSize), ShadowName));
        shadow.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ShadowColor, ShadowName));
        triggers.Add(shadow);
        var closed = new Trigger { SourceName = PopupTemplatePartName, Property = Popup.IsOpenProperty, Value = false };
        closed.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, PopupTemplatePartName));
        triggers.Add(closed);
        triggers.Add(CreateMultiSourceTrigger(
            [(HeaderButtonTemplatePartName, IsEnabledProperty, false), (null, IsMouseOverProperty, true)],
            new Setter(BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BorderBrushProperty), HeaderButtonTemplatePartName),
            new Setter(VisibilityProperty, Visibility.Visible, UnderlayBorderName),
            new Setter(BorderBrushProperty, TemplateTree.TemplatedParentBinding(MouseOverBorderBrushProperty), ToggleButtonTemplatePartName)));
        triggers.Add(TemplateTree.CreateTrigger(IsEnabledProperty, false, new Setter(TextElement.ForegroundProperty, DisabledForeground, MainGridName)));
    }

    /// <summary>Creates the setter that gives a part the size definition for an image size and a label.</summary>
    /// <param name="partName">The name of the part.</param>
    /// <param name="imageSize">The image size.</param>
    /// <param name="isLabelVisible">Whether the label is visible.</param>
    /// <returns>The setter.</returns>
    private static Setter Size(string partName, RibbonImageSize imageSize, bool isLabelVisible) =>
        new(RibbonControlService.ControlSizeDefinitionProperty, RibbonControlSizeDefinition.GetFrozenControlSizeDefinition(imageSize, isLabelVisible), partName);

    /// <summary>Creates a trigger on a property of a part of the template.</summary>
    /// <param name="sourceName">The name of the part.</param>
    /// <param name="property">The property.</param>
    /// <param name="value">The value the trigger is active for.</param>
    /// <param name="setters">The setters of the trigger.</param>
    /// <returns>The trigger.</returns>
    private static Trigger CreateSourceTrigger(string sourceName, DependencyProperty property, object value, params Setter[] setters)
    {
        var trigger = new Trigger { SourceName = sourceName, Property = property, Value = value };
        foreach (var setter in setters)
        {
            trigger.Setters.Add(setter);
        }

        return trigger;
    }

    /// <summary>Creates a trigger that is active while every one of its conditions holds, each on the button or on a part of the template.</summary>
    /// <param name="conditions">The names of the parts, which are null for the button, the properties and the values.</param>
    /// <param name="setters">The setters of the trigger.</param>
    /// <returns>The trigger.</returns>
    private static MultiTrigger CreateMultiSourceTrigger((string SourceName, DependencyProperty Property, object Value)[] conditions, params Setter[] setters)
    {
        var trigger = new MultiTrigger();
        foreach (var (sourceName, property, value) in conditions)
        {
            trigger.Conditions.Add(sourceName is null ? new(property, value) : new Condition(property, value, sourceName));
        }

        foreach (var setter in setters)
        {
            trigger.Setters.Add(setter);
        }

        return trigger;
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

    /// <summary>Creates the brush that lightens the side bar of a separator from the left to the right.</summary>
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

    /// <summary>Creates the brush that lightens the inner border of the button from the top to the bottom.</summary>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateInnerHighlight()
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, 1) };
        brush.GradientStops.Add(new(Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), 0));
        brush.GradientStops.Add(new(Color.FromArgb(0xAA, 0xFF, 0xFF, 0xFF), InnerFirstStop));
        brush.GradientStops.Add(new(Color.FromArgb(0x77, 0xFF, 0xFF, 0xFF), InnerSecondStop));
        brush.GradientStops.Add(new(Color.FromArgb(0x77, 0xFF, 0xFF, 0xFF), InnerSecondStop));
        brush.GradientStops.Add(new(Color.FromArgb(0xAA, 0xFF, 0xFF, 0xFF), InnerThirdStop));
        brush.GradientStops.Add(new(Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), 1));
        brush.Freeze();
        return brush;
    }
}
