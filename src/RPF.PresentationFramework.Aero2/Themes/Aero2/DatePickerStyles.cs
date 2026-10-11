// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>The styles of the Aero2 theme dictionary for <see cref="DatePicker"/> and <see cref="DatePickerTextBox"/>.</summary>
internal static class DatePickerStyles
{
    /// <summary>The name of the root grid of the date picker template.</summary>
    internal const string RootName = "PART_Root";

    /// <summary>The name of the text box of the date picker template.</summary>
    internal const string TextBoxName = "PART_TextBox";

    /// <summary>The name of the button that opens the calendar.</summary>
    internal const string ButtonName = "PART_Button";

    /// <summary>The name of the popup that holds the calendar.</summary>
    internal const string PopupName = "PART_Popup";

    /// <summary>The name of the grid that covers a disabled date picker.</summary>
    internal const string DisabledVisualName = "PART_DisabledVisual";

    /// <summary>The name of the element that shows the watermark of the text box.</summary>
    internal const string WatermarkName = "PART_Watermark";

    /// <summary>The name of the scroll viewer that hosts the text of the text box.</summary>
    internal const string ContentHostName = "PART_ContentHost";

    /// <summary>The name of the border of the text box.</summary>
    internal const string BorderName = "Border";

    /// <summary>The name of the border that outlines the content of the text box.</summary>
    internal const string ContentElementName = "ContentElement";

    /// <summary>The name of the border that outlines the watermark of the text box.</summary>
    internal const string WatermarkDecoratorName = "watermark_decorator";

    /// <summary>The name of the border that shows the focus of the text box.</summary>
    internal const string FocusVisualName = "FocusVisual";

    /// <summary>The name of the group of the watermark states.</summary>
    internal const string WatermarkStates = "WatermarkStates";

    /// <summary>The name of the group of the focus states.</summary>
    internal const string FocusStates = "FocusStates";

    /// <summary>The name of the border around the face of the button of the date picker.</summary>
    private const string ButtonBackgroundName = "Background";

    /// <summary>The name of the border that holds the gradient over the face of the button.</summary>
    private const string GradientName = "BackgroundGradient";

    /// <summary>The name of the border that highlights the button.</summary>
    private const string HighlightName = "Highlight";

    /// <summary>The name of the border that covers the face of a disabled button.</summary>
    private const string ButtonDisabledName = "DisabledVisual";

    /// <summary>The color of the face of the button while it is hot.</summary>
    private const string HotColor = "#FF448DCA";

    /// <summary>The color of the focus visual.</summary>
    private const string FocusColor = "#FF45D6FA";

    /// <summary>The color of the border of the text box under the mouse.</summary>
    private const string HotBorderColor = "#FF99C1E2";

    /// <summary>The color that covers a disabled date picker.</summary>
    private const string DisabledColor = "#A5FFFFFF";

    /// <summary>The duration of the transitions into the hot states.</summary>
    private const string HotDuration = "0:0:0.1";

    /// <summary>The white of the borders.</summary>
    private const string White = "#FFFFFFFF";

    /// <summary>The path to the foreground color of the brush that a border outlines with.</summary>
    private const string BorderColorPath = "(0).(1)";

    /// <summary>The geometry of the day number on the face of the button.</summary>
    private const string GlyphData = "M11.426758,8.4305077 L11.749023,8.4305077 L11.749023,16.331387 L10.674805,16.331387 L10.674805,10.299648 " +
        "L9.0742188,11.298672 L9.0742188,10.294277 C9.4788408,10.090176 9.9094238,9.8090878 10.365967,9.4510155 C10.82251,9.0929432 " +
        "11.176106,8.7527733 11.426758,8.4305077 z M14.65086,8.4305077 L18.566387,8.4305077 L18.566387,9.3435936 L15.671368,9.3435936 " +
        "L15.671368,11.255703 C15.936341,11.058764 16.27293,10.960293 16.681133,10.960293 C17.411602,10.960293 17.969301,11.178717 " +
        "18.354229,11.615566 C18.739157,12.052416 18.931622,12.673672 18.931622,13.479336 C18.931622,15.452317 18.052553,16.438808 " +
        "16.294415,16.438808 C15.560365,16.438808 14.951641,16.234707 14.468243,15.826504 L14.881817,14.929531 C15.368796,15.326992 " +
        "15.837872,15.525723 16.289043,15.525723 C17.298809,15.525723 17.803692,14.895514 17.803692,13.635098 C17.803692,12.460618 " +
        "17.305971,11.873379 16.310528,11.873379 C15.83071,11.873379 15.399232,12.079271 15.016094,12.491055 L14.65086,12.238613 z";

