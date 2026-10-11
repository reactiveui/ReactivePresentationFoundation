// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.AeroLite/Themes/AeroLite.NormalColor.xaml.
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

/// <summary>Part 12 of the theme dictionary themes/aerolite.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class AeroLiteNormalColorDictionary
{
    /// <summary>Creates top level resource 147 of the dictionary (line 3756 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create268()
    {
        var style1 = new Style(typeof(ScrollBar));
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text381]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text382]!));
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
        var repeatButton8 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton8.SetValue(ButtonBase.CommandProperty, ScrollBar.LineUpCommand);
        Create269(repeatButton8);
        grid3.AppendChild(repeatButton8);
        Create270(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollBar)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create271(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3779 of the XAML).</summary>
    /// <param name="repeatButton8">The object to add to.</param>
    private void Create269(FrameworkElementFactory repeatButton8)
    {
        repeatButton8.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        repeatButton8.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text390]!);
        var path9 = new FrameworkElementFactory(typeof(ShapePath));
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM04C040606063525352535257676));
        path9.SetValue(Shape.StretchProperty, Stretch.Uniform);
        path9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,4,3,3"));
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(TextElement.ForegroundProperty));
        repeatButton8.AppendChild(path9);
    }

    /// <summary>Adds more to an object of an earlier method (line 3789 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create270(FrameworkElementFactory grid3)
    {
        var track9 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track9.SetValue(Track.IsDirectionReversedProperty, true);
        track9.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        track9.SetValue(Grid.RowProperty, 1);
        var repeatButton10 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton10.SetValue(ButtonBase.CommandProperty, ScrollBar.PageUpCommand);
        repeatButton10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text389]!);
        var repeatButton11 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton11.SetValue(ButtonBase.CommandProperty, ScrollBar.PageDownCommand);
        repeatButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text389]!);
        var thumb12 = new FrameworkElementFactory(typeof(Thumb));
        thumb12.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text393]!);
        track9.AppendChild(repeatButton10);
        track9.AppendChild(repeatButton11);
        track9.AppendChild(thumb12);
        grid3.AppendChild(track9);
        var repeatButton13 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton13.SetValue(ButtonBase.CommandProperty, ScrollBar.LineDownCommand);
        repeatButton13.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        repeatButton13.SetValue(Grid.RowProperty, Int2);
        repeatButton13.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text390]!);
        var path14 = new FrameworkElementFactory(typeof(ShapePath));
        path14.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM025C02500500500535435435470));
        path14.SetValue(Shape.StretchProperty, Stretch.Uniform);
        path14.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,4,3,3"));
        path14.SetValue(Shape.FillProperty, new TemplateBindingExtension(TextElement.ForegroundProperty));
        repeatButton13.AppendChild(path14);
        grid3.AppendChild(repeatButton13);
    }

    /// <summary>Adds more to an object of an earlier method (line 3819 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create271(Style style1)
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
        var repeatButton16 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton16.SetValue(ButtonBase.CommandProperty, ScrollBar.LineLeftCommand);
        repeatButton16.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        repeatButton16.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text390]!);
        var path17 = new FrameworkElementFactory(typeof(ShapePath));
        Create272(path17);
        repeatButton16.AppendChild(path17);
        grid11.AppendChild(repeatButton16);
        Create273(grid11);
        var controlTemplate10 = new ControlTemplate(typeof(ScrollBar)) { VisualTree = grid11 };
        trigger9.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate10));
        style1.Triggers.Add(trigger9);
    }

    /// <summary>Adds more to an object of an earlier method (line 3849 of the XAML).</summary>
    /// <param name="grid11">The object to add to.</param>
    private void Create273(FrameworkElementFactory grid11)
    {
        var track18 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track18.SetValue(Grid.ColumnProperty, 1);
        track18.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        var repeatButton19 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton19.SetValue(ButtonBase.CommandProperty, ScrollBar.PageLeftCommand);
        repeatButton19.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text389]!);
        var repeatButton20 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton20.SetValue(ButtonBase.CommandProperty, ScrollBar.PageRightCommand);
        repeatButton20.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text389]!);
        var thumb21 = new FrameworkElementFactory(typeof(Thumb));
        thumb21.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text394]!);
        track18.AppendChild(repeatButton19);
        track18.AppendChild(repeatButton20);
        track18.AppendChild(thumb21);
        grid11.AppendChild(track18);
        var repeatButton22 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton22.SetValue(Grid.ColumnProperty, Int2);
        repeatButton22.SetValue(ButtonBase.CommandProperty, ScrollBar.LineRightCommand);
        repeatButton22.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        repeatButton22.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text390]!);
        var path23 = new FrameworkElementFactory(typeof(ShapePath));
        path23.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM1817C1817070707318353183531));
        path23.SetValue(Shape.StretchProperty, Stretch.Uniform);
        path23.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3));
        path23.SetValue(Shape.FillProperty, new TemplateBindingExtension(TextElement.ForegroundProperty));
        repeatButton22.AppendChild(path23);
        grid11.AppendChild(repeatButton22);
    }

    /// <summary>Creates top level resource 161 of the dictionary (line 3935 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create287()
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
        path3.SetValue(Shape.FillProperty, (Brush)_resources[Text403]!);
        path3.SetValue(Shape.StrokeProperty, (Brush)_resources[Text405]!);
        grid2.AppendChild(path3);
        var controlTemplate1 = new ControlTemplate(typeof(Thumb)) { VisualTree = grid2 };
        var trigger4 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text409]!, TextGrip));
        trigger4.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text411]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger5.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text412]!, TextGrip));
        trigger5.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text414]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text415]!, TextGrip));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text417]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger6);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 162 of the dictionary (line 3966 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create288()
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
        path3.SetValue(Shape.FillProperty, (Brush)_resources[Text403]!);
        path3.SetValue(Shape.StrokeProperty, (Brush)_resources[Text405]!);
        grid2.AppendChild(path3);
        var controlTemplate1 = new ControlTemplate(typeof(Thumb)) { VisualTree = grid2 };
        var trigger4 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text409]!, TextGrip));
        trigger4.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text411]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger5.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text412]!, TextGrip));
        trigger5.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text414]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text415]!, TextGrip));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text417]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger6);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 163 of the dictionary (line 3997 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create289()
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
        path3.SetValue(Shape.FillProperty, (Brush)_resources[Text403]!);
        path3.SetValue(Shape.StrokeProperty, (Brush)_resources[Text405]!);
        grid2.AppendChild(path3);
        var controlTemplate1 = new ControlTemplate(typeof(Thumb)) { VisualTree = grid2 };
        var trigger4 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text409]!, TextGrip));
        trigger4.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text411]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger5.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text412]!, TextGrip));
        trigger5.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text414]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text415]!, TextGrip));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text417]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger6);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 164 of the dictionary (line 4025 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create290()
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
        Create291(tickBar8);
        grid3.AppendChild(tickBar8);
        Create292(grid3);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(Slider)) { VisualTree = border2 };
        Create294(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4051 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create292(FrameworkElementFactory grid3)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), TextTrackBackground);
        border9.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border9.SetValue(FrameworkElement.HeightProperty, Double4);
        border9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,0"));
        border9.SetValue(Grid.RowProperty, 1);
        border9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border9.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text421]!);
        border9.SetValue(Border.BackgroundProperty, (Brush)_resources[Text419]!);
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
        repeatButton13.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text389]!);
        var repeatButton14 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton14.SetValue(ButtonBase.CommandProperty, Slider.IncreaseLarge);
        repeatButton14.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text389]!);
        var thumb15 = new FrameworkElementFactory(typeof(Thumb), TextThumb);
        thumb15.SetValue(FrameworkElement.OverridesDefaultStyleProperty, true);
        thumb15.SetValue(UIElement.FocusableProperty, false);
        Create293(thumb15);
        track12.AppendChild(repeatButton13);
        track12.AppendChild(repeatButton14);
        track12.AppendChild(thumb15);
        grid3.AppendChild(track12);
    }

    /// <summary>Adds more to an object of an earlier method (line 4078 of the XAML).</summary>
    /// <param name="thumb15">The object to add to.</param>
    private void Create293(FrameworkElementFactory thumb15)
    {
        thumb15.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        thumb15.SetValue(Control.TemplateProperty, (ControlTemplate)_resources[Text422]!);
        thumb15.SetValue(FrameworkElement.WidthProperty, Double11);
        thumb15.SetValue(FrameworkElement.HeightProperty, Double18);
    }

    /// <summary>Adds more to an object of an earlier method (line 4090 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create294(ControlTemplate controlTemplate1)
    {
        var trigger9 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.TopLeft };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextTopTick));
        trigger9.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text425]!, TextThumb));
        trigger9.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,2,5,0"), TextTrackBackground));
        controlTemplate1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.BottomRight };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextBottomTick));
        trigger10.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text427]!, TextThumb));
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

    /// <summary>Creates top level resource 165 of the dictionary (line 4113 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create295()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        grid2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid2.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);
        var path3 = new FrameworkElementFactory(typeof(ShapePath), TextGrip);
        path3.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M0.5,0.5 L18.5,0.5 18.5,11.5 0.5,11.5z"));
        path3.SetValue(Shape.StretchProperty, Stretch.Fill);
        path3.SetValue(Shape.StrokeProperty, (Brush)_resources[Text405]!);
        path3.SetValue(Shape.FillProperty, (Brush)_resources[Text403]!);
        grid2.AppendChild(path3);
        var controlTemplate1 = new ControlTemplate(typeof(Thumb)) { VisualTree = grid2 };
        var trigger4 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text409]!, TextGrip));
        trigger4.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text411]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger5.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text412]!, TextGrip));
        trigger5.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text414]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text415]!, TextGrip));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text417]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger6);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 166 of the dictionary (line 4140 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create296()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        grid2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid2.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);
        var path3 = new FrameworkElementFactory(typeof(ShapePath), TextGrip);
        path3.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 6,11 C6,11 0,5.5 0,5.5 0,5.5 6,0 6,0 6,0 18,0 18,0 18,0 18,11 18,11 18,11 6,11 6,11 z"));
        path3.SetValue(Shape.StretchProperty, Stretch.Fill);
        path3.SetValue(Shape.StrokeProperty, (Brush)_resources[Text405]!);
        path3.SetValue(Shape.FillProperty, (Brush)_resources[Text403]!);
        grid2.AppendChild(path3);
        var controlTemplate1 = new ControlTemplate(typeof(Thumb)) { VisualTree = grid2 };
        var trigger4 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text409]!, TextGrip));
        trigger4.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text411]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger5.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text412]!, TextGrip));
        trigger5.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text414]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text415]!, TextGrip));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text417]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger6);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 167 of the dictionary (line 4167 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create297()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        grid2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid2.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);
        var path3 = new FrameworkElementFactory(typeof(ShapePath), TextGrip);
        path3.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 12,11 C12,11 18,5.5 18,5.5 18,5.5 12,0 12,0 12,0 0,0 0,0 0,0 0,11 0,11 0,11 12,11 12,11 z"));
        path3.SetValue(Shape.StretchProperty, Stretch.Fill);
        path3.SetValue(Shape.StrokeProperty, (Brush)_resources[Text405]!);
        path3.SetValue(Shape.FillProperty, (Brush)_resources[Text403]!);
        grid2.AppendChild(path3);
        var controlTemplate1 = new ControlTemplate(typeof(Thumb)) { VisualTree = grid2 };
        var trigger4 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text409]!, TextGrip));
        trigger4.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text411]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger5.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text412]!, TextGrip));
        trigger5.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text414]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text415]!, TextGrip));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text417]!, TextGrip));
        controlTemplate1.Triggers.Add(trigger6);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 168 of the dictionary (line 4194 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create298()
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
        Create299(tickBar8);
        grid3.AppendChild(tickBar8);
        Create300(grid3);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(Slider)) { VisualTree = border2 };
        Create302(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4220 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create300(FrameworkElementFactory grid3)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), TextTrackBackground);
        border9.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border9.SetValue(Grid.ColumnProperty, 1);
        border9.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        border9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,5"));
        border9.SetValue(FrameworkElement.WidthProperty, Double4);
        border9.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text421]!);
        border9.SetValue(Border.BackgroundProperty, (Brush)_resources[Text419]!);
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
        repeatButton13.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text389]!);
        var repeatButton14 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton14.SetValue(ButtonBase.CommandProperty, Slider.IncreaseLarge);
        repeatButton14.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text389]!);
        var thumb15 = new FrameworkElementFactory(typeof(Thumb), TextThumb);
        thumb15.SetValue(FrameworkElement.OverridesDefaultStyleProperty, true);
        thumb15.SetValue(UIElement.FocusableProperty, false);
        Create301(thumb15);
        track12.AppendChild(repeatButton13);
        track12.AppendChild(repeatButton14);
        track12.AppendChild(thumb15);
        grid3.AppendChild(track12);
    }

    /// <summary>Adds more to an object of an earlier method (line 4247 of the XAML).</summary>
    /// <param name="thumb15">The object to add to.</param>
    private void Create301(FrameworkElementFactory thumb15)
    {
        thumb15.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        thumb15.SetValue(FrameworkElement.WidthProperty, Double18);
        thumb15.SetValue(FrameworkElement.HeightProperty, Double11);
        thumb15.SetValue(Control.TemplateProperty, (ControlTemplate)_resources[Text442]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 4259 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create302(ControlTemplate controlTemplate1)
    {
        var trigger9 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.TopLeft };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextTopTick));
        trigger9.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text444]!, TextThumb));
        trigger9.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,5,0,5"), TextTrackBackground));
        controlTemplate1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.BottomRight };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextBottomTick));
        trigger10.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text446]!, TextThumb));
        trigger10.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,5,2,5"), TextTrackBackground));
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

    /// <summary>Creates top level resource 169 of the dictionary (line 4282 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create303()
    {
        var style1 = new Style(typeof(Slider));
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, (Brush)_resources[Text407]!));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text429]!));
        var trigger2 = new Trigger { Property = Slider.OrientationProperty, Value = Orientation.Vertical };
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text448]!));
        style1.Triggers.Add(trigger2);
        return style1;
    }

    /// <summary>Creates top level resource 179 of the dictionary (line 4390 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create313()
    {
        var style1 = new Style(typeof(TabControl));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text462]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text463]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        var grid3 = new FrameworkElementFactory(typeof(Grid), TextTemplateRoot);
        grid3.SetValue(UIElement.ClipToBoundsProperty, true);
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition), TextColumnDefinition0);
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition), TextColumnDefinition1);
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text0));
        grid3.AppendChild(columnDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition), TextRowDefinition0);
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition), TextRowDefinition1);
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid3.AppendChild(rowDefinition7);
        var tabPanel8 = new FrameworkElementFactory(typeof(TabPanel), TextHeaderPanel);
        tabPanel8.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        tabPanel8.SetValue(Grid.ColumnProperty, 0);
        tabPanel8.SetValue(Grid.RowProperty, 0);
        tabPanel8.SetValue(Panel.IsItemsHostProperty, true);
        Create314(tabPanel8);
        grid3.AppendChild(tabPanel8);
        Create315(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(TabControl)) { VisualTree = grid3 };
        Create316(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 180 of the dictionary (line 4477 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create318()
    {
        var style1 = new Style(typeof(TabItem));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text148]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextBlack)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text455]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text457]!));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("6,2")));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch));
        var grid3 = new FrameworkElementFactory(typeof(Grid), TextTemplateRoot);
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var border4 = new FrameworkElementFactory(typeof(Border), TextMainBorder);
        border4.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        var border5 = new FrameworkElementFactory(typeof(Border), "innerBorder");
        border5.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border5.SetValue(Border.BackgroundProperty, (Brush)_resources[Text462]!);
        border5.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text463]!);
        border5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text13));
        border5.SetValue(UIElement.OpacityProperty, 0.0);
        border4.AppendChild(border5);
        grid3.AppendChild(border4);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        contentPresenter6.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter6.SetBinding(
            FrameworkElement.HorizontalAlignmentProperty,
            new Binding { Path = new(Control.HorizontalContentAlignmentProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ItemsControl) } });
        Create319(contentPresenter6);
        grid3.AppendChild(contentPresenter6);
        var controlTemplate2 = new ControlTemplate(typeof(TabItem)) { VisualTree = grid3 };
        Create320(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4512 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create320(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text459]!, TextMainBorder));
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text461]!, TextMainBorder));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger8.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_56, TextContentPresenter));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = TabItem.IsSelectedProperty, Value = true };
        trigger9.Setters.Add(new Setter(Panel.ZIndexProperty, 1));
        trigger9.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-2")));
        trigger9.Setters.Add(new Setter(UIElement.OpacityProperty, 1.0, "innerBorder"));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 185 of the dictionary (line 4540 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create325()
    {
        var style1 = new Style(typeof(TextBoxBase));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text481]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder2);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer4.SetValue(UIElement.FocusableProperty, false);
        scrollViewer4.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        scrollViewer4.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(TextBoxBase)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_56, TextBorder2));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text483]!, TextBorder2));
        controlTemplate2.Triggers.Add(trigger6);
        Create326(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create327(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4571 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create326(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text485]!, TextBorder2));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 186 of the dictionary (line 4601 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create328()
    {
        var style1 = new Style(typeof(PasswordBox));
        style1.Setters.Add(new Setter(PasswordBox.PasswordCharProperty, '\u25cf'));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text481]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder2);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer4.SetValue(UIElement.FocusableProperty, false);
        scrollViewer4.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        scrollViewer4.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(PasswordBox)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_56, TextBorder2));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text483]!, TextBorder2));
        controlTemplate2.Triggers.Add(trigger6);
        Create326(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create330(style1);
        return style1;
    }

    /// <summary>Creates top level resource 187 of the dictionary (line 4665 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create331()
    {
        return new(typeof(TextBox), (Style)_resources[typeof(TextBoxBase)]!);
    }

    /// <summary>Creates top level resource 188 of the dictionary (line 4672 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create332()
    {
        var style1 = new Style(typeof(RichTextBox), (Style)_resources[typeof(TextBoxBase)]!);
        style1.Resources.Add(typeof(FlowDocument), Create333());
        style1.Resources.Add(typeof(Hyperlink), Create334());
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double10));
        return style1;
    }

    /// <summary>Creates a resource of a local dictionary (line 4681 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create334()
    {
        var style1 = new Style(typeof(Hyperlink), (Style)_resources[typeof(Hyperlink)]!);
        var trigger2 = new Trigger { Property = ContentElement.IsMouseOverProperty, Value = true };
        trigger2.Setters.Add(new Setter(TextElement.ForegroundProperty, ThemeBuildSupport.BrushOf(TextBlue)));
        style1.Triggers.Add(trigger2);
        var trigger3 = new Trigger { Property = ContentElement.IsEnabledProperty, Value = false };
        trigger3.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        style1.Triggers.Add(trigger3);
        return style1;
    }

    /// <summary>Creates top level resource 193 of the dictionary (line 4728 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create339()
    {
        var style1 = new Style(typeof(ToolTip));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text487]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text489]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, (Brush)_resources[Text491]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("6,4")));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.StatusFontFamilyKey)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.StatusFontSizeKey)));
        style1.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.StatusFontStyleKey)));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.StatusFontWeightKey)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(ToolTip.HasDropShadowProperty, false));
        style1.Setters.Add(new Setter(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ToolTip)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 194 of the dictionary (line 4769 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create340()
    {
        var style1 = new Style(typeof(TreeView));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text163]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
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
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        Create341(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        Create342(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create343(style1);
        return style1;
    }
}
