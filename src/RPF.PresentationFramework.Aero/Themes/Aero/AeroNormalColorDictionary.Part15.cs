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

/// <summary>Part 15 of the theme dictionary themes/aero.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class AeroNormalColorDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 4683 of the XAML).</summary>
    /// <param name="path17">The object to add to.</param>
    private void Create301(FrameworkElementFactory path17)
    {
        path17.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path17.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        path17.SetValue(Shape.FillProperty, (Brush)_resources[Text460]!);
        path17.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite));
        path17.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path17.SetValue(Shape.StrokeLineJoinProperty, PenLineJoin.Round);
        path17.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0 0 L 4.5 5 L 9 0 Z"));
    }

    /// <summary>Creates top level resource 142 of the dictionary (line 4760 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create304()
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
        ellipse4.SetValue(Shape.FillProperty, (Brush)_resources[Text420]!);
        ellipse4.SetValue(Shape.StrokeProperty, (Brush)_resources[Text449]!);
        grid3.AppendChild(ellipse4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path5.SetValue(Shape.StrokeThicknessProperty, Double0_75);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM037769L5741420A151501010261));
        path5.SetValue(Shape.StrokeProperty, (Brush)_resources[Text454]!);
        path5.SetValue(Shape.FillProperty, (Brush)_resources[Text457]!);
        grid3.AppendChild(path5);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = grid3 };
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text445]!, TextCircle2));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#B5BACE"), TextCircle2));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextB0B5BACE), TextArrow));
        trigger6.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#D0FFFFFF"), TextArrow));
        controlTemplate2.Triggers.Add(trigger6);
        Create305(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4807 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create305(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger7.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text430]!, TextCircle2));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger8.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text437]!, TextCircle2));
        controlTemplate2.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 143 of the dictionary (line 4828 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create306()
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
        ellipse4.SetValue(Shape.FillProperty, (Brush)_resources[Text420]!);
        ellipse4.SetValue(Shape.StrokeProperty, (Brush)_resources[Text449]!);
        grid3.AppendChild(ellipse4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path5.SetValue(Grid.ColumnProperty, 0);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path5.SetValue(Shape.StrokeThicknessProperty, Double0_75);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM037769L5741420A151501010261));
        path5.SetValue(Shape.StrokeProperty, (Brush)_resources[Text454]!);
        path5.SetValue(Shape.FillProperty, (Brush)_resources[Text457]!);
        path5.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text050));
        var scaleTransform6 = new ScaleTransform { ScaleX = -1.0 };
        ThemeBuildSupport.Freeze(scaleTransform6);
        path5.SetValue(UIElement.RenderTransformProperty, scaleTransform6);
        grid3.AppendChild(path5);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = grid3 };
        Create307(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4868 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create307(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text445]!, TextCircle2));
        trigger7.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#B5BACE"), TextCircle2));
        trigger7.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextB0B5BACE), TextArrow));
        trigger7.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#D0FFFFFF"), TextArrow));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger8.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text430]!, TextCircle2));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger9.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text437]!, TextCircle2));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 144 of the dictionary (line 4903 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create308()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var grid4 = new FrameworkElementFactory(typeof(Grid), "NavChrome");
        grid4.SetValue(Panel.BackgroundProperty, (Brush)_resources[Text463]!);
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
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid4.AppendChild(columnDefinition8);
        var menu9 = new FrameworkElementFactory(typeof(Menu), TextNavMenu);
        menu9.SetValue(Grid.ColumnSpanProperty, Int3);
        menu9.SetValue(FrameworkElement.HeightProperty, Double23);
        menu9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,0,0,1"));
        menu9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        menu9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text483]!);
        var menuItem10 = new FrameworkElementFactory(typeof(MenuItem));
        Create309(menuItem10);
        menu9.AppendChild(menuItem10);
        grid4.AppendChild(menu9);
        Create310(grid4);
        dockPanel3.AppendChild(grid4);
        Create312(dockPanel3);
        border2.AppendChild(dockPanel3);
        var controlTemplate1 = new ControlTemplate(typeof(NavigationWindow)) { VisualTree = border2 };
        Create313(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4928 of the XAML).</summary>
    /// <param name="menuItem10">The object to add to.</param>
    private void Create309(FrameworkElementFactory menuItem10)
    {
        menuItem10.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("0,2,5,0"));
        menuItem10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text476]!);
        menuItem10.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text468]!);
        menuItem10.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text03, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        var binding12 = new Binding { Path = new(Text03, NavigationWindow.BackStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding13 = new Binding { Path = new(Text03, NavigationWindow.ForwardStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding11 = new MultiBinding { Converter = (IMultiValueConverter)_resources[Text419]! };
        multiBinding11.Bindings.Add(binding12);
        multiBinding11.Bindings.Add(binding13);
        menuItem10.SetBinding(ItemsControl.ItemsSourceProperty, multiBinding11);
    }

    /// <summary>Adds more to an object of an earlier method (line 4945 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create310(FrameworkElementFactory grid4)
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
        var gradientStop14 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text60FFFFFF), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop14);
        var linearGradientBrush12 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush12.GradientStops.Add(gradientStop13);
        linearGradientBrush12.GradientStops.Add(gradientStop14);
        ThemeBuildSupport.Freeze(linearGradientBrush12);
        path11.SetValue(Shape.FillProperty, linearGradientBrush12);
        var gradientStop16 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFB7C2E3"), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop16);
        var gradientStop17 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextA0FFFFFF), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop17);
        var linearGradientBrush15 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush15.GradientStops.Add(gradientStop16);
        linearGradientBrush15.GradientStops.Add(gradientStop17);
        ThemeBuildSupport.Freeze(linearGradientBrush15);
        path11.SetValue(Shape.StrokeProperty, linearGradientBrush15);
        grid4.AppendChild(path11);
        Create311(grid4);
    }

    /// <summary>Adds more to an object of an earlier method (line 4979 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create311(FrameworkElementFactory grid4)
    {
        var button18 = new FrameworkElementFactory(typeof(Button));
        button18.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text484]!);
        button18.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,0,2,0"));
        button18.SetValue(Grid.ColumnProperty, 0);
        grid4.AppendChild(button18);
        var button19 = new FrameworkElementFactory(typeof(Button));
        button19.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text489]!);
        button19.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2000));
        button19.SetValue(Grid.ColumnProperty, 1);
        grid4.AppendChild(button19);
    }

    /// <summary>Creates top level resource 145 of the dictionary (line 5038 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create314()
    {
        var style1 = new Style(typeof(NavigationWindow));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text490]!));
        return style1;
    }

    /// <summary>Creates top level resource 158 of the dictionary (line 5198 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create327()
    {
        var style1 = new Style(typeof(ProgressBar));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf("#01D328")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text506]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text503]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var grid3 = new FrameworkElementFactory(typeof(Grid), "TemplateRoot");
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        rectangle4.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle4.SetValue(Rectangle.RadiusYProperty, Double2);
        grid3.AppendChild(rectangle4);
        var border5 = new FrameworkElementFactory(typeof(Border));
        border5.SetValue(Border.BackgroundProperty, (Brush)_resources[Text511]!);
        border5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border5.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text2));
        grid3.AppendChild(border5);
        var border6 = new FrameworkElementFactory(typeof(Border));
        border6.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(Text80FFFFFF));
        border6.SetValue(Border.BackgroundProperty, (Brush)_resources[Text509]!);
        border6.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1011));
        border6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        grid3.AppendChild(border6);
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), TextPART_Track);
        rectangle7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        grid3.AppendChild(rectangle7);
        var decorator8 = new FrameworkElementFactory(typeof(Decorator), "PART_Indicator");
        decorator8.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        Create328(decorator8);
        grid3.AppendChild(decorator8);
        Create332(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ProgressBar)) { VisualTree = grid3 };
        Create333(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5230 of the XAML).</summary>
    /// <param name="decorator8">The object to add to.</param>
    private void Create328(FrameworkElementFactory decorator8)
    {
        decorator8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        var grid9 = new FrameworkElementFactory(typeof(Grid), "Foreground");
        var rectangle10 = new FrameworkElementFactory(typeof(Rectangle), "Indicator");
        rectangle10.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        grid9.AppendChild(rectangle10);
        var grid11 = new FrameworkElementFactory(typeof(Grid), "Animation");
        grid11.SetValue(UIElement.ClipToBoundsProperty, true);
        var rectangle12 = new FrameworkElementFactory(typeof(Rectangle), "PART_GlowRect");
        rectangle12.SetValue(FrameworkElement.WidthProperty, Double100);
        rectangle12.SetValue(Shape.FillProperty, (Brush)_resources[Text526]!);
        rectangle12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-100,0,0,0"));
        rectangle12.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        grid11.AppendChild(rectangle12);
        grid9.AppendChild(grid11);
        var grid13 = new FrameworkElementFactory(typeof(Grid), "Overlay");
        var columnDefinition14 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition14.SetValue(ColumnDefinition.MaxWidthProperty, Double15);
        grid13.AppendChild(columnDefinition14);
        var columnDefinition15 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition15.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("0.1*"));
        grid13.AppendChild(columnDefinition15);
        var columnDefinition16 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition16.SetValue(ColumnDefinition.MaxWidthProperty, Double15);
        grid13.AppendChild(columnDefinition16);
        var rowDefinition17 = new FrameworkElementFactory(typeof(RowDefinition));
        grid13.AppendChild(rowDefinition17);
        var rowDefinition18 = new FrameworkElementFactory(typeof(RowDefinition));
        grid13.AppendChild(rowDefinition18);
        Create329(grid13);
        grid9.AppendChild(grid13);
        decorator8.AppendChild(grid9);
    }

    /// <summary>Adds more to an object of an earlier method (line 5257 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private void Create329(FrameworkElementFactory grid13)
    {
        var rectangle19 = new FrameworkElementFactory(typeof(Rectangle), "LeftDark");
        rectangle19.SetValue(Grid.RowSpanProperty, Int2);
        rectangle19.SetValue(Shape.FillProperty, (Brush)_resources[Text521]!);
        rectangle19.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle19.SetValue(Rectangle.RadiusYProperty, 1.0);
        rectangle19.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1101));
        grid13.AppendChild(rectangle19);
        var rectangle20 = new FrameworkElementFactory(typeof(Rectangle), "RightDark");
        rectangle20.SetValue(Grid.RowSpanProperty, Int2);
        rectangle20.SetValue(Grid.ColumnProperty, Int2);
        rectangle20.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle20.SetValue(Rectangle.RadiusYProperty, 1.0);
        rectangle20.SetValue(Shape.FillProperty, (Brush)_resources[Text525]!);
        rectangle20.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,1,1,1"));
        grid13.AppendChild(rectangle20);
        var rectangle21 = new FrameworkElementFactory(typeof(Rectangle), "LeftLight");
        rectangle21.SetValue(Grid.ColumnProperty, 0);
        rectangle21.SetValue(Grid.RowProperty, Int2);
        rectangle21.SetValue(Shape.FillProperty, (Brush)_resources[Text514]!);
        grid13.AppendChild(rectangle21);
        var rectangle22 = new FrameworkElementFactory(typeof(Rectangle), "CenterLight");
        rectangle22.SetValue(Grid.ColumnProperty, 1);
        rectangle22.SetValue(Grid.RowProperty, Int2);
        rectangle22.SetValue(Shape.FillProperty, (Brush)_resources[Text518]!);
        grid13.AppendChild(rectangle22);
        var rectangle23 = new FrameworkElementFactory(typeof(Rectangle), "RightLight");
        rectangle23.SetValue(Grid.ColumnProperty, Int2);
        rectangle23.SetValue(Grid.RowProperty, Int2);
        Create330(rectangle23);
        grid13.AppendChild(rectangle23);
        Create331(grid13);
    }

    /// <summary>Adds more to an object of an earlier method (line 5279 of the XAML).</summary>
    /// <param name="rectangle23">The object to add to.</param>
    private void Create330(FrameworkElementFactory rectangle23)
    {
        rectangle23.SetValue(Shape.FillProperty, (Brush)_resources[Text519]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 5284 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private void Create331(FrameworkElementFactory grid13)
    {
        var border24 = new FrameworkElementFactory(typeof(Border), "Highlight1");
        border24.SetValue(Grid.RowSpanProperty, Int2);
        border24.SetValue(Grid.ColumnSpanProperty, Int3);
        border24.SetValue(Border.BackgroundProperty, (Brush)_resources[Text512]!);
        grid13.AppendChild(border24);
        var border25 = new FrameworkElementFactory(typeof(Border), "Highlight2");
        border25.SetValue(Grid.RowSpanProperty, Int2);
        border25.SetValue(Grid.ColumnSpanProperty, Int3);
        border25.SetValue(Border.BackgroundProperty, (Brush)_resources[Text509]!);
        grid13.AppendChild(border25);
    }

    /// <summary>Creates top level resource 159 of the dictionary (line 5348 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create334()
    {
        var style1 = new Style(typeof(RadioButton));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextF4F4F4)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text101]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var bulletDecorator3 = new FrameworkElementFactory(typeof(BulletDecorator));
        bulletDecorator3.SetValue(BulletDecorator.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var bulletChrome4 = new FrameworkElementFactory(typeof(BulletChrome));
        bulletChrome4.SetValue(BulletChrome.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        bulletChrome4.SetValue(BulletChrome.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        bulletChrome4.SetValue(BulletChrome.IsRoundProperty, true);
        bulletChrome4.SetValue(BulletChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        bulletChrome4.SetValue(BulletChrome.RenderPressedProperty, new TemplateBindingExtension(ButtonBase.IsPressedProperty));
        bulletChrome4.SetValue(BulletChrome.IsCheckedProperty, new TemplateBindingExtension(ToggleButton.IsCheckedProperty));
        bulletDecorator3.AppendChild(bulletChrome4);
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter5.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        bulletDecorator3.AppendChild(contentPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(RadioButton)) { VisualTree = bulletDecorator3 };
        var trigger6 = new Trigger { Property = ContentControl.HasContentProperty, Value = true };
        trigger6.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text93]!));
        trigger6.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text4000)));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger7);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 161 of the dictionary (line 5412 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create336()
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
        path4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,2,2"));
        path4.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 9,0 L 11,0 L 11,11 L 0,11 L 0,9 L 3,9 L 3,6 L 6,6 L 6,3 L 9,3 z"));
        var geometryDrawing7 = new GeometryDrawing { Brush = (Brush)_resources[Text548]!, Geometry = ThemeBuildSupport.GeometryOf("M 0,0 L 2,0 L 2,2 L 0,2 z") };
        ThemeBuildSupport.Freeze(geometryDrawing7);
        var drawingGroup6 = new DrawingGroup();
        drawingGroup6.Children.Add(geometryDrawing7);
        ThemeBuildSupport.Freeze(drawingGroup6);
        var drawingBrush5 = new DrawingBrush
        {
            Viewbox = ThemeBuildSupport.RectOf(Text0033),
            Viewport = ThemeBuildSupport.RectOf(Text0033),
            TileMode = TileMode.Tile,
            ViewportUnits = BrushMappingMode.Absolute,
            ViewboxUnits = BrushMappingMode.Absolute,
            Drawing = drawingGroup6
        };
        ThemeBuildSupport.Freeze(drawingBrush5);
        path4.SetValue(Shape.FillProperty, drawingBrush5);
        grid3.AppendChild(path4);
        var controlTemplate2 = new ControlTemplate(typeof(ResizeGrip)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 169 of the dictionary (line 5595 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create344()
    {
        var style1 = new Style(typeof(ScrollBar));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text562]!));
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarWidthKey)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarWidthKey)));
        var grid3 = new FrameworkElementFactory(typeof(Grid), TextBg);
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
        repeatButton7.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text563]!);
        repeatButton7.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        repeatButton7.SetValue(ButtonBase.CommandProperty, ScrollBar.LineUpCommand);
        repeatButton7.SetValue(ScrollChrome.ScrollGlyphProperty, ScrollGlyph.UpArrow);
        grid3.AppendChild(repeatButton7);
        var track8 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track8.SetValue(Grid.RowProperty, 1);
        track8.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        Create345(track8);
        grid3.AppendChild(track8);
        Create346(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollBar)) { VisualTree = grid3 };
        Create347(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create348(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5624 of the XAML).</summary>
    /// <param name="track8">The object to add to.</param>
    private void Create345(FrameworkElementFactory track8)
    {
        track8.SetValue(Track.IsDirectionReversedProperty, true);
        var repeatButton9 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text566]!);
        repeatButton9.SetValue(ButtonBase.CommandProperty, ScrollBar.PageUpCommand);
        var repeatButton10 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text566]!);
        repeatButton10.SetValue(ButtonBase.CommandProperty, ScrollBar.PageDownCommand);
        var thumb11 = new FrameworkElementFactory(typeof(Thumb));
        thumb11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text564]!);
        thumb11.SetValue(ScrollChrome.ScrollGlyphProperty, ScrollGlyph.VerticalGripper);
        track8.AppendChild(repeatButton9);
        track8.AppendChild(repeatButton10);
        track8.AppendChild(thumb11);
    }

    /// <summary>Adds more to an object of an earlier method (line 5641 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create346(FrameworkElementFactory grid3)
    {
        var repeatButton9 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text563]!);
        repeatButton9.SetValue(Grid.RowProperty, Int2);
        repeatButton9.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        repeatButton9.SetValue(ButtonBase.CommandProperty, ScrollBar.LineDownCommand);
        repeatButton9.SetValue(ScrollChrome.ScrollGlyphProperty, ScrollGlyph.DownArrow);
        grid3.AppendChild(repeatButton9);
    }

    /// <summary>Adds more to an object of an earlier method (line 5648 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create347(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger9.Setters.Add(new Setter(Panel.BackgroundProperty, (Brush)_resources[Text557]!, TextBg));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Adds more to an object of an earlier method (line 5659 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create348(Style style1)
    {
        var trigger9 = new Trigger { Property = ScrollBar.OrientationProperty, Value = Orientation.Horizontal };
        trigger9.Setters.Add(new Setter(FrameworkElement.WidthProperty, double.NaN));
        trigger9.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        trigger9.Setters.Add(new Setter(FrameworkElement.HeightProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarHeightKey)));
        trigger9.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarHeightKey)));
        trigger9.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text558]!));
        var grid11 = new FrameworkElementFactory(typeof(Grid), TextBg);
        grid11.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid11.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition12 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition12.SetResourceReference(ColumnDefinition.MaxWidthProperty, SystemParameters.HorizontalScrollBarButtonWidthKey);
        grid11.AppendChild(columnDefinition12);
        var columnDefinition13 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition13.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("0.00001*"));
        grid11.AppendChild(columnDefinition13);
        var columnDefinition14 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition14.SetResourceReference(ColumnDefinition.MaxWidthProperty, SystemParameters.HorizontalScrollBarButtonWidthKey);
        grid11.AppendChild(columnDefinition14);
        var repeatButton15 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton15.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text563]!);
        repeatButton15.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        repeatButton15.SetValue(ButtonBase.CommandProperty, ScrollBar.LineLeftCommand);
        repeatButton15.SetValue(ScrollChrome.ScrollGlyphProperty, ScrollGlyph.LeftArrow);
        grid11.AppendChild(repeatButton15);
        var track16 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track16.SetValue(Grid.ColumnProperty, 1);
        track16.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        var repeatButton17 = new FrameworkElementFactory(typeof(RepeatButton));
        Create349(repeatButton17);
        var repeatButton18 = new FrameworkElementFactory(typeof(RepeatButton));
        Create350(repeatButton18);
        var thumb19 = new FrameworkElementFactory(typeof(Thumb));
        Create351(thumb19);
        track16.AppendChild(repeatButton17);
        track16.AppendChild(repeatButton18);
        track16.AppendChild(thumb19);
        grid11.AppendChild(track16);
        Create352(grid11);
        var controlTemplate10 = new ControlTemplate(typeof(ScrollBar)) { VisualTree = grid11 };
        Create353(controlTemplate10);
        trigger9.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate10));
        style1.Triggers.Add(trigger9);
    }

    /// <summary>Adds more to an object of an earlier method (line 5690 of the XAML).</summary>
    /// <param name="repeatButton17">The object to add to.</param>
    private void Create349(FrameworkElementFactory repeatButton17)
    {
        repeatButton17.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text565]!);
        repeatButton17.SetValue(ButtonBase.CommandProperty, ScrollBar.PageLeftCommand);
    }

    /// <summary>Adds more to an object of an earlier method (line 5694 of the XAML).</summary>
    /// <param name="repeatButton18">The object to add to.</param>
    private void Create350(FrameworkElementFactory repeatButton18)
    {
        repeatButton18.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text565]!);
        repeatButton18.SetValue(ButtonBase.CommandProperty, ScrollBar.PageRightCommand);
    }

    /// <summary>Adds more to an object of an earlier method (line 5698 of the XAML).</summary>
    /// <param name="thumb19">The object to add to.</param>
    private void Create351(FrameworkElementFactory thumb19)
    {
        thumb19.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text564]!);
        thumb19.SetValue(ScrollChrome.ScrollGlyphProperty, ScrollGlyph.HorizontalGripper);
    }

    /// <summary>Adds more to an object of an earlier method (line 5702 of the XAML).</summary>
    /// <param name="grid11">The object to add to.</param>
    private void Create352(FrameworkElementFactory grid11)
    {
        var repeatButton20 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton20.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text563]!);
        repeatButton20.SetValue(Grid.ColumnProperty, Int2);
        repeatButton20.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        repeatButton20.SetValue(ButtonBase.CommandProperty, ScrollBar.LineRightCommand);
        repeatButton20.SetValue(ScrollChrome.ScrollGlyphProperty, ScrollGlyph.RightArrow);
        grid11.AppendChild(repeatButton20);
    }

    /// <summary>Adds more to an object of an earlier method (line 5709 of the XAML).</summary>
    /// <param name="controlTemplate10">The object to add to.</param>
    private void Create353(ControlTemplate controlTemplate10)
    {
        var trigger20 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger20.Setters.Add(new Setter(Panel.BackgroundProperty, (Brush)_resources[Text557]!, TextBg));
        controlTemplate10.Triggers.Add(trigger20);
    }

    /// <summary>Creates top level resource 196 of the dictionary (line 5985 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create380()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double22));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double11));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextGray)));
        var canvas3 = new FrameworkElementFactory(typeof(Canvas));
        canvas3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var translateTransform4 = new TranslateTransform { X = Double5_5, Y = Double11 };
        ThemeBuildSupport.Freeze(translateTransform4);
        canvas3.SetValue(UIElement.RenderTransformProperty, translateTransform4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextBackground);
        path5.SetValue(Shape.FillProperty, (Brush)_resources[Text583]!);
        path5.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text577]!);
        canvas3.AppendChild(path5);
        var path6 = new FrameworkElementFactory(typeof(ShapePath), TextInnerBorder);
        path6.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite));
        path6.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text579]!);
        canvas3.AppendChild(path6);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextOuterBorder);
        path7.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFF929292));
        path7.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text577]!);
        canvas3.AppendChild(path7);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = canvas3 };
        var trigger8 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger8.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text589]!, TextBackground));
        trigger8.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text596]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger8);
        Create381(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6025 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create381(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = Control.ForegroundProperty, Value = ThemeBuildSupport.BrushOf(TextBlue) };
        trigger9.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text589]!, TextBackground));
        trigger9.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text596]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text598]!, TextBackground));
        trigger10.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text605]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFF4F4F4), TextBackground));
        trigger11.Setters.Add(new Setter(Shape.StrokeProperty, null, TextInnerBorder));
        trigger11.Setters.Add(new Setter(ShapePath.DataProperty, (Geometry)_resources[Text581]!, TextOuterBorder));
        trigger11.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFFAEB1AF), TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 197 of the dictionary (line 6064 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create382()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double18));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double10));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextGray)));
        var canvas3 = new FrameworkElementFactory(typeof(Canvas));
        canvas3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rotateTransform5 = new RotateTransform { Angle = Double180 };
        ThemeBuildSupport.Freeze(rotateTransform5);
        var translateTransform6 = new TranslateTransform { X = Double5, Y = Double9 };
        ThemeBuildSupport.Freeze(translateTransform6);
        var transformGroup4 = new TransformGroup();
        transformGroup4.Children.Add(rotateTransform5);
        transformGroup4.Children.Add(translateTransform6);
        ThemeBuildSupport.Freeze(transformGroup4);
        canvas3.SetValue(UIElement.RenderTransformProperty, transformGroup4);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextBackground);
        path7.SetValue(Shape.FillProperty, (Brush)_resources[Text586]!);
        path7.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text569]!);
        canvas3.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextInnerBorder);
        path8.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite));
        path8.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path8.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text571]!);
        canvas3.AppendChild(path8);
        var path9 = new FrameworkElementFactory(typeof(ShapePath), TextOuterBorder);
        path9.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFF929292));
        Create383(path9);
        canvas3.AppendChild(path9);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = canvas3 };
        Create384(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6098 of the XAML).</summary>
    /// <param name="path9">The object to add to.</param>
    private void Create383(FrameworkElementFactory path9)
    {
        path9.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path9.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text569]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 6104 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create384(ControlTemplate controlTemplate2)
    {
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text593]!, TextBackground));
        trigger10.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text596]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Control.ForegroundProperty, Value = ThemeBuildSupport.BrushOf(TextBlue) };
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text593]!, TextBackground));
        trigger11.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text596]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text602]!, TextBackground));
        trigger12.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text605]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFF4F4F4), TextBackground));
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, null, TextInnerBorder));
        trigger13.Setters.Add(new Setter(ShapePath.DataProperty, (Geometry)_resources[Text581]!, TextOuterBorder));
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFFAEB1AF), TextOuterBorder));
        trigger13.Setters.Add(new Setter(ShapePath.DataProperty, (Geometry)_resources[Text575]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger13);
    }

    /// <summary>Creates top level resource 198 of the dictionary (line 6155 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create385()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double18));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double10));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextGray)));
        var canvas3 = new FrameworkElementFactory(typeof(Canvas));
        canvas3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var translateTransform4 = new TranslateTransform { X = Double5, Y = Double9 };
        ThemeBuildSupport.Freeze(translateTransform4);
        canvas3.SetValue(UIElement.RenderTransformProperty, translateTransform4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextBackground);
        path5.SetValue(Shape.FillProperty, (Brush)_resources[Text583]!);
        path5.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text569]!);
        canvas3.AppendChild(path5);
        var path6 = new FrameworkElementFactory(typeof(ShapePath), TextInnerBorder);
        path6.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite));
        path6.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path6.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text571]!);
        canvas3.AppendChild(path6);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextOuterBorder);
        path7.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFF929292));
        path7.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path7.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text569]!);
        canvas3.AppendChild(path7);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = canvas3 };
        var trigger8 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger8.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text589]!, TextBackground));
        Create386(trigger8);
        controlTemplate2.Triggers.Add(trigger8);
        Create387(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6193 of the XAML).</summary>
    /// <param name="trigger8">The object to add to.</param>
    private void Create386(Trigger trigger8)
    {
        trigger8.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text596]!, TextOuterBorder));
    }

    /// <summary>Adds more to an object of an earlier method (line 6197 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create387(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = Control.ForegroundProperty, Value = ThemeBuildSupport.BrushOf(TextBlue) };
        trigger9.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text589]!, TextBackground));
        trigger9.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text596]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text598]!, TextBackground));
        trigger10.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text605]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFF4F4F4), TextBackground));
        trigger11.Setters.Add(new Setter(Shape.StrokeProperty, null, TextInnerBorder));
        trigger11.Setters.Add(new Setter(ShapePath.DataProperty, (Geometry)_resources[Text581]!, TextOuterBorder));
        trigger11.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFFAEB1AF), TextOuterBorder));
        trigger11.Setters.Add(new Setter(ShapePath.DataProperty, (Geometry)_resources[Text575]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 200 of the dictionary (line 6258 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create389()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double11));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double22));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextGray)));
        var canvas3 = new FrameworkElementFactory(typeof(Canvas));
        canvas3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rotateTransform5 = new RotateTransform { Angle = Double90 };
        ThemeBuildSupport.Freeze(rotateTransform5);
        var translateTransform6 = new TranslateTransform { X = Double11, Y = Double5_5 };
        ThemeBuildSupport.Freeze(translateTransform6);
        var transformGroup4 = new TransformGroup();
        transformGroup4.Children.Add(rotateTransform5);
        transformGroup4.Children.Add(translateTransform6);
        ThemeBuildSupport.Freeze(transformGroup4);
        canvas3.SetValue(UIElement.RenderTransformProperty, transformGroup4);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextBackground);
        path7.SetValue(Shape.FillProperty, (Brush)_resources[Text587]!);
        path7.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text577]!);
        canvas3.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextInnerBorder);
        path8.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite));
        path8.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path8.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text579]!);
        canvas3.AppendChild(path8);
        var path9 = new FrameworkElementFactory(typeof(ShapePath), TextOuterBorder);
        path9.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFF929292));
        Create390(path9);
        canvas3.AppendChild(path9);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = canvas3 };
        Create391(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6292 of the XAML).</summary>
    /// <param name="path9">The object to add to.</param>
    private void Create390(FrameworkElementFactory path9)
    {
        path9.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path9.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text577]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 6298 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create391(ControlTemplate controlTemplate2)
    {
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text594]!, TextBackground));
        trigger10.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text596]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Control.ForegroundProperty, Value = ThemeBuildSupport.BrushOf(TextBlue) };
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text594]!, TextBackground));
        trigger11.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text596]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text603]!, TextBackground));
        trigger12.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text605]!, TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFF4F4F4), TextBackground));
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, null, TextInnerBorder));
        trigger13.Setters.Add(new Setter(ShapePath.DataProperty, (Geometry)_resources[Text581]!, TextOuterBorder));
        trigger13.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFFAEB1AF), TextOuterBorder));
        controlTemplate2.Triggers.Add(trigger13);
    }
}
