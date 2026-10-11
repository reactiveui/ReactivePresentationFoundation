// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero/themes/Aero.NormalColor.xaml.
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

namespace Microsoft.Windows.Themes;

/// <summary>Part 10 of the theme dictionary themes/aero.normalcolor: static methods that create its resources.</summary>
internal sealed partial class AeroNormalColorDictionary
{
    /// <summary>Creates top level resource 136 of the dictionary (line 4494 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create291()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#33B5DA"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#335799"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 137 of the dictionary (line 4505 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create292()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E3E8F4"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#CFD7EB"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E9ECFA"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 138 of the dictionary (line 4516 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create293()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = SystemColors.HighlightColor, Opacity = Double0_25 };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4553 of the XAML).</summary>
    /// <param name="contentPresenter5">The object to add to.</param>
    private static void Create295(FrameworkElementFactory contentPresenter5)
    {
        contentPresenter5.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("24,5,21,5"));
    }

    /// <summary>Adds more to an object of an earlier method (line 4645 of the XAML).</summary>
    /// <param name="rectangle10">The object to add to.</param>
    private static void Create298(FrameworkElementFactory rectangle10)
    {
        rectangle10.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextSubMenuBorder });
        rectangle10.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextSubMenuBorder });
        rectangle10.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextSubMenuBorder });
    }

    /// <summary>Adds more to an object of an earlier method (line 4651 of the XAML).</summary>
    /// <param name="grid8">The object to add to.</param>
    private static void Create299(FrameworkElementFactory grid8)
    {
        var itemsPresenter11 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        itemsPresenter11.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter11.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        grid8.AppendChild(itemsPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 4696 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create302(ControlTemplate controlTemplate2)
    {
        var trigger11 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "HighlightBorder"));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#A5AABE"), TextArrow));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger13.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true, TextShdw));
        trigger13.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate2.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        trigger14.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        trigger14.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        controlTemplate2.Triggers.Add(trigger14);
    }

    /// <summary>Creates top level resource 141 of the dictionary (line 4735 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create303()
    {
        var style1 = new Style(typeof(Menu));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var itemsPanelTemplate2 = new ItemsPanelTemplate { VisualTree = dockPanel3 };
        style1.Setters.Add(new Setter(ItemsControl.ItemsPanelProperty, itemsPanelTemplate2));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style1.Setters.Add(new Setter(Menu.IsMainMenuProperty, false));
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        var controlTemplate4 = new ControlTemplate(typeof(Menu)) { VisualTree = itemsPresenter5 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate4));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4988 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create312(FrameworkElementFactory dockPanel3)
    {
        var grid11 = new FrameworkElementFactory(typeof(Grid));
        var adornerDecorator12 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter13 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_NavWinCP);
        contentPresenter13.SetValue(UIElement.ClipToBoundsProperty, true);
        adornerDecorator12.AppendChild(contentPresenter13);
        grid11.AppendChild(adornerDecorator12);
        var resizeGrip14 = new FrameworkElementFactory(typeof(ResizeGrip), TextWindowResizeGrip);
        resizeGrip14.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        resizeGrip14.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        resizeGrip14.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        resizeGrip14.SetValue(Control.IsTabStopProperty, false);
        grid11.AppendChild(resizeGrip14);
        dockPanel3.AppendChild(grid11);
    }

    /// <summary>Adds more to an object of an earlier method (line 5005 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create313(ControlTemplate controlTemplate1)
    {
        var trigger11 = new Trigger { Property = NavigationWindow.ShowsNavigationUIProperty, Value = false };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "NavChrome"));
        controlTemplate1.Triggers.Add(trigger11);
        var multiTrigger12 = new MultiTrigger();
        multiTrigger12.Conditions.Add(new Condition { Property = Window.ResizeModeProperty, Value = ResizeMode.CanResizeWithGrip });
        multiTrigger12.Conditions.Add(new Condition { Property = Window.WindowStateProperty, Value = WindowState.Normal });
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextWindowResizeGrip));
        controlTemplate1.Triggers.Add(multiTrigger12);
        var multiTrigger13 = new MultiTrigger();
        multiTrigger13.Conditions.Add(new Condition { Property = NavigationWindow.CanGoForwardProperty, Value = false });
        multiTrigger13.Conditions.Add(new Condition { Property = NavigationWindow.CanGoBackProperty, Value = false });
        multiTrigger13.Setters.Add(new Setter(UIElement.IsEnabledProperty, false, TextNavMenu));
        controlTemplate1.Triggers.Add(multiTrigger13);
    }

    /// <summary>Creates top level resource 146 of the dictionary (line 5056 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create315()
    {
        var style1 = new Style(typeof(Page));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Page.BackgroundProperty));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(Page.ContentProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate { VisualTree = border3 };
        style1.Setters.Add(new Setter(Page.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 147 of the dictionary (line 5073 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create316()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#B2B2B2"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#8C8C8C"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text01), StartPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 148 of the dictionary (line 5083 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create317()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#BABABA"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#C7C7C7"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#BABABA"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text102), StartPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 149 of the dictionary (line 5095 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create318()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text80FFFFFF), Offset = Double0_05 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text00FFFFFF), Offset = Double0_25 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 150 of the dictionary (line 5105 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create319()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text50FFFFFF), Offset = Double0_5385 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text00FFFFFF), Offset = Double0_5385 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 151 of the dictionary (line 5115 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create320()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#90FFFFFF"), Offset = Double0_5385 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text00FFFFFF), Offset = Double0_5385 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 152 of the dictionary (line 5125 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static RadialGradientBrush Create321()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text60FFFFC4), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text00FFFFC4), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var radialGradientBrush1 = new RadialGradientBrush { RadiusX = 1.0, RadiusY = 1.0, RelativeTransform = ThemeBuildSupport.TransformOf("1,0,0,1,0.5,0.5") };
        radialGradientBrush1.GradientStops.Add(gradientStop2);
        radialGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(radialGradientBrush1);
        return radialGradientBrush1;
    }

    /// <summary>Creates top level resource 153 of the dictionary (line 5136 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create322()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text60FFFFC4), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text00FFFFC4), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text01), EndPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 154 of the dictionary (line 5146 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static RadialGradientBrush Create323()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text60FFFFC4), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text00FFFFC4), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var radialGradientBrush1 = new RadialGradientBrush { RadiusX = 1.0, RadiusY = 1.0, RelativeTransform = ThemeBuildSupport.TransformOf("1,0,0,1,-0.5,0.5") };
        radialGradientBrush1.GradientStops.Add(gradientStop2);
        radialGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(radialGradientBrush1);
        return radialGradientBrush1;
    }

    /// <summary>Creates top level resource 155 of the dictionary (line 5158 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create324()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#0C000000"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#20000000"), Offset = Double0_3 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#00000000"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text102) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 156 of the dictionary (line 5170 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create325()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#00000000"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#20000000"), Offset = Double0_7 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#0C000000"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text102) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 157 of the dictionary (line 5183 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create326()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text00FFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text60FFFFFF), Offset = Double0_4 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text60FFFFFF), Offset = Double0_6 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text00FFFFFF), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text102) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5296 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create332(FrameworkElementFactory grid3)
    {
        var border9 = new FrameworkElementFactory(typeof(Border));
        border9.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border9.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border9.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text2));
        grid3.AppendChild(border9);
    }

    /// <summary>Adds more to an object of an earlier method (line 5301 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create333(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = ProgressBar.OrientationProperty, Value = Orientation.Vertical };
        var rotateTransform10 = new RotateTransform { Angle = DoubleMinus90 };
        ThemeBuildSupport.Freeze(rotateTransform10);
        trigger9.Setters.Add(new Setter(FrameworkElement.LayoutTransformProperty, rotateTransform10, "TemplateRoot"));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger11 = new Trigger { Property = ProgressBar.IsIndeterminateProperty, Value = true };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "LeftDark"));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "RightDark"));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "LeftLight"));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "CenterLight"));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "RightLight"));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "Indicator"));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = ProgressBar.IsIndeterminateProperty, Value = false };
        trigger12.Setters.Add(new Setter(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf("#80B5FFA9"), "Animation"));
        controlTemplate2.Triggers.Add(trigger12);
    }

    /// <summary>Creates top level resource 160 of the dictionary (line 5395 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create335()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = Double0_3 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#BBC5D7"), Offset = Double0_75 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#6D83A9"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf("0,0.25"), EndPoint = ThemeBuildSupport.PointOf("1,0.75") };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 163 of the dictionary (line 5464 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create338()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E1E1E1"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextEDEDED), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextEDEDED), Offset = Double0_8 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E3E3E3"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 164 of the dictionary (line 5478 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create339()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E1E1E1"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextEDEDED), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextEDEDED), Offset = Double0_8 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E3E3E3"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text102) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 165 of the dictionary (line 5497 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create340()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        var scrollChrome3 = new FrameworkElementFactory(typeof(ScrollChrome), TextChrome);
        scrollChrome3.SetValue(ScrollChrome.ScrollGlyphProperty, new TemplateBindingExtension(ScrollChrome.ScrollGlyphProperty));
        scrollChrome3.SetValue(ScrollChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        scrollChrome3.SetValue(ScrollChrome.RenderPressedProperty, new TemplateBindingExtension(ButtonBase.IsPressedProperty));
        scrollChrome3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = scrollChrome3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 166 of the dictionary (line 5522 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create341()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        var scrollChrome3 = new FrameworkElementFactory(typeof(ScrollChrome), TextChrome);
        scrollChrome3.SetValue(ScrollChrome.ScrollGlyphProperty, new TemplateBindingExtension(ScrollChrome.ScrollGlyphProperty));
        scrollChrome3.SetValue(ScrollChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        scrollChrome3.SetValue(ScrollChrome.RenderPressedProperty, new TemplateBindingExtension(Thumb.IsDraggingProperty));
        scrollChrome3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = scrollChrome3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 167 of the dictionary (line 5545 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create342()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        rectangle3.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.WidthProperty));
        rectangle3.SetValue(FrameworkElement.HeightProperty, new TemplateBindingExtension(FrameworkElement.HeightProperty));
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 170 of the dictionary (line 5729 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create354()
    {
        var style1 = new Style(typeof(ScrollViewer));
        var trigger2 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger2.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        style1.Triggers.Add(trigger2);
        return style1;
    }

    /// <summary>Creates top level resource 171 of the dictionary (line 5743 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create355()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,2,0,2")));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border3.SetValue(FrameworkElement.HeightProperty, 1.0);
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 172 of the dictionary (line 5770 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create356()
    {
        return ThemeBuildSupport.GeometryOf(TextM4575A110003585L3585A1100045);
    }

    /// <summary>Creates top level resource 173 of the dictionary (line 5773 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create357()
    {
        return ThemeBuildSupport.GeometryOf("M 3.5,-7.5 L -3.5,-7.5 L -3.5,4.5 L 0,8 L 3.5,4.5 Z");
    }

    /// <summary>Creates top level resource 174 of the dictionary (line 5776 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create358()
    {
        return ThemeBuildSupport.GeometryOf("M 2.5,-6.5 L -2.5,-6.5 L -2.5,4.5 L 0,7 L 2.5 4.5 Z");
    }

    /// <summary>Creates top level resource 175 of the dictionary (line 5779 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create359()
    {
        return ThemeBuildSupport.GeometryOf("M 4.5,-8.5 L -4.5,-8.5 L -4.5,4.5 L -0.5,8.5 L 0.5,8.5 L 4.5,4.5 Z");
    }

    /// <summary>Creates top level resource 176 of the dictionary (line 5783 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create360()
    {
        return ThemeBuildSupport.GeometryOf(TextM595A110014105L4105A11001595);
    }

    /// <summary>Creates top level resource 177 of the dictionary (line 5786 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create361()
    {
        return ThemeBuildSupport.GeometryOf("M -4,-9.5 L 4,-9.5 L 4,9.5 L -4,9.5 Z");
    }

    /// <summary>Creates top level resource 178 of the dictionary (line 5789 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create362()
    {
        return ThemeBuildSupport.GeometryOf("M -5,-10.5 L 5,-10.5 L 5,10.5 L -5,10.5 Z");
    }

    /// <summary>Creates top level resource 179 of the dictionary (line 5795 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create363()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextF0EFEF), Offset = Double0_4 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextD6D5D5), Offset = Double0_8 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text01), StartPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 180 of the dictionary (line 5807 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create364()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextF0EFEF), Offset = Double0_4 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextD6D5D5), Offset = Double0_8 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text00), StartPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 181 of the dictionary (line 5821 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create365()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextF0EFEF), Offset = Double0_4 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextD6D5D5), Offset = Double0_8 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text102), StartPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 182 of the dictionary (line 5833 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create366()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextF0EFEF), Offset = Double0_4 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextD6D5D5), Offset = Double0_8 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text00), StartPoint = ThemeBuildSupport.PointOf(Text102) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 183 of the dictionary (line 5847 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create367()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite2), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextB8E2F9), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextB0DFF8), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text01), StartPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 184 of the dictionary (line 5859 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create368()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite2), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextB8E2F9), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextB0DFF8), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text00), StartPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 185 of the dictionary (line 5872 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create369()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite2), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextB8E2F9), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextB0DFF8), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text102), StartPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 186 of the dictionary (line 5885 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create370()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite2), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextB8E2F9), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextB0DFF8), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text00), StartPoint = ThemeBuildSupport.PointOf(Text102) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 187 of the dictionary (line 5899 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create371()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#3C7FB1") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 188 of the dictionary (line 5901 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create372()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextB8E4FA), Offset = Double0_25 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text5EB4E3), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text4C8BB4), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text01), StartPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 189 of the dictionary (line 5913 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create373()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextB8E4FA), Offset = Double0_25 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text5EB4E3), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text4C8BB4), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text00), StartPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 190 of the dictionary (line 5925 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create374()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextB8E4FA), Offset = Double0_25 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text5EB4E3), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text4C8BB4), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text102), StartPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 191 of the dictionary (line 5937 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create375()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextB8E4FA), Offset = Double0_25 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text5EB4E3), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text4C8BB4), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text00), StartPoint = ThemeBuildSupport.PointOf(Text102) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 192 of the dictionary (line 5949 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create376()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#2C628B") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 193 of the dictionary (line 5953 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create377()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFE7EAEA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 194 of the dictionary (line 5955 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create378()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFAEB1AF), Offset = Double0_1 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text01), StartPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 195 of the dictionary (line 5968 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create379()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 199 of the dictionary (line 6242 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create388()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFAEB1AF), Offset = Double0_1 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text102), StartPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6549 of the XAML).</summary>
    /// <param name="tickBar9">The object to add to.</param>
    private static void Create399(FrameworkElementFactory tickBar9)
    {
        tickBar9.SetValue(Grid.RowProperty, Int2);
        tickBar9.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        tickBar9.SetValue(TickBar.PlacementProperty, TickBarPlacement.Bottom);
        tickBar9.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        tickBar9.SetValue(FrameworkElement.HeightProperty, Double4);
    }

    /// <summary>Adds more to an object of an earlier method (line 6670 of the XAML).</summary>
    /// <param name="tickBar18">The object to add to.</param>
    private static void Create404(FrameworkElementFactory tickBar18)
    {
        tickBar18.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        tickBar18.SetValue(FrameworkElement.WidthProperty, Double4);
    }

    /// <summary>Creates top level resource 204 of the dictionary (line 6779 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create408()
    {
        var style1 = new Style(typeof(StatusBar));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf("#FFF1EDED")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.StatusFontFamilyKey)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.StatusFontSizeKey)));
        style1.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.StatusFontStyleKey)));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.StatusFontWeightKey)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var itemsPresenter4 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(itemsPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(StatusBar)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 205 of the dictionary (line 6807 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create409()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 1.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 1.0));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 206 of the dictionary (line 6828 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create410()
    {
        var style1 = new Style(typeof(StatusBarItem));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text32)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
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
        var controlTemplate2 = new ControlTemplate(typeof(StatusBarItem)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 207 of the dictionary (line 6867 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create411()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#8C8E94") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6902 of the XAML).</summary>
    /// <param name="tabPanel8">The object to add to.</param>
    private static void Create413(FrameworkElementFactory tabPanel8)
    {
        tabPanel8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,2,0"));
        tabPanel8.SetValue(Panel.IsItemsHostProperty, true);
    }
}
