// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Royale/Themes/Royale.NormalColor.xaml.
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

/// <summary>Part 12 of the theme dictionary themes/royale.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class RoyaleNormalColorDictionary
{
    /// <summary>Creates top level resource 4 of the dictionary (line 63 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create4()
    {
        var style1 = new Style(typeof(ButtonBase));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text0]!));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text32]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text10]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var buttonChrome3 = new FrameworkElementFactory(typeof(ButtonChrome), TextChrome);
        buttonChrome3.SetValue(ButtonChrome.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        buttonChrome3.SetValue(ButtonChrome.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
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
        trigger6.Setters.Add(new Setter(ButtonChrome.RenderPressedProperty, true, TextChrome));
        controlTemplate2.Triggers.Add(trigger6);
        Create5(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 5 of the dictionary (line 118 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create6()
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

    /// <summary>Creates top level resource 6 of the dictionary (line 141 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create7()
    {
        var style1 = new Style(typeof(RepeatButton), (Style)_resources[Text122]!);
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        return style1;
    }

    /// <summary>Creates top level resource 7 of the dictionary (line 148 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create8()
    {
        return new(typeof(Button), (Style)_resources[Text122]!);
    }

    /// <summary>Creates top level resource 18 of the dictionary (line 760 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create59()
    {
        var style1 = new Style(typeof(CheckBox));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text95]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text97]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text91]!));
        var bulletDecorator3 = new FrameworkElementFactory(typeof(BulletDecorator));
        bulletDecorator3.SetValue(BulletDecorator.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        bulletDecorator3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var bulletChrome4 = new FrameworkElementFactory(typeof(BulletChrome));
        bulletChrome4.SetValue(BulletChrome.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        bulletChrome4.SetValue(BulletChrome.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        bulletChrome4.SetValue(BulletChrome.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        bulletChrome4.SetValue(BulletChrome.IsCheckedProperty, new TemplateBindingExtension(ToggleButton.IsCheckedProperty));
        bulletChrome4.SetValue(BulletChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        bulletChrome4.SetValue(BulletChrome.RenderPressedProperty, new TemplateBindingExtension(ButtonBase.IsPressedProperty));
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
        trigger6.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text89]!));
        trigger6.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2000)));
        controlTemplate2.Triggers.Add(trigger6);
        Create5(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 21 of the dictionary (line 836 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create63()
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
        Create64(contentPresenter4);
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ComboBoxItem)) { VisualTree = border3 };
        Create65(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 860 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create65(ControlTemplate controlTemplate2)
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
        multiDataTrigger7.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text103]!));
        controlTemplate2.Triggers.Add(multiDataTrigger7);
    }

    /// <summary>Creates top level resource 52 of the dictionary (line 1522 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create114()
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
        multiDataTrigger5.Setters.Add(new Setter(Border.BorderThicknessProperty, (Thickness)_resources[Text154]!, TextBd));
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
        Create115(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1559 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create115(Style style1)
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
        multiDataTrigger10.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text131]!));
        style1.Triggers.Add(multiDataTrigger10);
    }

    /// <summary>Creates top level resource 54 of the dictionary (line 1601 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create117()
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
        thumb6.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text147]!);
        grid3.AppendChild(thumb6);
        var thumb7 = new FrameworkElementFactory(typeof(Thumb), "PART_RightHeaderGripper");
        thumb7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        thumb7.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text147]!);
        grid3.AppendChild(thumb7);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridColumnHeader)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 55 of the dictionary (line 1635 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create118()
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
                Converter = (IValueConverter)_resources[Text134]!
            });
        Create119(control7);
        stackPanel5.AppendChild(control7);
        dataGridHeaderBorder4.AppendChild(stackPanel5);
        grid3.AppendChild(dataGridHeaderBorder4);
        Create120(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridRowHeader)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1659 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create120(FrameworkElementFactory grid3)
    {
        var thumb8 = new FrameworkElementFactory(typeof(Thumb), "PART_TopHeaderGripper");
        thumb8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        thumb8.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text148]!);
        grid3.AppendChild(thumb8);
        var thumb9 = new FrameworkElementFactory(typeof(Thumb), "PART_BottomHeaderGripper");
        thumb9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        thumb9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text148]!);
        grid3.AppendChild(thumb9);
    }

    /// <summary>Creates top level resource 64 of the dictionary (line 2290 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create171()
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
        toggleButton5.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text224]!);
        toggleButton5.SetValue(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text221]!);
        toggleButton5.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(Expander.IsExpandedProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        toggleButton5.SetValue(ContentControl.ContentProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderProperty));
        toggleButton5.SetValue(ContentControl.ContentTemplateProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderTemplateProperty));
        toggleButton5.SetValue(ContentControl.ContentTemplateSelectorProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderTemplateSelectorProperty));
        toggleButton5.SetValue(Control.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        Create172(toggleButton5);
        dockPanel4.AppendChild(toggleButton5);
        Create173(dockPanel4);
        border3.AppendChild(dockPanel4);
        var controlTemplate2 = new ControlTemplate(typeof(Expander)) { VisualTree = border3 };
        Create174(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2343 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create174(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = Expander.IsExpandedProperty, Value = true };
        trigger6.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextExpandSite));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Right };
        trigger7.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Right, TextExpandSite));
        trigger7.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Left, TextHeaderSite));
        trigger7.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text239]!, TextHeaderSite));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Up };
        trigger8.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top, TextExpandSite));
        trigger8.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Bottom, TextHeaderSite));
        trigger8.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text235]!, TextHeaderSite));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Left };
        trigger9.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Left, TextExpandSite));
        trigger9.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Right, TextHeaderSite));
        trigger9.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text237]!, TextHeaderSite));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger10.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger10);
    }

    /// <summary>Creates top level resource 69 of the dictionary (line 2465 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create179()
    {
        var style1 = new Style(typeof(GridSplitter));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(GridSplitter.PreviewStyleProperty, (Style)_resources[Text245]!));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var controlTemplate2 = new ControlTemplate(typeof(GridSplitter)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 73 of the dictionary (line 2493 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create183()
    {
        var style1 = new Style(typeof(GroupBox));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text247]!));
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
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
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
        rowDefinition10.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text33));
        grid3.AppendChild(rowDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text6));
        grid3.AppendChild(rowDefinition11);
        Create184(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(GroupBox)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2518 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create184(FrameworkElementFactory grid3)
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
        border13.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var binding15 = new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextHeader };
        var binding16 = new Binding { Path = new(FrameworkElement.ActualWidthProperty), RelativeSource = RelativeSource.Self };
        var binding17 = new Binding { Path = new(FrameworkElement.ActualHeightProperty), RelativeSource = RelativeSource.Self };
        var multiBinding14 = new MultiBinding { Converter = (IMultiValueConverter)_resources[Text251]!, ConverterParameter = "7" };
        multiBinding14.Bindings.Add(binding15);
        multiBinding14.Bindings.Add(binding16);
        multiBinding14.Bindings.Add(binding17);
        border13.SetBinding(UIElement.OpacityMaskProperty, multiBinding14);
        grid3.AppendChild(border13);
        var border18 = new FrameworkElementFactory(typeof(Border), TextHeader);
        border18.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text3030));
        Create185(border18);
        grid3.AppendChild(border18);
        Create186(grid3);
    }

    /// <summary>Adds more to an object of an earlier method (line 2547 of the XAML).</summary>
    /// <param name="border18">The object to add to.</param>
    private void Create185(FrameworkElementFactory border18)
    {
        border18.SetValue(Grid.RowProperty, 0);
        border18.SetValue(Grid.RowSpanProperty, Int2);
        border18.SetValue(Grid.ColumnProperty, 1);
        var contentPresenter19 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter19.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter19.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter19.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter19.SetValue(TextElement.ForegroundProperty, (Brush)_resources[Text249]!);
        border18.AppendChild(contentPresenter19);
    }

    /// <summary>Creates top level resource 80 of the dictionary (line 2712 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create193()
    {
        var style1 = new Style(typeof(ListBox));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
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
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
        controlTemplate2.Triggers.Add(trigger6);
        Create194(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 82 of the dictionary (line 2788 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create196()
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
        Create64(contentPresenter4);
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ListBoxItem)) { VisualTree = border3 };
        Create198(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2812 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create198(ControlTemplate controlTemplate2)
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
        multiDataTrigger8.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text260]!));
        controlTemplate2.Triggers.Add(multiDataTrigger8);
    }

    /// <summary>Creates top level resource 87 of the dictionary (line 2970 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create207()
    {
        var style1 = new Style(typeof(GridViewColumnHeader));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text269]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text00012)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text270]!));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("2,0,2,0")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var border4 = new FrameworkElementFactory(typeof(Border));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var grid5 = new FrameworkElementFactory(typeof(Grid));
        grid5.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var border6 = new FrameworkElementFactory(typeof(Border), TextHighlightBorder);
        border6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        border6.SetValue(FrameworkElement.HeightProperty, Double3);
        border6.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text02));
        grid5.AppendChild(border6);
        var border7 = new FrameworkElementFactory(typeof(Border));
        border7.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var contentPresenter8 = new FrameworkElementFactory(typeof(ContentPresenter), "HeaderContent");
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text00012));
        contentPresenter8.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter8.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter8.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter8.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border7.AppendChild(contentPresenter8);
        grid5.AppendChild(border7);
        border4.AppendChild(grid5);
        grid3.AppendChild(border4);
        Create208(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = grid3 };
        Create209(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create210(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3009 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create208(FrameworkElementFactory grid3)
    {
        var canvas9 = new FrameworkElementFactory(typeof(Canvas));
        var thumb10 = new FrameworkElementFactory(typeof(Thumb), "PART_HeaderGripper");
        thumb10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text272]!);
        canvas9.AppendChild(thumb10);
        grid3.AppendChild(canvas9);
        var border11 = new FrameworkElementFactory(typeof(Border), "HeaderPressBorder");
        border11.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        grid3.AppendChild(border11);
    }

    /// <summary>Adds more to an object of an earlier method (line 3017 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create209(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger9.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FFF9B119"), TextHighlightBorder));
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, ThemeBuildSupport.BrushOf("#FFFAC746"), TextHighlightBorder));
        trigger9.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0101), TextHighlightBorder));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text269]!));
        trigger10.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text02), TextHighlightBorder));
        trigger10.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text269]!, TextHighlightBorder));
        trigger10.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,1,0,0"), "HeaderContent"));
        trigger10.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#FFC3C5CB"), "HeaderPressBorder"));
        controlTemplate2.Triggers.Add(trigger10);
    }

    /// <summary>Creates top level resource 88 of the dictionary (line 3090 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create211()
    {
        var style1 = new Style(typeof(ListView));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text258]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer));
        scrollViewer4.SetResourceReference(FrameworkElement.StyleProperty, GridView.GridViewScrollViewerStyleKey);
        scrollViewer4.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        scrollViewer4.AppendChild(itemsPresenter5);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(ListView)) { VisualTree = border3 };
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
        controlTemplate2.Triggers.Add(trigger6);
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        Create212(multiTrigger7);
        controlTemplate2.Triggers.Add(multiTrigger7);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 97 of the dictionary (line 3336 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create223()
    {
        var style1 = new Style(typeof(ScrollViewer));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
        grid3.AppendChild(columnDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text33));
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
        repeatButton10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text300]!);
        repeatButton10.SetValue(Grid.RowProperty, 0);
        Create224(repeatButton10);
        grid3.AppendChild(repeatButton10);
        Create225(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3359 of the XAML).</summary>
    /// <param name="repeatButton10">The object to add to.</param>
    private void Create224(FrameworkElementFactory repeatButton10)
    {
        repeatButton10.SetValue(Grid.ColumnProperty, 0);
        repeatButton10.SetValue(ButtonBase.CommandProperty, ScrollBar.LineUpCommand);
        repeatButton10.SetBinding(ButtonBase.CommandTargetProperty, new Binding { RelativeSource = RelativeSource.TemplatedParent });
        repeatButton10.SetValue(UIElement.FocusableProperty, false);
        var binding12 = new Binding { Path = new(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding13 = new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding14 = new Binding { Path = new(ScrollViewer.ExtentHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding15 = new Binding { Path = new(ScrollViewer.ViewportHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding11 = new MultiBinding { FallbackValue = "Visibility.Collapsed", Converter = (IMultiValueConverter)_resources[Text286]!, ConverterParameter = Text02 };
        multiBinding11.Bindings.Add(binding12);
        multiBinding11.Bindings.Add(binding13);
        multiBinding11.Bindings.Add(binding14);
        multiBinding11.Bindings.Add(binding15);
        repeatButton10.SetBinding(UIElement.VisibilityProperty, multiBinding11);
        var path16 = new FrameworkElementFactory(typeof(ShapePath));
        path16.SetResourceReference(Shape.FillProperty, SystemColors.MenuTextBrushKey);
        path16.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text289]!);
        repeatButton10.AppendChild(path16);
    }

    /// <summary>Adds more to an object of an earlier method (line 3383 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create225(FrameworkElementFactory grid3)
    {
        var repeatButton11 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text300]!);
        repeatButton11.SetValue(Grid.RowProperty, Int2);
        repeatButton11.SetValue(Grid.ColumnProperty, 0);
        repeatButton11.SetValue(ButtonBase.CommandProperty, ScrollBar.LineDownCommand);
        repeatButton11.SetBinding(ButtonBase.CommandTargetProperty, new Binding { RelativeSource = RelativeSource.TemplatedParent });
        repeatButton11.SetValue(UIElement.FocusableProperty, false);
        var binding13 = new Binding { Path = new(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding14 = new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding15 = new Binding { Path = new(ScrollViewer.ExtentHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding16 = new Binding { Path = new(ScrollViewer.ViewportHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding12 = new MultiBinding { FallbackValue = "Visibility.Collapsed", Converter = (IMultiValueConverter)_resources[Text286]!, ConverterParameter = "100" };
        multiBinding12.Bindings.Add(binding13);
        multiBinding12.Bindings.Add(binding14);
        multiBinding12.Bindings.Add(binding15);
        multiBinding12.Bindings.Add(binding16);
        repeatButton11.SetBinding(UIElement.VisibilityProperty, multiBinding12);
        var path17 = new FrameworkElementFactory(typeof(ShapePath));
        path17.SetResourceReference(Shape.FillProperty, SystemColors.MenuTextBrushKey);
        path17.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text287]!);
        repeatButton11.AppendChild(path17);
        grid3.AppendChild(repeatButton11);
    }

    /// <summary>Creates top level resource 100 of the dictionary (line 3443 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create228()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter4.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel3.AppendChild(contentPresenter4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextGlyphPanel);
        path5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        path5.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path5.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path5.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text293]!);
        dockPanel3.AppendChild(path5);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter6.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter6.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter6.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel3.AppendChild(contentPresenter6);
        border2.AppendChild(dockPanel3);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border2 };
        Create229(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 101 of the dictionary (line 3488 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create230()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter4.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel3.AppendChild(contentPresenter4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextGlyphPanel);
        path5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        path5.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path5.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path5.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text293]!);
        dockPanel3.AppendChild(path5);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter6.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter6.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter6.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel3.AppendChild(contentPresenter6);
        var popup7 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup7.SetValue(Popup.AllowsTransparencyProperty, true);
        Create231(popup7);
        dockPanel3.AppendChild(popup7);
        border2.AppendChild(dockPanel3);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border2 };
        Create233(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 102 of the dictionary (line 3591 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create234()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.MinWidthProperty, Double17);
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition4.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
        grid3.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition6.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIGTColumnGroup);
        grid3.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid3.AppendChild(columnDefinition7);
        var contentPresenter8 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        contentPresenter8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter8.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        contentPresenter8.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid3.AppendChild(contentPresenter8);
        var path9 = new FrameworkElementFactory(typeof(ShapePath), TextGlyphPanel);
        Create235(path9);
        grid3.AppendChild(path9);
        Create236(grid3);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border2 };
        Create237(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3613 of the XAML).</summary>
    /// <param name="path9">The object to add to.</param>
    private void Create235(FrameworkElementFactory path9)
    {
        path9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        path9.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        path9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path9.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text293]!);
    }
}