    /// <summary>The width of the button of the date picker.</summary>
    private const double ButtonWidth = 20;

    /// <summary>The height of the face of the button.</summary>
    private const double FaceHeight = 18;

    /// <summary>The width of the face of the button.</summary>
    private const double FaceWidth = 19;

    /// <summary>The size of the dot on the face of the button.</summary>
    private const double DotSize = 3;

    /// <summary>The padding of the date picker.</summary>
    private const double PickerPadding = 2;

    /// <summary>The padding of the watermark.</summary>
    private const double WatermarkPadding = 2;

    /// <summary>The corner radius of the text box.</summary>
    private const double One = 1;

    /// <summary>The corner radius of the lower corners of the face of the button.</summary>
    private const double HalfRadius = 0.5;

    /// <summary>The star height of the first row of the face of the button.</summary>
    private const double FirstRowStar = 23;

    /// <summary>The star height of the other rows of the face of the button.</summary>
    private const double OtherRowStar = 19;

    /// <summary>The index of the first stop of the gradient over the face of the button.</summary>
    private const int TopStop = 0;

    /// <summary>The index of the second stop of the gradient over the face of the button.</summary>
    private const int UpperStop = 1;

    /// <summary>The index of the third stop of the gradient over the face of the button.</summary>
    private const int LowerStop = 2;

    /// <summary>The index of the fourth stop of the gradient over the face of the button.</summary>
    private const int BottomStop = 3;

    /// <summary>The number of columns of the grid of the text box and the button.</summary>
    private const int PickerColumns = 2;

    /// <summary>The number of columns of the face of the button.</summary>
    private const int FaceColumns = 4;

