// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Globalization;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the combo box, which WPF reads from its theme dictionary, and the triggers of its two templates.</content>
public partial class RibbonComboBox
{
    /// <summary>The name of the border around the combo box, which sets the foreground of its text.</summary>
    private const string MainBorderName = "MainBorder";

    /// <summary>The name of the image.</summary>
    private const string ImageName = "Image";

    /// <summary>The name of the grid that holds the label and the box.</summary>
    private const string GridName = "Grid";

    /// <summary>The name of the grid around the label.</summary>
    private const string TwoLineTextPanelName = "TwoLineTextPanel";

    /// <summary>The name of the label.</summary>
    private const string TwoLineTextName = "TwoLineText";

    /// <summary>The name of the rectangle that shows the keyboard focus.</summary>
    private const string FocusVisualName = "FocusVisual";

    /// <summary>The name of the border around the box.</summary>
    private const string BoxBorderName = "Border";

    /// <summary>The name of the template part that shows the selection of a combo box that is not editable.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>The name of the chrome that draws the shadow of the popup.</summary>
    private const string ShadowName = "Shadow";

    /// <summary>The name of the border around the popup.</summary>
    private const string MenuBorderName = "MenuBorder";

    /// <summary>The name of the border that lightens the popup.</summary>
    private const string SubMenuInnerBorderName = "SubMenuInnerBorder";

    /// <summary>The name of the border that holds the thumb that resizes the drop down.</summary>
    private const string ResizeControlName = "ResizeControl";

    /// <summary>The name of the template part that is the popup of the drop down.</summary>
    private const string PopupPartName = "PART_Popup";

    /// <summary>The name of the template part that is the thumb that resizes the drop down.</summary>
    private const string ResizeThumbPartName = "PART_ResizeThumb";

    /// <summary>The name of the template part that is the presenter of the items.</summary>
    private const string ItemsPresenterPartName = "ItemsPresenter";

    /// <summary>The column of the image and of the grid with the label and the box.</summary>
    private const int ContentColumn = 1;

    /// <summary>The row of the grid with the label and the box.</summary>
    private const int ContentRow = 1;

    /// <summary>The number of columns the border around the box spans.</summary>
    private const int BorderColumnSpan = 2;

    /// <summary>The index of the row of the resize control.</summary>
    private const int ResizeRow = 2;

    /// <summary>The width of the selection box in a default style.</summary>
    private const double DefaultSelectionBoxWidth = 80;

    /// <summary>The side of the large image.</summary>
    private const double LargeImageSize = 32;

    /// <summary>The side of the small image.</summary>
    private const double SmallImageSize = 16;

    /// <summary>The smallest width of a combo box with a large image.</summary>
    private const double LargeMinWidth = 44;

    /// <summary>The height of a combo box with a large image.</summary>
    private const double LargeHeight = 66;

    /// <summary>The height of a combo box with a small image or without an image.</summary>
    private const double SmallHeight = 22;

    /// <summary>The smallest height of the grid with the label and the box of a combo box with a large image, which has room for two lines.</summary>
    private const double LargeLabelMinHeight = 26;

    /// <summary>The height of a line of the label.</summary>
    private const double LabelLineHeight = 13;

    /// <summary>The height of the box.</summary>
    private const double BoxHeight = 20;

    /// <summary>The opacity of the image of a disabled combo box.</summary>
    private const double DisabledImageOpacity = 0.5;

    /// <summary>The length of a dash of the rectangle that shows the keyboard focus.</summary>
    private const double DashLength = 1;

    /// <summary>The length of a gap of the rectangle that shows the keyboard focus.</summary>
    private const double DashGap = 2;

    /// <summary>The radius of the corners of the popup.</summary>
    private const double Corner = 2;

    /// <summary>The space the shadow takes on the right and below the popup.</summary>
    private const double ShadowSize = 5;

    /// <summary>The offset of the second stop of the gradient of the toggle button.</summary>
    private const double ToggleGradientLightStop = 0.49;

    /// <summary>The offset where the gradient of the toggle button changes abruptly.</summary>
    private const double ToggleGradientSplitStop = 0.5;

    /// <summary>The horizontal offset of the popup.</summary>
    private const double PopupHorizontalOffset = 1;

    /// <summary>The vertical offset of the popup.</summary>
    private const double PopupVerticalOffset = -1;

    /// <summary>The key of the style of the toggle button of a combo box that is not editable.</summary>
    private static readonly ComponentResourceKey ToggleButtonStyleKey = new(typeof(RibbonComboBox), "ToggleButtonStyle");

