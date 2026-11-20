// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero/themes/Aero.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 14 of the theme dictionary themes/aero.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class AeroNormalColorDictionary
{
    /// <summary>Creates top level resource 102 of the dictionary (line 3299 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create224()
    {
        var style1 = new Style(typeof(ListView));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text285]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf("#FF042271")));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var listBoxChrome3 = new FrameworkElementFactory(typeof(ListBoxChrome), TextBd);
        listBoxChrome3.SetValue(ListBoxChrome.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        listBoxChrome3.SetValue(ListBoxChrome.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        listBoxChrome3.SetValue(ListBoxChrome.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        listBoxChrome3.SetValue(ListBoxChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        listBoxChrome3.SetValue(ListBoxChrome.RenderFocusedProperty, new TemplateBindingExtension(UIElement.IsKeyboardFocusWithinProperty));
        listBoxChrome3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer));
        scrollViewer4.SetResourceReference(FrameworkElement.StyleProperty, GridView.GridViewScrollViewerStyleKey);
        scrollViewer4.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        scrollViewer4.AppendChild(itemsPresenter5);
        listBoxChrome3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(ListView)) { VisualTree = listBoxChrome3 };
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(ListBoxChrome.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
        controlTemplate2.Triggers.Add(trigger6);
        Create204(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 108 of the dictionary (line 3415 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create231()
    {
        var style1 = new Style(typeof(ListViewItem));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text327]!));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text00012)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("5,2,5,2")));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text2));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var border4 = new FrameworkElementFactory(typeof(Border), TextInnerBorder);
        border4.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text1));
        border4.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        var grid5 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.MaxHeightProperty, Double11);
        grid5.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        grid5.AppendChild(rowDefinition7);
        var rectangle8 = new FrameworkElementFactory(typeof(Rectangle), TextUpperHighlight);
        rectangle8.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        rectangle8.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#75FFFFFF"));
        grid5.AppendChild(rectangle8);
        var gridViewRowPresenter9 = new FrameworkElementFactory(typeof(GridViewRowPresenter));
        Create232(gridViewRowPresenter9);
        grid5.AppendChild(gridViewRowPresenter9);
        border4.AppendChild(grid5);
        border3.AppendChild(border4);
        var controlTemplate2 = new ControlTemplate(typeof(ListViewItem)) { VisualTree = border3 };
        Create233(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3458 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create233(ControlTemplate controlTemplate2)
    {
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text329]!));
        trigger10.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FFCCF0FF")));
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextUpperHighlight));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true };
        trigger11.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text332]!));
        trigger11.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FF98DDFB")));
        trigger11.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(Text80FFFFFF), TextInnerBorder));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextUpperHighlight));
        trigger11.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#40FFFFFF"), TextUpperHighlight));
        controlTemplate2.Triggers.Add(trigger11);
        var multiTrigger12 = new MultiTrigger();
        multiTrigger12.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger12.Conditions.Add(new Condition { Property = Selector.IsSelectionActiveProperty, Value = false });
        multiTrigger12.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text338]!));
        multiTrigger12.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FFCFCFCF")));
        controlTemplate2.Triggers.Add(multiTrigger12);
        var multiTrigger13 = new MultiTrigger();
        multiTrigger13.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger13.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger13.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text335]!));
        multiTrigger13.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FF98DDFB")));
        controlTemplate2.Triggers.Add(multiTrigger13);
        var trigger14 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger14.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger14);
    }

    /// <summary>Creates top level resource 110 of the dictionary (line 3539 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create235()
    {
        var style1 = new Style(typeof(Menu));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text349]!));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.MenuFontFamilyKey)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.MenuFontSizeKey)));
        style1.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.MenuFontStyleKey)));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.MenuFontWeightKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var itemsPresenter4 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(itemsPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(Menu)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 117 of the dictionary (line 3583 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create242()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, (Brush)_resources[Text362]!);
        border2.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextFF959595));
        border2.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextF1F1F1));
        rectangle4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle4.SetValue(FrameworkElement.WidthProperty, Double28);
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        rectangle4.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle4.SetValue(Rectangle.RadiusYProperty, Double2);
        grid3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle5.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text30202));
        rectangle5.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextE2E3E3));
        grid3.AppendChild(rectangle5);
        var rectangle6 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle6.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle6.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("31,2,0,2"));
        rectangle6.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite));
        grid3.AppendChild(rectangle6);
        var contentPresenter7 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter7.SetValue(Grid.ColumnSpanProperty, Int2);
        contentPresenter7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text102));
        grid3.AppendChild(contentPresenter7);
        border2.AppendChild(grid3);
        return new(typeof(ContentControl)) { VisualTree = border2 };
    }

    /// <summary>Creates top level resource 119 of the dictionary (line 3673 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create246()
    {
        var style1 = new Style(typeof(ScrollViewer));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid3.AppendChild(columnDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid3.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition7);
        var border8 = new FrameworkElementFactory(typeof(Border));
        border8.SetValue(Grid.RowProperty, 1);
        border8.SetValue(Grid.ColumnProperty, 0);
        var scrollContentPresenter9 = new FrameworkElementFactory(typeof(ScrollContentPresenter));
        scrollContentPresenter9.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        scrollContentPresenter9.SetValue(ScrollContentPresenter.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        border8.AppendChild(scrollContentPresenter9);
        grid3.AppendChild(border8);
        var repeatButton10 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text366]!);
        repeatButton10.SetValue(Grid.RowProperty, 0);
        Create247(repeatButton10);
        grid3.AppendChild(repeatButton10);
        Create248(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3696 of the XAML).</summary>
    /// <param name="repeatButton10">The object to add to.</param>
    private void Create247(FrameworkElementFactory repeatButton10)
    {
        repeatButton10.SetValue(Grid.ColumnProperty, 0);
        repeatButton10.SetValue(ButtonBase.CommandProperty, ScrollBar.LineUpCommand);
        repeatButton10.SetBinding(ButtonBase.CommandTargetProperty, new Binding { RelativeSource = RelativeSource.TemplatedParent });
        repeatButton10.SetValue(UIElement.FocusableProperty, false);
        var binding12 = new Binding { Path = new(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding13 = new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding14 = new Binding { Path = new(ScrollViewer.ExtentHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding15 = new Binding { Path = new(ScrollViewer.ViewportHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding11 = new MultiBinding { FallbackValue = "Visibility.Collapsed", Converter = (IMultiValueConverter)_resources[Text353]!, ConverterParameter = Text02 };
        multiBinding11.Bindings.Add(binding12);
        multiBinding11.Bindings.Add(binding13);
        multiBinding11.Bindings.Add(binding14);
        multiBinding11.Bindings.Add(binding15);
        repeatButton10.SetBinding(UIElement.VisibilityProperty, multiBinding11);
        var path16 = new FrameworkElementFactory(typeof(ShapePath));
        path16.SetResourceReference(Shape.FillProperty, SystemColors.MenuTextBrushKey);
        path16.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text356]!);
        repeatButton10.AppendChild(path16);
    }

    /// <summary>Adds more to an object of an earlier method (line 3720 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create248(FrameworkElementFactory grid3)
    {
        var repeatButton11 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text366]!);
        repeatButton11.SetValue(Grid.RowProperty, Int2);
        repeatButton11.SetValue(Grid.ColumnProperty, 0);
        repeatButton11.SetValue(ButtonBase.CommandProperty, ScrollBar.LineDownCommand);
        repeatButton11.SetBinding(ButtonBase.CommandTargetProperty, new Binding { RelativeSource = RelativeSource.TemplatedParent });
        repeatButton11.SetValue(UIElement.FocusableProperty, false);
        var binding13 = new Binding { Path = new(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding14 = new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding15 = new Binding { Path = new(ScrollViewer.ExtentHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding16 = new Binding { Path = new(ScrollViewer.ViewportHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding12 = new MultiBinding { FallbackValue = "Visibility.Collapsed", Converter = (IMultiValueConverter)_resources[Text353]!, ConverterParameter = "100" };
        multiBinding12.Bindings.Add(binding13);
        multiBinding12.Bindings.Add(binding14);
        multiBinding12.Bindings.Add(binding15);
        multiBinding12.Bindings.Add(binding16);
        repeatButton11.SetBinding(UIElement.VisibilityProperty, multiBinding12);
        var path17 = new FrameworkElementFactory(typeof(ShapePath));
        path17.SetResourceReference(Shape.FillProperty, SystemColors.MenuTextBrushKey);
        path17.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text354]!);
        repeatButton11.AppendChild(path17);
        grid3.AppendChild(repeatButton11);
    }

    /// <summary>Creates top level resource 123 of the dictionary (line 3794 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create252()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle), TextOuterBorder);
        rectangle3.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle3.SetValue(Rectangle.RadiusYProperty, Double2);
        grid2.AppendChild(rectangle3);
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextBg);
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        rectangle4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        rectangle4.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        rectangle4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle4.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle4.SetValue(Rectangle.RadiusYProperty, 1.0);
        grid2.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextInnerBorder);
        rectangle5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        grid2.AppendChild(rectangle5);
        var dockPanel6 = new FrameworkElementFactory(typeof(DockPanel));
        var contentPresenter7 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        contentPresenter7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter7.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        contentPresenter7.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel6.AppendChild(contentPresenter7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextGlyphPanel);
        path8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("7,0,0,0"));
        path8.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        path8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        Create253(path8);
        dockPanel6.AppendChild(path8);
        Create254(dockPanel6);
        grid2.AppendChild(dockPanel6);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid2 };
        Create255(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3816 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private void Create253(FrameworkElementFactory path8)
    {
        path8.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path8.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path8.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text360]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 3831 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create255(ControlTemplate controlTemplate1)
    {
        var trigger9 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger11.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(Text90717070), TextBg));
        trigger11.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(Text50FFFFFF), TextOuterBorder));
        trigger11.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(Text50FFFFFF), TextInnerBorder));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger12.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextE0717070), TextBg));
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text379]!, TextBg));
        trigger12.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(Text50747272), TextInnerBorder));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextFF9A9A9A)));
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(Text848589), TextGlyphPanel));
        controlTemplate1.Triggers.Add(trigger13);
    }

    /// <summary>Creates top level resource 124 of the dictionary (line 3881 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create256()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle), TextOuterBorder);
        rectangle3.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle3.SetValue(Rectangle.RadiusYProperty, Double2);
        grid2.AppendChild(rectangle3);
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextBg);
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        rectangle4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        rectangle4.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        rectangle4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle4.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle4.SetValue(Rectangle.RadiusYProperty, 1.0);
        grid2.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextInnerBorder);
        rectangle5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        grid2.AppendChild(rectangle5);
        var dockPanel6 = new FrameworkElementFactory(typeof(DockPanel));
        var contentPresenter7 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        contentPresenter7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter7.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        contentPresenter7.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel6.AppendChild(contentPresenter7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextGlyphPanel);
        path8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("7,0,0,0"));
        path8.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        path8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        Create253(path8);
        dockPanel6.AppendChild(path8);
        Create254(dockPanel6);
        grid2.AppendChild(dockPanel6);
        Create259(grid2);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid2 };
        Create261(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3917 of the XAML).</summary>
    /// <param name="grid2">The object to add to.</param>
    private void Create259(FrameworkElementFactory grid2)
    {
        var popup9 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup9.SetValue(Popup.HorizontalOffsetProperty, 1.0);
        popup9.SetValue(Popup.VerticalOffsetProperty, -1.0);
        popup9.SetValue(Popup.AllowsTransparencyProperty, true);
        popup9.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup9.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup9.SetValue(UIElement.FocusableProperty, false);
        popup9.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        var systemDropShadowChrome10 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome10.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        var border11 = new FrameworkElementFactory(typeof(Border), TextSubMenuBorder);
        border11.SetValue(Border.BackgroundProperty, (Brush)_resources[Text362]!);
        border11.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextFF959595));
        border11.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        var scrollViewer12 = new FrameworkElementFactory(typeof(ScrollViewer), TextSubMenuScrollViewer);
        scrollViewer12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text102));
        scrollViewer12.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid13 = new FrameworkElementFactory(typeof(Grid));
        grid13.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas14 = new FrameworkElementFactory(typeof(Canvas));
        canvas14.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas14.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas14.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas14.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle15 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle15.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextSubMenuBorder });
        rectangle15.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextSubMenuBorder });
        rectangle15.SetValue(Shape.FillProperty, (Brush)_resources[Text362]!);
        canvas14.AppendChild(rectangle15);
        grid13.AppendChild(canvas14);
        Create260(grid13);
        scrollViewer12.AppendChild(grid13);
        border11.AppendChild(scrollViewer12);
        systemDropShadowChrome10.AppendChild(border11);
        popup9.AppendChild(systemDropShadowChrome10);
        grid2.AppendChild(popup9);
    }

    /// <summary>Adds more to an object of an earlier method (line 3968 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create261(ControlTemplate controlTemplate1)
    {
        var trigger9 = new Trigger { Property = MenuItem.IsSuspendingPopupAnimationProperty, Value = true };
        trigger9.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, TextPART_Popup));
        controlTemplate1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger12.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger12.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(Text90717070), TextBg));
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(Text50FFFFFF), TextOuterBorder));
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(Text50FFFFFF), TextInnerBorder));
        controlTemplate1.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger14.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextE0717070), TextBg));
        trigger14.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text379]!, TextBg));
        trigger14.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(Text50747272), TextInnerBorder));
        controlTemplate1.Triggers.Add(trigger14);
        var trigger15 = new Trigger { Property = MenuItem.IsSubmenuOpenProperty, Value = true };
        trigger15.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextE0717070), TextBg));
        trigger15.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text379]!, TextBg));
        trigger15.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(Text50747272), TextInnerBorder));
        controlTemplate1.Triggers.Add(trigger15);
        Create262(controlTemplate1);
    }

    /// <summary>Creates top level resource 125 of the dictionary (line 4056 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create263()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle), TextBg);
        rectangle3.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        rectangle3.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle3.SetValue(Rectangle.RadiusYProperty, Double2);
        grid2.AppendChild(rectangle3);
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextInnerBorder);
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        rectangle4.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle4.SetValue(Rectangle.RadiusYProperty, Double2);
        grid2.AppendChild(rectangle4);
        var grid5 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.MinWidthProperty, Double24);
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition6.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
        grid5.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text4));
        grid5.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid5.AppendChild(columnDefinition8);
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("37"));
        grid5.AppendChild(columnDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create264(columnDefinition10);
        grid5.AppendChild(columnDefinition10);
        var columnDefinition11 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create265(columnDefinition11);
        grid5.AppendChild(columnDefinition11);
        Create266(grid5);
        grid2.AppendChild(grid5);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid2 };
        Create269(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4082 of the XAML).</summary>
    /// <param name="grid5">The object to add to.</param>
    private void Create266(FrameworkElementFactory grid5)
    {
        var contentPresenter12 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        contentPresenter12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter12.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        contentPresenter12.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid5.AppendChild(contentPresenter12);
        var border13 = new FrameworkElementFactory(typeof(Border), TextGlyphPanel);
        border13.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf("#E6EFF4"));
        border13.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#CDD3E6"));
        border13.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border13.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text32));
        border13.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border13.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        border13.SetValue(FrameworkElement.WidthProperty, Double22);
        border13.SetValue(FrameworkElement.HeightProperty, Double22);
        var path14 = new FrameworkElementFactory(typeof(ShapePath), TextGlyph);
        path14.SetValue(FrameworkElement.WidthProperty, Double9);
        path14.SetValue(FrameworkElement.HeightProperty, Double11);
        path14.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#0C12A1"));
        path14.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path14.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text360]!);
        border13.AppendChild(path14);
        grid5.AppendChild(border13);
        var contentPresenter15 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter15.SetValue(Grid.ColumnProperty, Int2);
        contentPresenter15.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter15.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter15.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        Create267(contentPresenter15);
        grid5.AppendChild(contentPresenter15);
        Create268(grid5);
    }

    /// <summary>Adds more to an object of an earlier method (line 4114 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create269(ControlTemplate controlTemplate1)
    {
        var trigger12 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger13.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger13.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger14.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text376]!, TextBg));
        trigger14.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#8071CBF1"), TextBg));
        trigger14.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#40FFFFFF"), TextInnerBorder));
        controlTemplate1.Triggers.Add(trigger14);
        var trigger15 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger15.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextFF9A9A9A)));
        trigger15.Setters.Add(new Setter(Border.BackgroundProperty, ThemeBuildSupport.BrushOf("#EEE9E9"), TextGlyphPanel));
        trigger15.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#DBD6D6"), TextGlyphPanel));
        trigger15.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(Text848589), TextGlyph));
        controlTemplate1.Triggers.Add(trigger15);
    }

    /// <summary>Creates top level resource 126 of the dictionary (line 4157 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create270()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle), TextBg);
        rectangle3.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        rectangle3.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle3.SetValue(Rectangle.RadiusYProperty, Double2);
        grid2.AppendChild(rectangle3);
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextInnerBorder);
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        rectangle4.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        rectangle4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle4.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle4.SetValue(Rectangle.RadiusYProperty, Double2);
        grid2.AppendChild(rectangle4);
        var grid5 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.MinWidthProperty, Double24);
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition6.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
        grid5.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text4));
        grid5.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid5.AppendChild(columnDefinition8);
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create271(columnDefinition9);
        grid5.AppendChild(columnDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create264(columnDefinition10);
        grid5.AppendChild(columnDefinition10);
        var columnDefinition11 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create265(columnDefinition11);
        grid5.AppendChild(columnDefinition11);
        Create274(grid5);
        grid2.AppendChild(grid5);
        Create277(grid2);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid2 };
        Create279(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4185 of the XAML).</summary>
    /// <param name="grid5">The object to add to.</param>
    private void Create274(FrameworkElementFactory grid5)
    {
        var contentPresenter12 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        contentPresenter12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter12.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        contentPresenter12.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid5.AppendChild(contentPresenter12);
        var border13 = new FrameworkElementFactory(typeof(Border), TextGlyphPanel);
        border13.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf("#E6EFF4"));
        border13.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#CDD3E6"));
        border13.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border13.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text32));
        border13.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border13.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        border13.SetValue(FrameworkElement.WidthProperty, Double22);
        border13.SetValue(FrameworkElement.HeightProperty, Double22);
        var path14 = new FrameworkElementFactory(typeof(ShapePath), TextGlyph);
        path14.SetValue(FrameworkElement.WidthProperty, Double9);
        path14.SetValue(FrameworkElement.HeightProperty, Double11);
        path14.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#0C12A1"));
        path14.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path14.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text360]!);
        border13.AppendChild(path14);
        grid5.AppendChild(border13);
        var contentPresenter15 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter15.SetValue(Grid.ColumnProperty, Int2);
        contentPresenter15.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter15.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter15.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        Create267(contentPresenter15);
        grid5.AppendChild(contentPresenter15);
        Create276(grid5);
    }

    /// <summary>Adds more to an object of an earlier method (line 4211 of the XAML).</summary>
    /// <param name="grid5">The object to add to.</param>
    private void Create276(FrameworkElementFactory grid5)
    {
        var textBlock16 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock16.SetValue(Grid.ColumnProperty, Int4);
        textBlock16.SetValue(TextBlock.TextProperty, new TemplateBindingExtension(MenuItem.InputGestureTextProperty));
        textBlock16.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        textBlock16.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grid5.AppendChild(textBlock16);
        var path17 = new FrameworkElementFactory(typeof(ShapePath));
        path17.SetValue(Grid.ColumnProperty, Int5);
        path17.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path17.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4000));
        path17.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path17.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text358]!);
        grid5.AppendChild(path17);
    }

    /// <summary>Adds more to an object of an earlier method (line 4221 of the XAML).</summary>
    /// <param name="grid2">The object to add to.</param>
    private void Create277(FrameworkElementFactory grid2)
    {
        var popup12 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup12.SetValue(Popup.AllowsTransparencyProperty, true);
        popup12.SetValue(Popup.PlacementProperty, PlacementMode.Right);
        popup12.SetValue(Popup.VerticalOffsetProperty, DoubleMinus3);
        popup12.SetValue(Popup.HorizontalOffsetProperty, DoubleMinus2);
        popup12.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup12.SetValue(UIElement.FocusableProperty, false);
        popup12.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        var systemDropShadowChrome13 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome13.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        var border14 = new FrameworkElementFactory(typeof(Border), TextSubMenuBorder);
        border14.SetValue(Border.BackgroundProperty, (Brush)_resources[Text362]!);
        border14.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextFF959595));
        border14.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        var scrollViewer15 = new FrameworkElementFactory(typeof(ScrollViewer), TextSubMenuScrollViewer);
        scrollViewer15.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text102));
        scrollViewer15.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid16 = new FrameworkElementFactory(typeof(Grid));
        grid16.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas17 = new FrameworkElementFactory(typeof(Canvas));
        canvas17.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas17.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas17.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas17.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle18 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle18.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextSubMenuBorder });
        rectangle18.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextSubMenuBorder });
        rectangle18.SetValue(Shape.FillProperty, (Brush)_resources[Text362]!);
        canvas17.AppendChild(rectangle18);
        grid16.AppendChild(canvas17);
        Create278(grid16);
        scrollViewer15.AppendChild(grid16);
        border14.AppendChild(scrollViewer15);
        systemDropShadowChrome13.AppendChild(border14);
        popup12.AppendChild(systemDropShadowChrome13);
        grid2.AppendChild(popup12);
    }

    /// <summary>Adds more to an object of an earlier method (line 4272 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create279(ControlTemplate controlTemplate1)
    {
        var trigger12 = new Trigger { Property = MenuItem.IsSuspendingPopupAnimationProperty, Value = true };
        trigger12.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, TextPART_Popup));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#D1DBF4FF"), TextInnerBorder));
        controlTemplate1.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger14.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger14);
        var trigger15 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger15.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger15.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger15);
        var trigger16 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger16.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger16.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate1.Triggers.Add(trigger16);
        var trigger17 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger17.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text376]!, TextBg));
        trigger17.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#8571CBF1"), TextBg));
        controlTemplate1.Triggers.Add(trigger17);
        var trigger18 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger18.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextFF9A9A9A)));
        trigger18.Setters.Add(new Setter(Border.BackgroundProperty, ThemeBuildSupport.BrushOf("#EEE9E9"), TextGlyphPanel));
        trigger18.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#DBD6D6"), TextGlyphPanel));
        trigger18.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(Text848589), TextGlyph));
        controlTemplate1.Triggers.Add(trigger18);
        var trigger19 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        Create280(trigger19);
        controlTemplate1.Triggers.Add(trigger19);
    }

    /// <summary>Creates top level resource 139 of the dictionary (line 4521 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create294()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(HeaderedItemsControl.HeaderProperty, new Binding { Path = new(Text03, JournalEntry.NameProperty) }));
        style1.Setters.Add(new Setter(MenuItem.CommandProperty, NavigationCommands.NavigateJournal));
        style1.Setters.Add(
            new Setter(
                MenuItem.CommandTargetProperty,
                new Binding { Path = new("TemplatedParent"), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Menu) } }));
        style1.Setters.Add(new Setter(MenuItem.CommandParameterProperty, new Binding { RelativeSource = RelativeSource.Self }));
        style1.Setters.Add(
            new Setter(
                JournalEntryUnifiedViewConverter.JournalEntryPositionProperty,
                new Binding { Path = new(Text03, JournalEntryUnifiedViewConverter.JournalEntryPositionProperty) }));
        var grid3 = new FrameworkElementFactory(typeof(Grid), TextPanel);
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var path4 = new FrameworkElementFactory(typeof(ShapePath), TextGlyph);
        path4.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        path4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("7,5"));
        path4.SetValue(FrameworkElement.WidthProperty, Double10);
        path4.SetValue(FrameworkElement.HeightProperty, Double10);
        path4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        path4.SetValue(Shape.StrokeStartLineCapProperty, PenLineCap.Triangle);
        path4.SetValue(Shape.StrokeEndLineCapProperty, PenLineCap.Triangle);
        path4.SetValue(Shape.StrokeThicknessProperty, Double2);
        path4.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        grid3.AppendChild(path4);
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        Create295(contentPresenter5);
        grid3.AppendChild(contentPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid3 };
        Create296(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4557 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create296(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = JournalEntryUnifiedViewConverter.JournalEntryPositionProperty, Value = JournalEntryPosition.Current };
        trigger6.Setters.Add(new Setter(Panel.BackgroundProperty, (Brush)_resources[Text467]!, TextPanel));
        trigger6.Setters.Add(new Setter(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0,5 L 2.5,8 L 7,3"), TextGlyph));
        trigger6.Setters.Add(new Setter(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight, TextGlyph));
        trigger6.Setters.Add(new Setter(Shape.StrokeLineJoinProperty, PenLineJoin.Miter, TextGlyph));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        trigger7.Setters.Add(new Setter(Panel.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), TextPanel));
        controlTemplate2.Triggers.Add(trigger7);
        var multiTrigger8 = new MultiTrigger();
        multiTrigger8.Conditions.Add(new Condition { Property = MenuItem.IsHighlightedProperty, Value = true });
        multiTrigger8.Conditions.Add(new Condition { Property = JournalEntryUnifiedViewConverter.JournalEntryPositionProperty, Value = JournalEntryPosition.Forward });
        multiTrigger8.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite), TextGlyph));
        multiTrigger8.Setters.Add(new Setter(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1,5 L 7,5 M 5,1 L 9,5 L 5,9"), TextGlyph));
        controlTemplate2.Triggers.Add(multiTrigger8);
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = MenuItem.IsHighlightedProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = JournalEntryUnifiedViewConverter.JournalEntryPositionProperty, Value = JournalEntryPosition.Back });
        multiTrigger9.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite), TextGlyph));
        multiTrigger9.Setters.Add(new Setter(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 9,5 L 3,5 M 5,1 L 1,5 L 5,9"), TextGlyph));
        controlTemplate2.Triggers.Add(multiTrigger9);
    }

    /// <summary>Creates top level resource 140 of the dictionary (line 4615 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create297()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var popup4 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup4.SetValue(Popup.AllowsTransparencyProperty, true);
        popup4.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup4.SetValue(Popup.VerticalOffsetProperty, Double2);
        popup4.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(Text03, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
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
        grid3.AppendChild(popup4);
        Create300(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid3 };
        Create302(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4660 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create300(FrameworkElementFactory grid3)
    {
        var grid11 = new FrameworkElementFactory(typeof(Grid), TextPanel);
        grid11.SetValue(FrameworkElement.WidthProperty, Double26);
        grid11.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        var border12 = new FrameworkElementFactory(typeof(Border), "HighlightBorder");
        border12.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border12.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        border12.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1111));
        border12.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextB0B5BACE));
        border12.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text2));
        var gradientStop14 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#20DDDDDD"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop14);
        var gradientStop15 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text80FFFFFF), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop15);
        var linearGradientBrush13 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush13.GradientStops.Add(gradientStop14);
        linearGradientBrush13.GradientStops.Add(gradientStop15);
        ThemeBuildSupport.Freeze(linearGradientBrush13);
        border12.SetValue(Border.BackgroundProperty, linearGradientBrush13);
        var border16 = new FrameworkElementFactory(typeof(Border));
        border16.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextA0FFFFFF));
        border16.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("1.5"));
        border16.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border12.AppendChild(border16);
        grid11.AppendChild(border12);
        var path17 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path17.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        path17.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        Create301(path17);
        grid11.AppendChild(path17);
        grid3.AppendChild(grid11);
    }
}
