// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Luna/Themes/Luna.Metallic.xaml.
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

/// <summary>Part 13 of the theme dictionary themes/luna.metallic: instance methods that create its resources.</summary>
internal sealed partial class LunaMetallicDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 3710 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create246(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = JournalEntryUnifiedViewConverter.JournalEntryPositionProperty, Value = JournalEntryPosition.Current };
        trigger6.Setters.Add(new Setter(Panel.BackgroundProperty, (Brush)_resources[Text347]!, TextPanel));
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

    /// <summary>Creates top level resource 111 of the dictionary (line 3768 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create247()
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
        Create248(rectangle10);
        canvas9.AppendChild(rectangle10);
        grid8.AppendChild(canvas9);
        Create249(grid8);
        scrollViewer7.AppendChild(grid8);
        border6.AppendChild(scrollViewer7);
        systemDropShadowChrome5.AppendChild(border6);
        popup4.AppendChild(systemDropShadowChrome5);
        grid3.AppendChild(popup4);
        Create250(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid3 };
        Create252(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3813 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create250(FrameworkElementFactory grid3)
    {
        var grid11 = new FrameworkElementFactory(typeof(Grid), TextPanel);
        grid11.SetValue(FrameworkElement.WidthProperty, Double26);
        grid11.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        var border12 = new FrameworkElementFactory(typeof(Border), TextHighlightBorder);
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
        Create251(path17);
        grid11.AppendChild(path17);
        grid3.AppendChild(grid11);
    }

    /// <summary>Adds more to an object of an earlier method (line 3836 of the XAML).</summary>
    /// <param name="path17">The object to add to.</param>
    private void Create251(FrameworkElementFactory path17)
    {
        path17.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path17.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        path17.SetValue(Shape.FillProperty, (Brush)_resources[Text340]!);
        path17.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite));
        path17.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path17.SetValue(Shape.StrokeLineJoinProperty, PenLineJoin.Round);
        path17.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0 0 L 4.5 5 L 9 0 Z"));
    }

    /// <summary>Creates top level resource 113 of the dictionary (line 3913 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create254()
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
        ellipse4.SetValue(Shape.FillProperty, (Brush)_resources[Text300]!);
        ellipse4.SetValue(Shape.StrokeProperty, (Brush)_resources[Text329]!);
        grid3.AppendChild(ellipse4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path5.SetValue(Shape.StrokeThicknessProperty, Double0_75);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM037769L5741420A151501010261));
        path5.SetValue(Shape.StrokeProperty, (Brush)_resources[Text334]!);
        path5.SetValue(Shape.FillProperty, (Brush)_resources[Text337]!);
        grid3.AppendChild(path5);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = grid3 };
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text325]!, TextCircle2));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#B5BACE"), TextCircle2));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextB0B5BACE), TextArrow));
        trigger6.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#D0FFFFFF"), TextArrow));
        controlTemplate2.Triggers.Add(trigger6);
        Create255(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3960 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create255(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger7.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text310]!, TextCircle2));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger8.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text317]!, TextCircle2));
        controlTemplate2.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 114 of the dictionary (line 3981 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create256()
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
        ellipse4.SetValue(Shape.FillProperty, (Brush)_resources[Text300]!);
        ellipse4.SetValue(Shape.StrokeProperty, (Brush)_resources[Text329]!);
        grid3.AppendChild(ellipse4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path5.SetValue(Grid.ColumnProperty, 0);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path5.SetValue(Shape.StrokeThicknessProperty, Double0_75);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM037769L5741420A151501010261));
        path5.SetValue(Shape.StrokeProperty, (Brush)_resources[Text334]!);
        path5.SetValue(Shape.FillProperty, (Brush)_resources[Text337]!);
        path5.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text050));
        var scaleTransform6 = new ScaleTransform { ScaleX = -1.0 };
        ThemeBuildSupport.Freeze(scaleTransform6);
        path5.SetValue(UIElement.RenderTransformProperty, scaleTransform6);
        grid3.AppendChild(path5);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = grid3 };
        Create257(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4021 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create257(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text325]!, TextCircle2));
        trigger7.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#B5BACE"), TextCircle2));
        trigger7.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextB0B5BACE), TextArrow));
        trigger7.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#D0FFFFFF"), TextArrow));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger8.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text310]!, TextCircle2));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger9.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text317]!, TextCircle2));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 115 of the dictionary (line 4056 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create258()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var grid4 = new FrameworkElementFactory(typeof(Grid), "NavChrome");
        grid4.SetValue(Panel.BackgroundProperty, (Brush)_resources[Text343]!);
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
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
        grid4.AppendChild(columnDefinition8);
        var menu9 = new FrameworkElementFactory(typeof(Menu), TextNavMenu);
        menu9.SetValue(Grid.ColumnSpanProperty, Int3);
        menu9.SetValue(FrameworkElement.HeightProperty, Double23);
        menu9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,0,0,1"));
        menu9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        menu9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text365]!);
        var menuItem10 = new FrameworkElementFactory(typeof(MenuItem));
        Create259(menuItem10);
        menu9.AppendChild(menuItem10);
        grid4.AppendChild(menu9);
        Create260(grid4);
        dockPanel3.AppendChild(grid4);
        Create262(dockPanel3);
        border2.AppendChild(dockPanel3);
        var controlTemplate1 = new ControlTemplate(typeof(NavigationWindow)) { VisualTree = border2 };
        Create263(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4081 of the XAML).</summary>
    /// <param name="menuItem10">The object to add to.</param>
    private void Create259(FrameworkElementFactory menuItem10)
    {
        menuItem10.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("0,2,5,0"));
        menuItem10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text357]!);
        menuItem10.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text348]!);
        menuItem10.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text03, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        var binding12 = new Binding { Path = new(Text03, NavigationWindow.BackStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding13 = new Binding { Path = new(Text03, NavigationWindow.ForwardStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding11 = new MultiBinding { Converter = (IMultiValueConverter)_resources[Text299]! };
        multiBinding11.Bindings.Add(binding12);
        multiBinding11.Bindings.Add(binding13);
        menuItem10.SetBinding(ItemsControl.ItemsSourceProperty, multiBinding11);
    }

    /// <summary>Adds more to an object of an earlier method (line 4098 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create260(FrameworkElementFactory grid4)
    {
        var path11 = new FrameworkElementFactory(typeof(ShapePath));
        path11.SetValue(Grid.ColumnProperty, 0);
        path11.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        path11.SetValue(UIElement.IsHitTestVisibleProperty, false);
        path11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2000));
        path11.SetValue(Grid.ColumnSpanProperty, Int3);
        path11.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        path11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path11.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM22576721035Q271937314242103));
        var gradientStop13 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#A0C2CCE7"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop13);
        var gradientStop14 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#60FFFFFF"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop14);
        var linearGradientBrush12 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush12.GradientStops.Add(gradientStop13);
        linearGradientBrush12.GradientStops.Add(gradientStop14);
        ThemeBuildSupport.Freeze(linearGradientBrush12);
        path11.SetValue(Shape.FillProperty, linearGradientBrush12);
        var gradientStop16 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFB7C2E3"), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop16);
        var gradientStop17 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextA0FFFFFF), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop17);
        var linearGradientBrush15 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush15.GradientStops.Add(gradientStop16);
        linearGradientBrush15.GradientStops.Add(gradientStop17);
        ThemeBuildSupport.Freeze(linearGradientBrush15);
        path11.SetValue(Shape.StrokeProperty, linearGradientBrush15);
        grid4.AppendChild(path11);
        Create261(grid4);
    }

    /// <summary>Adds more to an object of an earlier method (line 4132 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create261(FrameworkElementFactory grid4)
    {
        var button18 = new FrameworkElementFactory(typeof(Button));
        button18.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text366]!);
        button18.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,0,2,0"));
        button18.SetValue(Grid.ColumnProperty, 0);
        grid4.AppendChild(button18);
        var button19 = new FrameworkElementFactory(typeof(Button));
        button19.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text371]!);
        button19.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2000));
        button19.SetValue(Grid.ColumnProperty, 1);
        grid4.AppendChild(button19);
    }

    /// <summary>Creates top level resource 116 of the dictionary (line 4191 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create264()
    {
        var style1 = new Style(typeof(NavigationWindow));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text372]!));
        return style1;
    }

    /// <summary>Creates top level resource 119 of the dictionary (line 4245 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create267()
    {
        var style1 = new Style(typeof(ProgressBar));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, (Brush)_resources[Text387]!));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var border3 = new FrameworkElementFactory(typeof(Border), "TemplateRoot");
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text3));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var border4 = new FrameworkElementFactory(typeof(Border));
        border4.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1110));
        border4.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#BEBEBE"));
        border4.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text2));
        var border5 = new FrameworkElementFactory(typeof(Border));
        border5.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border5.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#EFEFEF"));
        border5.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text1));
        var dockPanel6 = new FrameworkElementFactory(typeof(DockPanel), TextPART_Track);
        dockPanel6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,0,0,1"));
        dockPanel6.SetValue(DockPanel.LastChildFillProperty, false);
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), TextPART_Indicator);
        var progressBarBrushConverter9 = new ProgressBarBrushConverter();
        var binding10 = new Binding { Path = new(Control.ForegroundProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding11 = new Binding { Path = new(ProgressBar.IsIndeterminateProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding12 = new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextPART_Indicator };
        var binding13 = new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextPART_Indicator };
        var binding14 = new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextPART_Track };
        var multiBinding8 = new MultiBinding { Converter = progressBarBrushConverter9 };
        multiBinding8.Bindings.Add(binding10);
        multiBinding8.Bindings.Add(binding11);
        multiBinding8.Bindings.Add(binding12);
        multiBinding8.Bindings.Add(binding13);
        multiBinding8.Bindings.Add(binding14);
        rectangle7.SetBinding(Shape.FillProperty, multiBinding8);
        dockPanel6.AppendChild(rectangle7);
        border5.AppendChild(dockPanel6);
        border4.AppendChild(border5);
        border3.AppendChild(border4);
        var controlTemplate2 = new ControlTemplate(typeof(ProgressBar)) { VisualTree = border3 };
        Create268(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 120 of the dictionary (line 4315 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create269()
    {
        var style1 = new Style(typeof(RadioButton));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text95]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text97]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var bulletDecorator3 = new FrameworkElementFactory(typeof(BulletDecorator));
        bulletDecorator3.SetValue(BulletDecorator.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var bulletChrome4 = new FrameworkElementFactory(typeof(BulletChrome));
        bulletChrome4.SetValue(BulletChrome.IsRoundProperty, true);
        bulletChrome4.SetValue(BulletChrome.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        bulletChrome4.SetValue(BulletChrome.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        bulletChrome4.SetValue(BulletChrome.IsCheckedProperty, new TemplateBindingExtension(ToggleButton.IsCheckedProperty));
        bulletChrome4.SetValue(BulletChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        bulletChrome4.SetValue(BulletChrome.RenderPressedProperty, new TemplateBindingExtension(ButtonBase.IsPressedProperty));
        bulletDecorator3.AppendChild(bulletChrome4);
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter5.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        bulletDecorator3.AppendChild(contentPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(RadioButton)) { VisualTree = bulletDecorator3 };
        var trigger6 = new Trigger { Property = ContentControl.HasContentProperty, Value = true };
        trigger6.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text89]!));
        trigger6.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2000)));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger7);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 122 of the dictionary (line 4366 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create271()
    {
        var style1 = new Style(typeof(ResizeGrip));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarWidthKey)));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarHeightKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var path4 = new FrameworkElementFactory(typeof(ShapePath));
        path4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        path4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        path4.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite));
        path4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,2,2"));
        path4.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM80L100L102L82ZM44L64L66L46Z));
        grid3.AppendChild(path4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath));
        path5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        path5.SetValue(Shape.FillProperty, (Brush)_resources[Text398]!);
        path5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0033));
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM80L100L102L82ZM44L64L66L46Z));
        grid3.AppendChild(path5);
        var controlTemplate2 = new ControlTemplate(typeof(ResizeGrip)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 132 of the dictionary (line 4570 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create281()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle), TextBg);
        rectangle3.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        rectangle3.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.WidthProperty));
        rectangle3.SetValue(FrameworkElement.HeightProperty, new TemplateBindingExtension(FrameworkElement.HeightProperty));
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = rectangle3 };
        var trigger4 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text410]!, TextBg));
        controlTemplate2.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text414]!, TextBg));
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 133 of the dictionary (line 4610 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create282()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle), TextBg);
        rectangle3.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        rectangle3.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.WidthProperty));
        rectangle3.SetValue(FrameworkElement.HeightProperty, new TemplateBindingExtension(FrameworkElement.HeightProperty));
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = rectangle3 };
        var trigger4 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text417]!, TextBg));
        controlTemplate2.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text418]!, TextBg));
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 134 of the dictionary (line 4652 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create283()
    {
        var style1 = new Style(typeof(ScrollBar));
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text415]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarWidthKey)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarWidthKey)));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetResourceReference(RowDefinition.MaxHeightProperty, SystemParameters.VerticalScrollBarButtonHeightKey);
        grid3.AppendChild(rowDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf("0.00001*"));
        grid3.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetResourceReference(RowDefinition.MaxHeightProperty, SystemParameters.VerticalScrollBarButtonHeightKey);
        grid3.AppendChild(rowDefinition6);
        var repeatButton7 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton7.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text419]!);
        repeatButton7.SetValue(ButtonBase.CommandProperty, ScrollBar.LineUpCommand);
        repeatButton7.SetValue(ScrollChrome.ScrollGlyphProperty, ScrollGlyph.UpArrow);
        grid3.AppendChild(repeatButton7);
        var track8 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track8.SetValue(Grid.RowProperty, 1);
        track8.SetValue(Track.IsDirectionReversedProperty, true);
        var repeatButton9 = new FrameworkElementFactory(typeof(RepeatButton));
        Create284(repeatButton9);
        var repeatButton10 = new FrameworkElementFactory(typeof(RepeatButton));
        Create285(repeatButton10);
        var thumb11 = new FrameworkElementFactory(typeof(Thumb));
        Create286(thumb11);
        track8.AppendChild(repeatButton9);
        track8.AppendChild(repeatButton10);
        track8.AppendChild(thumb11);
        grid3.AppendChild(track8);
        Create287(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollBar)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create288(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4683 of the XAML).</summary>
    /// <param name="repeatButton9">The object to add to.</param>
    private void Create284(FrameworkElementFactory repeatButton9)
    {
        repeatButton9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text423]!);
        repeatButton9.SetValue(ButtonBase.CommandProperty, ScrollBar.PageUpCommand);
    }

    /// <summary>Adds more to an object of an earlier method (line 4687 of the XAML).</summary>
    /// <param name="repeatButton10">The object to add to.</param>
    private void Create285(FrameworkElementFactory repeatButton10)
    {
        repeatButton10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text423]!);
        repeatButton10.SetValue(ButtonBase.CommandProperty, ScrollBar.PageDownCommand);
    }

    /// <summary>Adds more to an object of an earlier method (line 4691 of the XAML).</summary>
    /// <param name="thumb11">The object to add to.</param>
    private void Create286(FrameworkElementFactory thumb11)
    {
        thumb11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text420]!);
        thumb11.SetValue(ScrollChrome.ScrollGlyphProperty, ScrollGlyph.VerticalGripper);
    }

    /// <summary>Adds more to an object of an earlier method (line 4695 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create287(FrameworkElementFactory grid3)
    {
        var repeatButton12 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton12.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text419]!);
        repeatButton12.SetValue(Grid.RowProperty, Int2);
        repeatButton12.SetValue(ButtonBase.CommandProperty, ScrollBar.LineDownCommand);
        repeatButton12.SetValue(ScrollChrome.ScrollGlyphProperty, ScrollGlyph.DownArrow);
        grid3.AppendChild(repeatButton12);
    }

    /// <summary>Adds more to an object of an earlier method (line 4704 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create288(Style style1)
    {
        var trigger12 = new Trigger { Property = ScrollBar.OrientationProperty, Value = Orientation.Horizontal };
        trigger12.Setters.Add(new Setter(FrameworkElement.WidthProperty, double.NaN));
        trigger12.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        trigger12.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text405]!));
        trigger12.Setters.Add(new Setter(FrameworkElement.HeightProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarHeightKey)));
        trigger12.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarHeightKey)));
        var grid14 = new FrameworkElementFactory(typeof(Grid));
        grid14.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid14.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition15 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition15.SetResourceReference(ColumnDefinition.MaxWidthProperty, SystemParameters.HorizontalScrollBarButtonWidthKey);
        grid14.AppendChild(columnDefinition15);
        var columnDefinition16 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition16.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("0.00001*"));
        grid14.AppendChild(columnDefinition16);
        var columnDefinition17 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition17.SetResourceReference(ColumnDefinition.MaxWidthProperty, SystemParameters.HorizontalScrollBarButtonWidthKey);
        grid14.AppendChild(columnDefinition17);
        var repeatButton18 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton18.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text419]!);
        repeatButton18.SetValue(ButtonBase.CommandProperty, ScrollBar.LineLeftCommand);
        repeatButton18.SetValue(ScrollChrome.ScrollGlyphProperty, ScrollGlyph.LeftArrow);
        grid14.AppendChild(repeatButton18);
        var track19 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track19.SetValue(Grid.ColumnProperty, 1);
        var repeatButton20 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton20.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text421]!);
        repeatButton20.SetValue(ButtonBase.CommandProperty, ScrollBar.PageLeftCommand);
        var repeatButton21 = new FrameworkElementFactory(typeof(RepeatButton));
        Create289(repeatButton21);
        var thumb22 = new FrameworkElementFactory(typeof(Thumb));
        Create290(thumb22);
        track19.AppendChild(repeatButton20);
        track19.AppendChild(repeatButton21);
        track19.AppendChild(thumb22);
        grid14.AppendChild(track19);
        Create291(grid14);
        var controlTemplate13 = new ControlTemplate(typeof(ScrollBar)) { VisualTree = grid14 };
        trigger12.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate13));
        style1.Triggers.Add(trigger12);
    }

    /// <summary>Adds more to an object of an earlier method (line 4737 of the XAML).</summary>
    /// <param name="repeatButton21">The object to add to.</param>
    private void Create289(FrameworkElementFactory repeatButton21)
    {
        repeatButton21.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text421]!);
        repeatButton21.SetValue(ButtonBase.CommandProperty, ScrollBar.PageRightCommand);
    }

    /// <summary>Adds more to an object of an earlier method (line 4741 of the XAML).</summary>
    /// <param name="thumb22">The object to add to.</param>
    private void Create290(FrameworkElementFactory thumb22)
    {
        thumb22.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text420]!);
        thumb22.SetValue(ScrollChrome.ScrollGlyphProperty, ScrollGlyph.HorizontalGripper);
    }

    /// <summary>Adds more to an object of an earlier method (line 4746 of the XAML).</summary>
    /// <param name="grid14">The object to add to.</param>
    private void Create291(FrameworkElementFactory grid14)
    {
        var repeatButton23 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton23.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text419]!);
        repeatButton23.SetValue(Grid.ColumnProperty, Int2);
        repeatButton23.SetValue(ButtonBase.CommandProperty, ScrollBar.LineRightCommand);
        repeatButton23.SetValue(ScrollChrome.ScrollGlyphProperty, ScrollGlyph.RightArrow);
        grid14.AppendChild(repeatButton23);
    }

    /// <summary>Creates top level resource 164 of the dictionary (line 5074 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create321()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double22));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double11));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextGreen)));
        var canvas3 = new FrameworkElementFactory(typeof(Canvas));
        canvas3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var translateTransform4 = new TranslateTransform { X = Double5_5, Y = Double11 };
        ThemeBuildSupport.Freeze(translateTransform4);
        canvas3.SetValue(UIElement.RenderTransformProperty, translateTransform4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextBackground);
        path5.SetValue(Shape.FillProperty, (Brush)_resources[Text425]!);
        path5.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text443]!);
        canvas3.AppendChild(path5);
        var path6 = new FrameworkElementFactory(typeof(ShapePath), TextTopAccent);
        path6.SetValue(Shape.FillProperty, (Brush)_resources[Text453]!);
        path6.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path6.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text445]!);
        canvas3.AppendChild(path6);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextBottomAccent);
        path7.SetValue(Shape.FillProperty, (Brush)_resources[Text456]!);
        path7.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path7.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text447]!);
        canvas3.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextOuterBorder);
        path8.SetValue(Shape.FillProperty, (Brush)_resources[Text429]!);
        path8.SetValue(Shape.StrokeProperty, (Brush)_resources[Text449]!);
        path8.SetValue(Shape.StrokeThicknessProperty, 1.0);
        Create322(path8);
        canvas3.AppendChild(path8);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = canvas3 };
        Create323(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5104 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private void Create322(FrameworkElementFactory path8)
    {
        path8.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text443]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 5111 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create323(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger9.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text462]!, TextTopAccent));
        trigger9.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text465]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = Control.ForegroundProperty, Value = ThemeBuildSupport.BrushOf(TextOrange) };
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text462]!, TextTopAccent));
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text465]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text470]!, TextTopAccent));
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text473]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFF5F4EA), TextBackground));
        trigger12.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFFD6D4C6), TextOuterBorder));
        trigger12.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFD2D0C6), TextTopAccent));
        trigger12.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#FFBCBAAE"), TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger12);
    }

    /// <summary>Creates top level resource 165 of the dictionary (line 5158 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create324()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double22));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double11));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextGreen)));
        var canvas3 = new FrameworkElementFactory(typeof(Canvas));
        canvas3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rotateTransform5 = new RotateTransform { Angle = Double180 };
        ThemeBuildSupport.Freeze(rotateTransform5);
        var translateTransform6 = new TranslateTransform { X = Double5_5, Y = Double11 };
        ThemeBuildSupport.Freeze(translateTransform6);
        var transformGroup4 = new TransformGroup();
        transformGroup4.Children.Add(rotateTransform5);
        transformGroup4.Children.Add(translateTransform6);
        ThemeBuildSupport.Freeze(transformGroup4);
        canvas3.SetValue(UIElement.RenderTransformProperty, transformGroup4);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextBackground);
        path7.SetValue(Shape.FillProperty, (Brush)_resources[Text428]!);
        path7.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text437]!);
        canvas3.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextTopAccent);
        path8.SetValue(Shape.FillProperty, (Brush)_resources[Text460]!);
        path8.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path8.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text439]!);
        canvas3.AppendChild(path8);
        var path9 = new FrameworkElementFactory(typeof(ShapePath), TextBottomAccent);
        path9.SetValue(Shape.FillProperty, (Brush)_resources[Text461]!);
        path9.SetValue(Shape.StrokeThicknessProperty, 1.0);
        Create325(path9);
        canvas3.AppendChild(path9);
        Create326(canvas3);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = canvas3 };
        Create327(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5191 of the XAML).</summary>
    /// <param name="path9">The object to add to.</param>
    private void Create325(FrameworkElementFactory path9)
    {
        path9.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text441]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 5195 of the XAML).</summary>
    /// <param name="canvas3">The object to add to.</param>
    private void Create326(FrameworkElementFactory canvas3)
    {
        var path10 = new FrameworkElementFactory(typeof(ShapePath), TextOuterBorder);
        path10.SetValue(Shape.FillProperty, (Brush)_resources[Text458]!);
        path10.SetValue(Shape.StrokeProperty, (Brush)_resources[Text459]!);
        path10.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path10.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text437]!);
        canvas3.AppendChild(path10);
    }

    /// <summary>Adds more to an object of an earlier method (line 5202 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create327(ControlTemplate controlTemplate2)
    {
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text468]!, TextTopAccent));
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text469]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Control.ForegroundProperty, Value = ThemeBuildSupport.BrushOf(TextOrange) };
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text468]!, TextTopAccent));
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text469]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text476]!, TextTopAccent));
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text476]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFF5F4EA), TextBackground));
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFFD6D4C6), TextOuterBorder));
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#BBB9AD"), TextTopAccent));
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent), TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger13);
    }

    /// <summary>Creates top level resource 166 of the dictionary (line 5249 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create328()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double22));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double11));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextGreen)));
        var canvas3 = new FrameworkElementFactory(typeof(Canvas));
        canvas3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var translateTransform4 = new TranslateTransform { X = Double5_5, Y = Double11 };
        ThemeBuildSupport.Freeze(translateTransform4);
        canvas3.SetValue(UIElement.RenderTransformProperty, translateTransform4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextBackground);
        path5.SetValue(Shape.FillProperty, (Brush)_resources[Text425]!);
        path5.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text437]!);
        canvas3.AppendChild(path5);
        var path6 = new FrameworkElementFactory(typeof(ShapePath), TextTopAccent);
        path6.SetValue(Shape.FillProperty, (Brush)_resources[Text453]!);
        path6.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path6.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text439]!);
        canvas3.AppendChild(path6);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextBottomAccent);
        path7.SetValue(Shape.FillProperty, (Brush)_resources[Text456]!);
        path7.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path7.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text441]!);
        canvas3.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextOuterBorder);
        path8.SetValue(Shape.FillProperty, (Brush)_resources[Text429]!);
        path8.SetValue(Shape.StrokeProperty, (Brush)_resources[Text449]!);
        path8.SetValue(Shape.StrokeThicknessProperty, 1.0);
        Create329(path8);
        canvas3.AppendChild(path8);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = canvas3 };
        Create330(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5279 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private void Create329(FrameworkElementFactory path8)
    {
        path8.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text437]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 5286 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create330(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger9.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text462]!, TextTopAccent));
        trigger9.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text465]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = Control.ForegroundProperty, Value = ThemeBuildSupport.BrushOf(TextOrange) };
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text462]!, TextTopAccent));
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text465]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text470]!, TextTopAccent));
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text473]!, TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFF5F4EA), TextBackground));
        trigger12.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFFD6D4C6), TextOuterBorder));
        trigger12.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFD2D0C6), TextTopAccent));
        trigger12.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent), TextBottomAccent));
        controlTemplate2.Triggers.Add(trigger12);
    }
}
