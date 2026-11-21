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

/// <summary>Part 8 of the theme dictionary themes/classic: static methods that create its resources.</summary>
internal sealed partial class ClassicDictionary
{
    /// <summary>Creates top level resource 66 of the dictionary (line 2930 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create182()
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
        classicBorderDecorator7.SetResourceReference(ClassicBorderDecorator.BackgroundProperty, SystemColors.WindowTextBrushKey);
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
        var rotateTransform9 = new RotateTransform { Angle = Double180 };
        ThemeBuildSupport.Freeze(rotateTransform9);
        path8.SetValue(FrameworkElement.LayoutTransformProperty, rotateTransform9);
        classicBorderDecorator7.AppendChild(path8);
        grid4.AppendChild(classicBorderDecorator7);
        Create183(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create184(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2963 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create183(FrameworkElementFactory grid4)
    {
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter10.SetValue(Grid.ColumnProperty, 1);
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("4,0,0,0"));
        contentPresenter10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        contentPresenter10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        contentPresenter10.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        grid4.AppendChild(contentPresenter10);
    }

    /// <summary>Adds more to an object of an earlier method (line 2972 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create184(ControlTemplate controlTemplate2)
    {
        var trigger10 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger10.Setters.Add(new Setter(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1,4.5  L 4.5,1  L 8,4.5"), TextArrow2));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger11.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.ThinRaised, TextBd));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger12.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.ThinPressed, TextBd));
        controlTemplate2.Triggers.Add(trigger12);
    }

    /// <summary>Creates top level resource 67 of the dictionary (line 2995 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create185()
    {
        var style1 = new Style(typeof(ToggleButton));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        grid4.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text192));
        grid4.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid4.AppendChild(rowDefinition6);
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
        var rotateTransform9 = new RotateTransform { Angle = Double90 };
        ThemeBuildSupport.Freeze(rotateTransform9);
        path8.SetValue(FrameworkElement.LayoutTransformProperty, rotateTransform9);
        classicBorderDecorator7.AppendChild(path8);
        grid4.AppendChild(classicBorderDecorator7);
        Create186(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create184(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3027 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create186(FrameworkElementFactory grid4)
    {
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter10.SetValue(Grid.RowProperty, 1);
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,4,0,0"));
        contentPresenter10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        contentPresenter10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        contentPresenter10.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        grid4.AppendChild(contentPresenter10);
    }

    /// <summary>Creates top level resource 68 of the dictionary (line 3059 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create188()
    {
        var style1 = new Style(typeof(ToggleButton));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        grid4.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text192));
        grid4.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid4.AppendChild(rowDefinition6);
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
        var rotateTransform9 = new RotateTransform { Angle = DoubleMinus90 };
        ThemeBuildSupport.Freeze(rotateTransform9);
        path8.SetValue(FrameworkElement.LayoutTransformProperty, rotateTransform9);
        classicBorderDecorator7.AppendChild(path8);
        grid4.AppendChild(classicBorderDecorator7);
        Create186(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create184(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3147 of the XAML).</summary>
    /// <param name="toggleButton5">The object to add to.</param>
    private static void Create192(FrameworkElementFactory toggleButton5)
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

    /// <summary>Adds more to an object of an earlier method (line 3167 of the XAML).</summary>
    /// <param name="dockPanel4">The object to add to.</param>
    private static void Create193(FrameworkElementFactory dockPanel4)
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

    /// <summary>Creates top level resource 70 of the dictionary (line 3234 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create195()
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

    /// <summary>Creates top level resource 71 of the dictionary (line 3247 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create196()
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

    /// <summary>Creates top level resource 72 of the dictionary (line 3267 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create197()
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

    /// <summary>Creates top level resource 73 of the dictionary (line 3291 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create198()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#80000000"));
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 75 of the dictionary (line 3321 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static BorderGapMaskConverter Create200()
    {
        return new();
    }

    /// <summary>Adds more to an object of an earlier method (line 3375 of the XAML).</summary>
    /// <param name="border18">The object to add to.</param>
    private static void Create203(FrameworkElementFactory border18)
    {
        border18.SetValue(Grid.RowSpanProperty, Int2);
        border18.SetValue(Grid.ColumnProperty, 1);
        var contentPresenter19 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter19.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter19.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter19.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border18.AppendChild(contentPresenter19);
    }

    /// <summary>Adds more to an object of an earlier method (line 3385 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create204(FrameworkElementFactory grid3)
    {
        var contentPresenter19 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter19.SetValue(Grid.RowProperty, Int2);
        contentPresenter19.SetValue(Grid.ColumnProperty, 1);
        contentPresenter19.SetValue(Grid.ColumnSpanProperty, Int2);
        contentPresenter19.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter19.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid3.AppendChild(contentPresenter19);
    }

    /// <summary>Creates top level resource 77 of the dictionary (line 3400 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create205()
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

    /// <summary>Creates top level resource 78 of the dictionary (line 3418 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create206()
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

    /// <summary>Creates top level resource 79 of the dictionary (line 3435 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create207()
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

    /// <summary>Creates top level resource 80 of the dictionary (line 3473 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create208()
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

    /// <summary>Creates top level resource 81 of the dictionary (line 3494 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create209()
    {
        var style1 = new Style(typeof(Label));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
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

    /// <summary>Creates top level resource 82 of the dictionary (line 3534 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create210()
    {
        var style1 = new Style(typeof(ListBox));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var classicBorderDecorator3 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextBd);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Sunken);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        classicBorderDecorator3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer));
        scrollViewer4.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        scrollViewer4.SetValue(UIElement.FocusableProperty, false);
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        scrollViewer4.AppendChild(itemsPresenter5);
        classicBorderDecorator3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(ListBox)) { VisualTree = classicBorderDecorator3 };
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(ClassicBorderDecorator.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey), TextBd));
        controlTemplate2.Triggers.Add(trigger6);
        Create211(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3578 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create211(ControlTemplate controlTemplate2)
    {
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger7.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate2.Triggers.Add(multiTrigger7);
    }

    /// <summary>Creates top level resource 85 of the dictionary (line 3678 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create216()
    {
        var style1 = new Style(typeof(ScrollViewer));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid3.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition7);
        var dockPanel8 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel8.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var scrollViewer9 = new FrameworkElementFactory(typeof(ScrollViewer));
        scrollViewer9.SetValue(DockPanel.DockProperty, Dock.Top);
        scrollViewer9.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        scrollViewer9.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        scrollViewer9.SetValue(UIElement.FocusableProperty, false);
        var gridViewHeaderRowPresenter10 = new FrameworkElementFactory(typeof(GridViewHeaderRowPresenter));
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewRowPresenterBase.ColumnsProperty,
            new Binding { Path = new("TemplatedParent.View.Columns"), RelativeSource = RelativeSource.TemplatedParent });
        Create217(gridViewHeaderRowPresenter10);
        scrollViewer9.AppendChild(gridViewHeaderRowPresenter10);
        dockPanel8.AppendChild(scrollViewer9);
        Create218(dockPanel8);
        grid3.AppendChild(dockPanel8);
        Create219(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3702 of the XAML).</summary>
    /// <param name="gridViewHeaderRowPresenter10">The object to add to.</param>
    private static void Create217(FrameworkElementFactory gridViewHeaderRowPresenter10)
    {
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderContainerStyleProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderContainerStyle"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderTemplateProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderTemplate"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderTemplateSelectorProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderTemplateSelector"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderStringFormatProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderStringFormat"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.AllowsColumnReorderProperty,
            new Binding { Path = new("TemplatedParent.View.AllowsColumnReorder"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderContextMenuProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderContextMenu"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderToolTipProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderToolTip"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 3713 of the XAML).</summary>
    /// <param name="dockPanel8">The object to add to.</param>
    private static void Create218(FrameworkElementFactory dockPanel8)
    {
        var scrollContentPresenter11 = new FrameworkElementFactory(typeof(ScrollContentPresenter), "PART_ScrollContentPresenter");
        scrollContentPresenter11.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Local);
        scrollContentPresenter11.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        scrollContentPresenter11.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        scrollContentPresenter11.SetValue(ScrollContentPresenter.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        scrollContentPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel8.AppendChild(scrollContentPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 3721 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create219(FrameworkElementFactory grid3)
    {
        var scrollBar11 = new FrameworkElementFactory(typeof(ScrollBar), "PART_HorizontalScrollBar");
        scrollBar11.SetValue(ScrollBar.OrientationProperty, Orientation.Horizontal);
        scrollBar11.SetValue(Grid.RowProperty, 1);
        scrollBar11.SetValue(RangeBase.MinimumProperty, 0.0);
        scrollBar11.SetValue(RangeBase.MaximumProperty, new TemplateBindingExtension(ScrollViewer.ScrollableWidthProperty));
        scrollBar11.SetValue(ScrollBar.ViewportSizeProperty, new TemplateBindingExtension(ScrollViewer.ViewportWidthProperty));
        scrollBar11.SetBinding(
            RangeBase.ValueProperty,
            new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.OneWay });
        scrollBar11.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedHorizontalScrollBarVisibilityProperty));
        scrollBar11.SetValue(FrameworkElement.CursorProperty, Cursors.Arrow);
        grid3.AppendChild(scrollBar11);
        var scrollBar12 = new FrameworkElementFactory(typeof(ScrollBar), TextPART_VerticalScrollBar);
        scrollBar12.SetValue(ScrollBar.OrientationProperty, Orientation.Vertical);
        scrollBar12.SetValue(Grid.ColumnProperty, 1);
        scrollBar12.SetValue(RangeBase.MinimumProperty, 0.0);
        scrollBar12.SetValue(RangeBase.MaximumProperty, new TemplateBindingExtension(ScrollViewer.ScrollableHeightProperty));
        scrollBar12.SetValue(ScrollBar.ViewportSizeProperty, new TemplateBindingExtension(ScrollViewer.ViewportHeightProperty));
        scrollBar12.SetBinding(
            RangeBase.ValueProperty,
            new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.OneWay });
        scrollBar12.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty));
        scrollBar12.SetValue(FrameworkElement.CursorProperty, Cursors.Arrow);
        grid3.AppendChild(scrollBar12);
        var dockPanel13 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel13.SetValue(Grid.ColumnProperty, 1);
        dockPanel13.SetValue(Grid.RowProperty, 1);
        dockPanel13.SetBinding(Panel.BackgroundProperty, new Binding { Path = new(Control.BackgroundProperty), ElementName = TextPART_VerticalScrollBar });
        Create220(dockPanel13);
        grid3.AppendChild(dockPanel13);
    }

    /// <summary>Adds more to an object of an earlier method (line 3741 of the XAML).</summary>
    /// <param name="dockPanel13">The object to add to.</param>
    private static void Create220(FrameworkElementFactory dockPanel13)
    {
        dockPanel13.SetValue(DockPanel.LastChildFillProperty, false);
        var rectangle14 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle14.SetValue(DockPanel.DockProperty, Dock.Left);
        rectangle14.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle14.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite2));
        rectangle14.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty));
        dockPanel13.AppendChild(rectangle14);
        var rectangle15 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle15.SetValue(DockPanel.DockProperty, Dock.Top);
        rectangle15.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle15.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite2));
        rectangle15.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedHorizontalScrollBarVisibilityProperty));
        dockPanel13.AppendChild(rectangle15);
    }

    /// <summary>Creates top level resource 86 of the dictionary (line 3761 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create221()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(Canvas.RightProperty, DoubleMinus9));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double18));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, new Binding { Path = new("ActualHeight"), RelativeSource = RelativeSource.TemplatedParent }));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("0,3,0,4")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextFF000000)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        rectangle4.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.AppendChild(rectangle4);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3823 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create223(FrameworkElementFactory grid3)
    {
        var border8 = new FrameworkElementFactory(typeof(Border), "HeaderPressBorder");
        border8.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FF808080"));
        border8.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        border8.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        grid3.AppendChild(border8);
    }

    /// <summary>Adds more to an object of an earlier method (line 3829 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create224(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger8.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.RaisedPressed, TextContentContainer));
        trigger8.Setters.Add(new Setter(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text02), TextContentContainer));
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "HeaderPressBorder"));
        trigger8.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = FrameworkElement.HeightProperty, Value = double.NaN };
        trigger9.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double20));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger10.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger10);
    }

    /// <summary>Adds more to an object of an earlier method (line 3858 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create225(Style style1)
    {
        var trigger8 = new Trigger { Property = GridViewColumnHeader.RoleProperty, Value = GridViewColumnHeaderRole.Padding };
        var classicBorderDecorator10 = new FrameworkElementFactory(typeof(ClassicBorderDecorator));
        classicBorderDecorator10.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Raised);
        classicBorderDecorator10.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator10.SetValue(ClassicBorderDecorator.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        classicBorderDecorator10.SetValue(ClassicBorderDecorator.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var controlTemplate9 = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = classicBorderDecorator10 };
        var trigger11 = new Trigger { Property = FrameworkElement.HeightProperty, Value = double.NaN };
        trigger11.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double20));
        controlTemplate9.Triggers.Add(trigger11);
        trigger8.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate9));
        style1.Triggers.Add(trigger8);
        var trigger12 = new Trigger { Property = GridViewColumnHeader.RoleProperty, Value = GridViewColumnHeaderRole.Floating };
        trigger12.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_5056));
        var canvas14 = new FrameworkElementFactory(typeof(Canvas), "PART_FloatingHeaderCanvas");
        var rectangle15 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle15.SetValue(UIElement.OpacityProperty, Double0_3034);
        rectangle15.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFF000000));
        rectangle15.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.ActualWidthProperty));
        rectangle15.SetValue(FrameworkElement.HeightProperty, new TemplateBindingExtension(FrameworkElement.ActualHeightProperty));
        canvas14.AppendChild(rectangle15);
        var controlTemplate13 = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = canvas14 };
        trigger12.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate13));
        style1.Triggers.Add(trigger12);
    }

    /// <summary>Creates top level resource 88 of the dictionary (line 3900 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create226()
    {
        var style1 = new Style(typeof(ListView));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var classicBorderDecorator3 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextBd);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Sunken);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        classicBorderDecorator3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer));
        scrollViewer4.SetResourceReference(FrameworkElement.StyleProperty, GridView.GridViewScrollViewerStyleKey);
        scrollViewer4.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        scrollViewer4.AppendChild(itemsPresenter5);
        classicBorderDecorator3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(ListView)) { VisualTree = classicBorderDecorator3 };
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(ClassicBorderDecorator.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
        controlTemplate2.Triggers.Add(trigger6);
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        Create227(multiTrigger7);
        controlTemplate2.Triggers.Add(multiTrigger7);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3946 of the XAML).</summary>
    /// <param name="multiTrigger7">The object to add to.</param>
    private static void Create227(MultiTrigger multiTrigger7)
    {
        multiTrigger7.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
    }

    /// <summary>Creates top level resource 89 of the dictionary (line 3959 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create228()
    {
        var style1 = new Style(typeof(ListViewItem));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var gridViewRowPresenter4 = new FrameworkElementFactory(typeof(GridViewRowPresenter));
        gridViewRowPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        gridViewRowPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(gridViewRowPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ListViewItem)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), TextBd));
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger6.Conditions.Add(new Condition { Property = Selector.IsSelectionActiveProperty, Value = false });
        multiTrigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey), TextBd));
        multiTrigger6.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(multiTrigger6);
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger7);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 90 of the dictionary (line 4015 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create229()
    {
        var style1 = new Style(typeof(Menu));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey)));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.MenuFontFamilyKey)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.MenuFontSizeKey)));
        style1.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.MenuFontStyleKey)));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.MenuFontWeightKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey)));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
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

    /// <summary>Creates top level resource 91 of the dictionary (line 4047 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static MenuScrollingVisibilityConverter Create230()
    {
        return new();
    }

    /// <summary>Creates top level resource 92 of the dictionary (line 4048 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create231()
    {
        return ThemeBuildSupport.GeometryOf("M 0,0 L 3.5,4 L 7,0 Z");
    }

    /// <summary>Creates top level resource 93 of the dictionary (line 4049 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create232()
    {
        return ThemeBuildSupport.GeometryOf("M 0,4 L 3.5,0 L 7,4 Z");
    }

    /// <summary>Creates top level resource 94 of the dictionary (line 4050 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create233()
    {
        return ThemeBuildSupport.GeometryOf("M 0,0 L 4,3.5 L 0,7 Z");
    }

    /// <summary>Creates top level resource 95 of the dictionary (line 4053 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static PathGeometry Create234()
    {
        var lineSegment3 = new LineSegment { Point = ThemeBuildSupport.PointOf("0 4.8") };
        ThemeBuildSupport.Freeze(lineSegment3);
        var lineSegment4 = new LineSegment { Point = ThemeBuildSupport.PointOf("2.5 7.4") };
        ThemeBuildSupport.Freeze(lineSegment4);
        var lineSegment5 = new LineSegment { Point = ThemeBuildSupport.PointOf("7.1 2.8") };
        ThemeBuildSupport.Freeze(lineSegment5);
        var lineSegment6 = new LineSegment { Point = ThemeBuildSupport.PointOf("7.1 0") };
        ThemeBuildSupport.Freeze(lineSegment6);
        var lineSegment7 = new LineSegment { Point = ThemeBuildSupport.PointOf("2.5 4.6") };
        ThemeBuildSupport.Freeze(lineSegment7);
        var pathFigure2 = new PathFigure { StartPoint = ThemeBuildSupport.PointOf("0 2"), IsClosed = true, IsFilled = true };
        pathFigure2.Segments.Add(lineSegment3);
        pathFigure2.Segments.Add(lineSegment4);
        pathFigure2.Segments.Add(lineSegment5);
        pathFigure2.Segments.Add(lineSegment6);
        pathFigure2.Segments.Add(lineSegment7);
        ThemeBuildSupport.Freeze(pathFigure2);
        var pathGeometry1 = new PathGeometry();
        pathGeometry1.Figures.Add(pathFigure2);
        ThemeBuildSupport.Freeze(pathGeometry1);
        return pathGeometry1;
    }

    /// <summary>Creates top level resource 96 of the dictionary (line 4077 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create235()
    {
        var classicBorderDecorator2 = new FrameworkElementFactory(typeof(ClassicBorderDecorator));
        classicBorderDecorator2.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.AltRaised);
        classicBorderDecorator2.SetResourceReference(ClassicBorderDecorator.BackgroundProperty, SystemColors.ControlBrushKey);
        classicBorderDecorator2.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        classicBorderDecorator2.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2));
        var contentPresenter3 = new FrameworkElementFactory(typeof(ContentPresenter));
        classicBorderDecorator2.AppendChild(contentPresenter3);
        return new(typeof(ContentControl)) { VisualTree = classicBorderDecorator2 };
    }

    /// <summary>Creates top level resource 97 of the dictionary (line 4090 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create236()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Hover));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        var classicBorderDecorator3 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextClassicBorder);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.None);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text13));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        classicBorderDecorator3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = classicBorderDecorator3 };
        var trigger5 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger5.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.ThinPressed, TextClassicBorder));
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 99 of the dictionary (line 4204 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create240()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double2));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,4,2,3")));
        var classicBorderDecorator3 = new FrameworkElementFactory(typeof(ClassicBorderDecorator));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.HorizontalLine);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = classicBorderDecorator3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4255 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create242(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger9.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.ThinRaised, TextClassicBorder));
        controlTemplate1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger10.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.ThinPressed, TextClassicBorder));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate1.Triggers.Add(trigger11);
    }

    /// <summary>Adds more to an object of an earlier method (line 4310 of the XAML).</summary>
    /// <param name="popup7">The object to add to.</param>
    private static void Create244(FrameworkElementFactory popup7)
    {
        popup7.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup7.SetValue(UIElement.FocusableProperty, false);
        popup7.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        var systemDropShadowChrome8 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome8.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent2));
        var classicBorderDecorator9 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextSubMenuBorder);
        classicBorderDecorator9.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.AltRaised);
        classicBorderDecorator9.SetResourceReference(ClassicBorderDecorator.BackgroundProperty, SystemColors.ControlBrushKey);
        classicBorderDecorator9.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        classicBorderDecorator9.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2));
        var scrollViewer10 = new FrameworkElementFactory(typeof(ScrollViewer), TextSubMenuScrollViewer);
        scrollViewer10.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid11 = new FrameworkElementFactory(typeof(Grid));
        grid11.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas12 = new FrameworkElementFactory(typeof(Canvas));
        canvas12.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas12.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas12.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle13 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle13.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextSubMenuBorder });
        rectangle13.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextSubMenuBorder });
        rectangle13.SetBinding(Shape.FillProperty, new Binding { Path = new(ClassicBorderDecorator.BackgroundProperty), ElementName = TextSubMenuBorder });
        canvas12.AppendChild(rectangle13);
        grid11.AppendChild(canvas12);
        var itemsPresenter14 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter14.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter14.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        Create245(itemsPresenter14);
        grid11.AppendChild(itemsPresenter14);
        scrollViewer10.AppendChild(grid11);
        classicBorderDecorator9.AppendChild(scrollViewer10);
        systemDropShadowChrome8.AppendChild(classicBorderDecorator9);
        popup7.AppendChild(systemDropShadowChrome8);
    }
}
