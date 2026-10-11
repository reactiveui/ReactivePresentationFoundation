// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The styles of the Aero2 theme dictionary for <see cref="ComboBox"/> (the template of an editable one and the template of one that is not),
/// the toggle button of its drop-down arrow, the text box of an editable one and <see cref="ComboBoxItem"/>, with their brushes.
/// </summary>
internal static class ComboBoxStyles
{
    /// <summary>The name of the root grid of the templates.</summary>
    internal const string TemplateRootName = "templateRoot";

    /// <summary>The name of the popup that shows the drop-down.</summary>
    internal const string PopupName = "PART_Popup";

    /// <summary>The name of the text box of an editable combo box.</summary>
    internal const string EditableTextBoxName = "PART_EditableTextBox";

    /// <summary>The name of the toggle button that opens the drop-down.</summary>
    internal const string ToggleButtonName = "toggleButton";

    /// <summary>The name of the presenter of the selected item.</summary>
    internal const string ContentPresenterName = "contentPresenter";

    /// <summary>The name of the shadow chrome around the drop-down.</summary>
    internal const string ShadowName = "shadow";

    /// <summary>The name of the border of the drop-down.</summary>
    internal const string DropDownBorderName = "DropDownBorder";

    /// <summary>The name of the scroll viewer of the drop-down.</summary>
    internal const string DropDownScrollViewerName = "DropDownScrollViewer";

    /// <summary>The name of the presenter of the items in the drop-down.</summary>
    internal const string ItemsPresenterName = "ItemsPresenter";

    /// <summary>The name of the rectangle that keeps the drop-down opaque.</summary>
    internal const string OpaqueRectName = "OpaqueRect";

    /// <summary>The name of the border around the text box of an editable combo box.</summary>
    internal const string EditableBorderName = "Border";

    /// <summary>The name of the border of the toggle button.</summary>
    internal const string ToggleRootName = "templateRoot";

    /// <summary>The name of the part of the toggle button that holds the arrow.</summary>
    internal const string SplitBorderName = "splitBorder";

    /// <summary>The name of the arrow of the toggle button.</summary>
    internal const string ArrowName = "Arrow";

    /// <summary>The name of the border of the template of an item.</summary>
    internal const string ItemBorderName = "Bd";

    /// <summary>The height of the drop-down while the combo box has no items.</summary>
    internal const double EmptyDropDownHeight = 95;

    /// <summary>The opacity of a disabled editable combo box.</summary>
    internal const double DisabledOpacity = 0.56;

    /// <summary>The geometry of the arrow of the toggle button.</summary>
    private const string ArrowData = "F1 M 0,0 L 2.667,2.66665 L 5.3334,0 L 5.3334,-1.78168 L 2.6667,0.88501 L0,-1.78168 L0,0 Z";

    /// <summary>The margin of the focus rectangle that the unused focus visual of an editable combo box draws.</summary>
    private const string EditableFocusMargin = "4,4,21,4";

    /// <summary>The margin of the drop-down of a combo box that has a drop shadow.</summary>
    private const string ShadowMargin = "0,0,5,5";

    /// <summary>The color of the drop shadow.</summary>
    private const string ShadowColor = "#71000000";

    /// <summary>The padding of a combo box that is not editable.</summary>
    private const string Padding = "6,3,5,3";

    /// <summary>The padding of an editable combo box.</summary>
    private const double EditablePadding = 2;

    /// <summary>The padding of an item.</summary>
    private const string ItemPadding = "4,1";

    /// <summary>The margin of the popup of a combo box that is not editable.</summary>
    private const double PopupMargin = 1;

    /// <summary>The number of columns the popup and the toggle button span.</summary>
    private const int SpannedColumns = 2;

    /// <summary>The dashes of the focus rectangle.</summary>
    private const string FocusDashes = "1 2";

    /// <summary>The color white.</summary>
    private const string White = "#FFFFFFFF";

    /// <summary>The color black.</summary>
    private const string Black = "#FF000000";

    /// <summary>The light blue of the border of a toggle button under the mouse.</summary>
    private const string LightBlue = "#FF7EB4EA";

    /// <summary>The blue of the border of a pressed toggle button.</summary>
    private const string Blue = "#FF569DE5";

    /// <summary>The color of the arrow of a disabled toggle button.</summary>
    private const string DisabledGray = "#FFBFBFBF";

    /// <summary>The blue of the brushes of an item.</summary>
    private const string ItemBlue = "#FF26A0DA";

    /// <summary>The clear color.</summary>
    private const string Clear = "Transparent";

