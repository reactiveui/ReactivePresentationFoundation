// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Luna/Themes/Luna.NormalColor.xaml.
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

/// <summary>Part 9 of the theme dictionary themes/luna.normalcolor: static methods that create its resources.</summary>
internal sealed partial class LunaNormalColorDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 3897 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create252(ControlTemplate controlTemplate2)
    {
        var trigger11 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextHighlightBorder));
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

    /// <summary>Creates top level resource 112 of the dictionary (line 3936 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create253()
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

    /// <summary>Adds more to an object of an earlier method (line 4189 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create262(FrameworkElementFactory dockPanel3)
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

    /// <summary>Adds more to an object of an earlier method (line 4206 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create263(ControlTemplate controlTemplate1)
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

    /// <summary>Creates top level resource 117 of the dictionary (line 4257 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create265()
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

    /// <summary>Creates top level resource 118 of the dictionary (line 4276 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create266()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#ABEDAC"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#2ED331"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#8EE790"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text012), StartPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4341 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create268(ControlTemplate controlTemplate2)
    {
        var trigger15 = new Trigger { Property = ProgressBar.OrientationProperty, Value = Orientation.Vertical };
        var rotateTransform16 = new RotateTransform { Angle = DoubleMinus90 };
        ThemeBuildSupport.Freeze(rotateTransform16);
        trigger15.Setters.Add(new Setter(FrameworkElement.LayoutTransformProperty, rotateTransform16, "TemplateRoot"));
        controlTemplate2.Triggers.Add(trigger15);
    }

    /// <summary>Creates top level resource 121 of the dictionary (line 4404 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create270()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#B8B4A2") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 123 of the dictionary (line 4449 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create272()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextEEEDE5) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 124 of the dictionary (line 4451 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Pen Create273()
    {
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#00A0B5D3"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFA0B5D3"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FF7C9FD3"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush2 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush2.GradientStops.Add(gradientStop3);
        linearGradientBrush2.GradientStops.Add(gradientStop4);
        linearGradientBrush2.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush2);
        var pen1 = new Pen { Thickness = 1.0, Brush = linearGradientBrush2 };
        ThemeBuildSupport.Freeze(pen1);
        return pen1;
    }

    /// <summary>Creates top level resource 125 of the dictionary (line 4467 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Pen Create274()
    {
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#00CCCCBA"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFCCCCBA"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFC4C4AF"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush2 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush2.GradientStops.Add(gradientStop3);
        linearGradientBrush2.GradientStops.Add(gradientStop4);
        linearGradientBrush2.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush2);
        var pen1 = new Pen { Thickness = 1.0, Brush = linearGradientBrush2 };
        ThemeBuildSupport.Freeze(pen1);
        return pen1;
    }

    /// <summary>Creates top level resource 126 of the dictionary (line 4483 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create275()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextEEEDE5), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextEEEDE5), Offset = Double0_05 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#F3F1EC"), Offset = Double0_06 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FEFEFE"), Offset = Double0_94 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextEEEDE5), Offset = Double0_95 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextEEEDE5), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text002), EndPoint = ThemeBuildSupport.PointOf("0, 1") };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        linearGradientBrush1.GradientStops.Add(gradientStop6);
        linearGradientBrush1.GradientStops.Add(gradientStop7);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 127 of the dictionary (line 4501 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create276()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextD7D5C2), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextD7D5C2), Offset = Double0_05 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E3DED3"), Offset = Double0_06 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FDFDF6"), Offset = Double0_94 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextD7D5C2), Offset = Double0_95 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextD7D5C2), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text002), EndPoint = ThemeBuildSupport.PointOf("0, 1") };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        linearGradientBrush1.GradientStops.Add(gradientStop6);
        linearGradientBrush1.GradientStops.Add(gradientStop7);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 128 of the dictionary (line 4519 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create277()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextEEEDE5), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextEEEDE5), Offset = Double0_05 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#F3F1EC"), Offset = Double0_06 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FEFEFE"), Offset = Double0_94 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextEEEDE5), Offset = Double0_95 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextEEEDE5), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text002), EndPoint = ThemeBuildSupport.PointOf("1, 0") };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        linearGradientBrush1.GradientStops.Add(gradientStop6);
        linearGradientBrush1.GradientStops.Add(gradientStop7);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 129 of the dictionary (line 4537 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create278()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextD7D5C2), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextD7D5C2), Offset = Double0_05 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E3DED3"), Offset = Double0_06 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FDFDF6"), Offset = Double0_94 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextD7D5C2), Offset = Double0_95 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextD7D5C2), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text002), EndPoint = ThemeBuildSupport.PointOf("1, 0") };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        linearGradientBrush1.GradientStops.Add(gradientStop6);
        linearGradientBrush1.GradientStops.Add(gradientStop7);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 130 of the dictionary (line 4560 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create279()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        var scrollChrome3 = new FrameworkElementFactory(typeof(ScrollChrome), TextChrome);
        scrollChrome3.SetValue(ScrollChrome.ThemeColorProperty, ThemeColor.NormalColor);
        scrollChrome3.SetValue(ScrollChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        scrollChrome3.SetValue(ScrollChrome.RenderPressedProperty, new TemplateBindingExtension(ButtonBase.IsPressedProperty));
        scrollChrome3.SetValue(ScrollChrome.ScrollGlyphProperty, new TemplateBindingExtension(ScrollChrome.ScrollGlyphProperty));
        scrollChrome3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = scrollChrome3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 131 of the dictionary (line 4586 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create280()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        var scrollChrome3 = new FrameworkElementFactory(typeof(ScrollChrome), TextChrome);
        scrollChrome3.SetValue(ScrollChrome.ThemeColorProperty, ThemeColor.NormalColor);
        scrollChrome3.SetValue(ScrollChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        scrollChrome3.SetValue(ScrollChrome.RenderPressedProperty, new TemplateBindingExtension(Thumb.IsDraggingProperty));
        scrollChrome3.SetValue(ScrollChrome.ScrollGlyphProperty, new TemplateBindingExtension(ScrollChrome.ScrollGlyphProperty));
        scrollChrome3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = scrollChrome3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 135 of the dictionary (line 4787 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create292()
    {
        var style1 = new Style(typeof(ScrollViewer));
        var trigger2 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger2.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        style1.Triggers.Add(trigger2);
        return style1;
    }

    /// <summary>Creates top level resource 136 of the dictionary (line 4801 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create293()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0202)));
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

    /// <summary>Creates top level resource 137 of the dictionary (line 4823 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create294()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#F3F3EF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 139 of the dictionary (line 4827 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create296()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text40FFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text00FFFFFF), Offset = Double0_3 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text00000000), Offset = Double0_7 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text40000000), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text102) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 140 of the dictionary (line 4842 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create297()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text40FFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text00FFFFFF), Offset = Double0_3 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text00000000), Offset = Double0_7 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text40000000), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 141 of the dictionary (line 4858 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create298()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFAEB1AF"), Offset = Double0_1 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text012), StartPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 142 of the dictionary (line 4875 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create299()
    {
        return ThemeBuildSupport.GeometryOf("M 5,-8 A 1.5 1.5 0 0 0 3.5,-9.5 L -3.5,-9.5 A 1.5 1.5 0 0 0 -5,-8 L -5,5.5 L 0,10.5 L 5,5.5 Z");
    }

    /// <summary>Creates top level resource 143 of the dictionary (line 4878 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create300()
    {
        return ThemeBuildSupport.GeometryOf("M 4.5,-6 L 4.5,-9 L -4.5,-9 L -4.5,-6 Z");
    }

    /// <summary>Creates top level resource 144 of the dictionary (line 4881 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create301()
    {
        return ThemeBuildSupport.GeometryOf("M 4.5,4 L 0,8.5 L -4.5,4 L -4.5,5 L 0,10 L 4.5,5 Z");
    }

    /// <summary>Creates top level resource 145 of the dictionary (line 4885 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create302()
    {
        return ThemeBuildSupport.GeometryOf(TextM59A151500035105L35105A15150);
    }

    /// <summary>Creates top level resource 146 of the dictionary (line 4888 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create303()
    {
        return ThemeBuildSupport.GeometryOf("M 4.5,-8 L 4.5,-10 L -4.5,-10 L -4.5,-8 Z");
    }

    /// <summary>Creates top level resource 147 of the dictionary (line 4891 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create304()
    {
        return ThemeBuildSupport.GeometryOf("M 4.5,8 L 4.5,10 L -4.5,10 L -4.5,8 Z");
    }

    /// <summary>Creates top level resource 148 of the dictionary (line 4897 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create305()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFBECBD3), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFF72838D), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text11) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 149 of the dictionary (line 4907 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create306()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text70D66F), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text46CA44), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text11) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 150 of the dictionary (line 4917 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create307()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text46CA44), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text1B9B1A), Offset = Double0_8 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text11) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 151 of the dictionary (line 4928 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create308()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text40FFFFFF), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text00FFFFFF), Offset = Double0_7 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text00000000), Offset = Double0_3 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text40000000), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text102) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 152 of the dictionary (line 4942 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create309()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFBECBD3), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFF72838D), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text11) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 153 of the dictionary (line 4952 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create310()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text46CA44), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text1B9B1A), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text11) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 154 of the dictionary (line 4962 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create311()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text70D66F), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text46CA44), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text11) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 155 of the dictionary (line 4973 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create312()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFBCE7C), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextF7B335), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text11) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 156 of the dictionary (line 4983 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create313()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFAC055), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextC7902A), Offset = Double0_8 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text11) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 157 of the dictionary (line 4993 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create314()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFAC055), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextC7902A), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text11) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 158 of the dictionary (line 5003 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create315()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFBCE7C), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextF7B335), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text11) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 159 of the dictionary (line 5014 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create316()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#70BA66"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#229412"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text11) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 160 of the dictionary (line 5024 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create317()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text46A638), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text1B770E), Offset = Double0_8 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text11) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 161 of the dictionary (line 5034 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create318()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text46A638), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text1B770E), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text11) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 162 of the dictionary (line 5045 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create319()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFF0EDE0") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 163 of the dictionary (line 5050 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create320()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 167 of the dictionary (line 5328 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create331()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFBECBD3), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFF72838D), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf("0,.5") };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 168 of the dictionary (line 5338 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create332()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text70D66F), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text46CA44), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 169 of the dictionary (line 5348 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create333()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text46CA44), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text1B9B1A), Offset = Double0_8 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 170 of the dictionary (line 5359 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create334()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text40FFFFFF), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text00FFFFFF), Offset = Double0_7 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text00000000), Offset = Double0_3 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text40000000), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 171 of the dictionary (line 5373 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create335()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFBECBD3), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFF72838D), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 172 of the dictionary (line 5383 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create336()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text46CA44), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text1B9B1A), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 173 of the dictionary (line 5393 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create337()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text70D66F), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text46CA44), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 174 of the dictionary (line 5404 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create338()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFBCE7C), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextF7B335), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 175 of the dictionary (line 5414 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create339()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFAC055), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextC7902A), Offset = Double0_8 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 176 of the dictionary (line 5424 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create340()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFAC055), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextC7902A), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 177 of the dictionary (line 5434 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create341()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFBCE7C), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextF7B335), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 178 of the dictionary (line 5445 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create342()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#70BA66"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#229412"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 179 of the dictionary (line 5455 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create343()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text46A638), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text1B770E), Offset = Double0_8 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 180 of the dictionary (line 5465 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create344()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text46A638), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text1B770E), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text102), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 182 of the dictionary (line 5478 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create346()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFAEB1AF"), Offset = Double0_1 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { EndPoint = ThemeBuildSupport.PointOf(Text102), StartPoint = ThemeBuildSupport.PointOf(Text00) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5791 of the XAML).</summary>
    /// <param name="tickBar9">The object to add to.</param>
    private static void Create360(FrameworkElementFactory tickBar9)
    {
        tickBar9.SetValue(Grid.RowProperty, Int2);
        tickBar9.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        tickBar9.SetValue(TickBar.PlacementProperty, TickBarPlacement.Bottom);
        tickBar9.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        tickBar9.SetValue(FrameworkElement.HeightProperty, Double4);
    }

    /// <summary>Adds more to an object of an earlier method (line 5907 of the XAML).</summary>
    /// <param name="tickBar18">The object to add to.</param>
    private static void Create365(FrameworkElementFactory tickBar18)
    {
        tickBar18.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        tickBar18.SetValue(FrameworkElement.WidthProperty, Double4);
    }

    /// <summary>Creates top level resource 187 of the dictionary (line 6005 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create369()
    {
        var style1 = new Style(typeof(StatusBar));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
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
}
