// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
extern alias aero2;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;
using ShapePath = System.Windows.Shapes.Path;

namespace RPF.Themes.Tests.GeneratedAero2;

/// <summary>Part 14 of the theme dictionary themes/aero2.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class Aero2NormalColorDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 4299 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create300(FrameworkElementFactory grid4)
    {
        var path11 = new FrameworkElementFactory(typeof(ShapePath));
        path11.SetValue(Grid.ColumnProperty, 0);
        path11.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        path11.SetValue(UIElement.IsHitTestVisibleProperty, false);
        path11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2000));
        path11.SetValue(Grid.ColumnSpanProperty, Int3);
        path11.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        path11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path11.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM22576721035Q271937314242103));
        var gradientStop13 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#A0C2CCE7"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop13);
        var gradientStop14 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#60FFFFFF"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop14);
        var linearGradientBrush12 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush12.GradientStops.Add(gradientStop13);
        linearGradientBrush12.GradientStops.Add(gradientStop14);
        ThemeBuildSupport.Freeze(linearGradientBrush12);
        path11.SetValue(Shape.FillProperty, linearGradientBrush12);
        var gradientStop16 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFB7C2E3"), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop16);
        var gradientStop17 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextA0FFFFFF), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop17);
        var linearGradientBrush15 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush15.GradientStops.Add(gradientStop16);
        linearGradientBrush15.GradientStops.Add(gradientStop17);
        ThemeBuildSupport.Freeze(linearGradientBrush15);
        path11.SetValue(Shape.StrokeProperty, linearGradientBrush15);
        grid4.AppendChild(path11);
        Create301(grid4);
    }

    /// <summary>Adds more to an object of an earlier method (line 4333 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create301(FrameworkElementFactory grid4)
    {
        var button18 = new FrameworkElementFactory(typeof(Button));
        button18.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text463]!);
        button18.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,0,2,0"));
        button18.SetValue(Grid.ColumnProperty, 0);
        grid4.AppendChild(button18);
        var button19 = new FrameworkElementFactory(typeof(Button));
        button19.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text468]!);
        button19.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2000));
        button19.SetValue(Grid.ColumnProperty, 1);
        grid4.AppendChild(button19);
    }

    /// <summary>Creates top level resource 150 of the dictionary (line 4392 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create304()
    {
        var style1 = new Style(typeof(NavigationWindow));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text469]!));
        return style1;
    }

    /// <summary>Creates top level resource 155 of the dictionary (line 4428 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create309()
    {
        var style1 = new Style(typeof(ProgressBar));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, (Brush)_resources[Text483]!));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text485]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text486]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var grid3 = new FrameworkElementFactory(typeof(Grid), "TemplateRoot");
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create310));
        var border4 = new FrameworkElementFactory(typeof(Border));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid3.AppendChild(border4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextPART_Track);
        grid3.AppendChild(rectangle5);
        var grid6 = new FrameworkElementFactory(typeof(Grid), "PART_Indicator");
        grid6.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        grid6.SetValue(UIElement.ClipToBoundsProperty, true);
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), "Indicator");
        rectangle7.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        grid6.AppendChild(rectangle7);
        var rectangle8 = new FrameworkElementFactory(typeof(Rectangle), TextAnimation);
        rectangle8.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text0505));
        rectangle8.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        rectangle8.SetValue(UIElement.RenderTransformProperty, ThemeBuildSupport.Fresh(Create311));
        grid6.AppendChild(rectangle8);
        grid3.AppendChild(grid6);
        var controlTemplate2 = new ControlTemplate(typeof(ProgressBar)) { VisualTree = grid3 };
        var trigger9 = new Trigger { Property = ProgressBar.OrientationProperty, Value = Orientation.Vertical };
        Create312(trigger9);
        controlTemplate2.Triggers.Add(trigger9);
        Create313(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 168 of the dictionary (line 4513 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create326()
    {
        var style1 = new Style(typeof(RadioButton));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text241]!));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text499]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text500]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var grid3 = new FrameworkElementFactory(typeof(Grid), TextTemplateRoot);
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid3.AppendChild(columnDefinition5);
        var border6 = new FrameworkElementFactory(typeof(Border), TextRadioButtonBorder);
        border6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,1,2,1"));
        border6.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        border6.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        border6.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border6.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("100"));
        var grid7 = new FrameworkElementFactory(typeof(Grid), "markGrid");
        grid7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        var ellipse8 = new FrameworkElementFactory(typeof(Ellipse), TextOptionMark);
        ellipse8.SetValue(UIElement.OpacityProperty, 0.0);
        ellipse8.SetValue(FrameworkElement.MinWidthProperty, Double6);
        Create327(ellipse8);
        grid7.AppendChild(ellipse8);
        border6.AppendChild(grid7);
        grid3.AppendChild(border6);
        Create328(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(RadioButton)) { VisualTree = grid3 };
        Create329(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4536 of the XAML).</summary>
    /// <param name="ellipse8">The object to add to.</param>
    private void Create327(FrameworkElementFactory ellipse8)
    {
        ellipse8.SetValue(FrameworkElement.MinHeightProperty, Double6);
        ellipse8.SetValue(Shape.FillProperty, (Brush)_resources[Text501]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 4549 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create329(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = ContentControl.HasContentProperty, Value = true };
        trigger9.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text242]!));
        trigger9.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("4,-1,0,0")));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text502]!, TextRadioButtonBorder));
        trigger10.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text503]!, TextRadioButtonBorder));
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text504]!, TextOptionMark));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text508]!, TextRadioButtonBorder));
        trigger11.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text509]!, TextRadioButtonBorder));
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text510]!, TextOptionMark));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger12.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text505]!, TextRadioButtonBorder));
        trigger12.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text506]!, TextRadioButtonBorder));
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text507]!, TextOptionMark));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger13.Setters.Add(new Setter(UIElement.OpacityProperty, 1.0, TextOptionMark));
        controlTemplate2.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = null };
        trigger14.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_56, TextOptionMark));
        controlTemplate2.Triggers.Add(trigger14);
    }

    /// <summary>Creates top level resource 170 of the dictionary (line 4598 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create331()
    {
        var style1 = new Style(typeof(ResizeGrip));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarWidthKey)));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarHeightKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var path4 = new FrameworkElementFactory(typeof(ShapePath));
        path4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        path4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        path4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,2,2"));
        path4.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 9,0 L 11,0 L 11,11 L 0,11 L 0,9 L 3,9 L 3,6 L 6,6 L 6,3 L 9,3 z"));
        var geometryDrawing7 = new GeometryDrawing { Brush = (Brush)_resources[Text517]!, Geometry = ThemeBuildSupport.GeometryOf("M 0,0 L 2,0 L 2,2 L 0,2 z") };
        ThemeBuildSupport.Freeze(geometryDrawing7);
        var drawingGroup6 = new DrawingGroup();
        drawingGroup6.Children.Add(geometryDrawing7);
        ThemeBuildSupport.Freeze(drawingGroup6);
        var drawingBrush5 = new DrawingBrush
        {
            Viewbox = ThemeBuildSupport.RectOf(Text0033),
            Viewport = ThemeBuildSupport.RectOf(Text0033),
            TileMode = TileMode.Tile,
            ViewportUnits = BrushMappingMode.Absolute,
            ViewboxUnits = BrushMappingMode.Absolute,
            Drawing = drawingGroup6
        };
        ThemeBuildSupport.Freeze(drawingBrush5);
        path4.SetValue(Shape.FillProperty, drawingBrush5);
        grid3.AppendChild(path4);
        var controlTemplate2 = new ControlTemplate(typeof(ResizeGrip)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 188 of the dictionary (line 4672 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create349()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text241]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder2);
        border3.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border3.SetValue(Border.BackgroundProperty, (Brush)_resources[Text526]!);
        border3.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text528]!);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        contentPresenter4.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(UIElement.FocusableProperty, false);
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text533]!, TextBorder2));
        trigger5.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text535]!, TextBorder2));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text540]!, TextBorder2));
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text541]!, TextBorder2));
        controlTemplate2.Triggers.Add(trigger6);
        Create350(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4704 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create350(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_56, TextContentPresenter));
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text544]!, TextBorder2));
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text545]!, TextBorder2));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 189 of the dictionary (line 4715 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create351()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle), TextRectangle);
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        rectangle3.SetValue(Shape.FillProperty, (Brush)_resources[Text531]!);
        rectangle3.SetValue(FrameworkElement.HeightProperty, new TemplateBindingExtension(FrameworkElement.HeightProperty));
        rectangle3.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.WidthProperty));
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = rectangle3 };
        var trigger4 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text538]!, TextRectangle));
        controlTemplate2.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger5.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text542]!, TextRectangle));
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 191 of the dictionary (line 4763 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create353()
    {
        var style1 = new Style(typeof(ScrollBar));
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text526]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text528]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text10)));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarWidthKey)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarWidthKey)));
        var grid3 = new FrameworkElementFactory(typeof(Grid), "Bg");
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetResourceReference(RowDefinition.MaxHeightProperty, SystemParameters.VerticalScrollBarButtonHeightKey);
        grid3.AppendChild(rowDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf("0.00001*"));
        grid3.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetResourceReference(RowDefinition.MaxHeightProperty, SystemParameters.VerticalScrollBarButtonHeightKey);
        grid3.AppendChild(rowDefinition6);
        var border7 = new FrameworkElementFactory(typeof(Border));
        border7.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border7.SetValue(Grid.RowProperty, 1);
        border7.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border7.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        grid3.AppendChild(border7);
        var repeatButton8 = new FrameworkElementFactory(typeof(RepeatButton), TextPART_LineUpButton);
        repeatButton8.SetValue(ButtonBase.CommandProperty, ScrollBar.LineUpCommand);
        Create354(repeatButton8);
        grid3.AppendChild(repeatButton8);
        Create355(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollBar)) { VisualTree = grid3 };
        Create356(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create357(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4786 of the XAML).</summary>
    /// <param name="repeatButton8">The object to add to.</param>
    private void Create354(FrameworkElementFactory repeatButton8)
    {
        repeatButton8.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        repeatButton8.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text550]!);
        var path9 = new FrameworkElementFactory(typeof(ShapePath), TextArrowTop);
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM04C040606063525352535257676));
        path9.SetValue(Shape.StretchProperty, Stretch.Uniform);
        path9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,4,3,3"));
        path9.SetValue(Shape.FillProperty, (Brush)_resources[Text529]!);
        repeatButton8.AppendChild(path9);
    }

    /// <summary>Adds more to an object of an earlier method (line 4796 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create355(FrameworkElementFactory grid3)
    {
        var track9 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track9.SetValue(Track.IsDirectionReversedProperty, true);
        track9.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        track9.SetValue(Grid.RowProperty, 1);
        var repeatButton10 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton10.SetValue(ButtonBase.CommandProperty, ScrollBar.PageUpCommand);
        repeatButton10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text549]!);
        var repeatButton11 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton11.SetValue(ButtonBase.CommandProperty, ScrollBar.PageDownCommand);
        repeatButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text549]!);
        var thumb12 = new FrameworkElementFactory(typeof(Thumb));
        thumb12.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text552]!);
        track9.AppendChild(repeatButton10);
        track9.AppendChild(repeatButton11);
        track9.AppendChild(thumb12);
        grid3.AppendChild(track9);
        var repeatButton13 = new FrameworkElementFactory(typeof(RepeatButton), TextPART_LineDownButton);
        repeatButton13.SetValue(ButtonBase.CommandProperty, ScrollBar.LineDownCommand);
        repeatButton13.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        repeatButton13.SetValue(Grid.RowProperty, Int2);
        repeatButton13.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text550]!);
        var path14 = new FrameworkElementFactory(typeof(ShapePath), TextArrowBottom);
        path14.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM025C02500500500535435435470));
        path14.SetValue(Shape.StretchProperty, Stretch.Uniform);
        path14.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,4,3,3"));
        path14.SetValue(Shape.FillProperty, (Brush)_resources[Text529]!);
        repeatButton13.AppendChild(path14);
        grid3.AppendChild(repeatButton13);
    }

    /// <summary>Adds more to an object of an earlier method (line 4823 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create356(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger9 = new MultiDataTrigger();
        multiDataTrigger9.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(UIElement.IsMouseOverProperty), ElementName = TextPART_LineDownButton }, Value = true });
        multiDataTrigger9.Conditions.Add(new Condition { Binding = new Binding { Path = new(ButtonBase.IsPressedProperty), ElementName = TextPART_LineDownButton }, Value = true });
        multiDataTrigger9.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text543]!, TextArrowBottom));
        controlTemplate2.Triggers.Add(multiDataTrigger9);
        var multiDataTrigger10 = new MultiDataTrigger();
        multiDataTrigger10.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsMouseOverProperty), ElementName = TextPART_LineUpButton }, Value = true });
        multiDataTrigger10.Conditions.Add(new Condition { Binding = new Binding { Path = new(ButtonBase.IsPressedProperty), ElementName = TextPART_LineUpButton }, Value = true });
        multiDataTrigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text543]!, TextArrowTop));
        controlTemplate2.Triggers.Add(multiDataTrigger10);
        var multiDataTrigger11 = new MultiDataTrigger();
        multiDataTrigger11.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(UIElement.IsMouseOverProperty), ElementName = TextPART_LineDownButton }, Value = true });
        multiDataTrigger11.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ButtonBase.IsPressedProperty), ElementName = TextPART_LineDownButton }, Value = false });
        multiDataTrigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text536]!, TextArrowBottom));
        controlTemplate2.Triggers.Add(multiDataTrigger11);
        var multiDataTrigger12 = new MultiDataTrigger();
        multiDataTrigger12.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsMouseOverProperty), ElementName = TextPART_LineUpButton }, Value = true });
        multiDataTrigger12.Conditions.Add(new Condition { Binding = new Binding { Path = new(ButtonBase.IsPressedProperty), ElementName = TextPART_LineUpButton }, Value = false });
        multiDataTrigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text536]!, TextArrowTop));
        controlTemplate2.Triggers.Add(multiDataTrigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text546]!, TextArrowTop));
        trigger13.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text546]!, TextArrowBottom));
        controlTemplate2.Triggers.Add(trigger13);
    }

    /// <summary>Adds more to an object of an earlier method (line 4860 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create357(Style style1)
    {
        var trigger9 = new Trigger { Property = ScrollBar.OrientationProperty, Value = Orientation.Horizontal };
        trigger9.Setters.Add(new Setter(FrameworkElement.WidthProperty, double.NaN));
        trigger9.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        trigger9.Setters.Add(new Setter(FrameworkElement.HeightProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarHeightKey)));
        trigger9.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarHeightKey)));
        trigger9.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text012)));
        var grid11 = new FrameworkElementFactory(typeof(Grid), "Bg");
        grid11.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition12 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition12.SetResourceReference(ColumnDefinition.MaxWidthProperty, SystemParameters.HorizontalScrollBarButtonWidthKey);
        grid11.AppendChild(columnDefinition12);
        var columnDefinition13 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition13.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("0.00001*"));
        grid11.AppendChild(columnDefinition13);
        var columnDefinition14 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition14.SetResourceReference(ColumnDefinition.MaxWidthProperty, SystemParameters.HorizontalScrollBarButtonWidthKey);
        grid11.AppendChild(columnDefinition14);
        var border15 = new FrameworkElementFactory(typeof(Border));
        border15.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border15.SetValue(Grid.ColumnProperty, 1);
        border15.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border15.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        grid11.AppendChild(border15);
        var repeatButton16 = new FrameworkElementFactory(typeof(RepeatButton), TextPART_LineLeftButton);
        repeatButton16.SetValue(ButtonBase.CommandProperty, ScrollBar.LineLeftCommand);
        repeatButton16.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        repeatButton16.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text550]!);
        var path17 = new FrameworkElementFactory(typeof(ShapePath), TextArrowLeft);
        Create358(path17);
        repeatButton16.AppendChild(path17);
        grid11.AppendChild(repeatButton16);
        Create359(grid11);
        var controlTemplate10 = new ControlTemplate(typeof(ScrollBar)) { VisualTree = grid11 };
        Create360(controlTemplate10);
        trigger9.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate10));
        style1.Triggers.Add(trigger9);
    }

    /// <summary>Adds more to an object of an earlier method (line 4884 of the XAML).</summary>
    /// <param name="path17">The object to add to.</param>
    private void Create358(FrameworkElementFactory path17)
    {
        path17.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM3187C3187575757181351813518));
        path17.SetValue(Shape.StretchProperty, Stretch.Uniform);
        path17.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3));
        path17.SetValue(Shape.FillProperty, (Brush)_resources[Text529]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 4890 of the XAML).</summary>
    /// <param name="grid11">The object to add to.</param>
    private void Create359(FrameworkElementFactory grid11)
    {
        var track18 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track18.SetValue(Grid.ColumnProperty, 1);
        track18.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        var repeatButton19 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton19.SetValue(ButtonBase.CommandProperty, ScrollBar.PageLeftCommand);
        repeatButton19.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text549]!);
        var repeatButton20 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton20.SetValue(ButtonBase.CommandProperty, ScrollBar.PageRightCommand);
        repeatButton20.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text549]!);
        var thumb21 = new FrameworkElementFactory(typeof(Thumb));
        thumb21.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text554]!);
        track18.AppendChild(repeatButton19);
        track18.AppendChild(repeatButton20);
        track18.AppendChild(thumb21);
        grid11.AppendChild(track18);
        var repeatButton22 = new FrameworkElementFactory(typeof(RepeatButton), TextPART_LineRightButton);
        repeatButton22.SetValue(Grid.ColumnProperty, Int2);
        repeatButton22.SetValue(ButtonBase.CommandProperty, ScrollBar.LineRightCommand);
        repeatButton22.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        repeatButton22.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text550]!);
        var path23 = new FrameworkElementFactory(typeof(ShapePath), TextArrowRight);
        path23.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM1817C1817070707318353183531));
        path23.SetValue(Shape.StretchProperty, Stretch.Uniform);
        path23.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3));
        path23.SetValue(Shape.FillProperty, (Brush)_resources[Text529]!);
        repeatButton22.AppendChild(path23);
        grid11.AppendChild(repeatButton22);
    }

    /// <summary>Adds more to an object of an earlier method (line 4916 of the XAML).</summary>
    /// <param name="controlTemplate10">The object to add to.</param>
    private void Create360(ControlTemplate controlTemplate10)
    {
        var multiDataTrigger18 = new MultiDataTrigger();
        multiDataTrigger18.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(UIElement.IsMouseOverProperty), ElementName = TextPART_LineRightButton }, Value = true });
        multiDataTrigger18.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ButtonBase.IsPressedProperty), ElementName = TextPART_LineRightButton }, Value = true });
        multiDataTrigger18.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text543]!, TextArrowRight));
        controlTemplate10.Triggers.Add(multiDataTrigger18);
        var multiDataTrigger19 = new MultiDataTrigger();
        multiDataTrigger19.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(UIElement.IsMouseOverProperty), ElementName = TextPART_LineLeftButton }, Value = true });
        multiDataTrigger19.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ButtonBase.IsPressedProperty), ElementName = TextPART_LineLeftButton }, Value = true });
        multiDataTrigger19.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text543]!, TextArrowLeft));
        controlTemplate10.Triggers.Add(multiDataTrigger19);
        var multiDataTrigger20 = new MultiDataTrigger();
        multiDataTrigger20.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(UIElement.IsMouseOverProperty), ElementName = TextPART_LineRightButton }, Value = true });
        multiDataTrigger20.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ButtonBase.IsPressedProperty), ElementName = TextPART_LineRightButton }, Value = false });
        multiDataTrigger20.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text536]!, TextArrowRight));
        controlTemplate10.Triggers.Add(multiDataTrigger20);
        var multiDataTrigger21 = new MultiDataTrigger();
        multiDataTrigger21.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(UIElement.IsMouseOverProperty), ElementName = TextPART_LineLeftButton }, Value = true });
        multiDataTrigger21.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ButtonBase.IsPressedProperty), ElementName = TextPART_LineLeftButton }, Value = false });
        multiDataTrigger21.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text536]!, TextArrowLeft));
        controlTemplate10.Triggers.Add(multiDataTrigger21);
        var trigger22 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger22.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text546]!, TextArrowLeft));
        trigger22.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text546]!, TextArrowRight));
        controlTemplate10.Triggers.Add(trigger22);
    }

    /// <summary>Creates top level resource 205 of the dictionary (line 5010 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create374()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        grid2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid2.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);
        var path3 = new FrameworkElementFactory(typeof(ShapePath), TextGrip);
        path3.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0,0 C0,0 11,0 11,0 11,0 11,18 11,18 11,18 0,18 0,18 0,18 0,0 0,0 z"));
        path3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        path3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path3.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path3.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);
        path3.SetValue(Shape.StretchProperty, Stretch.Fill);
        path3.SetValue(Shape.FillProperty, (Brush)_resources[Text571]!);
        path3.SetValue(Shape.StrokeProperty, (Brush)_resources[Text572]!);
        grid2.AppendChild(path3);
        var controlTemplate1 = new ControlTemplate(typeof(Thumb)) { VisualTree = grid2 };
        var trigger4 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text576]!, TextGrip));
        trigger4.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text578]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger5.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text580]!, TextGrip));
        trigger5.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text582]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text584]!, TextGrip));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text585]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger6);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 206 of the dictionary (line 5041 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create375()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        grid2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid2.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);
        var path3 = new FrameworkElementFactory(typeof(ShapePath), TextGrip);
        path3.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0,6 C0,6 5.5,0 5.5,0 5.5,0 11,6 11,6 11,6 11,18 11,18 11,18 0,18 0,18 0,18 0,6 0,6 z"));
        path3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        path3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path3.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path3.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);
        path3.SetValue(Shape.StretchProperty, Stretch.Fill);
        path3.SetValue(Shape.FillProperty, (Brush)_resources[Text571]!);
        path3.SetValue(Shape.StrokeProperty, (Brush)_resources[Text572]!);
        grid2.AppendChild(path3);
        var controlTemplate1 = new ControlTemplate(typeof(Thumb)) { VisualTree = grid2 };
        var trigger4 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text576]!, TextGrip));
        trigger4.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text578]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger5.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text580]!, TextGrip));
        trigger5.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text582]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text584]!, TextGrip));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text585]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger6);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 207 of the dictionary (line 5072 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create376()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        grid2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid2.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);
        var path3 = new FrameworkElementFactory(typeof(ShapePath), TextGrip);
        path3.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0,12 C0,12 5.5,18 5.5,18 5.5,18 11,12 11,12 11,12 11,0 11,0 11,0 0,0 0,0 0,0 0,12 0,12 z"));
        path3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        path3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path3.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path3.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);
        path3.SetValue(Shape.StretchProperty, Stretch.Fill);
        path3.SetValue(Shape.FillProperty, (Brush)_resources[Text571]!);
        path3.SetValue(Shape.StrokeProperty, (Brush)_resources[Text572]!);
        grid2.AppendChild(path3);
        var controlTemplate1 = new ControlTemplate(typeof(Thumb)) { VisualTree = grid2 };
        var trigger4 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text576]!, TextGrip));
        trigger4.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text578]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger5.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text580]!, TextGrip));
        trigger5.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text582]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text584]!, TextGrip));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text585]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger6);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 208 of the dictionary (line 5100 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create377()
    {
        var border2 = new FrameworkElementFactory(typeof(Border), TextBorder2);
        border2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        rowDefinition5.SetValue(RowDefinition.MinHeightProperty, new TemplateBindingExtension(FrameworkElement.MinHeightProperty));
        grid3.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition6);
        var tickBar7 = new FrameworkElementFactory(typeof(TickBar), TextTopTick);
        tickBar7.SetValue(FrameworkElement.HeightProperty, Double4);
        tickBar7.SetValue(TickBar.PlacementProperty, TickBarPlacement.Top);
        tickBar7.SetValue(Grid.RowProperty, 0);
        tickBar7.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        tickBar7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,0,2"));
        tickBar7.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        grid3.AppendChild(tickBar7);
        var tickBar8 = new FrameworkElementFactory(typeof(TickBar), TextBottomTick);
        tickBar8.SetValue(FrameworkElement.HeightProperty, Double4);
        tickBar8.SetValue(TickBar.PlacementProperty, TickBarPlacement.Bottom);
        tickBar8.SetValue(Grid.RowProperty, Int2);
        Create378(tickBar8);
        grid3.AppendChild(tickBar8);
        Create379(grid3);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(Slider)) { VisualTree = border2 };
        Create381(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5126 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create379(FrameworkElementFactory grid3)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), TextTrackBackground);
        border9.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border9.SetValue(FrameworkElement.HeightProperty, Double4);
        border9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,0"));
        border9.SetValue(Grid.RowProperty, 1);
        border9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border9.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text588]!);
        border9.SetValue(Border.BackgroundProperty, (Brush)_resources[Text586]!);
        var canvas10 = new FrameworkElementFactory(typeof(Canvas));
        canvas10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-6,-1"));
        var rectangle11 = new FrameworkElementFactory(typeof(Rectangle), TextPART_SelectionRange);
        rectangle11.SetValue(FrameworkElement.HeightProperty, Double4);
        rectangle11.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle11.SetResourceReference(Shape.FillProperty, SystemColors.HighlightBrushKey);
        canvas10.AppendChild(rectangle11);
        border9.AppendChild(canvas10);
        grid3.AppendChild(border9);
        var track12 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track12.SetValue(Grid.RowProperty, 1);
        var repeatButton13 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton13.SetValue(ButtonBase.CommandProperty, Slider.DecreaseLarge);
        repeatButton13.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text549]!);
        var repeatButton14 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton14.SetValue(ButtonBase.CommandProperty, Slider.IncreaseLarge);
        repeatButton14.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text549]!);
        var thumb15 = new FrameworkElementFactory(typeof(Thumb), TextThumb);
        thumb15.SetValue(FrameworkElement.OverridesDefaultStyleProperty, true);
        thumb15.SetValue(UIElement.FocusableProperty, false);
        Create380(thumb15);
        track12.AppendChild(repeatButton13);
        track12.AppendChild(repeatButton14);
        track12.AppendChild(thumb15);
        grid3.AppendChild(track12);
    }

    /// <summary>Adds more to an object of an earlier method (line 5153 of the XAML).</summary>
    /// <param name="thumb15">The object to add to.</param>
    private void Create380(FrameworkElementFactory thumb15)
    {
        thumb15.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        thumb15.SetValue(Control.TemplateProperty, (ControlTemplate)_resources[Text590]!);
        thumb15.SetValue(FrameworkElement.WidthProperty, Double11);
        thumb15.SetValue(FrameworkElement.HeightProperty, Double18);
    }

    /// <summary>Adds more to an object of an earlier method (line 5165 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create381(ControlTemplate controlTemplate1)
    {
        var trigger9 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.TopLeft };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextTopTick));
        trigger9.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text593]!, TextThumb));
        trigger9.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,2,5,0"), TextTrackBackground));
        controlTemplate1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.BottomRight };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextBottomTick));
        trigger10.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text595]!, TextThumb));
        trigger10.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,0,5,2"), TextTrackBackground));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.Both };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextTopTick));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextBottomTick));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = Slider.IsSelectionRangeEnabledProperty, Value = true };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_SelectionRange));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger13.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextBlue), TextThumb));
        controlTemplate1.Triggers.Add(trigger13);
    }

    /// <summary>Creates top level resource 209 of the dictionary (line 5188 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create382()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        grid2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid2.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);
        var path3 = new FrameworkElementFactory(typeof(ShapePath), TextGrip);
        path3.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M0.5,0.5 L18.5,0.5 18.5,11.5 0.5,11.5z"));
        path3.SetValue(Shape.StretchProperty, Stretch.Fill);
        path3.SetValue(Shape.StrokeProperty, (Brush)_resources[Text572]!);
        path3.SetValue(Shape.FillProperty, (Brush)_resources[Text571]!);
        grid2.AppendChild(path3);
        var controlTemplate1 = new ControlTemplate(typeof(Thumb)) { VisualTree = grid2 };
        var trigger4 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text576]!, TextGrip));
        trigger4.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text578]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger5.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text580]!, TextGrip));
        trigger5.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text582]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text584]!, TextGrip));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text585]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger6);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 210 of the dictionary (line 5215 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create383()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        grid2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid2.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);
        var path3 = new FrameworkElementFactory(typeof(ShapePath), TextGrip);
        path3.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 6,11 C6,11 0,5.5 0,5.5 0,5.5 6,0 6,0 6,0 18,0 18,0 18,0 18,11 18,11 18,11 6,11 6,11 z"));
        path3.SetValue(Shape.StretchProperty, Stretch.Fill);
        path3.SetValue(Shape.StrokeProperty, (Brush)_resources[Text572]!);
        path3.SetValue(Shape.FillProperty, (Brush)_resources[Text571]!);
        grid2.AppendChild(path3);
        var controlTemplate1 = new ControlTemplate(typeof(Thumb)) { VisualTree = grid2 };
        var trigger4 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text576]!, TextGrip));
        trigger4.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text578]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger5.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text580]!, TextGrip));
        trigger5.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text582]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text584]!, TextGrip));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text585]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger6);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 211 of the dictionary (line 5242 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create384()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        grid2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid2.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);
        var path3 = new FrameworkElementFactory(typeof(ShapePath), TextGrip);
        path3.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 12,11 C12,11 18,5.5 18,5.5 18,5.5 12,0 12,0 12,0 0,0 0,0 0,0 0,11 0,11 0,11 12,11 12,11 z"));
        path3.SetValue(Shape.StretchProperty, Stretch.Fill);
        path3.SetValue(Shape.StrokeProperty, (Brush)_resources[Text572]!);
        path3.SetValue(Shape.FillProperty, (Brush)_resources[Text571]!);
        grid2.AppendChild(path3);
        var controlTemplate1 = new ControlTemplate(typeof(Thumb)) { VisualTree = grid2 };
        var trigger4 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text576]!, TextGrip));
        trigger4.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text578]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger5.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text580]!, TextGrip));
        trigger5.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text582]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text584]!, TextGrip));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text585]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger6);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 212 of the dictionary (line 5269 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create385()
    {
        var border2 = new FrameworkElementFactory(typeof(Border), TextBorder2);
        border2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.MinWidthProperty, new TemplateBindingExtension(FrameworkElement.MinWidthProperty));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition6);
        var tickBar7 = new FrameworkElementFactory(typeof(TickBar), TextTopTick);
        tickBar7.SetValue(Grid.ColumnProperty, 0);
        tickBar7.SetValue(TickBar.PlacementProperty, TickBarPlacement.Left);
        tickBar7.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        tickBar7.SetValue(FrameworkElement.WidthProperty, Double4);
        tickBar7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,2,0"));
        tickBar7.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        grid3.AppendChild(tickBar7);
        var tickBar8 = new FrameworkElementFactory(typeof(TickBar), TextBottomTick);
        tickBar8.SetValue(Grid.ColumnProperty, Int2);
        tickBar8.SetValue(TickBar.PlacementProperty, TickBarPlacement.Right);
        tickBar8.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        Create386(tickBar8);
        grid3.AppendChild(tickBar8);
        Create387(grid3);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(Slider)) { VisualTree = border2 };
        Create389(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5295 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create387(FrameworkElementFactory grid3)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), TextTrackBackground);
        border9.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border9.SetValue(Grid.ColumnProperty, 1);
        border9.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        border9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,5"));
        border9.SetValue(FrameworkElement.WidthProperty, Double4);
        border9.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text588]!);
        border9.SetValue(Border.BackgroundProperty, (Brush)_resources[Text586]!);
        var canvas10 = new FrameworkElementFactory(typeof(Canvas));
        canvas10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-1,-6"));
        var rectangle11 = new FrameworkElementFactory(typeof(Rectangle), TextPART_SelectionRange);
        rectangle11.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle11.SetValue(FrameworkElement.WidthProperty, Double4);
        rectangle11.SetResourceReference(Shape.FillProperty, SystemColors.HighlightBrushKey);
        canvas10.AppendChild(rectangle11);
        border9.AppendChild(canvas10);
        grid3.AppendChild(border9);
        var track12 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track12.SetValue(Grid.ColumnProperty, 1);
        var repeatButton13 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton13.SetValue(ButtonBase.CommandProperty, Slider.DecreaseLarge);
        repeatButton13.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text549]!);
        var repeatButton14 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton14.SetValue(ButtonBase.CommandProperty, Slider.IncreaseLarge);
        repeatButton14.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text549]!);
        var thumb15 = new FrameworkElementFactory(typeof(Thumb), TextThumb);
        thumb15.SetValue(FrameworkElement.OverridesDefaultStyleProperty, true);
        thumb15.SetValue(UIElement.FocusableProperty, false);
        Create388(thumb15);
        track12.AppendChild(repeatButton13);
        track12.AppendChild(repeatButton14);
        track12.AppendChild(thumb15);
        grid3.AppendChild(track12);
    }
}