    /// <summary>The key of the style of the toggle button of an editable combo box.</summary>
    private static readonly ComponentResourceKey EditableToggleButtonStyleKey = new(typeof(RibbonComboBox), "EditableToggleButtonStyle");

    /// <summary>The key of the style of the text box of an editable combo box.</summary>
    private static readonly ComponentResourceKey EditableTextBoxStyleKey = new(typeof(RibbonComboBox), "EditableTextBoxStyle");

    /// <summary>The margin of the border around the box, of the image and of the label panel.</summary>
    private static readonly Thickness UnitMargin = new(1);

    /// <summary>The margin of the grid with the image, the label and the box.</summary>
    private static readonly Thickness OuterGridMargin = new(1, 0, 1, 0);

    /// <summary>The margin of the label of a combo box with a large image.</summary>
    private static readonly Thickness HorizontalMargin = new(2, 0, 2, 0);

    /// <summary>The margin of the small image and of the label of a combo box with a small image.</summary>
    private static readonly Thickness SmallImageMargin = new(2, 0, 1, 0);

    /// <summary>The border of a combo box in a control group: only the line that separates it from the next control.</summary>
    private static readonly Thickness GroupedBorderThickness = new(0, 0, 1, 0);

    /// <summary>The padding of the combo box.</summary>
    private static readonly Thickness DefaultPadding = new(2, 1, 2, 1);

