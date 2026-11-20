// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero/themes/Aero.NormalColor.xaml.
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

/// <summary>Part 16 of the theme dictionary themes/aero.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class AeroNormalColorDictionary
{
    /// <summary>Creates top level resource 201 of the dictionary (line 6345 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create392()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double10));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double18));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextGray)));
        var canvas3 = new FrameworkElementFactory(typeof(Canvas));
        canvas3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rotateTransform5 = new RotateTransform { Angle = Double90 };
        ThemeBuildSupport.Freeze(rotateTransform5);
        var translateTransform6 = new TranslateTransform { X = Double9, Y = Double5 };
        ThemeBuildSupport.Freeze(translateTransform6);
        var transformGroup4 = new TransformGroup();
        transformGroup4.Children.Add(rotateTransform5);
        transformGroup4.Children.Add(translateTransform6);
        ThemeBuildSupport.Freeze(transformGroup4);
        canvas3.SetValue(UIElement.RenderTransformProperty, transformGroup4);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextBackground);
        path7.SetValue(Shape.FillProperty, (Brush)_resources[Text587]!);
        path7.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text569]!);
        canvas3.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextInnerBorder);
        path8.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite));
        path8.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path8.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text571]!);
        canvas3.AppendChild(path8);
        var path9 = new FrameworkElementFactory(typeof(ShapePath), TextOuterBorder);
        path9.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFF929292));
        Create383(path9);
        canvas3.AppendChild(path9);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = canvas3 };
        Create394(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6385 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create394(ControlTemplate controlTemplate2)
    {
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text594]!, TextBackground));
        trigger10.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text596]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Control.ForegroundProperty, Value = ThemeBuildSupport.BrushOf(TextBlue) };
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text594]!, TextBackground));
        trigger11.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text596]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text603]!, TextBackground));
        trigger12.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text605]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFF4F4F4), TextBackground));
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, null, TextInnerBorder));
        trigger13.Setters.Add(new Setter(ShapePath.DataProperty, (Geometry)_resources[Text575]!, TextOuterBorder));
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFFAEB1AF), TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger13);
    }

    /// <summary>Creates top level resource 202 of the dictionary (line 6432 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create395()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double10));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double18));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextGray)));
        var canvas3 = new FrameworkElementFactory(typeof(Canvas));
        canvas3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rotateTransform5 = new RotateTransform { Angle = DoubleMinus90 };
        ThemeBuildSupport.Freeze(rotateTransform5);
        var translateTransform6 = new TranslateTransform { X = Double9, Y = Double5 };
        ThemeBuildSupport.Freeze(translateTransform6);
        var transformGroup4 = new TransformGroup();
        transformGroup4.Children.Add(rotateTransform5);
        transformGroup4.Children.Add(translateTransform6);
        ThemeBuildSupport.Freeze(transformGroup4);
        canvas3.SetValue(UIElement.RenderTransformProperty, transformGroup4);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextBackground);
        path7.SetValue(Shape.FillProperty, (Brush)_resources[Text588]!);
        path7.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text569]!);
        canvas3.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextInnerBorder);
        path8.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite));
        path8.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path8.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text571]!);
        canvas3.AppendChild(path8);
        var path9 = new FrameworkElementFactory(typeof(ShapePath), TextOuterBorder);
        path9.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFF929292));
        Create383(path9);
        canvas3.AppendChild(path9);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = canvas3 };
        Create397(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6472 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create397(ControlTemplate controlTemplate2)
    {
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text595]!, TextBackground));
        trigger10.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text596]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Control.ForegroundProperty, Value = ThemeBuildSupport.BrushOf(TextBlue) };
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text595]!, TextBackground));
        trigger11.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text596]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text604]!, TextBackground));
        trigger12.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text605]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFF4F4F4), TextBackground));
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, null, TextInnerBorder));
        trigger13.Setters.Add(new Setter(ShapePath.DataProperty, (Geometry)_resources[Text575]!, TextOuterBorder));
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFFAEB1AF), TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger13);
    }

    /// <summary>Creates top level resource 203 of the dictionary (line 6519 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create398()
    {
        var style1 = new Style(typeof(Slider));
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf("#FFC4C4C4")));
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
        Create399(tickBar9);
        grid4.AppendChild(tickBar9);
        Create400(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(Slider)) { VisualTree = border3 };
        Create402(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create403(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6556 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create400(FrameworkElementFactory grid4)
    {
        var border10 = new FrameworkElementFactory(typeof(Border), TextTrackBackground);
        border10.SetValue(Grid.RowProperty, 1);
        border10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,0"));
        border10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border10.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text609]!);
        border10.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border10.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text1));
        border10.SetValue(Border.BackgroundProperty, (Brush)_resources[Text607]!);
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
        repeatButton14.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text611]!);
        repeatButton14.SetValue(ButtonBase.CommandProperty, Slider.DecreaseLarge);
        var repeatButton15 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton15.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text611]!);
        repeatButton15.SetValue(ButtonBase.CommandProperty, Slider.IncreaseLarge);
        var thumb16 = new FrameworkElementFactory(typeof(Thumb), TextThumb);
        Create401(thumb16);
        track13.AppendChild(repeatButton14);
        track13.AppendChild(repeatButton15);
        track13.AppendChild(thumb16);
        grid4.AppendChild(track13);
    }

    /// <summary>Adds more to an object of an earlier method (line 6587 of the XAML).</summary>
    /// <param name="thumb16">The object to add to.</param>
    private void Create401(FrameworkElementFactory thumb16)
    {
        thumb16.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text612]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 6595 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create402(ControlTemplate controlTemplate2)
    {
        var trigger10 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.TopLeft };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextTopTick));
        trigger10.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text617]!, TextThumb));
        trigger10.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,2,5,0"), TextTrackBackground));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.BottomRight };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextBottomTick));
        trigger11.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text618]!, TextThumb));
        trigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,0,5,2"), TextTrackBackground));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.Both };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextTopTick));
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextBottomTick));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = Slider.IsSelectionRangeEnabledProperty, Value = true };
        trigger13.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_SelectionRange));
        controlTemplate2.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger14.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextBlue), TextThumb));
        controlTemplate2.Triggers.Add(trigger14);
    }

    /// <summary>Adds more to an object of an earlier method (line 6646 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create403(Style style1)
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
        var tickBar17 = new FrameworkElementFactory(typeof(TickBar), TextTopTick);
        tickBar17.SetValue(Grid.ColumnProperty, 0);
        tickBar17.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        tickBar17.SetValue(TickBar.PlacementProperty, TickBarPlacement.Left);
        tickBar17.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        tickBar17.SetValue(FrameworkElement.WidthProperty, Double4);
        grid13.AppendChild(tickBar17);
        var tickBar18 = new FrameworkElementFactory(typeof(TickBar), TextBottomTick);
        tickBar18.SetValue(Grid.ColumnProperty, Int2);
        tickBar18.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        tickBar18.SetValue(TickBar.PlacementProperty, TickBarPlacement.Right);
        Create404(tickBar18);
        grid13.AppendChild(tickBar18);
        Create405(grid13);
        border12.AppendChild(grid13);
        var controlTemplate11 = new ControlTemplate(typeof(Slider)) { VisualTree = border12 };
        Create407(controlTemplate11);
        trigger10.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate11));
        style1.Triggers.Add(trigger10);
    }

    /// <summary>Adds more to an object of an earlier method (line 6677 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private void Create405(FrameworkElementFactory grid13)
    {
        var border19 = new FrameworkElementFactory(typeof(Border), TextTrackBackground);
        border19.SetValue(Grid.ColumnProperty, 1);
        border19.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,5"));
        border19.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        border19.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text619]!);
        border19.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border19.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text1));
        border19.SetValue(Border.BackgroundProperty, (Brush)_resources[Text607]!);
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
        repeatButton23.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text611]!);
        repeatButton23.SetValue(ButtonBase.CommandProperty, Slider.DecreaseLarge);
        var repeatButton24 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton24.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text611]!);
        repeatButton24.SetValue(ButtonBase.CommandProperty, Slider.IncreaseLarge);
        var thumb25 = new FrameworkElementFactory(typeof(Thumb), TextThumb);
        Create406(thumb25);
        track22.AppendChild(repeatButton23);
        track22.AppendChild(repeatButton24);
        track22.AppendChild(thumb25);
        grid13.AppendChild(track22);
    }

    /// <summary>Adds more to an object of an earlier method (line 6710 of the XAML).</summary>
    /// <param name="thumb25">The object to add to.</param>
    private void Create406(FrameworkElementFactory thumb25)
    {
        thumb25.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text620]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 6718 of the XAML).</summary>
    /// <param name="controlTemplate11">The object to add to.</param>
    private void Create407(ControlTemplate controlTemplate11)
    {
        var trigger19 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.TopLeft };
        trigger19.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextTopTick));
        trigger19.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text621]!, TextThumb));
        trigger19.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,5,0,5"), TextTrackBackground));
        controlTemplate11.Triggers.Add(trigger19);
        var trigger20 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.BottomRight };
        trigger20.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextBottomTick));
        trigger20.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text622]!, TextThumb));
        trigger20.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,5,2,5"), TextTrackBackground));
        controlTemplate11.Triggers.Add(trigger20);
        var trigger21 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.Both };
        trigger21.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextTopTick));
        trigger21.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextBottomTick));
        controlTemplate11.Triggers.Add(trigger21);
        var trigger22 = new Trigger { Property = Slider.IsSelectionRangeEnabledProperty, Value = true };
        trigger22.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_SelectionRange));
        controlTemplate11.Triggers.Add(trigger22);
        var trigger23 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger23.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextBlue), TextThumb));
        controlTemplate11.Triggers.Add(trigger23);
    }

    /// <summary>Creates top level resource 208 of the dictionary (line 6869 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create412()
    {
        var style1 = new Style(typeof(TabControl));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("4,4,4,4")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text638]!));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf("#F9F9F9")));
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
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid3.AppendChild(rowDefinition7);
        var tabPanel8 = new FrameworkElementFactory(typeof(TabPanel), TextHeaderPanel);
        tabPanel8.SetValue(Panel.ZIndexProperty, 1);
        tabPanel8.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        tabPanel8.SetValue(Grid.ColumnProperty, 0);
        tabPanel8.SetValue(Grid.RowProperty, 0);
        Create413(tabPanel8);
        grid3.AppendChild(tabPanel8);
        Create414(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(TabControl)) { VisualTree = grid3 };
        Create415(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 215 of the dictionary (line 7059 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create423()
    {
        var style1 = new Style(typeof(TabItem));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text654]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextBlack)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("6,1,6,1")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text638]!));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text3]!));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var border4 = new FrameworkElementFactory(typeof(Border), TextBd);
        border4.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf("1,1,1,0"));
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter), TextContent);
        contentPresenter5.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter5.SetBinding(
            FrameworkElement.HorizontalAlignmentProperty,
            new Binding { Path = new(Control.HorizontalContentAlignmentProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ItemsControl) } });
        contentPresenter5.SetBinding(
            FrameworkElement.VerticalAlignmentProperty,
            new Binding { Path = new(Control.VerticalContentAlignmentProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ItemsControl) } });
        contentPresenter5.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        border4.AppendChild(contentPresenter5);
        grid3.AppendChild(border4);
        var controlTemplate2 = new ControlTemplate(typeof(TabItem)) { VisualTree = grid3 };
        Create424(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7095 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create424(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text656]!, TextBd));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = TabItem.IsSelectedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Panel.ZIndexProperty, 1));
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text661]!, TextBd));
        controlTemplate2.Triggers.Add(trigger7);
        var multiTrigger8 = new MultiTrigger();
        multiTrigger8.Conditions.Add(new Condition { Property = TabItem.IsSelectedProperty, Value = false });
        multiTrigger8.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger8.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text663]!, TextBd));
        controlTemplate2.Triggers.Add(multiTrigger8);
        var trigger9 = new Trigger { Property = TabItem.TabStripPlacementProperty, Value = Dock.Bottom };
        trigger9.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1011), TextBd));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = TabItem.TabStripPlacementProperty, Value = Dock.Left };
        trigger10.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1101), TextBd));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = TabItem.TabStripPlacementProperty, Value = Dock.Right };
        trigger11.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf("0,1,1,1"), TextBd));
        controlTemplate2.Triggers.Add(trigger11);
        var multiTrigger12 = new MultiTrigger();
        multiTrigger12.Conditions.Add(new Condition { Property = TabItem.IsSelectedProperty, Value = true });
        multiTrigger12.Conditions.Add(new Condition { Property = TabItem.TabStripPlacementProperty, Value = Dock.Top });
        multiTrigger12.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-2,-2,-2,-1")));
        multiTrigger12.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text00012), TextContent));
        controlTemplate2.Triggers.Add(multiTrigger12);
        var multiTrigger13 = new MultiTrigger();
        multiTrigger13.Conditions.Add(new Condition { Property = TabItem.IsSelectedProperty, Value = true });
        multiTrigger13.Conditions.Add(new Condition { Property = TabItem.TabStripPlacementProperty, Value = Dock.Bottom });
        Create425(multiTrigger13);
        controlTemplate2.Triggers.Add(multiTrigger13);
        Create426(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 7166 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create426(ControlTemplate controlTemplate2)
    {
        var multiTrigger14 = new MultiTrigger();
        multiTrigger14.Conditions.Add(new Condition { Property = TabItem.IsSelectedProperty, Value = true });
        multiTrigger14.Conditions.Add(new Condition { Property = TabItem.TabStripPlacementProperty, Value = Dock.Left });
        multiTrigger14.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-2,-2,-1,-2")));
        multiTrigger14.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,1,0"), TextContent));
        controlTemplate2.Triggers.Add(multiTrigger14);
        var multiTrigger15 = new MultiTrigger();
        multiTrigger15.Conditions.Add(new Condition { Property = TabItem.IsSelectedProperty, Value = true });
        multiTrigger15.Conditions.Add(new Condition { Property = TabItem.TabStripPlacementProperty, Value = Dock.Right });
        multiTrigger15.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-1,-2,-2,-2")));
        multiTrigger15.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1000), TextContent));
        controlTemplate2.Triggers.Add(multiTrigger15);
        var trigger16 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger16.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text662]!, TextBd));
        trigger16.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text664]!, TextBd));
        trigger16.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger16);
    }

    /// <summary>Creates top level resource 217 of the dictionary (line 7232 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create428()
    {
        var style1 = new Style(typeof(TextBoxBase));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text675]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var listBoxChrome3 = new FrameworkElementFactory(typeof(ListBoxChrome), TextBd);
        listBoxChrome3.SetValue(ListBoxChrome.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        listBoxChrome3.SetValue(ListBoxChrome.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        listBoxChrome3.SetValue(ListBoxChrome.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        listBoxChrome3.SetValue(ListBoxChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        listBoxChrome3.SetValue(ListBoxChrome.RenderFocusedProperty, new TemplateBindingExtension(UIElement.IsKeyboardFocusWithinProperty));
        listBoxChrome3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        listBoxChrome3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(TextBoxBase)) { VisualTree = listBoxChrome3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(ListBoxChrome.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = TextBoxBase.IsInactiveSelectionHighlightEnabledProperty, Value = true });
        multiTrigger6.Conditions.Add(new Condition { Property = TextBoxBase.IsSelectionActiveProperty, Value = false });
        Create429(multiTrigger6);
        style1.Triggers.Add(multiTrigger6);
        return style1;
    }

    /// <summary>Creates top level resource 218 of the dictionary (line 7302 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create430()
    {
        return new(typeof(TextBox), (Style)_resources[typeof(TextBoxBase)]!);
    }

    /// <summary>Creates top level resource 219 of the dictionary (line 7309 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create431()
    {
        var style1 = new Style(typeof(RichTextBox), (Style)_resources[typeof(TextBoxBase)]!);
        style1.Resources.Add(typeof(FlowDocument), Create432());
        style1.Resources.Add(typeof(Hyperlink), Create433());
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double10));
        return style1;
    }

    /// <summary>Creates a resource of a local dictionary (line 7318 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create433()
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

    /// <summary>Creates top level resource 220 of the dictionary (line 7341 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create434()
    {
        var style1 = new Style(typeof(PasswordBox));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text675]!));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, ThemeBuildSupport.FontFamilyOf("Times New Roman")));
        style1.Setters.Add(new Setter(PasswordBox.PasswordCharProperty, '\u25cf'));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var listBoxChrome3 = new FrameworkElementFactory(typeof(ListBoxChrome), TextBd);
        listBoxChrome3.SetValue(ListBoxChrome.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        listBoxChrome3.SetValue(ListBoxChrome.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        listBoxChrome3.SetValue(ListBoxChrome.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        listBoxChrome3.SetValue(ListBoxChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        listBoxChrome3.SetValue(ListBoxChrome.RenderFocusedProperty, new TemplateBindingExtension(UIElement.IsKeyboardFocusWithinProperty));
        listBoxChrome3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        listBoxChrome3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(PasswordBox)) { VisualTree = listBoxChrome3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(ListBoxChrome.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create435(style1);
        return style1;
    }

    /// <summary>Creates top level resource 223 of the dictionary (line 7470 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create438()
    {
        var style1 = new Style(typeof(ToolTip));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf("#767676")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text681]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf("#575757")));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.StatusFontFamilyKey)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.StatusFontSizeKey)));
        style1.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.StatusFontStyleKey)));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.StatusFontWeightKey)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("5,1,5,4")));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(ToolTip.HasDropShadowProperty, new DynamicResourceExtension(SystemParameters.DropShadowKey)));
        style1.Setters.Add(new Setter(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled));
        var systemDropShadowChrome3 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome3.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        systemDropShadowChrome3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        systemDropShadowChrome3.SetValue(SystemDropShadowChrome.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text2));
        var border4 = new FrameworkElementFactory(typeof(Border));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border4.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text2));
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border4.AppendChild(contentPresenter5);
        systemDropShadowChrome3.AppendChild(border4);
        var controlTemplate2 = new ControlTemplate(typeof(ToolTip)) { VisualTree = systemDropShadowChrome3 };
        Create439(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 224 of the dictionary (line 7537 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create440()
    {
        var style1 = new Style(typeof(TreeView));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text285]!));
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
        Create441(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        Create442(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create443(style1);
        return style1;
    }

    /// <summary>Creates top level resource 234 of the dictionary (line 7638 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create453()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double16));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double16));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(FrameworkElement.WidthProperty, Double16);
        border3.SetValue(FrameworkElement.HeightProperty, Double16);
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border3.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf("5,5,5,5"));
        var path4 = new FrameworkElementFactory(typeof(ShapePath), TextExpandPath);
        path4.SetValue(Shape.FillProperty, (Brush)_resources[Text689]!);
        path4.SetValue(Shape.StrokeProperty, (Brush)_resources[Text687]!);
        path4.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text699]!);
        var rotateTransform5 = new RotateTransform { Angle = Double135, CenterX = Double3, CenterY = Double3 };
        ThemeBuildSupport.Freeze(rotateTransform5);
        path4.SetValue(UIElement.RenderTransformProperty, rotateTransform5);
        border3.AppendChild(path4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        var trigger6 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        var rotateTransform7 = new RotateTransform { Angle = Double180, CenterX = Double3, CenterY = Double3 };
        ThemeBuildSupport.Freeze(rotateTransform7);
        trigger6.Setters.Add(new Setter(UIElement.RenderTransformProperty, rotateTransform7, TextExpandPath));
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text695]!, TextExpandPath));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text693]!, TextExpandPath));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger8 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger8.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text690]!, TextExpandPath));
        trigger8.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text692]!, TextExpandPath));
        controlTemplate2.Triggers.Add(trigger8);
        Create454(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7691 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create454(ControlTemplate controlTemplate2)
    {
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger9.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text697]!, TextExpandPath));
        multiTrigger9.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text698]!, TextExpandPath));
        controlTemplate2.Triggers.Add(multiTrigger9);
    }

    /// <summary>Creates top level resource 236 of the dictionary (line 7724 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create456()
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
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text706]!));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.MinWidthProperty, Double19);
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create457(columnDefinition6);
        grid3.AppendChild(columnDefinition6);
        Create458(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(TreeViewItem)) { VisualTree = grid3 };
        Create459(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create443(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7748 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create458(FrameworkElementFactory grid3)
    {
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        grid3.AppendChild(rowDefinition8);
        var toggleButton9 = new FrameworkElementFactory(typeof(ToggleButton), TextExpander);
        toggleButton9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text703]!);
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

    /// <summary>Creates top level resource 239 of the dictionary (line 7897 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create463()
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
        trigger6.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text709]!));
        style1.Triggers.Add(trigger6);
        return style1;
    }

    /// <summary>Creates top level resource 242 of the dictionary (line 7945 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create466()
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
        Create298(rectangle10);
        canvas9.AppendChild(rectangle10);
        grid8.AppendChild(canvas9);
        Create299(grid8);
        scrollViewer7.AppendChild(grid8);
        border6.AppendChild(scrollViewer7);
        systemDropShadowChrome5.AppendChild(border6);
        popup4.AppendChild(systemDropShadowChrome5);
        dockPanel3.AppendChild(popup4);
        Create469(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(MenuItem)) { VisualTree = dockPanel3 };
        Create470(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7988 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private void Create469(FrameworkElementFactory dockPanel3)
    {
        var path11 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0 2 0 0"));
        path11.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite2));
        path11.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#AAAAAA"));
        path11.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path11.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text354]!);
        dockPanel3.AppendChild(path11);
    }
}
