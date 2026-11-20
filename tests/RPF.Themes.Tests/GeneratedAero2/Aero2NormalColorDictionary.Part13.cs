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
using System.Windows.Navigation;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;
using ShapePath = System.Windows.Shapes.Path;
using SystemDropShadowChrome = aero2::Microsoft.Windows.Themes.SystemDropShadowChrome;

namespace RPF.Themes.Tests.GeneratedAero2;

/// <summary>Part 13 of the theme dictionary themes/aero2.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class Aero2NormalColorDictionary
{
    /// <summary>Creates top level resource 126 of the dictionary (line 3268 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create246()
    {
        var style1 = new Style(typeof(ScrollViewer));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid3.AppendChild(columnDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text22));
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
        Create247(repeatButton10);
        grid3.AppendChild(repeatButton10);
        Create248(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3290 of the XAML).</summary>
    /// <param name="repeatButton10">The object to add to.</param>
    private void Create247(FrameworkElementFactory repeatButton10)
    {
        repeatButton10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text373]!);
        repeatButton10.SetValue(ButtonBase.CommandProperty, ScrollBar.LineUpCommand);
        repeatButton10.SetBinding(ButtonBase.CommandTargetProperty, new Binding { RelativeSource = RelativeSource.TemplatedParent });
        repeatButton10.SetValue(UIElement.FocusableProperty, false);
        var binding12 = new Binding { Path = new(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding13 = new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding14 = new Binding { Path = new(ScrollViewer.ExtentHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding15 = new Binding { Path = new(ScrollViewer.ViewportHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding11 = new MultiBinding { ConverterParameter = Text0, Converter = (IMultiValueConverter)_resources[Text363]!, FallbackValue = "Visibility.Collapsed" };
        multiBinding11.Bindings.Add(binding12);
        multiBinding11.Bindings.Add(binding13);
        multiBinding11.Bindings.Add(binding14);
        multiBinding11.Bindings.Add(binding15);
        repeatButton10.SetBinding(UIElement.VisibilityProperty, multiBinding11);
        var path16 = new FrameworkElementFactory(typeof(ShapePath));
        path16.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text366]!);
        path16.SetValue(Shape.FillProperty, (Brush)_resources[Text348]!);
        repeatButton10.AppendChild(path16);
    }

    /// <summary>Adds more to an object of an earlier method (line 3309 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create248(FrameworkElementFactory grid3)
    {
        var repeatButton11 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton11.SetValue(Grid.ColumnProperty, 0);
        repeatButton11.SetValue(Grid.RowProperty, Int2);
        repeatButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text373]!);
        repeatButton11.SetValue(ButtonBase.CommandProperty, ScrollBar.LineDownCommand);
        repeatButton11.SetBinding(ButtonBase.CommandTargetProperty, new Binding { RelativeSource = RelativeSource.TemplatedParent });
        repeatButton11.SetValue(UIElement.FocusableProperty, false);
        var binding13 = new Binding { Path = new(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding14 = new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding15 = new Binding { Path = new(ScrollViewer.ExtentHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding16 = new Binding { Path = new(ScrollViewer.ViewportHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding12 = new MultiBinding { ConverterParameter = "100", Converter = (IMultiValueConverter)_resources[Text363]!, FallbackValue = "Visibility.Collapsed" };
        multiBinding12.Bindings.Add(binding13);
        multiBinding12.Bindings.Add(binding14);
        multiBinding12.Bindings.Add(binding15);
        multiBinding12.Bindings.Add(binding16);
        repeatButton11.SetBinding(UIElement.VisibilityProperty, multiBinding12);
        var path17 = new FrameworkElementFactory(typeof(ShapePath));
        path17.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text364]!);
        path17.SetValue(Shape.FillProperty, (Brush)_resources[Text348]!);
        repeatButton11.AppendChild(path17);
        grid3.AppendChild(repeatButton11);
    }

    /// <summary>Creates top level resource 127 of the dictionary (line 3337 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create249()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text350]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text350]!));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 1.0));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("30,0,0,0"));
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 128 of the dictionary (line 3354 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create250()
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
        path7.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text370]!);
        path7.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3));
        path7.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        path7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        Create251(path7);
        grid3.AppendChild(path7);
        Create252(grid3);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border2 };
        Create253(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3373 of the XAML).</summary>
    /// <param name="path7">The object to add to.</param>
    private void Create251(FrameworkElementFactory path7)
    {
        path7.SetValue(Shape.FillProperty, (Brush)_resources[Text348]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 3389 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create253(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text357]!, TextTemplateRoot));
        trigger10.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text358]!, TextTemplateRoot));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(TextElement.ForegroundProperty, (Brush)_resources[Text354]!, TextTemplateRoot));
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text354]!, TextGlyphPanel));
        controlTemplate1.Triggers.Add(trigger11);
        var multiTrigger12 = new MultiTrigger();
        multiTrigger12.Conditions.Add(new Condition { Property = MenuItem.IsHighlightedProperty, Value = true });
        multiTrigger12.Conditions.Add(new Condition { Property = UIElement.IsEnabledProperty, Value = false });
        multiTrigger12.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text359]!, TextTemplateRoot));
        multiTrigger12.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text361]!, TextTemplateRoot));
        controlTemplate1.Triggers.Add(multiTrigger12);
    }

    /// <summary>Creates top level resource 129 of the dictionary (line 3415 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create254()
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
        path7.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text370]!);
        path7.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3));
        path7.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        path7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        Create255(path7);
        grid3.AppendChild(path7);
        Create256(grid3);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border2 };
        Create259(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3441 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create256(FrameworkElementFactory grid3)
    {
        var contentPresenter8 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter8.SetValue(Grid.ColumnProperty, 1);
        contentPresenter8.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter8.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter8.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid3.AppendChild(contentPresenter8);
        var popup9 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup9.SetValue(Popup.AllowsTransparencyProperty, true);
        popup9.SetValue(UIElement.FocusableProperty, false);
        popup9.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup9.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        popup9.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup9.SetBinding(Popup.PlacementTargetProperty, new Binding { ElementName = TextTemplateRoot });
        var border10 = new FrameworkElementFactory(typeof(Border), TextSubMenuBorder);
        border10.SetValue(Border.BackgroundProperty, (Brush)_resources[Text344]!);
        border10.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text346]!);
        border10.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border10.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2));
        var scrollViewer11 = new FrameworkElementFactory(typeof(ScrollViewer), TextSubMenuScrollViewer);
        scrollViewer11.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid12 = new FrameworkElementFactory(typeof(Grid));
        grid12.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas13 = new FrameworkElementFactory(typeof(Canvas));
        canvas13.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas13.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas13.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas13.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        Create257(canvas13);
        grid12.AppendChild(canvas13);
        Create258(grid12);
        scrollViewer11.AppendChild(grid12);
        border10.AppendChild(scrollViewer11);
        popup9.AppendChild(border10);
        grid3.AppendChild(popup9);
    }

    /// <summary>Adds more to an object of an earlier method (line 3469 of the XAML).</summary>
    /// <param name="grid12">The object to add to.</param>
    private void Create258(FrameworkElementFactory grid12)
    {
        var rectangle14 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle14.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle14.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle14.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text29202));
        rectangle14.SetValue(Shape.FillProperty, (Brush)_resources[Text350]!);
        grid12.AppendChild(rectangle14);
        var itemsPresenter15 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter15.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter15.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter15.SetValue(Grid.IsSharedSizeScopeProperty, true);
        itemsPresenter15.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid12.AppendChild(itemsPresenter15);
    }

    /// <summary>Adds more to an object of an earlier method (line 3485 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create259(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = MenuItem.IsSuspendingPopupAnimationProperty, Value = true };
        trigger8.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, TextPART_Popup));
        controlTemplate1.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger11.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text357]!, TextTemplateRoot));
        trigger11.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text358]!, TextTemplateRoot));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(TextElement.ForegroundProperty, (Brush)_resources[Text354]!, TextTemplateRoot));
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text354]!, TextGlyphPanel));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        trigger13.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        trigger13.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        controlTemplate1.Triggers.Add(trigger13);
    }

    /// <summary>Creates top level resource 130 of the dictionary (line 3510 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create260()
    {
        var border2 = new FrameworkElementFactory(typeof(Border), TextTemplateRoot);
        border2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text12));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.MinWidthProperty, Double22);
        columnDefinition4.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("13"));
        grid3.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid3.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("30"));
        grid3.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIGTColumnGroup);
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition8);
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("20"));
        grid3.AppendChild(columnDefinition9);
        Create261(grid3);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border2 };
        Create263(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3525 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create261(FrameworkElementFactory grid3)
    {
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter10.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        contentPresenter10.SetValue(FrameworkElement.WidthProperty, Double16);
        contentPresenter10.SetValue(FrameworkElement.HeightProperty, Double16);
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3));
        grid3.AppendChild(contentPresenter10);
        var border11 = new FrameworkElementFactory(typeof(Border), TextGlyphPanel);
        border11.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        border11.SetValue(FrameworkElement.HeightProperty, Double22);
        border11.SetValue(FrameworkElement.WidthProperty, Double22);
        border11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        border11.SetValue(Border.BackgroundProperty, (Brush)_resources[Text355]!);
        border11.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text356]!);
        border11.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border11.SetValue(UIElement.ClipToBoundsProperty, false);
        border11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-1,0,0,0"));
        var path12 = new FrameworkElementFactory(typeof(ShapePath), TextGlyph);
        path12.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text370]!);
        path12.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path12.SetValue(FrameworkElement.HeightProperty, Double11);
        path12.SetValue(FrameworkElement.WidthProperty, Double10);
        path12.SetValue(Shape.FillProperty, (Brush)_resources[Text348]!);
        border11.AppendChild(path12);
        grid3.AppendChild(border11);
        Create262(grid3);
    }

    /// <summary>Adds more to an object of an earlier method (line 3568 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create263(ControlTemplate controlTemplate1)
    {
        var trigger10 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger12.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text357]!, TextTemplateRoot));
        trigger12.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text358]!, TextTemplateRoot));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(TextElement.ForegroundProperty, (Brush)_resources[Text354]!, TextTemplateRoot));
        trigger13.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text354]!, TextGlyph));
        controlTemplate1.Triggers.Add(trigger13);
        var multiTrigger14 = new MultiTrigger();
        multiTrigger14.Conditions.Add(new Condition { Property = MenuItem.IsHighlightedProperty, Value = true });
        multiTrigger14.Conditions.Add(new Condition { Property = UIElement.IsEnabledProperty, Value = false });
        multiTrigger14.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text359]!, TextTemplateRoot));
        multiTrigger14.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text361]!, TextTemplateRoot));
        controlTemplate1.Triggers.Add(multiTrigger14);
    }

    /// <summary>Creates top level resource 131 of the dictionary (line 3594 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create264()
    {
        var border2 = new FrameworkElementFactory(typeof(Border), TextTemplateRoot);
        border2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text12));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.MinWidthProperty, Double22);
        columnDefinition4.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("13"));
        grid3.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid3.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("30"));
        grid3.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIGTColumnGroup);
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition8);
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("20"));
        grid3.AppendChild(columnDefinition9);
        Create265(grid3);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border2 };
        Create269(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3609 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create265(FrameworkElementFactory grid3)
    {
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter10.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        contentPresenter10.SetValue(FrameworkElement.WidthProperty, Double16);
        contentPresenter10.SetValue(FrameworkElement.HeightProperty, Double16);
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3));
        grid3.AppendChild(contentPresenter10);
        var border11 = new FrameworkElementFactory(typeof(Border), TextGlyphPanel);
        border11.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border11.SetValue(FrameworkElement.HeightProperty, Double22);
        border11.SetValue(FrameworkElement.WidthProperty, Double22);
        border11.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        border11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-1,0,0,0"));
        border11.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text358]!);
        border11.SetValue(Border.BackgroundProperty, (Brush)_resources[Text357]!);
        var path12 = new FrameworkElementFactory(typeof(ShapePath), TextGlyph);
        path12.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text370]!);
        path12.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path12.SetValue(FrameworkElement.HeightProperty, Double11);
        path12.SetValue(FrameworkElement.WidthProperty, Double9);
        path12.SetValue(Shape.FillProperty, (Brush)_resources[Text348]!);
        border11.AppendChild(path12);
        grid3.AppendChild(border11);
        var contentPresenter13 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter13.SetValue(Grid.ColumnProperty, Int2);
        Create266(contentPresenter13);
        grid3.AppendChild(contentPresenter13);
        Create267(grid3);
    }

    /// <summary>Adds more to an object of an earlier method (line 3641 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create267(FrameworkElementFactory grid3)
    {
        var textBlock14 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock14.SetValue(Grid.ColumnProperty, Int4);
        textBlock14.SetValue(TextBlock.TextProperty, new TemplateBindingExtension(MenuItem.InputGestureTextProperty));
        textBlock14.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        textBlock14.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        textBlock14.SetValue(UIElement.OpacityProperty, Double0_7);
        grid3.AppendChild(textBlock14);
        var path15 = new FrameworkElementFactory(typeof(ShapePath), "RightArrow");
        path15.SetValue(Grid.ColumnProperty, Int5);
        path15.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text368]!);
        path15.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("10,0,0,0"));
        path15.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path15.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        path15.SetValue(Shape.FillProperty, (Brush)_resources[Text348]!);
        grid3.AppendChild(path15);
        var popup16 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup16.SetValue(Popup.AllowsTransparencyProperty, true);
        popup16.SetValue(UIElement.FocusableProperty, false);
        popup16.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup16.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        popup16.SetValue(Popup.PlacementProperty, PlacementMode.Right);
        popup16.SetValue(Popup.HorizontalOffsetProperty, DoubleMinus2);
        popup16.SetValue(Popup.VerticalOffsetProperty, DoubleMinus3);
        var border17 = new FrameworkElementFactory(typeof(Border), TextSubMenuBorder);
        border17.SetValue(Border.BackgroundProperty, (Brush)_resources[Text344]!);
        border17.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text346]!);
        border17.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border17.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2));
        Create268(border17);
        popup16.AppendChild(border17);
        grid3.AppendChild(popup16);
    }

    /// <summary>Adds more to an object of an earlier method (line 3693 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create269(ControlTemplate controlTemplate1)
    {
        var trigger10 = new Trigger { Property = MenuItem.IsSuspendingPopupAnimationProperty, Value = true };
        trigger10.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, TextPART_Popup));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger13.Setters.Add(new Setter(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent), TextTemplateRoot));
        trigger13.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text358]!, TextTemplateRoot));
        controlTemplate1.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger14.Setters.Add(new Setter(TextElement.ForegroundProperty, (Brush)_resources[Text354]!, TextTemplateRoot));
        trigger14.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text354]!, TextGlyph));
        trigger14.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text354]!, "RightArrow"));
        controlTemplate1.Triggers.Add(trigger14);
        var trigger15 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        trigger15.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        trigger15.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        controlTemplate1.Triggers.Add(trigger15);
    }

    /// <summary>Creates top level resource 144 of the dictionary (line 3875 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create284()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(HeaderedItemsControl.HeaderProperty, new Binding { Path = new(Text02, JournalEntry.NameProperty) }));
        style1.Setters.Add(new Setter(MenuItem.CommandProperty, NavigationCommands.NavigateJournal));
        style1.Setters.Add(
            new Setter(
                MenuItem.CommandTargetProperty,
                new Binding { Path = new("TemplatedParent"), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Menu) } }));
        style1.Setters.Add(new Setter(MenuItem.CommandParameterProperty, new Binding { RelativeSource = RelativeSource.Self }));
        style1.Setters.Add(
            new Setter(
                JournalEntryUnifiedViewConverter.JournalEntryPositionProperty,
                new Binding { Path = new(Text02, JournalEntryUnifiedViewConverter.JournalEntryPositionProperty) }));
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
        Create285(contentPresenter5);
        grid3.AppendChild(contentPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid3 };
        Create286(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3911 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create286(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = JournalEntryUnifiedViewConverter.JournalEntryPositionProperty, Value = JournalEntryPosition.Current };
        trigger6.Setters.Add(new Setter(Panel.BackgroundProperty, (Brush)_resources[Text446]!, TextPanel));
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

    /// <summary>Creates top level resource 145 of the dictionary (line 3969 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create287()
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
        popup4.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(Text02, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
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
        Create288(rectangle10);
        canvas9.AppendChild(rectangle10);
        grid8.AppendChild(canvas9);
        Create289(grid8);
        scrollViewer7.AppendChild(grid8);
        border6.AppendChild(scrollViewer7);
        systemDropShadowChrome5.AppendChild(border6);
        popup4.AppendChild(systemDropShadowChrome5);
        grid3.AppendChild(popup4);
        Create290(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid3 };
        Create292(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4014 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create290(FrameworkElementFactory grid3)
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
        var gradientStop15 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#80FFFFFF"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop15);
        var linearGradientBrush13 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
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
        Create291(path17);
        grid11.AppendChild(path17);
        grid3.AppendChild(grid11);
    }

    /// <summary>Adds more to an object of an earlier method (line 4037 of the XAML).</summary>
    /// <param name="path17">The object to add to.</param>
    private void Create291(FrameworkElementFactory path17)
    {
        path17.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path17.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        path17.SetValue(Shape.FillProperty, (Brush)_resources[Text439]!);
        path17.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite));
        path17.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path17.SetValue(Shape.StrokeLineJoinProperty, PenLineJoin.Round);
        path17.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0 0 L 4.5 5 L 9 0 Z"));
    }

    /// <summary>Creates top level resource 147 of the dictionary (line 4114 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create294()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(ButtonBase.CommandProperty, NavigationCommands.BrowseBack));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(FrameworkElement.WidthProperty, Double24);
        grid3.SetValue(FrameworkElement.HeightProperty, Double24);
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var ellipse4 = new FrameworkElementFactory(typeof(Ellipse), TextCircle2);
        ellipse4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        ellipse4.SetValue(Shape.FillProperty, (Brush)_resources[Text399]!);
        ellipse4.SetValue(Shape.StrokeProperty, (Brush)_resources[Text428]!);
        grid3.AppendChild(ellipse4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path5.SetValue(Shape.StrokeThicknessProperty, Double0_75);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM037769L5741420A151501010261));
        path5.SetValue(Shape.StrokeProperty, (Brush)_resources[Text433]!);
        path5.SetValue(Shape.FillProperty, (Brush)_resources[Text436]!);
        grid3.AppendChild(path5);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = grid3 };
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text424]!, TextCircle2));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#B5BACE"), TextCircle2));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextB0B5BACE), TextArrow));
        trigger6.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#D0FFFFFF"), TextArrow));
        controlTemplate2.Triggers.Add(trigger6);
        Create295(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4161 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create295(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger7.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text409]!, TextCircle2));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger8.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text416]!, TextCircle2));
        controlTemplate2.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 148 of the dictionary (line 4182 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create296()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(ButtonBase.CommandProperty, NavigationCommands.BrowseForward));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(FrameworkElement.WidthProperty, Double24);
        grid3.SetValue(FrameworkElement.HeightProperty, Double24);
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var ellipse4 = new FrameworkElementFactory(typeof(Ellipse), TextCircle2);
        ellipse4.SetValue(Grid.ColumnProperty, 0);
        ellipse4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        ellipse4.SetValue(Shape.FillProperty, (Brush)_resources[Text399]!);
        ellipse4.SetValue(Shape.StrokeProperty, (Brush)_resources[Text428]!);
        grid3.AppendChild(ellipse4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path5.SetValue(Grid.ColumnProperty, 0);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path5.SetValue(Shape.StrokeThicknessProperty, Double0_75);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM037769L5741420A151501010261));
        path5.SetValue(Shape.StrokeProperty, (Brush)_resources[Text433]!);
        path5.SetValue(Shape.FillProperty, (Brush)_resources[Text436]!);
        path5.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text050));
        var scaleTransform6 = new ScaleTransform { ScaleX = -1.0 };
        ThemeBuildSupport.Freeze(scaleTransform6);
        path5.SetValue(UIElement.RenderTransformProperty, scaleTransform6);
        grid3.AppendChild(path5);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = grid3 };
        Create297(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4222 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create297(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text424]!, TextCircle2));
        trigger7.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#B5BACE"), TextCircle2));
        trigger7.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextB0B5BACE), TextArrow));
        trigger7.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#D0FFFFFF"), TextArrow));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger8.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text409]!, TextCircle2));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger9.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text416]!, TextCircle2));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 149 of the dictionary (line 4257 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create298()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var grid4 = new FrameworkElementFactory(typeof(Grid), "NavChrome");
        grid4.SetValue(Panel.BackgroundProperty, (Brush)_resources[Text442]!);
        grid4.SetValue(DockPanel.DockProperty, Dock.Top);
        grid4.SetValue(FrameworkElement.HeightProperty, Double30);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("29"));
        grid4.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("26"));
        grid4.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("17"));
        grid4.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid4.AppendChild(columnDefinition8);
        var menu9 = new FrameworkElementFactory(typeof(Menu), TextNavMenu);
        menu9.SetValue(Grid.ColumnSpanProperty, Int3);
        menu9.SetValue(FrameworkElement.HeightProperty, Double23);
        menu9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,0,0,1"));
        menu9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        menu9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text462]!);
        var menuItem10 = new FrameworkElementFactory(typeof(MenuItem));
        Create299(menuItem10);
        menu9.AppendChild(menuItem10);
        grid4.AppendChild(menu9);
        Create300(grid4);
        dockPanel3.AppendChild(grid4);
        Create302(dockPanel3);
        border2.AppendChild(dockPanel3);
        var controlTemplate1 = new ControlTemplate(typeof(NavigationWindow)) { VisualTree = border2 };
        Create303(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4282 of the XAML).</summary>
    /// <param name="menuItem10">The object to add to.</param>
    private void Create299(FrameworkElementFactory menuItem10)
    {
        menuItem10.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("0,2,5,0"));
        menuItem10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text455]!);
        menuItem10.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text447]!);
        menuItem10.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text02, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        var binding12 = new Binding { Path = new(Text02, NavigationWindow.BackStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding13 = new Binding { Path = new(Text02, NavigationWindow.ForwardStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding11 = new MultiBinding { Converter = (IMultiValueConverter)_resources[Text398]! };
        multiBinding11.Bindings.Add(binding12);
        multiBinding11.Bindings.Add(binding13);
        menuItem10.SetBinding(ItemsControl.ItemsSourceProperty, multiBinding11);
    }
}
