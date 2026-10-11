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
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 10 of the theme dictionary themes/aerolite.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class AeroLiteNormalColorDictionary
{
    /// <summary>Creates top level resource 36 of the dictionary (line 1092 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create89()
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
        multiDataTrigger5.Setters.Add(new Setter(Border.BorderThicknessProperty, (Thickness)_resources[Text112]!, TextBd));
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
        Create90(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1129 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create90(Style style1)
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
        multiDataTrigger10.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text88]!));
        style1.Triggers.Add(multiDataTrigger10);
    }

    /// <summary>Creates top level resource 38 of the dictionary (line 1171 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create92()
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
        thumb6.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text104]!);
        grid3.AppendChild(thumb6);
        var thumb7 = new FrameworkElementFactory(typeof(Thumb), "PART_RightHeaderGripper");
        thumb7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        thumb7.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text104]!);
        grid3.AppendChild(thumb7);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridColumnHeader)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 39 of the dictionary (line 1205 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create93()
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
                Converter = (IValueConverter)_resources[Text91]!
            });
        Create94(control7);
        stackPanel5.AppendChild(control7);
        dataGridHeaderBorder4.AppendChild(stackPanel5);
        grid3.AppendChild(dataGridHeaderBorder4);
        Create95(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridRowHeader)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1229 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create95(FrameworkElementFactory grid3)
    {
        var thumb8 = new FrameworkElementFactory(typeof(Thumb), "PART_TopHeaderGripper");
        thumb8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        thumb8.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text105]!);
        grid3.AppendChild(thumb8);
        var thumb9 = new FrameworkElementFactory(typeof(Thumb), "PART_BottomHeaderGripper");
        thumb9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        thumb9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text105]!);
        grid3.AppendChild(thumb9);
    }

    /// <summary>Creates top level resource 45 of the dictionary (line 1259 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create101()
    {
        var style1 = new Style(typeof(ToggleButton));
        var border3 = new FrameworkElementFactory(typeof(Border), TextRootVisual);
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid4.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text19));
        grid4.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid4.AppendChild(rowDefinition6);
        var grid7 = new FrameworkElementFactory(typeof(Grid));
        var rotateTransform9 = new RotateTransform { Angle = DoubleMinus90 };
        ThemeBuildSupport.Freeze(rotateTransform9);
        var transformGroup8 = new TransformGroup();
        transformGroup8.Children.Add(rotateTransform9);
        ThemeBuildSupport.Freeze(transformGroup8);
        grid7.SetValue(FrameworkElement.LayoutTransformProperty, transformGroup8);
        var path10 = new FrameworkElementFactory(typeof(ShapePath), TextArrow2);
        path10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path10.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM115L455L815));
        path10.SetValue(Shape.StrokeProperty, (Brush)_resources[Text121]!);
        path10.SetValue(Shape.StrokeThicknessProperty, Double2);
        path10.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        grid7.AppendChild(path10);
        grid4.AppendChild(grid7);
        Create102(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create103(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1297 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create103(ControlTemplate controlTemplate2)
    {
        var trigger11 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger11.Setters.Add(new Setter(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1,4.5  L 4.5,1  L 8,4.5"), TextArrow2));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger12.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text123]!, TextArrow2));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text125]!, TextArrow2));
        controlTemplate2.Triggers.Add(trigger13);
    }

    /// <summary>Creates top level resource 46 of the dictionary (line 1311 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create104()
    {
        var style1 = new Style(typeof(ToggleButton));
        var border3 = new FrameworkElementFactory(typeof(Border), TextRootVisual);
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid4.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text19));
        grid4.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid4.AppendChild(columnDefinition6);
        var grid7 = new FrameworkElementFactory(typeof(Grid));
        var rotateTransform9 = new RotateTransform { Angle = Double180 };
        ThemeBuildSupport.Freeze(rotateTransform9);
        var transformGroup8 = new TransformGroup();
        transformGroup8.Children.Add(rotateTransform9);
        ThemeBuildSupport.Freeze(transformGroup8);
        grid7.SetValue(FrameworkElement.LayoutTransformProperty, transformGroup8);
        var path10 = new FrameworkElementFactory(typeof(ShapePath), TextArrow2);
        path10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path10.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM115L455L815));
        path10.SetValue(Shape.StrokeProperty, (Brush)_resources[Text121]!);
        path10.SetValue(Shape.StrokeThicknessProperty, Double2);
        path10.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        grid7.AppendChild(path10);
        grid4.AppendChild(grid7);
        Create105(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create103(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 47 of the dictionary (line 1363 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create107()
    {
        var style1 = new Style(typeof(ToggleButton));
        var border3 = new FrameworkElementFactory(typeof(Border), TextRootVisual);
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid4.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text19));
        grid4.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid4.AppendChild(rowDefinition6);
        var grid7 = new FrameworkElementFactory(typeof(Grid));
        var rotateTransform9 = new RotateTransform { Angle = Double90 };
        ThemeBuildSupport.Freeze(rotateTransform9);
        var transformGroup8 = new TransformGroup();
        transformGroup8.Children.Add(rotateTransform9);
        ThemeBuildSupport.Freeze(transformGroup8);
        grid7.SetValue(FrameworkElement.LayoutTransformProperty, transformGroup8);
        var path10 = new FrameworkElementFactory(typeof(ShapePath), TextArrow2);
        path10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path10.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM115L455L815));
        path10.SetValue(Shape.StrokeProperty, (Brush)_resources[Text121]!);
        path10.SetValue(Shape.StrokeThicknessProperty, Double2);
        path10.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        grid7.AppendChild(path10);
        grid4.AppendChild(grid7);
        Create102(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create103(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 48 of the dictionary (line 1415 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create110()
    {
        var style1 = new Style(typeof(ToggleButton));
        var border3 = new FrameworkElementFactory(typeof(Border), TextRootVisual);
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid4.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text19));
        grid4.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid4.AppendChild(columnDefinition6);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextArrow2);
        path7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path7.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM115L455L815));
        path7.SetValue(Shape.StrokeProperty, (Brush)_resources[Text121]!);
        path7.SetValue(Shape.StrokeThicknessProperty, Double2);
        path7.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        grid4.AppendChild(path7);
        var contentPresenter8 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter8.SetValue(Grid.ColumnProperty, 1);
        contentPresenter8.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        contentPresenter8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("4,0,0,0"));
        contentPresenter8.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter8.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid4.AppendChild(contentPresenter8);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create111(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1442 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create111(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger9.Setters.Add(new Setter(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1,4.5  L 4.5,1  L 8,4.5"), TextArrow2));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text123]!, TextArrow2));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger11.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text125]!, TextArrow2));
        controlTemplate2.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 49 of the dictionary (line 1457 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create112()
    {
        var style1 = new Style(typeof(Expander));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, (Brush)_resources[Text120]!));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("0,2")));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel), TextRootVisual);
        var toggleButton4 = new FrameworkElementFactory(typeof(ToggleButton), TextHeaderSite);
        toggleButton4.SetValue(ContentControl.ContentTemplateProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderTemplateProperty));
        toggleButton4.SetValue(ContentControl.ContentTemplateSelectorProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderTemplateSelectorProperty));
        toggleButton4.SetValue(ContentControl.ContentProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderProperty));
        toggleButton4.SetValue(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text127]!);
        toggleButton4.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(Expander.IsExpandedProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        toggleButton4.SetValue(Control.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        toggleButton4.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        toggleButton4.SetValue(Control.FontFamilyProperty, new TemplateBindingExtension(Control.FontFamilyProperty));
        toggleButton4.SetValue(Control.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));
        toggleButton4.SetValue(Control.FontStyleProperty, new TemplateBindingExtension(Control.FontStyleProperty));
        toggleButton4.SetValue(Control.FontStretchProperty, new TemplateBindingExtension(Control.FontStretchProperty));
        toggleButton4.SetValue(Control.FontWeightProperty, new TemplateBindingExtension(Control.FontWeightProperty));
        toggleButton4.SetValue(Control.HorizontalContentAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        toggleButton4.SetValue(Control.VerticalContentAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        toggleButton4.SetValue(DockPanel.DockProperty, Dock.Top);
        toggleButton4.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text139]!);
        Create113(toggleButton4);
        dockPanel3.AppendChild(toggleButton4);
        Create114(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(Expander)) { VisualTree = dockPanel3 };
        Create115(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1501 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create115(ControlTemplate controlTemplate2)
    {
        var trigger5 = new Trigger { Property = Expander.IsExpandedProperty, Value = true };
        trigger5.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextExpandSiteBorder));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TextRootVisual));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Right };
        trigger7.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Right, TextExpandSiteBorder));
        trigger7.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Left, TextHeaderSite));
        trigger7.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text129]!, TextHeaderSite));
        trigger7.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("2,0")));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Up };
        trigger8.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top, TextExpandSiteBorder));
        trigger8.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Bottom, TextHeaderSite));
        trigger8.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text136]!, TextHeaderSite));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Left };
        trigger9.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Left, TextExpandSiteBorder));
        trigger9.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Right, TextHeaderSite));
        trigger9.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text138]!, TextHeaderSite));
        trigger9.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("2,0")));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 56 of the dictionary (line 1622 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create122()
    {
        var style1 = new Style(typeof(GridSplitter));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(GridSplitter.PreviewStyleProperty, (Style)_resources[Text151]!));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var controlTemplate2 = new ControlTemplate(typeof(GridSplitter)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 59 of the dictionary (line 1643 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create125()
    {
        var style1 = new Style(typeof(GroupBox));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text153]!));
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
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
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
        rowDefinition10.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid3.AppendChild(rowDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text6));
        grid3.AppendChild(rowDefinition11);
        Create126(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(GroupBox)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1663 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create126(FrameworkElementFactory grid3)
    {
        var border12 = new FrameworkElementFactory(typeof(Border));
        border12.SetValue(Grid.RowProperty, 1);
        border12.SetValue(Grid.RowSpanProperty, Int3);
        border12.SetValue(Grid.ColumnProperty, 0);
        border12.SetValue(Grid.ColumnSpanProperty, Int4);
        border12.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border12.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border12.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid3.AppendChild(border12);
        var border13 = new FrameworkElementFactory(typeof(Border));
        border13.SetValue(Grid.RowProperty, 1);
        border13.SetValue(Grid.RowSpanProperty, Int3);
        border13.SetValue(Grid.ColumnSpanProperty, Int4);
        border13.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border13.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var binding15 = new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextHeader };
        var binding16 = new Binding { Path = new(FrameworkElement.ActualWidthProperty), RelativeSource = RelativeSource.Self };
        var binding17 = new Binding { Path = new(FrameworkElement.ActualHeightProperty), RelativeSource = RelativeSource.Self };
        var multiBinding14 = new MultiBinding { Converter = (IMultiValueConverter)_resources[Text155]!, ConverterParameter = "7" };
        multiBinding14.Bindings.Add(binding15);
        multiBinding14.Bindings.Add(binding16);
        multiBinding14.Bindings.Add(binding17);
        border13.SetBinding(UIElement.OpacityMaskProperty, multiBinding14);
        grid3.AppendChild(border13);
        var border18 = new FrameworkElementFactory(typeof(Border), TextHeader);
        border18.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text3030));
        border18.SetValue(Grid.RowProperty, 0);
        border18.SetValue(Grid.RowSpanProperty, Int2);
        Create127(border18);
        grid3.AppendChild(border18);
        Create128(grid3);
    }

    /// <summary>Creates top level resource 66 of the dictionary (line 1854 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create135()
    {
        var style1 = new Style(typeof(ListBox));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text163]!));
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
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
        controlTemplate2.Triggers.Add(trigger6);
        Create136(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 75 of the dictionary (line 1922 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create145()
    {
        var style1 = new Style(typeof(ListBoxItem));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text41)));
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
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text148]!));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        Create146(border3);
        var controlTemplate2 = new ControlTemplate(typeof(ListBoxItem)) { VisualTree = border3 };
        Create147(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1946 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create147(ControlTemplate controlTemplate2)
    {
        var multiTrigger4 = new MultiTrigger();
        multiTrigger4.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger4.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text168]!, TextBd));
        multiTrigger4.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text170]!, TextBd));
        controlTemplate2.Triggers.Add(multiTrigger4);
        var multiTrigger5 = new MultiTrigger();
        multiTrigger5.Conditions.Add(new Condition { Property = Selector.IsSelectionActiveProperty, Value = false });
        multiTrigger5.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger5.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text176]!, TextBd));
        multiTrigger5.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text178]!, TextBd));
        controlTemplate2.Triggers.Add(multiTrigger5);
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = Selector.IsSelectionActiveProperty, Value = true });
        multiTrigger6.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text172]!, TextBd));
        multiTrigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text174]!, TextBd));
        controlTemplate2.Triggers.Add(multiTrigger6);
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TextBd));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 78 of the dictionary (line 2095 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create154()
    {
        var style1 = new Style(typeof(GridViewColumnHeader));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextFFFFFFFF)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FFDEDFE1")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("2,0,2,0")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var border4 = new FrameworkElementFactory(typeof(Border), TextContentContainer);
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter5.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter5.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border4.AppendChild(contentPresenter5);
        grid3.AppendChild(border4);
        var canvas6 = new FrameworkElementFactory(typeof(Canvas));
        var thumb7 = new FrameworkElementFactory(typeof(Thumb), "PART_HeaderGripper");
        thumb7.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text189]!);
        thumb7.SetValue(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        canvas6.AppendChild(thumb7);
        grid3.AppendChild(canvas6);
        var controlTemplate2 = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = grid3 };
        Create155(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create156(style1);
        return style1;
    }

    /// <summary>Creates top level resource 79 of the dictionary (line 2180 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create157()
    {
        var style1 = new Style(typeof(ListView));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text163]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer));
        scrollViewer4.SetResourceReference(FrameworkElement.StyleProperty, GridView.GridViewScrollViewerStyleKey);
        scrollViewer4.SetValue(UIElement.FocusableProperty, false);
        scrollViewer4.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        scrollViewer4.AppendChild(itemsPresenter5);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(ListView)) { VisualTree = border3 };
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
        controlTemplate2.Triggers.Add(trigger6);
        Create136(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 80 of the dictionary (line 2224 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create159()
    {
        var style1 = new Style(typeof(ListViewItem));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text41)));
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
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text148]!));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        Create160(border3);
        var controlTemplate2 = new ControlTemplate(typeof(ListViewItem)) { VisualTree = border3 };
        Create147(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 97 of the dictionary (line 2301 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create178()
    {
        var style1 = new Style(typeof(Menu));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text205]!));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.MenuFontFamilyKey)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.MenuFontSizeKey)));
        style1.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.MenuFontStyleKey)));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.MenuFontWeightKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, (Brush)_resources[Text208]!));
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

    /// <summary>Creates top level resource 103 of the dictionary (line 2339 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create184()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, (Brush)_resources[Text201]!);
        border2.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text203]!);
        border2.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border2.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, (Brush)_resources[Text209]!);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        border3.AppendChild(contentPresenter4);
        border2.AppendChild(border3);
        return new(typeof(ContentControl)) { VisualTree = border2 };
    }

    /// <summary>Creates top level resource 104 of the dictionary (line 2355 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create185()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Hover));
        var border3 = new FrameworkElementFactory(typeof(Border), TextTemplateRoot);
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border3.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border3.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text6));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text214]!, TextTemplateRoot));
        trigger5.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text216]!, TextTemplateRoot));
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 105 of the dictionary (line 2381 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create186()
    {
        var style1 = new Style(typeof(ScrollViewer));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid3.AppendChild(columnDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid3.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition7);
        var border8 = new FrameworkElementFactory(typeof(Border));
        border8.SetValue(Grid.ColumnProperty, 0);
        border8.SetValue(Grid.RowProperty, 1);
        var scrollContentPresenter9 = new FrameworkElementFactory(typeof(ScrollContentPresenter));
        scrollContentPresenter9.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        scrollContentPresenter9.SetValue(ScrollContentPresenter.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        border8.AppendChild(scrollContentPresenter9);
        grid3.AppendChild(border8);
        var repeatButton10 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton10.SetValue(Grid.ColumnProperty, 0);
        repeatButton10.SetValue(Grid.RowProperty, 0);
        Create187(repeatButton10);
        grid3.AppendChild(repeatButton10);
        Create188(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2403 of the XAML).</summary>
    /// <param name="repeatButton10">The object to add to.</param>
    private void Create187(FrameworkElementFactory repeatButton10)
    {
        repeatButton10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text235]!);
        repeatButton10.SetValue(ButtonBase.CommandProperty, ScrollBar.LineUpCommand);
        repeatButton10.SetBinding(ButtonBase.CommandTargetProperty, new Binding { RelativeSource = RelativeSource.TemplatedParent });
        repeatButton10.SetValue(UIElement.FocusableProperty, false);
        var binding12 = new Binding { Path = new(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding13 = new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding14 = new Binding { Path = new(ScrollViewer.ExtentHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding15 = new Binding { Path = new(ScrollViewer.ViewportHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding11 = new MultiBinding { ConverterParameter = Text0, Converter = (IMultiValueConverter)_resources[Text225]!, FallbackValue = "Visibility.Collapsed" };
        multiBinding11.Bindings.Add(binding12);
        multiBinding11.Bindings.Add(binding13);
        multiBinding11.Bindings.Add(binding14);
        multiBinding11.Bindings.Add(binding15);
        repeatButton10.SetBinding(UIElement.VisibilityProperty, multiBinding11);
        var path16 = new FrameworkElementFactory(typeof(ShapePath));
        path16.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text228]!);
        path16.SetResourceReference(Shape.FillProperty, SystemColors.MenuTextBrushKey);
        repeatButton10.AppendChild(path16);
    }

    /// <summary>Adds more to an object of an earlier method (line 2422 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create188(FrameworkElementFactory grid3)
    {
        var repeatButton11 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton11.SetValue(Grid.ColumnProperty, 0);
        repeatButton11.SetValue(Grid.RowProperty, Int2);
        repeatButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text235]!);
        repeatButton11.SetValue(ButtonBase.CommandProperty, ScrollBar.LineDownCommand);
        repeatButton11.SetBinding(ButtonBase.CommandTargetProperty, new Binding { RelativeSource = RelativeSource.TemplatedParent });
        repeatButton11.SetValue(UIElement.FocusableProperty, false);
        var binding13 = new Binding { Path = new(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding14 = new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding15 = new Binding { Path = new(ScrollViewer.ExtentHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding16 = new Binding { Path = new(ScrollViewer.ViewportHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding12 = new MultiBinding { ConverterParameter = "100", Converter = (IMultiValueConverter)_resources[Text225]!, FallbackValue = "Visibility.Collapsed" };
        multiBinding12.Bindings.Add(binding13);
        multiBinding12.Bindings.Add(binding14);
        multiBinding12.Bindings.Add(binding15);
        multiBinding12.Bindings.Add(binding16);
        repeatButton11.SetBinding(UIElement.VisibilityProperty, multiBinding12);
        var path17 = new FrameworkElementFactory(typeof(ShapePath));
        path17.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text226]!);
        path17.SetResourceReference(Shape.FillProperty, SystemColors.MenuTextBrushKey);
        repeatButton11.AppendChild(path17);
        grid3.AppendChild(repeatButton11);
    }

    /// <summary>Creates top level resource 107 of the dictionary (line 2470 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create190()
    {
        var border2 = new FrameworkElementFactory(typeof(Border), TextTemplateRoot);
        border2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition5);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter6.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        contentPresenter6.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter6.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        contentPresenter6.SetValue(FrameworkElement.WidthProperty, Double16);
        contentPresenter6.SetValue(FrameworkElement.HeightProperty, Double16);
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3));
        grid3.AppendChild(contentPresenter6);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextGlyphPanel);
        path7.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text232]!);
        path7.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3));
        path7.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        path7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        Create191(path7);
        grid3.AppendChild(path7);
        Create192(grid3);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border2 };
        Create193(controlTemplate1);
        return controlTemplate1;
    }
}