    /// <summary>Gets the gradient of the toggle button (ñ).</summary>
    internal static LinearGradientBrush ToggleBackground { get; } = CreateGradient("#FFF0F0F0", "#FFE5E5E5");

    /// <summary>Gets the border of the toggle button (ò).</summary>
    internal static SolidColorBrush ToggleBorder { get; } = ThemeParts.CreateBrush("#FFACACAC");

    /// <summary>Gets the arrow of the toggle button (ó).</summary>
    internal static SolidColorBrush ArrowFill { get; } = ThemeParts.CreateBrush("#FF606060");

    /// <summary>Gets the background of the editable toggle button (ô).</summary>
    internal static SolidColorBrush EditableBackground { get; } = ThemeParts.CreateBrush(White);

    /// <summary>Gets the border of the editable toggle button (õ).</summary>
    internal static SolidColorBrush EditableBorder { get; } = ThemeParts.CreateBrush("#FFABADB3");

    /// <summary>Gets the clear brush of the split border (ö, ÷, ċ and Č).</summary>
    internal static SolidColorBrush ClearBrush { get; } = ThemeParts.CreateBrush(Clear);

    /// <summary>Gets the gradient of the toggle button under the mouse (ø).</summary>
    internal static LinearGradientBrush MouseOverBackground { get; } = CreateGradient("#FFECF4FC", "#FFDCECFC");

    /// <summary>Gets the border of the toggle button under the mouse (ù).</summary>
    internal static SolidColorBrush MouseOverBorder { get; } = ThemeParts.CreateBrush(LightBlue);

    /// <summary>Gets the gradient of the split border under the mouse (ý).</summary>
    internal static LinearGradientBrush MouseOverSplit { get; } = CreateGradient("#FFEBF4FC", "#FFDCECFC");

    /// <summary>Gets the gradient of the pressed toggle button (ÿ).</summary>
    internal static LinearGradientBrush PressedBackground { get; } = CreateGradient("#FFDAECFC", "#FFC4E0FC");

    /// <summary>Gets the border of the pressed toggle button (Ā).</summary>
    internal static SolidColorBrush PressedBorder { get; } = ThemeParts.CreateBrush(Blue);

    /// <summary>Gets the gradient of the split border of a pressed toggle button (Ą).</summary>
    internal static LinearGradientBrush PressedSplit { get; } = CreateGradient("#FFDAEBFC", "#FFC4E0FC");

    /// <summary>Gets the background of a disabled toggle button (Ć).</summary>
    internal static SolidColorBrush DisabledBackground { get; } = ThemeParts.CreateBrush("#FFF0F0F0");

    /// <summary>Gets the border of a disabled toggle button (ć).</summary>
    internal static SolidColorBrush DisabledBorder { get; } = ThemeParts.CreateBrush("#FFD9D9D9");

    /// <summary>Gets the arrow of a disabled toggle button (Ĉ).</summary>
    internal static SolidColorBrush DisabledArrow { get; } = ThemeParts.CreateBrush(DisabledGray);

    /// <summary>Gets the black of the arrow under the mouse and of the pressed arrow (ú and ā).</summary>
    internal static SolidColorBrush ArrowActive { get; } = ThemeParts.CreateBrush(Black);

    /// <summary>Gets the white of the background of a hovered or pressed editable toggle button (û, Ă and ĉ).</summary>
    internal static SolidColorBrush OpaqueWhite { get; } = ThemeParts.CreateBrush(White);

    /// <summary>Gets the border of a disabled editable toggle button (Ċ).</summary>
    internal static SolidColorBrush EditableDisabledBorder { get; } = ThemeParts.CreateBrush(DisabledGray);

    /// <summary>Gets the background of an item under the mouse (đ).</summary>
    internal static SolidColorBrush ItemMouseOverBackground { get; } = ThemeParts.CreateBrush("#1F26A0DA");

    /// <summary>Gets the border of an item under the mouse (Ē).</summary>
    internal static SolidColorBrush ItemMouseOverBorder { get; } = ThemeParts.CreateBrush("#A826A0DA");

    /// <summary>Gets the background of a selected item that has the focus (ē).</summary>
    internal static SolidColorBrush ItemFocusedBackground { get; } = ThemeParts.CreateBrush("#3D26A0DA");

    /// <summary>Gets the border of a selected item that has the focus (Ĕ, ę and ě).</summary>
    internal static SolidColorBrush ItemFocusedBorder { get; } = ThemeParts.CreateBrush(ItemBlue);

    /// <summary>Gets the background of a selected item under the mouse (ĕ).</summary>
    internal static SolidColorBrush ItemSelectedMouseOverBackground { get; } = ThemeParts.CreateBrush("#2E0080FF");

