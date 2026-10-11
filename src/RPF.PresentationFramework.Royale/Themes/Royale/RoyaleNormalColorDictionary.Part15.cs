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
using System.Windows.Navigation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 15 of the theme dictionary themes/royale.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class RoyaleNormalColorDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 7217 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create427(FrameworkElementFactory grid3)
    {
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        grid3.AppendChild(rowDefinition8);
        var toggleButton9 = new FrameworkElementFactory(typeof(ToggleButton), TextExpander);
        toggleButton9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text602]!);
        toggleButton9.SetBinding(ToggleButton.IsCheckedProperty, new Binding { Path = new(TreeViewItem.IsExpandedProperty), RelativeSource = RelativeSource.TemplatedParent });
        toggleButton9.SetValue(ButtonBase.ClickModeProperty, ClickMode.Press);
        grid3.AppendChild(toggleButton9);
        var border10 = new FrameworkElementFactory(typeof(Border), TextBd);
        border10.SetValue(Grid.ColumnProperty, 1);
        border10.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border10.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border10.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border10.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border10.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter11 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_Header");
        contentPresenter11.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter11.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border10.AppendChild(contentPresenter11);
        grid3.AppendChild(border10);
        var itemsPresenter12 = new FrameworkElementFactory(typeof(ItemsPresenter), "ItemsHost");
        itemsPresenter12.SetValue(Grid.RowProperty, 1);
        itemsPresenter12.SetValue(Grid.ColumnProperty, 1);
        itemsPresenter12.SetValue(Grid.ColumnSpanProperty, Int2);
        grid3.AppendChild(itemsPresenter12);
    }

    /// <summary>Creates top level resource 222 of the dictionary (line 7366 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create432()
    {
        var style1 = new Style(typeof(Window));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var adornerDecorator4 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        adornerDecorator4.AppendChild(contentPresenter5);
        border3.AppendChild(adornerDecorator4);
        var controlTemplate2 = new ControlTemplate(typeof(Window)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        var trigger6 = new Trigger { Property = Window.ResizeModeProperty, Value = ResizeMode.CanResizeWithGrip };
        trigger6.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text612]!));
        style1.Triggers.Add(trigger6);
        return style1;
    }

    /// <summary>Creates top level resource 225 of the dictionary (line 7414 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create435()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text02)));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel), TextPanel);
        dockPanel3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var popup4 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup4.SetValue(Popup.AllowsTransparencyProperty, true);
        popup4.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup4.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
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
        Create261(rectangle10);
        canvas9.AppendChild(rectangle10);
        grid8.AppendChild(canvas9);
        Create262(grid8);
        scrollViewer7.AppendChild(grid8);
        border6.AppendChild(scrollViewer7);
        systemDropShadowChrome5.AppendChild(border6);
        popup4.AppendChild(systemDropShadowChrome5);
        dockPanel3.AppendChild(popup4);
        Create438(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(MenuItem)) { VisualTree = dockPanel3 };
        Create439(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7457 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private void Create438(FrameworkElementFactory dockPanel3)
    {
        var path11 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0 2 0 0"));
        path11.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite2));
        path11.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#AAAAAA"));
        path11.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path11.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text287]!);
        dockPanel3.AppendChild(path11);
    }

    /// <summary>Creates top level resource 227 of the dictionary (line 7548 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create441()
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
        Create442(rectangle7);
        dockPanel3.AppendChild(rectangle7);
        Create443(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = dockPanel3 };
        Create448(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7588 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private void Create443(FrameworkElementFactory dockPanel3)
    {
        var grid8 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
        grid8.AppendChild(columnDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid8.AppendChild(columnDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text33));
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
        var linearGradientBrush15 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush15.GradientStops.Add(gradientStop16);
        linearGradientBrush15.GradientStops.Add(gradientStop17);
        ThemeBuildSupport.Freeze(linearGradientBrush15);
        ellipse14.SetValue(Shape.FillProperty, linearGradientBrush15);
        Create444(ellipse14);
        grid13.AppendChild(ellipse14);
        Create445(grid13);
        viewbox12.AppendChild(grid13);
        grid8.AppendChild(viewbox12);
        Create446(grid8);
        dockPanel3.AppendChild(grid8);
    }

    /// <summary>Adds more to an object of an earlier method (line 7667 of the XAML).</summary>
    /// <param name="grid8">The object to add to.</param>
    private void Create446(FrameworkElementFactory grid8)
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
        Create447(grid23);
        dockPanel18.AppendChild(grid23);
        grid8.AppendChild(dockPanel18);
    }

    /// <summary>Adds more to an object of an earlier method (line 7693 of the XAML).</summary>
    /// <param name="grid23">The object to add to.</param>
    private void Create447(FrameworkElementFactory grid23)
    {
        grid23.SetValue(FrameworkElement.WidthProperty, Double10);
        var menu24 = new FrameworkElementFactory(typeof(Menu));
        menu24.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text619]!);
        var menuItem25 = new FrameworkElementFactory(typeof(MenuItem), TextNavWinMenu);
        menuItem25.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text615]!);
        menuItem25.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text614]!);
        menuItem25.SetBinding(
            ItemsControl.ItemsSourceProperty,
            new Binding
            {
                Path = new(NavigationWindow.BackStackProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) },
                Mode = BindingMode.OneTime,
                Converter = (IValueConverter)_resources[Text613]!
            });
        menuItem25.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text03, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        menu24.AppendChild(menuItem25);
        grid23.AppendChild(menu24);
    }

    /// <summary>Creates top level resource 228 of the dictionary (line 7825 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create450()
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
        Create442(rectangle7);
        dockPanel3.AppendChild(rectangle7);
        Create452(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = dockPanel3 };
        Create448(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7865 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private void Create452(FrameworkElementFactory dockPanel3)
    {
        var grid8 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
        grid8.AppendChild(columnDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid8.AppendChild(columnDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text33));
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
        var linearGradientBrush15 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush15.GradientStops.Add(gradientStop16);
        linearGradientBrush15.GradientStops.Add(gradientStop17);
        ThemeBuildSupport.Freeze(linearGradientBrush15);
        ellipse14.SetValue(Shape.FillProperty, linearGradientBrush15);
        Create444(ellipse14);
        grid13.AppendChild(ellipse14);
        Create454(grid13);
        viewbox12.AppendChild(grid13);
        grid8.AppendChild(viewbox12);
        Create455(grid8);
        dockPanel3.AppendChild(grid8);
    }

    /// <summary>Adds more to an object of an earlier method (line 7944 of the XAML).</summary>
    /// <param name="grid8">The object to add to.</param>
    private void Create455(FrameworkElementFactory grid8)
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
        Create456(grid23);
        dockPanel18.AppendChild(grid23);
        grid8.AppendChild(dockPanel18);
    }

    /// <summary>Adds more to an object of an earlier method (line 7970 of the XAML).</summary>
    /// <param name="grid23">The object to add to.</param>
    private void Create456(FrameworkElementFactory grid23)
    {
        grid23.SetValue(FrameworkElement.WidthProperty, Double10);
        var menu24 = new FrameworkElementFactory(typeof(Menu));
        menu24.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text619]!);
        var menuItem25 = new FrameworkElementFactory(typeof(MenuItem), TextNavWinMenu);
        menuItem25.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text615]!);
        menuItem25.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text614]!);
        menuItem25.SetBinding(
            ItemsControl.ItemsSourceProperty,
            new Binding
            {
                Path = new(NavigationWindow.ForwardStackProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) },
                Mode = BindingMode.OneTime,
                Converter = (IValueConverter)_resources[Text613]!
            });
        menuItem25.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text03, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        menu24.AppendChild(menuItem25);
        grid23.AppendChild(menu24);
    }

    /// <summary>Creates top level resource 230 of the dictionary (line 8111 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create460()
    {
        var style1 = new Style(typeof(NavigationWindow));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text643]!));
        return style1;
    }

    /// <summary>Creates top level resource 231 of the dictionary (line 8120 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create461()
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
        button9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text621]!);
        button9.SetValue(DockPanel.DockProperty, Dock.Left);
        button9.SetValue(FrameworkElement.WidthProperty, Double40);
        button9.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(NavigationWindow.CanGoBackProperty));
        dockPanel8.AppendChild(button9);
        var button10 = new FrameworkElementFactory(typeof(Button));
        button10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text640]!);
        Create462(button10);
        dockPanel8.AppendChild(button10);
        grid4.AppendChild(dockPanel8);
        dockPanel3.AppendChild(grid4);
        Create463(dockPanel3);
        border2.AppendChild(dockPanel3);
        return new(typeof(NavigationWindow)) { VisualTree = border2 };
    }

    /// <summary>Creates top level resource 232 of the dictionary (line 8162 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create464()
    {
        var style1 = new Style(typeof(NavigationWindow));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text644]!));
        var trigger2 = new Trigger { Property = NavigationWindow.ShowsNavigationUIProperty, Value = false };
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text643]!));
        style1.Triggers.Add(trigger2);
        return style1;
    }

    /// <summary>Creates top level resource 236 of the dictionary (line 8294 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create469()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text1));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Grid.IsSharedSizeScopeProperty, true);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text1));
        grid4.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
        grid4.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition7.SetValue(DefinitionBase.SharedSizeGroupProperty, TextComboBoxButton);
        grid4.AppendChild(columnDefinition7);
        var textBox8 = new FrameworkElementFactory(typeof(TextBox), TextPART_EditableTextBox);
        textBox8.SetValue(Grid.ColumnProperty, 1);
        textBox8.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text648]!);
        textBox8.SetBinding(TextBoxBase.IsReadOnlyProperty, new Binding { Path = new(ComboBox.IsReadOnlyProperty), RelativeSource = RelativeSource.TemplatedParent });
        textBox8.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        textBox8.SetValue(Control.HorizontalContentAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        textBox8.SetValue(Control.VerticalContentAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        grid4.AppendChild(textBox8);
        var toggleButton9 = new FrameworkElementFactory(typeof(ToggleButton));
        Create470(toggleButton9);
        grid4.AppendChild(toggleButton9);
        border3.AppendChild(grid4);
        grid2.AppendChild(border3);
        Create471(grid2);
        var controlTemplate1 = new ControlTemplate(typeof(ComboBox)) { VisualTree = grid2 };
        Create473(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8316 of the XAML).</summary>
    /// <param name="toggleButton9">The object to add to.</param>
    private void Create470(FrameworkElementFactory toggleButton9)
    {
        toggleButton9.SetValue(Control.BackgroundProperty, null);
        toggleButton9.SetValue(Grid.ColumnSpanProperty, Int3);
        toggleButton9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text649]!);
        toggleButton9.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(ComboBox.IsDropDownOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
    }

    /// <summary>Creates top level resource 237 of the dictionary (line 8406 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create474()
    {
        var style1 = new Style(typeof(ComboBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text646]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text258]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text012)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var border4 = new FrameworkElementFactory(typeof(Border), TextBd);
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text1));
        var grid5 = new FrameworkElementFactory(typeof(Grid));
        grid5.SetValue(Grid.IsSharedSizeScopeProperty, true);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text1));
        grid5.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
        grid5.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create475(columnDefinition8);
        grid5.AppendChild(columnDefinition8);
        Create476(grid5);
        border4.AppendChild(grid5);
        grid3.AppendChild(border4);
        Create477(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ComboBox)) { VisualTree = grid3 };
        Create479(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create481(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8448 of the XAML).</summary>
    /// <param name="grid5">The object to add to.</param>
    private void Create476(FrameworkElementFactory grid5)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), "SelectedItemBorder");
        border9.SetValue(Grid.ColumnSpanProperty, Int2);
        border9.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        grid5.AppendChild(border9);
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter10.SetValue(Grid.ColumnProperty, 1);
        contentPresenter10.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemProperty));
        contentPresenter10.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemTemplateProperty));
        contentPresenter10.SetValue(ContentPresenter.ContentTemplateSelectorProperty, new TemplateBindingExtension(ItemsControl.ItemTemplateSelectorProperty));
        contentPresenter10.SetValue(ContentPresenter.ContentStringFormatProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemStringFormatProperty));
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter10.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter10.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid5.AppendChild(contentPresenter10);
        var toggleButton11 = new FrameworkElementFactory(typeof(ToggleButton));
        toggleButton11.SetValue(Grid.ColumnSpanProperty, Int3);
        toggleButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text649]!);
        toggleButton11.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(ComboBox.IsDropDownOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        grid5.AppendChild(toggleButton11);
    }

    /// <summary>Adds more to an object of an earlier method (line 8566 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create481(Style style1)
    {
        var trigger9 = new Trigger { Property = ComboBox.IsEditableProperty, Value = true };
        trigger9.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        trigger9.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text651]!));
        style1.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 238 of the dictionary (line 8581 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create482()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, (Brush)_resources[Text371]!);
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
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
        grid4.AppendChild(columnDefinition8);
        var menu9 = new FrameworkElementFactory(typeof(Menu), TextNavMenu);
        menu9.SetValue(Grid.ColumnSpanProperty, Int3);
        menu9.SetValue(FrameworkElement.HeightProperty, Double16);
        menu9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1000));
        menu9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        menu9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text392]!);
        Create483(menu9);
        grid4.AppendChild(menu9);
        Create484(grid4);
        dockPanel3.AppendChild(grid4);
        Create487(dockPanel3);
        border2.AppendChild(dockPanel3);
        var controlTemplate1 = new ControlTemplate(typeof(Frame)) { VisualTree = border2 };
        Create488(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8606 of the XAML).</summary>
    /// <param name="menu9">The object to add to.</param>
    private void Create483(FrameworkElementFactory menu9)
    {
        var menuItem10 = new FrameworkElementFactory(typeof(MenuItem));
        menuItem10.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("0,2,4,0"));
        menuItem10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text385]!);
        menuItem10.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text376]!);
        menuItem10.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text03, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        var binding12 = new Binding { Path = new(Frame.BackStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding13 = new Binding { Path = new(Frame.ForwardStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding11 = new MultiBinding { Converter = (IMultiValueConverter)_resources[Text327]! };
        multiBinding11.Bindings.Add(binding12);
        multiBinding11.Bindings.Add(binding13);
        menuItem10.SetBinding(ItemsControl.ItemsSourceProperty, multiBinding11);
        menu9.AppendChild(menuItem10);
    }

    /// <summary>Adds more to an object of an earlier method (line 8623 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create484(FrameworkElementFactory grid4)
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
        var gradientStop13 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#60FFFFFF"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop13);
        var linearGradientBrush11 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush11.GradientStops.Add(gradientStop12);
        linearGradientBrush11.GradientStops.Add(gradientStop13);
        ThemeBuildSupport.Freeze(linearGradientBrush11);
        path10.SetValue(Shape.FillProperty, linearGradientBrush11);
        var gradientStop15 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFB7C2E3"), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop15);
        var gradientStop16 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextA0FFFFFF), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop16);
        var linearGradientBrush14 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush14.GradientStops.Add(gradientStop15);
        linearGradientBrush14.GradientStops.Add(gradientStop16);
        ThemeBuildSupport.Freeze(linearGradientBrush14);
        path10.SetValue(Shape.StrokeProperty, linearGradientBrush14);
        Create485(path10);
        grid4.AppendChild(path10);
        Create486(grid4);
    }

    /// <summary>Adds more to an object of an earlier method (line 8660 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create486(FrameworkElementFactory grid4)
    {
        var button17 = new FrameworkElementFactory(typeof(Button));
        button17.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text393]!);
        button17.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,0,1,0"));
        button17.SetValue(Grid.ColumnProperty, 0);
        var scaleTransform18 = new ScaleTransform { ScaleX = Double0_667, ScaleY = Double0_667 };
        ThemeBuildSupport.Freeze(scaleTransform18);
        button17.SetValue(FrameworkElement.LayoutTransformProperty, scaleTransform18);
        grid4.AppendChild(button17);
        var button19 = new FrameworkElementFactory(typeof(Button));
        button19.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text398]!);
        button19.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1000));
        button19.SetValue(Grid.ColumnProperty, 1);
        var scaleTransform20 = new ScaleTransform { ScaleX = Double0_667, ScaleY = Double0_667 };
        ThemeBuildSupport.Freeze(scaleTransform20);
        button19.SetValue(FrameworkElement.LayoutTransformProperty, scaleTransform20);
        grid4.AppendChild(button19);
    }

    /// <summary>Creates top level resource 239 of the dictionary (line 8695 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create489()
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
        trigger5.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text656]!));
        style1.Triggers.Add(trigger5);
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = Frame.JournalOwnershipProperty, Value = JournalOwnership.OwnsJournal });
        multiTrigger6.Conditions.Add(new Condition { Property = Frame.NavigationUIVisibilityProperty, Value = NavigationUIVisibility.Automatic });
        multiTrigger6.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text656]!));
        style1.Triggers.Add(multiTrigger6);
        return style1;
    }

    /// <summary>Creates top level resource 261 of the dictionary (line 8848 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create511()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text667]!));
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

    /// <summary>Creates top level resource 262 of the dictionary (line 8869 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create512()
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
        trigger5.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text671]!, TextBd));
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text669]!, TextBd));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text671]!, TextBd));
        Create513(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        Create514(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8917 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private void Create513(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text669]!, TextBd));
    }

    /// <summary>Adds more to an object of an earlier method (line 8921 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create514(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text676]!, TextBd));
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text674]!, TextBd));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger8.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 263 of the dictionary (line 8940 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create515()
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
        trigger5.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text671]!));
        trigger5.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text672]!));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger6.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text671]!));
        Create516(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        Create517(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8984 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private void Create516(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text669]!));
    }

    /// <summary>Adds more to an object of an earlier method (line 8987 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create517(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text671]!));
        trigger7.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text669]!));
        controlTemplate2.Triggers.Add(trigger7);
        var multiTrigger8 = new MultiTrigger();
        multiTrigger8.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger8.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger8.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text676]!));
        multiTrigger8.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text674]!));
        controlTemplate2.Triggers.Add(multiTrigger8);
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = UIElement.IsKeyboardFocusedProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger9.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text676]!));
        multiTrigger9.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text674]!));
        controlTemplate2.Triggers.Add(multiTrigger9);
        var trigger10 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text676]!));
        trigger10.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text674]!));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 264 of the dictionary (line 9035 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create518()
    {
        return new(typeof(CheckBox), (Style)_resources[ToolBar.ToggleButtonStyleKey]!);
    }

    /// <summary>Creates top level resource 265 of the dictionary (line 9038 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create519()
    {
        return new(typeof(RadioButton), (Style)_resources[ToolBar.ToggleButtonStyleKey]!);
    }
}
