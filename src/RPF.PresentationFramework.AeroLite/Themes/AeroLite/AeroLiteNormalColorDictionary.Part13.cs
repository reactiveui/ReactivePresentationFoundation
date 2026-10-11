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
using System.Windows.Navigation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 13 of the theme dictionary themes/aerolite.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class AeroLiteNormalColorDictionary
{
    /// <summary>Creates top level resource 197 of the dictionary (line 4895 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create348()
    {
        var style1 = new Style(typeof(TreeViewItem));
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
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text503]!));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("18"));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create349(columnDefinition5);
        grid3.AppendChild(columnDefinition5);
        Create350(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(TreeViewItem)) { VisualTree = grid3 };
        Create353(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create355(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4913 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create350(FrameworkElementFactory grid3)
    {
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        rowDefinition6.SetValue(RowDefinition.MinHeightProperty, Double21);
        grid3.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        grid3.AppendChild(rowDefinition7);
        var border8 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border8.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border8.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border8.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border8.SetValue(Grid.ColumnSpanProperty, Int2);
        grid3.AppendChild(border8);
        var border9 = new FrameworkElementFactory(typeof(Border), TextBd);
        border9.SetValue(Grid.ColumnProperty, 1);
        border9.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_Header);
        contentPresenter10.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter10.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border9.AppendChild(contentPresenter10);
        grid3.AppendChild(border9);
        var toggleButton11 = new FrameworkElementFactory(typeof(ToggleButton), TextExpander);
        toggleButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text495]!);
        toggleButton11.SetValue(ButtonBase.ClickModeProperty, ClickMode.Press);
        toggleButton11.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(TreeViewItem.IsExpandedProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        Create351(toggleButton11);
        grid3.AppendChild(toggleButton11);
        Create352(grid3);
    }

    /// <summary>Adds more to an object of an earlier method (line 4942 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create353(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true, SourceName = TextBd };
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text168]!, TextBorder));
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text170]!, TextBorder));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true, SourceName = TextExpander };
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text168]!, TextBorder));
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text170]!, TextBorder));
        controlTemplate2.Triggers.Add(trigger7);
        var multiTrigger8 = new MultiTrigger();
        multiTrigger8.Conditions.Add(new Condition { Property = TreeViewItem.IsSelectionActiveProperty, Value = false });
        multiTrigger8.Conditions.Add(new Condition { Property = TreeViewItem.IsSelectedProperty, Value = true });
        multiTrigger8.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text176]!, TextBorder));
        multiTrigger8.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text178]!, TextBorder));
        controlTemplate2.Triggers.Add(multiTrigger8);
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = TreeViewItem.IsSelectionActiveProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = TreeViewItem.IsSelectedProperty, Value = true });
        multiTrigger9.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text172]!, TextBorder));
        multiTrigger9.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text174]!, TextBorder));
        controlTemplate2.Triggers.Add(multiTrigger9);
        var trigger10 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger10.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger10);
        var multiTrigger11 = new MultiTrigger();
        multiTrigger11.Conditions.Add(new Condition { Property = TreeViewItem.IsExpandedProperty, Value = true });
        multiTrigger11.Conditions.Add(new Condition { Property = ItemsControl.HasItemsProperty, Value = true });
        multiTrigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "ItemsHost"));
        controlTemplate2.Triggers.Add(multiTrigger11);
        Create354(controlTemplate2);
    }

    /// <summary>Creates top level resource 200 of the dictionary (line 5077 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create358()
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
        trigger6.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text507]!));
        style1.Triggers.Add(trigger6);
        return style1;
    }

    /// <summary>Creates top level resource 203 of the dictionary (line 5125 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create361()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0)));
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
        Create229(rectangle10);
        canvas9.AppendChild(rectangle10);
        grid8.AppendChild(canvas9);
        Create230(grid8);
        scrollViewer7.AppendChild(grid8);
        border6.AppendChild(scrollViewer7);
        systemDropShadowChrome5.AppendChild(border6);
        popup4.AppendChild(systemDropShadowChrome5);
        dockPanel3.AppendChild(popup4);
        Create364(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(MenuItem)) { VisualTree = dockPanel3 };
        Create365(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5168 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private void Create364(FrameworkElementFactory dockPanel3)
    {
        var path11 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0 2 0 0"));
        path11.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite2));
        path11.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#AAAAAA"));
        path11.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path11.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text226]!);
        dockPanel3.AppendChild(path11);
    }

    /// <summary>Creates top level resource 205 of the dictionary (line 5259 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create367()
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
        Create368(rectangle7);
        dockPanel3.AppendChild(rectangle7);
        Create369(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = dockPanel3 };
        Create374(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5299 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private void Create369(FrameworkElementFactory dockPanel3)
    {
        var grid8 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid8.AppendChild(columnDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid8.AppendChild(columnDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14));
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
        Create370(ellipse14);
        grid13.AppendChild(ellipse14);
        Create371(grid13);
        viewbox12.AppendChild(grid13);
        grid8.AppendChild(viewbox12);
        Create372(grid8);
        dockPanel3.AppendChild(grid8);
    }

    /// <summary>Adds more to an object of an earlier method (line 5378 of the XAML).</summary>
    /// <param name="grid8">The object to add to.</param>
    private void Create372(FrameworkElementFactory grid8)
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
        Create373(grid23);
        dockPanel18.AppendChild(grid23);
        grid8.AppendChild(dockPanel18);
    }

    /// <summary>Adds more to an object of an earlier method (line 5404 of the XAML).</summary>
    /// <param name="grid23">The object to add to.</param>
    private void Create373(FrameworkElementFactory grid23)
    {
        grid23.SetValue(FrameworkElement.WidthProperty, Double10);
        var menu24 = new FrameworkElementFactory(typeof(Menu));
        menu24.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text514]!);
        var menuItem25 = new FrameworkElementFactory(typeof(MenuItem), TextNavWinMenu);
        menuItem25.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text510]!);
        menuItem25.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text509]!);
        menuItem25.SetBinding(
            ItemsControl.ItemsSourceProperty,
            new Binding
            {
                Path = new(NavigationWindow.BackStackProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) },
                Mode = BindingMode.OneTime,
                Converter = (IValueConverter)_resources[Text508]!
            });
        menuItem25.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text02, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        menu24.AppendChild(menuItem25);
        grid23.AppendChild(menu24);
    }

    /// <summary>Creates top level resource 206 of the dictionary (line 5536 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create376()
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
        Create368(rectangle7);
        dockPanel3.AppendChild(rectangle7);
        Create378(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = dockPanel3 };
        Create374(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5576 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private void Create378(FrameworkElementFactory dockPanel3)
    {
        var grid8 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid8.AppendChild(columnDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid8.AppendChild(columnDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14));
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
        Create370(ellipse14);
        grid13.AppendChild(ellipse14);
        Create380(grid13);
        viewbox12.AppendChild(grid13);
        grid8.AppendChild(viewbox12);
        Create381(grid8);
        dockPanel3.AppendChild(grid8);
    }

    /// <summary>Adds more to an object of an earlier method (line 5655 of the XAML).</summary>
    /// <param name="grid8">The object to add to.</param>
    private void Create381(FrameworkElementFactory grid8)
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
        Create382(grid23);
        dockPanel18.AppendChild(grid23);
        grid8.AppendChild(dockPanel18);
    }

    /// <summary>Adds more to an object of an earlier method (line 5681 of the XAML).</summary>
    /// <param name="grid23">The object to add to.</param>
    private void Create382(FrameworkElementFactory grid23)
    {
        grid23.SetValue(FrameworkElement.WidthProperty, Double10);
        var menu24 = new FrameworkElementFactory(typeof(Menu));
        menu24.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text514]!);
        var menuItem25 = new FrameworkElementFactory(typeof(MenuItem), TextNavWinMenu);
        menuItem25.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text510]!);
        menuItem25.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text509]!);
        menuItem25.SetBinding(
            ItemsControl.ItemsSourceProperty,
            new Binding
            {
                Path = new(NavigationWindow.ForwardStackProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) },
                Mode = BindingMode.OneTime,
                Converter = (IValueConverter)_resources[Text508]!
            });
        menuItem25.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text02, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        menu24.AppendChild(menuItem25);
        grid23.AppendChild(menu24);
    }

    /// <summary>Creates top level resource 208 of the dictionary (line 5822 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create386()
    {
        var style1 = new Style(typeof(NavigationWindow));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text542]!));
        return style1;
    }

    /// <summary>Creates top level resource 209 of the dictionary (line 5831 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create387()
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
        var linearGradientBrush5 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text10) };
        linearGradientBrush5.GradientStops.Add(gradientStop6);
        linearGradientBrush5.GradientStops.Add(gradientStop7);
        ThemeBuildSupport.Freeze(linearGradientBrush5);
        grid4.SetValue(Panel.BackgroundProperty, linearGradientBrush5);
        var dockPanel8 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel8.SetValue(DockPanel.LastChildFillProperty, false);
        var button9 = new FrameworkElementFactory(typeof(Button));
        button9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text516]!);
        button9.SetValue(DockPanel.DockProperty, Dock.Left);
        button9.SetValue(FrameworkElement.WidthProperty, Double40);
        button9.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(NavigationWindow.CanGoBackProperty));
        dockPanel8.AppendChild(button9);
        var button10 = new FrameworkElementFactory(typeof(Button));
        button10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text539]!);
        Create388(button10);
        dockPanel8.AppendChild(button10);
        grid4.AppendChild(dockPanel8);
        dockPanel3.AppendChild(grid4);
        Create389(dockPanel3);
        border2.AppendChild(dockPanel3);
        return new(typeof(NavigationWindow)) { VisualTree = border2 };
    }

    /// <summary>Creates top level resource 210 of the dictionary (line 5873 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create390()
    {
        var style1 = new Style(typeof(NavigationWindow));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text543]!));
        var trigger2 = new Trigger { Property = NavigationWindow.ShowsNavigationUIProperty, Value = false };
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text542]!));
        style1.Triggers.Add(trigger2);
        return style1;
    }

    /// <summary>Creates top level resource 222 of the dictionary (line 5905 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create402()
    {
        var style1 = new Style(typeof(ButtonBase));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text148]!));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text545]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text546]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder2);
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        contentPresenter4.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter4.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(UIElement.FocusableProperty, false);
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ButtonBase)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = Button.IsDefaultedProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), TextBorder2));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text547]!, TextBorder2));
        Create403(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        Create404(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5937 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private void Create403(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text548]!, TextBorder2));
    }

    /// <summary>Adds more to an object of an earlier method (line 5939 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create404(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text549]!, TextBorder2));
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text550]!, TextBorder2));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger8.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text551]!, TextBorder2));
        trigger8.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text553]!, TextBorder2));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text555]!, TextBorder2));
        trigger9.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text556]!, TextBorder2));
        trigger9.Setters.Add(new Setter(TextElement.ForegroundProperty, (Brush)_resources[Text557]!));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 223 of the dictionary (line 5959 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create405()
    {
        var style1 = new Style(typeof(ToggleButton), (Style)_resources[Text559]!);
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

    /// <summary>Creates top level resource 224 of the dictionary (line 5982 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create406()
    {
        var style1 = new Style(typeof(RepeatButton), (Style)_resources[Text559]!);
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        return style1;
    }

    /// <summary>Creates top level resource 225 of the dictionary (line 5989 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create407()
    {
        return new(typeof(Button), (Style)_resources[Text559]!);
    }

    /// <summary>Creates top level resource 231 of the dictionary (line 5999 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create413()
    {
        var style1 = new Style(typeof(CheckBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text148]!));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text560]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text561]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var grid3 = new FrameworkElementFactory(typeof(Grid), TextTemplateRoot);
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid3.AppendChild(columnDefinition5);
        var border6 = new FrameworkElementFactory(typeof(Border), TextCheckBoxBorder);
        border6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border6.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        border6.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        border6.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var grid7 = new FrameworkElementFactory(typeof(Grid), "markGrid");
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextOptionMark);
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1,3 C1,3 1,6 1,6 1,6 4,9 4,9 4,9 9,3 9,3 9,3 9,0 9,0 9,0 4,6 4,6 4,6 1,3 1,3 z"));
        path8.SetValue(Shape.StretchProperty, Stretch.Uniform);
        path8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,1,1,1"));
        path8.SetValue(UIElement.OpacityProperty, 0.0);
        Create414(path8);
        grid7.AppendChild(path8);
        Create415(grid7);
        border6.AppendChild(grid7);
        grid3.AppendChild(border6);
        Create416(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(CheckBox)) { VisualTree = grid3 };
        Create417(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6035 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create417(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = ContentControl.HasContentProperty, Value = true };
        trigger9.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text149]!));
        trigger9.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("4,-1,0,0")));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text562]!, TextCheckBoxBorder));
        trigger10.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text563]!, TextCheckBoxBorder));
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text564]!, TextOptionMark));
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text564]!, TextIndeterminateMark));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_56, TextTemplateRoot));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger12.Setters.Add(new Setter(UIElement.OpacityProperty, 1.0, TextOptionMark));
        trigger12.Setters.Add(new Setter(UIElement.OpacityProperty, 0.0, TextIndeterminateMark));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = null };
        trigger13.Setters.Add(new Setter(UIElement.OpacityProperty, 0.0, TextOptionMark));
        trigger13.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_56, TextIndeterminateMark));
        controlTemplate2.Triggers.Add(trigger13);
    }

    /// <summary>Creates top level resource 242 of the dictionary (line 6142 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create429()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Press));
        var border3 = new FrameworkElementFactory(typeof(Border), TextTemplateRoot);
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var border4 = new FrameworkElementFactory(typeof(Border), TextSplitBorder);
        border4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        border4.SetResourceReference(FrameworkElement.WidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        border4.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,-1,-1,-1"));
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0,0 C0,0 3.5,4 3.5,4 3.5,4 7,0 7,0 7,0 0,0 0,0 z"));
        path5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(Shape.FillProperty, new TemplateBindingExtension(TextElement.ForegroundProperty));
        border4.AppendChild(path5);
        border3.AppendChild(border4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text576]!, TextTemplateRoot));
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text577]!, TextTemplateRoot));
        controlTemplate2.Triggers.Add(trigger6);
        Create430(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6174 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create430(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text578]!, TextTemplateRoot));
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text579]!, TextTemplateRoot));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger8.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text580]!, TextTemplateRoot));
        trigger8.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text581]!, TextTemplateRoot));
        trigger8.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text580]!, TextSplitBorder));
        trigger8.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text581]!, TextSplitBorder));
        trigger8.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TextArrow));
        controlTemplate2.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 243 of the dictionary (line 6192 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create431()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid), TextTemplateRoot);
        grid2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition3 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition3.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid2.AppendChild(columnDefinition3);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetResourceReference(ColumnDefinition.MinWidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text0));
        grid2.AppendChild(columnDefinition4);
        var popup5 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup5.SetValue(Popup.AllowsTransparencyProperty, true);
        popup5.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup5.SetValue(Grid.ColumnSpanProperty, Int2);
        popup5.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        var systemDropShadowChrome6 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShadow);
        systemDropShadowChrome6.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        systemDropShadowChrome6.SetValue(FrameworkElement.MaxHeightProperty, new TemplateBindingExtension(ComboBox.MaxDropDownHeightProperty));
        systemDropShadowChrome6.SetBinding(FrameworkElement.MinWidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextTemplateRoot });
        var border7 = new FrameworkElementFactory(typeof(Border), TextDropDownBorder);
        border7.SetResourceReference(Border.BorderBrushProperty, SystemColors.WindowFrameBrushKey);
        border7.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
        border7.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        var scrollViewer8 = new FrameworkElementFactory(typeof(ScrollViewer), TextDropDownScrollViewer);
        var grid9 = new FrameworkElementFactory(typeof(Grid), "grid");
        grid9.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas10 = new FrameworkElementFactory(typeof(Canvas), "canvas");
        canvas10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        Create432(canvas10);
        grid9.AppendChild(canvas10);
        Create433(grid9);
        scrollViewer8.AppendChild(grid9);
        border7.AppendChild(scrollViewer8);
        systemDropShadowChrome6.AppendChild(border7);
        popup5.AppendChild(systemDropShadowChrome6);
        grid2.AppendChild(popup5);
        Create434(grid2);
        var controlTemplate1 = new ControlTemplate(typeof(ComboBox)) { VisualTree = grid2 };
        Create435(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6230 of the XAML).</summary>
    /// <param name="grid2">The object to add to.</param>
    private void Create434(FrameworkElementFactory grid2)
    {
        var toggleButton11 = new FrameworkElementFactory(typeof(ToggleButton), "toggleButton");
        toggleButton11.SetValue(Control.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        toggleButton11.SetValue(Control.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        toggleButton11.SetValue(Control.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        toggleButton11.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(ComboBox.IsDropDownOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        toggleButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text582]!);
        toggleButton11.SetValue(Grid.ColumnSpanProperty, Int2);
        grid2.AppendChild(toggleButton11);
        var border12 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border12.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border12.SetValue(Border.BackgroundProperty, (Brush)_resources[Text480]!);
        var textBox13 = new FrameworkElementFactory(typeof(TextBox), TextPART_EditableTextBox);
        textBox13.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text573]!);
        textBox13.SetBinding(TextBoxBase.IsReadOnlyProperty, new Binding { Path = new(ComboBox.IsReadOnlyProperty), RelativeSource = RelativeSource.TemplatedParent });
        textBox13.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        textBox13.SetValue(Control.HorizontalContentAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        textBox13.SetValue(Control.VerticalContentAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        border12.AppendChild(textBox13);
        grid2.AppendChild(border12);
    }

    /// <summary>Creates top level resource 244 of the dictionary (line 6276 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create436()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid), TextTemplateRoot);
        grid2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition3 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition3.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid2.AppendChild(columnDefinition3);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetResourceReference(ColumnDefinition.MinWidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text0));
        grid2.AppendChild(columnDefinition4);
        var popup5 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup5.SetValue(Popup.AllowsTransparencyProperty, true);
        popup5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        popup5.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup5.SetValue(Grid.ColumnSpanProperty, Int2);
        popup5.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        var systemDropShadowChrome6 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShadow);
        systemDropShadowChrome6.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        systemDropShadowChrome6.SetValue(FrameworkElement.MaxHeightProperty, new TemplateBindingExtension(ComboBox.MaxDropDownHeightProperty));
        systemDropShadowChrome6.SetBinding(FrameworkElement.MinWidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextTemplateRoot });
        var border7 = new FrameworkElementFactory(typeof(Border), TextDropDownBorder);
        border7.SetResourceReference(Border.BorderBrushProperty, SystemColors.WindowFrameBrushKey);
        border7.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
        border7.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        var scrollViewer8 = new FrameworkElementFactory(typeof(ScrollViewer), TextDropDownScrollViewer);
        var grid9 = new FrameworkElementFactory(typeof(Grid), "grid");
        grid9.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas10 = new FrameworkElementFactory(typeof(Canvas), "canvas");
        canvas10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        Create437(canvas10);
        grid9.AppendChild(canvas10);
        Create433(grid9);
        scrollViewer8.AppendChild(grid9);
        border7.AppendChild(scrollViewer8);
        systemDropShadowChrome6.AppendChild(border7);
        popup5.AppendChild(systemDropShadowChrome6);
        grid2.AppendChild(popup5);
        Create439(grid2);
        var controlTemplate1 = new ControlTemplate(typeof(ComboBox)) { VisualTree = grid2 };
        Create440(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6315 of the XAML).</summary>
    /// <param name="grid2">The object to add to.</param>
    private void Create439(FrameworkElementFactory grid2)
    {
        var toggleButton11 = new FrameworkElementFactory(typeof(ToggleButton), "toggleButton");
        toggleButton11.SetValue(Control.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        toggleButton11.SetValue(Control.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        toggleButton11.SetValue(Control.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        toggleButton11.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(ComboBox.IsDropDownOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        toggleButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text582]!);
        toggleButton11.SetValue(Grid.ColumnSpanProperty, Int2);
        grid2.AppendChild(toggleButton11);
        var contentPresenter12 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        contentPresenter12.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemProperty));
        contentPresenter12.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemTemplateProperty));
        contentPresenter12.SetValue(ContentPresenter.ContentTemplateSelectorProperty, new TemplateBindingExtension(ItemsControl.ItemTemplateSelectorProperty));
        contentPresenter12.SetValue(ContentPresenter.ContentStringFormatProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemStringFormatProperty));
        contentPresenter12.SetValue(UIElement.IsHitTestVisibleProperty, false);
        contentPresenter12.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter12.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter12.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter12.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        grid2.AppendChild(contentPresenter12);
    }
}
