// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Globalization;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the check box, which WPF reads from its theme dictionary.</content>
public partial class RibbonCheckBox
{
    /// <summary>The name of the border around the check box.</summary>
    private const string MainBorderName = "MainBorder";

    /// <summary>The name of the panel that stacks the box and the large image above the label.</summary>
    private const string StackPanelName = "StackPanel";

    /// <summary>The name of the large image.</summary>
    private const string ImageName = "Image";

    /// <summary>The name of the small image.</summary>
    private const string SmallImageName = "SmallImage";

    /// <summary>The name of the grid around the box and the label.</summary>
    private const string GridName = "Grid";

    /// <summary>The name of the border inside the box that shows the state of the check box.</summary>
    private const string MiddleBorderName = "MiddleBorder";

    /// <summary>The name of the border inside the box with the inner highlight.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The name of the check mark.</summary>
    private const string CheckMarkName = "CheckMark";

    /// <summary>The name of the grid around the label.</summary>
    private const string TwoLineTextPanelName = "TwoLineTextPanel";

    /// <summary>The name of the label.</summary>
    private const string TwoLineTextName = "TwoLineText";

    /// <summary>The name of the rectangle that shows the keyboard focus.</summary>
    private const string FocusVisualName = "FocusVisual";

    /// <summary>The column of the small image.</summary>
    private const int SmallImageColumn = 1;

    /// <summary>The column of the label.</summary>
    private const int LabelColumn = 2;

    /// <summary>The side of the large image.</summary>
    private const double LargeImageSize = 32;

    /// <summary>The side of the small image.</summary>
    private const double SmallImageSize = 16;

    /// <summary>The smallest width of a check box with a large image.</summary>
    private const double LargeMinWidth = 44;

    /// <summary>The smallest width of a check box with a small image.</summary>
    private const double SmallMinWidth = 22;

    /// <summary>The height of a check box with a large image.</summary>
    private const double LargeHeight = 66;

    /// <summary>The height of a check box with a small image or without an image.</summary>
    private const double SmallHeight = 22;

    /// <summary>The smallest height of the label of a check box with a large image, which has room for two lines.</summary>
    private const double LargeLabelMinHeight = 26;

    /// <summary>The height of a line of the label.</summary>
    private const double LabelLineHeight = 13;

    /// <summary>The side of the box.</summary>
    private const double BoxSize = 13;

    /// <summary>The opacity of the images and the box of a disabled check box.</summary>
    private const double DisabledOpacity = 0.5;

    /// <summary>The opacity of a check mark that is shown.</summary>
    private const double ShownOpacity = 1;

    /// <summary>The time the check mark takes to fade in, in milliseconds.</summary>
    private const double CheckMarkFadeIn = 200;

    /// <summary>The time the check mark takes to fade out, in milliseconds.</summary>
    private const double CheckMarkFadeOut = 400;

    /// <summary>The thickness of the outline of the check mark.</summary>
    private const double CheckMarkStrokeThickness = 0.4;

    /// <summary>The length of a dash of the rectangle that shows the keyboard focus.</summary>
    private const double DashLength = 1;

    /// <summary>The length of a gap of the rectangle that shows the keyboard focus.</summary>
    private const double DashGap = 2;

    /// <summary>The offset where the gradients of the box under high contrast change from one color to the other.</summary>
    private const double HighContrastSplitOffset = 0.5;

    /// <summary>The geometry of the check mark.</summary>
    private const string CheckMarkData = "M 0,5.1 L 1.7,5.2 L 3.4,7.1 L 8,0.4 L 9.2,0 L 3.3,10.8 Z";

    /// <summary>The geometry of the check mark under high contrast.</summary>
    private const string HighContrastCheckMarkData = "M10,1.2L4.5,7.3 1.5,5 1.5,7.5 4.5,10 4.5,10 10,4Z";

    /// <summary>The margin of the box and the label inside the grid.</summary>
    private static readonly Thickness BoxMargin = new(1);

    /// <summary>The margin of the label of a check box with a large image.</summary>
    private static readonly Thickness LargeLabelMargin = new(5, 0, 5, 0);

