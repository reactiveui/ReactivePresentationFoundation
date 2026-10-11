// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the item, which WPF reads from its theme dictionary: the item is a header button and an arrow button side by side.</content>
public partial class RibbonSplitMenuItem
{
    /// <summary>The name of the grid that holds the whole item.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the border that overlays the highlight of the left part.</summary>
    private const string HighlightLeftBorderOverlayName = "HighlightLeftBorderOverlay";

    /// <summary>The name of the border that overlays the highlight of the right part.</summary>
    private const string HighlightRightBorderOverlayName = "HighlightRightBorderOverlay";

    /// <summary>The name of the grid that lightens the side bar.</summary>
    private const string SideBarOverlayName = "SideBarOverlay";

    /// <summary>The name of the image of the item.</summary>
    private const string ImageName = "Image";

    /// <summary>The name of the border around the check mark.</summary>
    private const string CheckMarkBorderName = "CheckMarkBorder";

    /// <summary>The name of the check mark.</summary>
    private const string CheckMarkName = "CheckMark";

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

    /// <summary>The data of the geometry of the arrow of the arrow button.</summary>
    private const string ArrowData = "M 0,0 L 4,3.5 L 0,7 Z";

    /// <summary>The radius of the corners.</summary>
    private const double Corner = 2;

    /// <summary>The smallest width of the column of the images.</summary>
    private const double IconColumnMinWidth = 22;

    /// <summary>The index of the column of the arrow button.</summary>
    private const int ArrowColumn = 2;

    /// <summary>The number of columns the header button and the highlight of the left part span.</summary>
    private const int HeaderColumns = 2;

    /// <summary>The width of the column of the arrow button.</summary>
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

    /// <summary>The geometry of the arrow of the arrow button.</summary>
    private static readonly Geometry ArrowGeometry = CreateGeometry(ArrowData);

    /// <summary>The key of the style the button of the header has in the item.</summary>
    private static readonly ComponentResourceKey HeaderButtonStyleKey = new(typeof(RibbonSplitMenuItem), "HeaderButtonStyle");

    /// <summary>The key of the style the toggle button of the header of a checkable item has.</summary>
    private static readonly ComponentResourceKey HeaderToggleButtonStyleKey = new(typeof(RibbonSplitMenuItem), "HeaderToggleButtonStyle");

    /// <summary>The key of the style the arrow button has.</summary>
    private static readonly ComponentResourceKey ArrowButtonStyleKey = new(typeof(RibbonSplitMenuItem), "ArrowButtonStyle");

    /// <summary>The key of the style a menu gives the scroll viewer around its items.</summary>
    private static readonly ComponentResourceKey MenuScrollViewerKey = new(typeof(FrameworkElement), "MenuScrollViewer");

    /// <summary>The brush that lightens the side bar from the left to the right.</summary>
    private static readonly Brush SideBarHighlight = CreateSideBarHighlight();