    /// <summary>Adds the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(typeof(DatePicker), CreatePickerStyle());
        dictionary.Add(typeof(DatePickerTextBox), CreateTextBoxStyle());
    }

    /// <summary>Creates the style of a date picker: its colors and defaults and the template of the text box with its button and popup.</summary>
    /// <returns>The style.</returns>
    private static Style CreatePickerStyle()
    {
        var style = new Style(typeof(DatePicker));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.CreateBrush("#FF333333")));
        style.Setters.Add(new Setter(DatePicker.IsTodayHighlightedProperty, true));
        style.Setters.Add(new Setter(DatePicker.SelectedDateFormatProperty, DatePickerFormat.Short));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(PickerPadding)));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeParts.CreateStopsGradient("0.5,1", "0.5,0", "#FFA3AEB9 0; #FF8399A9 0.375; #FF718597 0.375; #FF617584 1")));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(One)));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreatePickerTemplate()));
        return style;
    }

    /// <summary>Creates the template of a date picker: a border around a grid of the text box and the button, the cover of a disabled picker and the popup.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreatePickerTemplate()
    {
        var button = new FrameworkElementFactory(typeof(Button), ButtonName);
        button.SetValue(Grid.ColumnProperty, 1);
        button.SetValue(Control.TemplateProperty, CreateButtonTemplate());
        ThemeParts.TemplateBind(button, Control.ForegroundProperty, Control.ForegroundProperty);
        button.SetValue(FrameworkElement.WidthProperty, ButtonWidth);
        button.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("3,0,3,0"));
        button.SetValue(UIElement.FocusableProperty, false);
        button.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        button.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        var textBox = new FrameworkElementFactory(typeof(DatePickerTextBox), TextBoxName);
        textBox.SetValue(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch);
        textBox.SetValue(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch);
        ThemeParts.TemplateBind(textBox, UIElement.FocusableProperty, UIElement.FocusableProperty);
        var root = new FrameworkElementFactory(typeof(Grid), RootName);
        ThemeParts.TemplateBind(root, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        ThemeParts.TemplateBind(root, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        root.AppendChild(CreateColumn(new(1, GridUnitType.Star)));
        root.AppendChild(CreateColumn(GridLength.Auto));
        root.AppendChild(button);
        root.AppendChild(textBox);
        root.AppendChild(CreateDisabledVisual());
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        border.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeStates.Groups(CreatePickerGroups));
        border.AppendChild(root);
        var template = new ControlTemplate(typeof(DatePicker)) { VisualTree = border };
        var notHighContrast = new DataTrigger { Binding = SystemParametersProxy.CreateHighContrastBinding(), Value = false };
        notHighContrast.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.CreateTemplatedParentBinding(Control.ForegroundProperty), TextBoxName));
        template.Triggers.Add(notHighContrast);
        return template;
    }

    /// <summary>Creates a column definition.</summary>
    /// <param name="width">The width.</param>
    /// <returns>The factory of the definition.</returns>
    private static FrameworkElementFactory CreateColumn(GridLength width)
    {
        var column = new FrameworkElementFactory(typeof(ColumnDefinition));
        column.SetValue(ColumnDefinition.WidthProperty, width);
        return column;
    }

    /// <summary>Creates the state groups of a date picker: it covers itself while it is disabled.</summary>
    /// <returns>The groups.</returns>
    private static VisualStateGroup[] CreatePickerGroups() =>
    [
        ThemeStates.Group(
            ThemeStates.CommonStates,
            null,
            ThemeStates.State(ThemeStates.Normal),
            ThemeStates.State(ThemeStates.Disabled, ThemeStates.DoubleTo(DisabledVisualName, UIElement.OpacityProperty, 1))),
    ];

    /// <summary>Creates a rectangle of the cover of a disabled date picker.</summary>
    /// <param name="column">The column of the rectangle.</param>
    /// <returns>The factory of the rectangle.</returns>
    private static FrameworkElementFactory CreateCover(int column)
    {
        var cover = new FrameworkElementFactory(typeof(Rectangle));
        cover.SetValue(Grid.ColumnProperty, column);
        cover.SetValue(Rectangle.RadiusXProperty, One);
        cover.SetValue(Rectangle.RadiusYProperty, One);
        cover.SetValue(Shape.FillProperty, ThemeParts.CreateBrush(DisabledColor));
        if (column == 1)
        {
            cover.SetValue(FrameworkElement.HeightProperty, FaceHeight);
            cover.SetValue(FrameworkElement.WidthProperty, FaceWidth);
            cover.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("3,0,3,0"));
        }

        return cover;
    }

    /// <summary>Creates the grid that covers a disabled date picker, and the popup that is its child as in the sources.</summary>
    /// <returns>The factory of the grid.</returns>
    private static FrameworkElementFactory CreateDisabledVisual()
    {
        var popup = new FrameworkElementFactory(typeof(Popup), PopupName);
        popup.SetBinding(Popup.PlacementTargetProperty, new Binding { ElementName = TextBoxName });
        popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup.SetValue(Popup.StaysOpenProperty, false);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        var cover = new FrameworkElementFactory(typeof(Grid), DisabledVisualName);
        cover.SetValue(UIElement.OpacityProperty, 0.0);
        cover.SetValue(UIElement.IsHitTestVisibleProperty, false);
        cover.SetValue(Grid.ColumnSpanProperty, PickerColumns);
        cover.AppendChild(CreateColumn(new(1, GridUnitType.Star)));
        cover.AppendChild(CreateColumn(GridLength.Auto));
        cover.AppendChild(CreateCover(0));
        cover.AppendChild(CreateCover(1));
        cover.AppendChild(popup);
        return cover;
    }

    /// <summary>Creates a border of the face of the button.</summary>
    /// <param name="name">The name of the border, or null.</param>
    /// <param name="stripped">Whether the border takes the lower three rows of the face.</param>
    /// <param name="brush">The color of its outline in XAML notation.</param>
    /// <param name="corners">The corner radius.</param>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateFaceBorder(string name, bool stripped, string brush, CornerRadius corners)
    {
        var border = new FrameworkElementFactory(typeof(Border), name);
        border.SetValue(Grid.ColumnSpanProperty, FaceColumns);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(One));
        border.SetValue(Border.BorderBrushProperty, ThemeParts.CreateBrush(brush));
        border.SetValue(Border.CornerRadiusProperty, corners);
        if (stripped)
        {
            border.SetValue(Grid.RowProperty, 1);
            border.SetValue(Grid.RowSpanProperty, FaceColumns - 1);
            border.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("0,-1,0,0"));
        }
        else
        {
            border.SetValue(Grid.RowSpanProperty, FaceColumns);
        }

        return border;
    }

    /// <summary>Creates the face of the button: the calendar glyph on a blue and white gradient.</summary>
    /// <returns>The factory of the grid of the face.</returns>
    private static FrameworkElementFactory CreateFace()
    {
        var face = new FrameworkElementFactory(typeof(Grid));
        face.SetValue(FrameworkElement.HeightProperty, FaceHeight);
        face.SetValue(FrameworkElement.WidthProperty, FaceWidth);
        face.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        face.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        face.SetValue(FrameworkElement.MarginProperty, default(Thickness));
        face.SetValue(Panel.BackgroundProperty, ThemeParts.CreateBrush("#11FFFFFF"));
        face.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        for (var column = 0; column < FaceColumns; column++)
        {
            var definition = new FrameworkElementFactory(typeof(ColumnDefinition));
            definition.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            face.AppendChild(definition);
        }

        for (var row = 0; row < FaceColumns; row++)
        {
            var definition = new FrameworkElementFactory(typeof(RowDefinition));
            definition.SetValue(RowDefinition.HeightProperty, new GridLength(row == 0 ? FirstRowStar : OtherRowStar, GridUnitType.Star));
            face.AppendChild(definition);
        }

        var highlight = CreateFaceBorder(HighlightName, false, FocusColor, new(0, 0, One, One));
        highlight.SetValue(FrameworkElement.MarginProperty, new Thickness(-One));
        highlight.SetValue(UIElement.OpacityProperty, 0.0);
        face.AppendChild(highlight);
        var background = CreateFaceBorder(ButtonBackgroundName, true, White, new(HalfRadius));
        background.SetValue(Border.BackgroundProperty, ThemeStates.FreshBrush("#FF1F3B53"));
        face.AppendChild(background);
        var gradient = CreateFaceBorder(GradientName, true, "#BF000000", new(HalfRadius));
        gradient.SetValue(Border.BackgroundProperty, ThemeStates.FreshGradient("0.7,0", "0.7,1", "#FFFFFFFF 0; #F9FFFFFF 0.375; #E5FFFFFF 0.625; #C6FFFFFF 1"));
        face.AppendChild(gradient);
        face.AppendChild(CreateHeaderStrip());
        face.AppendChild(CreateGlyph());
        face.AppendChild(CreateDot());
        var disabled = CreateFaceBorder(ButtonDisabledName, false, "#B2FFFFFF", new(0, 0, HalfRadius, HalfRadius));
        disabled.SetValue(UIElement.OpacityProperty, 0.0);
        face.AppendChild(disabled);
        return face;
    }

    /// <summary>Creates the strip across the top of the face of the button.</summary>
    /// <returns>The factory of the rectangle.</returns>
    private static FrameworkElementFactory CreateHeaderStrip()
    {
        var strip = new FrameworkElementFactory(typeof(Rectangle));
        strip.SetValue(Grid.ColumnSpanProperty, FaceColumns);
        strip.SetValue(Grid.RowSpanProperty, 1);
        strip.SetValue(Shape.StrokeThicknessProperty, One);
        strip.SetValue(Shape.StrokeProperty, ThemeParts.CreateStopsGradient("0.48,1.25", "0.48,-1", "#FF494949 0; #FF9F9F9F 1"));
        strip.SetValue(Shape.FillProperty, ThemeParts.CreateStopsGradient("0.46,1.6", "0.3,-1.1", "#FF4084BD 0; #FFAFCFEA 1"));
        return strip;
    }

    /// <summary>Creates the path of the day number on the face of the button.</summary>
    /// <returns>The factory of the path.</returns>
    private static FrameworkElementFactory CreateGlyph()
    {
        var glyph = new FrameworkElementFactory(typeof(ShapePath));
        glyph.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        glyph.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness("4,3,4,3"));
        glyph.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        glyph.SetValue(UIElement.RenderTransformOriginProperty, new Point(HalfRadius, HalfRadius));
        glyph.SetValue(Grid.ColumnProperty, 0);
        glyph.SetValue(Grid.RowProperty, 1);
        glyph.SetValue(Shape.FillProperty, ThemeParts.CreateBrush("#FF2F2F2F"));
        glyph.SetValue(Shape.StretchProperty, Stretch.Fill);
        glyph.SetValue(ShapePath.DataProperty, ThemeParts.CreateGeometry(GlyphData));
        glyph.SetValue(Grid.ColumnSpanProperty, FaceColumns);
        glyph.SetValue(Grid.RowSpanProperty, FaceColumns - 1);
        return glyph;
    }

    /// <summary>Creates the white dot on the face of the button.</summary>
    /// <returns>The factory of the ellipse.</returns>
    private static FrameworkElementFactory CreateDot()
    {
        var dot = new FrameworkElementFactory(typeof(Ellipse));
        dot.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        dot.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        dot.SetValue(Shape.FillProperty, ThemeParts.CreateBrush(White));
        dot.SetValue(Shape.StrokeThicknessProperty, 0.0);
        dot.SetValue(Grid.ColumnSpanProperty, FaceColumns);
        dot.SetValue(FrameworkElement.WidthProperty, DotSize);
        dot.SetValue(FrameworkElement.HeightProperty, DotSize);
        return dot;
    }

    /// <summary>Creates the template of the button that opens the calendar.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateButtonTemplate()
    {
        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeStates.Groups(CreateButtonGroups));
        root.AppendChild(CreateFace());
        return new(typeof(Button)) { VisualTree = root };
    }

    /// <summary>Creates the animation of a stop of the gradient over the face of the button.</summary>
    /// <param name="index">The index of the stop.</param>
    /// <param name="color">The color in XAML notation.</param>
    /// <returns>The animation.</returns>
    private static System.Windows.Media.Animation.ColorAnimation Stop(int index, string color)
    {
        var text = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"(0).(1)[{index}].(2)");
        var path = new PropertyPath(text, Border.BackgroundProperty, GradientBrush.GradientStopsProperty, GradientStop.ColorProperty);
        return ThemeStates.ColorTo(GradientName, path, color);
    }

    /// <summary>Creates the state groups of the button that opens the calendar: the face turns blue and bright under the mouse and while pressed.</summary>
    /// <returns>The groups.</returns>
    private static VisualStateGroup[] CreateButtonGroups()
    {
        var group = ThemeStates.Group(
            ThemeStates.CommonStates,
            "0",
            ThemeStates.State(
                ThemeStates.Normal),
            ThemeStates.State(
                ThemeStates.MouseOver,
                ThemeStates.ColorTo(ButtonBackgroundName, new("(0).(1)", Border.BackgroundProperty, SolidColorBrush.ColorProperty), HotColor),
                Stop(BottomStop, "#7FFFFFFF"),
                Stop(LowerStop, "#CCFFFFFF"),
                Stop(UpperStop, "#F2FFFFFF")),
            ThemeStates.State(
                ThemeStates.Pressed,
                ThemeStates.ColorTo(ButtonBackgroundName, new("(0).(1)", Border.BackgroundProperty, SolidColorBrush.ColorProperty), HotColor),
                ThemeStates.DoubleTo(HighlightName, UIElement.OpacityProperty, 1),
                Stop(UpperStop, "#EAFFFFFF"),
                Stop(LowerStop, "#C6FFFFFF"),
                Stop(BottomStop, "#6BFFFFFF"),
                Stop(TopStop, "#F4FFFFFF")),
            ThemeStates.State(ThemeStates.Disabled));
        _ = group.Transitions.Add(ThemeStates.Transition(ThemeStates.MouseOver, HotDuration));
        _ = group.Transitions.Add(ThemeStates.Transition(ThemeStates.Pressed, HotDuration));
        return [group];
    }

    /// <summary>Creates the style of the text box of a date picker: its system colors, the automation properties of its date picker and the template with the watermark.</summary>
    /// <returns>The style.</returns>
    private static Style CreateTextBoxStyle()
    {
        var style = new Style(typeof(DatePickerTextBox));

        // The sources set these only while the accessibility switch of .NET Framework 4.7.2 is off, which is its default.
        style.Setters.Add(new Setter(AutomationProperties.NameProperty, CreatePickerBinding(AutomationProperties.NameProperty)));
        style.Setters.Add(new Setter(AutomationProperties.LabeledByProperty, CreatePickerBinding(AutomationProperties.LabeledByProperty)));
        style.Setters.Add(new Setter(AutomationProperties.HelpTextProperty, CreatePickerBinding(AutomationProperties.HelpTextProperty)));
        style.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateTextBoxTemplate()));
        return style;
    }

    /// <summary>Creates a one way binding to an automation property of the date picker that holds the text box.</summary>
    /// <param name="property">The automation property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreatePickerBinding(DependencyProperty property)
    {
        var binding = ThemeParts.CreateAncestorBinding(typeof(DatePicker), property);
        binding.Mode = BindingMode.OneWay;
        return binding;
    }

    /// <summary>Creates a border that outlines part of the text box with a brush that a state animates.</summary>
    /// <param name="name">The name of the border.</param>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateOutline(string name)
    {
        var outline = new FrameworkElementFactory(typeof(Border), name);
        outline.SetValue(Border.BorderThicknessProperty, new Thickness(One));
        outline.SetValue(Border.BorderBrushProperty, ThemeStates.FreshBrush(White));
        return outline;
    }

    /// <summary>Creates the template of the text box of a date picker: a border around the text host, the watermark and the focus visual.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTextBoxTemplate()
    {
        var watermark = new FrameworkElementFactory(typeof(ContentControl), WatermarkName);
        watermark.SetValue(UIElement.OpacityProperty, 0.0);
        watermark.SetValue(UIElement.FocusableProperty, false);
        watermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
        watermark.SetValue(Control.PaddingProperty, new Thickness(WatermarkPadding));
        var decorator = CreateOutline(WatermarkDecoratorName);
        decorator.AppendChild(watermark);
        var host = new FrameworkElementFactory(typeof(ScrollViewer), ContentHostName);
        host.SetValue(FrameworkElement.MarginProperty, default(Thickness));
        ThemeParts.TemplateBind(host, Control.HorizontalContentAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        ThemeParts.TemplateBind(host, Control.VerticalContentAlignmentProperty, Control.VerticalContentAlignmentProperty);
        var focus = new FrameworkElementFactory(typeof(Border), FocusVisualName);
        focus.SetValue(Border.BorderBrushProperty, ThemeParts.CreateBrush(FocusColor));
        focus.SetValue(Border.CornerRadiusProperty, new CornerRadius(One));
        focus.SetValue(UIElement.OpacityProperty, 0.0);
        focus.SetValue(UIElement.IsHitTestVisibleProperty, false);
        var content = new FrameworkElementFactory(typeof(Grid));
        ThemeParts.TemplateBind(content, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        ThemeParts.TemplateBind(content, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        content.AppendChild(CreateOutline(ContentElementName));
        content.AppendChild(decorator);
        content.AppendChild(host);
        content.AppendChild(focus);
        var border = new FrameworkElementFactory(typeof(Border), BorderName);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(One));
        border.SetValue(UIElement.OpacityProperty, 1.0);
        border.AppendChild(content);
        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeStates.Groups(CreateTextBoxGroups));
        root.AppendChild(border);
        return new(typeof(DatePickerTextBox)) { VisualTree = root };
    }

    /// <summary>Creates the state groups of the text box of a date picker.</summary>
    /// <returns>The groups.</returns>
    private static VisualStateGroup[] CreateTextBoxGroups()
    {
        var common = ThemeStates.Group(
            ThemeStates.CommonStates,
            "0",
            ThemeStates.State(ThemeStates.Normal),
            ThemeStates.State(
                ThemeStates.MouseOver,
                ThemeStates.ColorTo(ContentElementName, new(BorderColorPath, Border.BorderBrushProperty, SolidColorBrush.ColorProperty), HotBorderColor),
                ThemeStates.ColorTo(WatermarkDecoratorName, new(BorderColorPath, Border.BorderBrushProperty, SolidColorBrush.ColorProperty), HotBorderColor)));
        _ = common.Transitions.Add(ThemeStates.Transition(ThemeStates.MouseOver, HotDuration));
        return
        [
            common,
            ThemeStates.Group(
                WatermarkStates,
                "0",
                ThemeStates.State(VisualStates.StateUnwatermarked),
                ThemeStates.State(
                    VisualStates.StateWatermarked,
                    ThemeStates.DoubleTo(ContentElementName, UIElement.OpacityProperty, 0),
                    ThemeStates.DoubleTo(WatermarkName, UIElement.OpacityProperty, 1))),
            ThemeStates.Group(
                FocusStates,
                "0",
                ThemeStates.State(VisualStates.StateUnfocused),
                ThemeStates.State(VisualStates.StateFocused, ThemeStates.DoubleTo(FocusVisualName, UIElement.OpacityProperty, 1))),
        ];
    }
}
