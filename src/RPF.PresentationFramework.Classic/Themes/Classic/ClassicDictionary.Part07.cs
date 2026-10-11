// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Classic/Themes/Classic.xaml.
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

/// <summary>Part 7 of the theme dictionary themes/classic: static methods that create its resources.</summary>
internal sealed partial class ClassicDictionary
{
    /// <summary>Creates top level resource 49 of the dictionary (line 2244 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create131()
    {
        var style1 = new Style(typeof(DataGridColumnHeadersPresenter));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var dataGridColumnHeader4 = new FrameworkElementFactory(typeof(DataGridColumnHeader), "PART_FillerColumnHeader");
        dataGridColumnHeader4.SetValue(UIElement.IsHitTestVisibleProperty, false);
        grid3.AppendChild(dataGridColumnHeader4);
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        grid3.AppendChild(itemsPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridColumnHeadersPresenter)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 50 of the dictionary (line 2258 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create132()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double8));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        style1.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.SizeWE));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 51 of the dictionary (line 2272 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create133()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double8));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        style1.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.SizeNS));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 52 of the dictionary (line 2286 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create134()
    {
        var style1 = new Style(typeof(Control));
        style1.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_6));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FF688CAF")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        var canvas5 = new FrameworkElementFactory(typeof(Canvas), "PART_VisualBrushCanvas");
        canvas5.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(FrameworkElement.MarginProperty));
        grid4.AppendChild(canvas5);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(Control)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 53 of the dictionary (line 2306 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create135()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf("#FF000080")));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 54 of the dictionary (line 2321 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create136()
    {
        var style1 = new Style(typeof(DataGridRow));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(Validation.ErrorTemplateProperty, null));
        var textBlock3 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2000));
        textBlock3.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        textBlock3.SetValue(TextBlock.ForegroundProperty, ThemeBuildSupport.BrushOf("Red"));
        textBlock3.SetValue(TextBlock.TextProperty, "!");
        var controlTemplate2 = new ControlTemplate { VisualTree = textBlock3 };
        style1.Setters.Add(new Setter(DataGridRow.ValidationErrorTemplateProperty, controlTemplate2));
        var border5 = new FrameworkElementFactory(typeof(Border), "DGR_Border");
        border5.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border5.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border5.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border5.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var selectiveScrollingGrid6 = new FrameworkElementFactory(typeof(SelectiveScrollingGrid));
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        selectiveScrollingGrid6.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
        selectiveScrollingGrid6.AppendChild(columnDefinition8);
        var rowDefinition9 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition9.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text9));
        selectiveScrollingGrid6.AppendChild(rowDefinition9);
        var rowDefinition10 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition10.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        selectiveScrollingGrid6.AppendChild(rowDefinition10);
        Create137(selectiveScrollingGrid6);
        border5.AppendChild(selectiveScrollingGrid6);
        var controlTemplate4 = new ControlTemplate(typeof(DataGridRow)) { VisualTree = border5 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate4));
        Create138(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2351 of the XAML).</summary>
    /// <param name="selectiveScrollingGrid6">The object to add to.</param>
    private static void Create137(FrameworkElementFactory selectiveScrollingGrid6)
    {
        var dataGridCellsPresenter11 = new FrameworkElementFactory(typeof(DataGridCellsPresenter));
        dataGridCellsPresenter11.SetValue(Grid.ColumnProperty, 1);
        dataGridCellsPresenter11.SetValue(ItemsControl.ItemsPanelProperty, new TemplateBindingExtension(DataGridRow.ItemsPanelProperty));
        dataGridCellsPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        selectiveScrollingGrid6.AppendChild(dataGridCellsPresenter11);
        var dataGridDetailsPresenter12 = new FrameworkElementFactory(typeof(DataGridDetailsPresenter));
        dataGridDetailsPresenter12.SetBinding(
            SelectiveScrollingGrid.SelectiveScrollingOrientationProperty,
            new Binding
            {
                Path = new(DataGrid.AreRowDetailsFrozenProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) },
                ConverterParameter = SelectiveScrollingOrientation.Vertical,
                Converter = DataGrid.RowDetailsScrollingConverter
            });
        dataGridDetailsPresenter12.SetValue(Grid.ColumnProperty, 1);
        dataGridDetailsPresenter12.SetValue(Grid.RowProperty, 1);
        dataGridDetailsPresenter12.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(DataGridRow.DetailsVisibilityProperty));
        selectiveScrollingGrid6.AppendChild(dataGridDetailsPresenter12);
        var dataGridRowHeader13 = new FrameworkElementFactory(typeof(DataGridRowHeader));
        dataGridRowHeader13.SetValue(SelectiveScrollingGrid.SelectiveScrollingOrientationProperty, SelectiveScrollingOrientation.Vertical);
        dataGridRowHeader13.SetValue(Grid.RowSpanProperty, Int2);
        dataGridRowHeader13.SetBinding(
            UIElement.VisibilityProperty,
            new Binding
            {
                Path = new(DataGrid.HeadersVisibilityProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) },
                ConverterParameter = DataGridHeadersVisibility.Row,
                Converter = DataGrid.HeadersVisibilityConverter
            });
        selectiveScrollingGrid6.AppendChild(dataGridRowHeader13);
    }

    /// <summary>Adds more to an object of an earlier method (line 2367 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create138(Style style1)
    {
        var trigger11 = new Trigger { Property = DataGridRow.IsNewItemProperty, Value = true };
        trigger11.Setters.Add(
            new Setter(
                FrameworkElement.MarginProperty,
                new Binding { Path = new(DataGrid.NewItemMarginProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) } }));
        style1.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 55 of the dictionary (line 2373 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create139()
    {
        var style1 = new Style(typeof(DataGridCellsPresenter));
        var itemsPresenter3 = new FrameworkElementFactory(typeof(ItemsPresenter));
        var controlTemplate2 = new ControlTemplate(typeof(DataGridCellsPresenter)) { VisualTree = itemsPresenter3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 56 of the dictionary (line 2383 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create140()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFF000000) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 57 of the dictionary (line 2386 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Thickness Create141()
    {
        return ThemeBuildSupport.ThicknessOf("1.5");
    }

    /// <summary>Creates top level resource 59 of the dictionary (line 2447 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create144()
    {
        var style1 = new Style(typeof(ComboBox));
        var contentPresenter3 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1111));
        contentPresenter3.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemProperty));
        contentPresenter3.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemTemplateProperty));
        contentPresenter3.SetValue(ContentPresenter.ContentTemplateSelectorProperty, new TemplateBindingExtension(ItemsControl.ItemTemplateSelectorProperty));
        contentPresenter3.SetValue(ContentPresenter.ContentStringFormatProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemStringFormatProperty));
        contentPresenter3.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter3.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter3.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter3.SetValue(UIElement.IsHitTestVisibleProperty, false);
        var controlTemplate2 = new ControlTemplate(typeof(ComboBox)) { VisualTree = contentPresenter3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2520 of the XAML).</summary>
    /// <param name="control7">The object to add to.</param>
    private static void Create147(FrameworkElementFactory control7)
    {
        control7.SetBinding(
            Control.TemplateProperty,
            new Binding { Path = new(DataGridRow.ValidationErrorTemplateProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGridRow) } });
    }

    /// <summary>Creates top level resource 62 of the dictionary (line 2544 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create149()
    {
        var style1 = new Style(typeof(DatePicker));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf("#FF333333")));
        style1.Setters.Add(new Setter(DatePicker.IsTodayHighlightedProperty, true));
        style1.Setters.Add(new Setter(DatePicker.SelectedDateFormatProperty, DatePickerFormat.Short));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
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
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        var border8 = new FrameworkElementFactory(typeof(Border));
        border8.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border8.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border8.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border8.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        Create150(border8);
        var controlTemplate7 = new ControlTemplate(typeof(DatePicker)) { VisualTree = border8 };
        Create170(controlTemplate7);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate7));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2569 of the XAML).</summary>
    /// <param name="border8">The object to add to.</param>
    private static void Create150(FrameworkElementFactory border8)
    {
        border8.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create34));
        var grid9 = new FrameworkElementFactory(typeof(Grid), TextPART_Root);
        grid9.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        grid9.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid9.AppendChild(columnDefinition10);
        var columnDefinition11 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition11.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid9.AppendChild(columnDefinition11);
        var button12 = new FrameworkElementFactory(typeof(Button), "PART_Button");
        button12.SetValue(Grid.RowProperty, 0);
        button12.SetValue(Grid.ColumnProperty, 1);
        button12.SetValue(Control.TemplateProperty, Create152());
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
        Create168(grid9);
        border8.AppendChild(grid9);
    }

    /// <summary>Creates a resource of a local dictionary (line 2588 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create152()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create153));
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
        Create159(rowDefinition10);
        grid3.AppendChild(rowDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        Create160(rowDefinition11);
        grid3.AppendChild(rowDefinition11);
        Create161(grid3);
        grid2.AppendChild(grid3);
        return new(typeof(Button)) { VisualTree = grid2 };
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 2590 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create153()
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
        var colorAnimationUsingKeyFrames13 = Create154();
        var storyboard7 = new Storyboard();
        storyboard7.Children.Add(colorAnimation8);
        storyboard7.Children.Add(colorAnimationUsingKeyFrames9);
        storyboard7.Children.Add(colorAnimationUsingKeyFrames11);
        storyboard7.Children.Add(colorAnimationUsingKeyFrames13);
        var visualState6 = new VisualState { Name = TextMouseOver };
        visualState6.Storyboard = storyboard7;
        var visualState14 = Create155();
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

    /// <summary>Creates a part of a larger object (line 2607 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ColorAnimationUsingKeyFrames Create154()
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

    /// <summary>Creates a part of a larger object (line 2612 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualState Create155()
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
        var colorAnimationUsingKeyFrames9 = Create156();
        var colorAnimationUsingKeyFrames10 = Create157();
        var colorAnimationUsingKeyFrames11 = Create158();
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

    /// <summary>Creates a part of a larger object (line 2623 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ColorAnimationUsingKeyFrames Create156()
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

    /// <summary>Creates a part of a larger object (line 2626 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ColorAnimationUsingKeyFrames Create157()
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

    /// <summary>Creates a part of a larger object (line 2629 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ColorAnimationUsingKeyFrames Create158()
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

    /// <summary>Adds more to an object of an earlier method (line 2649 of the XAML).</summary>
    /// <param name="rowDefinition10">The object to add to.</param>
    private static void Create159(FrameworkElementFactory rowDefinition10)
    {
        rowDefinition10.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text19));
    }

    /// <summary>Adds more to an object of an earlier method (line 2650 of the XAML).</summary>
    /// <param name="rowDefinition11">The object to add to.</param>
    private static void Create160(FrameworkElementFactory rowDefinition11)
    {
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text19));
    }

    /// <summary>Adds more to an object of an earlier method (line 2652 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create161(FrameworkElementFactory grid3)
    {
        var border12 = new FrameworkElementFactory(typeof(Border), "Highlight");
        border12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text14));
        border12.SetValue(Grid.ColumnSpanProperty, Int4);
        border12.SetValue(Grid.RowProperty, 0);
        border12.SetValue(Grid.RowSpanProperty, Int4);
        border12.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        border12.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextFF45D6FA));
        border12.SetValue(UIElement.OpacityProperty, 0.0);
        border12.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0011));
        grid3.AppendChild(border12);
        var border13 = new FrameworkElementFactory(typeof(Border), TextBackground);
        border13.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0100));
        border13.SetValue(Grid.ColumnSpanProperty, Int4);
        border13.SetValue(Grid.RowProperty, 1);
        border13.SetValue(Grid.RowSpanProperty, Int3);
        border13.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        border13.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextFFFFFFFF));
        border13.SetValue(UIElement.OpacityProperty, 1.0);
        border13.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(".5"));
        border13.SetValue(Border.BackgroundProperty, ThemeBuildSupport.Fresh(Create162));
        grid3.AppendChild(border13);
        var border14 = new FrameworkElementFactory(typeof(Border), TextBackgroundGradient);
        border14.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0100));
        border14.SetValue(Grid.ColumnSpanProperty, Int4);
        border14.SetValue(Grid.RowProperty, 1);
        border14.SetValue(Grid.RowSpanProperty, Int3);
        border14.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        border14.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#BF000000"));
        Create163(border14);
        grid3.AppendChild(border14);
        Create165(grid3);
    }

    /// <summary>Creates a value of a template that an animation changes (line 2653 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create162()
    {
        return ThemeBuildSupport.Unfrozen(ThemeBuildSupport.BrushOf("#FF1F3B53"));
    }

    /// <summary>Adds more to an object of an earlier method (line 2654 of the XAML).</summary>
    /// <param name="border14">The object to add to.</param>
    private static void Create163(FrameworkElementFactory border14)
    {
        border14.SetValue(UIElement.OpacityProperty, 1.0);
        border14.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(".5"));
        border14.SetValue(Border.BackgroundProperty, ThemeBuildSupport.Fresh(Create164));
    }

    /// <summary>Creates a value of a template that an animation changes (line 2655 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create164()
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

    /// <summary>Adds more to an object of an earlier method (line 2664 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create165(FrameworkElementFactory grid3)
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
        Create166(path22);
        grid3.AppendChild(path22);
        Create167(grid3);
    }

    /// <summary>Adds more to an object of an earlier method (line 2678 of the XAML).</summary>
    /// <param name="path22">The object to add to.</param>
    private static void Create166(FrameworkElementFactory path22)
    {
        path22.SetValue(Grid.ColumnProperty, 0);
        path22.SetValue(Grid.RowProperty, 1);
        path22.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#FF2F2F2F"));
        path22.SetValue(Shape.StretchProperty, Stretch.Fill);
        path22.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM1142675884305077L1174902384));
        path22.SetValue(Grid.ColumnSpanProperty, Int4);
        path22.SetValue(Grid.RowSpanProperty, Int3);
    }

    /// <summary>Adds more to an object of an earlier method (line 2679 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create167(FrameworkElementFactory grid3)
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
        border24.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        border24.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#B2FFFFFF"));
        border24.SetValue(UIElement.OpacityProperty, 0.0);
        border24.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("0,0,.5,.5"));
        grid3.AppendChild(border24);
    }

    /// <summary>Adds more to an object of an earlier method (line 2703 of the XAML).</summary>
    /// <param name="grid9">The object to add to.</param>
    private static void Create168(FrameworkElementFactory grid9)
    {
        var grid14 = new FrameworkElementFactory(typeof(Grid), TextPART_DisabledVisual);
        grid14.SetValue(UIElement.OpacityProperty, 0.0);
        grid14.SetValue(UIElement.IsHitTestVisibleProperty, false);
        grid14.SetValue(Grid.RowProperty, 0);
        grid14.SetValue(Grid.ColumnProperty, 0);
        grid14.SetValue(Grid.ColumnSpanProperty, Int2);
        var columnDefinition15 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition15.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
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
        Create169(grid14);
        grid9.AppendChild(grid14);
    }

    /// <summary>Adds more to an object of an earlier method (line 2714 of the XAML).</summary>
    /// <param name="grid14">The object to add to.</param>
    private static void Create169(FrameworkElementFactory grid14)
    {
        var popup19 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup19.SetBinding(Popup.PlacementTargetProperty, new Binding { ElementName = TextPART_TextBox });
        popup19.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup19.SetValue(Popup.StaysOpenProperty, false);
        popup19.SetValue(Popup.AllowsTransparencyProperty, true);
        grid14.AppendChild(popup19);
    }

    /// <summary>Adds more to an object of an earlier method (line 2724 of the XAML).</summary>
    /// <param name="controlTemplate7">The object to add to.</param>
    private static void Create170(ControlTemplate controlTemplate7)
    {
        var dataTrigger9 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = false };
        dataTrigger9.Setters.Add(
            new Setter(Control.ForegroundProperty, new Binding { Path = new(Control.ForegroundProperty), RelativeSource = RelativeSource.TemplatedParent }, TextPART_TextBox));
        controlTemplate7.Triggers.Add(dataTrigger9);
    }

    /// <summary>Creates top level resource 63 of the dictionary (line 2734 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create171()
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
        Create172(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2751 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create172(Style style1)
    {
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create173));
        var border4 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border4.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text13));
        border4.SetValue(UIElement.OpacityProperty, 1.0);
        var grid5 = new FrameworkElementFactory(typeof(Grid), "WatermarkContent");
        grid5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        grid5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        var border6 = new FrameworkElementFactory(typeof(Border), TextContentElement);
        border6.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        border6.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.Fresh(Create175));
        grid5.AppendChild(border6);
        var border7 = new FrameworkElementFactory(typeof(Border), "watermark_decorator");
        border7.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        border7.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.Fresh(Create175));
        var contentControl8 = new FrameworkElementFactory(typeof(ContentControl), "PART_Watermark");
        contentControl8.SetValue(UIElement.OpacityProperty, 0.0);
        contentControl8.SetValue(UIElement.FocusableProperty, false);
        contentControl8.SetValue(UIElement.IsHitTestVisibleProperty, false);
        contentControl8.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2));
        border7.AppendChild(contentControl8);
        grid5.AppendChild(border7);
        Create177(grid5);
        border4.AppendChild(grid5);
        grid3.AppendChild(border4);
        var controlTemplate2 = new ControlTemplate(typeof(DatePickerTextBox)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 2762 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create173()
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
        var visualStateGroup16 = Create174();
        return [visualStateGroup1, visualStateGroup9, visualStateGroup16];
    }

    /// <summary>Creates a part of a larger object (line 2788 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create174()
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

    /// <summary>Creates a value of a template that an animation changes (line 2814 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create175()
    {
        return new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF) };
    }

    /// <summary>Adds more to an object of an earlier method (line 2828 of the XAML).</summary>
    /// <param name="grid5">The object to add to.</param>
    private static void Create177(FrameworkElementFactory grid5)
    {
        var scrollViewer9 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text02));
        scrollViewer9.SetValue(Control.HorizontalContentAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        scrollViewer9.SetValue(Control.VerticalContentAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        grid5.AppendChild(scrollViewer9);
        var border10 = new FrameworkElementFactory(typeof(Border), "FocusVisual");
        border10.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextFF45D6FA));
        border10.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text13));
        border10.SetValue(UIElement.OpacityProperty, 0.0);
        border10.SetValue(UIElement.IsHitTestVisibleProperty, false);
        grid5.AppendChild(border10);
    }

    /// <summary>Creates top level resource 64 of the dictionary (line 2845 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create178()
    {
        var style1 = new Style();
        var border3 = new FrameworkElementFactory(typeof(Border));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), "ExpanderHeaderFocusVisualRectangle");
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text02));
        rectangle4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle4.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextBlack));
        rectangle4.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        rectangle4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border3.AppendChild(rectangle4);
        var controlTemplate2 = new ControlTemplate { VisualTree = border3 };
        var multiDataTrigger5 = new MultiDataTrigger();
        multiDataTrigger5.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger5.Setters.Add(new Setter(Shape.StrokeProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), "ExpanderHeaderFocusVisualRectangle"));
        controlTemplate2.Triggers.Add(multiDataTrigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 65 of the dictionary (line 2870 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create179()
    {
        var style1 = new Style(typeof(ToggleButton));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        grid4.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text192));
        grid4.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid4.AppendChild(columnDefinition6);
        var classicBorderDecorator7 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextBd);
        classicBorderDecorator7.SetValue(FrameworkElement.WidthProperty, Double19);
        classicBorderDecorator7.SetValue(FrameworkElement.HeightProperty, Double19);
        classicBorderDecorator7.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.None);
        classicBorderDecorator7.SetResourceReference(ClassicBorderDecorator.BackgroundProperty, SystemColors.ControlBrushKey);
        classicBorderDecorator7.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        classicBorderDecorator7.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        classicBorderDecorator7.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextArrow2);
        path8.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path8.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path8.SetValue(Shape.StrokeThicknessProperty, Double1_5);
        path8.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM115L455L815));
        classicBorderDecorator7.AppendChild(path8);
        grid4.AppendChild(classicBorderDecorator7);
        Create180(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create181(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2898 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create180(FrameworkElementFactory grid4)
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

    /// <summary>Adds more to an object of an earlier method (line 2907 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create181(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger9.Setters.Add(new Setter(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1,4.5  L 4.5,1  L 8,4.5"), TextArrow2));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.ThinRaised, TextBd));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger11.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.ThinPressed, TextBd));
        controlTemplate2.Triggers.Add(trigger11);
    }
}
