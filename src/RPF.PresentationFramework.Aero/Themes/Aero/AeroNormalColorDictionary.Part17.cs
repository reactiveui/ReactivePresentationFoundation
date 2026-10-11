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

/// <summary>Part 17 of the theme dictionary themes/aero.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class AeroNormalColorDictionary
{
    /// <summary>Creates top level resource 244 of the dictionary (line 8079 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create472()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0000)));
        style1.Setters.Add(new Setter(UIElement.IsEnabledProperty, false));
        style1.Setters.Add(new Setter(ButtonBase.CommandProperty, NavigationCommands.BrowseBack));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextR1);
        rectangle4.SetValue(DockPanel.DockProperty, Dock.Right);
        rectangle4.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle4.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle4.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        dockPanel3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextB1);
        rectangle5.SetValue(DockPanel.DockProperty, Dock.Bottom);
        rectangle5.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle5.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle5.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        dockPanel3.AppendChild(rectangle5);
        var rectangle6 = new FrameworkElementFactory(typeof(Rectangle), TextL1);
        rectangle6.SetValue(DockPanel.DockProperty, Dock.Left);
        rectangle6.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle6.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle6.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
        dockPanel3.AppendChild(rectangle6);
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), TextT1);
        rectangle7.SetValue(DockPanel.DockProperty, Dock.Top);
        rectangle7.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle7.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        Create473(rectangle7);
        dockPanel3.AppendChild(rectangle7);
        Create474(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = dockPanel3 };
        Create479(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8119 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private void Create474(FrameworkElementFactory dockPanel3)
    {
        var grid8 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid8.AppendChild(columnDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid8.AppendChild(columnDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid8.AppendChild(rowDefinition11);
        var viewbox12 = new FrameworkElementFactory(typeof(Viewbox));
        viewbox12.SetValue(Grid.ColumnProperty, 0);
        viewbox12.SetValue(Grid.RowProperty, 0);
        var grid13 = new FrameworkElementFactory(typeof(Grid));
        grid13.SetValue(FrameworkElement.WidthProperty, Double50);
        grid13.SetValue(FrameworkElement.HeightProperty, Double50);
        grid13.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("15,0,0,0"));
        var ellipse14 = new FrameworkElementFactory(typeof(Ellipse), TextEllipseBackground);
        ellipse14.SetValue(UIElement.OpacityProperty, 1.0);
        ellipse14.SetValue(Shape.StrokeThicknessProperty, Double2);
        var gradientStop16 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#B3E2A2"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop16);
        var gradientStop17 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text25B40E), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop17);
        var linearGradientBrush15 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush15.GradientStops.Add(gradientStop16);
        linearGradientBrush15.GradientStops.Add(gradientStop17);
        ThemeBuildSupport.Freeze(linearGradientBrush15);
        ellipse14.SetValue(Shape.FillProperty, linearGradientBrush15);
        Create475(ellipse14);
        grid13.AppendChild(ellipse14);
        Create476(grid13);
        viewbox12.AppendChild(grid13);
        grid8.AppendChild(viewbox12);
        Create477(grid8);
        dockPanel3.AppendChild(grid8);
    }

    /// <summary>Adds more to an object of an earlier method (line 8198 of the XAML).</summary>
    /// <param name="grid8">The object to add to.</param>
    private void Create477(FrameworkElementFactory grid8)
    {
        var dockPanel18 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel18.SetValue(Grid.ColumnProperty, 1);
        dockPanel18.SetValue(Grid.RowProperty, 0);
        var rectangle19 = new FrameworkElementFactory(typeof(Rectangle), TextR2);
        rectangle19.SetValue(DockPanel.DockProperty, Dock.Right);
        rectangle19.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle19.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle19.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        dockPanel18.AppendChild(rectangle19);
        var rectangle20 = new FrameworkElementFactory(typeof(Rectangle), TextB2);
        rectangle20.SetValue(DockPanel.DockProperty, Dock.Bottom);
        rectangle20.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle20.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle20.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        dockPanel18.AppendChild(rectangle20);
        var rectangle21 = new FrameworkElementFactory(typeof(Rectangle), TextL2);
        rectangle21.SetValue(DockPanel.DockProperty, Dock.Left);
        rectangle21.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle21.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle21.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
        dockPanel18.AppendChild(rectangle21);
        var rectangle22 = new FrameworkElementFactory(typeof(Rectangle), TextT2);
        rectangle22.SetValue(DockPanel.DockProperty, Dock.Top);
        rectangle22.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle22.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle22.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
        dockPanel18.AppendChild(rectangle22);
        var grid23 = new FrameworkElementFactory(typeof(Grid));
        Create478(grid23);
        dockPanel18.AppendChild(grid23);
        grid8.AppendChild(dockPanel18);
    }

    /// <summary>Adds more to an object of an earlier method (line 8224 of the XAML).</summary>
    /// <param name="grid23">The object to add to.</param>
    private void Create478(FrameworkElementFactory grid23)
    {
        grid23.SetValue(FrameworkElement.WidthProperty, Double10);
        var menu24 = new FrameworkElementFactory(typeof(Menu));
        menu24.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text715]!);
        var menuItem25 = new FrameworkElementFactory(typeof(MenuItem), TextNavWinMenu);
        menuItem25.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text712]!);
        menuItem25.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text711]!);
        menuItem25.SetBinding(
            ItemsControl.ItemsSourceProperty,
            new Binding
            {
                Path = new(NavigationWindow.BackStackProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) },
                Mode = BindingMode.OneTime,
                Converter = (IValueConverter)_resources[Text710]!
            });
        menuItem25.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text03, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        menu24.AppendChild(menuItem25);
        grid23.AppendChild(menu24);
    }

    /// <summary>Creates top level resource 245 of the dictionary (line 8356 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create481()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0000)));
        style1.Setters.Add(new Setter(UIElement.IsEnabledProperty, false));
        style1.Setters.Add(new Setter(ButtonBase.CommandProperty, NavigationCommands.BrowseForward));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextR1);
        rectangle4.SetValue(DockPanel.DockProperty, Dock.Right);
        rectangle4.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle4.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle4.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        dockPanel3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextB1);
        rectangle5.SetValue(DockPanel.DockProperty, Dock.Bottom);
        rectangle5.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle5.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle5.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        dockPanel3.AppendChild(rectangle5);
        var rectangle6 = new FrameworkElementFactory(typeof(Rectangle), TextL1);
        rectangle6.SetValue(DockPanel.DockProperty, Dock.Left);
        rectangle6.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle6.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle6.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
        dockPanel3.AppendChild(rectangle6);
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), TextT1);
        rectangle7.SetValue(DockPanel.DockProperty, Dock.Top);
        rectangle7.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle7.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        Create473(rectangle7);
        dockPanel3.AppendChild(rectangle7);
        Create483(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = dockPanel3 };
        Create479(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8396 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private void Create483(FrameworkElementFactory dockPanel3)
    {
        var grid8 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid8.AppendChild(columnDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid8.AppendChild(columnDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid8.AppendChild(rowDefinition11);
        var viewbox12 = new FrameworkElementFactory(typeof(Viewbox));
        viewbox12.SetValue(Grid.ColumnProperty, 0);
        viewbox12.SetValue(Grid.RowProperty, 0);
        var grid13 = new FrameworkElementFactory(typeof(Grid));
        grid13.SetValue(FrameworkElement.WidthProperty, Double50);
        grid13.SetValue(FrameworkElement.HeightProperty, Double50);
        grid13.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("15,0,0,0"));
        var ellipse14 = new FrameworkElementFactory(typeof(Ellipse), TextEllipseBackground);
        ellipse14.SetValue(UIElement.OpacityProperty, 1.0);
        ellipse14.SetValue(Shape.StrokeThicknessProperty, Double2);
        var gradientStop16 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#B3E2A2"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop16);
        var gradientStop17 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text25B40E), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop17);
        var linearGradientBrush15 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush15.GradientStops.Add(gradientStop16);
        linearGradientBrush15.GradientStops.Add(gradientStop17);
        ThemeBuildSupport.Freeze(linearGradientBrush15);
        ellipse14.SetValue(Shape.FillProperty, linearGradientBrush15);
        Create475(ellipse14);
        grid13.AppendChild(ellipse14);
        Create485(grid13);
        viewbox12.AppendChild(grid13);
        grid8.AppendChild(viewbox12);
        Create486(grid8);
        dockPanel3.AppendChild(grid8);
    }

    /// <summary>Adds more to an object of an earlier method (line 8475 of the XAML).</summary>
    /// <param name="grid8">The object to add to.</param>
    private void Create486(FrameworkElementFactory grid8)
    {
        var dockPanel18 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel18.SetValue(Grid.ColumnProperty, 1);
        dockPanel18.SetValue(Grid.RowProperty, 0);
        var rectangle19 = new FrameworkElementFactory(typeof(Rectangle), TextR2);
        rectangle19.SetValue(DockPanel.DockProperty, Dock.Right);
        rectangle19.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle19.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle19.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        dockPanel18.AppendChild(rectangle19);
        var rectangle20 = new FrameworkElementFactory(typeof(Rectangle), TextB2);
        rectangle20.SetValue(DockPanel.DockProperty, Dock.Bottom);
        rectangle20.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle20.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle20.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        dockPanel18.AppendChild(rectangle20);
        var rectangle21 = new FrameworkElementFactory(typeof(Rectangle), TextL2);
        rectangle21.SetValue(DockPanel.DockProperty, Dock.Left);
        rectangle21.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle21.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle21.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
        dockPanel18.AppendChild(rectangle21);
        var rectangle22 = new FrameworkElementFactory(typeof(Rectangle), TextT2);
        rectangle22.SetValue(DockPanel.DockProperty, Dock.Top);
        rectangle22.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle22.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle22.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
        dockPanel18.AppendChild(rectangle22);
        var grid23 = new FrameworkElementFactory(typeof(Grid));
        Create487(grid23);
        dockPanel18.AppendChild(grid23);
        grid8.AppendChild(dockPanel18);
    }

    /// <summary>Adds more to an object of an earlier method (line 8501 of the XAML).</summary>
    /// <param name="grid23">The object to add to.</param>
    private void Create487(FrameworkElementFactory grid23)
    {
        grid23.SetValue(FrameworkElement.WidthProperty, Double10);
        var menu24 = new FrameworkElementFactory(typeof(Menu));
        menu24.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text715]!);
        var menuItem25 = new FrameworkElementFactory(typeof(MenuItem), TextNavWinMenu);
        menuItem25.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text712]!);
        menuItem25.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text711]!);
        menuItem25.SetBinding(
            ItemsControl.ItemsSourceProperty,
            new Binding
            {
                Path = new(NavigationWindow.ForwardStackProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) },
                Mode = BindingMode.OneTime,
                Converter = (IValueConverter)_resources[Text710]!
            });
        menuItem25.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text03, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        menu24.AppendChild(menuItem25);
        grid23.AppendChild(menu24);
    }

    /// <summary>Creates top level resource 247 of the dictionary (line 8642 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create491()
    {
        var style1 = new Style(typeof(NavigationWindow));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text739]!));
        return style1;
    }

    /// <summary>Creates top level resource 248 of the dictionary (line 8651 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create492()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(FrameworkElement.FlowDirectionProperty, PlatformCulture.FlowDirection);
        grid4.SetValue(DockPanel.DockProperty, Dock.Top);
        grid4.SetValue(FrameworkElement.HeightProperty, Double30);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf("silver"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite2), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var linearGradientBrush5 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text102) };
        linearGradientBrush5.GradientStops.Add(gradientStop6);
        linearGradientBrush5.GradientStops.Add(gradientStop7);
        ThemeBuildSupport.Freeze(linearGradientBrush5);
        grid4.SetValue(Panel.BackgroundProperty, linearGradientBrush5);
        var dockPanel8 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel8.SetValue(DockPanel.LastChildFillProperty, false);
        var button9 = new FrameworkElementFactory(typeof(Button));
        button9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text717]!);
        button9.SetValue(DockPanel.DockProperty, Dock.Left);
        button9.SetValue(FrameworkElement.WidthProperty, Double40);
        button9.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(NavigationWindow.CanGoBackProperty));
        dockPanel8.AppendChild(button9);
        var button10 = new FrameworkElementFactory(typeof(Button));
        button10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text736]!);
        Create493(button10);
        dockPanel8.AppendChild(button10);
        grid4.AppendChild(dockPanel8);
        dockPanel3.AppendChild(grid4);
        Create494(dockPanel3);
        border2.AppendChild(dockPanel3);
        return new(typeof(NavigationWindow)) { VisualTree = border2 };
    }

    /// <summary>Creates top level resource 249 of the dictionary (line 8693 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create495()
    {
        var style1 = new Style(typeof(NavigationWindow));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text740]!));
        var trigger2 = new Trigger { Property = NavigationWindow.ShowsNavigationUIProperty, Value = false };
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text739]!));
        style1.Triggers.Add(trigger2);
        return style1;
    }

    /// <summary>Creates top level resource 253 of the dictionary (line 8787 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create500()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Press));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        var buttonChrome3 = new FrameworkElementFactory(typeof(ButtonChrome), TextChrome);
        buttonChrome3.SetValue(ButtonChrome.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        buttonChrome3.SetValue(ButtonChrome.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        buttonChrome3.SetValue(ButtonChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        buttonChrome3.SetValue(ButtonChrome.RenderPressedProperty, new TemplateBindingExtension(ButtonBase.IsPressedProperty));
        buttonChrome3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetResourceReference(FrameworkElement.WidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        grid4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,1,0,0"));
        path5.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextBlack));
        path5.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text745]!);
        path5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        grid4.AppendChild(path5);
        buttonChrome3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = buttonChrome3 };
        var trigger6 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger6.Setters.Add(new Setter(ButtonChrome.RenderPressedProperty, true, TextChrome));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        Create501(trigger7);
        controlTemplate2.Triggers.Add(trigger7);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 254 of the dictionary (line 8838 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create502()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Press));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        var buttonChrome3 = new FrameworkElementFactory(typeof(ButtonChrome), TextChrome);
        buttonChrome3.SetResourceReference(FrameworkElement.WidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        buttonChrome3.SetValue(ButtonChrome.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        buttonChrome3.SetValue(ButtonChrome.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        buttonChrome3.SetValue(ButtonChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        buttonChrome3.SetValue(ButtonChrome.RenderPressedProperty, new TemplateBindingExtension(ButtonBase.IsPressedProperty));
        buttonChrome3.SetValue(ButtonChrome.RoundCornersProperty, false);
        buttonChrome3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var path4 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text01002));
        path4.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextBlack));
        path4.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text745]!);
        path4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        buttonChrome3.AppendChild(path4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = buttonChrome3 };
        var trigger5 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger5.Setters.Add(new Setter(ButtonChrome.RenderPressedProperty, true, TextChrome));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#AFAFAF"), TextArrow));
        controlTemplate2.Triggers.Add(trigger6);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 255 of the dictionary (line 8888 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create503()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid), "Placement");
        grid2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition3 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition3.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid2.AppendChild(columnDefinition3);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid2.AppendChild(columnDefinition4);
        var popup5 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup5.SetValue(Grid.ColumnSpanProperty, Int2);
        popup5.SetValue(Popup.AllowsTransparencyProperty, true);
        popup5.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup5.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        var systemDropShadowChrome6 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome6.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        systemDropShadowChrome6.SetBinding(FrameworkElement.MinWidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = "Placement" });
        systemDropShadowChrome6.SetValue(FrameworkElement.MaxHeightProperty, new TemplateBindingExtension(ComboBox.MaxDropDownHeightProperty));
        var border7 = new FrameworkElementFactory(typeof(Border), TextDropDownBorder);
        border7.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border7.SetResourceReference(Border.BorderBrushProperty, SystemColors.WindowFrameBrushKey);
        border7.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
        var scrollViewer8 = new FrameworkElementFactory(typeof(ScrollViewer), TextDropDownScrollViewer);
        var grid9 = new FrameworkElementFactory(typeof(Grid));
        grid9.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas10 = new FrameworkElementFactory(typeof(Canvas));
        canvas10.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas10.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        Create504(canvas10);
        grid9.AppendChild(canvas10);
        Create505(grid9);
        scrollViewer8.AppendChild(grid9);
        border7.AppendChild(scrollViewer8);
        systemDropShadowChrome6.AppendChild(border7);
        popup5.AppendChild(systemDropShadowChrome6);
        grid2.AppendChild(popup5);
        Create506(grid2);
        var controlTemplate1 = new ControlTemplate(typeof(ComboBox)) { VisualTree = grid2 };
        Create507(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8928 of the XAML).</summary>
    /// <param name="grid2">The object to add to.</param>
    private void Create506(FrameworkElementFactory grid2)
    {
        var listBoxChrome11 = new FrameworkElementFactory(typeof(ListBoxChrome), TextBorder);
        listBoxChrome11.SetValue(Grid.ColumnSpanProperty, Int2);
        listBoxChrome11.SetValue(ListBoxChrome.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        listBoxChrome11.SetValue(ListBoxChrome.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        listBoxChrome11.SetValue(ListBoxChrome.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        listBoxChrome11.SetValue(ListBoxChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        listBoxChrome11.SetValue(ListBoxChrome.RenderFocusedProperty, new TemplateBindingExtension(UIElement.IsKeyboardFocusWithinProperty));
        grid2.AppendChild(listBoxChrome11);
        var textBox12 = new FrameworkElementFactory(typeof(TextBox), TextPART_EditableTextBox);
        textBox12.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        textBox12.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text744]!);
        textBox12.SetBinding(TextBoxBase.IsReadOnlyProperty, new Binding { Path = new(ComboBox.IsReadOnlyProperty), RelativeSource = RelativeSource.TemplatedParent });
        textBox12.SetValue(Control.HorizontalContentAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        textBox12.SetValue(Control.VerticalContentAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        grid2.AppendChild(textBox12);
        var toggleButton13 = new FrameworkElementFactory(typeof(ToggleButton));
        toggleButton13.SetValue(Grid.ColumnProperty, 1);
        toggleButton13.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text750]!);
        toggleButton13.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(ComboBox.IsDropDownOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        grid2.AppendChild(toggleButton13);
    }

    /// <summary>Creates top level resource 256 of the dictionary (line 9002 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create508()
    {
        var style1 = new Style(typeof(ComboBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text742]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text3]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text10]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("4,3")));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid), "MainGrid");
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetResourceReference(ColumnDefinition.MinWidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text02));
        grid3.AppendChild(columnDefinition5);
        var popup6 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup6.SetValue(Popup.AllowsTransparencyProperty, true);
        popup6.SetValue(Grid.ColumnSpanProperty, Int2);
        popup6.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        popup6.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        var systemDropShadowChrome7 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        Create509(systemDropShadowChrome7);
        popup6.AppendChild(systemDropShadowChrome7);
        grid3.AppendChild(popup6);
        Create510(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ComboBox)) { VisualTree = grid3 };
        Create511(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create512(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 9067 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create510(FrameworkElementFactory grid3)
    {
        var toggleButton8 = new FrameworkElementFactory(typeof(ToggleButton));
        toggleButton8.SetValue(Grid.ColumnSpanProperty, Int2);
        toggleButton8.SetValue(Control.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        toggleButton8.SetValue(Control.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        toggleButton8.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text747]!);
        toggleButton8.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(ComboBox.IsDropDownOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        grid3.AppendChild(toggleButton8);
        var contentPresenter9 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter9.SetValue(UIElement.IsHitTestVisibleProperty, false);
        contentPresenter9.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter9.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemProperty));
        contentPresenter9.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemTemplateProperty));
        contentPresenter9.SetValue(ContentPresenter.ContentTemplateSelectorProperty, new TemplateBindingExtension(ItemsControl.ItemTemplateSelectorProperty));
        contentPresenter9.SetValue(ContentPresenter.ContentStringFormatProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemStringFormatProperty));
        contentPresenter9.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter9.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter9.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid3.AppendChild(contentPresenter9);
    }

    /// <summary>Adds more to an object of an earlier method (line 9129 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create512(Style style1)
    {
        var trigger8 = new Trigger { Property = ComboBox.IsEditableProperty, Value = true };
        trigger8.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text675]!));
        trigger8.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        trigger8.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        trigger8.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text32)));
        trigger8.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text751]!));
        style1.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 257 of the dictionary (line 9150 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create513()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, (Brush)_resources[Text463]!);
        grid4.SetValue(DockPanel.DockProperty, Dock.Top);
        grid4.SetValue(FrameworkElement.HeightProperty, Double22);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("16"));
        grid4.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid4.AppendChild(columnDefinition8);
        var menu9 = new FrameworkElementFactory(typeof(Menu), TextNavMenu);
        menu9.SetValue(Grid.ColumnSpanProperty, Int3);
        menu9.SetValue(FrameworkElement.HeightProperty, Double16);
        menu9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1000));
        menu9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        menu9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text483]!);
        Create514(menu9);
        grid4.AppendChild(menu9);
        Create515(grid4);
        dockPanel3.AppendChild(grid4);
        Create518(dockPanel3);
        border2.AppendChild(dockPanel3);
        var controlTemplate1 = new ControlTemplate(typeof(Frame)) { VisualTree = border2 };
        Create519(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 9175 of the XAML).</summary>
    /// <param name="menu9">The object to add to.</param>
    private void Create514(FrameworkElementFactory menu9)
    {
        var menuItem10 = new FrameworkElementFactory(typeof(MenuItem));
        menuItem10.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("0,2,4,0"));
        menuItem10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text476]!);
        menuItem10.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text468]!);
        menuItem10.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text03, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        var binding12 = new Binding { Path = new(Frame.BackStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding13 = new Binding { Path = new(Frame.ForwardStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding11 = new MultiBinding { Converter = (IMultiValueConverter)_resources[Text419]! };
        multiBinding11.Bindings.Add(binding12);
        multiBinding11.Bindings.Add(binding13);
        menuItem10.SetBinding(ItemsControl.ItemsSourceProperty, multiBinding11);
        menu9.AppendChild(menuItem10);
    }

    /// <summary>Adds more to an object of an earlier method (line 9192 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create515(FrameworkElementFactory grid4)
    {
        var path10 = new FrameworkElementFactory(typeof(ShapePath));
        path10.SetValue(Grid.ColumnProperty, 0);
        path10.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        path10.SetValue(UIElement.IsHitTestVisibleProperty, false);
        path10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2000));
        path10.SetValue(Grid.ColumnSpanProperty, Int3);
        path10.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        path10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path10.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM22576721035Q271937314242103));
        var gradientStop12 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#A0C2CCE7"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop12);
        var gradientStop13 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text60FFFFFF), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop13);
        var linearGradientBrush11 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush11.GradientStops.Add(gradientStop12);
        linearGradientBrush11.GradientStops.Add(gradientStop13);
        ThemeBuildSupport.Freeze(linearGradientBrush11);
        path10.SetValue(Shape.FillProperty, linearGradientBrush11);
        var gradientStop15 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFB7C2E3"), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop15);
        var gradientStop16 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextA0FFFFFF), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop16);
        var linearGradientBrush14 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush14.GradientStops.Add(gradientStop15);
        linearGradientBrush14.GradientStops.Add(gradientStop16);
        ThemeBuildSupport.Freeze(linearGradientBrush14);
        path10.SetValue(Shape.StrokeProperty, linearGradientBrush14);
        Create516(path10);
        grid4.AppendChild(path10);
        Create517(grid4);
    }

    /// <summary>Adds more to an object of an earlier method (line 9229 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create517(FrameworkElementFactory grid4)
    {
        var button17 = new FrameworkElementFactory(typeof(Button));
        button17.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text484]!);
        button17.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,0,1,0"));
        button17.SetValue(Grid.ColumnProperty, 0);
        var scaleTransform18 = new ScaleTransform { ScaleX = Double0_667, ScaleY = Double0_667 };
        ThemeBuildSupport.Freeze(scaleTransform18);
        button17.SetValue(FrameworkElement.LayoutTransformProperty, scaleTransform18);
        grid4.AppendChild(button17);
        var button19 = new FrameworkElementFactory(typeof(Button));
        button19.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text489]!);
        button19.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1000));
        button19.SetValue(Grid.ColumnProperty, 1);
        var scaleTransform20 = new ScaleTransform { ScaleX = Double0_667, ScaleY = Double0_667 };
        ThemeBuildSupport.Freeze(scaleTransform20);
        button19.SetValue(FrameworkElement.LayoutTransformProperty, scaleTransform20);
        grid4.AppendChild(button19);
    }

    /// <summary>Creates top level resource 258 of the dictionary (line 9264 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create520()
    {
        var style1 = new Style(typeof(Frame));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_FrameCP");
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(Frame)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        var trigger5 = new Trigger { Property = Frame.NavigationUIVisibilityProperty, Value = NavigationUIVisibility.Visible };
        trigger5.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text758]!));
        style1.Triggers.Add(trigger5);
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = Frame.JournalOwnershipProperty, Value = JournalOwnership.OwnsJournal });
        multiTrigger6.Conditions.Add(new Condition { Property = Frame.NavigationUIVisibilityProperty, Value = NavigationUIVisibility.Automatic });
        multiTrigger6.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text758]!));
        style1.Triggers.Add(multiTrigger6);
        return style1;
    }

    /// <summary>Creates top level resource 280 of the dictionary (line 9411 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create542()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text769]!));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 1.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 1.0));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,2,2")));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 281 of the dictionary (line 9432 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create543()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text773]!, TextBd));
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text771]!, TextBd));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text773]!, TextBd));
        Create544(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        Create545(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 9480 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private void Create544(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text771]!, TextBd));
    }

    /// <summary>Adds more to an object of an earlier method (line 9484 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create545(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text778]!, TextBd));
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text777]!, TextBd));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger8.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 282 of the dictionary (line 9503 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create546()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger5.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text773]!));
        trigger5.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text775]!));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger6.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text773]!));
        Create547(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        Create548(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 9547 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private void Create547(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text771]!));
    }

    /// <summary>Adds more to an object of an earlier method (line 9550 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create548(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text773]!));
        trigger7.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text771]!));
        controlTemplate2.Triggers.Add(trigger7);
        var multiTrigger8 = new MultiTrigger();
        multiTrigger8.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger8.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger8.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text778]!));
        multiTrigger8.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text777]!));
        controlTemplate2.Triggers.Add(multiTrigger8);
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = UIElement.IsKeyboardFocusedProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger9.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text778]!));
        multiTrigger9.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text777]!));
        controlTemplate2.Triggers.Add(multiTrigger9);
        var trigger10 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text778]!));
        trigger10.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text777]!));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 283 of the dictionary (line 9598 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create549()
    {
        return new(typeof(CheckBox), (Style)_resources[ToolBar.ToggleButtonStyleKey]!);
    }

    /// <summary>Creates top level resource 284 of the dictionary (line 9601 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create550()
    {
        return new(typeof(RadioButton), (Style)_resources[ToolBar.ToggleButtonStyleKey]!);
    }

    /// <summary>Creates top level resource 285 of the dictionary (line 9606 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create551()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, double.NaN));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Press));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition5.SetValue(DefinitionBase.SharedSizeGroupProperty, "ComboBoxButton");
        grid3.AppendChild(columnDefinition5);
        var border6 = new FrameworkElementFactory(typeof(Border), TextChrome);
        border6.SetValue(Grid.ColumnProperty, 1);
        border6.SetValue(FrameworkElement.WidthProperty, Double13);
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border6.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border6.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextArrowDownPath);
        path7.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 2.5 0 L 8.5 0 L 5.5 3 Z"));
        path7.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("black"));
        path7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border6.AppendChild(path7);
        grid3.AppendChild(border6);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = grid3 };
        Create552(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }
}