    /// <summary>The background of a combo box.</summary>
    private static readonly Brush DefaultBackground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xEE, 0xFF, 0xFF, 0xFF));

    /// <summary>The foreground of a disabled combo box.</summary>
    private static readonly Brush DisabledForeground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));

    /// <summary>The background of the box of a disabled combo box.</summary>
    private static readonly Brush DisabledBackground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x90, 0xDE, 0xDE, 0xDE));

    /// <summary>The border of the box of a disabled combo box.</summary>
    private static readonly Brush DisabledBorderBrush = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x90, 0xB1, 0xBB, 0xC6));

    /// <summary>The brush that lightens the popup.</summary>
    private static readonly Brush PopupHighlight = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xF0, 0xFF, 0xFF, 0xFF));

    /// <summary>The color of the shadow of the popup.</summary>
    private static readonly Color ShadowColor = Color.FromArgb(0x71, 0x00, 0x00, 0x00);

    /// <summary>The background of the toggle button while the mouse is over the combo box.</summary>
    private static readonly Brush ToggleMouseOverBackground = CreateToggleMouseOverBackground();

    /// <summary>Creates the default style: a combo box that takes the brushes of its states from its ribbon.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonComboBox));
        style.Resources.Add(MenuItem.SeparatorStyleKey, CreateMenuSeparatorStyle());
        RibbonResizeThumbStyles.AddTo(style.Resources);
        style.Resources.Add(ToggleButtonStyleKey, CreateToggleButtonStyle(false));
        style.Resources.Add(EditableToggleButtonStyleKey, CreateToggleButtonStyle(true));
        style.Resources.Add(EditableTextBoxStyleKey, CreateEditableTextBoxStyle());
        style.Setters.Add(new Setter(BackgroundProperty, DefaultBackground));
        style.Setters.Add(new Setter(BorderBrushProperty, TemplateTree.RibbonValue(BorderBrushProperty)));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(PaddingProperty, DefaultPadding));
        style.Setters.Add(new Setter(AllowDropProperty, true));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(SelectionBoxWidthProperty, DefaultSelectionBoxWidth));
        style.Setters.Add(new Setter(MouseOverBorderBrushProperty, TemplateTree.RibbonValue(BorderBrushProperty)));
        style.Setters.Add(new Setter(MouseOverBackgroundProperty, Brushes.White));
        style.Setters.Add(new Setter(FocusedBorderBrushProperty, TemplateTree.RibbonValue(BorderBrushProperty)));
        style.Setters.Add(new Setter(FocusedBackgroundProperty, Brushes.White));
        style.Setters.Add(new Setter(PressedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.PressedBorderBrushProperty)));
        style.Setters.Add(new Setter(PressedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.PressedBackgroundProperty)));
        TemplateTree.AddToolTipTiming(style);
        style.Setters.Add(new Setter(
            QuickAccessToolBarControlSizeDefinitionProperty,
            RibbonControlSizeDefinition.GetFrozenControlSizeDefinition(RibbonImageSize.Small, false)));
        style.Setters.Add(new Setter(TemplateProperty, CreateTemplate(false)));
        style.Triggers.Add(TemplateTree.CreateTrigger(IsDropDownOpenProperty, true, new Setter(ToolTipService.IsEnabledProperty, false)));
        style.Triggers.Add(TemplateTree.CreateTrigger(IsEditableProperty, true, new Setter(TemplateProperty, CreateTemplate(true))));
        return style;
    }

    /// <summary>Creates the gradient that fills the toggle button while the mouse is over the combo box.</summary>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateToggleMouseOverBackground()
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, 1) };
        brush.GradientStops.Add(new(Color.FromRgb(0xE4, 0xF0, 0xFE), 0));
        brush.GradientStops.Add(new(Color.FromRgb(0xE4, 0xF0, 0xFE), ToggleGradientLightStop));
        brush.GradientStops.Add(new(Color.FromRgb(0xCF, 0xDF, 0xF3), ToggleGradientSplitStop));
        brush.GradientStops.Add(new(Color.FromRgb(0xE8, 0xF1, 0xFD), 1.0));
        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// Creates the template of the combo box with the triggers for the size, the state, the drop down and the high contrast colors. The template of an
    /// editable combo box has a text box where the one of a combo box that is not editable shows the selection.
    /// </summary>
    /// <param name="editable">True to create the template of an editable combo box.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate(bool editable)
    {
        var template = new ControlTemplate(typeof(RibbonComboBox)) { Factory = owner => CreateTemplateTree(owner, editable) };
        AddSizeTriggers(template.Triggers, editable);
        AddStateTriggers(template.Triggers, editable);
        AddDropDownTriggers(template.Triggers);
        AddHighContrastTriggers(template.Triggers, editable);
        return template;
    }

    /// <summary>Adds the triggers that arrange the image, the label and the box for the size the ribbon gives the combo box.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    /// <param name="editable">True for the template of an editable combo box.</param>
    private static void AddSizeTriggers(TriggerCollection triggers, bool editable)
    {
        var imageSize = TemplateTree.SelfBinding(ControlSizeDefinitionProperty, RibbonControlSizeDefinition.ImageSizeProperty);
        var starWidth = TemplateTree.SelfBinding(ControlSizeDefinitionProperty, RibbonControlSizeDefinition.WidthProperty);
        starWidth.Converter = StarWidthConverter.Instance;
        triggers.Add(TemplateTree.CreateDataTrigger(starWidth, true, CreateStarSetters(editable)));
        triggers.Add(TemplateTree.CreateDataTrigger(
            imageSize,
            RibbonImageSize.Large,
            new Setter(MinWidthProperty, LargeMinWidth),
            new Setter(HeightProperty, LargeHeight),
            new Setter(HeightProperty, LargeImageSize, ImageName),
            new Setter(WidthProperty, LargeImageSize, ImageName),
            new Setter(MinHeightProperty, LargeLabelMinHeight, GridName),
            new Setter(RibbonTwoLineText.HasTwoLinesProperty, true, TwoLineTextName)));
        triggers.Add(TemplateTree.CreateDataTrigger(
            imageSize,
            RibbonImageSize.Small,
            new Setter(HeightProperty, SmallHeight),
            new Setter(Image.SourceProperty, TemplateTree.TemplatedParentBinding(SmallImageSourceProperty), ImageName),
            new Setter(HeightProperty, SmallImageSize, ImageName),
            new Setter(WidthProperty, SmallImageSize, ImageName),
            new Setter(HorizontalAlignmentProperty, HorizontalAlignment.Left, ImageName),
            new Setter(MarginProperty, SmallImageMargin, ImageName),
            new Setter(MarginProperty, SmallImageMargin, TwoLineTextName),
            new Setter(RibbonTwoLineText.HasTwoLinesProperty, false, TwoLineTextName),
            new Setter(Grid.ColumnProperty, 0, ImageName),
            new Setter(Grid.RowProperty, ContentRow, ImageName)));
        triggers.Add(TemplateTree.CreateDataTrigger(imageSize, RibbonImageSize.Collapsed, new Setter(VisibilityProperty, Visibility.Collapsed, ImageName)));
        triggers.Add(TemplateTree.CreateDataTrigger(
            TemplateTree.SelfBinding(ControlSizeDefinitionProperty, RibbonControlSizeDefinition.IsLabelVisibleProperty),
            false,
            new Setter(VisibilityProperty, Visibility.Collapsed, TwoLineTextPanelName)));
    }

    /// <summary>Creates the setters of the trigger for a star width: the box takes the room the label and the image leave.</summary>
    /// <param name="editable">True for the template of an editable combo box.</param>
    /// <returns>The setters.</returns>
    private static Setter[] CreateStarSetters(bool editable)
    {
        var hostName = editable ? EditableTextBoxTemplateName : ContentHostName;
        var setters = new List<Setter> { new(WidthProperty, double.NaN, hostName) };
        if (!editable)
        {
            setters.Add(new(HorizontalAlignmentProperty, HorizontalAlignment.Stretch, ContentHostName));
        }

        setters.Add(new(HorizontalAlignmentProperty, HorizontalAlignment.Stretch, GridName));
        return [.. setters];
    }

    /// <summary>Adds the triggers that show the mouse, the focus, the keyboard cues, the disabled state and a control group.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    /// <param name="editable">True for the template of an editable combo box.</param>
    private static void AddStateTriggers(TriggerCollection triggers, bool editable)
    {
        var highContrastOff = (SystemParametersProxy.CreateHighContrastBinding(), false);
        var toggleMouseOver = (CreateElementBinding(ToggleButtonTemplatePartName, IsMouseOverProperty), true);
        var mouseOverSetters = new[]
        {
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(MouseOverBorderBrushProperty), BoxBorderName),
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(MouseOverBackgroundProperty), BoxBorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(MouseOverBorderBrushProperty), ToggleButtonTemplatePartName),
            new Setter(Border.BackgroundProperty, ToggleMouseOverBackground, ToggleButtonTemplatePartName),
        };
        if (editable)
        {
            // The mouse over the toggle button highlights the box alone, while the mouse over the rest of the combo box highlights the toggle button too.
            triggers.Add(TemplateTree.CreateMultiDataTrigger(
                [highContrastOff, (TemplateTree.SelfBinding(IsMouseOverProperty), true), (CreateElementBinding(ToggleButtonTemplatePartName, IsMouseOverProperty), false)],
                mouseOverSetters));
            triggers.Add(TemplateTree.CreateMultiDataTrigger(
                [highContrastOff, toggleMouseOver],
                new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(MouseOverBackgroundProperty), BoxBorderName),
                new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(MouseOverBorderBrushProperty), BoxBorderName)));
            triggers.Add(TemplateTree.CreateMultiDataTrigger(
                [highContrastOff, (CreateElementBinding(EditableTextBoxTemplateName, IsKeyboardFocusedProperty), true)],
                new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(FocusedBackgroundProperty), BoxBorderName),
                new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(FocusedBorderBrushProperty), BoxBorderName),
                new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.MouseOverBorderBrushProperty), ToggleButtonTemplatePartName),
                new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.MouseOverBackgroundProperty), ToggleButtonTemplatePartName)));
        }
        else
        {
            triggers.Add(TemplateTree.CreateMultiDataTrigger([highContrastOff, (TemplateTree.SelfBinding(IsMouseOverProperty), true)], mouseOverSetters));
            triggers.Add(TemplateTree.CreateMultiDataTrigger(
                [highContrastOff, (CreateElementBinding(ToggleButtonTemplatePartName, IsKeyboardFocusedProperty), true)],
                new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(FocusedBackgroundProperty), BoxBorderName),
                new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(FocusedBorderBrushProperty), BoxBorderName)));
        }

        triggers.Add(TemplateTree.CreateTrigger(ShowKeyboardCuesProperty, true, new Setter(VisibilityProperty, Visibility.Visible, FocusVisualName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsEnabledProperty,
            false,
            new Setter(OpacityProperty, DisabledImageOpacity, ImageName),
            new Setter(Border.BackgroundProperty, DisabledBackground, BoxBorderName),
            new Setter(Border.BorderBrushProperty, DisabledBorderBrush, BoxBorderName),
            new Setter(TextElement.ForegroundProperty, DisabledForeground, MainBorderName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsInControlGroupProperty,
            true,
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, Ribbon.BorderBrushProperty), MainBorderName),
            new Setter(Border.BorderThicknessProperty, GroupedBorderThickness, MainBorderName)));
    }

    /// <summary>Adds the triggers for the resizing and the shadow of the drop down.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddDropDownTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateMultiTrigger(
            [(CanUserResizeHorizontallyProperty, true), (CanUserResizeVerticallyProperty, true)],
            new Setter(VisibilityProperty, Visibility.Visible, ResizeControlName)));
        triggers.Add(TemplateTree.CreateMultiTrigger(
            [(CanUserResizeHorizontallyProperty, false), (CanUserResizeVerticallyProperty, true)],
            new Setter(VisibilityProperty, Visibility.Visible, ResizeControlName),
            new Setter(StyleProperty, new DynamicResourceExtension(RibbonResizeThumbStyles.VerticalKey), ResizeThumbPartName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsDropDownPositionedAboveProperty,
            true,
            new Setter(Grid.RowProperty, 0, ResizeControlName),
            new Setter(Border.BorderThicknessProperty, new Thickness(0, 0, 0, 1), ResizeControlName)));
        triggers.Add(TemplateTree.CreateMultiTrigger(
            [(IsDropDownPositionedAboveProperty, true), (CanUserResizeHorizontallyProperty, true), (CanUserResizeVerticallyProperty, true)],
            new Setter(StyleProperty, new DynamicResourceExtension(RibbonResizeThumbStyles.TopRightKey), ResizeThumbPartName)));
        var shadow = new Trigger { SourceName = PopupPartName, Property = Popup.HasDropShadowProperty, Value = true };
        shadow.Setters.Add(new Setter(MarginProperty, new Thickness(0, 0, ShadowSize, ShadowSize), ShadowName));
        shadow.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ShadowColor, ShadowName));
        triggers.Add(shadow);
        var closed = new Trigger { SourceName = PopupPartName, Property = Popup.IsOpenProperty, Value = false };
        closed.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, PopupPartName));
        triggers.Add(closed);
    }

    /// <summary>Adds the triggers that replace the brushes of the application with the system colors under high contrast.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    /// <param name="editable">True for the template of an editable combo box.</param>
    private static void AddHighContrastTriggers(TriggerCollection triggers, bool editable)
    {
        var highContrast = SystemParametersProxy.CreateHighContrastBinding();

        // WPF sets the background of the combo box so that the caret is visible; the text box of RPF takes its caret from the foreground.
        triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(Border.BackgroundProperty, Brushes.Transparent, SubMenuInnerBorderName),
            new Setter(SystemDropShadowChrome.ColorProperty, Colors.Transparent, ShadowName),
            new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, PopupPartName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), MenuBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), MenuBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), ResizeControlName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), ResizeControlName),
            new Setter(BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, BoxBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightBrushKey), BoxBorderName),
            new Setter(Shape.StrokeProperty, new DynamicResourceExtension(SystemColors.WindowFrameBrushKey), FocusVisualName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), MainBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsInControlGroupProperty), true), (highContrast, true)],
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey), MainBorderName)));
        if (editable)
        {
            triggers.Add(TemplateTree.CreateMultiDataTrigger(
                [(highContrast, true), (CreateElementBinding(EditableTextBoxTemplateName, IsKeyboardFocusedProperty), true)],
                new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), ToggleButtonTemplatePartName),
                new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), ToggleButtonTemplatePartName),
                new Setter(ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), ToggleButtonTemplatePartName)));
        }

        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsEnabledProperty), false), (highContrast, true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), MainBorderName)));
    }

    /// <summary>Creates a binding to a property of an element of the template, which a trigger of the template depends on.</summary>
    /// <param name="elementName">The name of the element.</param>
    /// <param name="property">The property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateElementBinding(string elementName, DependencyProperty property) => new() { ElementName = elementName, Path = new(property) };

    /// <summary>Tells whether a width of a size definition is a star width.</summary>
    private sealed class StarWidthConverter : IValueConverter
    {
        /// <summary>Gets the only instance.</summary>
        internal static StarWidthConverter Instance { get; } = new();

        /// <summary>Converts the width of the size definition.</summary>
        /// <param name="value">The width.</param>
        /// <param name="targetType">The type of the target property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>True when the width is a star width.</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is RibbonControlLength { IsStar: true };

        /// <summary>Not supported.</summary>
        /// <param name="value">The value.</param>
        /// <param name="targetType">The type of the source property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>Nothing.</returns>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Gives a column of the template a star width while the width of the size definition is a star width.</summary>
    private sealed class StarColumnConverter : IValueConverter
    {
        /// <summary>Gets the only instance.</summary>
        internal static StarColumnConverter Instance { get; } = new();

        /// <summary>Converts the width of the size definition.</summary>
        /// <param name="value">The width.</param>
        /// <param name="targetType">The type of the target property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>The width of the column.</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            value is RibbonControlLength { IsStar: true } ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;

        /// <summary>Not supported.</summary>
        /// <param name="value">The value.</param>
        /// <param name="targetType">The type of the source property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>Nothing.</returns>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
