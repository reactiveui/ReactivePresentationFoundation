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
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 5 of the theme dictionary themes/aerolite.normalcolor: static methods that create its resources.</summary>
internal sealed partial class AeroLiteNormalColorDictionary
{
    /// <summary>Creates top level resource 1 of the dictionary (line 30 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create1()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextWhite) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 2 of the dictionary (line 32 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create2()
    {
        var style1 = new Style(typeof(Calendar));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(Calendar), TextCalendarBackgroundBrush))));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(SystemColors.WindowFrameBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var stackPanel3 = new FrameworkElementFactory(typeof(StackPanel), TextPART_Root);
        stackPanel3.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        var calendarItem4 = new FrameworkElementFactory(typeof(CalendarItem), "PART_CalendarItem");
        calendarItem4.SetValue(FrameworkElement.StyleProperty, new TemplateBindingExtension(Calendar.CalendarItemStyleProperty));
        calendarItem4.SetValue(Control.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        calendarItem4.SetValue(Control.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        calendarItem4.SetValue(Control.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        stackPanel3.AppendChild(calendarItem4);
        var controlTemplate2 = new ControlTemplate(typeof(Calendar)) { VisualTree = stackPanel3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 3 of the dictionary (line 55 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create3()
    {
        var style1 = new Style(typeof(CalendarItem));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,3,0,3")));
        var grid3 = new FrameworkElementFactory(typeof(Grid), TextPART_Root);
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create4));
        var border4 = new FrameworkElementFactory(typeof(Border));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var border5 = new FrameworkElementFactory(typeof(Border));
        border5.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextFFFFFFFF));
        border5.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2));
        var grid6 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(rowDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition8.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14));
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
        var button12 = new FrameworkElementFactory(typeof(Button), "PART_PreviousButton");
        Create5(button12);
        grid6.AppendChild(button12);
        Create9(grid6);
        border5.AppendChild(grid6);
        border4.AppendChild(border5);
        grid3.AppendChild(border4);
        Create24(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(CalendarItem)) { VisualTree = grid3 };
        controlTemplate2.Resources.Add(CalendarItem.DayTitleTemplateResourceKey, Create26());
        Create27(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 79 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create4()
    {
        var visualState2 = new VisualState { Name = TextNormal };
        var doubleAnimation5 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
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

    /// <summary>Adds more to an object of an earlier method (line 204 of the XAML).</summary>
    /// <param name="button12">The object to add to.</param>
    private static void Create5(FrameworkElementFactory button12)
    {
        button12.SetValue(Grid.RowProperty, 0);
        button12.SetValue(Grid.ColumnProperty, 0);
        button12.SetValue(Control.TemplateProperty, Create6());
        button12.SetValue(FrameworkElement.HeightProperty, Double20);
        button12.SetValue(FrameworkElement.WidthProperty, Double28);
        button12.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        button12.SetValue(UIElement.FocusableProperty, false);
    }

    /// <summary>Creates a resource of a local dictionary (line 107 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create6()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.CursorProperty, Cursors.Hand);
        grid2.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create7));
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
        path5.SetValue(Shape.FillProperty, ThemeBuildSupport.Fresh(Create8));
        grid4.AppendChild(path5);
        grid2.AppendChild(grid4);
        return new(typeof(Button)) { VisualTree = grid2 };
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 109 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create7()
    {
        var visualState2 = new VisualState { Name = TextNormal };
        var colorAnimation5 = new ColorAnimation { To = ThemeBuildSupport.ColorOf("#FF73A9D8"), Duration = ThemeBuildSupport.DurationOf(Text0) };
        colorAnimation5.SetValue(Storyboard.TargetNameProperty, TextPath);
        colorAnimation5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Shape.FillProperty, SolidColorBrush.ColorProperty));
        var storyboard4 = new Storyboard();
        storyboard4.Children.Add(colorAnimation5);
        var visualState3 = new VisualState { Name = TextMouseOver };
        visualState3.Storyboard = storyboard4;
        var doubleAnimation8 = new DoubleAnimation { To = Double0_5, Duration = ThemeBuildSupport.DurationOf(Text0) };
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

    /// <summary>Creates a value of a template that an animation changes (line 127 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create8()
    {
        return new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey);
    }

    /// <summary>Adds more to an object of an earlier method (line 214 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create9(FrameworkElementFactory grid6)
    {
        var button13 = new FrameworkElementFactory(typeof(Button), "PART_HeaderButton");
        button13.SetValue(Grid.RowProperty, 0);
        button13.SetValue(Grid.ColumnProperty, 1);
        button13.SetValue(Control.TemplateProperty, Create10());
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
        button14.SetValue(Control.TemplateProperty, Create13());
        button14.SetValue(UIElement.FocusableProperty, false);
        grid6.AppendChild(button14);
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
        Create16(rowDefinition17);
        grid15.AppendChild(rowDefinition17);
        var rowDefinition18 = new FrameworkElementFactory(typeof(RowDefinition));
        Create17(rowDefinition18);
        grid15.AppendChild(rowDefinition18);
        var rowDefinition19 = new FrameworkElementFactory(typeof(RowDefinition));
        Create18(rowDefinition19);
        grid15.AppendChild(rowDefinition19);
        var rowDefinition20 = new FrameworkElementFactory(typeof(RowDefinition));
        Create19(rowDefinition20);
        grid15.AppendChild(rowDefinition20);
        var rowDefinition21 = new FrameworkElementFactory(typeof(RowDefinition));
        Create20(rowDefinition21);
        grid15.AppendChild(rowDefinition21);
        var rowDefinition22 = new FrameworkElementFactory(typeof(RowDefinition));
        Create21(rowDefinition22);
        grid15.AppendChild(rowDefinition22);
        Create22(grid15);
        grid6.AppendChild(grid15);
        Create23(grid6);
    }

    /// <summary>Creates a resource of a local dictionary (line 169 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create10()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.CursorProperty, Cursors.Hand);
        grid2.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create11));
        var contentPresenter3 = new FrameworkElementFactory(typeof(ContentPresenter), TextButtonContent);
        contentPresenter3.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        contentPresenter3.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        contentPresenter3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,4,1,9"));
        contentPresenter3.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter3.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter3.SetValue(TextElement.ForegroundProperty, ThemeBuildSupport.Fresh(Create8));
        grid2.AppendChild(contentPresenter3);
        return new(typeof(Button)) { VisualTree = grid2 };
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 171 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create11()
    {
        var visualState2 = new VisualState { Name = TextNormal };
        var colorAnimation5 = new ColorAnimation { To = ThemeBuildSupport.ColorOf("#FF73A9D8"), Duration = ThemeBuildSupport.DurationOf(Text0) };
        colorAnimation5.SetValue(Storyboard.TargetNameProperty, TextButtonContent);
        colorAnimation5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, TextElement.ForegroundProperty, SolidColorBrush.ColorProperty));
        var storyboard4 = new Storyboard();
        storyboard4.Children.Add(colorAnimation5);
        var visualState3 = new VisualState { Name = TextMouseOver };
        visualState3.Storyboard = storyboard4;
        var doubleAnimation8 = new DoubleAnimation { To = Double0_5, Duration = ThemeBuildSupport.DurationOf(Text0) };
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

    /// <summary>Creates a resource of a local dictionary (line 138 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create13()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.CursorProperty, Cursors.Hand);
        grid2.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create7));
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
        path5.SetValue(Shape.FillProperty, ThemeBuildSupport.Fresh(Create8));
        grid4.AppendChild(path5);
        grid2.AppendChild(grid4);
        return new(typeof(Button)) { VisualTree = grid2 };
    }

    /// <summary>Adds more to an object of an earlier method (line 237 of the XAML).</summary>
    /// <param name="rowDefinition17">The object to add to.</param>
    private static void Create16(FrameworkElementFactory rowDefinition17)
    {
        rowDefinition17.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 238 of the XAML).</summary>
    /// <param name="rowDefinition18">The object to add to.</param>
    private static void Create17(FrameworkElementFactory rowDefinition18)
    {
        rowDefinition18.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 239 of the XAML).</summary>
    /// <param name="rowDefinition19">The object to add to.</param>
    private static void Create18(FrameworkElementFactory rowDefinition19)
    {
        rowDefinition19.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 240 of the XAML).</summary>
    /// <param name="rowDefinition20">The object to add to.</param>
    private static void Create19(FrameworkElementFactory rowDefinition20)
    {
        rowDefinition20.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 241 of the XAML).</summary>
    /// <param name="rowDefinition21">The object to add to.</param>
    private static void Create20(FrameworkElementFactory rowDefinition21)
    {
        rowDefinition21.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 242 of the XAML).</summary>
    /// <param name="rowDefinition22">The object to add to.</param>
    private static void Create21(FrameworkElementFactory rowDefinition22)
    {
        rowDefinition22.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 244 of the XAML).</summary>
    /// <param name="grid15">The object to add to.</param>
    private static void Create22(FrameworkElementFactory grid15)
    {
        var columnDefinition23 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition23.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid15.AppendChild(columnDefinition23);
        var columnDefinition24 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition24.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid15.AppendChild(columnDefinition24);
        var columnDefinition25 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition25.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid15.AppendChild(columnDefinition25);
        var columnDefinition26 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition26.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid15.AppendChild(columnDefinition26);
        var columnDefinition27 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition27.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid15.AppendChild(columnDefinition27);
        var columnDefinition28 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition28.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid15.AppendChild(columnDefinition28);
        var columnDefinition29 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition29.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid15.AppendChild(columnDefinition29);
    }

    /// <summary>Adds more to an object of an earlier method (line 257 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create23(FrameworkElementFactory grid6)
    {
        var grid23 = new FrameworkElementFactory(typeof(Grid), TextPART_YearView);
        grid23.SetValue(Grid.RowProperty, 1);
        grid23.SetValue(Grid.ColumnSpanProperty, Int3);
        grid23.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        grid23.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("6,-3,7,6"));
        grid23.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        var rowDefinition24 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition24.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid23.AppendChild(rowDefinition24);
        var rowDefinition25 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition25.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid23.AppendChild(rowDefinition25);
        var rowDefinition26 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition26.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid23.AppendChild(rowDefinition26);
        var columnDefinition27 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition27.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid23.AppendChild(columnDefinition27);
        var columnDefinition28 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition28.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid23.AppendChild(columnDefinition28);
        var columnDefinition29 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition29.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid23.AppendChild(columnDefinition29);
        var columnDefinition30 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition30.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid23.AppendChild(columnDefinition30);
        grid6.AppendChild(grid23);
    }

    /// <summary>Adds more to an object of an earlier method (line 274 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create24(FrameworkElementFactory grid3)
    {
        var rectangle13 = new FrameworkElementFactory(typeof(Rectangle), TextPART_DisabledVisual);
        rectangle13.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle13.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        rectangle13.SetValue(Shape.StretchProperty, Stretch.Fill);
        rectangle13.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle13.SetValue(Shape.StrokeProperty, Create25());
        rectangle13.SetValue(Shape.FillProperty, Create25());
        grid3.AppendChild(rectangle13);
    }

    /// <summary>Creates a resource of a local dictionary (line 77 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create25()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextA5FFFFFF) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates a resource of a local dictionary (line 62 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create26()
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

    /// <summary>Adds more to an object of an earlier method (line 277 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create27(ControlTemplate controlTemplate2)
    {
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_DisabledVisual));
        controlTemplate2.Triggers.Add(trigger13);
        var dataTrigger14 = new DataTrigger
        {
            Binding = new Binding { Path = new(Calendar.DisplayModeProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Calendar) } },
            Value = CalendarMode.Year
        };
        dataTrigger14.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Hidden, TextPART_MonthView));
        dataTrigger14.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_YearView));
        controlTemplate2.Triggers.Add(dataTrigger14);
        var dataTrigger15 = new DataTrigger
        {
            Binding = new Binding { Path = new(Calendar.DisplayModeProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Calendar) } },
            Value = CalendarMode.Decade
        };
        dataTrigger15.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Hidden, TextPART_MonthView));
        dataTrigger15.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_YearView));
        controlTemplate2.Triggers.Add(dataTrigger15);
    }

    /// <summary>Creates top level resource 4 of the dictionary (line 309 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create28()
    {
        var style1 = new Style(typeof(CalendarDayButton));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double5));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double5));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, Double10));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create29));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), "TodayBackground");
        rectangle4.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle4.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#FFAAAAAA"));
        grid3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextSelectedBackground);
        rectangle5.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle5.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFBADDE9));
        grid3.AppendChild(rectangle5);
        var border6 = new FrameworkElementFactory(typeof(Border));
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        grid3.AppendChild(border6);
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), TextHighlightBackground);
        rectangle7.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle7.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFBADDE9));
        grid3.AppendChild(rectangle7);
        var contentPresenter8 = new FrameworkElementFactory(typeof(ContentPresenter), TextNormalText);
        contentPresenter8.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter8.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        Create35(contentPresenter8);
        grid3.AppendChild(contentPresenter8);
        Create37(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(CalendarDayButton)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 319 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create29()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0001) };
        var visualState3 = new VisualState { Name = TextNormal };
        var doubleAnimation6 = new DoubleAnimation { To = Double0_5, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, TextHighlightBackground);
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        var visualState4 = new VisualState { Name = TextMouseOver };
        visualState4.Storyboard = storyboard5;
        var doubleAnimation9 = new DoubleAnimation { To = Double0_5, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation9.SetValue(Storyboard.TargetNameProperty, TextHighlightBackground);
        doubleAnimation9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard8 = new Storyboard();
        storyboard8.Children.Add(doubleAnimation9);
        var visualState7 = new VisualState { Name = TextPressed };
        visualState7.Storyboard = storyboard8;
        var doubleAnimation12 = new DoubleAnimation { To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation12.SetValue(Storyboard.TargetNameProperty, TextHighlightBackground);
        doubleAnimation12.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var doubleAnimation13 = new DoubleAnimation { To = Double0_35, Duration = ThemeBuildSupport.DurationOf(Text0) };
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
        var visualStateGroup14 = Create30();
        var visualStateGroup15 = Create31();
        var visualStateGroup16 = Create32();
        var visualStateGroup17 = Create33();
        var visualStateGroup18 = Create34();
        return [visualStateGroup1, visualStateGroup14, visualStateGroup15, visualStateGroup16, visualStateGroup17, visualStateGroup18];
    }

    /// <summary>Creates a part of a larger object (line 342 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create30()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualState3 = new VisualState { Name = "Unselected" };
        var doubleAnimation6 = new DoubleAnimation { To = Double0_75, Duration = ThemeBuildSupport.DurationOf(Text0) };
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

    /// <summary>Creates a part of a larger object (line 353 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create31()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var discreteObjectKeyFrame6 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Visibility.Visible };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame6);
        var objectAnimationUsingKeyFrames5 = new ObjectAnimationUsingKeyFrames { Duration = ThemeBuildSupport.DurationOf(Text0) };
        objectAnimationUsingKeyFrames5.SetValue(Storyboard.TargetNameProperty, TextDayButtonFocusVisual);
        objectAnimationUsingKeyFrames5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames5.KeyFrames.Add(discreteObjectKeyFrame6);
        var storyboard4 = new Storyboard();
        storyboard4.Children.Add(objectAnimationUsingKeyFrames5);
        var visualState3 = new VisualState { Name = "CalendarButtonFocused" };
        visualState3.Storyboard = storyboard4;
        var discreteObjectKeyFrame10 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Visibility.Collapsed };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame10);
        var objectAnimationUsingKeyFrames9 = new ObjectAnimationUsingKeyFrames { Duration = ThemeBuildSupport.DurationOf(Text0) };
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

    /// <summary>Creates a part of a larger object (line 380 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create32()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualState3 = new VisualState { Name = "Active" };
        var colorAnimation6 = new ColorAnimation { Duration = ThemeBuildSupport.DurationOf(Text0), To = ThemeBuildSupport.ColorOf("#FF777777") };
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

    /// <summary>Creates a part of a larger object (line 391 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create33()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualState3 = new VisualState { Name = "RegularDay" };
        var doubleAnimation6 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, "TodayBackground");
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var colorAnimation7 = new ColorAnimation { Duration = ThemeBuildSupport.DurationOf(Text0), To = ThemeBuildSupport.ColorOf(TextFFFFFFFF) };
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

    /// <summary>Creates a part of a larger object (line 403 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create34()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualState3 = new VisualState { Name = "NormalDay" };
        var doubleAnimation6 = new DoubleAnimation { Duration = ThemeBuildSupport.DurationOf(Text0), To = Double0_2 };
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

    /// <summary>Adds more to an object of an earlier method (line 419 of the XAML).</summary>
    /// <param name="contentPresenter8">The object to add to.</param>
    private static void Create35(FrameworkElementFactory contentPresenter8)
    {
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,1,5,1"));
        contentPresenter8.SetValue(TextElement.ForegroundProperty, ThemeBuildSupport.Fresh(Create36));
    }

    /// <summary>Creates a value of a template that an animation changes (line 424 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create36()
    {
        return new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFF333333) };
    }

    /// <summary>Adds more to an object of an earlier method (line 428 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create37(FrameworkElementFactory grid3)
    {
        var path9 = new FrameworkElementFactory(typeof(ShapePath), "Blackout");
        path9.SetValue(UIElement.OpacityProperty, 0.0);
        path9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3));
        path9.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        path9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        path9.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text0505));
        path9.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFF000000));
        path9.SetValue(Shape.StretchProperty, Stretch.Fill);
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM8177246111029181L1043310511));
        grid3.AppendChild(path9);
        var rectangle10 = new FrameworkElementFactory(typeof(Rectangle), TextDayButtonFocusVisual);
        rectangle10.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        rectangle10.SetValue(UIElement.IsHitTestVisibleProperty, false);
        rectangle10.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFF45D6FA));
        grid3.AppendChild(rectangle10);
    }

    /// <summary>Creates top level resource 5 of the dictionary (line 437 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create38()
    {
        var style1 = new Style(typeof(CalendarButton));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextFFBADDE9)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double40));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double42));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, Double10));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create39));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextSelectedBackground);
        rectangle4.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextBackground);
        rectangle5.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle5.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid3.AppendChild(rectangle5);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter), TextNormalText);
        contentPresenter6.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter6.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1011));
        contentPresenter6.SetValue(TextElement.ForegroundProperty, ThemeBuildSupport.Fresh(Create36));
        grid3.AppendChild(contentPresenter6);
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), TextCalendarButtonFocusVisual);
        rectangle7.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        rectangle7.SetValue(UIElement.IsHitTestVisibleProperty, false);
        rectangle7.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFF45D6FA));
        grid3.AppendChild(rectangle7);
        var controlTemplate2 = new ControlTemplate(typeof(CalendarButton)) { VisualTree = grid3 };
        Create43(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 448 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create39()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0001) };
        var visualState3 = new VisualState { Name = TextNormal };
        var doubleAnimation6 = new DoubleAnimation { To = Double0_5, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, TextBackground);
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        var visualState4 = new VisualState { Name = TextMouseOver };
        visualState4.Storyboard = storyboard5;
        var doubleAnimation9 = new DoubleAnimation { To = Double0_5, Duration = ThemeBuildSupport.DurationOf(Text0) };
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
        var visualTransition11 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualState12 = new VisualState { Name = "Unselected" };
        var doubleAnimation15 = new DoubleAnimation { To = Double0_75, Duration = ThemeBuildSupport.DurationOf(Text0) };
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
        var visualStateGroup16 = Create32();
        var visualStateGroup17 = Create41();
        return [visualStateGroup1, visualStateGroup10, visualStateGroup16, visualStateGroup17];
    }

    /// <summary>Creates a part of a larger object (line 487 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create41()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var discreteObjectKeyFrame6 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Visibility.Visible };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame6);
        var objectAnimationUsingKeyFrames5 = new ObjectAnimationUsingKeyFrames { Duration = ThemeBuildSupport.DurationOf(Text0) };
        objectAnimationUsingKeyFrames5.SetValue(Storyboard.TargetNameProperty, TextCalendarButtonFocusVisual);
        objectAnimationUsingKeyFrames5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames5.KeyFrames.Add(discreteObjectKeyFrame6);
        var storyboard4 = new Storyboard();
        storyboard4.Children.Add(objectAnimationUsingKeyFrames5);
        var visualState3 = new VisualState { Name = "CalendarButtonFocused" };
        visualState3.Storyboard = storyboard4;
        var discreteObjectKeyFrame10 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Visibility.Collapsed };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame10);
        var objectAnimationUsingKeyFrames9 = new ObjectAnimationUsingKeyFrames { Duration = ThemeBuildSupport.DurationOf(Text0) };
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

    /// <summary>Adds more to an object of an earlier method (line 529 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create43(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = UIElement.IsFocusedProperty, Value = true };
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextCalendarButtonFocusVisual));
        controlTemplate2.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 6 of the dictionary (line 542 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create44()
    {
        var contentPresenter2 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter2.SetBinding(ContentPresenter.ContentProperty, new Binding { Path = new("Name") });
        contentPresenter2.SetValue(ContentPresenter.ContentStringFormatProperty, new TemplateBindingExtension(ContentPresenter.ContentStringFormatProperty));
        return new() { DataType = typeof(CollectionViewGroup), VisualTree = contentPresenter2 };
    }

    /// <summary>Creates top level resource 7 of the dictionary (line 550 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create45()
    {
        var style1 = new Style(typeof(ContentControl));
        var contentPresenter3 = new FrameworkElementFactory(typeof(ContentPresenter));
        var controlTemplate2 = new ControlTemplate(typeof(ContentControl)) { VisualTree = contentPresenter3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 8 of the dictionary (line 567 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create46()
    {
        var style1 = new Style(typeof(FlowDocument));
        style1.Setters.Add(new Setter(FlowDocument.TextAlignmentProperty, TextAlignment.Justify));
        style1.Setters.Add(new Setter(FlowDocument.FontFamilyProperty, ThemeBuildSupport.FontFamilyOf("Georgia")));
        style1.Setters.Add(new Setter(FlowDocument.FontSizeProperty, Double16));
        return style1;
    }

    /// <summary>Creates top level resource 9 of the dictionary (line 579 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create47()
    {
        var style1 = new Style(typeof(TextBlock));
        style1.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.NoWrap));
        style1.Setters.Add(new Setter(TextBlock.TextTrimmingProperty, TextTrimming.None));
        return style1;
    }

    /// <summary>Creates top level resource 10 of the dictionary (line 589 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create48()
    {
        var style1 = new Style(typeof(Bold));
        style1.Setters.Add(new Setter(TextElement.FontWeightProperty, FontWeights.Bold));
        return style1;
    }

    /// <summary>Creates top level resource 11 of the dictionary (line 597 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create49()
    {
        var style1 = new Style(typeof(Italic));
        style1.Setters.Add(new Setter(TextElement.FontStyleProperty, FontStyles.Italic));
        return style1;
    }

    /// <summary>Creates top level resource 12 of the dictionary (line 605 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create50()
    {
        var style1 = new Style(typeof(Underline));
        style1.Setters.Add(new Setter(Inline.TextDecorationsProperty, TextDecorations.Underline));
        return style1;
    }

    /// <summary>Creates top level resource 13 of the dictionary (line 613 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create51()
    {
        var style1 = new Style(typeof(Paragraph));
        style1.Setters.Add(new Setter(Block.MarginProperty, ThemeBuildSupport.ThicknessOf(TextAuto)));
        return style1;
    }

    /// <summary>Creates top level resource 14 of the dictionary (line 621 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create52()
    {
        var style1 = new Style(typeof(List));
        style1.Setters.Add(new Setter(Block.MarginProperty, ThemeBuildSupport.ThicknessOf(TextAuto)));
        style1.Setters.Add(new Setter(Block.PaddingProperty, ThemeBuildSupport.ThicknessOf(TextAuto)));
        return style1;
    }

    /// <summary>Creates top level resource 15 of the dictionary (line 631 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create53()
    {
        var style1 = new Style(typeof(Floater));
        style1.Setters.Add(new Setter(Floater.HorizontalAlignmentProperty, HorizontalAlignment.Right));
        return style1;
    }

    /// <summary>Creates top level resource 16 of the dictionary (line 640 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create54()
    {
        var flowDocumentReader2 = new FrameworkElementFactory(typeof(FlowDocumentReader));
        flowDocumentReader2.SetBinding(FlowDocumentReader.DocumentProperty, new Binding());
        return new() { DataType = typeof(FlowDocument), VisualTree = flowDocumentReader2 };
    }

    /// <summary>Creates top level resource 17 of the dictionary (line 646 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create55()
    {
        var documentViewer2 = new FrameworkElementFactory(typeof(DocumentViewer));
        documentViewer2.SetBinding(DocumentViewerBase.DocumentProperty, new Binding());
        return new() { DataType = typeof(FixedDocument), VisualTree = documentViewer2 };
    }

    /// <summary>Creates top level resource 18 of the dictionary (line 652 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create56()
    {
        var documentViewer2 = new FrameworkElementFactory(typeof(DocumentViewer));
        documentViewer2.SetBinding(DocumentViewerBase.DocumentProperty, new Binding());
        return new() { DataType = typeof(FixedDocumentSequence), VisualTree = documentViewer2 };
    }

    /// <summary>Creates top level resource 19 of the dictionary (line 658 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create57()
    {
        var gradientStop2 = new GradientStop { Color = SystemColors.InactiveCaptionTextColor, Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = SystemColors.InactiveCaptionColor, Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }
}
