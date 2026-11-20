// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero/themes/Aero.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 8 of the theme dictionary themes/aero.normalcolor: static methods that create its resources.</summary>
internal sealed partial class AeroNormalColorDictionary
{
    /// <summary>Creates top level resource 56 of the dictionary (line 1680 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create123()
    {
        var style1 = new Style(typeof(DatePicker));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextFF333333)));
        style1.Setters.Add(new Setter(DatePicker.IsTodayHighlightedProperty, true));
        style1.Setters.Add(new Setter(DatePicker.SelectedDateFormatProperty, DatePickerFormat.Short));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFA3AEB9"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF8399A9"), Offset = Double0_375 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF718597"), Offset = Double0_375 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF617584"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var linearGradientBrush2 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(".5,0"), StartPoint = ThemeBuildSupport.PointOf(".5,1") };
        linearGradientBrush2.GradientStops.Add(gradientStop3);
        linearGradientBrush2.GradientStops.Add(gradientStop4);
        linearGradientBrush2.GradientStops.Add(gradientStop5);
        linearGradientBrush2.GradientStops.Add(gradientStop6);
        ThemeBuildSupport.Freeze(linearGradientBrush2);
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, linearGradientBrush2));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        var border8 = new FrameworkElementFactory(typeof(Border));
        border8.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border8.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border8.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border8.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        Create124(border8);
        var controlTemplate7 = new ControlTemplate(typeof(DatePicker)) { VisualTree = border8 };
        Create144(controlTemplate7);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate7));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1705 of the XAML).</summary>
    /// <param name="border8">The object to add to.</param>
    private static void Create124(FrameworkElementFactory border8)
    {
        border8.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create13));
        var grid9 = new FrameworkElementFactory(typeof(Grid), TextPART_Root);
        grid9.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        grid9.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid9.AppendChild(columnDefinition10);
        var columnDefinition11 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition11.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid9.AppendChild(columnDefinition11);
        var button12 = new FrameworkElementFactory(typeof(Button), "PART_Button");
        button12.SetValue(Grid.RowProperty, 0);
        button12.SetValue(Grid.ColumnProperty, 1);
        button12.SetValue(Control.TemplateProperty, Create126());
        button12.SetValue(Control.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        button12.SetValue(FrameworkElement.WidthProperty, Double20);
        button12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3030));
        button12.SetValue(UIElement.FocusableProperty, false);
        button12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        button12.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        grid9.AppendChild(button12);
        var datePickerTextBox13 = new FrameworkElementFactory(typeof(DatePickerTextBox), TextPART_TextBox);
        datePickerTextBox13.SetValue(Grid.RowProperty, 0);
        datePickerTextBox13.SetValue(Grid.ColumnProperty, 0);
        datePickerTextBox13.SetValue(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch);
        datePickerTextBox13.SetValue(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch);
        datePickerTextBox13.SetValue(UIElement.FocusableProperty, new TemplateBindingExtension(UIElement.FocusableProperty));
        grid9.AppendChild(datePickerTextBox13);
        Create142(grid9);
        border8.AppendChild(grid9);
    }

    /// <summary>Creates a resource of a local dictionary (line 1724 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create126()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create127));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(FrameworkElement.HeightProperty, Double18);
        grid3.SetValue(FrameworkElement.WidthProperty, Double19);
        grid3.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        grid3.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text02));
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf("#11FFFFFF"));
        grid3.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text20));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text20));
        grid3.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text20));
        grid3.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text20));
        grid3.AppendChild(columnDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition8.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf("23*"));
        grid3.AppendChild(rowDefinition8);
        var rowDefinition9 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition9.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text19));
        grid3.AppendChild(rowDefinition9);
        var rowDefinition10 = new FrameworkElementFactory(typeof(RowDefinition));
        Create133(rowDefinition10);
        grid3.AppendChild(rowDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        Create134(rowDefinition11);
        grid3.AppendChild(rowDefinition11);
        Create135(grid3);
        grid2.AppendChild(grid3);
        return new(typeof(Button)) { VisualTree = grid2 };
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 1726 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create127()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text02) };
        var visualTransition3 = new VisualTransition { To = TextMouseOver, GeneratedDuration = ThemeBuildSupport.DurationOf(Text0001) };
        var visualTransition4 = new VisualTransition { To = TextPressed, GeneratedDuration = ThemeBuildSupport.DurationOf(Text0001) };
        var visualState5 = new VisualState { Name = TextNormal };
        var colorAnimation8 = new ColorAnimation { Duration = ThemeBuildSupport.DurationOf(Text02), To = ThemeBuildSupport.ColorOf("#FF448DCA") };
        colorAnimation8.SetValue(Storyboard.TargetNameProperty, TextBackground);
        colorAnimation8.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text012, Border.BackgroundProperty, SolidColorBrush.ColorProperty));
        var splineColorKeyFrame10 = new SplineColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text02), Value = ThemeBuildSupport.ColorOf("#7FFFFFFF") };
        ThemeBuildSupport.Freeze(splineColorKeyFrame10);
        var colorAnimationUsingKeyFrames9 = new ColorAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text02),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        colorAnimationUsingKeyFrames9.SetValue(Storyboard.TargetNameProperty, TextBackgroundGradient);
        colorAnimationUsingKeyFrames9.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).(1)[3].(2)", Border.BackgroundProperty, GradientBrush.GradientStopsProperty, GradientStop.ColorProperty));
        _ = colorAnimationUsingKeyFrames9.KeyFrames.Add(splineColorKeyFrame10);
        var splineColorKeyFrame12 = new SplineColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text02), Value = ThemeBuildSupport.ColorOf("#CCFFFFFF") };
        ThemeBuildSupport.Freeze(splineColorKeyFrame12);
        var colorAnimationUsingKeyFrames11 = new ColorAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text02),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        colorAnimationUsingKeyFrames11.SetValue(Storyboard.TargetNameProperty, TextBackgroundGradient);
        colorAnimationUsingKeyFrames11.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).(1)[2].(2)", Border.BackgroundProperty, GradientBrush.GradientStopsProperty, GradientStop.ColorProperty));
        _ = colorAnimationUsingKeyFrames11.KeyFrames.Add(splineColorKeyFrame12);
        var colorAnimationUsingKeyFrames13 = Create128();
        var storyboard7 = new Storyboard();
        storyboard7.Children.Add(colorAnimation8);
        storyboard7.Children.Add(colorAnimationUsingKeyFrames9);
        storyboard7.Children.Add(colorAnimationUsingKeyFrames11);
        storyboard7.Children.Add(colorAnimationUsingKeyFrames13);
        var visualState6 = new VisualState { Name = TextMouseOver };
        visualState6.Storyboard = storyboard7;
        var visualState14 = Create129();
        var visualState15 = new VisualState { Name = TextDisabled };
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.Transitions.Add(visualTransition3);
        _ = visualStateGroup1.Transitions.Add(visualTransition4);
        _ = visualStateGroup1.States.Add(visualState5);
        _ = visualStateGroup1.States.Add(visualState6);
        _ = visualStateGroup1.States.Add(visualState14);
        _ = visualStateGroup1.States.Add(visualState15);
        return [visualStateGroup1];
    }

    /// <summary>Creates a part of a larger object (line 1743 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ColorAnimationUsingKeyFrames Create128()
    {
        var splineColorKeyFrame2 = new SplineColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text02), Value = ThemeBuildSupport.ColorOf("#F2FFFFFF") };
        ThemeBuildSupport.Freeze(splineColorKeyFrame2);
        var colorAnimationUsingKeyFrames1 = new ColorAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text02),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        colorAnimationUsingKeyFrames1.SetValue(Storyboard.TargetNameProperty, TextBackgroundGradient);
        colorAnimationUsingKeyFrames1.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).(1)[1].(2)", Border.BackgroundProperty, GradientBrush.GradientStopsProperty, GradientStop.ColorProperty));
        _ = colorAnimationUsingKeyFrames1.KeyFrames.Add(splineColorKeyFrame2);
        return colorAnimationUsingKeyFrames1;
    }

    /// <summary>Creates a part of a larger object (line 1748 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualState Create129()
    {
        var splineColorKeyFrame4 = new SplineColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text02), Value = ThemeBuildSupport.ColorOf("#FF448DCA") };
        ThemeBuildSupport.Freeze(splineColorKeyFrame4);
        var colorAnimationUsingKeyFrames3 = new ColorAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text02),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        colorAnimationUsingKeyFrames3.SetValue(Storyboard.TargetNameProperty, TextBackground);
        colorAnimationUsingKeyFrames3.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text012, Border.BackgroundProperty, SolidColorBrush.ColorProperty));
        _ = colorAnimationUsingKeyFrames3.KeyFrames.Add(splineColorKeyFrame4);
        var splineDoubleKeyFrame6 = new SplineDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text02), Value = 1.0 };
        ThemeBuildSupport.Freeze(splineDoubleKeyFrame6);
        var doubleAnimationUsingKeyFrames5 = new DoubleAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text02),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        doubleAnimationUsingKeyFrames5.SetValue(Storyboard.TargetNameProperty, "Highlight");
        doubleAnimationUsingKeyFrames5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text03, UIElement.OpacityProperty));
        _ = doubleAnimationUsingKeyFrames5.KeyFrames.Add(splineDoubleKeyFrame6);
        var splineColorKeyFrame8 = new SplineColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text02), Value = ThemeBuildSupport.ColorOf("#EAFFFFFF") };
        ThemeBuildSupport.Freeze(splineColorKeyFrame8);
        var colorAnimationUsingKeyFrames7 = new ColorAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text02),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        colorAnimationUsingKeyFrames7.SetValue(Storyboard.TargetNameProperty, TextBackgroundGradient);
        colorAnimationUsingKeyFrames7.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).(1)[1].(2)", Border.BackgroundProperty, GradientBrush.GradientStopsProperty, GradientStop.ColorProperty));
        _ = colorAnimationUsingKeyFrames7.KeyFrames.Add(splineColorKeyFrame8);
        var colorAnimationUsingKeyFrames9 = Create130();
        var colorAnimationUsingKeyFrames10 = Create131();
        var colorAnimationUsingKeyFrames11 = Create132();
        var storyboard2 = new Storyboard();
        storyboard2.Children.Add(colorAnimationUsingKeyFrames3);
        storyboard2.Children.Add(doubleAnimationUsingKeyFrames5);
        storyboard2.Children.Add(colorAnimationUsingKeyFrames7);
        storyboard2.Children.Add(colorAnimationUsingKeyFrames9);
        storyboard2.Children.Add(colorAnimationUsingKeyFrames10);
        storyboard2.Children.Add(colorAnimationUsingKeyFrames11);
        var visualState1 = new VisualState { Name = TextPressed };
        visualState1.Storyboard = storyboard2;
        return visualState1;
    }

    /// <summary>Creates a part of a larger object (line 1759 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ColorAnimationUsingKeyFrames Create130()
    {
        var splineColorKeyFrame2 = new SplineColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text02), Value = ThemeBuildSupport.ColorOf("#C6FFFFFF") };
        ThemeBuildSupport.Freeze(splineColorKeyFrame2);
        var colorAnimationUsingKeyFrames1 = new ColorAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text02),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        colorAnimationUsingKeyFrames1.SetValue(Storyboard.TargetNameProperty, TextBackgroundGradient);
        colorAnimationUsingKeyFrames1.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).(1)[2].(2)", Border.BackgroundProperty, GradientBrush.GradientStopsProperty, GradientStop.ColorProperty));
        _ = colorAnimationUsingKeyFrames1.KeyFrames.Add(splineColorKeyFrame2);
        return colorAnimationUsingKeyFrames1;
    }

    /// <summary>Creates a part of a larger object (line 1762 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ColorAnimationUsingKeyFrames Create131()
    {
        var splineColorKeyFrame2 = new SplineColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text02), Value = ThemeBuildSupport.ColorOf("#6BFFFFFF") };
        ThemeBuildSupport.Freeze(splineColorKeyFrame2);
        var colorAnimationUsingKeyFrames1 = new ColorAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text02),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        colorAnimationUsingKeyFrames1.SetValue(Storyboard.TargetNameProperty, TextBackgroundGradient);
        colorAnimationUsingKeyFrames1.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).(1)[3].(2)", Border.BackgroundProperty, GradientBrush.GradientStopsProperty, GradientStop.ColorProperty));
        _ = colorAnimationUsingKeyFrames1.KeyFrames.Add(splineColorKeyFrame2);
        return colorAnimationUsingKeyFrames1;
    }

    /// <summary>Creates a part of a larger object (line 1765 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ColorAnimationUsingKeyFrames Create132()
    {
        var splineColorKeyFrame2 = new SplineColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text02), Value = ThemeBuildSupport.ColorOf("#F4FFFFFF") };
        ThemeBuildSupport.Freeze(splineColorKeyFrame2);
        var colorAnimationUsingKeyFrames1 = new ColorAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text02),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        colorAnimationUsingKeyFrames1.SetValue(Storyboard.TargetNameProperty, TextBackgroundGradient);
        colorAnimationUsingKeyFrames1.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).(1)[0].(2)", Border.BackgroundProperty, GradientBrush.GradientStopsProperty, GradientStop.ColorProperty));
        _ = colorAnimationUsingKeyFrames1.KeyFrames.Add(splineColorKeyFrame2);
        return colorAnimationUsingKeyFrames1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1785 of the XAML).</summary>
    /// <param name="rowDefinition10">The object to add to.</param>
    private static void Create133(FrameworkElementFactory rowDefinition10)
    {
        rowDefinition10.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text19));
    }

    /// <summary>Adds more to an object of an earlier method (line 1786 of the XAML).</summary>
    /// <param name="rowDefinition11">The object to add to.</param>
    private static void Create134(FrameworkElementFactory rowDefinition11)
    {
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text19));
    }

    /// <summary>Adds more to an object of an earlier method (line 1788 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create135(FrameworkElementFactory grid3)
    {
        var border12 = new FrameworkElementFactory(typeof(Border), "Highlight");
        border12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-1"));
        border12.SetValue(Grid.ColumnSpanProperty, Int4);
        border12.SetValue(Grid.RowProperty, 0);
        border12.SetValue(Grid.RowSpanProperty, Int4);
        border12.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border12.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextFF45D6FA));
        border12.SetValue(UIElement.OpacityProperty, 0.0);
        border12.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0011));
        grid3.AppendChild(border12);
        var border13 = new FrameworkElementFactory(typeof(Border), TextBackground);
        border13.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0100));
        border13.SetValue(Grid.ColumnSpanProperty, Int4);
        border13.SetValue(Grid.RowProperty, 1);
        border13.SetValue(Grid.RowSpanProperty, Int3);
        border13.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border13.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextFFFFFFFF));
        border13.SetValue(UIElement.OpacityProperty, 1.0);
        border13.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(".5"));
        border13.SetValue(Border.BackgroundProperty, ThemeBuildSupport.Fresh(Create136));
        grid3.AppendChild(border13);
        var border14 = new FrameworkElementFactory(typeof(Border), TextBackgroundGradient);
        border14.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0100));
        border14.SetValue(Grid.ColumnSpanProperty, Int4);
        border14.SetValue(Grid.RowProperty, 1);
        border14.SetValue(Grid.RowSpanProperty, Int3);
        border14.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border14.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#BF000000"));
        Create137(border14);
        grid3.AppendChild(border14);
        Create139(grid3);
    }

    /// <summary>Creates a value of a template that an animation changes (line 1789 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create136()
    {
        return ThemeBuildSupport.Unfrozen(ThemeBuildSupport.BrushOf("#FF1F3B53"));
    }

    /// <summary>Adds more to an object of an earlier method (line 1790 of the XAML).</summary>
    /// <param name="border14">The object to add to.</param>
    private static void Create137(FrameworkElementFactory border14)
    {
        border14.SetValue(UIElement.OpacityProperty, 1.0);
        border14.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(".5"));
        border14.SetValue(Border.BackgroundProperty, ThemeBuildSupport.Fresh(Create138));
    }

    /// <summary>Creates a value of a template that an animation changes (line 1791 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create138()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#F9FFFFFF"), Offset = Double0_375 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E5FFFFFF"), Offset = Double0_625 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#C6FFFFFF"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(".7,0"), EndPoint = ThemeBuildSupport.PointOf(".7,1") };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        return linearGradientBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1800 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create139(FrameworkElementFactory grid3)
    {
        var rectangle15 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle15.SetValue(Grid.ColumnSpanProperty, Int4);
        rectangle15.SetValue(Grid.RowSpanProperty, 1);
        rectangle15.SetValue(Shape.StrokeThicknessProperty, 1.0);
        var gradientStop17 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF494949") };
        ThemeBuildSupport.Freeze(gradientStop17);
        var gradientStop18 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF9F9F9F"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop18);
        var linearGradientBrush16 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf("0.48,-1"), StartPoint = ThemeBuildSupport.PointOf("0.48,1.25") };
        linearGradientBrush16.GradientStops.Add(gradientStop17);
        linearGradientBrush16.GradientStops.Add(gradientStop18);
        ThemeBuildSupport.Freeze(linearGradientBrush16);
        rectangle15.SetValue(Shape.StrokeProperty, linearGradientBrush16);
        var gradientStop20 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF4084BD") };
        ThemeBuildSupport.Freeze(gradientStop20);
        var gradientStop21 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFAFCFEA"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop21);
        var linearGradientBrush19 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf("0.3,-1.1"), StartPoint = ThemeBuildSupport.PointOf("0.46,1.6") };
        linearGradientBrush19.GradientStops.Add(gradientStop20);
        linearGradientBrush19.GradientStops.Add(gradientStop21);
        ThemeBuildSupport.Freeze(linearGradientBrush19);
        rectangle15.SetValue(Shape.FillProperty, linearGradientBrush19);
        grid3.AppendChild(rectangle15);
        var path22 = new FrameworkElementFactory(typeof(ShapePath));
        path22.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path22.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("4,3,4,3"));
        path22.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path22.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf("0.5,0.5"));
        Create140(path22);
        grid3.AppendChild(path22);
        Create141(grid3);
    }

    /// <summary>Adds more to an object of an earlier method (line 1814 of the XAML).</summary>
    /// <param name="path22">The object to add to.</param>
    private static void Create140(FrameworkElementFactory path22)
    {
        path22.SetValue(Grid.ColumnProperty, 0);
        path22.SetValue(Grid.RowProperty, 1);
        path22.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#FF2F2F2F"));
        path22.SetValue(Shape.StretchProperty, Stretch.Fill);
        path22.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM1142675884305077L1174902384));
        path22.SetValue(Grid.ColumnSpanProperty, Int4);
        path22.SetValue(Grid.RowSpanProperty, Int3);
    }

    /// <summary>Adds more to an object of an earlier method (line 1815 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create141(FrameworkElementFactory grid3)
    {
        var ellipse23 = new FrameworkElementFactory(typeof(Ellipse));
        ellipse23.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        ellipse23.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        ellipse23.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFFFFFFF));
        ellipse23.SetValue(Shape.StrokeThicknessProperty, 0.0);
        ellipse23.SetValue(Grid.ColumnSpanProperty, Int4);
        ellipse23.SetValue(FrameworkElement.WidthProperty, Double3);
        ellipse23.SetValue(FrameworkElement.HeightProperty, Double3);
        grid3.AppendChild(ellipse23);
        var border24 = new FrameworkElementFactory(typeof(Border), "DisabledVisual");
        border24.SetValue(Grid.ColumnSpanProperty, Int4);
        border24.SetValue(Grid.RowProperty, 0);
        border24.SetValue(Grid.RowSpanProperty, Int4);
        border24.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border24.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#B2FFFFFF"));
        border24.SetValue(UIElement.OpacityProperty, 0.0);
        border24.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("0,0,.5,.5"));
        grid3.AppendChild(border24);
    }

    /// <summary>Adds more to an object of an earlier method (line 1839 of the XAML).</summary>
    /// <param name="grid9">The object to add to.</param>
    private static void Create142(FrameworkElementFactory grid9)
    {
        var grid14 = new FrameworkElementFactory(typeof(Grid), TextPART_DisabledVisual);
        grid14.SetValue(UIElement.OpacityProperty, 0.0);
        grid14.SetValue(UIElement.IsHitTestVisibleProperty, false);
        grid14.SetValue(Grid.RowProperty, 0);
        grid14.SetValue(Grid.ColumnProperty, 0);
        grid14.SetValue(Grid.ColumnSpanProperty, Int2);
        var columnDefinition15 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition15.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid14.AppendChild(columnDefinition15);
        var columnDefinition16 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition16.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid14.AppendChild(columnDefinition16);
        var rectangle17 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle17.SetValue(Grid.RowProperty, 0);
        rectangle17.SetValue(Grid.ColumnProperty, 0);
        rectangle17.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle17.SetValue(Rectangle.RadiusYProperty, 1.0);
        rectangle17.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextA5FFFFFF));
        grid14.AppendChild(rectangle17);
        var rectangle18 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle18.SetValue(Grid.RowProperty, 0);
        rectangle18.SetValue(Grid.ColumnProperty, 1);
        rectangle18.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle18.SetValue(Rectangle.RadiusYProperty, 1.0);
        rectangle18.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextA5FFFFFF));
        rectangle18.SetValue(FrameworkElement.HeightProperty, Double18);
        rectangle18.SetValue(FrameworkElement.WidthProperty, Double19);
        rectangle18.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3030));
        grid14.AppendChild(rectangle18);
        Create143(grid14);
        grid9.AppendChild(grid14);
    }

    /// <summary>Adds more to an object of an earlier method (line 1850 of the XAML).</summary>
    /// <param name="grid14">The object to add to.</param>
    private static void Create143(FrameworkElementFactory grid14)
    {
        var popup19 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup19.SetBinding(Popup.PlacementTargetProperty, new Binding { ElementName = TextPART_TextBox });
        popup19.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup19.SetValue(Popup.StaysOpenProperty, false);
        popup19.SetValue(Popup.AllowsTransparencyProperty, true);
        grid14.AppendChild(popup19);
    }

    /// <summary>Adds more to an object of an earlier method (line 1860 of the XAML).</summary>
    /// <param name="controlTemplate7">The object to add to.</param>
    private static void Create144(ControlTemplate controlTemplate7)
    {
        var dataTrigger9 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = false };
        dataTrigger9.Setters.Add(
            new Setter(Control.ForegroundProperty, new Binding { Path = new(Control.ForegroundProperty), RelativeSource = RelativeSource.TemplatedParent }, TextPART_TextBox));
        controlTemplate7.Triggers.Add(dataTrigger9);
    }

    /// <summary>Creates top level resource 57 of the dictionary (line 1870 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create145()
    {
        var style1 = new Style(typeof(DatePickerTextBox));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.NameProperty,
                new Binding
                {
                    Path = new(Text03, AutomationProperties.NameProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DatePicker) },
                    Mode = BindingMode.OneWay
                }));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.LabeledByProperty,
                new Binding
                {
                    Path = new(Text03, AutomationProperties.LabeledByProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DatePicker) },
                    Mode = BindingMode.OneWay
                }));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.HelpTextProperty,
                new Binding
                {
                    Path = new(Text03, AutomationProperties.HelpTextProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DatePicker) },
                    Mode = BindingMode.OneWay
                }));
        Create146(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1887 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create146(Style style1)
    {
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create147));
        var border4 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border4.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text1));
        border4.SetValue(UIElement.OpacityProperty, 1.0);
        var grid5 = new FrameworkElementFactory(typeof(Grid), "WatermarkContent");
        grid5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        grid5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        var border6 = new FrameworkElementFactory(typeof(Border), TextContentElement);
        border6.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border6.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.Fresh(Create149));
        grid5.AppendChild(border6);
        var border7 = new FrameworkElementFactory(typeof(Border), "watermark_decorator");
        border7.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border7.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.Fresh(Create149));
        var contentControl8 = new FrameworkElementFactory(typeof(ContentControl), "PART_Watermark");
        contentControl8.SetValue(UIElement.OpacityProperty, 0.0);
        contentControl8.SetValue(UIElement.FocusableProperty, false);
        contentControl8.SetValue(UIElement.IsHitTestVisibleProperty, false);
        contentControl8.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2));
        border7.AppendChild(contentControl8);
        grid5.AppendChild(border7);
        Create151(grid5);
        border4.AppendChild(grid5);
        grid3.AppendChild(border4);
        var controlTemplate2 = new ControlTemplate(typeof(DatePickerTextBox)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 1898 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create147()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text02) };
        var visualTransition3 = new VisualTransition { To = TextMouseOver, GeneratedDuration = ThemeBuildSupport.DurationOf(Text0001) };
        var visualState4 = new VisualState { Name = TextNormal };
        var colorAnimation7 = new ColorAnimation { To = ThemeBuildSupport.ColorOf("#FF99C1E2"), Duration = ThemeBuildSupport.DurationOf(Text02) };
        colorAnimation7.SetValue(Storyboard.TargetNameProperty, TextContentElement);
        colorAnimation7.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text012, Border.BorderBrushProperty, SolidColorBrush.ColorProperty));
        var colorAnimation8 = new ColorAnimation { To = ThemeBuildSupport.ColorOf("#FF99C1E2"), Duration = ThemeBuildSupport.DurationOf(Text02) };
        colorAnimation8.SetValue(Storyboard.TargetNameProperty, "watermark_decorator");
        colorAnimation8.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text012, Border.BorderBrushProperty, SolidColorBrush.ColorProperty));
        var storyboard6 = new Storyboard();
        storyboard6.Children.Add(colorAnimation7);
        storyboard6.Children.Add(colorAnimation8);
        var visualState5 = new VisualState { Name = TextMouseOver };
        visualState5.Storyboard = storyboard6;
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.Transitions.Add(visualTransition3);
        _ = visualStateGroup1.States.Add(visualState4);
        _ = visualStateGroup1.States.Add(visualState5);
        var visualTransition10 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text02) };
        var visualState11 = new VisualState { Name = "Unwatermarked" };
        var doubleAnimation14 = new DoubleAnimation { To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation14.SetValue(Storyboard.TargetNameProperty, TextContentElement);
        doubleAnimation14.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var doubleAnimation15 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation15.SetValue(Storyboard.TargetNameProperty, "PART_Watermark");
        doubleAnimation15.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard13 = new Storyboard();
        storyboard13.Children.Add(doubleAnimation14);
        storyboard13.Children.Add(doubleAnimation15);
        var visualState12 = new VisualState { Name = "Watermarked" };
        visualState12.Storyboard = storyboard13;
        var visualStateGroup9 = new VisualStateGroup { Name = "WatermarkStates" };
        _ = visualStateGroup9.Transitions.Add(visualTransition10);
        _ = visualStateGroup9.States.Add(visualState11);
        _ = visualStateGroup9.States.Add(visualState12);
        var visualStateGroup16 = Create148();
        return [visualStateGroup1, visualStateGroup9, visualStateGroup16];
    }

    /// <summary>Creates a part of a larger object (line 1924 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create148()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text02) };
        var visualState3 = new VisualState { Name = "Unfocused" };
        var doubleAnimation6 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, "FocusVisual");
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        var visualState4 = new VisualState { Name = "Focused" };
        visualState4.Storyboard = storyboard5;
        var visualStateGroup1 = new VisualStateGroup { Name = "FocusStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        return visualStateGroup1;
    }

    /// <summary>Creates a value of a template that an animation changes (line 1950 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create149()
    {
        return new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF) };
    }

    /// <summary>Adds more to an object of an earlier method (line 1964 of the XAML).</summary>
    /// <param name="grid5">The object to add to.</param>
    private static void Create151(FrameworkElementFactory grid5)
    {
        var scrollViewer9 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text02));
        scrollViewer9.SetValue(Control.HorizontalContentAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        scrollViewer9.SetValue(Control.VerticalContentAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        grid5.AppendChild(scrollViewer9);
        var border10 = new FrameworkElementFactory(typeof(Border), "FocusVisual");
        border10.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextFF45D6FA));
        border10.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text1));
        border10.SetValue(UIElement.OpacityProperty, 0.0);
        border10.SetValue(UIElement.IsHitTestVisibleProperty, false);
        grid5.AppendChild(border10);
    }

    /// <summary>Creates top level resource 58 of the dictionary (line 1978 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create152()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFBFBFBF"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF878787"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 59 of the dictionary (line 1990 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create153()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFF0F8FE"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFE0F3FE"), Offset = Double0_3 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF6FA7C5"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 60 of the dictionary (line 2002 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create154()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFDCF0FA"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFC5E6F7"), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF5690D0"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 61 of the dictionary (line 2015 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create155()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("DarkGray") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 62 of the dictionary (line 2016 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create156()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextTransparent) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 63 of the dictionary (line 2017 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create157()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#666") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 64 of the dictionary (line 2018 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create158()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF3C7FB1") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 66 of the dictionary (line 2020 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create160()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#222") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 67 of the dictionary (line 2021 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create161()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF526C7B") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 69 of the dictionary (line 2023 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create163()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF003366") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 73 of the dictionary (line 2032 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create167()
    {
        var style1 = new Style();
        var border3 = new FrameworkElementFactory(typeof(Border));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text02));
        rectangle4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle4.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextBlack));
        rectangle4.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        rectangle4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border3.AppendChild(rectangle4);
        var controlTemplate2 = new ControlTemplate { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2075 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create169(FrameworkElementFactory grid4)
    {
        var contentPresenter9 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter9.SetValue(Grid.ColumnProperty, 1);
        contentPresenter9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4000));
        contentPresenter9.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        contentPresenter9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter9.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        contentPresenter9.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        grid4.AppendChild(contentPresenter9);
    }

    /// <summary>Adds more to an object of an earlier method (line 2171 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create173(FrameworkElementFactory grid4)
    {
        var contentPresenter12 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter12.SetValue(Grid.ColumnProperty, 1);
        contentPresenter12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4000));
        contentPresenter12.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        contentPresenter12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter12.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        contentPresenter12.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        grid4.AppendChild(contentPresenter12);
    }

    /// <summary>Adds more to an object of an earlier method (line 2267 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create177(FrameworkElementFactory grid4)
    {
        var contentPresenter12 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter12.SetValue(Grid.RowProperty, 1);
        contentPresenter12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,4,0,0"));
        contentPresenter12.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        contentPresenter12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        contentPresenter12.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        contentPresenter12.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        grid4.AppendChild(contentPresenter12);
    }

    /// <summary>Adds more to an object of an earlier method (line 2447 of the XAML).</summary>
    /// <param name="toggleButton5">The object to add to.</param>
    private static void Create184(FrameworkElementFactory toggleButton5)
    {
        toggleButton5.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        toggleButton5.SetValue(Control.FontFamilyProperty, new TemplateBindingExtension(Control.FontFamilyProperty));
        toggleButton5.SetValue(Control.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));
        toggleButton5.SetValue(Control.FontStyleProperty, new TemplateBindingExtension(Control.FontStyleProperty));
        toggleButton5.SetValue(Control.FontStretchProperty, new TemplateBindingExtension(Control.FontStretchProperty));
        toggleButton5.SetValue(Control.FontWeightProperty, new TemplateBindingExtension(Control.FontWeightProperty));
        toggleButton5.SetValue(Control.HorizontalContentAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        toggleButton5.SetValue(Control.VerticalContentAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 2467 of the XAML).</summary>
    /// <param name="dockPanel4">The object to add to.</param>
    private static void Create185(FrameworkElementFactory dockPanel4)
    {
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter), TextExpandSite);
        contentPresenter6.SetValue(DockPanel.DockProperty, Dock.Bottom);
        contentPresenter6.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        contentPresenter6.SetValue(UIElement.FocusableProperty, false);
        contentPresenter6.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter6.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        dockPanel4.AppendChild(contentPresenter6);
    }

    /// <summary>Creates top level resource 79 of the dictionary (line 2534 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create187()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 80 of the dictionary (line 2547 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create188()
    {
        var style1 = new Style();
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("13,0,1,1"));
        rectangle4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle4.SetResourceReference(Shape.StrokeProperty, SystemColors.HighlightTextBrushKey);
        rectangle4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("13,0,1,1"));
        rectangle5.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle5.SetResourceReference(Shape.StrokeProperty, SystemColors.WindowTextBrushKey);
        rectangle5.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text22));
        rectangle5.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle5);
        var controlTemplate2 = new ControlTemplate { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 81 of the dictionary (line 2567 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create189()
    {
        var style1 = new Style();
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1011));
        rectangle4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle4.SetResourceReference(Shape.StrokeProperty, SystemColors.HighlightTextBrushKey);
        rectangle4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1011));
        rectangle5.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle5.SetResourceReference(Shape.StrokeProperty, SystemColors.WindowTextBrushKey);
        rectangle5.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text22));
        rectangle5.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle5);
        var controlTemplate2 = new ControlTemplate { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 82 of the dictionary (line 2591 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create190()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#80000000"));
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 84 of the dictionary (line 2620 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static BorderGapMaskConverter Create192()
    {
        return new();
    }

    /// <summary>Adds more to an object of an earlier method (line 2673 of the XAML).</summary>
    /// <param name="border18">The object to add to.</param>
    private static void Create195(FrameworkElementFactory border18)
    {
        border18.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text32));
        var border19 = new FrameworkElementFactory(typeof(Border));
        border19.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border19.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextWhite));
        border19.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text2));
        border18.AppendChild(border19);
    }

    /// <summary>Adds more to an object of an earlier method (line 2683 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create196(FrameworkElementFactory grid3)
    {
        var border19 = new FrameworkElementFactory(typeof(Border), TextHeader);
        border19.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf("3,1,3,0"));
        border19.SetValue(Grid.RowProperty, 0);
        border19.SetValue(Grid.RowSpanProperty, Int2);
        border19.SetValue(Grid.ColumnProperty, 1);
        var contentPresenter20 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter20.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter20.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter20.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border19.AppendChild(contentPresenter20);
        grid3.AppendChild(border19);
        var contentPresenter21 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter21.SetValue(Grid.RowProperty, Int2);
        contentPresenter21.SetValue(Grid.ColumnProperty, 1);
        contentPresenter21.SetValue(Grid.ColumnSpanProperty, Int2);
        contentPresenter21.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter21.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid3.AppendChild(contentPresenter21);
    }

    /// <summary>Creates top level resource 86 of the dictionary (line 2709 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create197()
    {
        var style1 = new Style(typeof(GroupItem));
        var stackPanel3 = new FrameworkElementFactory(typeof(StackPanel));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_Header");
        stackPanel3.AppendChild(contentPresenter4);
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,0,0,0"));
        stackPanel3.AppendChild(itemsPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(GroupItem)) { VisualTree = stackPanel3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }
}