    /// <summary>The brush that lightens the popup.</summary>
    private static readonly Brush PopupHighlight = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xF0, 0xFF, 0xFF, 0xFF));

    /// <summary>The brush that lightens the part of the item the mouse is not over.</summary>
    private static readonly Brush PartOverlay = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF));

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

    /// <summary>Creates the default style: a transparent item whose template takes the colors of the ribbon, and the template of a checkable item.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonSplitMenuItem));
        RibbonResizeThumbStyles.AddTo(style.Resources);
        style.Resources.Add(HeaderButtonStyleKey, CreateHeaderStyle<RibbonButton>());
        style.Resources.Add(HeaderToggleButtonStyleKey, CreateHeaderStyle<RibbonToggleButton>());
        style.Resources.Add(ArrowButtonStyleKey, CreateArrowButtonStyle());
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
        style.Setters.Add(new Setter(ToolTipService.IsEnabledProperty, false));
        style.Setters.Add(new Setter(TemplateProperty, CreateTemplate(false)));

        // The header of a checkable item is a toggle button.
        style.Triggers.Add(TemplateTree.CreateTrigger(IsCheckableProperty, true, new Setter(TemplateProperty, CreateTemplate(true))));
        return style;
    }

    /// <summary>Creates the default template.</summary>
    /// <param name="isCheckable">True for the template of a checkable item, whose header is a toggle button.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate(bool isCheckable)
    {
        var template = new ControlTemplate(typeof(RibbonSplitMenuItem)) { Factory = isCheckable ? CreateCheckableTemplateTree : CreateTemplateTree };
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

    /// <summary>Adds the triggers for the check mark, the shadow and the states of the item and its two parts.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddStateTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateTrigger(
            IsCheckedProperty,
            true,
            new Setter(VisibilityProperty, Visibility.Visible, CheckMarkName),
            new Setter(VisibilityProperty, Visibility.Visible, CheckMarkBorderName),
            new Setter(VisibilityProperty, Visibility.Hidden, ImageName)));
        triggers.Add(TemplateTree.CreateTrigger(HasItemsProperty, true, new Setter(VisibilityProperty, Visibility.Visible, ArrowButtonTemplatePart)));
        triggers.Add(TemplateTree.CreateTrigger(ImageSourceProperty, null, new Setter(VisibilityProperty, Visibility.Collapsed, ImageName)));
        triggers.Add(TemplateTree.CreateTrigger(
            HeaderQuickAccessToolBarIdProperty,
            null,
            new Setter(RibbonControlService.CanAddToQuickAccessToolBarDirectlyProperty, false, HeaderButtonTemplatePart)));
        var shadow = new Trigger { SourceName = PopupTemplatePartName, Property = Popup.HasDropShadowProperty, Value = true };
        shadow.Setters.Add(new Setter(MarginProperty, new Thickness(0, 0, ShadowSize, ShadowSize), ShadowName));
        shadow.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ShadowColor, ShadowName));
        triggers.Add(shadow);
        var closed = new Trigger { SourceName = PopupTemplatePartName, Property = Popup.IsOpenProperty, Value = false };
        closed.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, PopupTemplatePartName));
        triggers.Add(closed);
        AddHighlightTriggers(triggers);
        triggers.Add(TemplateTree.CreateTrigger(
            IsCheckedProperty,
            true,
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(CheckedBorderBrushProperty), ArrowButtonTemplatePart)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsPressedProperty,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(PressedBackgroundProperty), HighlightLeftBorderName),
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(PressedBackgroundProperty), HighlightRightBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(PressedBorderBrushProperty), HighlightLeftBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(PressedBorderBrushProperty), HighlightRightBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(PressedBorderBrushProperty), ArrowButtonTemplatePart),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, SideBarBorderTemplatePartName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SideBarBorderTemplatePartName),
            new Setter(Panel.BackgroundProperty, Brushes.Transparent, SideBarOverlayName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsEnabledProperty,
            false,
            new Setter(OpacityProperty, DisabledOpacity, ArrowButtonTemplatePart),
            new Setter(TextElement.ForegroundProperty, DisabledForeground, ArrowButtonTemplatePart)));
        triggers.Add(CreateSourceTrigger(
            HeaderButtonTemplatePart,
            IsEnabledProperty,
            false,
            new Setter(OpacityProperty, DisabledOpacity, ImageName),
            new Setter(OpacityProperty, DisabledOpacity, CheckMarkBorderName),
            new Setter(TextElement.ForegroundProperty, DisabledForeground, HeaderButtonTemplatePart)));
    }

    /// <summary>Adds the triggers that highlight the parts of the item the mouse or the focus is on.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddHighlightTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateTrigger(
            IsHighlightedProperty,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(MouseOverBackgroundProperty), HighlightRightBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(MouseOverBorderBrushProperty), HighlightRightBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(MouseOverBorderBrushProperty), ArrowButtonTemplatePart),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, SideBarBorderTemplatePartName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SideBarBorderTemplatePartName),
            new Setter(Panel.BackgroundProperty, Brushes.Transparent, SideBarOverlayName)));
        triggers.Add(CreateMultiSourceTrigger(
            [(null, IsHighlightedProperty, true), (HeaderButtonTemplatePart, IsEnabledProperty, true)],
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(MouseOverBackgroundProperty), HighlightLeftBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(MouseOverBorderBrushProperty), HighlightLeftBorderName)));
        triggers.Add(CreateMultiSourceTrigger(
            [(null, IsHighlightedProperty, true), (ArrowButtonTemplatePart, VisibilityProperty, Visibility.Visible)],
            new Setter(Border.BackgroundProperty, PartOverlay, HighlightRightBorderOverlayName)));
        triggers.Add(TemplateTree.CreateTrigger(IsSubmenuOpenProperty, true, new Setter(Border.BackgroundProperty, Brushes.Transparent, HighlightRightBorderOverlayName)));
        triggers.Add(CreateMultiSourceTrigger(
            [
                (null, IsHighlightedProperty, true),
                (null, IsMouseOverProperty, true),
                (HeaderButtonTemplatePart, IsMouseOverProperty, false),
                (ArrowButtonTemplatePart, VisibilityProperty, Visibility.Visible),
            ],
            new Setter(Border.BackgroundProperty, PartOverlay, HighlightLeftBorderOverlayName)));
    }

    /// <summary>Adds the triggers for high contrast, which replace the colors of the ribbon with the colors of the system.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddHighContrastTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(VisibilityProperty, Visibility.Collapsed, BackgroundCanvasName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), MainGridName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), ArrowButtonTemplatePart),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), HighlightLeftBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), HighlightRightBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, HighlightLeftBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, HighlightRightBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, HighlightLeftBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, HighlightRightBorderName),
            new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, PopupTemplatePartName),
            new Setter(SystemDropShadowChrome.ColorProperty, Colors.Transparent, ShadowName),
            new Setter(Panel.BackgroundProperty, Brushes.Transparent, SideBarOverlayName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), ResizeControlName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), ResizeControlName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SideBarBorderTemplatePartName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), SideBarBorderTemplatePartName),
            new Setter(ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), SubMenuScrollViewerTemplatePartName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), MenuBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), MenuBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SubMenuInnerBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), SubMenuInnerBorderName),
            new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), CheckMarkName),
            new Setter(Shapes.Path.DataProperty, HighContrastCheckMarkGeometry, CheckMarkName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), CheckMarkBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), CheckMarkBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.WindowFrameBrushKey), CheckMarkBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsHighlightedProperty), true), HighContrast(true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), MainGridName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), ArrowButtonTemplatePart),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), ArrowButtonTemplatePart),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), HighlightLeftBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), HighlightRightBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), HighlightLeftBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), HighlightRightBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, SideBarBorderTemplatePartName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsCheckedProperty), true), HighContrast(true)],
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), ArrowButtonTemplatePart)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(ElementBinding(ArrowButtonTemplatePart, ToggleButton.IsCheckedProperty), true), (TemplateTree.SelfBinding(IsHighlightedProperty), true), HighContrast(true)],
            new Setter(BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), ArrowButtonTemplatePart)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsEnabledProperty), false), HighContrast(true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), ArrowButtonTemplatePart)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(ElementBinding(HeaderButtonTemplatePart, IsEnabledProperty), false), HighContrast(true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), HeaderButtonTemplatePart),
            new Setter(OpacityProperty, 1.0, CheckMarkBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), CheckMarkBorderName),
            new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), CheckMarkName)));
    }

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

    /// <summary>Creates a trigger that is active while every one of its conditions holds, each on the item or on a part of the template.</summary>
    /// <param name="conditions">The names of the parts, which are null for the item, the properties and the values.</param>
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

    /// <summary>Creates the condition of a trigger on the high contrast setting of the desktop.</summary>
    /// <param name="value">The value of the setting the trigger is active for.</param>
    /// <returns>The binding with its value.</returns>
    private static (Binding Binding, object Value) HighContrast(bool value) => (SystemParametersProxy.CreateHighContrastBinding(), value);

    /// <summary>Creates a binding to a property of a part of the template.</summary>
    /// <param name="elementName">The name of the part.</param>
    /// <param name="property">The property.</param>
    /// <returns>The binding.</returns>
    private static Binding ElementBinding(string elementName, DependencyProperty property) => new() { ElementName = elementName, Path = new(property) };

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
}
