// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Classic/Themes/Classic.xaml.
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

/// <summary>Part 12 of the theme dictionary themes/classic: instance methods that create its resources.</summary>
internal sealed partial class ClassicDictionary
{
    /// <summary>Creates top level resource 3 of the dictionary (line 53 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create3()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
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
        Create4(rectangle7);
        dockPanel3.AppendChild(rectangle7);
        Create5(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = dockPanel3 };
        Create9(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 95 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private void Create5(FrameworkElementFactory dockPanel3)
    {
        var grid8 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid8.AppendChild(columnDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid8.AppendChild(columnDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text9));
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
        Create6(ellipse14);
        grid13.AppendChild(ellipse14);
        Create7(grid13);
        viewbox12.AppendChild(grid13);
        grid8.AppendChild(viewbox12);
        Create8(grid8);
        dockPanel3.AppendChild(grid8);
    }

    /// <summary>Adds more to an object of an earlier method (line 174 of the XAML).</summary>
    /// <param name="grid8">The object to add to.</param>
    private void Create8(FrameworkElementFactory grid8)
    {
        var grid18 = new FrameworkElementFactory(typeof(Grid));
        grid18.SetValue(Grid.ColumnProperty, 1);
        grid18.SetValue(Grid.RowProperty, 0);
        grid18.SetValue(FrameworkElement.WidthProperty, Double10);
        var path19 = new FrameworkElementFactory(typeof(ShapePath));
        path19.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path19.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path19.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path19.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM00L354L70Z));
        grid18.AppendChild(path19);
        var menu20 = new FrameworkElementFactory(typeof(Menu));
        menu20.SetValue(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        menu20.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None);
        menu20.SetValue(Menu.IsMainMenuProperty, false);
        var grid22 = new FrameworkElementFactory(typeof(Grid));
        var itemsPanelTemplate21 = new ItemsPanelTemplate { VisualTree = grid22 };
        menu20.SetValue(ItemsControl.ItemsPanelProperty, itemsPanelTemplate21);
        var menuItem23 = new FrameworkElementFactory(typeof(MenuItem), TextNavWinMenu);
        menuItem23.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text1]!);
        menuItem23.SetBinding(
            ItemsControl.ItemsSourceProperty,
            new Binding
            {
                Path = new(NavigationWindow.BackStackProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) },
                Mode = BindingMode.OneTime,
                Converter = (IValueConverter)_resources[Text0]!
            });
        menu20.AppendChild(menuItem23);
        grid18.AppendChild(menu20);
        grid8.AppendChild(grid18);
    }

    /// <summary>Creates top level resource 4 of the dictionary (line 301 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create11()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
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
        Create4(rectangle7);
        dockPanel3.AppendChild(rectangle7);
        Create13(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = dockPanel3 };
        Create9(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 343 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private void Create13(FrameworkElementFactory dockPanel3)
    {
        var grid8 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid8.AppendChild(columnDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid8.AppendChild(columnDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text9));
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
        Create6(ellipse14);
        grid13.AppendChild(ellipse14);
        Create15(grid13);
        viewbox12.AppendChild(grid13);
        grid8.AppendChild(viewbox12);
        Create16(grid8);
        dockPanel3.AppendChild(grid8);
    }

    /// <summary>Adds more to an object of an earlier method (line 422 of the XAML).</summary>
    /// <param name="grid8">The object to add to.</param>
    private void Create16(FrameworkElementFactory grid8)
    {
        var grid18 = new FrameworkElementFactory(typeof(Grid));
        grid18.SetValue(Grid.ColumnProperty, 1);
        grid18.SetValue(Grid.RowProperty, 0);
        grid18.SetValue(FrameworkElement.WidthProperty, Double10);
        var path19 = new FrameworkElementFactory(typeof(ShapePath));
        path19.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path19.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path19.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path19.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM00L354L70Z));
        grid18.AppendChild(path19);
        var menu20 = new FrameworkElementFactory(typeof(Menu));
        menu20.SetValue(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        menu20.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None);
        menu20.SetValue(Menu.IsMainMenuProperty, false);
        var grid22 = new FrameworkElementFactory(typeof(Grid));
        var itemsPanelTemplate21 = new ItemsPanelTemplate { VisualTree = grid22 };
        menu20.SetValue(ItemsControl.ItemsPanelProperty, itemsPanelTemplate21);
        var menuItem23 = new FrameworkElementFactory(typeof(MenuItem), TextNavWinMenu);
        menuItem23.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text1]!);
        menuItem23.SetBinding(
            ItemsControl.ItemsSourceProperty,
            new Binding
            {
                Path = new(NavigationWindow.ForwardStackProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) },
                Mode = BindingMode.OneTime,
                Converter = (IValueConverter)_resources[Text0]!
            });
        menu20.AppendChild(menuItem23);
        grid18.AppendChild(menu20);
        grid8.AppendChild(grid18);
    }

    /// <summary>Creates top level resource 6 of the dictionary (line 558 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create20()
    {
        var style1 = new Style(typeof(NavigationWindow));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text33]!));
        return style1;
    }

    /// <summary>Creates top level resource 7 of the dictionary (line 567 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create21()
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
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var linearGradientBrush5 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text10) };
        linearGradientBrush5.GradientStops.Add(gradientStop6);
        linearGradientBrush5.GradientStops.Add(gradientStop7);
        ThemeBuildSupport.Freeze(linearGradientBrush5);
        grid4.SetValue(Panel.BackgroundProperty, linearGradientBrush5);
        var dockPanel8 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel8.SetValue(DockPanel.LastChildFillProperty, false);
        var button9 = new FrameworkElementFactory(typeof(Button));
        button9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text3]!);
        button9.SetValue(DockPanel.DockProperty, Dock.Left);
        button9.SetValue(FrameworkElement.WidthProperty, Double40);
        button9.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(NavigationWindow.CanGoBackProperty));
        dockPanel8.AppendChild(button9);
        var button10 = new FrameworkElementFactory(typeof(Button));
        button10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text31]!);
        Create22(button10);
        dockPanel8.AppendChild(button10);
        grid4.AppendChild(dockPanel8);
        dockPanel3.AppendChild(grid4);
        Create23(dockPanel3);
        border2.AppendChild(dockPanel3);
        return new(typeof(NavigationWindow)) { VisualTree = border2 };
    }

    /// <summary>Creates top level resource 8 of the dictionary (line 609 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create24()
    {
        var style1 = new Style(typeof(NavigationWindow));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text35]!));
        var trigger2 = new Trigger { Property = NavigationWindow.ShowsNavigationUIProperty, Value = false };
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text33]!));
        style1.Triggers.Add(trigger2);
        return style1;
    }

    /// <summary>Creates top level resource 10 of the dictionary (line 648 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create26()
    {
        var style1 = new Style(typeof(ButtonBase));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text38]!));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text32)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0011)));
        var classicBorderDecorator3 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextContentContainer);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Raised);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text32));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        classicBorderDecorator3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        classicBorderDecorator3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ButtonBase)) { VisualTree = classicBorderDecorator3 };
        var trigger5 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger5.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.RaisedFocused, TextContentContainer));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = Button.IsDefaultedProperty, Value = true };
        trigger6.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.RaisedFocused, TextContentContainer));
        controlTemplate2.Triggers.Add(trigger6);
        Create27(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 11 of the dictionary (line 742 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create28()
    {
        var style1 = new Style(typeof(ToggleButton), (Style)_resources[Text41]!);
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

    /// <summary>Creates top level resource 12 of the dictionary (line 765 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create29()
    {
        var style1 = new Style(typeof(RepeatButton), (Style)_resources[Text41]!);
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        return style1;
    }

    /// <summary>Creates top level resource 13 of the dictionary (line 772 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create30()
    {
        return new(typeof(Button), (Style)_resources[Text41]!);
    }

    /// <summary>Creates top level resource 24 of the dictionary (line 1341 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create76()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, double.NaN));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, double.NaN));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel3.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        dockPanel3.SetValue(DockPanel.LastChildFillProperty, false);
        dockPanel3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var classicBorderDecorator4 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextBorder);
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.AltRaised);
        classicBorderDecorator4.SetValue(DockPanel.DockProperty, Dock.Right);
        classicBorderDecorator4.SetResourceReference(FrameworkElement.WidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        classicBorderDecorator4.SetResourceReference(ClassicBorderDecorator.BackgroundProperty, SystemColors.ControlBrushKey);
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var path5 = new FrameworkElementFactory(typeof(ShapePath));
        path5.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text114]!);
        classicBorderDecorator4.AppendChild(path5);
        dockPanel3.AppendChild(classicBorderDecorator4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = dockPanel3 };
        var trigger6 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        Create77(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create78(style1);
        return style1;
    }

    /// <summary>Creates top level resource 25 of the dictionary (line 1397 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create79()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var classicBorderDecorator4 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextBorder);
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2));
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Sunken);
        var popup5 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup5.SetValue(Popup.AllowsTransparencyProperty, true);
        popup5.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup5.SetValue(UIElement.FocusableProperty, false);
        popup5.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        var systemDropShadowChrome6 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome6.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent2));
        systemDropShadowChrome6.SetBinding(FrameworkElement.MinWidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextBorder });
        systemDropShadowChrome6.SetValue(FrameworkElement.MaxHeightProperty, new TemplateBindingExtension(ComboBox.MaxDropDownHeightProperty));
        var border7 = new FrameworkElementFactory(typeof(Border), TextDropDownBorder);
        border7.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
        border7.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        border7.SetResourceReference(Border.BorderBrushProperty, SystemColors.WindowFrameBrushKey);
        var scrollViewer8 = new FrameworkElementFactory(typeof(ScrollViewer), TextDropDownScrollViewer);
        var grid9 = new FrameworkElementFactory(typeof(Grid));
        grid9.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas10 = new FrameworkElementFactory(typeof(Canvas));
        Create80(canvas10);
        grid9.AppendChild(canvas10);
        Create81(grid9);
        scrollViewer8.AppendChild(grid9);
        border7.AppendChild(scrollViewer8);
        systemDropShadowChrome6.AppendChild(border7);
        popup5.AppendChild(systemDropShadowChrome6);
        classicBorderDecorator4.AppendChild(popup5);
        grid3.AppendChild(classicBorderDecorator4);
        Create82(grid3);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(ComboBox)) { VisualTree = border2 };
        Create83(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1440 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create82(FrameworkElementFactory grid3)
    {
        var toggleButton11 = new FrameworkElementFactory(typeof(ToggleButton));
        toggleButton11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        toggleButton11.SetValue(FrameworkElement.MinWidthProperty, 0.0);
        toggleButton11.SetValue(FrameworkElement.MinHeightProperty, 0.0);
        toggleButton11.SetValue(FrameworkElement.WidthProperty, double.NaN);
        toggleButton11.SetValue(UIElement.FocusableProperty, false);
        toggleButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text115]!);
        toggleButton11.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(ComboBox.IsDropDownOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        toggleButton11.SetValue(ButtonBase.ClickModeProperty, ClickMode.Press);
        grid3.AppendChild(toggleButton11);
        var dockPanel12 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        var frameworkElement13 = new FrameworkElementFactory(typeof(FrameworkElement));
        frameworkElement13.SetValue(DockPanel.DockProperty, Dock.Right);
        frameworkElement13.SetResourceReference(FrameworkElement.WidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        dockPanel12.AppendChild(frameworkElement13);
        var textBox14 = new FrameworkElementFactory(typeof(TextBox), TextPART_EditableTextBox);
        textBox14.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        textBox14.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text110]!);
        textBox14.SetBinding(TextBoxBase.IsReadOnlyProperty, new Binding { Path = new(ComboBox.IsReadOnlyProperty), RelativeSource = RelativeSource.TemplatedParent });
        textBox14.SetValue(Control.HorizontalContentAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        textBox14.SetValue(Control.VerticalContentAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        dockPanel12.AppendChild(textBox14);
        grid3.AppendChild(dockPanel12);
    }

    /// <summary>Creates top level resource 26 of the dictionary (line 1508 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create84()
    {
        var style1 = new Style(typeof(ComboBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text108]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0000)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("2,1")));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        var classicBorderDecorator5 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextBorder);
        classicBorderDecorator5.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator5.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        classicBorderDecorator5.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2));
        classicBorderDecorator5.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Sunken);
        var popup6 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup6.SetValue(Popup.AllowsTransparencyProperty, true);
        popup6.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup6.SetValue(UIElement.FocusableProperty, false);
        popup6.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        Create85(popup6);
        classicBorderDecorator5.AppendChild(popup6);
        grid4.AppendChild(classicBorderDecorator5);
        Create86(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ComboBox)) { VisualTree = border3 };
        Create88(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create90(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1576 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create86(FrameworkElementFactory grid4)
    {
        var dockPanel7 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        var frameworkElement8 = new FrameworkElementFactory(typeof(FrameworkElement));
        frameworkElement8.SetValue(DockPanel.DockProperty, Dock.Right);
        frameworkElement8.SetResourceReference(FrameworkElement.WidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        dockPanel7.AppendChild(frameworkElement8);
        var border9 = new FrameworkElementFactory(typeof(Border), "SelectedItemBorder");
        border9.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1111));
        contentPresenter10.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemProperty));
        contentPresenter10.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemTemplateProperty));
        contentPresenter10.SetValue(ContentPresenter.ContentTemplateSelectorProperty, new TemplateBindingExtension(ItemsControl.ItemTemplateSelectorProperty));
        contentPresenter10.SetValue(ContentPresenter.ContentStringFormatProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemStringFormatProperty));
        contentPresenter10.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter10.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border9.AppendChild(contentPresenter10);
        dockPanel7.AppendChild(border9);
        grid4.AppendChild(dockPanel7);
        var toggleButton11 = new FrameworkElementFactory(typeof(ToggleButton));
        toggleButton11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        toggleButton11.SetValue(FrameworkElement.MinWidthProperty, 0.0);
        toggleButton11.SetValue(FrameworkElement.MinHeightProperty, 0.0);
        toggleButton11.SetValue(FrameworkElement.WidthProperty, double.NaN);
        toggleButton11.SetValue(UIElement.FocusableProperty, false);
        toggleButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text115]!);
        toggleButton11.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(ComboBox.IsDropDownOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        Create87(toggleButton11);
        grid4.AppendChild(toggleButton11);
    }

    /// <summary>Adds more to an object of an earlier method (line 1603 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create88(ControlTemplate controlTemplate2)
    {
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = ComboBox.IsSelectionBoxHighlightedProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = ComboBox.IsDropDownOpenProperty, Value = false });
        multiTrigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(multiTrigger7);
        var trigger8 = new Trigger { Property = ComboBox.IsSelectionBoxHighlightedProperty, Value = true };
        trigger8.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), "SelectedItemBorder"));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger9.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double95, TextDropDownBorder));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger10.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        trigger10.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        controlTemplate2.Triggers.Add(trigger10);
        var multiTrigger11 = new MultiTrigger();
        multiTrigger11.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger11.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger11.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate2.Triggers.Add(multiTrigger11);
        var trigger12 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger12.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger12.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextDropDownScrollViewer };
        trigger13.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        trigger13.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        controlTemplate2.Triggers.Add(trigger13);
        Create89(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 1660 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create89(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger14 = new MultiDataTrigger();
        multiDataTrigger14.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger14.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger14.Setters.Add(new Setter(ClassicBorderDecorator.BorderBrushProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TextBorder));
        controlTemplate2.Triggers.Add(multiDataTrigger14);
        var multiDataTrigger15 = new MultiDataTrigger();
        multiDataTrigger15.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger15.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text113]!));
        controlTemplate2.Triggers.Add(multiDataTrigger15);
    }

    /// <summary>Adds more to an object of an earlier method (line 1680 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create90(Style style1)
    {
        var trigger7 = new Trigger { Property = ComboBox.IsEditableProperty, Value = true };
        trigger7.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        trigger7.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text13)));
        trigger7.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text118]!));
        style1.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 28 of the dictionary (line 1711 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create92()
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
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        Create93(contentPresenter4);
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ComboBoxItem)) { VisualTree = border3 };
        Create94(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1735 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create94(ControlTemplate controlTemplate2)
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
        multiDataTrigger7.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text131]!));
        controlTemplate2.Triggers.Add(multiDataTrigger7);
    }

    /// <summary>Creates top level resource 58 of the dictionary (line 2388 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create142()
    {
        var style1 = new Style(typeof(DataGridCell));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13)));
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
        multiDataTrigger5.Setters.Add(new Setter(Border.BorderThicknessProperty, (Thickness)_resources[Text168]!, TextBd));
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
        Create143(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2425 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create143(Style style1)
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
        multiDataTrigger10.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text147]!));
        style1.Triggers.Add(multiDataTrigger10);
    }

    /// <summary>Creates top level resource 60 of the dictionary (line 2467 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create145()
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
        thumb6.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text160]!);
        grid3.AppendChild(thumb6);
        var thumb7 = new FrameworkElementFactory(typeof(Thumb), "PART_RightHeaderGripper");
        thumb7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        thumb7.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text160]!);
        grid3.AppendChild(thumb7);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridColumnHeader)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 61 of the dictionary (line 2501 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create146()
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
                Converter = (IValueConverter)_resources[Text149]!
            });
        Create147(control7);
        stackPanel5.AppendChild(control7);
        dataGridHeaderBorder4.AppendChild(stackPanel5);
        grid3.AppendChild(dataGridHeaderBorder4);
        Create148(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridRowHeader)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2525 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create148(FrameworkElementFactory grid3)
    {
        var thumb8 = new FrameworkElementFactory(typeof(Thumb), "PART_TopHeaderGripper");
        thumb8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        thumb8.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text161]!);
        grid3.AppendChild(thumb8);
        var thumb9 = new FrameworkElementFactory(typeof(Thumb), "PART_BottomHeaderGripper");
        thumb9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        thumb9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text161]!);
        grid3.AppendChild(thumb9);
    }

    /// <summary>Creates top level resource 69 of the dictionary (line 3124 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create191()
    {
        var style1 = new Style(typeof(Expander));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text32));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var dockPanel4 = new FrameworkElementFactory(typeof(DockPanel));
        var toggleButton5 = new FrameworkElementFactory(typeof(ToggleButton), TextHeaderSite);
        toggleButton5.SetValue(DockPanel.DockProperty, Dock.Top);
        toggleButton5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text13));
        toggleButton5.SetValue(FrameworkElement.MinWidthProperty, 0.0);
        toggleButton5.SetValue(FrameworkElement.MinHeightProperty, 0.0);
        toggleButton5.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text240]!);
        toggleButton5.SetValue(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text238]!);
        toggleButton5.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(Expander.IsExpandedProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        toggleButton5.SetValue(ContentControl.ContentProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderProperty));
        toggleButton5.SetValue(ContentControl.ContentTemplateProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderTemplateProperty));
        toggleButton5.SetValue(ContentControl.ContentTemplateSelectorProperty, new TemplateBindingExtension(HeaderedContentControl.HeaderTemplateSelectorProperty));
        toggleButton5.SetValue(Control.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        Create192(toggleButton5);
        dockPanel4.AppendChild(toggleButton5);
        Create193(dockPanel4);
        border3.AppendChild(dockPanel4);
        var controlTemplate2 = new ControlTemplate(typeof(Expander)) { VisualTree = border3 };
        Create194(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3177 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create194(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = Expander.IsExpandedProperty, Value = true };
        trigger6.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextExpandSite));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Right };
        trigger7.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Right, TextExpandSite));
        trigger7.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Left, TextHeaderSite));
        trigger7.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text249]!, TextHeaderSite));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Up };
        trigger8.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top, TextExpandSite));
        trigger8.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Bottom, TextHeaderSite));
        trigger8.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text246]!, TextHeaderSite));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Left };
        trigger9.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Left, TextExpandSite));
        trigger9.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Right, TextHeaderSite));
        trigger9.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text247]!, TextHeaderSite));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger10.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger10);
    }

    /// <summary>Creates top level resource 74 of the dictionary (line 3300 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create199()
    {
        var style1 = new Style(typeof(GridSplitter));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(GridSplitter.PreviewStyleProperty, (Style)_resources[Text255]!));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var controlTemplate2 = new ControlTemplate(typeof(GridSplitter)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }
}
