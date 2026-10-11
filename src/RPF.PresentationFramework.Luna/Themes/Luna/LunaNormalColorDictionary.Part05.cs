// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Luna/Themes/Luna.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 5 of the theme dictionary themes/luna.normalcolor: static methods that create its resources.</summary>
internal sealed partial class LunaNormalColorDictionary
{
    /// <summary>Creates top level resource 1 of the dictionary (line 26 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create1()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 2 of the dictionary (line 45 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create2()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFF0F0EA"), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text051), StartPoint = ThemeBuildSupport.PointOf(Text050) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 3 of the dictionary (line 56 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create3()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF003C74") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 102 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create5(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 8 of the dictionary (line 152 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create9()
    {
        var style1 = new Style(typeof(Calendar));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextFF333333)));
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFE4EAF0"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFECF0F4"), Offset = Double0_16 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFFCFCFD"), Offset = Double0_16 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var linearGradientBrush2 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text050), EndPoint = ThemeBuildSupport.PointOf(Text051) };
        linearGradientBrush2.GradientStops.Add(gradientStop3);
        linearGradientBrush2.GradientStops.Add(gradientStop4);
        linearGradientBrush2.GradientStops.Add(gradientStop5);
        linearGradientBrush2.GradientStops.Add(gradientStop6);
        ThemeBuildSupport.Freeze(linearGradientBrush2);
        style1.Setters.Add(new Setter(Control.BackgroundProperty, linearGradientBrush2));
        var gradientStop8 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFA3AEB9"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop8);
        var gradientStop9 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF8399A9"), Offset = Double0_375 };
        ThemeBuildSupport.Freeze(gradientStop9);
        var gradientStop10 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF718597"), Offset = Double0_375 };
        ThemeBuildSupport.Freeze(gradientStop10);
        var gradientStop11 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF617584"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop11);
        var linearGradientBrush7 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text051), StartPoint = ThemeBuildSupport.PointOf(Text050) };
        linearGradientBrush7.GradientStops.Add(gradientStop8);
        linearGradientBrush7.GradientStops.Add(gradientStop9);
        linearGradientBrush7.GradientStops.Add(gradientStop10);
        linearGradientBrush7.GradientStops.Add(gradientStop11);
        ThemeBuildSupport.Freeze(linearGradientBrush7);
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, linearGradientBrush7));
        Create10(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 174 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create10(Style style1)
    {
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var stackPanel13 = new FrameworkElementFactory(typeof(StackPanel), TextPART_Root);
        stackPanel13.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        var calendarItem14 = new FrameworkElementFactory(typeof(CalendarItem), "PART_CalendarItem");
        calendarItem14.SetValue(FrameworkElement.StyleProperty, new TemplateBindingExtension(Calendar.CalendarItemStyleProperty));
        calendarItem14.SetValue(Control.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        calendarItem14.SetValue(Control.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        calendarItem14.SetValue(Control.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        stackPanel13.AppendChild(calendarItem14);
        var controlTemplate12 = new ControlTemplate(typeof(Calendar)) { VisualTree = stackPanel13 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate12));
    }

    /// <summary>Creates top level resource 9 of the dictionary (line 193 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create11()
    {
        var style1 = new Style(typeof(CalendarItem));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,3,0,3")));
        var grid3 = new FrameworkElementFactory(typeof(Grid), TextPART_Root);
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create12));
        var border4 = new FrameworkElementFactory(typeof(Border));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text1));
        var border5 = new FrameworkElementFactory(typeof(Border));
        border5.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text1));
        border5.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextFFFFFFFF));
        border5.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2));
        var grid6 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(rowDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition8.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text31));
        grid6.AppendChild(rowDefinition8);
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(columnDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(columnDefinition10);
        var columnDefinition11 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition11.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(columnDefinition11);
        Create13(grid6);
        border5.AppendChild(grid6);
        border4.AppendChild(border5);
        grid3.AppendChild(border4);
        Create32(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(CalendarItem)) { VisualTree = grid3 };
        controlTemplate2.Resources.Add(CalendarItem.DayTitleTemplateResourceKey, Create34());
        Create35(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 217 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create12()
    {
        var visualState2 = new VisualState { Name = TextNormal };
        var doubleAnimation5 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation5.SetValue(Storyboard.TargetNameProperty, TextPART_DisabledVisual);
        doubleAnimation5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard4 = new Storyboard();
        storyboard4.Children.Add(doubleAnimation5);
        var visualState3 = new VisualState { Name = TextDisabled };
        visualState3.Storyboard = storyboard4;
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.States.Add(visualState2);
        _ = visualStateGroup1.States.Add(visualState3);
        return [visualStateGroup1];
    }

    /// <summary>Adds more to an object of an earlier method (line 244 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create13(FrameworkElementFactory grid6)
    {
        var button12 = new FrameworkElementFactory(typeof(Button), "PART_PreviousButton");
        button12.SetValue(Grid.RowProperty, 0);
        button12.SetValue(Grid.ColumnProperty, 0);
        button12.SetValue(Control.TemplateProperty, Create14());
        button12.SetValue(FrameworkElement.HeightProperty, Double20);
        button12.SetValue(FrameworkElement.WidthProperty, Double28);
        button12.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        button12.SetValue(UIElement.FocusableProperty, false);
        grid6.AppendChild(button12);
        var button13 = new FrameworkElementFactory(typeof(Button), "PART_HeaderButton");
        button13.SetValue(Grid.RowProperty, 0);
        button13.SetValue(Grid.ColumnProperty, 1);
        button13.SetValue(Control.TemplateProperty, Create17());
        button13.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        button13.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        button13.SetValue(Control.FontWeightProperty, FontWeights.Bold);
        button13.SetValue(Control.FontSizeProperty, Double10_5);
        button13.SetValue(UIElement.FocusableProperty, false);
        grid6.AppendChild(button13);
        var button14 = new FrameworkElementFactory(typeof(Button), "PART_NextButton");
        button14.SetValue(Grid.RowProperty, 0);
        button14.SetValue(Grid.ColumnProperty, Int2);
        button14.SetValue(FrameworkElement.HeightProperty, Double20);
        button14.SetValue(FrameworkElement.WidthProperty, Double28);
        button14.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        button14.SetValue(Control.TemplateProperty, Create20());
        button14.SetValue(UIElement.FocusableProperty, false);
        grid6.AppendChild(button14);
        Create23(grid6);
    }

    /// <summary>Creates a resource of a local dictionary (line 246 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create14()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.CursorProperty, Cursors.Hand);
        grid2.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create15));
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#11E5EBF1"));
        rectangle3.SetValue(Shape.StretchProperty, Stretch.Fill);
        rectangle3.SetValue(UIElement.OpacityProperty, 1.0);
        grid2.AppendChild(rectangle3);
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextPath);
        path5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("14,-6,0,0"));
        path5.SetValue(FrameworkElement.HeightProperty, Double10);
        path5.SetValue(FrameworkElement.WidthProperty, Double6);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        path5.SetValue(Shape.StretchProperty, Stretch.Fill);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M288.75,232.25 L288.75,240.625 L283,236.625 z"));
        path5.SetValue(Shape.FillProperty, ThemeBuildSupport.Fresh(Create16));
        grid4.AppendChild(path5);
        grid2.AppendChild(grid4);
        return new(typeof(Button)) { VisualTree = grid2 };
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 248 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create15()
    {
        var visualState2 = new VisualState { Name = TextNormal };
        var colorAnimation5 = new ColorAnimation { To = ThemeBuildSupport.ColorOf("#FF73A9D8"), Duration = ThemeBuildSupport.DurationOf(Text02) };
        colorAnimation5.SetValue(Storyboard.TargetNameProperty, TextPath);
        colorAnimation5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Shape.FillProperty, SolidColorBrush.ColorProperty));
        var storyboard4 = new Storyboard();
        storyboard4.Children.Add(colorAnimation5);
        var visualState3 = new VisualState { Name = TextMouseOver };
        visualState3.Storyboard = storyboard4;
        var doubleAnimation8 = new DoubleAnimation { To = Double0_5, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation8.SetValue(Storyboard.TargetNameProperty, TextPath);
        doubleAnimation8.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Shape.FillProperty, Brush.OpacityProperty));
        var storyboard7 = new Storyboard();
        storyboard7.Children.Add(doubleAnimation8);
        var visualState6 = new VisualState { Name = TextDisabled };
        visualState6.Storyboard = storyboard7;
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.States.Add(visualState2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState6);
        return [visualStateGroup1];
    }

    /// <summary>Creates a value of a template that an animation changes (line 266 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create16()
    {
        return new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFF333333) };
    }

    /// <summary>Creates a resource of a local dictionary (line 308 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create17()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.CursorProperty, Cursors.Hand);
        grid2.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create18));
        var contentPresenter3 = new FrameworkElementFactory(typeof(ContentPresenter), TextButtonContent);
        contentPresenter3.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        contentPresenter3.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        contentPresenter3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,4,1,9"));
        contentPresenter3.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter3.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter3.SetValue(TextElement.ForegroundProperty, ThemeBuildSupport.Fresh(Create16));
        grid2.AppendChild(contentPresenter3);
        return new(typeof(Button)) { VisualTree = grid2 };
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 310 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create18()
    {
        var visualState2 = new VisualState { Name = TextNormal };
        var colorAnimation5 = new ColorAnimation { To = ThemeBuildSupport.ColorOf("#FF73A9D8"), Duration = ThemeBuildSupport.DurationOf(Text02) };
        colorAnimation5.SetValue(Storyboard.TargetNameProperty, TextButtonContent);
        colorAnimation5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, TextElement.ForegroundProperty, SolidColorBrush.ColorProperty));
        var storyboard4 = new Storyboard();
        storyboard4.Children.Add(colorAnimation5);
        var visualState3 = new VisualState { Name = TextMouseOver };
        visualState3.Storyboard = storyboard4;
        var doubleAnimation8 = new DoubleAnimation { To = Double0_5, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation8.SetValue(Storyboard.TargetNameProperty, TextButtonContent);
        doubleAnimation8.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard7 = new Storyboard();
        storyboard7.Children.Add(doubleAnimation8);
        var visualState6 = new VisualState { Name = TextDisabled };
        visualState6.Storyboard = storyboard7;
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.States.Add(visualState2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState6);
        return [visualStateGroup1];
    }

    /// <summary>Creates a resource of a local dictionary (line 277 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create20()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.CursorProperty, Cursors.Hand);
        grid2.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create15));
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#11E5EBF1"));
        rectangle3.SetValue(Shape.StretchProperty, Stretch.Fill);
        rectangle3.SetValue(UIElement.OpacityProperty, 1.0);
        grid2.AppendChild(rectangle3);
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextPath);
        path5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,-6,14,0"));
        path5.SetValue(FrameworkElement.HeightProperty, Double10);
        path5.SetValue(FrameworkElement.WidthProperty, Double6);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        path5.SetValue(Shape.StretchProperty, Stretch.Fill);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M282.875,231.875 L282.875,240.375 L288.625,236 z"));
        path5.SetValue(Shape.FillProperty, ThemeBuildSupport.Fresh(Create16));
        grid4.AppendChild(path5);
        grid2.AppendChild(grid4);
        return new(typeof(Button)) { VisualTree = grid2 };
    }

    /// <summary>Adds more to an object of an earlier method (line 373 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create23(FrameworkElementFactory grid6)
    {
        var grid15 = new FrameworkElementFactory(typeof(Grid), TextPART_MonthView);
        grid15.SetValue(Grid.RowProperty, 1);
        grid15.SetValue(Grid.ColumnSpanProperty, Int3);
        grid15.SetValue(UIElement.VisibilityProperty, Visibility.Visible);
        grid15.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("6,-1,6,6"));
        grid15.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        var rowDefinition16 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition16.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid15.AppendChild(rowDefinition16);
        var rowDefinition17 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition17.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid15.AppendChild(rowDefinition17);
        var rowDefinition18 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition18.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid15.AppendChild(rowDefinition18);
        var rowDefinition19 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition19.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid15.AppendChild(rowDefinition19);
        var rowDefinition20 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition20.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid15.AppendChild(rowDefinition20);
        var rowDefinition21 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition21.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid15.AppendChild(rowDefinition21);
        var rowDefinition22 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition22.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid15.AppendChild(rowDefinition22);
        var columnDefinition23 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create24(columnDefinition23);
        grid15.AppendChild(columnDefinition23);
        var columnDefinition24 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create25(columnDefinition24);
        grid15.AppendChild(columnDefinition24);
        var columnDefinition25 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create26(columnDefinition25);
        grid15.AppendChild(columnDefinition25);
        var columnDefinition26 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create27(columnDefinition26);
        grid15.AppendChild(columnDefinition26);
        var columnDefinition27 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create28(columnDefinition27);
        grid15.AppendChild(columnDefinition27);
        var columnDefinition28 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create29(columnDefinition28);
        grid15.AppendChild(columnDefinition28);
        var columnDefinition29 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create30(columnDefinition29);
        grid15.AppendChild(columnDefinition29);
        grid6.AppendChild(grid15);
        Create31(grid6);
    }

    /// <summary>Adds more to an object of an earlier method (line 384 of the XAML).</summary>
    /// <param name="columnDefinition23">The object to add to.</param>
    private static void Create24(FrameworkElementFactory columnDefinition23)
    {
        columnDefinition23.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 385 of the XAML).</summary>
    /// <param name="columnDefinition24">The object to add to.</param>
    private static void Create25(FrameworkElementFactory columnDefinition24)
    {
        columnDefinition24.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 386 of the XAML).</summary>
    /// <param name="columnDefinition25">The object to add to.</param>
    private static void Create26(FrameworkElementFactory columnDefinition25)
    {
        columnDefinition25.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 387 of the XAML).</summary>
    /// <param name="columnDefinition26">The object to add to.</param>
    private static void Create27(FrameworkElementFactory columnDefinition26)
    {
        columnDefinition26.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 388 of the XAML).</summary>
    /// <param name="columnDefinition27">The object to add to.</param>
    private static void Create28(FrameworkElementFactory columnDefinition27)
    {
        columnDefinition27.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 389 of the XAML).</summary>
    /// <param name="columnDefinition28">The object to add to.</param>
    private static void Create29(FrameworkElementFactory columnDefinition28)
    {
        columnDefinition28.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 390 of the XAML).</summary>
    /// <param name="columnDefinition29">The object to add to.</param>
    private static void Create30(FrameworkElementFactory columnDefinition29)
    {
        columnDefinition29.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 396 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create31(FrameworkElementFactory grid6)
    {
        var grid30 = new FrameworkElementFactory(typeof(Grid), TextPART_YearView);
        grid30.SetValue(Grid.RowProperty, 1);
        grid30.SetValue(Grid.ColumnSpanProperty, Int3);
        grid30.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        grid30.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("6,-3,7,6"));
        grid30.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        var rowDefinition31 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition31.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid30.AppendChild(rowDefinition31);
        var rowDefinition32 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition32.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid30.AppendChild(rowDefinition32);
        var rowDefinition33 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition33.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid30.AppendChild(rowDefinition33);
        var columnDefinition34 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition34.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid30.AppendChild(columnDefinition34);
        var columnDefinition35 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition35.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid30.AppendChild(columnDefinition35);
        var columnDefinition36 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition36.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid30.AppendChild(columnDefinition36);
        var columnDefinition37 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition37.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid30.AppendChild(columnDefinition37);
        grid6.AppendChild(grid30);
    }

    /// <summary>Adds more to an object of an earlier method (line 413 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create32(FrameworkElementFactory grid3)
    {
        var rectangle12 = new FrameworkElementFactory(typeof(Rectangle), TextPART_DisabledVisual);
        rectangle12.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle12.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        rectangle12.SetValue(Shape.StretchProperty, Stretch.Fill);
        rectangle12.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle12.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle12.SetValue(Rectangle.RadiusYProperty, Double2);
        rectangle12.SetValue(Shape.StrokeProperty, Create33());
        rectangle12.SetValue(Shape.FillProperty, Create33());
        grid3.AppendChild(rectangle12);
    }

    /// <summary>Creates a resource of a local dictionary (line 215 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create33()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextA5FFFFFF) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates a resource of a local dictionary (line 200 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create34()
    {
        var textBlock2 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock2.SetValue(TextBlock.FontWeightProperty, FontWeights.Bold);
        textBlock2.SetValue(TextBlock.FontFamilyProperty, ThemeBuildSupport.FontFamilyOf("Verdana"));
        textBlock2.SetValue(TextBlock.FontSizeProperty, Double9_5);
        textBlock2.SetValue(TextBlock.ForegroundProperty, ThemeBuildSupport.BrushOf(TextFF333333));
        textBlock2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        textBlock2.SetBinding(TextBlock.TextProperty, new Binding());
        textBlock2.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,6,0,6"));
        textBlock2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        return new() { VisualTree = textBlock2 };
    }

    /// <summary>Adds more to an object of an earlier method (line 416 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create35(ControlTemplate controlTemplate2)
    {
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_DisabledVisual));
        controlTemplate2.Triggers.Add(trigger12);
        var dataTrigger13 = new DataTrigger
        {
            Binding = new Binding { Path = new(Calendar.DisplayModeProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Calendar) } },
            Value = CalendarMode.Year
        };
        dataTrigger13.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Hidden, TextPART_MonthView));
        dataTrigger13.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_YearView));
        controlTemplate2.Triggers.Add(dataTrigger13);
        var dataTrigger14 = new DataTrigger
        {
            Binding = new Binding { Path = new(Calendar.DisplayModeProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Calendar) } },
            Value = CalendarMode.Decade
        };
        dataTrigger14.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Hidden, TextPART_MonthView));
        dataTrigger14.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_YearView));
        controlTemplate2.Triggers.Add(dataTrigger14);
    }

    /// <summary>Creates top level resource 10 of the dictionary (line 448 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create36()
    {
        var style1 = new Style(typeof(CalendarDayButton));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double5));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double5));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, Double10));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create37));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), "TodayBackground");
        rectangle4.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle4.SetValue(Rectangle.RadiusYProperty, 1.0);
        rectangle4.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle4.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#FFAAAAAA"));
        grid3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextSelectedBackground);
        rectangle5.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle5.SetValue(Rectangle.RadiusYProperty, 1.0);
        rectangle5.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle5.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFBADDE9));
        grid3.AppendChild(rectangle5);
        var border6 = new FrameworkElementFactory(typeof(Border));
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        grid3.AppendChild(border6);
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), TextHighlightBackground);
        rectangle7.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle7.SetValue(Rectangle.RadiusYProperty, 1.0);
        Create43(rectangle7);
        grid3.AppendChild(rectangle7);
        Create44(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(CalendarDayButton)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 458 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create37()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0001) };
        var visualState3 = new VisualState { Name = TextNormal };
        var doubleAnimation6 = new DoubleAnimation { To = Double0_5, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, TextHighlightBackground);
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        var visualState4 = new VisualState { Name = TextMouseOver };
        visualState4.Storyboard = storyboard5;
        var doubleAnimation9 = new DoubleAnimation { To = Double0_5, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation9.SetValue(Storyboard.TargetNameProperty, TextHighlightBackground);
        doubleAnimation9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard8 = new Storyboard();
        storyboard8.Children.Add(doubleAnimation9);
        var visualState7 = new VisualState { Name = TextPressed };
        visualState7.Storyboard = storyboard8;
        var doubleAnimation12 = new DoubleAnimation { To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation12.SetValue(Storyboard.TargetNameProperty, TextHighlightBackground);
        doubleAnimation12.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var doubleAnimation13 = new DoubleAnimation { To = Double0_35, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation13.SetValue(Storyboard.TargetNameProperty, TextNormalText);
        doubleAnimation13.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard11 = new Storyboard();
        storyboard11.Children.Add(doubleAnimation12);
        storyboard11.Children.Add(doubleAnimation13);
        var visualState10 = new VisualState { Name = TextDisabled };
        visualState10.Storyboard = storyboard11;
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        _ = visualStateGroup1.States.Add(visualState7);
        _ = visualStateGroup1.States.Add(visualState10);
        var visualStateGroup14 = Create38();
        var visualStateGroup15 = Create39();
        var visualStateGroup16 = Create40();
        var visualStateGroup17 = Create41();
        var visualStateGroup18 = Create42();
        return [visualStateGroup1, visualStateGroup14, visualStateGroup15, visualStateGroup16, visualStateGroup17, visualStateGroup18];
    }

    /// <summary>Creates a part of a larger object (line 481 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create38()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text02) };
        var visualState3 = new VisualState { Name = "Unselected" };
        var doubleAnimation6 = new DoubleAnimation { To = Double0_75, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, TextSelectedBackground);
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        var visualState4 = new VisualState { Name = "Selected" };
        visualState4.Storyboard = storyboard5;
        var visualStateGroup1 = new VisualStateGroup { Name = "SelectionStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        return visualStateGroup1;
    }

    /// <summary>Creates a part of a larger object (line 492 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create39()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text02) };
        var discreteObjectKeyFrame6 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text02), Value = Visibility.Visible };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame6);
        var objectAnimationUsingKeyFrames5 = new ObjectAnimationUsingKeyFrames { Duration = ThemeBuildSupport.DurationOf(Text02) };
        objectAnimationUsingKeyFrames5.SetValue(Storyboard.TargetNameProperty, TextDayButtonFocusVisual);
        objectAnimationUsingKeyFrames5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames5.KeyFrames.Add(discreteObjectKeyFrame6);
        var storyboard4 = new Storyboard();
        storyboard4.Children.Add(objectAnimationUsingKeyFrames5);
        var visualState3 = new VisualState { Name = "CalendarButtonFocused" };
        visualState3.Storyboard = storyboard4;
        var discreteObjectKeyFrame10 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text02), Value = Visibility.Collapsed };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame10);
        var objectAnimationUsingKeyFrames9 = new ObjectAnimationUsingKeyFrames { Duration = ThemeBuildSupport.DurationOf(Text02) };
        objectAnimationUsingKeyFrames9.SetValue(Storyboard.TargetNameProperty, TextDayButtonFocusVisual);
        objectAnimationUsingKeyFrames9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames9.KeyFrames.Add(discreteObjectKeyFrame10);
        var storyboard8 = new Storyboard();
        storyboard8.Children.Add(objectAnimationUsingKeyFrames9);
        var visualState7 = new VisualState { Name = "CalendarButtonUnfocused" };
        visualState7.Storyboard = storyboard8;
        var visualStateGroup1 = new VisualStateGroup { Name = "CalendarButtonFocusStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState7);
        return visualStateGroup1;
    }

    /// <summary>Creates a part of a larger object (line 519 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create40()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text02) };
        var visualState3 = new VisualState { Name = "Active" };
        var colorAnimation6 = new ColorAnimation { Duration = ThemeBuildSupport.DurationOf(Text02), To = ThemeBuildSupport.ColorOf("#FF777777") };
        colorAnimation6.SetValue(Storyboard.TargetNameProperty, TextNormalText);
        colorAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, TextElement.ForegroundProperty, SolidColorBrush.ColorProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(colorAnimation6);
        var visualState4 = new VisualState { Name = "Inactive" };
        visualState4.Storyboard = storyboard5;
        var visualStateGroup1 = new VisualStateGroup { Name = "ActiveStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        return visualStateGroup1;
    }

    /// <summary>Creates a part of a larger object (line 530 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create41()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text02) };
        var visualState3 = new VisualState { Name = "RegularDay" };
        var doubleAnimation6 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, "TodayBackground");
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var colorAnimation7 = new ColorAnimation { Duration = ThemeBuildSupport.DurationOf(Text02), To = ThemeBuildSupport.ColorOf(TextFFFFFFFF) };
        colorAnimation7.SetValue(Storyboard.TargetNameProperty, TextNormalText);
        colorAnimation7.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, TextElement.ForegroundProperty, SolidColorBrush.ColorProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        storyboard5.Children.Add(colorAnimation7);
        var visualState4 = new VisualState { Name = "Today" };
        visualState4.Storyboard = storyboard5;
        var visualStateGroup1 = new VisualStateGroup { Name = "DayStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        return visualStateGroup1;
    }

    /// <summary>Creates a part of a larger object (line 542 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create42()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text02) };
        var visualState3 = new VisualState { Name = "NormalDay" };
        var doubleAnimation6 = new DoubleAnimation { Duration = ThemeBuildSupport.DurationOf(Text02), To = Double0_2 };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, "Blackout");
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        var visualState4 = new VisualState { Name = "BlackoutDay" };
        visualState4.Storyboard = storyboard5;
        var visualStateGroup1 = new VisualStateGroup { Name = "BlackoutDayStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        return visualStateGroup1;
    }

    /// <summary>Adds more to an object of an earlier method (line 557 of the XAML).</summary>
    /// <param name="rectangle7">The object to add to.</param>
    private static void Create43(FrameworkElementFactory rectangle7)
    {
        rectangle7.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle7.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFBADDE9));
    }

    /// <summary>Adds more to an object of an earlier method (line 558 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create44(FrameworkElementFactory grid3)
    {
        var contentPresenter8 = new FrameworkElementFactory(typeof(ContentPresenter), TextNormalText);
        contentPresenter8.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter8.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,1,5,1"));
        contentPresenter8.SetValue(TextElement.ForegroundProperty, ThemeBuildSupport.Fresh(Create16));
        grid3.AppendChild(contentPresenter8);
        var path9 = new FrameworkElementFactory(typeof(ShapePath), "Blackout");
        path9.SetValue(UIElement.OpacityProperty, 0.0);
        path9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3));
        path9.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        path9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        path9.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf("0.5,0.5"));
        path9.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#FF000000"));
        path9.SetValue(Shape.StretchProperty, Stretch.Fill);
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM8177246111029181L1043310511));
        grid3.AppendChild(path9);
        var rectangle10 = new FrameworkElementFactory(typeof(Rectangle), TextDayButtonFocusVisual);
        rectangle10.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        rectangle10.SetValue(UIElement.IsHitTestVisibleProperty, false);
        rectangle10.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle10.SetValue(Rectangle.RadiusYProperty, 1.0);
        rectangle10.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFF45D6FA));
        grid3.AppendChild(rectangle10);
    }

    /// <summary>Creates top level resource 11 of the dictionary (line 576 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create46()
    {
        var style1 = new Style(typeof(CalendarButton));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextFFBADDE9)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double40));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double42));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, Double10));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create47));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextSelectedBackground);
        rectangle4.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle4.SetValue(Rectangle.RadiusYProperty, 1.0);
        rectangle4.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextBackground);
        rectangle5.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle5.SetValue(Rectangle.RadiusYProperty, 1.0);
        rectangle5.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle5.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid3.AppendChild(rectangle5);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter), TextNormalText);
        contentPresenter6.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter6.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1011));
        contentPresenter6.SetValue(TextElement.ForegroundProperty, ThemeBuildSupport.Fresh(Create16));
        grid3.AppendChild(contentPresenter6);
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), TextCalendarButtonFocusVisual);
        Create51(rectangle7);
        grid3.AppendChild(rectangle7);
        var controlTemplate2 = new ControlTemplate(typeof(CalendarButton)) { VisualTree = grid3 };
        Create52(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 587 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create47()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0001) };
        var visualState3 = new VisualState { Name = TextNormal };
        var doubleAnimation6 = new DoubleAnimation { To = Double0_5, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, TextBackground);
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        var visualState4 = new VisualState { Name = TextMouseOver };
        visualState4.Storyboard = storyboard5;
        var doubleAnimation9 = new DoubleAnimation { To = Double0_5, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation9.SetValue(Storyboard.TargetNameProperty, TextBackground);
        doubleAnimation9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard8 = new Storyboard();
        storyboard8.Children.Add(doubleAnimation9);
        var visualState7 = new VisualState { Name = TextPressed };
        visualState7.Storyboard = storyboard8;
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        _ = visualStateGroup1.States.Add(visualState7);
        var visualTransition11 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text02) };
        var visualState12 = new VisualState { Name = "Unselected" };
        var doubleAnimation15 = new DoubleAnimation { To = Double0_75, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation15.SetValue(Storyboard.TargetNameProperty, TextSelectedBackground);
        doubleAnimation15.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard14 = new Storyboard();
        storyboard14.Children.Add(doubleAnimation15);
        var visualState13 = new VisualState { Name = "Selected" };
        visualState13.Storyboard = storyboard14;
        var visualStateGroup10 = new VisualStateGroup { Name = "SelectionStates" };
        _ = visualStateGroup10.Transitions.Add(visualTransition11);
        _ = visualStateGroup10.States.Add(visualState12);
        _ = visualStateGroup10.States.Add(visualState13);
        var visualStateGroup16 = Create40();
        var visualStateGroup17 = Create49();
        return [visualStateGroup1, visualStateGroup10, visualStateGroup16, visualStateGroup17];
    }

    /// <summary>Creates a part of a larger object (line 626 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create49()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text02) };
        var discreteObjectKeyFrame6 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text02), Value = Visibility.Visible };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame6);
        var objectAnimationUsingKeyFrames5 = new ObjectAnimationUsingKeyFrames { Duration = ThemeBuildSupport.DurationOf(Text02) };
        objectAnimationUsingKeyFrames5.SetValue(Storyboard.TargetNameProperty, TextCalendarButtonFocusVisual);
        objectAnimationUsingKeyFrames5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames5.KeyFrames.Add(discreteObjectKeyFrame6);
        var storyboard4 = new Storyboard();
        storyboard4.Children.Add(objectAnimationUsingKeyFrames5);
        var visualState3 = new VisualState { Name = "CalendarButtonFocused" };
        visualState3.Storyboard = storyboard4;
        var discreteObjectKeyFrame10 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text02), Value = Visibility.Collapsed };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame10);
        var objectAnimationUsingKeyFrames9 = new ObjectAnimationUsingKeyFrames { Duration = ThemeBuildSupport.DurationOf(Text02) };
        objectAnimationUsingKeyFrames9.SetValue(Storyboard.TargetNameProperty, TextCalendarButtonFocusVisual);
        objectAnimationUsingKeyFrames9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames9.KeyFrames.Add(discreteObjectKeyFrame10);
        var storyboard8 = new Storyboard();
        storyboard8.Children.Add(objectAnimationUsingKeyFrames9);
        var visualState7 = new VisualState { Name = "CalendarButtonUnfocused" };
        visualState7.Storyboard = storyboard8;
        var visualStateGroup1 = new VisualStateGroup { Name = "CalendarButtonFocusStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState7);
        return visualStateGroup1;
    }

    /// <summary>Adds more to an object of an earlier method (line 665 of the XAML).</summary>
    /// <param name="rectangle7">The object to add to.</param>
    private static void Create51(FrameworkElementFactory rectangle7)
    {
        rectangle7.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        rectangle7.SetValue(UIElement.IsHitTestVisibleProperty, false);
        rectangle7.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle7.SetValue(Rectangle.RadiusYProperty, 1.0);
        rectangle7.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFF45D6FA));
    }

    /// <summary>Adds more to an object of an earlier method (line 668 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create52(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = UIElement.IsFocusedProperty, Value = true };
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextCalendarButtonFocusVisual));
        controlTemplate2.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 12 of the dictionary (line 678 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create53()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("14,0,0,0"));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 13 of the dictionary (line 692 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create54()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }
}
