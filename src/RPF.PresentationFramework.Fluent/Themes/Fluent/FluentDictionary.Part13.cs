// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace Microsoft.Windows.Themes;

/// <summary>Part 13 of the theme dictionary themes/fluent: instance methods that create its resources.</summary>
internal sealed partial class FluentDictionary
{
    /// <summary>Creates top level resource 50 of the dictionary (line 1258 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create116()
    {
        var style1 = new Style(typeof(DataGridRowHeader));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.ControlElevationBorderBrush)));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var border4 = new FrameworkElementFactory(typeof(Border), "rowHeaderBorder");
        border4.SetValue(FrameworkElement.WidthProperty, Double10);
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf("0,0,1,0"));
        var stackPanel5 = new FrameworkElementFactory(typeof(StackPanel));
        stackPanel5.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter6.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter6.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        stackPanel5.AppendChild(contentPresenter6);
        var control7 = new FrameworkElementFactory(typeof(Control));
        control7.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        control7.SetBinding(
            Control.TemplateProperty,
            new Binding { Path = new(DataGridRow.ValidationErrorTemplateProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGridRow) } });
        control7.SetBinding(
            UIElement.VisibilityProperty,
            new Binding
            {
                Path = new(Text02, Validation.HasErrorProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGridRow) },
                Converter = (IValueConverter)_resources[ResourceKeys.BooleanToVisibilityConverter]!
            });
        stackPanel5.AppendChild(control7);
        border4.AppendChild(stackPanel5);
        grid3.AppendChild(border4);
        Create117(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridRowHeader)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1272 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create117(FrameworkElementFactory grid3)
    {
        var thumb8 = new FrameworkElementFactory(typeof(Thumb), "PART_TopHeaderGripper");
        thumb8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        thumb8.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.RowHeaderGripperStyle]!);
        grid3.AppendChild(thumb8);
        var thumb9 = new FrameworkElementFactory(typeof(Thumb), "PART_BottomHeaderGripper");
        thumb9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        thumb9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.RowHeaderGripperStyle]!);
        grid3.AppendChild(thumb9);
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create118));
    }

    /// <summary>Creates top level resource 54 of the dictionary (line 1368 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create122()
    {
        var style1 = new Style(typeof(DataGridColumnHeader));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("DataGridColumnHeaderForeground")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("DataGridColumnHeaderBackground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("DataGridHeaderBorderBrush")));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, (double)_resources[ResourceKeys.DataGridColumnHeaderMinHeight]!));
        style1.Setters.Add(new Setter(Control.PaddingProperty, new DynamicResourceExtension(ResourceKeys.DataGridColumnHeaderPadding)));
        style1.Setters.Add(new Setter(DataGridColumnHeader.SeparatorBrushProperty, new DynamicResourceExtension("DataGridHeaderSeparatorBrush")));
        style1.Setters.Add(new Setter(DataGridColumnHeader.SeparatorVisibilityProperty, Visibility.Visible));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf("0 0 0 1")));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.SemiBold));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var grid3 = new FrameworkElementFactory(typeof(Grid), TextRootGrid);
        var border4 = new FrameworkElementFactory(typeof(Border), "SeparatorBorder");
        border4.SetValue(Grid.ColumnSpanProperty, Int2);
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(DataGridColumnHeader.SeparatorBrushProperty));
        border4.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(DataGridColumnHeader.SeparatorVisibilityProperty));
        border4.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf("0 0 1 0"));
        grid3.AppendChild(border4);
        var border5 = new FrameworkElementFactory(typeof(Border), TextHeaderBorder);
        border5.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border5.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border5.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border5.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var grid6 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid6.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create123(columnDefinition8);
        grid6.AppendChild(columnDefinition8);
        Create124(grid6);
        border5.AppendChild(grid6);
        grid3.AppendChild(border5);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridColumnHeader)) { VisualTree = grid3 };
        Create125(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1391 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private void Create124(FrameworkElementFactory grid6)
    {
        var contentPresenter9 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter9.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter9.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter9.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid6.AppendChild(contentPresenter9);
        var textBlock10 = new FrameworkElementFactory(typeof(TextBlock), TextSortIndicator);
        textBlock10.SetValue(Grid.ColumnProperty, 1);
        textBlock10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        textBlock10.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        textBlock10.SetResourceReference(FrameworkElement.MarginProperty, ResourceKeys.DataGridSortIndicatorIconMargin);
        textBlock10.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        textBlock10.SetResourceReference(TextBlock.FontSizeProperty, ResourceKeys.DataGridSortIndicatorIconFontSize);
        textBlock10.SetValue(TextBlock.TextProperty, "\uf090");
        grid6.AppendChild(textBlock10);
        var thumb11 = new FrameworkElementFactory(typeof(Thumb), "PART_LeftHeaderGripper");
        thumb11.SetValue(Grid.ColumnSpanProperty, Int2);
        thumb11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        thumb11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.ColumnHeaderGripperStyle]!);
        grid6.AppendChild(thumb11);
        var thumb12 = new FrameworkElementFactory(typeof(Thumb), "PART_RightHeaderGripper");
        thumb12.SetValue(Grid.ColumnSpanProperty, Int2);
        thumb12.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        thumb12.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.ColumnHeaderGripperStyle]!);
        grid6.AppendChild(thumb12);
    }

    /// <summary>Creates top level resource 57 of the dictionary (line 1452 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create128()
    {
        return new(typeof(Control), (Style)_resources[ResourceKeys.DefaultDataGridColumnFloatingHeaderStyle]!);
    }

    /// <summary>Creates top level resource 59 of the dictionary (line 1467 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create130()
    {
        var style1 = new Style(typeof(DataGrid));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.ControlFillColorDefaultBrush)));
        style1.Setters.Add(new Setter(DataGrid.RowBackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextFillColorPrimaryBrush)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.ControlElevationBorderBrush)));
        style1.Setters.Add(new Setter(DataGrid.HorizontalGridLinesBrushProperty, new DynamicResourceExtension(ResourceKeys.ControlElevationBorderBrush)));
        style1.Setters.Add(new Setter(DataGrid.VerticalGridLinesBrushProperty, new DynamicResourceExtension(ResourceKeys.ControlElevationBorderBrush)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(DataGrid.RowDetailsVisibilityModeProperty, DataGridRowDetailsVisibilityMode.VisibleWhenSelected));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(DataGrid.RowStyleProperty, (Style)_resources[ResourceKeys.DefaultDataGridRowStyle]!));
        style1.Setters.Add(new Setter(DataGrid.RowHeaderStyleProperty, (Style)_resources[ResourceKeys.DefaultDataGridRowHeaderStyle]!));
        style1.Setters.Add(new Setter(DataGrid.CellStyleProperty, (Style)_resources[ResourceKeys.DefaultDataGridCellStyle]!));
        style1.Setters.Add(new Setter(DataGrid.ColumnHeaderStyleProperty, (Style)_resources[ResourceKeys.DefaultDataGridColumnHeaderStyle]!));
        style1.Setters.Add(new Setter(DataGrid.DropLocationIndicatorStyleProperty, (Style)_resources[ResourceKeys.DefaultDataGridHeaderDropSeparatorStyle]!));
        style1.Setters.Add(new Setter(DataGrid.DragIndicatorStyleProperty, (Style)_resources[ResourceKeys.DefaultDataGridColumnFloatingHeaderStyle]!));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), "border");
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        Create131(border3);
        var controlTemplate2 = new ControlTemplate(typeof(DataGrid)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create138(style1);
        return style1;
    }

    /// <summary>Creates top level resource 61 of the dictionary (line 1560 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create140()
    {
        var style1 = new Style(typeof(CheckBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlFocusVisualStyle)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextFillColorPrimaryBrush)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.ControlElevationBorderBrush)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, (Thickness)_resources[ResourceKeys.DataGridCheckBoxBorderThemeThickness]!));
        style1.Setters.Add(new Setter(Control.PaddingProperty, (Thickness)_resources[ResourceKeys.DataGridCheckBoxPadding]!));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Normal));
        style1.Setters.Add(new Setter(KeyboardNavigation.IsTabStopProperty, true));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double120));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double32));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var bulletDecorator3 = new FrameworkElementFactory(typeof(BulletDecorator));
        bulletDecorator3.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(FrameworkElement.HorizontalAlignmentProperty));
        bulletDecorator3.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(FrameworkElement.VerticalAlignmentProperty));
        bulletDecorator3.SetValue(BulletDecorator.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var border4 = new FrameworkElementFactory(typeof(Border), TextControlBorderIconPresenter);
        border4.SetValue(FrameworkElement.WidthProperty, (double)_resources[ResourceKeys.DataGridCheckBoxHeight]!);
        border4.SetValue(FrameworkElement.HeightProperty, (double)_resources[ResourceKeys.DataGridCheckBoxWidth]!);
        border4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        border4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        Create141(border4);
        bulletDecorator3.AppendChild(border4);
        Create143(bulletDecorator3);
        var controlTemplate2 = new ControlTemplate(typeof(CheckBox)) { VisualTree = bulletDecorator3 };
        Create144(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1588 of the XAML).</summary>
    /// <param name="border4">The object to add to.</param>
    private void Create141(FrameworkElementFactory border4)
    {
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        var grid5 = new FrameworkElementFactory(typeof(Grid));
        var textBlock6 = new FrameworkElementFactory(typeof(TextBlock), TextControlIcon);
        textBlock6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        textBlock6.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        textBlock6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        textBlock6.SetValue(TextBlock.FontSizeProperty, (double)_resources[ResourceKeys.DataGridCheckBoxIconSize]!);
        textBlock6.SetValue(TextBlock.FontWeightProperty, FontWeights.Bold);
        textBlock6.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        textBlock6.SetValue(TextBlock.TextProperty, (string)_resources[ResourceKeys.DataGridCheckBoxCheckedGlyph]!);
        textBlock6.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        textBlock6.SetValue(TextBlock.ForegroundProperty, ThemeBuildSupport.Fresh(Create142));
        grid5.AppendChild(textBlock6);
        border4.AppendChild(grid5);
    }

    /// <summary>Adds more to an object of an earlier method (line 1598 of the XAML).</summary>
    /// <param name="bulletDecorator3">The object to add to.</param>
    private void Create143(FrameworkElementFactory bulletDecorator3)
    {
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        contentPresenter5.SetValue(FrameworkElement.MarginProperty, (Thickness)_resources[ResourceKeys.DataGridCheckBoxContentMargin]!);
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter5.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        bulletDecorator3.AppendChild(contentPresenter5);
    }

    /// <summary>Adds more to an object of an earlier method (line 1601 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create144(ControlTemplate controlTemplate2)
    {
        var trigger5 = new Trigger { Property = ContentControl.ContentProperty, Value = null };
        trigger5.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0), TextContentPresenter));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = ContentControl.ContentProperty, Value = Text192 };
        trigger6.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0), TextContentPresenter));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = null };
        trigger7.Setters.Add(new Setter(TextBlock.TextProperty, (string)_resources[ResourceKeys.DataGridCheckBoxIndeterminateGlyph]!, TextControlIcon));
        trigger7.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextControlIcon));
        var solidColorBrush8 = new SolidColorBrush { Opacity = 1.0 };
        ThemeBuildSupport.SetResourceReference(solidColorBrush8, SolidColorBrush.ColorProperty, ResourceKeys.SystemAccentColorSecondary);
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, solidColorBrush8, TextControlBorderIconPresenter));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger9 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextControlIcon));
        var solidColorBrush10 = new SolidColorBrush { Opacity = 1.0 };
        ThemeBuildSupport.SetResourceReference(solidColorBrush10, SolidColorBrush.ColorProperty, ResourceKeys.SystemAccentColorSecondary);
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, solidColorBrush10, TextControlBorderIconPresenter));
        controlTemplate2.Triggers.Add(trigger9);
        var multiTrigger11 = new MultiTrigger();
        multiTrigger11.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger11.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = false });
        multiTrigger11.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ControlFillColorSecondaryBrush"), TextControlBorderIconPresenter));
        controlTemplate2.Triggers.Add(multiTrigger11);
        var multiTrigger12 = new MultiTrigger();
        multiTrigger12.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger12.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = null });
        var solidColorBrush13 = new SolidColorBrush { Opacity = Double0_8 };
        ThemeBuildSupport.SetResourceReference(solidColorBrush13, SolidColorBrush.ColorProperty, ResourceKeys.SystemAccentColorSecondary);
        multiTrigger12.Setters.Add(new Setter(Border.BackgroundProperty, solidColorBrush13, TextControlBorderIconPresenter));
        controlTemplate2.Triggers.Add(multiTrigger12);
        Create145(controlTemplate2);
    }

    /// <summary>Creates top level resource 62 of the dictionary (line 1664 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create146()
    {
        var style1 = new Style(typeof(CheckBox), (Style)_resources[ResourceKeys.DataGridCheckBoxElementDefaultStyle]!);
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        return style1;
    }

    /// <summary>Creates top level resource 63 of the dictionary (line 1668 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create147()
    {
        return new(typeof(DataGridColumnHeadersPresenter), (Style)_resources[ResourceKeys.DefaultDataGridColumnHeadersPresenterStyle]!);
    }

    /// <summary>Creates top level resource 64 of the dictionary (line 1670 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create148()
    {
        return new(typeof(DataGridColumnHeader), (Style)_resources[ResourceKeys.DefaultDataGridColumnHeaderStyle]!);
    }

    /// <summary>Creates top level resource 65 of the dictionary (line 1672 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create149()
    {
        return new(typeof(Separator), (Style)_resources[ResourceKeys.DefaultDataGridHeaderDropSeparatorStyle]!);
    }

    /// <summary>Creates top level resource 67 of the dictionary (line 1675 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create151()
    {
        return new(typeof(DataGrid), (Style)_resources[ResourceKeys.DefaultDataGridStyle]!);
    }

    /// <summary>Creates top level resource 69 of the dictionary (line 1739 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create157()
    {
        var style1 = new Style(typeof(Calendar), (Style)_resources[ResourceKeys.DefaultCalendarStyle]!);
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("DatePickerPopupBackground")));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.OverlayCornerRadius)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text10)));
        var dropShadowEffect2 = new DropShadowEffect { BlurRadius = Double20, Direction = Double270, Opacity = Double0_25, ShadowDepth = Double6 };
        ThemeBuildSupport.Freeze(dropShadowEffect2);
        style1.Setters.Add(new Setter(UIElement.EffectProperty, dropShadowEffect2));
        return style1;
    }

    /// <summary>Creates top level resource 70 of the dictionary (line 1749 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create158()
    {
        var style1 = new Style(typeof(DatePicker));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(FrameworkElement.ContextMenuProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlContextMenu)));
        style1.Setters.Add(new Setter(DatePicker.CalendarStyleProperty, new DynamicResourceExtension(ResourceKeys.DatePickerCalendarStyle)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("DatePickerForeground")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("DatePickerBackground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlElevationBorderBrush)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, (Thickness)_resources[ResourceKeys.DatePickerBorderThickness]!));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(ResourceKeys.TextControlThemeMinHeight)));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.PaddingProperty, new DynamicResourceExtension(ResourceKeys.TextControlThemePadding)));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(DatePicker.IsTodayHighlightedProperty, true));
        style1.Setters.Add(new Setter(DatePicker.SelectedDateFormatProperty, DatePickerFormat.Short));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid3.AppendChild(rowDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition5);
        var grid6 = new FrameworkElementFactory(typeof(Grid), TextPART_Root);
        Create159(grid6);
        grid3.AppendChild(grid6);
        Create162(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(DatePicker)) { VisualTree = grid3 };
        Create163(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1807 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private void Create159(FrameworkElementFactory grid6)
    {
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid6.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(columnDefinition8);
        var border9 = new FrameworkElementFactory(typeof(Border), TextBorderElement);
        border9.SetValue(Grid.ColumnSpanProperty, Int2);
        border9.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border9.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border9.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border9.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        border9.SetValue(FrameworkElement.MinHeightProperty, new TemplateBindingExtension(FrameworkElement.MinHeightProperty));
        grid6.AppendChild(border9);
        var datePickerTextBox10 = new FrameworkElementFactory(typeof(DatePickerTextBox), "PART_TextBox");
        datePickerTextBox10.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        datePickerTextBox10.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        datePickerTextBox10.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        datePickerTextBox10.SetValue(KeyboardNavigation.TabIndexProperty, 0);
        grid6.AppendChild(datePickerTextBox10);
        var button11 = new FrameworkElementFactory(typeof(Button), "PART_Button");
        button11.SetValue(Grid.ColumnProperty, 1);
        button11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        button11.SetValue(FrameworkElement.StyleProperty, Create160());
        button11.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        button11.SetValue(FrameworkElement.MinWidthProperty, Double30);
        grid6.AppendChild(button11);
    }

    /// <summary>Creates a resource of a local dictionary (line 1774 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create160()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), RelativeSource = RelativeSource.Self }));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextButtonLayoutBorder);
        border3.SetResourceReference(FrameworkElement.MarginProperty, ResourceKeys.DatePickerCalendarButtonMargin);
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        var textBlock4 = new FrameworkElementFactory(typeof(TextBlock), TextGlyphElement);
        textBlock4.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        textBlock4.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        textBlock4.SetResourceReference(TextBlock.FontSizeProperty, ResourceKeys.DatePickerCalendarButtonIconSize);
        textBlock4.SetValue(TextBlock.TextProperty, (string)_resources[ResourceKeys.DatePickerCalendarGlyph]!);
        textBlock4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        textBlock4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        border3.AppendChild(textBlock4);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger5.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("SubtleFillColorSecondaryBrush")));
        trigger5.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("SubtleFillColorSecondaryBrush")));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("SubtleFillColorTertiaryBrush")));
        Create161(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 71 of the dictionary (line 1838 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create164()
    {
        return new(typeof(DatePickerTextBox), (Style)_resources[ResourceKeys.DefaultDatePickerTextBoxStyle]!);
    }

    /// <summary>Creates top level resource 72 of the dictionary (line 1839 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create165()
    {
        return new(typeof(DatePicker), (Style)_resources[ResourceKeys.DefaultDatePickerStyle]!);
    }

    /// <summary>Creates top level resource 87 of the dictionary (line 1953 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create184()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        grid2.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var columnDefinition3 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition3.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid2.AppendChild(columnDefinition3);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid2.AppendChild(columnDefinition4);
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        contentPresenter5.SetValue(Grid.ColumnProperty, 0);
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter5.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        contentPresenter5.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter5.SetValue(TextElement.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));
        grid2.AppendChild(contentPresenter5);
        var grid6 = new FrameworkElementFactory(typeof(Grid), TextChevronGrid);
        grid6.SetValue(Grid.ColumnProperty, 1);
        grid6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        grid6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid6.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid6.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text05052));
        grid6.SetValue(UIElement.RenderTransformProperty, ThemeBuildSupport.Fresh(Create76));
        var textBlock7 = new FrameworkElementFactory(typeof(TextBlock), TextControlChevronIcon);
        textBlock7.SetValue(TextBlock.FontSizeProperty, (double)_resources[ResourceKeys.ExpanderChevronSize]!);
        textBlock7.SetValue(TextBlock.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        textBlock7.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        Create186(textBlock7);
        grid6.AppendChild(textBlock7);
        grid2.AppendChild(grid6);
        var controlTemplate1 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = grid2 };
        Create187(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1964 of the XAML).</summary>
    /// <param name="textBlock7">The object to add to.</param>
    private void Create186(FrameworkElementFactory textBlock7)
    {
        textBlock7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        textBlock7.SetValue(TextBlock.TextProperty, (string)_resources[ResourceKeys.ExpanderChevronDownGlyph]!);
    }

    /// <summary>Creates top level resource 88 of the dictionary (line 1986 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create188()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        grid2.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var columnDefinition3 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition3.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid2.AppendChild(columnDefinition3);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid2.AppendChild(columnDefinition4);
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        contentPresenter5.SetValue(Grid.ColumnProperty, 0);
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter5.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        contentPresenter5.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter5.SetValue(TextElement.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));
        grid2.AppendChild(contentPresenter5);
        var grid6 = new FrameworkElementFactory(typeof(Grid), TextChevronGrid);
        grid6.SetValue(Grid.ColumnProperty, 1);
        grid6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        grid6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid6.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid6.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text05052));
        grid6.SetValue(UIElement.RenderTransformProperty, ThemeBuildSupport.Fresh(Create76));
        var textBlock7 = new FrameworkElementFactory(typeof(TextBlock), TextControlChevronIcon);
        textBlock7.SetValue(TextBlock.FontSizeProperty, (double)_resources[ResourceKeys.ExpanderChevronSize]!);
        textBlock7.SetValue(TextBlock.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        textBlock7.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        Create190(textBlock7);
        grid6.AppendChild(textBlock7);
        grid2.AppendChild(grid6);
        var controlTemplate1 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = grid2 };
        Create187(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1997 of the XAML).</summary>
    /// <param name="textBlock7">The object to add to.</param>
    private void Create190(FrameworkElementFactory textBlock7)
    {
        textBlock7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        textBlock7.SetValue(TextBlock.TextProperty, (string)_resources[ResourceKeys.ExpanderChevronUpGlyph]!);
    }

    /// <summary>Creates top level resource 89 of the dictionary (line 2019 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create192()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        grid2.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var rowDefinition3 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition3.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid2.AppendChild(rowDefinition3);
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid2.AppendChild(rowDefinition4);
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        contentPresenter5.SetValue(Grid.RowProperty, 0);
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter5.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        contentPresenter5.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter5.SetValue(TextElement.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));
        grid2.AppendChild(contentPresenter5);
        var grid6 = new FrameworkElementFactory(typeof(Grid), TextChevronGrid);
        grid6.SetValue(Grid.RowProperty, 1);
        grid6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        grid6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid6.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid6.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text05052));
        grid6.SetValue(UIElement.RenderTransformProperty, ThemeBuildSupport.Fresh(Create76));
        var textBlock7 = new FrameworkElementFactory(typeof(TextBlock), TextControlChevronIcon);
        textBlock7.SetValue(TextBlock.FontSizeProperty, (double)_resources[ResourceKeys.ExpanderChevronSize]!);
        textBlock7.SetValue(TextBlock.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        textBlock7.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        Create194(textBlock7);
        grid6.AppendChild(textBlock7);
        grid2.AppendChild(grid6);
        var controlTemplate1 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = grid2 };
        Create195(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2030 of the XAML).</summary>
    /// <param name="textBlock7">The object to add to.</param>
    private void Create194(FrameworkElementFactory textBlock7)
    {
        textBlock7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        textBlock7.SetValue(TextBlock.TextProperty, (string)_resources[ResourceKeys.ExpanderChevronLeftGlyph]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 2034 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create195(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = FrameworkElement.FlowDirectionProperty, Value = FlowDirection.RightToLeft };
        trigger8.Setters.Add(new Setter(TextBlock.TextProperty, (string)_resources[ResourceKeys.ExpanderChevronRightGlyph]!, TextControlChevronIcon));
        controlTemplate1.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        var doubleAnimation12 = new DoubleAnimation { To = Double180, Duration = ThemeBuildSupport.DurationOf(Text000000167) };
        doubleAnimation12.SetValue(Storyboard.TargetNameProperty, TextChevronGrid);
        doubleAnimation12.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, RotateTransform.AngleProperty));
        var storyboard11 = new Storyboard();
        storyboard11.Children.Add(doubleAnimation12);
        var beginStoryboard10 = new BeginStoryboard { Storyboard = storyboard11 };
        trigger9.EnterActions.Add(beginStoryboard10);
        var doubleAnimation15 = new DoubleAnimation { To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text000000167) };
        doubleAnimation15.SetValue(Storyboard.TargetNameProperty, TextChevronGrid);
        doubleAnimation15.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, RotateTransform.AngleProperty));
        var storyboard14 = new Storyboard();
        storyboard14.Children.Add(doubleAnimation15);
        var beginStoryboard13 = new BeginStoryboard { Storyboard = storyboard14 };
        trigger9.ExitActions.Add(beginStoryboard13);
        controlTemplate1.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 90 of the dictionary (line 2055 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create196()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        grid2.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var rowDefinition3 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition3.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid2.AppendChild(rowDefinition3);
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid2.AppendChild(rowDefinition4);
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        contentPresenter5.SetValue(Grid.RowProperty, 0);
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter5.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        contentPresenter5.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter5.SetValue(TextElement.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));
        grid2.AppendChild(contentPresenter5);
        var grid6 = new FrameworkElementFactory(typeof(Grid), TextChevronGrid);
        grid6.SetValue(Grid.RowProperty, 1);
        grid6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        grid6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid6.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid6.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text05052));
        grid6.SetValue(UIElement.RenderTransformProperty, ThemeBuildSupport.Fresh(Create76));
        var textBlock7 = new FrameworkElementFactory(typeof(TextBlock), TextControlChevronIcon);
        textBlock7.SetValue(TextBlock.FontSizeProperty, (double)_resources[ResourceKeys.ExpanderChevronSize]!);
        textBlock7.SetValue(TextBlock.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        textBlock7.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        Create198(textBlock7);
        grid6.AppendChild(textBlock7);
        grid2.AppendChild(grid6);
        var controlTemplate1 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = grid2 };
        Create199(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2066 of the XAML).</summary>
    /// <param name="textBlock7">The object to add to.</param>
    private void Create198(FrameworkElementFactory textBlock7)
    {
        textBlock7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        textBlock7.SetValue(TextBlock.TextProperty, (string)_resources[ResourceKeys.ExpanderChevronRightGlyph]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 2070 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create199(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = FrameworkElement.FlowDirectionProperty, Value = FlowDirection.RightToLeft };
        trigger8.Setters.Add(new Setter(TextBlock.TextProperty, (string)_resources[ResourceKeys.ExpanderChevronLeftGlyph]!, TextControlChevronIcon));
        controlTemplate1.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        var doubleAnimation12 = new DoubleAnimation { To = Double180, Duration = ThemeBuildSupport.DurationOf(Text000000167) };
        doubleAnimation12.SetValue(Storyboard.TargetNameProperty, TextChevronGrid);
        doubleAnimation12.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, RotateTransform.AngleProperty));
        var storyboard11 = new Storyboard();
        storyboard11.Children.Add(doubleAnimation12);
        var beginStoryboard10 = new BeginStoryboard { Storyboard = storyboard11 };
        trigger9.EnterActions.Add(beginStoryboard10);
        var doubleAnimation15 = new DoubleAnimation { To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text000000167) };
        doubleAnimation15.SetValue(Storyboard.TargetNameProperty, TextChevronGrid);
        doubleAnimation15.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, RotateTransform.AngleProperty));
        var storyboard14 = new Storyboard();
        storyboard14.Children.Add(doubleAnimation15);
        var beginStoryboard13 = new BeginStoryboard { Storyboard = storyboard14 };
        trigger9.ExitActions.Add(beginStoryboard13);
        controlTemplate1.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 91 of the dictionary (line 2091 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create200()
    {
        var style1 = new Style(typeof(Expander));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlFocusVisualStyle)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ExpanderHeaderBackground")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("ExpanderHeaderForeground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("ExpanderHeaderBorderBrush")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, (Thickness)_resources[ResourceKeys.ExpanderBorderThemeThickness]!));
        style1.Setters.Add(new Setter(Control.PaddingProperty, (Thickness)_resources[ResourceKeys.ExpanderPadding]!));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Normal));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(Expander.IsExpandedProperty, false));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var border4 = new FrameworkElementFactory(typeof(Border), TextToggleButtonBorder);
        border4.SetValue(DockPanel.DockProperty, Dock.Top);
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        var toggleButton5 = new FrameworkElementFactory(typeof(ToggleButton), TextHeaderSite);
        toggleButton5.SetValue(AutomationProperties.NameProperty, new TemplateBindingExtension(AutomationProperties.NameProperty));
        toggleButton5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        toggleButton5.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        toggleButton5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        Create201(toggleButton5);
        border4.AppendChild(toggleButton5);
        dockPanel3.AppendChild(border4);
        Create202(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(Expander)) { VisualTree = dockPanel3 };
        Create203(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2112 of the XAML).</summary>
    /// <param name="toggleButton5">The object to add to.</param>
    private void Create201(FrameworkElementFactory toggleButton5)
    {
        toggleButton5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        toggleButton5.SetValue(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch);
        toggleButton5.SetValue(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center);
        toggleButton5.SetValue(ContentControl.ContentProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderProperty));
        toggleButton5.SetValue(ContentControl.ContentTemplateProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderTemplateProperty));
        toggleButton5.SetValue(ContentControl.ContentTemplateSelectorProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderTemplateSelectorProperty));
        toggleButton5.SetValue(Control.FontFamilyProperty, new TemplateBindingExtension(Control.FontFamilyProperty));
        toggleButton5.SetValue(Control.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));
        toggleButton5.SetValue(Control.FontStyleProperty, new TemplateBindingExtension(Control.FontStyleProperty));
        toggleButton5.SetValue(Control.FontStretchProperty, new TemplateBindingExtension(Control.FontStretchProperty));
        toggleButton5.SetValue(Control.FontWeightProperty, new TemplateBindingExtension(Control.FontWeightProperty));
        toggleButton5.SetValue(Control.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        toggleButton5.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(Expander.IsExpandedProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        toggleButton5.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsEnabledProperty));
        toggleButton5.SetValue(FrameworkElement.OverridesDefaultStyleProperty, true);
        toggleButton5.SetValue(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.DefaultExpanderToggleButtonDownStyle]!);
        toggleButton5.SetResourceReference(FrameworkElement.FocusVisualStyleProperty, ResourceKeys.DefaultControlFocusVisualStyle);
    }

    /// <summary>Adds more to an object of an earlier method (line 2158 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create203(ControlTemplate controlTemplate2)
    {
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = Expander.IsExpandedProperty, Value = true });
        multiTrigger6.Conditions.Add(new Condition { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Down });
        multiTrigger6.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextContentPresenterBorder));
        var discreteObjectKeyFrame10 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Visibility.Visible };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame10);
        var objectAnimationUsingKeyFrames9 = new ObjectAnimationUsingKeyFrames();
        objectAnimationUsingKeyFrames9.SetValue(Storyboard.TargetNameProperty, TextContentPresenterBorder);
        objectAnimationUsingKeyFrames9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text02, UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames9.KeyFrames.Add(discreteObjectKeyFrame10);
        var discreteDoubleKeyFrame12 = new DiscreteDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = 1.0 };
        ThemeBuildSupport.Freeze(discreteDoubleKeyFrame12);
        var splineDoubleKeyFrame13 = new SplineDoubleKeyFrame
        {
            KeySpline = ThemeBuildSupport.KeySplineOf(Text00000010),
            KeyTime = ThemeBuildSupport.KeyTimeOf(Text000333),
            Value = 0.0
        };
        ThemeBuildSupport.Freeze(splineDoubleKeyFrame13);
        var doubleAnimationUsingKeyFrames11 = new DoubleAnimationUsingKeyFrames();
        doubleAnimationUsingKeyFrames11.SetValue(Storyboard.TargetNameProperty, TextAnimationFactorBorder);
        doubleAnimationUsingKeyFrames11.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(FrameworkElement.WidthProperty));
        _ = doubleAnimationUsingKeyFrames11.KeyFrames.Add(discreteDoubleKeyFrame12);
        _ = doubleAnimationUsingKeyFrames11.KeyFrames.Add(splineDoubleKeyFrame13);
        var storyboard8 = new Storyboard();
        storyboard8.Children.Add(objectAnimationUsingKeyFrames9);
        storyboard8.Children.Add(doubleAnimationUsingKeyFrames11);
        var beginStoryboard7 = new BeginStoryboard { Storyboard = storyboard8 };
        multiTrigger6.EnterActions.Add(beginStoryboard7);
        Create204(multiTrigger6);
        controlTemplate2.Triggers.Add(multiTrigger6);
        Create205(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 2193 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create205(ControlTemplate controlTemplate2)
    {
        var multiTrigger14 = new MultiTrigger();
        multiTrigger14.Conditions.Add(new Condition { Property = Expander.IsExpandedProperty, Value = true });
        multiTrigger14.Conditions.Add(new Condition { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Up });
        multiTrigger14.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0044), TextToggleButtonBorder));
        multiTrigger14.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1110), TextContentPresenterBorder));
        multiTrigger14.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("4,4,0,0"), TextContentPresenterBorder));
        multiTrigger14.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextContentPresenterBorder));
        var discreteObjectKeyFrame18 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Visibility.Visible };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame18);
        var objectAnimationUsingKeyFrames17 = new ObjectAnimationUsingKeyFrames();
        objectAnimationUsingKeyFrames17.SetValue(Storyboard.TargetNameProperty, TextContentPresenterBorder);
        objectAnimationUsingKeyFrames17.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text02, UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames17.KeyFrames.Add(discreteObjectKeyFrame18);
        var discreteDoubleKeyFrame20 = new DiscreteDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = 1.0 };
        ThemeBuildSupport.Freeze(discreteDoubleKeyFrame20);
        var splineDoubleKeyFrame21 = new SplineDoubleKeyFrame
        {
            KeySpline = ThemeBuildSupport.KeySplineOf(Text00000010),
            KeyTime = ThemeBuildSupport.KeyTimeOf(Text000333),
            Value = 0.0
        };
        ThemeBuildSupport.Freeze(splineDoubleKeyFrame21);
        var doubleAnimationUsingKeyFrames19 = new DoubleAnimationUsingKeyFrames();
        doubleAnimationUsingKeyFrames19.SetValue(Storyboard.TargetNameProperty, TextAnimationFactorBorder);
        doubleAnimationUsingKeyFrames19.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(FrameworkElement.WidthProperty));
        _ = doubleAnimationUsingKeyFrames19.KeyFrames.Add(discreteDoubleKeyFrame20);
        _ = doubleAnimationUsingKeyFrames19.KeyFrames.Add(splineDoubleKeyFrame21);
        var storyboard16 = new Storyboard();
        storyboard16.Children.Add(objectAnimationUsingKeyFrames17);
        storyboard16.Children.Add(doubleAnimationUsingKeyFrames19);
        var beginStoryboard15 = new BeginStoryboard { Storyboard = storyboard16 };
        multiTrigger14.EnterActions.Add(beginStoryboard15);
        Create206(multiTrigger14);
        controlTemplate2.Triggers.Add(multiTrigger14);
        Create207(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 2231 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create207(ControlTemplate controlTemplate2)
    {
        var multiTrigger22 = new MultiTrigger();
        multiTrigger22.Conditions.Add(new Condition { Property = Expander.IsExpandedProperty, Value = true });
        multiTrigger22.Conditions.Add(new Condition { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Left });
        multiTrigger22.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("0,4,4,0"), TextToggleButtonBorder));
        multiTrigger22.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1101), TextContentPresenterBorder));
        multiTrigger22.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("4,0,0,4"), TextContentPresenterBorder));
        multiTrigger22.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextContentPresenterBorder));
        var discreteObjectKeyFrame26 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Visibility.Visible };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame26);
        var objectAnimationUsingKeyFrames25 = new ObjectAnimationUsingKeyFrames();
        objectAnimationUsingKeyFrames25.SetValue(Storyboard.TargetNameProperty, TextContentPresenterBorder);
        objectAnimationUsingKeyFrames25.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text02, UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames25.KeyFrames.Add(discreteObjectKeyFrame26);
        var discreteDoubleKeyFrame28 = new DiscreteDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = 1.0 };
        ThemeBuildSupport.Freeze(discreteDoubleKeyFrame28);
        var splineDoubleKeyFrame29 = new SplineDoubleKeyFrame
        {
            KeySpline = ThemeBuildSupport.KeySplineOf(Text00000010),
            KeyTime = ThemeBuildSupport.KeyTimeOf(Text000333),
            Value = 0.0
        };
        ThemeBuildSupport.Freeze(splineDoubleKeyFrame29);
        var doubleAnimationUsingKeyFrames27 = new DoubleAnimationUsingKeyFrames();
        doubleAnimationUsingKeyFrames27.SetValue(Storyboard.TargetNameProperty, TextAnimationFactorBorder);
        doubleAnimationUsingKeyFrames27.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(FrameworkElement.WidthProperty));
        _ = doubleAnimationUsingKeyFrames27.KeyFrames.Add(discreteDoubleKeyFrame28);
        _ = doubleAnimationUsingKeyFrames27.KeyFrames.Add(splineDoubleKeyFrame29);
        var storyboard24 = new Storyboard();
        storyboard24.Children.Add(objectAnimationUsingKeyFrames25);
        storyboard24.Children.Add(doubleAnimationUsingKeyFrames27);
        var beginStoryboard23 = new BeginStoryboard { Storyboard = storyboard24 };
        multiTrigger22.EnterActions.Add(beginStoryboard23);
        Create208(multiTrigger22);
        controlTemplate2.Triggers.Add(multiTrigger22);
        Create209(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 2269 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create209(ControlTemplate controlTemplate2)
    {
        var multiTrigger30 = new MultiTrigger();
        multiTrigger30.Conditions.Add(new Condition { Property = Expander.IsExpandedProperty, Value = true });
        multiTrigger30.Conditions.Add(new Condition { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Right });
        multiTrigger30.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("4,0,0,4"), TextToggleButtonBorder));
        multiTrigger30.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf("0,1,1,1"), TextContentPresenterBorder));
        multiTrigger30.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("0,4,4,0"), TextContentPresenterBorder));
        multiTrigger30.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextContentPresenterBorder));
        var discreteObjectKeyFrame34 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Visibility.Visible };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame34);
        var objectAnimationUsingKeyFrames33 = new ObjectAnimationUsingKeyFrames();
        objectAnimationUsingKeyFrames33.SetValue(Storyboard.TargetNameProperty, TextContentPresenterBorder);
        objectAnimationUsingKeyFrames33.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text02, UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames33.KeyFrames.Add(discreteObjectKeyFrame34);
        var discreteDoubleKeyFrame36 = new DiscreteDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = 1.0 };
        ThemeBuildSupport.Freeze(discreteDoubleKeyFrame36);
        var splineDoubleKeyFrame37 = new SplineDoubleKeyFrame
        {
            KeySpline = ThemeBuildSupport.KeySplineOf(Text00000010),
            KeyTime = ThemeBuildSupport.KeyTimeOf(Text000333),
            Value = 0.0
        };
        ThemeBuildSupport.Freeze(splineDoubleKeyFrame37);
        var doubleAnimationUsingKeyFrames35 = new DoubleAnimationUsingKeyFrames();
        doubleAnimationUsingKeyFrames35.SetValue(Storyboard.TargetNameProperty, TextAnimationFactorBorder);
        doubleAnimationUsingKeyFrames35.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(FrameworkElement.WidthProperty));
        _ = doubleAnimationUsingKeyFrames35.KeyFrames.Add(discreteDoubleKeyFrame36);
        _ = doubleAnimationUsingKeyFrames35.KeyFrames.Add(splineDoubleKeyFrame37);
        var storyboard32 = new Storyboard();
        storyboard32.Children.Add(objectAnimationUsingKeyFrames33);
        storyboard32.Children.Add(doubleAnimationUsingKeyFrames35);
        var beginStoryboard31 = new BeginStoryboard { Storyboard = storyboard32 };
        multiTrigger30.EnterActions.Add(beginStoryboard31);
        Create210(multiTrigger30);
        controlTemplate2.Triggers.Add(multiTrigger30);
        Create211(controlTemplate2);
    }
}
