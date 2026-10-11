// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
extern alias aero2;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;
using DataGridHeaderBorder = aero2::Microsoft.Windows.Themes.DataGridHeaderBorder;
using ListBoxChrome = aero2::Microsoft.Windows.Themes.ListBoxChrome;
using ShapePath = System.Windows.Shapes.Path;

namespace RPF.Themes.Tests.GeneratedAero2;

/// <summary>Part 12 of the theme dictionary themes/aero2.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class Aero2NormalColorDictionary
{
    /// <summary>Creates top level resource 36 of the dictionary (line 1212 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create95()
    {
        var style1 = new Style(typeof(DataGridCell));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridCell)) { VisualTree = border3 };
        var multiDataTrigger5 = new MultiDataTrigger();
        multiDataTrigger5.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger5.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(UIElement.IsKeyboardFocusedProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger5.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), TextBd));
        multiDataTrigger5.Setters.Add(new Setter(Border.BorderThicknessProperty, (Thickness)_resources[Text135]!, TextBd));
        controlTemplate2.Triggers.Add(multiDataTrigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        var trigger6 = new Trigger { Property = DataGridCell.IsSelectedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey)));
        trigger6.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        trigger6.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey)));
        style1.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = UIElement.IsKeyboardFocusWithinProperty, Value = true };
        trigger7.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(DataGrid.FocusBorderBrushKey)));
        style1.Triggers.Add(trigger7);
        Create96(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1249 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create96(Style style1)
    {
        var multiTrigger8 = new MultiTrigger();
        multiTrigger8.Conditions.Add(new Condition { Property = DataGridCell.IsSelectedProperty, Value = true });
        multiTrigger8.Conditions.Add(new Condition { Property = Selector.IsSelectionActiveProperty, Value = false });
        multiTrigger8.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey)));
        multiTrigger8.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey)));
        multiTrigger8.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
        style1.Triggers.Add(multiTrigger8);
        var trigger9 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger9.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        style1.Triggers.Add(trigger9);
        var multiDataTrigger10 = new MultiDataTrigger();
        multiDataTrigger10.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger10.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text111]!));
        style1.Triggers.Add(multiDataTrigger10);
    }

    /// <summary>Creates top level resource 38 of the dictionary (line 1291 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create98()
    {
        var style1 = new Style(typeof(DataGridColumnHeader));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var dataGridHeaderBorder4 = new FrameworkElementFactory(typeof(DataGridHeaderBorder));
        dataGridHeaderBorder4.SetValue(DataGridHeaderBorder.SortDirectionProperty, new TemplateBindingExtension(DataGridColumnHeader.SortDirectionProperty));
        dataGridHeaderBorder4.SetValue(DataGridHeaderBorder.IsHoveredProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        dataGridHeaderBorder4.SetValue(DataGridHeaderBorder.IsPressedProperty, new TemplateBindingExtension(ButtonBase.IsPressedProperty));
        dataGridHeaderBorder4.SetValue(DataGridHeaderBorder.IsClickableProperty, new TemplateBindingExtension(DataGridColumnHeader.CanUserSortProperty));
        dataGridHeaderBorder4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        dataGridHeaderBorder4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        dataGridHeaderBorder4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        dataGridHeaderBorder4.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        dataGridHeaderBorder4.SetValue(DataGridHeaderBorder.SeparatorVisibilityProperty, new TemplateBindingExtension(DataGridColumnHeader.SeparatorVisibilityProperty));
        dataGridHeaderBorder4.SetValue(DataGridHeaderBorder.SeparatorBrushProperty, new TemplateBindingExtension(DataGridColumnHeader.SeparatorBrushProperty));
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        dataGridHeaderBorder4.AppendChild(contentPresenter5);
        grid3.AppendChild(dataGridHeaderBorder4);
        var thumb6 = new FrameworkElementFactory(typeof(Thumb), "PART_LeftHeaderGripper");
        thumb6.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        thumb6.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text127]!);
        grid3.AppendChild(thumb6);
        var thumb7 = new FrameworkElementFactory(typeof(Thumb), "PART_RightHeaderGripper");
        thumb7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        thumb7.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text127]!);
        grid3.AppendChild(thumb7);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridColumnHeader)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 39 of the dictionary (line 1325 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create99()
    {
        var style1 = new Style(typeof(DataGridRowHeader));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var dataGridHeaderBorder4 = new FrameworkElementFactory(typeof(DataGridHeaderBorder));
        dataGridHeaderBorder4.SetValue(DataGridHeaderBorder.IsSelectedProperty, new TemplateBindingExtension(DataGridRowHeader.IsRowSelectedProperty));
        dataGridHeaderBorder4.SetValue(DataGridHeaderBorder.IsHoveredProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        dataGridHeaderBorder4.SetValue(DataGridHeaderBorder.IsPressedProperty, new TemplateBindingExtension(ButtonBase.IsPressedProperty));
        dataGridHeaderBorder4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        dataGridHeaderBorder4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        dataGridHeaderBorder4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        dataGridHeaderBorder4.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        dataGridHeaderBorder4.SetValue(DataGridHeaderBorder.OrientationProperty, Orientation.Horizontal);
        dataGridHeaderBorder4.SetValue(DataGridHeaderBorder.SeparatorVisibilityProperty, new TemplateBindingExtension(DataGridRowHeader.SeparatorVisibilityProperty));
        dataGridHeaderBorder4.SetValue(DataGridHeaderBorder.SeparatorBrushProperty, new TemplateBindingExtension(DataGridRowHeader.SeparatorBrushProperty));
        var stackPanel5 = new FrameworkElementFactory(typeof(StackPanel));
        stackPanel5.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter6.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter6.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        stackPanel5.AppendChild(contentPresenter6);
        var control7 = new FrameworkElementFactory(typeof(Control));
        control7.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        control7.SetBinding(
            UIElement.VisibilityProperty,
            new Binding
            {
                Path = new(Text02, Validation.HasErrorProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGridRow) },
                Converter = (IValueConverter)_resources[Text114]!
            });
        Create100(control7);
        stackPanel5.AppendChild(control7);
        dataGridHeaderBorder4.AppendChild(stackPanel5);
        grid3.AppendChild(dataGridHeaderBorder4);
        Create101(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridRowHeader)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1349 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create101(FrameworkElementFactory grid3)
    {
        var thumb8 = new FrameworkElementFactory(typeof(Thumb), "PART_TopHeaderGripper");
        thumb8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        thumb8.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text128]!);
        grid3.AppendChild(thumb8);
        var thumb9 = new FrameworkElementFactory(typeof(Thumb), "PART_BottomHeaderGripper");
        thumb9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        thumb9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text128]!);
        grid3.AppendChild(thumb9);
    }

    /// <summary>Creates top level resource 55 of the dictionary (line 1700 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create144()
    {
        var style1 = new Style(typeof(ToggleButton));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid4.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text192));
        grid4.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid4.AppendChild(columnDefinition6);
        var ellipse7 = new FrameworkElementFactory(typeof(Ellipse), TextCircle);
        ellipse7.SetValue(FrameworkElement.WidthProperty, Double19);
        ellipse7.SetValue(FrameworkElement.HeightProperty, Double19);
        ellipse7.SetValue(Shape.StrokeProperty, (Brush)_resources[Text204]!);
        ellipse7.SetValue(Shape.FillProperty, (Brush)_resources[Text205]!);
        ellipse7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        ellipse7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid4.AppendChild(ellipse7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextArrow2);
        path8.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path8.SetValue(Shape.StrokeProperty, (Brush)_resources[Text206]!);
        path8.SetValue(Shape.StrokeThicknessProperty, Double2);
        path8.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1,1.5 L 4.5,5 L 8,1.5"));
        grid4.AppendChild(path8);
        Create145(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create146(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1735 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create146(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger9.Setters.Add(new Setter(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1,4.5  L 4.5,1  L 8,4.5"), TextArrow2));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text207]!, TextCircle));
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text209]!, TextCircle));
        trigger10.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text211]!, TextArrow2));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger11.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text212]!, TextCircle));
        trigger11.Setters.Add(new Setter(Shape.StrokeThicknessProperty, Double1_5, TextCircle));
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text214]!, TextCircle));
        trigger11.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text216]!, TextArrow2));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text217]!, TextCircle));
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text219]!, TextCircle));
        trigger12.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text221]!, TextArrow2));
        controlTemplate2.Triggers.Add(trigger12);
    }

    /// <summary>Creates top level resource 56 of the dictionary (line 1785 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create147()
    {
        var style1 = new Style(typeof(ToggleButton));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid4.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text192));
        grid4.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid4.AppendChild(columnDefinition6);
        var grid7 = new FrameworkElementFactory(typeof(Grid));
        var rotateTransform9 = new RotateTransform { Angle = Double180 };
        ThemeBuildSupport.Freeze(rotateTransform9);
        var transformGroup8 = new TransformGroup();
        transformGroup8.Children.Add(rotateTransform9);
        ThemeBuildSupport.Freeze(transformGroup8);
        grid7.SetValue(FrameworkElement.LayoutTransformProperty, transformGroup8);
        var ellipse10 = new FrameworkElementFactory(typeof(Ellipse), TextCircle);
        ellipse10.SetValue(FrameworkElement.WidthProperty, Double19);
        ellipse10.SetValue(FrameworkElement.HeightProperty, Double19);
        ellipse10.SetValue(Shape.StrokeProperty, (Brush)_resources[Text204]!);
        ellipse10.SetValue(Shape.FillProperty, (Brush)_resources[Text205]!);
        ellipse10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        ellipse10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid7.AppendChild(ellipse10);
        var path11 = new FrameworkElementFactory(typeof(ShapePath), TextArrow2);
        Create148(path11);
        grid7.AppendChild(path11);
        grid4.AppendChild(grid7);
        Create149(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create150(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1814 of the XAML).</summary>
    /// <param name="path11">The object to add to.</param>
    private void Create148(FrameworkElementFactory path11)
    {
        path11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path11.SetValue(Shape.StrokeProperty, (Brush)_resources[Text206]!);
        path11.SetValue(Shape.StrokeThicknessProperty, Double2);
        path11.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        path11.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1,1.5 L 4.5,5 L 8,1.5"));
    }

    /// <summary>Adds more to an object of an earlier method (line 1831 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create150(ControlTemplate controlTemplate2)
    {
        var trigger12 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger12.Setters.Add(new Setter(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1,4.5  L 4.5,1  L 8,4.5"), TextArrow2));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text207]!, TextCircle));
        trigger13.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text209]!, TextCircle));
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text211]!, TextArrow2));
        controlTemplate2.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger14.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text212]!, TextCircle));
        trigger14.Setters.Add(new Setter(Shape.StrokeThicknessProperty, Double1_5, TextCircle));
        trigger14.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text214]!, TextCircle));
        trigger14.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text216]!, TextArrow2));
        controlTemplate2.Triggers.Add(trigger14);
        var trigger15 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger15.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text217]!, TextCircle));
        trigger15.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text219]!, TextCircle));
        trigger15.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text221]!, TextArrow2));
        controlTemplate2.Triggers.Add(trigger15);
    }

    /// <summary>Creates top level resource 57 of the dictionary (line 1881 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create151()
    {
        var style1 = new Style(typeof(ToggleButton));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid4.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text192));
        grid4.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid4.AppendChild(rowDefinition6);
        var grid7 = new FrameworkElementFactory(typeof(Grid));
        var rotateTransform9 = new RotateTransform { Angle = Double90 };
        ThemeBuildSupport.Freeze(rotateTransform9);
        var transformGroup8 = new TransformGroup();
        transformGroup8.Children.Add(rotateTransform9);
        ThemeBuildSupport.Freeze(transformGroup8);
        grid7.SetValue(FrameworkElement.LayoutTransformProperty, transformGroup8);
        var ellipse10 = new FrameworkElementFactory(typeof(Ellipse), TextCircle);
        ellipse10.SetValue(FrameworkElement.WidthProperty, Double19);
        ellipse10.SetValue(FrameworkElement.HeightProperty, Double19);
        ellipse10.SetValue(Shape.StrokeProperty, (Brush)_resources[Text204]!);
        ellipse10.SetValue(Shape.FillProperty, (Brush)_resources[Text205]!);
        ellipse10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        ellipse10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid7.AppendChild(ellipse10);
        var path11 = new FrameworkElementFactory(typeof(ShapePath), TextArrow2);
        Create148(path11);
        grid7.AppendChild(path11);
        grid4.AppendChild(grid7);
        Create153(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create150(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 58 of the dictionary (line 1977 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create155()
    {
        var style1 = new Style(typeof(ToggleButton));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid4.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text192));
        grid4.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid4.AppendChild(rowDefinition6);
        var grid7 = new FrameworkElementFactory(typeof(Grid));
        var rotateTransform9 = new RotateTransform { Angle = DoubleMinus90 };
        ThemeBuildSupport.Freeze(rotateTransform9);
        var transformGroup8 = new TransformGroup();
        transformGroup8.Children.Add(rotateTransform9);
        ThemeBuildSupport.Freeze(transformGroup8);
        grid7.SetValue(FrameworkElement.LayoutTransformProperty, transformGroup8);
        var ellipse10 = new FrameworkElementFactory(typeof(Ellipse), TextCircle);
        ellipse10.SetValue(FrameworkElement.WidthProperty, Double19);
        ellipse10.SetValue(FrameworkElement.HeightProperty, Double19);
        ellipse10.SetValue(Shape.StrokeProperty, (Brush)_resources[Text204]!);
        ellipse10.SetValue(Shape.FillProperty, (Brush)_resources[Text205]!);
        ellipse10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        ellipse10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid7.AppendChild(ellipse10);
        var path11 = new FrameworkElementFactory(typeof(ShapePath), TextArrow2);
        Create148(path11);
        grid7.AppendChild(path11);
        grid4.AppendChild(grid7);
        Create153(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create150(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 59 of the dictionary (line 2075 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create159()
    {
        var style1 = new Style(typeof(Expander));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text3));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var dockPanel4 = new FrameworkElementFactory(typeof(DockPanel));
        var toggleButton5 = new FrameworkElementFactory(typeof(ToggleButton), TextHeaderSite);
        toggleButton5.SetValue(DockPanel.DockProperty, Dock.Top);
        toggleButton5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        toggleButton5.SetValue(FrameworkElement.MinWidthProperty, 0.0);
        toggleButton5.SetValue(FrameworkElement.MinHeightProperty, 0.0);
        toggleButton5.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text225]!);
        toggleButton5.SetValue(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text223]!);
        toggleButton5.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(Expander.IsExpandedProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        toggleButton5.SetValue(ContentControl.ContentProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderProperty));
        toggleButton5.SetValue(ContentControl.ContentTemplateProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderTemplateProperty));
        toggleButton5.SetValue(ContentControl.ContentTemplateSelectorProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderTemplateSelectorProperty));
        toggleButton5.SetValue(Control.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        Create160(toggleButton5);
        dockPanel4.AppendChild(toggleButton5);
        Create161(dockPanel4);
        border3.AppendChild(dockPanel4);
        var controlTemplate2 = new ControlTemplate(typeof(Expander)) { VisualTree = border3 };
        Create162(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2128 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create162(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = Expander.IsExpandedProperty, Value = true };
        trigger6.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextExpandSite));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Right };
        trigger7.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Right, TextExpandSite));
        trigger7.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Left, TextHeaderSite));
        trigger7.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text235]!, TextHeaderSite));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Up };
        trigger8.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top, TextExpandSite));
        trigger8.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Bottom, TextHeaderSite));
        trigger8.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text232]!, TextHeaderSite));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Left };
        trigger9.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Left, TextExpandSite));
        trigger9.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Right, TextHeaderSite));
        trigger9.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text233]!, TextHeaderSite));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger10.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger10);
    }

    /// <summary>Creates top level resource 66 of the dictionary (line 2273 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create169()
    {
        var style1 = new Style(typeof(GridSplitter));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(GridSplitter.PreviewStyleProperty, (Style)_resources[Text244]!));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var controlTemplate2 = new ControlTemplate(typeof(GridSplitter)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 68 of the dictionary (line 2294 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create171()
    {
        var style1 = new Style(typeof(GroupBox));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf("#D5DFE5")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text6));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid3.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text6));
        grid3.AppendChild(columnDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition8.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition8);
        var rowDefinition9 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition9.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition9);
        var rowDefinition10 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition10.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid3.AppendChild(rowDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text6));
        grid3.AppendChild(rowDefinition11);
        Create172(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(GroupBox)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2319 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create172(FrameworkElementFactory grid3)
    {
        var border12 = new FrameworkElementFactory(typeof(Border));
        border12.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("4"));
        border12.SetValue(Grid.RowProperty, 1);
        border12.SetValue(Grid.RowSpanProperty, Int3);
        border12.SetValue(Grid.ColumnProperty, 0);
        border12.SetValue(Grid.ColumnSpanProperty, Int4);
        border12.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border12.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border12.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid3.AppendChild(border12);
        var border13 = new FrameworkElementFactory(typeof(Border));
        border13.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("4"));
        border13.SetValue(Grid.RowProperty, 1);
        border13.SetValue(Grid.RowSpanProperty, Int3);
        border13.SetValue(Grid.ColumnSpanProperty, Int4);
        border13.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border13.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextWhite));
        var binding15 = new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextHeader };
        var binding16 = new Binding { Path = new(FrameworkElement.ActualWidthProperty), RelativeSource = RelativeSource.Self };
        var binding17 = new Binding { Path = new(FrameworkElement.ActualHeightProperty), RelativeSource = RelativeSource.Self };
        var multiBinding14 = new MultiBinding { Converter = (IMultiValueConverter)_resources[Text246]!, ConverterParameter = "7" };
        multiBinding14.Bindings.Add(binding15);
        multiBinding14.Bindings.Add(binding16);
        multiBinding14.Bindings.Add(binding17);
        border13.SetBinding(UIElement.OpacityMaskProperty, multiBinding14);
        var border18 = new FrameworkElementFactory(typeof(Border));
        border18.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border18.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        Create173(border18);
        border13.AppendChild(border18);
        grid3.AppendChild(border13);
        Create174(grid3);
    }

    /// <summary>Creates top level resource 81 of the dictionary (line 2524 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create187()
    {
        var style1 = new Style(typeof(ListBox));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text257]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text258]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border3.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text1));
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer));
        scrollViewer4.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        scrollViewer4.SetValue(UIElement.FocusableProperty, false);
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        scrollViewer4.AppendChild(itemsPresenter5);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(ListBox)) { VisualTree = border3 };
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text263]!, TextBd));
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text264]!, TextBd));
        controlTemplate2.Triggers.Add(trigger6);
        Create188(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 90 of the dictionary (line 2581 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create197()
    {
        var style1 = new Style(typeof(ListBoxItem));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("4,1")));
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
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text241]!));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        Create198(border3);
        var controlTemplate2 = new ControlTemplate(typeof(ListBoxItem)) { VisualTree = border3 };
        Create199(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2605 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create199(ControlTemplate controlTemplate2)
    {
        var multiTrigger4 = new MultiTrigger();
        multiTrigger4.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger4.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text269]!, TextBd));
        multiTrigger4.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text271]!, TextBd));
        controlTemplate2.Triggers.Add(multiTrigger4);
        var multiTrigger5 = new MultiTrigger();
        multiTrigger5.Conditions.Add(new Condition { Property = Selector.IsSelectionActiveProperty, Value = false });
        multiTrigger5.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger5.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text277]!, TextBd));
        multiTrigger5.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text279]!, TextBd));
        controlTemplate2.Triggers.Add(multiTrigger5);
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = Selector.IsSelectionActiveProperty, Value = true });
        multiTrigger6.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text273]!, TextBd));
        multiTrigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text275]!, TextBd));
        controlTemplate2.Triggers.Add(multiTrigger6);
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TextBd));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 96 of the dictionary (line 2772 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create209()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(Canvas.RightProperty, DoubleMinus9));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double18));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, new Binding { Path = new("ActualHeight"), RelativeSource = RelativeSource.TemplatedParent }));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text291]!));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        rectangle4.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.AppendChild(rectangle4);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 97 of the dictionary (line 2798 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create210()
    {
        var style1 = new Style(typeof(GridViewColumnHeader));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text294]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text291]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("2,0,2,0")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var border4 = new FrameworkElementFactory(typeof(Border), TextHeaderBorder);
        border4.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0101));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var grid5 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.MaxHeightProperty, Double7);
        grid5.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        grid5.AppendChild(rowDefinition7);
        var rectangle8 = new FrameworkElementFactory(typeof(Rectangle), TextUpperHighlight);
        rectangle8.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        rectangle8.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#FFE3F7FF"));
        grid5.AppendChild(rectangle8);
        var border9 = new FrameworkElementFactory(typeof(Border));
        border9.SetValue(Grid.RowSpanProperty, Int2);
        border9.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter), "HeaderContent");
        Create211(contentPresenter10);
        border9.AppendChild(contentPresenter10);
        grid5.AppendChild(border9);
        border4.AppendChild(grid5);
        grid3.AppendChild(border4);
        Create212(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = grid3 };
        Create213(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create214(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2841 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create212(FrameworkElementFactory grid3)
    {
        var border11 = new FrameworkElementFactory(typeof(Border), TextHeaderHoverBorder);
        border11.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1011));
        border11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,1,0,0"));
        grid3.AppendChild(border11);
        var border12 = new FrameworkElementFactory(typeof(Border), "HeaderPressBorder");
        border12.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1110));
        border12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,0,0,1"));
        grid3.AppendChild(border12);
        var canvas13 = new FrameworkElementFactory(typeof(Canvas));
        var thumb14 = new FrameworkElementFactory(typeof(Thumb), TextPART_HeaderGripper);
        thumb14.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text302]!);
        canvas13.AppendChild(thumb14);
        grid3.AppendChild(canvas13);
    }

    /// <summary>Adds more to an object of an earlier method (line 2853 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create213(ControlTemplate controlTemplate2)
    {
        var trigger11 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger11.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text296]!, TextHeaderBorder));
        trigger11.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FF88CBEB"), TextHeaderHoverBorder));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextUpperHighlight));
        trigger11.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent), TextPART_HeaderGripper));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger12.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text299]!, TextHeaderBorder));
        trigger12.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FF95DAF9"), TextHeaderHoverBorder));
        trigger12.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FF7A9EB1"), "HeaderPressBorder"));
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextUpperHighlight));
        trigger12.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#FFBCE4F9"), TextUpperHighlight));
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Hidden, TextPART_HeaderGripper));
        trigger12.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,1,0,0"), "HeaderContent"));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = FrameworkElement.HeightProperty, Value = double.NaN };
        trigger13.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double20));
        controlTemplate2.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger14.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger14);
    }

    /// <summary>Creates top level resource 98 of the dictionary (line 2948 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create215()
    {
        var style1 = new Style(typeof(ListView));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text255]!));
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
        Create188(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 104 of the dictionary (line 3064 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create222()
    {
        var style1 = new Style(typeof(ListViewItem));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text322]!));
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
        var border4 = new FrameworkElementFactory(typeof(Border), "InnerBorder");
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
        Create223(gridViewRowPresenter9);
        grid5.AppendChild(gridViewRowPresenter9);
        border4.AppendChild(grid5);
        border3.AppendChild(border4);
        var controlTemplate2 = new ControlTemplate(typeof(ListViewItem)) { VisualTree = border3 };
        Create224(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3107 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create224(ControlTemplate controlTemplate2)
    {
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text324]!));
        trigger10.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FFCCF0FF")));
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextUpperHighlight));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true };
        trigger11.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text327]!));
        trigger11.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FF98DDFB")));
        trigger11.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#80FFFFFF"), "InnerBorder"));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextUpperHighlight));
        trigger11.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#40FFFFFF"), TextUpperHighlight));
        controlTemplate2.Triggers.Add(trigger11);
        var multiTrigger12 = new MultiTrigger();
        multiTrigger12.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger12.Conditions.Add(new Condition { Property = Selector.IsSelectionActiveProperty, Value = false });
        multiTrigger12.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text333]!));
        multiTrigger12.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FFCFCFCF")));
        controlTemplate2.Triggers.Add(multiTrigger12);
        var multiTrigger13 = new MultiTrigger();
        multiTrigger13.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger13.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger13.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text330]!));
        multiTrigger13.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FF98DDFB")));
        controlTemplate2.Triggers.Add(multiTrigger13);
        var trigger14 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger14.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger14);
    }

    /// <summary>Creates top level resource 118 of the dictionary (line 3193 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create238()
    {
        var style1 = new Style(typeof(Menu));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text344]!));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.MenuFontFamilyKey)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.MenuFontSizeKey)));
        style1.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.MenuFontStyleKey)));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.MenuFontWeightKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, (Brush)_resources[Text348]!));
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

    /// <summary>Creates top level resource 124 of the dictionary (line 3232 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create244()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border2.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, (Brush)_resources[Text344]!);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        border3.AppendChild(contentPresenter4);
        border2.AppendChild(border3);
        return new(typeof(ContentControl)) { VisualTree = border2 };
    }
}
