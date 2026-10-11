// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Royale/Themes/Royale.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Automation;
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

/// <summary>Part 11 of the theme dictionary themes/royale.normalcolor: static methods that create its resources.</summary>
internal sealed partial class RoyaleNormalColorDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 7908 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private static void Create454(FrameworkElementFactory grid13)
    {
        var ellipse18 = new FrameworkElementFactory(typeof(Ellipse), TextEllipseShine);
        ellipse18.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        ellipse18.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,3,5,15"));
        var gradientStop20 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#aaffffff"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop20);
        var gradientStop21 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextTransparent2), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop21);
        var linearGradientBrush19 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush19.GradientStops.Add(gradientStop20);
        linearGradientBrush19.GradientStops.Add(gradientStop21);
        ThemeBuildSupport.Freeze(linearGradientBrush19);
        ellipse18.SetValue(Shape.FillProperty, linearGradientBrush19);
        grid13.AppendChild(ellipse18);
        var path22 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path22.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite2));
        path22.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(Text086403));
        path22.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM478220407c00020340036067901));
        var scaleTransform24 = new ScaleTransform { ScaleX = Double0_65, ScaleY = Double0_65 };
        ThemeBuildSupport.Freeze(scaleTransform24);
        var translateTransform25 = new TranslateTransform { X = Double8_5, Y = Double10 };
        ThemeBuildSupport.Freeze(translateTransform25);
        var transformGroup23 = new TransformGroup();
        transformGroup23.Children.Add(scaleTransform24);
        transformGroup23.Children.Add(translateTransform25);
        ThemeBuildSupport.Freeze(transformGroup23);
        path22.SetValue(UIElement.RenderTransformProperty, transformGroup23);
        grid13.AppendChild(path22);
    }

    /// <summary>Creates top level resource 229 of the dictionary (line 8101 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create459()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var adornerDecorator3 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_NavWinCP);
        contentPresenter4.SetValue(UIElement.ClipToBoundsProperty, true);
        adornerDecorator3.AppendChild(contentPresenter4);
        border2.AppendChild(adornerDecorator3);
        return new(typeof(NavigationWindow)) { VisualTree = border2 };
    }

    /// <summary>Adds more to an object of an earlier method (line 8148 of the XAML).</summary>
    /// <param name="button10">The object to add to.</param>
    private static void Create462(FrameworkElementFactory button10)
    {
        button10.SetValue(DockPanel.DockProperty, Dock.Left);
        button10.SetValue(FrameworkElement.WidthProperty, Double40);
        button10.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(NavigationWindow.CanGoForwardProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 8154 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create463(FrameworkElementFactory dockPanel3)
    {
        var border11 = new FrameworkElementFactory(typeof(Border));
        var adornerDecorator12 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter13 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_NavWinCP);
        contentPresenter13.SetValue(UIElement.ClipToBoundsProperty, true);
        adornerDecorator12.AppendChild(contentPresenter13);
        border11.AppendChild(adornerDecorator12);
        dockPanel3.AppendChild(border11);
    }

    /// <summary>Creates top level resource 233 of the dictionary (line 8180 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create465()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("4,4,21,4"));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 234 of the dictionary (line 8194 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create466()
    {
        var style1 = new Style(typeof(TextBox));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.NameProperty,
                new Binding
                {
                    Path = new(Text03, AutomationProperties.NameProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ComboBox) },
                    Mode = BindingMode.OneWay
                }));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.LabeledByProperty,
                new Binding
                {
                    Path = new(Text03, AutomationProperties.LabeledByProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ComboBox) },
                    Mode = BindingMode.OneWay
                }));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.HelpTextProperty,
                new Binding
                {
                    Path = new(Text03, AutomationProperties.HelpTextProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ComboBox) },
                    Mode = BindingMode.OneWay
                }));
        Create467(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8211 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create467(Style style1)
    {
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var scrollViewer3 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer3.SetValue(UIElement.FocusableProperty, false);
        scrollViewer3.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        scrollViewer3.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        scrollViewer3.SetValue(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var controlTemplate2 = new ControlTemplate(typeof(TextBox)) { VisualTree = scrollViewer3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
    }

    /// <summary>Creates top level resource 235 of the dictionary (line 8254 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create468()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, double.NaN));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, double.NaN));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Press));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition5.SetValue(DefinitionBase.SharedSizeGroupProperty, TextComboBoxButton);
        grid3.AppendChild(columnDefinition5);
        var scrollChrome6 = new FrameworkElementFactory(typeof(ScrollChrome), TextChrome);
        scrollChrome6.SetValue(ScrollChrome.HasOuterBorderProperty, false);
        scrollChrome6.SetValue(ScrollChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        scrollChrome6.SetValue(ScrollChrome.RenderPressedProperty, new TemplateBindingExtension(ToggleButton.IsCheckedProperty));
        scrollChrome6.SetValue(Grid.ColumnProperty, 1);
        scrollChrome6.SetResourceReference(FrameworkElement.WidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        scrollChrome6.SetValue(ScrollChrome.ScrollGlyphProperty, ScrollGlyph.DownArrow);
        scrollChrome6.SetValue(ScrollChrome.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text1000));
        grid3.AppendChild(scrollChrome6);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8323 of the XAML).</summary>
    /// <param name="grid2">The object to add to.</param>
    private static void Create471(FrameworkElementFactory grid2)
    {
        var popup10 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup10.SetValue(Popup.AllowsTransparencyProperty, true);
        popup10.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup10.SetValue(UIElement.FocusableProperty, false);
        popup10.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        var systemDropShadowChrome11 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome11.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        systemDropShadowChrome11.SetValue(FrameworkElement.MinWidthProperty, new TemplateBindingExtension(FrameworkElement.ActualWidthProperty));
        systemDropShadowChrome11.SetValue(FrameworkElement.MaxHeightProperty, new TemplateBindingExtension(ComboBox.MaxDropDownHeightProperty));
        var border12 = new FrameworkElementFactory(typeof(Border), TextDropDownBorder);
        border12.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
        border12.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border12.SetResourceReference(Border.BorderBrushProperty, SystemColors.WindowFrameBrushKey);
        var scrollViewer13 = new FrameworkElementFactory(typeof(ScrollViewer), TextDropDownScrollViewer);
        var grid14 = new FrameworkElementFactory(typeof(Grid));
        grid14.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas15 = new FrameworkElementFactory(typeof(Canvas));
        canvas15.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas15.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas15.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas15.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle16 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle16.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextDropDownBorder });
        rectangle16.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextDropDownBorder });
        rectangle16.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextDropDownBorder });
        canvas15.AppendChild(rectangle16);
        grid14.AppendChild(canvas15);
        var itemsPresenter17 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        Create472(itemsPresenter17);
        grid14.AppendChild(itemsPresenter17);
        scrollViewer13.AppendChild(grid14);
        border12.AppendChild(scrollViewer13);
        systemDropShadowChrome11.AppendChild(border12);
        popup10.AppendChild(systemDropShadowChrome11);
        grid2.AppendChild(popup10);
    }

    /// <summary>Adds more to an object of an earlier method (line 8346 of the XAML).</summary>
    /// <param name="itemsPresenter17">The object to add to.</param>
    private static void Create472(FrameworkElementFactory itemsPresenter17)
    {
        itemsPresenter17.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        itemsPresenter17.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 8355 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create473(ControlTemplate controlTemplate1)
    {
        var trigger10 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger10.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double95, TextDropDownBorder));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger11.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(Text335EA8), TextBd));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        trigger12.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
        controlTemplate1.Triggers.Add(trigger12);
        var multiTrigger13 = new MultiTrigger();
        multiTrigger13.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger13.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger13.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate1.Triggers.Add(multiTrigger13);
        var trigger14 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger14.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger14.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate1.Triggers.Add(trigger14);
        var trigger15 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextDropDownScrollViewer };
        trigger15.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        trigger15.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        controlTemplate1.Triggers.Add(trigger15);
    }

    /// <summary>Adds more to an object of an earlier method (line 8445 of the XAML).</summary>
    /// <param name="columnDefinition8">The object to add to.</param>
    private static void Create475(FrameworkElementFactory columnDefinition8)
    {
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition8.SetValue(DefinitionBase.SharedSizeGroupProperty, TextComboBoxButton);
    }

    /// <summary>Adds more to an object of an earlier method (line 8465 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create477(FrameworkElementFactory grid3)
    {
        var popup9 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup9.SetValue(Popup.AllowsTransparencyProperty, true);
        popup9.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup9.SetValue(UIElement.FocusableProperty, false);
        popup9.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        var systemDropShadowChrome10 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome10.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        systemDropShadowChrome10.SetValue(FrameworkElement.MinWidthProperty, new TemplateBindingExtension(FrameworkElement.ActualWidthProperty));
        systemDropShadowChrome10.SetValue(FrameworkElement.MaxHeightProperty, new TemplateBindingExtension(ComboBox.MaxDropDownHeightProperty));
        var border11 = new FrameworkElementFactory(typeof(Border), TextDropDownBorder);
        border11.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
        border11.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border11.SetResourceReference(Border.BorderBrushProperty, SystemColors.WindowFrameBrushKey);
        var scrollViewer12 = new FrameworkElementFactory(typeof(ScrollViewer), TextDropDownScrollViewer);
        var grid13 = new FrameworkElementFactory(typeof(Grid));
        grid13.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas14 = new FrameworkElementFactory(typeof(Canvas));
        canvas14.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas14.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas14.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas14.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle15 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle15.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextDropDownBorder });
        rectangle15.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextDropDownBorder });
        rectangle15.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextDropDownBorder });
        canvas14.AppendChild(rectangle15);
        grid13.AppendChild(canvas14);
        var itemsPresenter16 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        Create478(itemsPresenter16);
        grid13.AppendChild(itemsPresenter16);
        scrollViewer12.AppendChild(grid13);
        border11.AppendChild(scrollViewer12);
        systemDropShadowChrome10.AppendChild(border11);
        popup9.AppendChild(systemDropShadowChrome10);
        grid3.AppendChild(popup9);
    }

    /// <summary>Adds more to an object of an earlier method (line 8488 of the XAML).</summary>
    /// <param name="itemsPresenter16">The object to add to.</param>
    private static void Create478(FrameworkElementFactory itemsPresenter16)
    {
        itemsPresenter16.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        itemsPresenter16.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 8497 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create479(ControlTemplate controlTemplate2)
    {
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = ComboBox.IsSelectionBoxHighlightedProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = ComboBox.IsDropDownOpenProperty, Value = false });
        multiTrigger9.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(multiTrigger9);
        var trigger10 = new Trigger { Property = ComboBox.IsSelectionBoxHighlightedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), "SelectedItemBorder"));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger11.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger12.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double95, TextDropDownBorder));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger13.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(Text335EA8), TextBd));
        controlTemplate2.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger14.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        trigger14.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
        controlTemplate2.Triggers.Add(trigger14);
        var multiTrigger15 = new MultiTrigger();
        multiTrigger15.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger15.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger15.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate2.Triggers.Add(multiTrigger15);
        var trigger16 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextDropDownScrollViewer };
        Create480(trigger16);
        controlTemplate2.Triggers.Add(trigger16);
    }

    /// <summary>Adds more to an object of an earlier method (line 8554 of the XAML).</summary>
    /// <param name="trigger16">The object to add to.</param>
    private static void Create480(Trigger trigger16)
    {
        trigger16.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        trigger16.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
    }

    /// <summary>Adds more to an object of an earlier method (line 8655 of the XAML).</summary>
    /// <param name="path10">The object to add to.</param>
    private static void Create485(FrameworkElementFactory path10)
    {
        var scaleTransform17 = new ScaleTransform { ScaleX = Double0_667, ScaleY = Double0_667 };
        ThemeBuildSupport.Freeze(scaleTransform17);
        path10.SetValue(FrameworkElement.LayoutTransformProperty, scaleTransform17);
    }

    /// <summary>Adds more to an object of an earlier method (line 8677 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create487(FrameworkElementFactory dockPanel3)
    {
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_FrameCP");
        dockPanel3.AppendChild(contentPresenter10);
    }

    /// <summary>Adds more to an object of an earlier method (line 8681 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create488(ControlTemplate controlTemplate1)
    {
        var multiTrigger10 = new MultiTrigger();
        multiTrigger10.Conditions.Add(new Condition { Property = Frame.CanGoForwardProperty, Value = false });
        multiTrigger10.Conditions.Add(new Condition { Property = Frame.CanGoBackProperty, Value = false });
        multiTrigger10.Setters.Add(new Setter(UIElement.IsEnabledProperty, false, TextNavMenu));
        controlTemplate1.Triggers.Add(multiTrigger10);
    }

    /// <summary>Creates top level resource 240 of the dictionary (line 8733 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create490()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#316AC5") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 241 of the dictionary (line 8735 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create491()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#ECE9D8") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 242 of the dictionary (line 8737 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create492()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#B4B1A3") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 243 of the dictionary (line 8739 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create493()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#C5C2B8") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 244 of the dictionary (line 8741 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create494()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#C1D2EE") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 246 of the dictionary (line 8745 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create496()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#E1E6E8") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 247 of the dictionary (line 8747 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create497()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#98B5E2") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 248 of the dictionary (line 8749 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create498()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#4B4B6F") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 249 of the dictionary (line 8751 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create499()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#8A867A") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 250 of the dictionary (line 8753 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create500()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FCFCF9") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 252 of the dictionary (line 8757 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create502()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FBFBF9"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#F7F5EF"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 253 of the dictionary (line 8767 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create503()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EBE9ED"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FBF9FB"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush
        {
            StartPoint = ThemeBuildSupport.PointOf(Text00),
            EndPoint = ThemeBuildSupport.PointOf("688,0"),
            MappingMode = BrushMappingMode.Absolute
        };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 254 of the dictionary (line 8778 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create504()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FAF9F5"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EBE7E0"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#C0C0A8"), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#A3A37C"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 255 of the dictionary (line 8792 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create505()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FAF9F5"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EBE7E0"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#C0C0A8"), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#A3A37C"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text102) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 256 of the dictionary (line 8806 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create506()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#C1BEB3") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 257 of the dictionary (line 8808 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create507()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EFEEEB"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E1E1DA"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#98987E"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 258 of the dictionary (line 8820 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create508()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EFEEEB"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E1E1DA"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#98987E"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text102) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 259 of the dictionary (line 8836 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create509()
    {
        return ThemeBuildSupport.GeometryOf("M 0,2.5 L 2.5,5 L 7,0.5");
    }

    /// <summary>Creates top level resource 260 of the dictionary (line 8838 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create510()
    {
        var style1 = new Style(typeof(Border));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0000)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,11,0")));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("3,3,3,3")));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 9175 of the XAML).</summary>
    /// <param name="border7">The object to add to.</param>
    private static void Create523(FrameworkElementFactory border7)
    {
        border7.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 9229 of the XAML).</summary>
    /// <param name="itemsPresenter15">The object to add to.</param>
    private static void Create527(FrameworkElementFactory itemsPresenter15)
    {
        itemsPresenter15.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
    }

    /// <summary>Adds more to an object of an earlier method (line 9304 of the XAML).</summary>
    /// <param name="trigger13">The object to add to.</param>
    private static void Create529(Trigger trigger13)
    {
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger13.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true, TextShdw));
        trigger13.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
    }

    /// <summary>Adds more to an object of an earlier method (line 9314 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create530(ControlTemplate controlTemplate2)
    {
        var trigger14 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger14.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double95, TextDropDownBorder));
        controlTemplate2.Triggers.Add(trigger14);
        var multiTrigger15 = new MultiTrigger();
        multiTrigger15.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger15.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger15.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate2.Triggers.Add(multiTrigger15);
        var multiTrigger16 = new MultiTrigger();
        multiTrigger16.Conditions.Add(new Condition { Property = UIElement.IsKeyboardFocusWithinProperty, Value = true });
        multiTrigger16.Conditions.Add(new Condition { Property = ComboBox.IsDropDownOpenProperty, Value = false });
        multiTrigger16.Conditions.Add(new Condition { Property = ComboBox.IsEditableProperty, Value = false });
        multiTrigger16.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(multiTrigger16);
        var trigger17 = new Trigger { Property = ComboBox.IsEditableProperty, Value = true };
        trigger17.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        trigger17.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        controlTemplate2.Triggers.Add(trigger17);
        var trigger18 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextDropDownScrollViewer };
        trigger18.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        trigger18.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        controlTemplate2.Triggers.Add(trigger18);
    }

    /// <summary>Adds more to an object of an earlier method (line 9556 of the XAML).</summary>
    /// <param name="textBlock13">The object to add to.</param>
    private static void Create538(FrameworkElementFactory textBlock13)
    {
        textBlock13.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
    }

    /// <summary>Adds more to an object of an earlier method (line 9632 of the XAML).</summary>
    /// <param name="contentPresenter10">The object to add to.</param>
    private static void Create541(FrameworkElementFactory contentPresenter10)
    {
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 9660 of the XAML).</summary>
    /// <param name="columnDefinition18">The object to add to.</param>
    private static void Create543(FrameworkElementFactory columnDefinition18)
    {
        columnDefinition18.SetValue(ColumnDefinition.MinWidthProperty, Double24);
        columnDefinition18.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition18.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
    }

    /// <summary>Adds more to an object of an earlier method (line 9751 of the XAML).</summary>
    /// <param name="trigger18">The object to add to.</param>
    private static void Create547(Trigger trigger18)
    {
        trigger18.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
    }

    /// <summary>Adds more to an object of an earlier method (line 9790 of the XAML).</summary>
    /// <param name="contentPresenter17">The object to add to.</param>
    private static void Create549(FrameworkElementFactory contentPresenter17)
    {
        contentPresenter17.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 9880 of the XAML).</summary>
    /// <param name="contentPresenter29">The object to add to.</param>
    private static void Create553(FrameworkElementFactory contentPresenter29)
    {
        contentPresenter29.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 9907 of the XAML).</summary>
    /// <param name="columnDefinition36">The object to add to.</param>
    private static void Create555(FrameworkElementFactory columnDefinition36)
    {
        columnDefinition36.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
    }

    /// <summary>Adds more to an object of an earlier method (line 9910 of the XAML).</summary>
    /// <param name="columnDefinition37">The object to add to.</param>
    private static void Create556(FrameworkElementFactory columnDefinition37)
    {
        columnDefinition37.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text33));
    }

    /// <summary>Adds more to an object of an earlier method (line 10042 of the XAML).</summary>
    /// <param name="trigger9">The object to add to.</param>
    private static void Create560(Trigger trigger9)
    {
        trigger9.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.SizeAll));
    }

    /// <summary>Adds more to an object of an earlier method (line 10082 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private static void Create562(FrameworkElementFactory path8)
    {
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0.5 4 L 6.5 4 L 3.5 7 Z"));
    }

    /// <summary>Adds more to an object of an earlier method (line 10084 of the XAML).</summary>
    /// <param name="canvas5">The object to add to.</param>
    private static void Create563(FrameworkElementFactory canvas5)
    {
        var path9 = new FrameworkElementFactory(typeof(ShapePath));
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M -0.5 3 L 5.5 3 L 2.5 6 Z"));
        canvas5.AppendChild(path9);
    }

    /// <summary>Adds more to an object of an earlier method (line 10143 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private static void Create566(FrameworkElementFactory path8)
    {
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 3.5 0.5 L 7 3.5 L 4 6.5 Z"));
    }

    /// <summary>Adds more to an object of an earlier method (line 10145 of the XAML).</summary>
    /// <param name="canvas5">The object to add to.</param>
    private static void Create567(FrameworkElementFactory canvas5)
    {
        var path9 = new FrameworkElementFactory(typeof(ShapePath));
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 3 -0.5 L 6 2.5 L 3 5.5 Z"));
        canvas5.AppendChild(path9);
    }

    /// <summary>Adds more to an object of an earlier method (line 10328 of the XAML).</summary>
    /// <param name="controlTemplate3">The object to add to.</param>
    private static void Create574(ControlTemplate controlTemplate3)
    {
        var trigger14 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger14.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate3.Triggers.Add(trigger14);
    }
}
