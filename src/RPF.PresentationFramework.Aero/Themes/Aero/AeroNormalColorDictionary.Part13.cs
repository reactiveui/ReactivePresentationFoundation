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
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 13 of the theme dictionary themes/aero.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class AeroNormalColorDictionary
{
    /// <summary>Creates top level resource 4 of the dictionary (line 61 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create4()
    {
        var style1 = new Style(typeof(ButtonBase));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text0]!));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text3]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text10]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var buttonChrome3 = new FrameworkElementFactory(typeof(ButtonChrome), TextChrome);
        buttonChrome3.SetValue(ButtonChrome.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        buttonChrome3.SetValue(ButtonChrome.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        buttonChrome3.SetValue(ButtonChrome.RenderDefaultedProperty, new TemplateBindingExtension(Button.IsDefaultedProperty));
        buttonChrome3.SetValue(ButtonChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        buttonChrome3.SetValue(ButtonChrome.RenderPressedProperty, new TemplateBindingExtension(ButtonBase.IsPressedProperty));
        buttonChrome3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        buttonChrome3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ButtonBase)) { VisualTree = buttonChrome3 };
        var trigger5 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger5.Setters.Add(new Setter(ButtonChrome.RenderDefaultedProperty, true, TextChrome));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        Create5(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        Create6(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 5 of the dictionary (line 120 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create7()
    {
        var style1 = new Style(typeof(ToggleButton), (Style)_resources[Text122]!);
        var multiDataTrigger2 = new MultiDataTrigger();
        multiDataTrigger2.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger2.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ToggleButton.IsCheckedProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger2.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(UIElement.IsKeyboardFocusedProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger2.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey)));
        style1.Triggers.Add(multiDataTrigger2);
        var multiDataTrigger3 = new MultiDataTrigger();
        multiDataTrigger3.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger3.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ToggleButton.IsCheckedProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger3.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(UIElement.IsKeyboardFocusedProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger3.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        style1.Triggers.Add(multiDataTrigger3);
        return style1;
    }

    /// <summary>Creates top level resource 6 of the dictionary (line 143 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create8()
    {
        var style1 = new Style(typeof(RepeatButton), (Style)_resources[Text122]!);
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        return style1;
    }

    /// <summary>Creates top level resource 7 of the dictionary (line 150 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create9()
    {
        return new(typeof(Button), (Style)_resources[Text122]!);
    }

    /// <summary>Creates top level resource 18 of the dictionary (line 749 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create60()
    {
        var style1 = new Style(typeof(CheckBox));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text99]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text101]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text95]!));
        var bulletDecorator3 = new FrameworkElementFactory(typeof(BulletDecorator));
        bulletDecorator3.SetValue(BulletDecorator.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        bulletDecorator3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var bulletChrome4 = new FrameworkElementFactory(typeof(BulletChrome));
        bulletChrome4.SetValue(BulletChrome.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        bulletChrome4.SetValue(BulletChrome.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        bulletChrome4.SetValue(BulletChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        bulletChrome4.SetValue(BulletChrome.RenderPressedProperty, new TemplateBindingExtension(ButtonBase.IsPressedProperty));
        bulletChrome4.SetValue(BulletChrome.IsCheckedProperty, new TemplateBindingExtension(ToggleButton.IsCheckedProperty));
        bulletDecorator3.AppendChild(bulletChrome4);
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter5.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        bulletDecorator3.AppendChild(contentPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(CheckBox)) { VisualTree = bulletDecorator3 };
        var trigger6 = new Trigger { Property = ContentControl.HasContentProperty, Value = true };
        trigger6.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text93]!));
        trigger6.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text4000)));
        controlTemplate2.Triggers.Add(trigger6);
        Create61(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 21 of the dictionary (line 825 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create64()
    {
        var style1 = new Style(typeof(ComboBoxItem));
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
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text3030)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        Create65(contentPresenter4);
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ComboBoxItem)) { VisualTree = border3 };
        Create66(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 849 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create66(ControlTemplate controlTemplate2)
    {
        var trigger5 = new Trigger { Property = ComboBoxItem.IsHighlightedProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), TextBd));
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger6);
        var multiDataTrigger7 = new MultiDataTrigger();
        multiDataTrigger7.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger7.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text106]!));
        controlTemplate2.Triggers.Add(multiDataTrigger7);
    }

    /// <summary>Creates top level resource 52 of the dictionary (line 1524 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create116()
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
        multiDataTrigger5.Setters.Add(new Setter(Border.BorderThicknessProperty, (Thickness)_resources[Text162]!, TextBd));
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
        Create117(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1561 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create117(Style style1)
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
        multiDataTrigger10.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text138]!));
        style1.Triggers.Add(multiDataTrigger10);
    }

    /// <summary>Creates top level resource 54 of the dictionary (line 1603 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create119()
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
        thumb6.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text154]!);
        grid3.AppendChild(thumb6);
        var thumb7 = new FrameworkElementFactory(typeof(Thumb), "PART_RightHeaderGripper");
        thumb7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        thumb7.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text154]!);
        grid3.AppendChild(thumb7);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridColumnHeader)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 55 of the dictionary (line 1637 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create120()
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
                Path = new(Text03, Validation.HasErrorProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGridRow) },
                Converter = (IValueConverter)_resources[Text141]!
            });
        Create121(control7);
        stackPanel5.AppendChild(control7);
        dataGridHeaderBorder4.AppendChild(stackPanel5);
        grid3.AppendChild(dataGridHeaderBorder4);
        Create122(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridRowHeader)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1661 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create122(FrameworkElementFactory grid3)
    {
        var thumb8 = new FrameworkElementFactory(typeof(Thumb), "PART_TopHeaderGripper");
        thumb8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        thumb8.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text155]!);
        grid3.AppendChild(thumb8);
        var thumb9 = new FrameworkElementFactory(typeof(Thumb), "PART_BottomHeaderGripper");
        thumb9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        thumb9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text155]!);
        grid3.AppendChild(thumb9);
    }

    /// <summary>Creates top level resource 74 of the dictionary (line 2049 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create168()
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
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid4.AppendChild(columnDefinition6);
        var ellipse7 = new FrameworkElementFactory(typeof(Ellipse), TextCircle);
        ellipse7.SetValue(FrameworkElement.WidthProperty, Double19);
        ellipse7.SetValue(FrameworkElement.HeightProperty, Double19);
        ellipse7.SetValue(Shape.StrokeProperty, (Brush)_resources[Text240]!);
        ellipse7.SetValue(Shape.FillProperty, (Brush)_resources[Text242]!);
        ellipse7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        ellipse7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid4.AppendChild(ellipse7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextArrow2);
        path8.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path8.SetValue(Shape.StrokeProperty, (Brush)_resources[Text243]!);
        path8.SetValue(Shape.StrokeThicknessProperty, Double2);
        path8.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1,1.5 L 4.5,5 L 8,1.5"));
        grid4.AppendChild(path8);
        Create169(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create170(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2084 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create170(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger9.Setters.Add(new Setter(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1,4.5  L 4.5,1  L 8,4.5"), TextArrow2));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text245]!, TextCircle));
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text247]!, TextCircle));
        trigger10.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text248]!, TextArrow2));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger11.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text250]!, TextCircle));
        trigger11.Setters.Add(new Setter(Shape.StrokeThicknessProperty, Double1_5, TextCircle));
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text252]!, TextCircle));
        trigger11.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text253]!, TextArrow2));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text255]!, TextCircle));
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text256]!, TextCircle));
        trigger12.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text257]!, TextArrow2));
        controlTemplate2.Triggers.Add(trigger12);
    }

    /// <summary>Creates top level resource 75 of the dictionary (line 2134 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create171()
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
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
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
        ellipse10.SetValue(Shape.StrokeProperty, (Brush)_resources[Text240]!);
        ellipse10.SetValue(Shape.FillProperty, (Brush)_resources[Text242]!);
        ellipse10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        ellipse10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid7.AppendChild(ellipse10);
        var path11 = new FrameworkElementFactory(typeof(ShapePath), TextArrow2);
        Create172(path11);
        grid7.AppendChild(path11);
        grid4.AppendChild(grid7);
        Create173(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create174(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2163 of the XAML).</summary>
    /// <param name="path11">The object to add to.</param>
    private void Create172(FrameworkElementFactory path11)
    {
        path11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path11.SetValue(Shape.StrokeProperty, (Brush)_resources[Text243]!);
        path11.SetValue(Shape.StrokeThicknessProperty, Double2);
        path11.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        path11.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1,1.5 L 4.5,5 L 8,1.5"));
    }

    /// <summary>Adds more to an object of an earlier method (line 2180 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create174(ControlTemplate controlTemplate2)
    {
        var trigger12 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger12.Setters.Add(new Setter(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1,4.5  L 4.5,1  L 8,4.5"), TextArrow2));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text245]!, TextCircle));
        trigger13.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text247]!, TextCircle));
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text248]!, TextArrow2));
        controlTemplate2.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger14.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text250]!, TextCircle));
        trigger14.Setters.Add(new Setter(Shape.StrokeThicknessProperty, Double1_5, TextCircle));
        trigger14.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text252]!, TextCircle));
        trigger14.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text253]!, TextArrow2));
        controlTemplate2.Triggers.Add(trigger14);
        var trigger15 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger15.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text255]!, TextCircle));
        trigger15.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text256]!, TextCircle));
        trigger15.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text257]!, TextArrow2));
        controlTemplate2.Triggers.Add(trigger15);
    }

    /// <summary>Creates top level resource 76 of the dictionary (line 2230 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create175()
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
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text36));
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
        ellipse10.SetValue(Shape.StrokeProperty, (Brush)_resources[Text240]!);
        ellipse10.SetValue(Shape.FillProperty, (Brush)_resources[Text242]!);
        ellipse10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        ellipse10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid7.AppendChild(ellipse10);
        var path11 = new FrameworkElementFactory(typeof(ShapePath), TextArrow2);
        Create172(path11);
        grid7.AppendChild(path11);
        grid4.AppendChild(grid7);
        Create177(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create174(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 77 of the dictionary (line 2326 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create179()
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
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text36));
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
        ellipse10.SetValue(Shape.StrokeProperty, (Brush)_resources[Text240]!);
        ellipse10.SetValue(Shape.FillProperty, (Brush)_resources[Text242]!);
        ellipse10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        ellipse10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid7.AppendChild(ellipse10);
        var path11 = new FrameworkElementFactory(typeof(ShapePath), TextArrow2);
        Create172(path11);
        grid7.AppendChild(path11);
        grid4.AppendChild(grid7);
        Create177(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create174(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 78 of the dictionary (line 2424 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create183()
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
        border3.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text32));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var dockPanel4 = new FrameworkElementFactory(typeof(DockPanel));
        var toggleButton5 = new FrameworkElementFactory(typeof(ToggleButton), TextHeaderSite);
        toggleButton5.SetValue(DockPanel.DockProperty, Dock.Top);
        toggleButton5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        toggleButton5.SetValue(FrameworkElement.MinWidthProperty, 0.0);
        toggleButton5.SetValue(FrameworkElement.MinHeightProperty, 0.0);
        toggleButton5.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text259]!);
        toggleButton5.SetValue(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text258]!);
        toggleButton5.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(Expander.IsExpandedProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        toggleButton5.SetValue(ContentControl.ContentProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderProperty));
        toggleButton5.SetValue(ContentControl.ContentTemplateProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderTemplateProperty));
        toggleButton5.SetValue(ContentControl.ContentTemplateSelectorProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderTemplateSelectorProperty));
        toggleButton5.SetValue(Control.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        Create184(toggleButton5);
        dockPanel4.AppendChild(toggleButton5);
        Create185(dockPanel4);
        border3.AppendChild(dockPanel4);
        var controlTemplate2 = new ControlTemplate(typeof(Expander)) { VisualTree = border3 };
        Create186(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2477 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create186(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = Expander.IsExpandedProperty, Value = true };
        trigger6.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextExpandSite));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Right };
        trigger7.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Right, TextExpandSite));
        trigger7.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Left, TextHeaderSite));
        trigger7.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text268]!, TextHeaderSite));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Up };
        trigger8.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top, TextExpandSite));
        trigger8.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Bottom, TextHeaderSite));
        trigger8.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text265]!, TextHeaderSite));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Left };
        trigger9.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Left, TextExpandSite));
        trigger9.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Right, TextHeaderSite));
        trigger9.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text266]!, TextHeaderSite));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger10.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger10);
    }

    /// <summary>Creates top level resource 83 of the dictionary (line 2600 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create191()
    {
        var style1 = new Style(typeof(GridSplitter));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(GridSplitter.PreviewStyleProperty, (Style)_resources[Text274]!));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var controlTemplate2 = new ControlTemplate(typeof(GridSplitter)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 85 of the dictionary (line 2621 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create193()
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
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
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
        rowDefinition10.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid3.AppendChild(rowDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text6));
        grid3.AppendChild(rowDefinition11);
        Create194(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(GroupBox)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2646 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create194(FrameworkElementFactory grid3)
    {
        var border12 = new FrameworkElementFactory(typeof(Border));
        border12.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text4));
        border12.SetValue(Grid.RowProperty, 1);
        border12.SetValue(Grid.RowSpanProperty, Int3);
        border12.SetValue(Grid.ColumnProperty, 0);
        border12.SetValue(Grid.ColumnSpanProperty, Int4);
        border12.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border12.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border12.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid3.AppendChild(border12);
        var border13 = new FrameworkElementFactory(typeof(Border));
        border13.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text4));
        border13.SetValue(Grid.RowProperty, 1);
        border13.SetValue(Grid.RowSpanProperty, Int3);
        border13.SetValue(Grid.ColumnSpanProperty, Int4);
        border13.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border13.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextWhite));
        var binding15 = new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextHeader };
        var binding16 = new Binding { Path = new(FrameworkElement.ActualWidthProperty), RelativeSource = RelativeSource.Self };
        var binding17 = new Binding { Path = new(FrameworkElement.ActualHeightProperty), RelativeSource = RelativeSource.Self };
        var multiBinding14 = new MultiBinding { Converter = (IMultiValueConverter)_resources[Text276]!, ConverterParameter = "7" };
        multiBinding14.Bindings.Add(binding15);
        multiBinding14.Bindings.Add(binding16);
        multiBinding14.Bindings.Add(binding17);
        border13.SetBinding(UIElement.OpacityMaskProperty, multiBinding14);
        var border18 = new FrameworkElementFactory(typeof(Border));
        border18.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border18.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        Create195(border18);
        border13.AppendChild(border18);
        grid3.AppendChild(border13);
        Create196(grid3);
    }

    /// <summary>Creates top level resource 92 of the dictionary (line 2848 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create203()
    {
        var style1 = new Style(typeof(ListBox));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text285]!));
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
        Create204(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 94 of the dictionary (line 2924 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create206()
    {
        var style1 = new Style(typeof(ListBoxItem));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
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
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2000)));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        Create65(contentPresenter4);
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ListBoxItem)) { VisualTree = border3 };
        Create208(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2948 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create208(ControlTemplate controlTemplate2)
    {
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
        var multiDataTrigger8 = new MultiDataTrigger();
        multiDataTrigger8.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger8.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text287]!));
        controlTemplate2.Triggers.Add(multiDataTrigger8);
    }

    /// <summary>Creates top level resource 100 of the dictionary (line 3123 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create218()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(Canvas.RightProperty, DoubleMinus9));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double18));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, new Binding { Path = new("ActualHeight"), RelativeSource = RelativeSource.TemplatedParent }));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text02)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text297]!));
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

    /// <summary>Creates top level resource 101 of the dictionary (line 3149 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create219()
    {
        var style1 = new Style(typeof(GridViewColumnHeader));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text300]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text297]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text02)));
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
        Create220(contentPresenter10);
        border9.AppendChild(contentPresenter10);
        grid5.AppendChild(border9);
        border4.AppendChild(grid5);
        grid3.AppendChild(border4);
        Create221(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = grid3 };
        Create222(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create223(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3192 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create221(FrameworkElementFactory grid3)
    {
        var border11 = new FrameworkElementFactory(typeof(Border), TextHeaderHoverBorder);
        border11.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1011));
        border11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,1,0,0"));
        grid3.AppendChild(border11);
        var border12 = new FrameworkElementFactory(typeof(Border), "HeaderPressBorder");
        border12.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf("1,1,1,0"));
        border12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,0,0,1"));
        grid3.AppendChild(border12);
        var canvas13 = new FrameworkElementFactory(typeof(Canvas));
        var thumb14 = new FrameworkElementFactory(typeof(Thumb), TextPART_HeaderGripper);
        thumb14.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text308]!);
        canvas13.AppendChild(thumb14);
        grid3.AppendChild(canvas13);
    }

    /// <summary>Adds more to an object of an earlier method (line 3204 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create222(ControlTemplate controlTemplate2)
    {
        var trigger11 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger11.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text302]!, TextHeaderBorder));
        trigger11.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FF88CBEB"), TextHeaderHoverBorder));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextUpperHighlight));
        trigger11.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent), TextPART_HeaderGripper));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger12.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text305]!, TextHeaderBorder));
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
}