    /// <summary>The margin of the label of a check box with a small image.</summary>
    private static readonly Thickness SmallLabelMargin = new(2, 0, 2, 0);

    /// <summary>The margin of the small image.</summary>
    private static readonly Thickness SmallImageMargin = new(2, 0, 1, 0);

    /// <summary>The border of a check box in a control group: only the line that separates it from the next control.</summary>
    private static readonly Thickness GroupedBorderThickness = new(0, 0, 1, 0);

    /// <summary>The geometry of the check mark.</summary>
    private static readonly Geometry CheckMarkGeometry = CreateGeometry(CheckMarkData);

    /// <summary>The geometry of the check mark under high contrast.</summary>
    private static readonly Geometry HighContrastCheckMarkGeometry = CreateGeometry(HighContrastCheckMarkData);

    /// <summary>The foreground of a disabled check box.</summary>
    private static readonly Brush DisabledForeground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));

    /// <summary>The border of the box.</summary>
    private static readonly Brush BoxBorderBrush = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0xB5, 0xBE, 0xDE));

    /// <summary>The background of the box.</summary>
    private static readonly Brush BoxBackground = CreateDiagonalGradient(
        (Color.FromArgb(0xFF, 0xE7, 0xE7, 0xF7), 0),
        (Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), 1));

    /// <summary>The highlight inside the border of the box.</summary>
    private static readonly Brush InnerHighlight = CreateDiagonalGradient(
        (Color.FromArgb(0x80, 0xF7, 0xF7, 0xFF), 0),
        (Color.FromArgb(0xF0, 0xF7, 0xF7, 0xFF), 1));

    /// <summary>Creates the default style: a check box with a light box that takes the brushes of its states from its ribbon.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonCheckBox));
        style.Setters.Add(new Setter(BackgroundProperty, BoxBackground));
        style.Setters.Add(new Setter(BorderBrushProperty, BoxBorderBrush));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(MouseOverBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBorderBrushProperty)));
        style.Setters.Add(new Setter(MouseOverBackgroundProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBackgroundProperty)));
        style.Setters.Add(new Setter(PressedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.PressedBorderBrushProperty)));
        style.Setters.Add(new Setter(PressedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.PressedBackgroundProperty)));
        style.Setters.Add(new Setter(CheckedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.CheckedBorderBrushProperty)));
        style.Setters.Add(new Setter(CheckedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.CheckedBackgroundProperty)));
        style.Setters.Add(new Setter(FocusedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.FocusedBorderBrushProperty)));
        style.Setters.Add(new Setter(FocusedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.FocusedBackgroundProperty)));
        style.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        TemplateTree.AddToolTipTiming(style);
        style.Setters.Add(new Setter(
            QuickAccessToolBarControlSizeDefinitionProperty,
            RibbonControlSizeDefinition.GetFrozenControlSizeDefinition(RibbonImageSize.Collapsed, true)));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        return style;
    }

    /// <summary>Creates the default template with the triggers for the size, the state and the high contrast colors of the check box.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonCheckBox)) { Factory = CreateTemplateTree };
        AddSizeTriggers(template.Triggers);
        AddDisabledAndHighContrastTriggers(template.Triggers);
        AddStateTriggers(template.Triggers);
        AddHighlightTriggers(template.Triggers);
        AddControlGroupTriggers(template.Triggers);
        return template;
    }

    /// <summary>Adds the triggers that arrange the box, the images and the label for the size the ribbon gives the check box.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddSizeTriggers(TriggerCollection triggers)
    {
        var imageSize = TemplateTree.SelfBinding(ControlSizeDefinitionProperty, RibbonControlSizeDefinition.ImageSizeProperty);
        triggers.Add(TemplateTree.CreateDataTrigger(
            imageSize,
            RibbonImageSize.Large,
            new Setter(MinWidthProperty, LargeMinWidth),
            new Setter(HeightProperty, LargeHeight),
            new Setter(MinHeightProperty, LargeLabelMinHeight, GridName),
            new Setter(RibbonTwoLineText.HasTwoLinesProperty, true, TwoLineTextName)));
        triggers.Add(TemplateTree.CreateDataTrigger(
            imageSize,
            RibbonImageSize.Small,
            new Setter(MinWidthProperty, SmallMinWidth),
            new Setter(HeightProperty, SmallHeight),
            new Setter(VisibilityProperty, Visibility.Collapsed, ImageName),
            new Setter(VisibilityProperty, Visibility.Visible, SmallImageName),
            new Setter(MarginProperty, SmallLabelMargin, TwoLineTextName),
            new Setter(StackPanel.OrientationProperty, Orientation.Horizontal, StackPanelName),
            new Setter(RibbonTwoLineText.HasTwoLinesProperty, false, TwoLineTextName)));

        // In the quick access toolbar the toolbar decides how high a small check box is.
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(imageSize, RibbonImageSize.Small), (TemplateTree.SelfBinding(IsInQuickAccessToolBarProperty), true)],
            new Setter(HeightProperty, double.NaN)));
        triggers.Add(TemplateTree.CreateDataTrigger(
            TemplateTree.SelfBinding(ControlSizeDefinitionProperty, RibbonControlSizeDefinition.IsLabelVisibleProperty),
            false,
            new Setter(VisibilityProperty, Visibility.Collapsed, TwoLineTextPanelName)));
        triggers.Add(TemplateTree.CreateDataTrigger(
            imageSize,
            RibbonImageSize.Collapsed,
            new Setter(VisibilityProperty, Visibility.Collapsed, ImageName),
            new Setter(VisibilityProperty, Visibility.Collapsed, SmallImageName),
            new Setter(HeightProperty, SmallHeight)));
    }

    /// <summary>Adds the triggers for the disabled state and the one that gives the box the system colors under high contrast.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddDisabledAndHighContrastTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateTrigger(
            IsEnabledProperty,
            false,
            new Setter(OpacityProperty, DisabledOpacity, ImageName),
            new Setter(OpacityProperty, DisabledOpacity, SmallImageName),
            new Setter(OpacityProperty, DisabledOpacity, CheckBorderTemplatePart),
            new Setter(TextElement.ForegroundProperty, DisabledForeground, MainBorderName)));
        triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(Border.BorderBrushProperty, CreateHighContrastGradient(static () => SystemColors.ControlDarkColor, static () => SystemColors.ControlLightLightColor), CheckBorderTemplatePart),
            new Setter(Border.BackgroundProperty, CreateHighContrastGradient(static () => SystemColors.ControlDarkDarkColor, static () => SystemColors.ControlLightColor), CheckBorderTemplatePart),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), MiddleBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), MiddleBorderName),
            new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey), CheckMarkName),
            new Setter(Shapes.Path.DataProperty, HighContrastCheckMarkGeometry, CheckMarkName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, InnerBorderName),
            new Setter(Shape.StrokeProperty, new DynamicResourceExtension(SystemColors.WindowFrameBrushKey), FocusVisualName),
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), MainBorderName)));
    }

    /// <summary>Creates a storyboard that fades the check mark to an opacity.</summary>
    /// <param name="opacity">The opacity the check mark ends with.</param>
    /// <param name="milliseconds">The time the fade takes, in milliseconds.</param>
    /// <returns>The storyboard.</returns>
    private static Storyboard CreateCheckMarkFade(double opacity, double milliseconds)
    {
        var animation = new DoubleAnimation { To = opacity, Duration = TimeSpan.FromMilliseconds(milliseconds) };
        Storyboard.SetTargetName(animation, CheckMarkName);
        Storyboard.SetTargetProperty(animation, new(OpacityProperty));
        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        return storyboard;
    }

    /// <summary>Adds the triggers that show the mouse, the checked state, the focus and a press in the box, outside high contrast.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddStateTriggers(TriggerCollection triggers)
    {
        triggers.Add(CreateStateTrigger(IsMouseOverProperty, MouseOverBorderBrushProperty, MouseOverBackgroundProperty));
        var isChecked = CreateStateTrigger(IsCheckedProperty, CheckedBorderBrushProperty, CheckedBackgroundProperty);

        // The check mark fades in when the box is checked and out when it is cleared.
        isChecked.EnterActions.Add(new BeginStoryboard { Storyboard = CreateCheckMarkFade(ShownOpacity, CheckMarkFadeIn) });
        isChecked.ExitActions.Add(new BeginStoryboard { Storyboard = CreateCheckMarkFade(0, CheckMarkFadeOut) });
        triggers.Add(isChecked);
        triggers.Add(CreateStateTrigger(IsKeyboardFocusedProperty, FocusedBorderBrushProperty, FocusedBackgroundProperty));
        triggers.Add(TemplateTree.CreateTrigger(ShowKeyboardCuesProperty, true, new Setter(VisibilityProperty, Visibility.Visible, FocusVisualName)));
        triggers.Add(CreateStateTrigger(IsPressedProperty, PressedBorderBrushProperty, PressedBackgroundProperty));
    }

    /// <summary>Adds the triggers that light the box of a checked check box while the mouse is over it or it has the focus, or of a pressed one that has the focus.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddHighlightTriggers(TriggerCollection triggers)
    {
        var highlight = new Setter(Border.BackgroundProperty, TemplateTree.CheckedMiddleHighlight, InnerBorderName);
        triggers.Add(TemplateTree.CreateMultiTrigger([(IsCheckedProperty, true), (IsMouseOverProperty, true)], highlight));
        triggers.Add(TemplateTree.CreateMultiTrigger([(IsCheckedProperty, true), (IsKeyboardFocusedProperty, true)], highlight));
        triggers.Add(TemplateTree.CreateMultiTrigger([(IsPressedProperty, true), (IsKeyboardFocusedProperty, true)], highlight));
    }

    /// <summary>Adds the triggers for a check box in a control group, and the high contrast ones for the check mark, the group and the disabled state.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddControlGroupTriggers(TriggerCollection triggers)
    {
        var highContrast = SystemParametersProxy.CreateHighContrastBinding();
        triggers.Add(TemplateTree.CreateTrigger(
            IsInControlGroupProperty,
            true,
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(RibbonProperty, BorderBrushProperty), MainBorderName),
            new Setter(Border.BorderThicknessProperty, GroupedBorderThickness, MainBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(highContrast, true), (TemplateTree.SelfBinding(IsCheckedProperty), true)],
            new Setter(OpacityProperty, ShownOpacity, CheckMarkName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsInControlGroupProperty), true), (highContrast, true)],
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey), MainBorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsEnabledProperty), false), (highContrast, true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), MainBorderName)));
    }

    /// <summary>Creates the trigger that gives the box the brushes of a state while the state is on and the desktop does not use high contrast.</summary>
    /// <param name="state">The state property of the check box.</param>
    /// <param name="borderBrush">The property of the check box with the brush of the border in the state.</param>
    /// <param name="background">The property of the check box with the background in the state.</param>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateStateTrigger(DependencyProperty state, DependencyProperty borderBrush, DependencyProperty background) =>
        TemplateTree.CreateMultiDataTrigger(
            [(SystemParametersProxy.CreateHighContrastBinding(), false), (TemplateTree.SelfBinding(state), true)],
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(borderBrush), CheckBorderTemplatePart),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(borderBrush), MiddleBorderName),
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(background), MiddleBorderName));

    /// <summary>Parses the geometry of a check mark.</summary>
    /// <param name="data">The path data.</param>
    /// <returns>The frozen geometry.</returns>
    private static Geometry CreateGeometry(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Creates a frozen gradient that runs from the top left to the bottom right corner.</summary>
    /// <param name="stops">The colors with their offsets.</param>
    /// <returns>The brush.</returns>
    private static LinearGradientBrush CreateDiagonalGradient(params (Color Color, double Offset)[] stops)
    {
        var brush = new LinearGradientBrush { StartPoint = default, EndPoint = new(1, 1) };
        foreach (var (color, offset) in stops)
        {
            brush.GradientStops.Add(new(color, offset));
        }

        brush.Freeze();
        return brush;
    }

    /// <summary>
    /// Creates the binding that gives the box the diagonal gradient WPF defines with colors of the system, which are read when the setter takes effect
    /// so that the gradient follows the system colors in force at that time.
    /// </summary>
    /// <param name="firstColor">Reads the system color of the first half of the gradient.</param>
    /// <param name="secondColor">Reads the system color of the second half of the gradient.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateHighContrastGradient(Func<Color> firstColor, Func<Color> secondColor) =>
        new() { RelativeSource = new(RelativeSourceMode.Self), Converter = new HighContrastGradientConverter(firstColor, secondColor) };

    /// <summary>Builds the tree of the default template: the box, the images and the label inside a border.</summary>
    /// <param name="owner">The check box.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateTemplateTree(Control owner)
    {
        var mainBorder = new Border { Margin = BoxMargin };
        var names = TemplateTree.CreateNames(mainBorder);
        _ = TemplateTree.Named(names, MainBorderName, mainBorder);
        var panel = TemplateTree.Named(names, StackPanelName, new StackPanel
        {
            Background = Brushes.Transparent,
            Margin = BoxMargin,
            SnapsToDevicePixels = true,
        });
        panel.SetTemplateValue(StackPanel.OrientationProperty, Orientation.Vertical);
        _ = panel.Children.Add(CreateImage(owner, names));
        _ = panel.Children.Add(CreateContent(owner, names));
        mainBorder.Child = panel;
        return mainBorder;
    }

    /// <summary>Builds the large image of the template.</summary>
    /// <param name="owner">The check box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The image.</returns>
    private static Image CreateImage(Control owner, NameScope names)
    {
        var image = TemplateTree.Named(names, ImageName, new Image
        {
            Height = LargeImageSize,
            Width = LargeImageSize,
            Margin = BoxMargin,
            VerticalAlignment = VerticalAlignment.Center,
        });
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
        TemplateTree.Bind(image, Image.SourceProperty, owner, LargeImageSourceProperty);
        TemplateTree.Bind(image, HorizontalAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        return image;
    }

    /// <summary>Builds the grid that holds the box, the small image and the label.</summary>
    /// <param name="owner">The check box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateContent(Control owner, NameScope names)
    {
        var grid = TemplateTree.Named(names, GridName, new Grid { VerticalAlignment = VerticalAlignment.Center });
        TemplateTree.Bind(grid, HorizontalAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        var row = new Grid { VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center, Margin = BoxMargin };
        row.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        var boxHolder = new Grid { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        _ = boxHolder.Children.Add(CreateBox(owner, names));
        _ = row.Children.Add(boxHolder);
        var smallImage = CreateSmallImage(owner, names);
        Grid.SetColumn(smallImage, SmallImageColumn);
        _ = row.Children.Add(smallImage);
        var labelPanel = CreateLabel(owner, names);
        Grid.SetColumn(labelPanel, LabelColumn);
        _ = row.Children.Add(labelPanel);
        _ = grid.Children.Add(row);
        return grid;
    }

    /// <summary>Builds the box with its borders and the check mark.</summary>
    /// <param name="owner">The check box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The border that draws the box.</returns>
    private static Border CreateBox(Control owner, NameScope names)
    {
        var box = TemplateTree.Named(names, CheckBorderTemplatePart, new Border { Height = BoxSize, Width = BoxSize });
        box.SetTemplateValue(Border.BackgroundProperty, Brushes.White);
        TemplateTree.Bind(box, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(box, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        var content = new Grid();
        var middle = TemplateTree.Named(names, MiddleBorderName, new Border { BorderThickness = new(1), Margin = BoxMargin });
        TemplateTree.Bind(middle, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(middle, Border.BackgroundProperty, owner, BackgroundProperty);
        _ = content.Children.Add(middle);
        var inner = TemplateTree.Named(names, InnerBorderName, new Border { BorderThickness = new(1), Margin = BoxMargin });
        inner.SetTemplateValue(Border.BackgroundProperty, Brushes.Transparent);
        inner.SetTemplateValue(Border.BorderBrushProperty, InnerHighlight);
        _ = content.Children.Add(inner);
        _ = content.Children.Add(CreateCheckMark(owner, names));
        box.Child = content;
        return box;
    }

    /// <summary>Builds the check mark, which is invisible until the check box is checked.</summary>
    /// <param name="owner">The check box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The check mark.</returns>
    private static Shapes.Path CreateCheckMark(Control owner, NameScope names)
    {
        var checkMark = TemplateTree.Named(names, CheckMarkName, new Shapes.Path { StrokeThickness = CheckMarkStrokeThickness, FlowDirection = FlowDirection.LeftToRight });
        checkMark.SetTemplateResourceReference(Shape.StrokeProperty, SystemColors.ControlLightBrushKey);
        checkMark.SetTemplateValue(Shapes.Path.DataProperty, CheckMarkGeometry);
        checkMark.SetTemplateValue(OpacityProperty, 0.0);
        TemplateTree.Bind(checkMark, Shape.FillProperty, owner, ForegroundProperty);
        return checkMark;
    }

    /// <summary>Builds the small image of the template, which is hidden until the check box is small.</summary>
    /// <param name="owner">The check box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The image.</returns>
    private static Image CreateSmallImage(Control owner, NameScope names)
    {
        var image = TemplateTree.Named(names, SmallImageName, new Image
        {
            Height = SmallImageSize,
            Width = SmallImageSize,
            Margin = SmallImageMargin,
            VerticalAlignment = VerticalAlignment.Center,
        });
        image.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
        TemplateTree.Bind(image, Image.SourceProperty, owner, SmallImageSourceProperty);
        TemplateTree.Bind(image, HorizontalAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        return image;
    }

    /// <summary>Builds the label of the template with the rectangle that shows the keyboard focus.</summary>
    /// <param name="owner">The check box.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The grid with the label.</returns>
    private static Grid CreateLabel(Control owner, NameScope names)
    {
        var panel = TemplateTree.Named(names, TwoLineTextPanelName, new Grid { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center });
        var label = TemplateTree.Named(names, TwoLineTextName, new RibbonTwoLineText
        {
            TextAlignment = TextAlignment.Center,
            LineHeight = LabelLineHeight,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
        });
        label.SetTemplateValue(MarginProperty, LargeLabelMargin);
        TemplateTree.Bind(label, RibbonTwoLineText.TextProperty, owner, LabelProperty);
        _ = panel.Children.Add(label);
        var focusVisual = TemplateTree.Named(names, FocusVisualName, new Rectangle
        {
            Margin = BoxMargin,
            StrokeThickness = 1,
            StrokeDashArray = [DashLength, DashGap],
        });
        focusVisual.SetTemplateValue(Shape.StrokeProperty, Brushes.Black);
        focusVisual.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        _ = panel.Children.Add(focusVisual);
        return panel;
    }

    /// <summary>Gives the border of the box of a check box under high contrast the diagonal gradient WPF defines with two colors of the system.</summary>
    /// <param name="firstColor">Reads the system color of the first half of the gradient.</param>
    /// <param name="secondColor">Reads the system color of the second half of the gradient.</param>
    private sealed class HighContrastGradientConverter(Func<Color> firstColor, Func<Color> secondColor) : IValueConverter
    {
        /// <summary>Creates the gradient from the colors the system has now.</summary>
        /// <param name="value">The element the gradient is for.</param>
        /// <param name="targetType">The type of the target property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>The frozen gradient.</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var first = firstColor();
            var second = secondColor();
            return CreateDiagonalGradient((first, 0), (first, HighContrastSplitOffset), (second, HighContrastSplitOffset), (second, 1));
        }

        /// <summary>Not supported.</summary>
        /// <param name="value">The value.</param>
        /// <param name="targetType">The type of the source property.</param>
        /// <param name="parameter">The parameter of the converter.</param>
        /// <param name="culture">The culture.</param>
        /// <returns>Nothing.</returns>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
