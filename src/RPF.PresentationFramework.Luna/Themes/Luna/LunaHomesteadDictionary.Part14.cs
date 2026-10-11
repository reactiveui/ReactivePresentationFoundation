// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Luna/Themes/Luna.HomeStead.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 14 of the theme dictionary themes/luna.homestead: instance methods that create its resources.</summary>
internal sealed partial class LunaHomesteadDictionary
{
    /// <summary>Creates top level resource 185 of the dictionary (line 5491 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create350()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double22));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double11));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextGreen)));
        var canvas3 = new FrameworkElementFactory(typeof(Canvas));
        canvas3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rotateTransform5 = new RotateTransform { Angle = DoubleMinus90 };
        ThemeBuildSupport.Freeze(rotateTransform5);
        var translateTransform6 = new TranslateTransform { X = Double11, Y = Double5_5 };
        ThemeBuildSupport.Freeze(translateTransform6);
        var transformGroup4 = new TransformGroup();
        transformGroup4.Children.Add(rotateTransform5);
        transformGroup4.Children.Add(translateTransform6);
        ThemeBuildSupport.Freeze(transformGroup4);
        canvas3.SetValue(UIElement.RenderTransformProperty, transformGroup4);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextBackground);
        path7.SetValue(Shape.FillProperty, (Brush)_resources[Text435]!);
        path7.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text450]!);
        canvas3.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextTopAccent);
        path8.SetValue(Shape.FillProperty, (Brush)_resources[Text502]!);
        path8.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path8.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text452]!);
        canvas3.AppendChild(path8);
        var path9 = new FrameworkElementFactory(typeof(ShapePath), TextBottomAccent);
        path9.SetValue(Shape.FillProperty, (Brush)_resources[Text503]!);
        path9.SetValue(Shape.StrokeThicknessProperty, 1.0);
        Create351(path9);
        canvas3.AppendChild(path9);
        Create352(canvas3);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = canvas3 };
        Create353(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5523 of the XAML).</summary>
    /// <param name="path9">The object to add to.</param>
    private void Create351(FrameworkElementFactory path9)
    {
        path9.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text454]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 5527 of the XAML).</summary>
    /// <param name="canvas3">The object to add to.</param>
    private void Create352(FrameworkElementFactory canvas3)
    {
        var path10 = new FrameworkElementFactory(typeof(ShapePath), TextOuterBorder);
        path10.SetValue(Shape.FillProperty, (Brush)_resources[Text441]!);
        path10.SetValue(Shape.StrokeProperty, (Brush)_resources[Text500]!);
        path10.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path10.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text450]!);
        canvas3.AppendChild(path10);
    }

    /// <summary>Adds more to an object of an earlier method (line 5534 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create353(ControlTemplate controlTemplate2)
    {
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text508]!, TextTopAccent));
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text509]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Control.ForegroundProperty, Value = ThemeBuildSupport.BrushOf(TextOrange) };
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text508]!, TextTopAccent));
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text509]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text512]!, TextTopAccent));
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text513]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFF5F4EA), TextBackground));
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFFD6D4C6), TextOuterBorder));
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFD2D0C6), TextTopAccent));
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#FFD8D5CB"), TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger13);
    }

    /// <summary>Creates top level resource 186 of the dictionary (line 5581 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create354()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double22));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double11));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextGreen)));
        var canvas3 = new FrameworkElementFactory(typeof(Canvas));
        canvas3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rotateTransform5 = new RotateTransform { Angle = Double90 };
        ThemeBuildSupport.Freeze(rotateTransform5);
        var translateTransform6 = new TranslateTransform { X = Double11, Y = Double5_5 };
        ThemeBuildSupport.Freeze(translateTransform6);
        var transformGroup4 = new TransformGroup();
        transformGroup4.Children.Add(rotateTransform5);
        transformGroup4.Children.Add(translateTransform6);
        ThemeBuildSupport.Freeze(transformGroup4);
        canvas3.SetValue(UIElement.RenderTransformProperty, transformGroup4);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextBackground);
        path7.SetValue(Shape.FillProperty, (Brush)_resources[Text433]!);
        path7.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text444]!);
        canvas3.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextTopAccent);
        path8.SetValue(Shape.FillProperty, (Brush)_resources[Text506]!);
        path8.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path8.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text446]!);
        canvas3.AppendChild(path8);
        var path9 = new FrameworkElementFactory(typeof(ShapePath), TextBottomAccent);
        path9.SetValue(Shape.FillProperty, (Brush)_resources[Text507]!);
        path9.SetValue(Shape.StrokeThicknessProperty, 1.0);
        Create328(path9);
        canvas3.AppendChild(path9);
        Create356(canvas3);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = canvas3 };
        Create357(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5617 of the XAML).</summary>
    /// <param name="canvas3">The object to add to.</param>
    private void Create356(FrameworkElementFactory canvas3)
    {
        var path10 = new FrameworkElementFactory(typeof(ShapePath), TextOuterBorder);
        path10.SetValue(Shape.FillProperty, (Brush)_resources[Text504]!);
        path10.SetValue(Shape.StrokeProperty, (Brush)_resources[Text505]!);
        path10.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path10.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text444]!);
        canvas3.AppendChild(path10);
    }

    /// <summary>Adds more to an object of an earlier method (line 5624 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create357(ControlTemplate controlTemplate2)
    {
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text510]!, TextTopAccent));
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text511]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Control.ForegroundProperty, Value = ThemeBuildSupport.BrushOf(TextOrange) };
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text510]!, TextTopAccent));
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text511]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text514]!, TextTopAccent));
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text514]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFF5F4EA), TextBackground));
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFFD6D4C6), TextOuterBorder));
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#BBB9AD"), TextTopAccent));
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent), TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger13);
    }

    /// <summary>Creates top level resource 187 of the dictionary (line 5671 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create358()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double22));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double11));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextGreen)));
        var canvas3 = new FrameworkElementFactory(typeof(Canvas));
        canvas3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rotateTransform5 = new RotateTransform { Angle = DoubleMinus90 };
        ThemeBuildSupport.Freeze(rotateTransform5);
        var translateTransform6 = new TranslateTransform { X = Double11, Y = Double5_5 };
        ThemeBuildSupport.Freeze(translateTransform6);
        var transformGroup4 = new TransformGroup();
        transformGroup4.Children.Add(rotateTransform5);
        transformGroup4.Children.Add(translateTransform6);
        ThemeBuildSupport.Freeze(transformGroup4);
        canvas3.SetValue(UIElement.RenderTransformProperty, transformGroup4);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextBackground);
        path7.SetValue(Shape.FillProperty, (Brush)_resources[Text435]!);
        path7.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text444]!);
        canvas3.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextTopAccent);
        path8.SetValue(Shape.FillProperty, (Brush)_resources[Text502]!);
        path8.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path8.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text446]!);
        canvas3.AppendChild(path8);
        var path9 = new FrameworkElementFactory(typeof(ShapePath), TextBottomAccent);
        path9.SetValue(Shape.FillProperty, (Brush)_resources[Text503]!);
        path9.SetValue(Shape.StrokeThicknessProperty, 1.0);
        Create328(path9);
        canvas3.AppendChild(path9);
        Create360(canvas3);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = canvas3 };
        Create361(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5707 of the XAML).</summary>
    /// <param name="canvas3">The object to add to.</param>
    private void Create360(FrameworkElementFactory canvas3)
    {
        var path10 = new FrameworkElementFactory(typeof(ShapePath), TextOuterBorder);
        path10.SetValue(Shape.FillProperty, (Brush)_resources[Text441]!);
        path10.SetValue(Shape.StrokeProperty, (Brush)_resources[Text500]!);
        path10.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path10.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text444]!);
        canvas3.AppendChild(path10);
    }

    /// <summary>Adds more to an object of an earlier method (line 5714 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create361(ControlTemplate controlTemplate2)
    {
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text508]!, TextTopAccent));
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text509]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Control.ForegroundProperty, Value = ThemeBuildSupport.BrushOf(TextOrange) };
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text508]!, TextTopAccent));
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text509]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text512]!, TextTopAccent));
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text513]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFF5F4EA), TextBackground));
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFFD6D4C6), TextOuterBorder));
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFD2D0C6), TextTopAccent));
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent), TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger13);
    }

    /// <summary>Creates top level resource 188 of the dictionary (line 5761 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create362()
    {
        var style1 = new Style(typeof(Slider));
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf("#FFA1A192")));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        rowDefinition6.SetValue(RowDefinition.MinHeightProperty, new TemplateBindingExtension(FrameworkElement.MinHeightProperty));
        grid4.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition7);
        var tickBar8 = new FrameworkElementFactory(typeof(TickBar), TextTopTick);
        tickBar8.SetValue(Grid.RowProperty, 0);
        tickBar8.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        tickBar8.SetValue(TickBar.PlacementProperty, TickBarPlacement.Top);
        tickBar8.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        tickBar8.SetValue(FrameworkElement.HeightProperty, Double4);
        grid4.AppendChild(tickBar8);
        var tickBar9 = new FrameworkElementFactory(typeof(TickBar), TextBottomTick);
        Create363(tickBar9);
        grid4.AppendChild(tickBar9);
        Create364(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(Slider)) { VisualTree = border3 };
        Create366(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create367(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5798 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create364(FrameworkElementFactory grid4)
    {
        var border10 = new FrameworkElementFactory(typeof(Border));
        border10.SetValue(Grid.RowProperty, 1);
        border10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,0"));
        border10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border10.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text442]!);
        border10.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border10.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text1));
        border10.SetValue(Border.BackgroundProperty, (Brush)_resources[Text484]!);
        border10.SetValue(FrameworkElement.HeightProperty, Double4);
        var canvas11 = new FrameworkElementFactory(typeof(Canvas));
        canvas11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-6,-1"));
        var rectangle12 = new FrameworkElementFactory(typeof(Rectangle), TextPART_SelectionRange);
        rectangle12.SetResourceReference(Shape.FillProperty, SystemColors.HighlightBrushKey);
        rectangle12.SetValue(FrameworkElement.HeightProperty, Double4);
        rectangle12.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle12.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle12.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlDarkDarkBrushKey);
        canvas11.AppendChild(rectangle12);
        border10.AppendChild(canvas11);
        grid4.AppendChild(border10);
        var track13 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track13.SetValue(Grid.RowProperty, 1);
        var repeatButton14 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton14.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text486]!);
        repeatButton14.SetValue(ButtonBase.CommandProperty, Slider.DecreaseLarge);
        var repeatButton15 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton15.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text486]!);
        repeatButton15.SetValue(ButtonBase.CommandProperty, Slider.IncreaseLarge);
        var thumb16 = new FrameworkElementFactory(typeof(Thumb), TextThumb);
        Create365(thumb16);
        track13.AppendChild(repeatButton14);
        track13.AppendChild(repeatButton15);
        track13.AppendChild(thumb16);
        grid4.AppendChild(track13);
    }

    /// <summary>Adds more to an object of an earlier method (line 5830 of the XAML).</summary>
    /// <param name="thumb16">The object to add to.</param>
    private void Create365(FrameworkElementFactory thumb16)
    {
        thumb16.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text487]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 5838 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create366(ControlTemplate controlTemplate2)
    {
        var trigger10 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.TopLeft };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextTopTick));
        trigger10.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text497]!, TextThumb));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.BottomRight };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextBottomTick));
        trigger11.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text499]!, TextThumb));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.Both };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextTopTick));
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextBottomTick));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = Slider.IsSelectionRangeEnabledProperty, Value = true };
        trigger13.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_SelectionRange));
        controlTemplate2.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger14.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextOrange), TextThumb));
        controlTemplate2.Triggers.Add(trigger14);
    }

    /// <summary>Adds more to an object of an earlier method (line 5883 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create367(Style style1)
    {
        var trigger10 = new Trigger { Property = Slider.OrientationProperty, Value = Orientation.Vertical };
        var border12 = new FrameworkElementFactory(typeof(Border));
        border12.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border12.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border12.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border12.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid13 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition14 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition14.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid13.AppendChild(columnDefinition14);
        var columnDefinition15 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition15.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition15.SetValue(ColumnDefinition.MinWidthProperty, new TemplateBindingExtension(FrameworkElement.MinWidthProperty));
        grid13.AppendChild(columnDefinition15);
        var columnDefinition16 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition16.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid13.AppendChild(columnDefinition16);
        var tickBar17 = new FrameworkElementFactory(typeof(TickBar), TextLeftTick);
        tickBar17.SetValue(Grid.ColumnProperty, 0);
        tickBar17.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        tickBar17.SetValue(TickBar.PlacementProperty, TickBarPlacement.Left);
        tickBar17.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        tickBar17.SetValue(FrameworkElement.WidthProperty, Double4);
        grid13.AppendChild(tickBar17);
        var tickBar18 = new FrameworkElementFactory(typeof(TickBar), TextRightTick);
        tickBar18.SetValue(Grid.ColumnProperty, Int2);
        tickBar18.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        tickBar18.SetValue(TickBar.PlacementProperty, TickBarPlacement.Right);
        Create368(tickBar18);
        grid13.AppendChild(tickBar18);
        Create369(grid13);
        border12.AppendChild(grid13);
        var controlTemplate11 = new ControlTemplate(typeof(Slider)) { VisualTree = border12 };
        Create371(controlTemplate11);
        trigger10.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate11));
        style1.Triggers.Add(trigger10);
    }

    /// <summary>Adds more to an object of an earlier method (line 5914 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private void Create369(FrameworkElementFactory grid13)
    {
        var border19 = new FrameworkElementFactory(typeof(Border));
        border19.SetValue(Grid.ColumnProperty, 1);
        border19.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,5"));
        border19.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        border19.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text516]!);
        border19.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border19.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text1));
        border19.SetValue(Border.BackgroundProperty, (Brush)_resources[Text515]!);
        border19.SetValue(FrameworkElement.WidthProperty, Double4);
        var canvas20 = new FrameworkElementFactory(typeof(Canvas));
        canvas20.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-1,-6"));
        var rectangle21 = new FrameworkElementFactory(typeof(Rectangle), TextPART_SelectionRange);
        rectangle21.SetResourceReference(Shape.FillProperty, SystemColors.HighlightBrushKey);
        rectangle21.SetValue(FrameworkElement.WidthProperty, Double4);
        rectangle21.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle21.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle21.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlDarkDarkBrushKey);
        canvas20.AppendChild(rectangle21);
        border19.AppendChild(canvas20);
        grid13.AppendChild(border19);
        var track22 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track22.SetValue(Grid.ColumnProperty, 1);
        var repeatButton23 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton23.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text486]!);
        repeatButton23.SetValue(ButtonBase.CommandProperty, Slider.DecreaseLarge);
        var repeatButton24 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton24.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text486]!);
        repeatButton24.SetValue(ButtonBase.CommandProperty, Slider.IncreaseLarge);
        var thumb25 = new FrameworkElementFactory(typeof(Thumb), TextThumb);
        Create370(thumb25);
        track22.AppendChild(repeatButton23);
        track22.AppendChild(repeatButton24);
        track22.AppendChild(thumb25);
        grid13.AppendChild(track22);
    }

    /// <summary>Adds more to an object of an earlier method (line 5944 of the XAML).</summary>
    /// <param name="thumb25">The object to add to.</param>
    private void Create370(FrameworkElementFactory thumb25)
    {
        thumb25.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text517]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 5953 of the XAML).</summary>
    /// <param name="controlTemplate11">The object to add to.</param>
    private void Create371(ControlTemplate controlTemplate11)
    {
        var trigger19 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.TopLeft };
        trigger19.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextLeftTick));
        trigger19.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text519]!, TextThumb));
        controlTemplate11.Triggers.Add(trigger19);
        var trigger20 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.BottomRight };
        trigger20.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextRightTick));
        trigger20.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text520]!, TextThumb));
        controlTemplate11.Triggers.Add(trigger20);
        var trigger21 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.Both };
        trigger21.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextLeftTick));
        trigger21.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextRightTick));
        controlTemplate11.Triggers.Add(trigger21);
        var trigger22 = new Trigger { Property = Slider.IsSelectionRangeEnabledProperty, Value = true };
        trigger22.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_SelectionRange));
        controlTemplate11.Triggers.Add(trigger22);
        var trigger23 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger23.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextOrange), TextThumb));
        controlTemplate11.Triggers.Add(trigger23);
    }

    /// <summary>Creates top level resource 197 of the dictionary (line 6136 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create380()
    {
        var style1 = new Style(typeof(TabControl));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("4,4,4,4")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text538]!));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text532]!));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.SetValue(UIElement.ClipToBoundsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition), TextColumnDefinition0);
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition), TextColumnDefinition1);
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text02));
        grid3.AppendChild(columnDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition), TextRowDefinition0);
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition), TextRowDefinition1);
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text31));
        grid3.AppendChild(rowDefinition7);
        var tabPanel8 = new FrameworkElementFactory(typeof(TabPanel), TextHeaderPanel);
        tabPanel8.SetValue(Panel.ZIndexProperty, 1);
        tabPanel8.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        tabPanel8.SetValue(Grid.ColumnProperty, 0);
        tabPanel8.SetValue(Grid.RowProperty, 0);
        Create381(tabPanel8);
        grid3.AppendChild(tabPanel8);
        Create382(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(TabControl)) { VisualTree = grid3 };
        Create383(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6196 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create383(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Bottom };
        trigger9.Setters.Add(new Setter(Grid.RowProperty, 1, TextHeaderPanel));
        trigger9.Setters.Add(new Setter(Grid.RowProperty, 0, TextContentPanel));
        trigger9.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text31), TextRowDefinition0));
        trigger9.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto), TextRowDefinition1));
        trigger9.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,0,2,2"), TextHeaderPanel));
        trigger9.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text535]!));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Left };
        trigger10.Setters.Add(new Setter(Grid.RowProperty, 0, TextHeaderPanel));
        trigger10.Setters.Add(new Setter(Grid.RowProperty, 0, TextContentPanel));
        trigger10.Setters.Add(new Setter(Grid.ColumnProperty, 0, TextHeaderPanel));
        trigger10.Setters.Add(new Setter(Grid.ColumnProperty, 1, TextContentPanel));
        trigger10.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto), TextColumnDefinition0));
        trigger10.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text31), TextColumnDefinition1));
        trigger10.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text31), TextRowDefinition0));
        trigger10.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text02), TextRowDefinition1));
        trigger10.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,-1,2"), TextHeaderPanel));
        trigger10.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text536]!));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Right };
        trigger11.Setters.Add(new Setter(Grid.RowProperty, 0, TextHeaderPanel));
        trigger11.Setters.Add(new Setter(Grid.RowProperty, 0, TextContentPanel));
        trigger11.Setters.Add(new Setter(Grid.ColumnProperty, 1, TextHeaderPanel));
        trigger11.Setters.Add(new Setter(Grid.ColumnProperty, 0, TextContentPanel));
        trigger11.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text31), TextColumnDefinition0));
        trigger11.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto), TextColumnDefinition1));
        trigger11.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text31), TextRowDefinition0));
        Create384(trigger11);
        controlTemplate2.Triggers.Add(trigger11);
        Create385(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 6271 of the XAML).</summary>
    /// <param name="trigger11">The object to add to.</param>
    private void Create384(Trigger trigger11)
    {
        trigger11.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text02), TextRowDefinition1));
        trigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-1,2,2,2"), TextHeaderPanel));
        trigger11.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text537]!));
    }

    /// <summary>Creates top level resource 208 of the dictionary (line 6348 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create396()
    {
        var style1 = new Style(typeof(TabItem));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text554]!));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("12,2,12,2")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1110)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text538]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text556]!));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,1,0"));
        var grid5 = new FrameworkElementFactory(typeof(Grid), TextTransform);
        var border6 = new FrameworkElementFactory(typeof(Border), TextBd);
        border6.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("3,3,0,0"));
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border6.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        grid5.AppendChild(border6);
        var border7 = new FrameworkElementFactory(typeof(Border), TextHighlightBorder);
        border7.SetValue(FrameworkElement.HeightProperty, Double3);
        border7.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1110));
        border7.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("3,3,0,0"));
        border7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        grid5.AppendChild(border7);
        grid4.AppendChild(grid5);
        var border8 = new FrameworkElementFactory(typeof(Border));
        Create397(border8);
        grid4.AppendChild(border8);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(TabItem)) { VisualTree = border3 };
        Create398(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6398 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create398(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger9.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text566]!, TextHighlightBorder));
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text565]!, TextHighlightBorder));
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text558]!, TextBd));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = TabItem.IsSelectedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Panel.ZIndexProperty, 1));
        trigger10.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text563]!, TextHighlightBorder));
        trigger10.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text561]!, TextHighlightBorder));
        trigger10.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text559]!, TextBd));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = TabItem.TabStripPlacementProperty, Value = Dock.Bottom };
        var scaleTransform12 = new ScaleTransform { ScaleX = 1.0, ScaleY = -1.0 };
        ThemeBuildSupport.Freeze(scaleTransform12);
        trigger11.Setters.Add(new Setter(FrameworkElement.LayoutTransformProperty, scaleTransform12, TextTransform));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger13 = new Trigger { Property = TabItem.TabStripPlacementProperty, Value = Dock.Left };
        var rotateTransform14 = new RotateTransform { Angle = DoubleMinus90 };
        ThemeBuildSupport.Freeze(rotateTransform14);
        trigger13.Setters.Add(new Setter(FrameworkElement.LayoutTransformProperty, rotateTransform14, TextTransform));
        controlTemplate2.Triggers.Add(trigger13);
        var trigger15 = new Trigger { Property = TabItem.TabStripPlacementProperty, Value = Dock.Right };
        var rotateTransform16 = new RotateTransform { Angle = Double90 };
        ThemeBuildSupport.Freeze(rotateTransform16);
        trigger15.Setters.Add(new Setter(FrameworkElement.LayoutTransformProperty, rotateTransform16, TextTransform));
        controlTemplate2.Triggers.Add(trigger15);
        var trigger17 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger17.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        Create399(trigger17);
        controlTemplate2.Triggers.Add(trigger17);
        Create400(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 6456 of the XAML).</summary>
    /// <param name="trigger17">The object to add to.</param>
    private void Create399(Trigger trigger17)
    {
        trigger17.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text560]!, TextBd));
        trigger17.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text568]!, TextBd));
    }

    /// <summary>Creates top level resource 209 of the dictionary (line 6517 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create401()
    {
        var style1 = new Style(typeof(TextBoxBase));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text256]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(TextBoxBase)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = TextBoxBase.IsInactiveSelectionHighlightEnabledProperty, Value = true });
        multiTrigger6.Conditions.Add(new Condition { Property = TextBoxBase.IsSelectionActiveProperty, Value = false });
        Create402(multiTrigger6);
        style1.Triggers.Add(multiTrigger6);
        return style1;
    }

    /// <summary>Creates top level resource 210 of the dictionary (line 6587 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create403()
    {
        return new(typeof(TextBox), (Style)_resources[typeof(TextBoxBase)]!);
    }

    /// <summary>Creates top level resource 211 of the dictionary (line 6594 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create404()
    {
        var style1 = new Style(typeof(RichTextBox), (Style)_resources[typeof(TextBoxBase)]!);
        style1.Resources.Add(typeof(FlowDocument), Create405());
        style1.Resources.Add(typeof(Hyperlink), Create406());
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double10));
        return style1;
    }

    /// <summary>Creates a resource of a local dictionary (line 6603 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create406()
    {
        var style1 = new Style(typeof(Hyperlink), (Style)_resources[typeof(Hyperlink)]!);
        var trigger2 = new Trigger { Property = ContentElement.IsMouseOverProperty, Value = true };
        trigger2.Setters.Add(new Setter(TextElement.ForegroundProperty, ThemeBuildSupport.BrushOf("Blue")));
        style1.Triggers.Add(trigger2);
        var trigger3 = new Trigger { Property = ContentElement.IsEnabledProperty, Value = false };
        trigger3.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        style1.Triggers.Add(trigger3);
        return style1;
    }

    /// <summary>Creates top level resource 212 of the dictionary (line 6626 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create407()
    {
        var style1 = new Style(typeof(PasswordBox));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text256]!));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, ThemeBuildSupport.FontFamilyOf("Times New Roman")));
        style1.Setters.Add(new Setter(PasswordBox.PasswordCharProperty, '\u25cf'));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(PasswordBox)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create408(style1);
        return style1;
    }

    /// <summary>Creates top level resource 215 of the dictionary (line 6805 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create412()
    {
        var style1 = new Style(typeof(TreeView));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text256]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), "_tv_scrollviewer_");
        scrollViewer4.SetValue(Control.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        scrollViewer4.SetValue(UIElement.FocusableProperty, false);
        scrollViewer4.SetValue(ScrollViewer.CanContentScrollProperty, false);
        scrollViewer4.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.HorizontalScrollBarVisibilityProperty));
        scrollViewer4.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.VerticalScrollBarVisibilityProperty));
        scrollViewer4.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        scrollViewer4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        scrollViewer4.AppendChild(itemsPresenter5);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(TreeView)) { VisualTree = border3 };
        var trigger6 = new Trigger { Property = VirtualizingPanel.IsVirtualizingProperty, Value = true };
        Create413(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create414(style1);
        return style1;
    }

    /// <summary>Creates top level resource 218 of the dictionary (line 6937 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create418()
    {
        var style1 = new Style(typeof(TreeViewItem));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(
            new Setter(
                Control.HorizontalContentAlignmentProperty,
                new Binding
                {
                    Path = new(Control.HorizontalContentAlignmentProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ItemsControl) }
                }));
        style1.Setters.Add(
            new Setter(
                Control.VerticalContentAlignmentProperty,
                new Binding
                {
                    Path = new(Control.VerticalContentAlignmentProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ItemsControl) }
                }));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text1000)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text588]!));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.MinWidthProperty, Double19);
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create419(columnDefinition6);
        grid3.AppendChild(columnDefinition6);
        Create420(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(TreeViewItem)) { VisualTree = grid3 };
        Create421(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create414(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6961 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create420(FrameworkElementFactory grid3)
    {
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        grid3.AppendChild(rowDefinition8);
        var toggleButton9 = new FrameworkElementFactory(typeof(ToggleButton), TextExpander);
        toggleButton9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text582]!);
        toggleButton9.SetBinding(ToggleButton.IsCheckedProperty, new Binding { Path = new(TreeViewItem.IsExpandedProperty), RelativeSource = RelativeSource.TemplatedParent });
        toggleButton9.SetValue(ButtonBase.ClickModeProperty, ClickMode.Press);
        grid3.AppendChild(toggleButton9);
        var border10 = new FrameworkElementFactory(typeof(Border), TextBd);
        border10.SetValue(Grid.ColumnProperty, 1);
        border10.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border10.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border10.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border10.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border10.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter11 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_Header");
        contentPresenter11.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter11.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border10.AppendChild(contentPresenter11);
        grid3.AppendChild(border10);
        var itemsPresenter12 = new FrameworkElementFactory(typeof(ItemsPresenter), "ItemsHost");
        itemsPresenter12.SetValue(Grid.RowProperty, 1);
        itemsPresenter12.SetValue(Grid.ColumnProperty, 1);
        itemsPresenter12.SetValue(Grid.ColumnSpanProperty, Int2);
        grid3.AppendChild(itemsPresenter12);
    }

    /// <summary>Creates top level resource 221 of the dictionary (line 7110 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create425()
    {
        var style1 = new Style(typeof(Window));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var adornerDecorator4 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        adornerDecorator4.AppendChild(contentPresenter5);
        border3.AppendChild(adornerDecorator4);
        var controlTemplate2 = new ControlTemplate(typeof(Window)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        var trigger6 = new Trigger { Property = Window.ResizeModeProperty, Value = ResizeMode.CanResizeWithGrip };
        trigger6.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text592]!));
        style1.Triggers.Add(trigger6);
        return style1;
    }

    /// <summary>Creates top level resource 224 of the dictionary (line 7158 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create428()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text02)));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel), TextPanel);
        dockPanel3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var popup4 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup4.SetValue(Popup.AllowsTransparencyProperty, true);
        popup4.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup4.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup4.SetValue(UIElement.FocusableProperty, false);
        popup4.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        var systemDropShadowChrome5 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome5.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        var border6 = new FrameworkElementFactory(typeof(Border), TextSubMenuBorder);
        border6.SetResourceReference(Border.BackgroundProperty, SystemColors.MenuBrushKey);
        border6.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border6.SetResourceReference(Border.BorderBrushProperty, SystemColors.ActiveBorderBrushKey);
        var scrollViewer7 = new FrameworkElementFactory(typeof(ScrollViewer), TextSubMenuScrollViewer);
        scrollViewer7.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid8 = new FrameworkElementFactory(typeof(Grid));
        grid8.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas9 = new FrameworkElementFactory(typeof(Canvas));
        canvas9.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas9.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas9.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle10 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        Create249(rectangle10);
        canvas9.AppendChild(rectangle10);
        grid8.AppendChild(canvas9);
        Create250(grid8);
        scrollViewer7.AppendChild(grid8);
        border6.AppendChild(scrollViewer7);
        systemDropShadowChrome5.AppendChild(border6);
        popup4.AppendChild(systemDropShadowChrome5);
        dockPanel3.AppendChild(popup4);
        Create431(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(MenuItem)) { VisualTree = dockPanel3 };
        Create432(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }
}
