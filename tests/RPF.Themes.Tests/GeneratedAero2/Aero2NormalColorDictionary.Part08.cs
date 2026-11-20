// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
extern alias aero2;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;
using ShapePath = System.Windows.Shapes.Path;

namespace RPF.Themes.Tests.GeneratedAero2;

/// <summary>Part 8 of the theme dictionary themes/aero2.normalcolor: static methods that create its resources.</summary>
internal sealed partial class Aero2NormalColorDictionary
{
    /// <summary>Creates the visual state groups of an instance of a template (line 1414 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create106()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualTransition3 = new VisualTransition { To = TextMouseOver, GeneratedDuration = ThemeBuildSupport.DurationOf(Text0001) };
        var visualTransition4 = new VisualTransition { To = TextPressed, GeneratedDuration = ThemeBuildSupport.DurationOf(Text0001) };
        var visualState5 = new VisualState { Name = TextNormal };
        var colorAnimation8 = new ColorAnimation { Duration = ThemeBuildSupport.DurationOf(Text0), To = ThemeBuildSupport.ColorOf("#FF448DCA") };
        colorAnimation8.SetValue(Storyboard.TargetNameProperty, TextBackground);
        colorAnimation8.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Border.BackgroundProperty, SolidColorBrush.ColorProperty));
        var splineColorKeyFrame10 = new SplineColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = ThemeBuildSupport.ColorOf("#7FFFFFFF") };
        ThemeBuildSupport.Freeze(splineColorKeyFrame10);
        var colorAnimationUsingKeyFrames9 = new ColorAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text0),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        colorAnimationUsingKeyFrames9.SetValue(Storyboard.TargetNameProperty, TextBackgroundGradient);
        colorAnimationUsingKeyFrames9.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).(1)[3].(2)", Border.BackgroundProperty, GradientBrush.GradientStopsProperty, GradientStop.ColorProperty));
        _ = colorAnimationUsingKeyFrames9.KeyFrames.Add(splineColorKeyFrame10);
        var splineColorKeyFrame12 = new SplineColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = ThemeBuildSupport.ColorOf("#CCFFFFFF") };
        ThemeBuildSupport.Freeze(splineColorKeyFrame12);
        var colorAnimationUsingKeyFrames11 = new ColorAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text0),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        colorAnimationUsingKeyFrames11.SetValue(Storyboard.TargetNameProperty, TextBackgroundGradient);
        colorAnimationUsingKeyFrames11.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).(1)[2].(2)", Border.BackgroundProperty, GradientBrush.GradientStopsProperty, GradientStop.ColorProperty));
        _ = colorAnimationUsingKeyFrames11.KeyFrames.Add(splineColorKeyFrame12);
        var colorAnimationUsingKeyFrames13 = Create107();
        var storyboard7 = new Storyboard();
        storyboard7.Children.Add(colorAnimation8);
        storyboard7.Children.Add(colorAnimationUsingKeyFrames9);
        storyboard7.Children.Add(colorAnimationUsingKeyFrames11);
        storyboard7.Children.Add(colorAnimationUsingKeyFrames13);
        var visualState6 = new VisualState { Name = TextMouseOver };
        visualState6.Storyboard = storyboard7;
        var visualState14 = Create108();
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

    /// <summary>Creates a part of a larger object (line 1431 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ColorAnimationUsingKeyFrames Create107()
    {
        var splineColorKeyFrame2 = new SplineColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = ThemeBuildSupport.ColorOf("#F2FFFFFF") };
        ThemeBuildSupport.Freeze(splineColorKeyFrame2);
        var colorAnimationUsingKeyFrames1 = new ColorAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text0),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        colorAnimationUsingKeyFrames1.SetValue(Storyboard.TargetNameProperty, TextBackgroundGradient);
        colorAnimationUsingKeyFrames1.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).(1)[1].(2)", Border.BackgroundProperty, GradientBrush.GradientStopsProperty, GradientStop.ColorProperty));
        _ = colorAnimationUsingKeyFrames1.KeyFrames.Add(splineColorKeyFrame2);
        return colorAnimationUsingKeyFrames1;
    }

    /// <summary>Creates a part of a larger object (line 1436 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualState Create108()
    {
        var splineColorKeyFrame4 = new SplineColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = ThemeBuildSupport.ColorOf("#FF448DCA") };
        ThemeBuildSupport.Freeze(splineColorKeyFrame4);
        var colorAnimationUsingKeyFrames3 = new ColorAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text0),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        colorAnimationUsingKeyFrames3.SetValue(Storyboard.TargetNameProperty, TextBackground);
        colorAnimationUsingKeyFrames3.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Border.BackgroundProperty, SolidColorBrush.ColorProperty));
        _ = colorAnimationUsingKeyFrames3.KeyFrames.Add(splineColorKeyFrame4);
        var splineDoubleKeyFrame6 = new SplineDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = 1.0 };
        ThemeBuildSupport.Freeze(splineDoubleKeyFrame6);
        var doubleAnimationUsingKeyFrames5 = new DoubleAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text0),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        doubleAnimationUsingKeyFrames5.SetValue(Storyboard.TargetNameProperty, "Highlight");
        doubleAnimationUsingKeyFrames5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text02, UIElement.OpacityProperty));
        _ = doubleAnimationUsingKeyFrames5.KeyFrames.Add(splineDoubleKeyFrame6);
        var splineColorKeyFrame8 = new SplineColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = ThemeBuildSupport.ColorOf("#EAFFFFFF") };
        ThemeBuildSupport.Freeze(splineColorKeyFrame8);
        var colorAnimationUsingKeyFrames7 = new ColorAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text0),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        colorAnimationUsingKeyFrames7.SetValue(Storyboard.TargetNameProperty, TextBackgroundGradient);
        colorAnimationUsingKeyFrames7.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).(1)[1].(2)", Border.BackgroundProperty, GradientBrush.GradientStopsProperty, GradientStop.ColorProperty));
        _ = colorAnimationUsingKeyFrames7.KeyFrames.Add(splineColorKeyFrame8);
        var colorAnimationUsingKeyFrames9 = Create109();
        var colorAnimationUsingKeyFrames10 = Create110();
        var colorAnimationUsingKeyFrames11 = Create111();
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

    /// <summary>Creates a part of a larger object (line 1447 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ColorAnimationUsingKeyFrames Create109()
    {
        var splineColorKeyFrame2 = new SplineColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = ThemeBuildSupport.ColorOf("#C6FFFFFF") };
        ThemeBuildSupport.Freeze(splineColorKeyFrame2);
        var colorAnimationUsingKeyFrames1 = new ColorAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text0),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        colorAnimationUsingKeyFrames1.SetValue(Storyboard.TargetNameProperty, TextBackgroundGradient);
        colorAnimationUsingKeyFrames1.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).(1)[2].(2)", Border.BackgroundProperty, GradientBrush.GradientStopsProperty, GradientStop.ColorProperty));
        _ = colorAnimationUsingKeyFrames1.KeyFrames.Add(splineColorKeyFrame2);
        return colorAnimationUsingKeyFrames1;
    }

    /// <summary>Creates a part of a larger object (line 1450 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ColorAnimationUsingKeyFrames Create110()
    {
        var splineColorKeyFrame2 = new SplineColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = ThemeBuildSupport.ColorOf("#6BFFFFFF") };
        ThemeBuildSupport.Freeze(splineColorKeyFrame2);
        var colorAnimationUsingKeyFrames1 = new ColorAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text0),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        colorAnimationUsingKeyFrames1.SetValue(Storyboard.TargetNameProperty, TextBackgroundGradient);
        colorAnimationUsingKeyFrames1.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).(1)[3].(2)", Border.BackgroundProperty, GradientBrush.GradientStopsProperty, GradientStop.ColorProperty));
        _ = colorAnimationUsingKeyFrames1.KeyFrames.Add(splineColorKeyFrame2);
        return colorAnimationUsingKeyFrames1;
    }

    /// <summary>Creates a part of a larger object (line 1453 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ColorAnimationUsingKeyFrames Create111()
    {
        var splineColorKeyFrame2 = new SplineColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = ThemeBuildSupport.ColorOf("#F4FFFFFF") };
        ThemeBuildSupport.Freeze(splineColorKeyFrame2);
        var colorAnimationUsingKeyFrames1 = new ColorAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text0),
            Duration = ThemeBuildSupport.DurationOf(Text000000001)
        };
        colorAnimationUsingKeyFrames1.SetValue(Storyboard.TargetNameProperty, TextBackgroundGradient);
        colorAnimationUsingKeyFrames1.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).(1)[0].(2)", Border.BackgroundProperty, GradientBrush.GradientStopsProperty, GradientStop.ColorProperty));
        _ = colorAnimationUsingKeyFrames1.KeyFrames.Add(splineColorKeyFrame2);
        return colorAnimationUsingKeyFrames1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1473 of the XAML).</summary>
    /// <param name="rowDefinition10">The object to add to.</param>
    private static void Create112(FrameworkElementFactory rowDefinition10)
    {
        rowDefinition10.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text19));
    }

    /// <summary>Adds more to an object of an earlier method (line 1474 of the XAML).</summary>
    /// <param name="rowDefinition11">The object to add to.</param>
    private static void Create113(FrameworkElementFactory rowDefinition11)
    {
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text19));
    }

    /// <summary>Adds more to an object of an earlier method (line 1476 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create114(FrameworkElementFactory grid3)
    {
        var border12 = new FrameworkElementFactory(typeof(Border), "Highlight");
        border12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text12));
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
        border13.SetValue(Border.BackgroundProperty, ThemeBuildSupport.Fresh(Create115));
        grid3.AppendChild(border13);
        var border14 = new FrameworkElementFactory(typeof(Border), TextBackgroundGradient);
        border14.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0100));
        border14.SetValue(Grid.ColumnSpanProperty, Int4);
        border14.SetValue(Grid.RowProperty, 1);
        border14.SetValue(Grid.RowSpanProperty, Int3);
        border14.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border14.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#BF000000"));
        Create116(border14);
        grid3.AppendChild(border14);
        Create118(grid3);
    }

    /// <summary>Creates a value of a template that an animation changes (line 1477 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create115()
    {
        return ThemeBuildSupport.Unfrozen(ThemeBuildSupport.BrushOf("#FF1F3B53"));
    }

    /// <summary>Adds more to an object of an earlier method (line 1478 of the XAML).</summary>
    /// <param name="border14">The object to add to.</param>
    private static void Create116(FrameworkElementFactory border14)
    {
        border14.SetValue(UIElement.OpacityProperty, 1.0);
        border14.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(".5"));
        border14.SetValue(Border.BackgroundProperty, ThemeBuildSupport.Fresh(Create117));
    }

    /// <summary>Creates a value of a template that an animation changes (line 1479 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create117()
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

    /// <summary>Adds more to an object of an earlier method (line 1488 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create118(FrameworkElementFactory grid3)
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
        path22.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text0505));
        Create119(path22);
        grid3.AppendChild(path22);
        Create120(grid3);
    }

    /// <summary>Adds more to an object of an earlier method (line 1502 of the XAML).</summary>
    /// <param name="path22">The object to add to.</param>
    private static void Create119(FrameworkElementFactory path22)
    {
        path22.SetValue(Grid.ColumnProperty, 0);
        path22.SetValue(Grid.RowProperty, 1);
        path22.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#FF2F2F2F"));
        path22.SetValue(Shape.StretchProperty, Stretch.Fill);
        path22.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM1142675884305077L1174902384));
        path22.SetValue(Grid.ColumnSpanProperty, Int4);
        path22.SetValue(Grid.RowSpanProperty, Int3);
    }

    /// <summary>Adds more to an object of an earlier method (line 1503 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create120(FrameworkElementFactory grid3)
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

    /// <summary>Adds more to an object of an earlier method (line 1527 of the XAML).</summary>
    /// <param name="grid9">The object to add to.</param>
    private static void Create121(FrameworkElementFactory grid9)
    {
        var grid14 = new FrameworkElementFactory(typeof(Grid), TextPART_DisabledVisual);
        grid14.SetValue(UIElement.OpacityProperty, 0.0);
        grid14.SetValue(UIElement.IsHitTestVisibleProperty, false);
        grid14.SetValue(Grid.RowProperty, 0);
        grid14.SetValue(Grid.ColumnProperty, 0);
        grid14.SetValue(Grid.ColumnSpanProperty, Int2);
        var columnDefinition15 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition15.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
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
        rectangle18.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,0,3,0"));
        grid14.AppendChild(rectangle18);
        Create122(grid14);
        grid9.AppendChild(grid14);
    }

    /// <summary>Adds more to an object of an earlier method (line 1538 of the XAML).</summary>
    /// <param name="grid14">The object to add to.</param>
    private static void Create122(FrameworkElementFactory grid14)
    {
        var popup19 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup19.SetBinding(Popup.PlacementTargetProperty, new Binding { ElementName = TextPART_TextBox });
        popup19.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup19.SetValue(Popup.StaysOpenProperty, false);
        popup19.SetValue(Popup.AllowsTransparencyProperty, true);
        grid14.AppendChild(popup19);
    }

    /// <summary>Adds more to an object of an earlier method (line 1548 of the XAML).</summary>
    /// <param name="controlTemplate7">The object to add to.</param>
    private static void Create123(ControlTemplate controlTemplate7)
    {
        var dataTrigger9 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = false };
        dataTrigger9.Setters.Add(
            new Setter(Control.ForegroundProperty, new Binding { Path = new(Control.ForegroundProperty), RelativeSource = RelativeSource.TemplatedParent }, TextPART_TextBox));
        controlTemplate7.Triggers.Add(dataTrigger9);
    }

    /// <summary>Creates top level resource 41 of the dictionary (line 1558 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create124()
    {
        var style1 = new Style(typeof(DatePickerTextBox));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.NameProperty,
                new Binding
                {
                    Path = new(Text02, AutomationProperties.NameProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DatePicker) },
                    Mode = BindingMode.OneWay
                }));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.LabeledByProperty,
                new Binding
                {
                    Path = new(Text02, AutomationProperties.LabeledByProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DatePicker) },
                    Mode = BindingMode.OneWay
                }));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.HelpTextProperty,
                new Binding
                {
                    Path = new(Text02, AutomationProperties.HelpTextProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DatePicker) },
                    Mode = BindingMode.OneWay
                }));
        Create125(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1575 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create125(Style style1)
    {
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create126));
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
        border6.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.Fresh(Create128));
        grid5.AppendChild(border6);
        var border7 = new FrameworkElementFactory(typeof(Border), "watermark_decorator");
        border7.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border7.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.Fresh(Create128));
        var contentControl8 = new FrameworkElementFactory(typeof(ContentControl), "PART_Watermark");
        contentControl8.SetValue(UIElement.OpacityProperty, 0.0);
        contentControl8.SetValue(UIElement.FocusableProperty, false);
        contentControl8.SetValue(UIElement.IsHitTestVisibleProperty, false);
        contentControl8.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2));
        border7.AppendChild(contentControl8);
        grid5.AppendChild(border7);
        Create130(grid5);
        border4.AppendChild(grid5);
        grid3.AppendChild(border4);
        var controlTemplate2 = new ControlTemplate(typeof(DatePickerTextBox)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 1586 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create126()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualTransition3 = new VisualTransition { To = TextMouseOver, GeneratedDuration = ThemeBuildSupport.DurationOf(Text0001) };
        var visualState4 = new VisualState { Name = TextNormal };
        var colorAnimation7 = new ColorAnimation { To = ThemeBuildSupport.ColorOf("#FF99C1E2"), Duration = ThemeBuildSupport.DurationOf(Text0) };
        colorAnimation7.SetValue(Storyboard.TargetNameProperty, TextContentElement);
        colorAnimation7.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Border.BorderBrushProperty, SolidColorBrush.ColorProperty));
        var colorAnimation8 = new ColorAnimation { To = ThemeBuildSupport.ColorOf("#FF99C1E2"), Duration = ThemeBuildSupport.DurationOf(Text0) };
        colorAnimation8.SetValue(Storyboard.TargetNameProperty, "watermark_decorator");
        colorAnimation8.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Border.BorderBrushProperty, SolidColorBrush.ColorProperty));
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
        var visualTransition10 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualState11 = new VisualState { Name = "Unwatermarked" };
        var doubleAnimation14 = new DoubleAnimation { To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation14.SetValue(Storyboard.TargetNameProperty, TextContentElement);
        doubleAnimation14.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var doubleAnimation15 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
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
        var visualStateGroup16 = Create127();
        return [visualStateGroup1, visualStateGroup9, visualStateGroup16];
    }

    /// <summary>Creates a part of a larger object (line 1612 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create127()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualState3 = new VisualState { Name = "Unfocused" };
        var doubleAnimation6 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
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

    /// <summary>Creates a value of a template that an animation changes (line 1638 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create128()
    {
        return new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF) };
    }

    /// <summary>Adds more to an object of an earlier method (line 1652 of the XAML).</summary>
    /// <param name="grid5">The object to add to.</param>
    private static void Create130(FrameworkElementFactory grid5)
    {
        var scrollViewer9 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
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

    /// <summary>Creates top level resource 42 of the dictionary (line 1666 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create131()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFF333333) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 43 of the dictionary (line 1667 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create132()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 45 of the dictionary (line 1669 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create134()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF5593FF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 46 of the dictionary (line 1670 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create135()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFF3F9FF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 48 of the dictionary (line 1672 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create137()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF3C77DD") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 49 of the dictionary (line 1673 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create138()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFD9ECFF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 51 of the dictionary (line 1675 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create140()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFBCBCBC") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 52 of the dictionary (line 1676 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create141()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFE6E6E6") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 53 of the dictionary (line 1677 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create142()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF707070") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 54 of the dictionary (line 1683 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create143()
    {
        var style1 = new Style();
        var border3 = new FrameworkElementFactory(typeof(Border));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        rectangle4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle4.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextBlack));
        rectangle4.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text122));
        rectangle4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border3.AppendChild(rectangle4);
        var controlTemplate2 = new ControlTemplate { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1726 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create145(FrameworkElementFactory grid4)
    {
        var contentPresenter9 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter9.SetValue(Grid.ColumnProperty, 1);
        contentPresenter9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("4,0,0,0"));
        contentPresenter9.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        contentPresenter9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter9.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        contentPresenter9.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        grid4.AppendChild(contentPresenter9);
    }

    /// <summary>Adds more to an object of an earlier method (line 1822 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create149(FrameworkElementFactory grid4)
    {
        var contentPresenter12 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter12.SetValue(Grid.ColumnProperty, 1);
        contentPresenter12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("4,0,0,0"));
        contentPresenter12.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        contentPresenter12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter12.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        contentPresenter12.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        grid4.AppendChild(contentPresenter12);
    }

    /// <summary>Adds more to an object of an earlier method (line 1918 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create153(FrameworkElementFactory grid4)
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

    /// <summary>Adds more to an object of an earlier method (line 2098 of the XAML).</summary>
    /// <param name="toggleButton5">The object to add to.</param>
    private static void Create160(FrameworkElementFactory toggleButton5)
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

    /// <summary>Adds more to an object of an earlier method (line 2118 of the XAML).</summary>
    /// <param name="dockPanel4">The object to add to.</param>
    private static void Create161(FrameworkElementFactory dockPanel4)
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

    /// <summary>Creates top level resource 60 of the dictionary (line 2185 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create163()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text122));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 61 of the dictionary (line 2198 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create164()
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
        rectangle5.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text222));
        rectangle5.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle5);
        var controlTemplate2 = new ControlTemplate { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 62 of the dictionary (line 2218 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create165()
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
        rectangle5.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text222));
        rectangle5.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle5);
        var controlTemplate2 = new ControlTemplate { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 63 of the dictionary (line 2240 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create166()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text122));
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 64 of the dictionary (line 2250 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create167()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("14,0,0,0"));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text122));
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 65 of the dictionary (line 2264 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create168()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#80000000"));
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 67 of the dictionary (line 2293 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static BorderGapMaskConverter Create170()
    {
        return new();
    }

    /// <summary>Adds more to an object of an earlier method (line 2346 of the XAML).</summary>
    /// <param name="border18">The object to add to.</param>
    private static void Create173(FrameworkElementFactory border18)
    {
        border18.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text3));
        var border19 = new FrameworkElementFactory(typeof(Border));
        border19.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border19.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextWhite));
        border19.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text2));
        border18.AppendChild(border19);
    }

    /// <summary>Adds more to an object of an earlier method (line 2356 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create174(FrameworkElementFactory grid3)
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

    /// <summary>Creates top level resource 69 of the dictionary (line 2382 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create175()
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

    /// <summary>Creates top level resource 70 of the dictionary (line 2400 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create176()
    {
        var style1 = new Style(typeof(HeaderedContentControl));
        var stackPanel3 = new FrameworkElementFactory(typeof(StackPanel));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        stackPanel3.AppendChild(contentPresenter4);
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        stackPanel3.AppendChild(contentPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(HeaderedContentControl)) { VisualTree = stackPanel3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 71 of the dictionary (line 2417 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create177()
    {
        var style1 = new Style(typeof(Hyperlink));
        style1.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HotTrackBrushKey)));
        style1.Setters.Add(new Setter(Inline.TextDecorationsProperty, TextDecorations.Underline));
        var multiDataTrigger2 = new MultiDataTrigger();
        multiDataTrigger2.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = false });
        multiDataTrigger2.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ContentElement.IsMouseOverProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger2.Setters.Add(new Setter(TextElement.ForegroundProperty, ThemeBuildSupport.BrushOf("Red")));
        style1.Triggers.Add(multiDataTrigger2);
        var trigger3 = new Trigger { Property = ContentElement.IsEnabledProperty, Value = false };
        trigger3.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        style1.Triggers.Add(trigger3);
        var trigger4 = new Trigger { Property = ContentElement.IsEnabledProperty, Value = true };
        trigger4.Setters.Add(new Setter(FrameworkContentElement.CursorProperty, Cursors.Hand));
        style1.Triggers.Add(trigger4);
        return style1;
    }

    /// <summary>Creates top level resource 72 of the dictionary (line 2455 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create178()
    {
        var style1 = new Style(typeof(ItemsControl));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var itemsPresenter4 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(itemsPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ItemsControl)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 73 of the dictionary (line 2476 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create179()
    {
        var style1 = new Style(typeof(Label));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text5)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Top));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(Label)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 74 of the dictionary (line 2513 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create180()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#828790") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 76 of the dictionary (line 2518 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create182()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFABADB3") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 78 of the dictionary (line 2520 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create184()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF7EB4EA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 80 of the dictionary (line 2522 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create186()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFD9D9D9") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2554 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create188(ControlTemplate controlTemplate2)
    {
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger7.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate2.Triggers.Add(multiTrigger7);
    }
}