    /// <summary>Gets the border of a selected item under the mouse (Ė).</summary>
    internal static SolidColorBrush ItemSelectedMouseOverBorder { get; } = ThemeParts.CreateBrush("#99006CD9");

    /// <summary>Gets the background of a selected item (ė).</summary>
    internal static SolidColorBrush ItemSelectedBackground { get; } = ThemeParts.CreateBrush("#3DDADADA");

    /// <summary>Gets the border of a selected item (Ę).</summary>
    internal static SolidColorBrush ItemSelectedBorder { get; } = ThemeParts.CreateBrush("#FFDADADA");

    /// <summary>Gets the background of an item under the mouse that has the focus (Ě).</summary>
    internal static SolidColorBrush ItemFocusedMouseOverBackground { get; } = ThemeParts.CreateBrush("#5426A0DA");

    /// <summary>Adds the brushes and the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add("ï", CreateEditableFocusVisual());
        dictionary.Add("ñ", ToggleBackground);
        dictionary.Add("ò", ToggleBorder);
        dictionary.Add("ó", ArrowFill);
        dictionary.Add("ô", EditableBackground);
        dictionary.Add("õ", EditableBorder);
        dictionary.Add("ö", ClearBrush);
        dictionary.Add("÷", ThemeParts.CreateBrush(Clear));
        dictionary.Add("ø", MouseOverBackground);
        dictionary.Add("ù", MouseOverBorder);
        dictionary.Add("ú", ArrowActive);
        dictionary.Add("û", OpaqueWhite);
        dictionary.Add("ü", ThemeParts.CreateBrush(LightBlue));
        dictionary.Add("ý", MouseOverSplit);
        dictionary.Add("þ", ThemeParts.CreateBrush(LightBlue));
        dictionary.Add("ÿ", PressedBackground);
        dictionary.Add("Ā", PressedBorder);
        dictionary.Add("ā", ThemeParts.CreateBrush(Black));
        dictionary.Add("Ă", ThemeParts.CreateBrush(White));
        dictionary.Add("ă", ThemeParts.CreateBrush(Blue));
        dictionary.Add("Ą", PressedSplit);
        dictionary.Add("ą", ThemeParts.CreateBrush(Blue));
        dictionary.Add("Ć", DisabledBackground);
        dictionary.Add("ć", DisabledBorder);
        dictionary.Add("Ĉ", DisabledArrow);
        dictionary.Add("ĉ", ThemeParts.CreateBrush(White));
        dictionary.Add("Ċ", EditableDisabledBorder);
        dictionary.Add("ċ", ThemeParts.CreateBrush(Clear));
        dictionary.Add("Č", ThemeParts.CreateBrush(Clear));
        var toggle = CreateToggleStyle();
        dictionary.Add("č", toggle);
        var textBox = CreateTextBoxStyle();
        dictionary.Add("ð", textBox);
        var editable = CreateTemplate(true, toggle, textBox);
        dictionary.Add("Ď", editable);
        dictionary.Add("ď", ThemeParts.CreateBrush(White));
        var plain = CreateTemplate(false, toggle, textBox);
        dictionary.Add("Đ", plain);
        dictionary.Add(typeof(ComboBox), CreateStyle(editable, plain));
        dictionary.Add("đ", ItemMouseOverBackground);
        dictionary.Add("Ē", ItemMouseOverBorder);
        dictionary.Add("ē", ItemFocusedBackground);
        dictionary.Add("Ĕ", ItemFocusedBorder);
        dictionary.Add("ĕ", ItemSelectedMouseOverBackground);
        dictionary.Add("Ė", ItemSelectedMouseOverBorder);
        dictionary.Add("ė", ItemSelectedBackground);
        dictionary.Add("Ę", ItemSelectedBorder);
        dictionary.Add("ę", ThemeParts.CreateBrush(ItemBlue));
        dictionary.Add("Ě", ItemFocusedMouseOverBackground);
        dictionary.Add("ě", ThemeParts.CreateBrush(ItemBlue));
        dictionary.Add(typeof(ComboBoxItem), CreateItemStyle());
    }

    /// <summary>Creates a frozen vertical gradient of two colors.</summary>
    /// <param name="start">The color at the top.</param>
    /// <param name="end">The color at the bottom.</param>
    /// <returns>The brush.</returns>
    private static LinearGradientBrush CreateGradient(string start, string end)
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, 1) };
        brush.GradientStops.Add(new((Color)ColorConverter.ConvertFromString(start)!, 0));
        brush.GradientStops.Add(new((Color)ColorConverter.ConvertFromString(end)!, 1));
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a binding to a property of the templated combo box.</summary>
    /// <param name="property">The property of the combo box.</param>
    /// <param name="mode">The mode of the binding.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateTemplatedParentBinding(DependencyProperty property, BindingMode mode = BindingMode.Default) =>
        new() { RelativeSource = RelativeSource.TemplatedParent, Path = new(property), Mode = mode };

    /// <summary>Creates a binding to a property of a named element of the template.</summary>
    /// <param name="elementName">The name of the element.</param>
    /// <param name="property">The property of the element.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateElementBinding(string elementName, DependencyProperty property) =>
        new() { ElementName = elementName, Path = new(property) };

    /// <summary>Creates a binding to a property of the combo box above an element of a template of an item of the toggle button.</summary>
    /// <param name="property">The property of the combo box.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateComboBoxBinding(DependencyProperty property) => ThemeParts.CreateAncestorBinding(typeof(ComboBox), property);

    /// <summary>Creates a binding to a property of the element a trigger of the template of the toggle button is evaluated for.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateSelfBinding(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.Self), Path = new(property) };

    /// <summary>Creates the focus visual that the sources define for an editable combo box: a dashed rectangle that leaves out the arrow.</summary>
    /// <returns>The style.</returns>
    private static Style CreateEditableFocusVisual()
    {
        var rectangle = new FrameworkElementFactory(typeof(Rectangle));
        rectangle.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(EditableFocusMargin));
        rectangle.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle.SetValue(Shape.StrokeProperty, ThemeParts.ControlTextBrush);
        var dashes = DoubleCollection.Parse(FocusDashes);
        dashes.Freeze();
        rectangle.SetValue(Shape.StrokeDashArrayProperty, dashes);
        rectangle.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var template = new ControlTemplate { VisualTree = rectangle };
        template.Seal();
        var style = new Style();
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Seal();
        return style;
    }

    /// <summary>Creates the style of the toggle button that opens the drop-down.</summary>
    /// <returns>The style.</returns>
    private static Style CreateToggleStyle()
    {
        var style = new Style(typeof(ToggleButton));
        style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Press));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateToggleTemplate()));
        style.Seal();
        return style;
    }

    /// <summary>Creates the template of the toggle button: a border with the arrow in a border at its right.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateToggleTemplate()
    {
        var arrow = new FrameworkElementFactory(typeof(ShapePath), ArrowName);
        arrow.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        arrow.SetValue(Shape.FillProperty, ArrowFill);
        arrow.SetValue(ShapePath.DataProperty, ThemeParts.CreateGeometry(ArrowData));
        arrow.SetValue(FrameworkElement.MarginProperty, new Thickness(0));
        var split = new FrameworkElementFactory(typeof(Border), SplitBorderName);
        split.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        split.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        split.SetResourceReference(FrameworkElement.WidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        split.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        split.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
        split.SetValue(FrameworkElement.MarginProperty, new Thickness(0));
        split.AppendChild(arrow);
        var root = new FrameworkElementFactory(typeof(Border), ToggleRootName);
        root.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        ThemeParts.TemplateBind(root, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        root.SetValue(Border.BorderBrushProperty, ToggleBorder);
        root.SetValue(Border.BackgroundProperty, ToggleBackground);
        root.AppendChild(split);
        var template = new ControlTemplate(typeof(ToggleButton)) { VisualTree = root };
        AddToggleTriggers(template.Triggers);
        template.Seal();
        return template;
    }

    /// <summary>Adds the triggers of the toggle button, which differ for an editable combo box and one that is not.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddToggleTriggers(TriggerCollection triggers)
    {
        triggers.Add(CreateToggleTrigger(
            [(UIElement.IsMouseOverProperty, false), (ButtonBase.IsPressedProperty, false), (UIElement.IsEnabledProperty, true)],
            true,
            new Setter(Border.BackgroundProperty, EditableBackground, ToggleRootName),
            new Setter(Border.BorderBrushProperty, EditableBorder, ToggleRootName),
            new Setter(Border.BackgroundProperty, ClearBrush, SplitBorderName),
            new Setter(Border.BorderBrushProperty, ClearBrush, SplitBorderName)));
        triggers.Add(ThemeParts.CreateTrigger(UIElement.IsMouseOverProperty, true, new Setter(Shape.FillProperty, ArrowActive, ArrowName)));
        triggers.Add(CreateToggleTrigger(
            [(UIElement.IsMouseOverProperty, true)],
            false,
            new Setter(Border.BackgroundProperty, MouseOverBackground, ToggleRootName),
            new Setter(Border.BorderBrushProperty, MouseOverBorder, ToggleRootName)));
        triggers.Add(CreateToggleTrigger(
            [(UIElement.IsMouseOverProperty, true)],
            true,
            new Setter(Border.BackgroundProperty, OpaqueWhite, ToggleRootName),
            new Setter(Border.BorderBrushProperty, ThemeParts.CreateBrush(LightBlue), ToggleRootName),
            new Setter(Border.BackgroundProperty, MouseOverSplit, SplitBorderName),
            new Setter(Border.BorderBrushProperty, ThemeParts.CreateBrush(LightBlue), SplitBorderName)));
        triggers.Add(ThemeParts.CreateTrigger(ButtonBase.IsPressedProperty, true, new Setter(Shape.FillProperty, ArrowActive, ArrowName)));
        triggers.Add(CreateToggleTrigger(
            [(ButtonBase.IsPressedProperty, true)],
            false,
            new Setter(Border.BackgroundProperty, PressedBackground, ToggleRootName),
            new Setter(Border.BorderBrushProperty, PressedBorder, ToggleRootName)));
        triggers.Add(CreateToggleTrigger(
            [(ButtonBase.IsPressedProperty, true)],
            true,
            new Setter(Border.BackgroundProperty, ThemeParts.CreateBrush(White), ToggleRootName),
            new Setter(Border.BorderBrushProperty, ThemeParts.CreateBrush(Blue), ToggleRootName),
            new Setter(Border.BackgroundProperty, PressedSplit, SplitBorderName),
            new Setter(Border.BorderBrushProperty, ThemeParts.CreateBrush(Blue), SplitBorderName)));
        triggers.Add(ThemeParts.CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(Shape.FillProperty, DisabledArrow, ArrowName)));
        triggers.Add(CreateToggleTrigger(
            [(UIElement.IsEnabledProperty, false)],
            false,
            new Setter(Border.BackgroundProperty, DisabledBackground, ToggleRootName),
            new Setter(Border.BorderBrushProperty, DisabledBorder, ToggleRootName)));
        triggers.Add(CreateToggleTrigger(
            [(UIElement.IsEnabledProperty, false)],
            true,
            new Setter(Border.BackgroundProperty, ThemeParts.CreateBrush(White), ToggleRootName),
            new Setter(Border.BorderBrushProperty, EditableDisabledBorder, ToggleRootName),
            new Setter(Border.BackgroundProperty, ThemeParts.CreateBrush(Clear), SplitBorderName),
            new Setter(Border.BorderBrushProperty, ThemeParts.CreateBrush(Clear), SplitBorderName)));
    }

    /// <summary>Creates a trigger of the toggle button that holds while some of its own properties have values and the combo box is editable or not.</summary>
    /// <param name="conditions">The properties of the toggle button, their values, and whether the condition is on the toggle button itself.</param>
    /// <param name="editable">Whether the combo box must be editable.</param>
    /// <param name="setters">The setters.</param>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateToggleTrigger(
        (DependencyProperty Property, bool Value)[] conditions,
        bool editable,
        params Setter[] setters)
    {
        var trigger = new MultiDataTrigger();
        trigger.Conditions.Add(new(CreateComboBoxBinding(ComboBox.IsEditableProperty), editable));
        foreach (var (property, value) in conditions)
        {
            trigger.Conditions.Add(new(CreateSelfBinding(property), value));
        }

        foreach (var setter in setters)
        {
            trigger.Setters.Add(setter);
        }

        return trigger;
    }

    /// <summary>Creates the style of the text box of an editable combo box: no template of the theme, a scroll viewer that hosts the text.</summary>
    /// <returns>The style.</returns>
    private static Style CreateTextBoxStyle()
    {
        var style = new Style(typeof(TextBox));

        // The sources set these only while the accessibility switch of .NET Framework 4.7 is off, which is its default.
        style.Setters.Add(new Setter(AutomationProperties.NameProperty, CreateInheritedAutomationBinding(AutomationProperties.NameProperty)));
        style.Setters.Add(new Setter(AutomationProperties.LabeledByProperty, CreateInheritedAutomationBinding(AutomationProperties.LabeledByProperty)));
        style.Setters.Add(new Setter(AutomationProperties.HelpTextProperty, CreateInheritedAutomationBinding(AutomationProperties.HelpTextProperty)));
        style.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var host = new FrameworkElementFactory(typeof(ScrollViewer), "PART_ContentHost");
        host.SetValue(UIElement.FocusableProperty, false);
        host.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        host.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        host.SetValue(Control.BackgroundProperty, Brushes.Transparent);
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(TextBox)) { VisualTree = host }));
        style.Seal();
        return style;
    }

    /// <summary>Creates a one way binding to an attached automation property of the combo box above the text box.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateInheritedAutomationBinding(DependencyProperty property)
    {
        var binding = CreateComboBoxBinding(property);
        binding.Mode = BindingMode.OneWay;
        return binding;
    }

    /// <summary>Creates the template of a combo box.</summary>
    /// <param name="editable">Whether the template is the one of an editable combo box.</param>
    /// <param name="toggleStyle">The style of the toggle button.</param>
    /// <param name="textBoxStyle">The style of the text box of an editable combo box.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate(bool editable, Style toggleStyle, Style textBoxStyle)
    {
        var root = new FrameworkElementFactory(typeof(Grid), TemplateRootName);
        root.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var first = new FrameworkElementFactory(typeof(ColumnDefinition));
        first.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        var second = new FrameworkElementFactory(typeof(ColumnDefinition));
        second.SetResourceReference(ColumnDefinition.MinWidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        second.SetValue(ColumnDefinition.WidthProperty, new GridLength(0));
        root.AppendChild(first);
        root.AppendChild(second);
        root.AppendChild(CreatePopup(editable));
        root.AppendChild(CreateToggle(toggleStyle));
        root.AppendChild(editable ? CreateEditableBox(textBoxStyle) : CreateSelectionPresenter());
        var template = new ControlTemplate(typeof(ComboBox)) { VisualTree = root };
        if (editable)
        {
            template.Triggers.Add(ThemeParts.CreateTrigger(UIElement.IsEnabledProperty, false, new Setter(UIElement.OpacityProperty, DisabledOpacity, EditableBorderName)));
            template.Triggers.Add(ThemeParts.CreateTrigger(
                UIElement.IsKeyboardFocusWithinProperty,
                true,
                new Setter(Control.ForegroundProperty, Brushes.Black)));
        }

        AddDropDownTriggers(template.Triggers);
        template.Seal();
        return template;
    }

    /// <summary>Adds the triggers of the drop-down that both templates have.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddDropDownTriggers(TriggerCollection triggers)
    {
        var shadow = new Trigger { SourceName = PopupName, Property = Popup.HasDropShadowProperty, Value = true };
        shadow.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(ShadowMargin), ShadowName));
        shadow.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, (Color)ColorConverter.ConvertFromString(ShadowColor)!, ShadowName));
        triggers.Add(shadow);
        triggers.Add(ThemeParts.CreateTrigger(ItemsControl.HasItemsProperty, false, new Setter(FrameworkElement.HeightProperty, EmptyDropDownHeight, DropDownBorderName)));
        triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(ItemsControl.IsGroupingProperty, true), new(VirtualizingPanel.IsVirtualizingWhenGroupingProperty, false)],
            new Setter(ScrollViewer.CanContentScrollProperty, false)));
        var scrolling = new Trigger { SourceName = DropDownScrollViewerName, Property = ScrollViewer.CanContentScrollProperty, Value = false };
        scrolling.Setters.Add(new Setter(Canvas.TopProperty, CreateElementBinding(DropDownScrollViewerName, ScrollViewer.VerticalOffsetProperty), OpaqueRectName));
        scrolling.Setters.Add(new Setter(Canvas.LeftProperty, CreateElementBinding(DropDownScrollViewerName, ScrollViewer.HorizontalOffsetProperty), OpaqueRectName));
        triggers.Add(scrolling);
    }

    /// <summary>Creates the popup of the drop-down, with its shadow, border, scroll viewer and items presenter.</summary>
    /// <param name="editable">Whether the combo box is editable, which changes the margin and the mode of the binding of the popup.</param>
    /// <returns>The factory of the popup.</returns>
    private static FrameworkElementFactory CreatePopup(bool editable)
    {
        var opaque = new FrameworkElementFactory(typeof(Rectangle), OpaqueRectName);
        opaque.SetBinding(Shape.FillProperty, CreateElementBinding(DropDownBorderName, Border.BackgroundProperty));
        opaque.SetBinding(FrameworkElement.HeightProperty, CreateElementBinding(DropDownBorderName, FrameworkElement.ActualHeightProperty));
        opaque.SetBinding(FrameworkElement.WidthProperty, CreateElementBinding(DropDownBorderName, FrameworkElement.ActualWidthProperty));
        var canvas = new FrameworkElementFactory(typeof(Canvas), "canvas");
        canvas.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        canvas.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas.AppendChild(opaque);
        var items = new FrameworkElementFactory(typeof(ItemsPresenter), ItemsPresenterName);
        items.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        ThemeParts.TemplateBind(items, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var grid = new FrameworkElementFactory(typeof(Grid), "grid");
        grid.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        grid.AppendChild(canvas);
        grid.AppendChild(items);
        var viewer = new FrameworkElementFactory(typeof(ScrollViewer), DropDownScrollViewerName);
        viewer.AppendChild(grid);
        var border = new FrameworkElementFactory(typeof(Border), DropDownBorderName);
        border.SetResourceReference(Border.BorderBrushProperty, SystemColors.WindowFrameBrushKey);
        border.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.AppendChild(viewer);
        var shadow = new FrameworkElementFactory(typeof(SystemDropShadowChrome), ShadowName);
        shadow.SetValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        ThemeParts.TemplateBind(shadow, FrameworkElement.MaxHeightProperty, ComboBox.MaxDropDownHeightProperty);
        shadow.SetBinding(FrameworkElement.MinWidthProperty, CreateElementBinding(TemplateRootName, FrameworkElement.ActualWidthProperty));
        shadow.AppendChild(border);
        var popup = new FrameworkElementFactory(typeof(Popup), PopupName);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        if (!editable)
        {
            popup.SetValue(FrameworkElement.MarginProperty, new Thickness(PopupMargin));
        }

        popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup.SetValue(Grid.ColumnSpanProperty, SpannedColumns);

        // The sources bind IsOpen of the popup to IsDropDownOpen of the combo box. The combo box of this assembly opens and closes the popup itself, after it put
        // its items in the items presenter of the popup, so that the first layout of the popup already shows them.
        popup.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        popup.AppendChild(shadow);
        return popup;
    }

    /// <summary>Creates the toggle button of the drop-down, which is checked while the drop-down is open and opens it when it is pressed.</summary>
    /// <param name="style">The style of the toggle button.</param>
    /// <returns>The factory of the toggle button.</returns>
    private static FrameworkElementFactory CreateToggle(Style style)
    {
        var toggle = new FrameworkElementFactory(typeof(ToggleButton), ToggleButtonName);
        ThemeParts.TemplateBind(toggle, Control.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(toggle, Control.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(toggle, Control.BorderThicknessProperty, Control.BorderThicknessProperty);
        toggle.SetBinding(ToggleButton.IsCheckedProperty, CreateTemplatedParentBinding(ComboBox.IsDropDownOpenProperty, BindingMode.TwoWay));
        toggle.SetValue(FrameworkElement.StyleProperty, style);
        toggle.SetValue(Grid.ColumnSpanProperty, SpannedColumns);
        return toggle;
    }

    /// <summary>Creates the presenter of the selected item of a combo box that is not editable.</summary>
    /// <returns>The factory of the presenter.</returns>
    private static FrameworkElementFactory CreateSelectionPresenter()
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter), ContentPresenterName);
        ThemeParts.TemplateBind(presenter, ContentPresenter.ContentProperty, ComboBox.SelectionBoxItemProperty);
        ThemeParts.TemplateBind(presenter, ContentPresenter.ContentTemplateProperty, ComboBox.SelectionBoxItemTemplateProperty);
        ThemeParts.TemplateBind(presenter, ContentPresenter.ContentTemplateSelectorProperty, ItemsControl.ItemTemplateSelectorProperty);
        ThemeParts.TemplateBind(presenter, ContentPresenter.ContentStringFormatProperty, ComboBox.SelectionBoxItemStringFormatProperty);
        presenter.SetValue(UIElement.IsHitTestVisibleProperty, false);
        ThemeParts.TemplateBind(presenter, FrameworkElement.MarginProperty, Control.PaddingProperty);
        ThemeParts.TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        ThemeParts.TemplateBind(presenter, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        ThemeParts.TemplateBind(presenter, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        return presenter;
    }

    /// <summary>Creates the white border and the text box of an editable combo box.</summary>
    /// <param name="textBoxStyle">The style of the text box.</param>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateEditableBox(Style textBoxStyle)
    {
        var text = new FrameworkElementFactory(typeof(TextBox), EditableTextBoxName);
        text.SetValue(FrameworkElement.StyleProperty, textBoxStyle);
        text.SetBinding(TextBoxBase.IsReadOnlyProperty, CreateTemplatedParentBinding(ComboBox.IsReadOnlyProperty));
        ThemeParts.TemplateBind(text, FrameworkElement.MarginProperty, Control.PaddingProperty);
        ThemeParts.TemplateBind(text, Control.HorizontalContentAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        ThemeParts.TemplateBind(text, Control.VerticalContentAlignmentProperty, Control.VerticalContentAlignmentProperty);
        var border = new FrameworkElementFactory(typeof(Border), EditableBorderName);
        ThemeParts.TemplateBind(border, FrameworkElement.MarginProperty, Control.BorderThicknessProperty);
        border.SetValue(Border.BackgroundProperty, ThemeParts.CreateBrush(White));
        border.AppendChild(text);
        return border;
    }

    /// <summary>Creates the style of a combo box.</summary>
    /// <param name="editable">The template of an editable combo box.</param>
    /// <param name="plain">The template of a combo box that is not editable.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(ControlTemplate editable, ControlTemplate plain)
    {
        var style = new Style(typeof(ComboBox));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, FocusVisualStyles.FocusVisual));
        style.Setters.Add(new Setter(Control.BackgroundProperty, ToggleBackground));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, ToggleBorder));
        style.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style.Setters.Add(new Setter(Control.PaddingProperty, ThemeParts.ParseThickness(Padding)));
        style.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style.Setters.Add(new Setter(Control.TemplateProperty, plain));
        style.Triggers.Add(ThemeParts.CreateTrigger(
            ComboBox.IsEditableProperty,
            true,
            new Setter(Control.IsTabStopProperty, false),
            new Setter(Control.PaddingProperty, new Thickness(EditablePadding)),
            new Setter(Control.TemplateProperty, editable)));
        return style;
    }

    /// <summary>Creates the style of a combo box item: its content in a border that takes the brushes of its states.</summary>
    /// <returns>The style.</returns>
    private static Style CreateItemStyle()
    {
        var style = new Style(typeof(ComboBoxItem));
        style.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style.Setters.Add(new Setter(Control.PaddingProperty, ThemeParts.ParseThickness(ItemPadding)));
        style.Setters.Add(new Setter(
            Control.HorizontalContentAlignmentProperty,
            ThemeParts.CreateAncestorBinding(typeof(ItemsControl), Control.HorizontalContentAlignmentProperty)));
        style.Setters.Add(new Setter(
            Control.VerticalContentAlignmentProperty,
            ThemeParts.CreateAncestorBinding(typeof(ItemsControl), Control.VerticalContentAlignmentProperty)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, FocusVisualStyles.FocusVisual));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateItemTemplate()));
        return style;
    }

    /// <summary>Creates the template of a combo box item.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateItemTemplate()
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        ThemeParts.TemplateBind(presenter, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        ThemeParts.TemplateBind(presenter, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        ThemeParts.TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var border = new FrameworkElementFactory(typeof(Border), ItemBorderName);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border.AppendChild(presenter);
        var template = new ControlTemplate(typeof(ComboBoxItem)) { VisualTree = border };
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), ItemBorderName)));
        AddItemStateTrigger(template.Triggers, false, true, false, ItemMouseOverBackground, ItemMouseOverBorder);
        AddItemStateTrigger(template.Triggers, true, false, true, ItemFocusedBackground, ItemFocusedBorder);
        AddItemStateTrigger(template.Triggers, true, true, null, ItemSelectedMouseOverBackground, ItemSelectedMouseOverBorder);
        AddItemStateTrigger(template.Triggers, true, false, false, ItemSelectedBackground, ItemSelectedBorder);
        AddItemStateTrigger(template.Triggers, false, false, true, null, ThemeParts.CreateBrush(ItemBlue));
        AddItemStateTrigger(template.Triggers, false, true, true, ItemFocusedMouseOverBackground, ThemeParts.CreateBrush(ItemBlue));
        return template;
    }

    /// <summary>Adds the trigger that gives an item the brushes of a combination of selected, under the mouse and has the keyboard focus.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    /// <param name="selected">The value of <see cref="ListBoxItem.IsSelected"/>.</param>
    /// <param name="mouseOver">The value of <see cref="UIElement.IsMouseOver"/>.</param>
    /// <param name="keyboardFocused">The value of <see cref="UIElement.IsKeyboardFocused"/>, or null when the trigger does not look at it.</param>
    /// <param name="background">The background, or null to keep it.</param>
    /// <param name="border">The border brush.</param>
    private static void AddItemStateTrigger(TriggerCollection triggers, bool selected, bool mouseOver, bool? keyboardFocused, Brush? background, Brush border)
    {
        var trigger = new MultiTrigger();
        trigger.Conditions.Add(new(ListBoxItem.IsSelectedProperty, selected));
        trigger.Conditions.Add(new(UIElement.IsMouseOverProperty, mouseOver));
        if (keyboardFocused is { } focused)
        {
            trigger.Conditions.Add(new(UIElement.IsKeyboardFocusedProperty, focused));
        }

        if (background is not null)
        {
            trigger.Setters.Add(new Setter(Border.BackgroundProperty, background, ItemBorderName));
        }

        trigger.Setters.Add(new Setter(Border.BorderBrushProperty, border, ItemBorderName));
        triggers.Add(trigger);
    }
}
