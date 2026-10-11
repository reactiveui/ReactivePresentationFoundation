// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Classic/Themes/Classic.xaml.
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

/// <summary>Part 14 of the theme dictionary themes/classic: instance methods that create its resources.</summary>
internal sealed partial class ClassicDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 5639 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create303(FrameworkElementFactory grid3)
    {
        var rectangle9 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle9.SetValue(Grid.RowProperty, 1);
        rectangle9.SetValue(Shape.FillProperty, (Brush)_resources[Text413]!);
        grid3.AppendChild(rectangle9);
        var track10 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track10.SetValue(Grid.RowProperty, 1);
        track10.SetValue(Track.IsDirectionReversedProperty, true);
        var repeatButton11 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text417]!);
        repeatButton11.SetValue(ButtonBase.CommandProperty, ScrollBar.PageUpCommand);
        var repeatButton12 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton12.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text417]!);
        repeatButton12.SetValue(ButtonBase.CommandProperty, ScrollBar.PageDownCommand);
        var thumb13 = new FrameworkElementFactory(typeof(Thumb));
        thumb13.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text418]!);
        track10.AppendChild(repeatButton11);
        track10.AppendChild(repeatButton12);
        track10.AppendChild(thumb13);
        grid3.AppendChild(track10);
        var viewbox14 = new FrameworkElementFactory(typeof(Viewbox));
        viewbox14.SetValue(Viewbox.StretchProperty, Stretch.Fill);
        viewbox14.SetValue(Grid.RowProperty, Int2);
        var repeatButton15 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton15.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text414]!);
        repeatButton15.SetResourceReference(FrameworkElement.HeightProperty, SystemParameters.VerticalScrollBarButtonHeightKey);
        repeatButton15.SetResourceReference(FrameworkElement.MinWidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        repeatButton15.SetValue(ButtonBase.CommandProperty, ScrollBar.LineDownCommand);
        repeatButton15.SetValue(ContentControl.ContentProperty, TextM00L354L70Z);
        viewbox14.AppendChild(repeatButton15);
        grid3.AppendChild(viewbox14);
    }

    /// <summary>Adds more to an object of an earlier method (line 5671 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create304(Style style1)
    {
        var trigger9 = new Trigger { Property = ScrollBar.OrientationProperty, Value = Orientation.Horizontal };
        trigger9.Setters.Add(new Setter(FrameworkElement.WidthProperty, double.NaN));
        trigger9.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        trigger9.Setters.Add(new Setter(FrameworkElement.HeightProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarHeightKey)));
        trigger9.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarHeightKey)));
        var grid11 = new FrameworkElementFactory(typeof(Grid));
        grid11.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var columnDefinition12 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition12.SetResourceReference(ColumnDefinition.MaxWidthProperty, SystemParameters.HorizontalScrollBarButtonWidthKey);
        grid11.AppendChild(columnDefinition12);
        var columnDefinition13 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition13.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("0.00001*"));
        grid11.AppendChild(columnDefinition13);
        var columnDefinition14 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition14.SetResourceReference(ColumnDefinition.MaxWidthProperty, SystemParameters.HorizontalScrollBarButtonWidthKey);
        grid11.AppendChild(columnDefinition14);
        var viewbox15 = new FrameworkElementFactory(typeof(Viewbox));
        viewbox15.SetValue(Viewbox.StretchProperty, Stretch.Fill);
        var repeatButton16 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton16.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text414]!);
        repeatButton16.SetResourceReference(FrameworkElement.WidthProperty, SystemParameters.HorizontalScrollBarButtonWidthKey);
        repeatButton16.SetResourceReference(FrameworkElement.MinHeightProperty, SystemParameters.HorizontalScrollBarHeightKey);
        repeatButton16.SetValue(ButtonBase.CommandProperty, ScrollBar.LineLeftCommand);
        repeatButton16.SetValue(ContentControl.ContentProperty, "M 0 4 L 4 8 L 4 0 Z");
        viewbox15.AppendChild(repeatButton16);
        grid11.AppendChild(viewbox15);
        var rectangle17 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle17.SetValue(Grid.ColumnProperty, 1);
        Create305(rectangle17);
        grid11.AppendChild(rectangle17);
        Create306(grid11);
        var controlTemplate10 = new ControlTemplate(typeof(ScrollBar)) { VisualTree = grid11 };
        trigger9.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate10));
        style1.Triggers.Add(trigger9);
    }

    /// <summary>Adds more to an object of an earlier method (line 5697 of the XAML).</summary>
    /// <param name="rectangle17">The object to add to.</param>
    private void Create305(FrameworkElementFactory rectangle17)
    {
        rectangle17.SetValue(Shape.FillProperty, (Brush)_resources[Text413]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 5699 of the XAML).</summary>
    /// <param name="grid11">The object to add to.</param>
    private void Create306(FrameworkElementFactory grid11)
    {
        var track18 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track18.SetValue(Grid.ColumnProperty, 1);
        var repeatButton19 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton19.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text415]!);
        repeatButton19.SetValue(ButtonBase.CommandProperty, ScrollBar.PageLeftCommand);
        var repeatButton20 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton20.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text415]!);
        repeatButton20.SetValue(ButtonBase.CommandProperty, ScrollBar.PageRightCommand);
        var thumb21 = new FrameworkElementFactory(typeof(Thumb));
        thumb21.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text418]!);
        track18.AppendChild(repeatButton19);
        track18.AppendChild(repeatButton20);
        track18.AppendChild(thumb21);
        grid11.AppendChild(track18);
        var viewbox22 = new FrameworkElementFactory(typeof(Viewbox));
        viewbox22.SetValue(Viewbox.StretchProperty, Stretch.Fill);
        viewbox22.SetValue(Grid.ColumnProperty, Int2);
        var repeatButton23 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton23.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text414]!);
        repeatButton23.SetResourceReference(FrameworkElement.WidthProperty, SystemParameters.HorizontalScrollBarButtonWidthKey);
        repeatButton23.SetResourceReference(FrameworkElement.MinHeightProperty, SystemParameters.HorizontalScrollBarHeightKey);
        repeatButton23.SetValue(ButtonBase.CommandProperty, ScrollBar.LineRightCommand);
        repeatButton23.SetValue(ContentControl.ContentProperty, "M 0 0 L 0 8 L 4 4 Z");
        viewbox22.AppendChild(repeatButton23);
        grid11.AppendChild(viewbox22);
    }

    /// <summary>Creates top level resource 141 of the dictionary (line 6100 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create327()
    {
        var style1 = new Style(typeof(Slider));
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.WidthProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid4.AppendChild(columnDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        rowDefinition7.SetValue(RowDefinition.MinHeightProperty, new TemplateBindingExtension(FrameworkElement.MinHeightProperty));
        grid4.AppendChild(rowDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition8.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition8);
        var tickBar9 = new FrameworkElementFactory(typeof(TickBar), TextTopTick);
        tickBar9.SetValue(TickBar.PlacementProperty, TickBarPlacement.Top);
        tickBar9.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        tickBar9.SetValue(FrameworkElement.HeightProperty, Double4);
        tickBar9.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grid4.AppendChild(tickBar9);
        Create328(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(Slider)) { VisualTree = border3 };
        Create330(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create331(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6143 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create328(FrameworkElementFactory grid4)
    {
        var classicBorderDecorator10 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextTrackBackground);
        classicBorderDecorator10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text00012));
        classicBorderDecorator10.SetValue(FrameworkElement.HeightProperty, Double4);
        classicBorderDecorator10.SetValue(Grid.RowProperty, 1);
        classicBorderDecorator10.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Sunken);
        classicBorderDecorator10.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        classicBorderDecorator10.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2));
        var canvas11 = new FrameworkElementFactory(typeof(Canvas));
        canvas11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text23));
        var rectangle12 = new FrameworkElementFactory(typeof(Rectangle), TextPART_SelectionRange);
        rectangle12.SetResourceReference(Shape.FillProperty, SystemColors.HighlightBrushKey);
        rectangle12.SetValue(FrameworkElement.HeightProperty, Double4);
        rectangle12.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        canvas11.AppendChild(rectangle12);
        classicBorderDecorator10.AppendChild(canvas11);
        grid4.AppendChild(classicBorderDecorator10);
        var track13 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track13.SetValue(Grid.RowProperty, 1);
        var repeatButton14 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton14.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text423]!);
        repeatButton14.SetValue(ButtonBase.CommandProperty, Slider.DecreaseLarge);
        var repeatButton15 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton15.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text423]!);
        repeatButton15.SetValue(ButtonBase.CommandProperty, Slider.IncreaseLarge);
        var thumb16 = new FrameworkElementFactory(typeof(Thumb), TextThumb);
        thumb16.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text424]!);
        track13.AppendChild(repeatButton14);
        track13.AppendChild(repeatButton15);
        track13.AppendChild(thumb16);
        grid4.AppendChild(track13);
        Create329(grid4);
    }

    /// <summary>Adds more to an object of an earlier method (line 6206 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create330(ControlTemplate controlTemplate2)
    {
        var trigger10 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.TopLeft };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextTopTick));
        trigger10.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text426]!, TextThumb));
        trigger10.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,3,0,0"), TextTrackBackground));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.BottomRight };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextBottomTick));
        trigger11.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text433]!, TextThumb));
        trigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,0,3"), TextTrackBackground));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.Both };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextTopTick));
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextBottomTick));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = Slider.IsSelectionRangeEnabledProperty, Value = true };
        trigger13.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_SelectionRange));
        controlTemplate2.Triggers.Add(trigger13);
    }

    /// <summary>Adds more to an object of an earlier method (line 6251 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create331(Style style1)
    {
        var trigger10 = new Trigger { Property = Slider.OrientationProperty, Value = Orientation.Vertical };
        var border12 = new FrameworkElementFactory(typeof(Border));
        border12.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border12.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border12.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border12.SetValue(FrameworkElement.HeightProperty, new TemplateBindingExtension(FrameworkElement.HeightProperty));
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
        var rowDefinition17 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition17.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid13.AppendChild(rowDefinition17);
        var tickBar18 = new FrameworkElementFactory(typeof(TickBar), TextLeftTick);
        tickBar18.SetValue(TickBar.PlacementProperty, TickBarPlacement.Left);
        tickBar18.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        tickBar18.SetValue(FrameworkElement.WidthProperty, Double4);
        tickBar18.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grid13.AppendChild(tickBar18);
        var classicBorderDecorator19 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextTrackBackground);
        classicBorderDecorator19.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,1,0"));
        Create332(classicBorderDecorator19);
        grid13.AppendChild(classicBorderDecorator19);
        Create333(grid13);
        border12.AppendChild(grid13);
        var controlTemplate11 = new ControlTemplate(typeof(Slider)) { VisualTree = border12 };
        Create334(controlTemplate11);
        trigger10.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate11));
        style1.Triggers.Add(trigger10);
    }

    /// <summary>Adds more to an object of an earlier method (line 6315 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private void Create333(FrameworkElementFactory grid13)
    {
        var track20 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track20.SetValue(Grid.ColumnProperty, 1);
        var repeatButton21 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton21.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text423]!);
        repeatButton21.SetValue(ButtonBase.CommandProperty, Slider.DecreaseLarge);
        var repeatButton22 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton22.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text423]!);
        repeatButton22.SetValue(ButtonBase.CommandProperty, Slider.IncreaseLarge);
        var thumb23 = new FrameworkElementFactory(typeof(Thumb), TextThumb);
        thumb23.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text440]!);
        track20.AppendChild(repeatButton21);
        track20.AppendChild(repeatButton22);
        track20.AppendChild(thumb23);
        grid13.AppendChild(track20);
        var tickBar24 = new FrameworkElementFactory(typeof(TickBar), TextRightTick);
        tickBar24.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        tickBar24.SetValue(TickBar.PlacementProperty, TickBarPlacement.Right);
        tickBar24.SetValue(FrameworkElement.WidthProperty, Double4);
        tickBar24.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        tickBar24.SetValue(Grid.ColumnProperty, Int2);
        tickBar24.SetValue(Grid.RowSpanProperty, Int3);
        grid13.AppendChild(tickBar24);
    }

    /// <summary>Adds more to an object of an earlier method (line 6347 of the XAML).</summary>
    /// <param name="controlTemplate11">The object to add to.</param>
    private void Create334(ControlTemplate controlTemplate11)
    {
        var trigger20 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.TopLeft };
        trigger20.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextLeftTick));
        trigger20.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text441]!, TextThumb));
        trigger20.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,0,0,0"), TextTrackBackground));
        controlTemplate11.Triggers.Add(trigger20);
        var trigger21 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.BottomRight };
        trigger21.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextRightTick));
        trigger21.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text448]!, TextThumb));
        trigger21.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,3,0"), TextTrackBackground));
        controlTemplate11.Triggers.Add(trigger21);
        var trigger22 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.Both };
        trigger22.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextLeftTick));
        trigger22.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextRightTick));
        controlTemplate11.Triggers.Add(trigger22);
        var trigger23 = new Trigger { Property = Slider.IsSelectionRangeEnabledProperty, Value = true };
        trigger23.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_SelectionRange));
        controlTemplate11.Triggers.Add(trigger23);
    }

    /// <summary>Creates top level resource 147 of the dictionary (line 6664 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create344()
    {
        var style1 = new Style(typeof(TabItem));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text481]!));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("12,2,12,2")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch));
        var classicBorderDecorator3 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextClassicBorder);
        classicBorderDecorator3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.TabTop);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter4.SetBinding(
            FrameworkElement.HorizontalAlignmentProperty,
            new Binding { Path = new(Control.HorizontalContentAlignmentProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ItemsControl) } });
        contentPresenter4.SetBinding(
            FrameworkElement.VerticalAlignmentProperty,
            new Binding { Path = new(Control.VerticalContentAlignmentProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ItemsControl) } });
        contentPresenter4.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter4.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter4.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        classicBorderDecorator3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(TabItem)) { VisualTree = classicBorderDecorator3 };
        var trigger5 = new Trigger { Property = TabItem.IsSelectedProperty, Value = true };
        trigger5.Setters.Add(new Setter(Panel.ZIndexProperty, 1));
        controlTemplate2.Triggers.Add(trigger5);
        Create345(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 149 of the dictionary (line 6785 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create349()
    {
        var style1 = new Style(typeof(TextBoxBase));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text13)));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var classicBorderDecorator3 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextBd);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Sunken);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        classicBorderDecorator3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(TextBoxBase)) { VisualTree = classicBorderDecorator3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(ClassicBorderDecorator.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        var multiDataTrigger6 = new MultiDataTrigger();
        multiDataTrigger6.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger6.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(UIElement.IsKeyboardFocusedProperty), RelativeSource = RelativeSource.Self }, Value = true });
        Create350(multiDataTrigger6);
        controlTemplate2.Triggers.Add(multiDataTrigger6);
        Create351(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create352(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6834 of the XAML).</summary>
    /// <param name="multiDataTrigger6">The object to add to.</param>
    private void Create350(MultiDataTrigger multiDataTrigger6)
    {
        multiDataTrigger6.Setters.Add(new Setter(ClassicBorderDecorator.BorderThicknessProperty, (Thickness)_resources[Text486]!, TextBd));
    }

    /// <summary>Creates top level resource 150 of the dictionary (line 6871 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create353()
    {
        var style1 = new Style(typeof(PasswordBox));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, ThemeBuildSupport.FontFamilyOf("Times New Roman")));
        style1.Setters.Add(new Setter(PasswordBox.PasswordCharProperty, '\u25cf'));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text13)));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var classicBorderDecorator3 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextBd);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Sunken);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        classicBorderDecorator3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        classicBorderDecorator3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(PasswordBox)) { VisualTree = classicBorderDecorator3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(ClassicBorderDecorator.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        Create354(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create355(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6920 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create354(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger6 = new MultiDataTrigger();
        multiDataTrigger6.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger6.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(UIElement.IsKeyboardFocusedProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger6.Setters.Add(new Setter(ClassicBorderDecorator.BorderThicknessProperty, (Thickness)_resources[Text486]!, TextBd));
        controlTemplate2.Triggers.Add(multiDataTrigger6);
        var multiDataTrigger7 = new MultiDataTrigger();
        multiDataTrigger7.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger7.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger7.Setters.Add(new Setter(ClassicBorderDecorator.BorderBrushProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TextBd));
        controlTemplate2.Triggers.Add(multiDataTrigger7);
    }

    /// <summary>Creates top level resource 151 of the dictionary (line 6964 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create356()
    {
        return new(typeof(TextBox), (Style)_resources[typeof(TextBoxBase)]!);
    }

    /// <summary>Creates top level resource 152 of the dictionary (line 6971 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create357()
    {
        var style1 = new Style(typeof(RichTextBox), (Style)_resources[typeof(TextBoxBase)]!);
        style1.Resources.Add(typeof(FlowDocument), Create358());
        style1.Resources.Add(typeof(Hyperlink), Create359());
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double10));
        return style1;
    }

    /// <summary>Creates a resource of a local dictionary (line 6980 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create359()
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

    /// <summary>Creates top level resource 175 of the dictionary (line 7161 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create382()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text495]!));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 1.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 1.0));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,2,2")));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 176 of the dictionary (line 7182 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create383()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text499]!, TextBd));
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text497]!, TextBd));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text499]!, TextBd));
        Create384(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        Create385(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7230 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private void Create384(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text497]!, TextBd));
    }

    /// <summary>Adds more to an object of an earlier method (line 7234 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create385(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text504]!, TextBd));
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text503]!, TextBd));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger8.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 177 of the dictionary (line 7253 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create386()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger5.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text499]!));
        trigger5.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text501]!));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger6.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text499]!));
        Create387(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        Create388(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7297 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private void Create387(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text497]!));
    }

    /// <summary>Adds more to an object of an earlier method (line 7300 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create388(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text499]!));
        trigger7.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text497]!));
        controlTemplate2.Triggers.Add(trigger7);
        var multiTrigger8 = new MultiTrigger();
        multiTrigger8.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger8.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger8.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text504]!));
        multiTrigger8.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text503]!));
        controlTemplate2.Triggers.Add(multiTrigger8);
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = UIElement.IsKeyboardFocusedProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger9.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text504]!));
        multiTrigger9.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text503]!));
        controlTemplate2.Triggers.Add(multiTrigger9);
        var trigger10 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text504]!));
        trigger10.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text503]!));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 178 of the dictionary (line 7348 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create389()
    {
        return new(typeof(CheckBox), (Style)_resources[ToolBar.ToggleButtonStyleKey]!);
    }

    /// <summary>Creates top level resource 179 of the dictionary (line 7351 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create390()
    {
        return new(typeof(RadioButton), (Style)_resources[ToolBar.ToggleButtonStyleKey]!);
    }

    /// <summary>Creates top level resource 180 of the dictionary (line 7356 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create391()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, double.NaN));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Press));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition5.SetValue(DefinitionBase.SharedSizeGroupProperty, "ComboBoxButton");
        grid3.AppendChild(columnDefinition5);
        var border6 = new FrameworkElementFactory(typeof(Border), TextChrome);
        border6.SetValue(Grid.ColumnProperty, 1);
        border6.SetValue(FrameworkElement.WidthProperty, Double13);
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border6.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border6.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextArrowDownPath);
        path7.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 2.5 0 L 8.5 0 L 5.5 3 Z"));
        path7.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("black"));
        path7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border6.AppendChild(path7);
        grid3.AppendChild(border6);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = grid3 };
        Create392(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7393 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create392(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger8.Setters.Add(new Setter(Border.BorderBrushProperty, null, TextChrome));
        controlTemplate2.Triggers.Add(trigger8);
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = false });
        multiTrigger9.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text497]!, TextChrome));
        controlTemplate2.Triggers.Add(multiTrigger9);
        var trigger10 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text504]!, TextChrome));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger11.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text503]!, TextChrome));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text493]!, TextArrowDownPath));
        controlTemplate2.Triggers.Add(trigger12);
        var multiDataTrigger13 = new MultiDataTrigger();
        multiDataTrigger13.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger13.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger13.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), TextArrowDownPath));
        multiDataTrigger13.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), TextChrome));
        controlTemplate2.Triggers.Add(multiDataTrigger13);
    }

    /// <summary>Creates top level resource 181 of the dictionary (line 7446 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create393()
    {
        var style1 = new Style(typeof(ComboBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text10)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text02)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double18));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Grid.IsSharedSizeScopeProperty, true);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid4.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition6.SetValue(DefinitionBase.SharedSizeGroupProperty, "ComboBoxButton");
        grid4.AppendChild(columnDefinition6);
        var border7 = new FrameworkElementFactory(typeof(Border), TextBackground);
        Create394(border7);
        grid4.AppendChild(border7);
        Create395(grid4);
        grid3.AppendChild(grid4);
        Create397(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ComboBox)) { VisualTree = grid3 };
        Create399(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7490 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create395(FrameworkElementFactory grid4)
    {
        var border8 = new FrameworkElementFactory(typeof(Border), "SelectedContentBorder");
        border8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,1,2"));
        var contentPresenter9 = new FrameworkElementFactory(typeof(ContentPresenter), "ContentSite");
        contentPresenter9.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemProperty));
        contentPresenter9.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemTemplateProperty));
        contentPresenter9.SetValue(ContentPresenter.ContentTemplateSelectorProperty, new TemplateBindingExtension(ItemsControl.ItemTemplateSelectorProperty));
        contentPresenter9.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter9.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border8.AppendChild(contentPresenter9);
        grid4.AppendChild(border8);
        var border10 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border10.SetValue(Grid.ColumnSpanProperty, Int2);
        border10.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border10.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        grid4.AppendChild(border10);
        var toggleButton11 = new FrameworkElementFactory(typeof(ToggleButton), TextDropDownButton);
        toggleButton11.SetValue(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextWhite));
        toggleButton11.SetValue(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        toggleButton11.SetValue(Grid.ColumnSpanProperty, Int2);
        toggleButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text534]!);
        toggleButton11.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(ComboBox.IsDropDownOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        grid4.AppendChild(toggleButton11);
        var textBox12 = new FrameworkElementFactory(typeof(TextBox), TextPART_EditableTextBox);
        textBox12.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        textBox12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,1,0,1"));
        Create396(textBox12);
        grid4.AppendChild(textBox12);
    }

    /// <summary>Adds more to an object of an earlier method (line 7510 of the XAML).</summary>
    /// <param name="textBox12">The object to add to.</param>
    private void Create396(FrameworkElementFactory textBox12)
    {
        textBox12.SetValue(FrameworkElement.MinHeightProperty, Double18);
        textBox12.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text110]!);
        textBox12.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        textBox12.SetBinding(TextBoxBase.IsReadOnlyProperty, new Binding { Path = new(ComboBox.IsReadOnlyProperty), RelativeSource = RelativeSource.TemplatedParent });
        textBox12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
    }

    /// <summary>Adds more to an object of an earlier method (line 7519 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create397(FrameworkElementFactory grid3)
    {
        var popup8 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup8.SetValue(Popup.AllowsTransparencyProperty, true);
        popup8.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup8.SetValue(UIElement.FocusableProperty, false);
        popup8.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        var systemDropShadowChrome9 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome9.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent2));
        systemDropShadowChrome9.SetValue(FrameworkElement.MinWidthProperty, new TemplateBindingExtension(FrameworkElement.ActualWidthProperty));
        systemDropShadowChrome9.SetValue(FrameworkElement.MaxHeightProperty, new TemplateBindingExtension(ComboBox.MaxDropDownHeightProperty));
        var border10 = new FrameworkElementFactory(typeof(Border), TextDropDownBorder);
        border10.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border10.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        border10.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text505]!);
        var scrollViewer11 = new FrameworkElementFactory(typeof(ScrollViewer), TextDropDownScrollViewer);
        var grid12 = new FrameworkElementFactory(typeof(Grid));
        grid12.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas13 = new FrameworkElementFactory(typeof(Canvas));
        canvas13.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas13.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas13.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas13.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle14 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle14.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextDropDownBorder });
        rectangle14.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextDropDownBorder });
        rectangle14.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextDropDownBorder });
        canvas13.AppendChild(rectangle14);
        grid12.AppendChild(canvas13);
        var itemsPresenter15 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        Create398(itemsPresenter15);
        grid12.AppendChild(itemsPresenter15);
        scrollViewer11.AppendChild(grid12);
        border10.AppendChild(scrollViewer11);
        systemDropShadowChrome9.AppendChild(border10);
        popup8.AppendChild(systemDropShadowChrome9);
        grid3.AppendChild(popup8);
    }

    /// <summary>Adds more to an object of an earlier method (line 7550 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create399(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger8.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        trigger8.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text491]!, TextBackground));
        trigger8.Setters.Add(new Setter(Grid.ColumnSpanProperty, Int2, TextBackground));
        trigger8.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text493]!, TextBorder));
        controlTemplate2.Triggers.Add(trigger8);
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = UIElement.IsKeyboardFocusWithinProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = ComboBox.IsDropDownOpenProperty, Value = false });
        multiTrigger9.Conditions.Add(new Condition { Property = ComboBox.IsEditableProperty, Value = false });
        multiTrigger9.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), "SelectedContentBorder"));
        controlTemplate2.Triggers.Add(multiTrigger9);
        var trigger10 = new Trigger { Property = ComboBox.IsEditableProperty, Value = true };
        trigger10.Setters.Add(new Setter(Control.BackgroundProperty, null, TextDropDownButton));
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "ContentSite"));
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_EditableTextBox));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger11.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text499]!, TextDropDownButton));
        trigger11.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text497]!, TextDropDownButton));
        trigger11.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text499]!, TextBorder));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsKeyboardFocusWithinProperty, Value = true };
        trigger12.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text499]!, TextDropDownButton));
        trigger12.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text497]!, TextDropDownButton));
        trigger12.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text499]!, TextBorder));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        Create400(trigger13);
        controlTemplate2.Triggers.Add(trigger13);
        Create401(controlTemplate2);
    }

    /// <summary>Creates top level resource 182 of the dictionary (line 7677 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create402()
    {
        var style1 = new Style(typeof(TextBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text10)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double18));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        scrollViewer4.SetValue(FrameworkElement.MinHeightProperty, Double18);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(TextBox)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text491]!, TextBorder));
        trigger5.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text493]!, TextBorder));
        controlTemplate2.Triggers.Add(trigger5);
        Create403(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }
}
