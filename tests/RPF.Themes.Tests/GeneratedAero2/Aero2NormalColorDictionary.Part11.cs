// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
extern alias aero2;
using System.Windows.Automation;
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

/// <summary>Part 11 of the theme dictionary themes/aero2.normalcolor: static methods that create its resources.</summary>
internal sealed partial class Aero2NormalColorDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 6487 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create474(ControlTemplate controlTemplate2)
    {
        var trigger11 = new Trigger { Property = MenuItem.IsSuspendingPopupAnimationProperty, Value = true };
        trigger11.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, TextPART_Popup));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), TextArrow));
        trigger12.Setters.Add(new Setter(Panel.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), TextPanel));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TextArrow));
        controlTemplate2.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger14.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger14.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true, TextShdw));
        trigger14.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate2.Triggers.Add(trigger14);
        var trigger15 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        trigger15.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        trigger15.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        controlTemplate2.Triggers.Add(trigger15);
    }

    /// <summary>Creates top level resource 259 of the dictionary (line 6539 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create475()
    {
        var style1 = new Style(typeof(Menu));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var itemsPanelTemplate2 = new ItemsPanelTemplate { VisualTree = dockPanel3 };
        style1.Setters.Add(new Setter(ItemsControl.ItemsPanelProperty, itemsPanelTemplate2));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0000)));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style1.Setters.Add(new Setter(Menu.IsMainMenuProperty, false));
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        var controlTemplate4 = new ControlTemplate(typeof(Menu)) { VisualTree = itemsPresenter5 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate4));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6603 of the XAML).</summary>
    /// <param name="rectangle7">The object to add to.</param>
    private static void Create477(FrameworkElementFactory rectangle7)
    {
        rectangle7.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
    }

    /// <summary>Adds more to an object of an earlier method (line 6637 of the XAML).</summary>
    /// <param name="ellipse14">The object to add to.</param>
    private static void Create479(FrameworkElementFactory ellipse14)
    {
        var gradientStop19 = new GradientStop { Color = ThemeBuildSupport.ColorOf("black"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop19);
        var gradientStop20 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#ccffffff"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop20);
        var linearGradientBrush18 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush18.GradientStops.Add(gradientStop19);
        linearGradientBrush18.GradientStops.Add(gradientStop20);
        ThemeBuildSupport.Freeze(linearGradientBrush18);
        ellipse14.SetValue(Shape.StrokeProperty, linearGradientBrush18);
    }

    /// <summary>Adds more to an object of an earlier method (line 6651 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private static void Create480(FrameworkElementFactory grid13)
    {
        var ellipse18 = new FrameworkElementFactory(typeof(Ellipse), TextEllipseShine);
        ellipse18.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        ellipse18.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,5,5,15"));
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
        path22.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM0520468c0002034003606790102));
        var scaleTransform24 = new ScaleTransform { ScaleX = Double0_65, ScaleY = Double0_65 };
        ThemeBuildSupport.Freeze(scaleTransform24);
        var translateTransform25 = new TranslateTransform { X = Double11_5, Y = Double10 };
        ThemeBuildSupport.Freeze(translateTransform25);
        var transformGroup23 = new TransformGroup();
        transformGroup23.Children.Add(scaleTransform24);
        transformGroup23.Children.Add(translateTransform25);
        ThemeBuildSupport.Freeze(transformGroup23);
        path22.SetValue(UIElement.RenderTransformProperty, transformGroup23);
        grid13.AppendChild(path22);
    }

    /// <summary>Adds more to an object of an earlier method (line 6726 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create483(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        var gradientStop10 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite2), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop10);
        var gradientStop11 = new GradientStop { Color = ThemeBuildSupport.ColorOf("gray"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop11);
        var linearGradientBrush9 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush9.GradientStops.Add(gradientStop10);
        linearGradientBrush9.GradientStops.Add(gradientStop11);
        ThemeBuildSupport.Freeze(linearGradientBrush9);
        trigger8.Setters.Add(new Setter(Shape.FillProperty, linearGradientBrush9, TextEllipseBackground));
        controlTemplate2.Triggers.Add(trigger8);
        var multiTrigger12 = new MultiTrigger();
        multiTrigger12.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger12.Conditions.Add(new Condition { Property = UIElement.IsEnabledProperty, Value = true });
        var gradientStop14 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text25B40E), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop14);
        var gradientStop15 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text086403), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop15);
        var linearGradientBrush13 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush13.GradientStops.Add(gradientStop14);
        linearGradientBrush13.GradientStops.Add(gradientStop15);
        ThemeBuildSupport.Freeze(linearGradientBrush13);
        multiTrigger12.Setters.Add(new Setter(Shape.FillProperty, linearGradientBrush13, TextEllipseBackground));
        multiTrigger12.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent), TextNavWinMenu));
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextL1));
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextR1));
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextT1));
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextB1));
        controlTemplate2.Triggers.Add(multiTrigger12);
        Create484(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 6783 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create484(ControlTemplate controlTemplate2)
    {
        var trigger16 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        var gradientStop18 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text25B40E), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop18);
        var gradientStop19 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text086403), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop19);
        var linearGradientBrush17 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush17.GradientStops.Add(gradientStop18);
        linearGradientBrush17.GradientStops.Add(gradientStop19);
        ThemeBuildSupport.Freeze(linearGradientBrush17);
        trigger16.Setters.Add(new Setter(Shape.FillProperty, linearGradientBrush17, TextEllipseBackground));
        var scaleTransform21 = new ScaleTransform { ScaleX = Double0_65, ScaleY = Double0_65 };
        ThemeBuildSupport.Freeze(scaleTransform21);
        var translateTransform22 = new TranslateTransform { X = Double10, Y = Double12 };
        ThemeBuildSupport.Freeze(translateTransform22);
        var transformGroup20 = new TransformGroup();
        transformGroup20.Children.Add(scaleTransform21);
        transformGroup20.Children.Add(translateTransform22);
        ThemeBuildSupport.Freeze(transformGroup20);
        trigger16.Setters.Add(new Setter(UIElement.RenderTransformProperty, transformGroup20, TextArrow));
        var translateTransform23 = new TranslateTransform { X = 0.0, Y = Double2 };
        ThemeBuildSupport.Freeze(translateTransform23);
        trigger16.Setters.Add(new Setter(UIElement.RenderTransformProperty, translateTransform23, TextEllipseShine));
        controlTemplate2.Triggers.Add(trigger16);
        var trigger24 = new Trigger { Property = MenuItem.IsSubmenuOpenProperty, Value = true };
        trigger24.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextL2));
        trigger24.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextR2));
        trigger24.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextT2));
        trigger24.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextB2));
        controlTemplate2.Triggers.Add(trigger24);
    }

    /// <summary>Adds more to an object of an earlier method (line 6928 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private static void Create489(FrameworkElementFactory grid13)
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

    /// <summary>Creates top level resource 262 of the dictionary (line 7121 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create494()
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

    /// <summary>Adds more to an object of an earlier method (line 7168 of the XAML).</summary>
    /// <param name="button10">The object to add to.</param>
    private static void Create497(FrameworkElementFactory button10)
    {
        button10.SetValue(DockPanel.DockProperty, Dock.Left);
        button10.SetValue(FrameworkElement.WidthProperty, Double40);
        button10.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(NavigationWindow.CanGoForwardProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 7174 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create498(FrameworkElementFactory dockPanel3)
    {
        var border11 = new FrameworkElementFactory(typeof(Border));
        var adornerDecorator12 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter13 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_NavWinCP);
        contentPresenter13.SetValue(UIElement.ClipToBoundsProperty, true);
        adornerDecorator12.AppendChild(contentPresenter13);
        border11.AppendChild(adornerDecorator12);
        dockPanel3.AppendChild(border11);
    }

    /// <summary>Creates top level resource 266 of the dictionary (line 7201 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create500()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFDDDDDD") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 268 of the dictionary (line 7203 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create502()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFBEE6FD") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 269 of the dictionary (line 7204 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create503()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF3C7FB1") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 270 of the dictionary (line 7205 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create504()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFC4E5F6") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 271 of the dictionary (line 7206 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create505()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF2C628B") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 272 of the dictionary (line 7207 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create506()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFBCDDEE") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 273 of the dictionary (line 7208 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create507()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF245A83") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 274 of the dictionary (line 7209 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create508()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFF4F4F4") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 275 of the dictionary (line 7210 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create509()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFADB2B5") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 276 of the dictionary (line 7211 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create510()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF838383") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7338 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private static void Create530(FrameworkElementFactory path8)
    {
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextF1M997498122334L46983909834L));
    }

    /// <summary>Adds more to an object of an earlier method (line 7380 of the XAML).</summary>
    /// <param name="trigger14">The object to add to.</param>
    private static void Create534(Trigger trigger14)
    {
        trigger14.Setters.Add(new Setter(UIElement.OpacityProperty, 1.0, TextIndeterminateMark));
    }

    /// <summary>Creates top level resource 294 of the dictionary (line 7390 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create535()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("4,4,21,4"));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text122));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 295 of the dictionary (line 7404 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create536()
    {
        var style1 = new Style(typeof(TextBox));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.NameProperty,
                new Binding
                {
                    Path = new(Text02, AutomationProperties.NameProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ComboBox) },
                    Mode = BindingMode.OneWay
                }));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.LabeledByProperty,
                new Binding
                {
                    Path = new(Text02, AutomationProperties.LabeledByProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ComboBox) },
                    Mode = BindingMode.OneWay
                }));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.HelpTextProperty,
                new Binding
                {
                    Path = new(Text02, AutomationProperties.HelpTextProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ComboBox) },
                    Mode = BindingMode.OneWay
                }));
        Create537(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7421 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create537(Style style1)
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

    /// <summary>Creates top level resource 296 of the dictionary (line 7459 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create538()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFF0F0F0"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFE5E5E5"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 298 of the dictionary (line 7464 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create540()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF606060") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 301 of the dictionary (line 7467 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create543()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextTransparent) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 303 of the dictionary (line 7470 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create545()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFECF4FC"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFDCECFC), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 308 of the dictionary (line 7478 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create550()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFEBF4FC"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFDCECFC), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 310 of the dictionary (line 7484 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create552()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFDAECFC"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFC4E0FC"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 315 of the dictionary (line 7492 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create557()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFDAEBFC"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFC4E0FC"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 319 of the dictionary (line 7500 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create561()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFBFBFBF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7640 of the XAML).</summary>
    /// <param name="canvas10">The object to add to.</param>
    private static void Create574(FrameworkElementFactory canvas10)
    {
        canvas10.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas10.SetValue(FrameworkElement.WidthProperty, 0.0);
        var rectangle11 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle11.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextDropDownBorder });
        rectangle11.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextDropDownBorder });
        rectangle11.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextDropDownBorder });
        canvas10.AppendChild(rectangle11);
    }

    /// <summary>Adds more to an object of an earlier method (line 7650 of the XAML).</summary>
    /// <param name="grid9">The object to add to.</param>
    private static void Create575(FrameworkElementFactory grid9)
    {
        var itemsPresenter11 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter11.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        itemsPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid9.AppendChild(itemsPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 7675 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create577(ControlTemplate controlTemplate1)
    {
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_56, TextBorder));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsKeyboardFocusWithinProperty, Value = true };
        trigger12.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextBlack)));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShadow));
        trigger13.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShadow));
        controlTemplate1.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger14.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double95, TextDropDownBorder));
        controlTemplate1.Triggers.Add(trigger14);
        var multiTrigger15 = new MultiTrigger();
        multiTrigger15.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger15.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger15.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate1.Triggers.Add(multiTrigger15);
        var trigger16 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextDropDownScrollViewer };
        trigger16.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        trigger16.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        controlTemplate1.Triggers.Add(trigger16);
    }

    /// <summary>Adds more to an object of an earlier method (line 7725 of the XAML).</summary>
    /// <param name="canvas10">The object to add to.</param>
    private static void Create579(FrameworkElementFactory canvas10)
    {
        canvas10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        canvas10.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas10.SetValue(FrameworkElement.WidthProperty, 0.0);
        var rectangle11 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle11.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextDropDownBorder });
        rectangle11.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextDropDownBorder });
        rectangle11.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextDropDownBorder });
        canvas10.AppendChild(rectangle11);
    }

    /// <summary>Adds more to an object of an earlier method (line 7760 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create582(ControlTemplate controlTemplate1)
    {
        var trigger11 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShadow));
        trigger11.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShadow));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger12.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double95, TextDropDownBorder));
        controlTemplate1.Triggers.Add(trigger12);
        var multiTrigger13 = new MultiTrigger();
        multiTrigger13.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger13.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger13.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate1.Triggers.Add(multiTrigger13);
        var trigger14 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextDropDownScrollViewer };
        trigger14.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        trigger14.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        controlTemplate1.Triggers.Add(trigger14);
    }

    /// <summary>Creates top level resource 329 of the dictionary (line 7805 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create585()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#A826A0DA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 332 of the dictionary (line 7808 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create588()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#2E0080FF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 333 of the dictionary (line 7809 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create589()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#99006CD9") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 337 of the dictionary (line 7813 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create593()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#5426A0DA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7979 of the XAML).</summary>
    /// <param name="path10">The object to add to.</param>
    private static void Create603(FrameworkElementFactory path10)
    {
        var scaleTransform17 = new ScaleTransform { ScaleX = Double0_667, ScaleY = Double0_667 };
        ThemeBuildSupport.Freeze(scaleTransform17);
        path10.SetValue(FrameworkElement.LayoutTransformProperty, scaleTransform17);
    }

    /// <summary>Adds more to an object of an earlier method (line 8001 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create605(FrameworkElementFactory dockPanel3)
    {
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_FrameCP");
        dockPanel3.AppendChild(contentPresenter10);
    }

    /// <summary>Adds more to an object of an earlier method (line 8005 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create606(ControlTemplate controlTemplate1)
    {
        var multiTrigger10 = new MultiTrigger();
        multiTrigger10.Conditions.Add(new Condition { Property = Frame.CanGoForwardProperty, Value = false });
        multiTrigger10.Conditions.Add(new Condition { Property = Frame.CanGoBackProperty, Value = false });
        multiTrigger10.Setters.Add(new Setter(UIElement.IsEnabledProperty, false, TextNavMenu));
        controlTemplate1.Triggers.Add(multiTrigger10);
    }

    /// <summary>Creates top level resource 342 of the dictionary (line 8056 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create608()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFEEF5FD") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 345 of the dictionary (line 8059 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create611()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFB6BDC5") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 346 of the dictionary (line 8060 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create612()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#210080FF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 347 of the dictionary (line 8061 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create613()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#80DADADA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 348 of the dictionary (line 8062 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create614()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#400080FF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 350 of the dictionary (line 8064 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create616()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#90006CD9") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 358 of the dictionary (line 8072 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create624()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF6D6D6D") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 361 of the dictionary (line 8077 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create627()
    {
        return ThemeBuildSupport.GeometryOf("M 0,2.5 L 2.5,5 L 7,0.5");
    }

    /// <summary>Creates top level resource 362 of the dictionary (line 8079 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create628()
    {
        var style1 = new Style(typeof(Border));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0000)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,11,0")));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("3,3,3,3")));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8416 of the XAML).</summary>
    /// <param name="border7">The object to add to.</param>
    private static void Create641(FrameworkElementFactory border7)
    {
        border7.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 8470 of the XAML).</summary>
    /// <param name="itemsPresenter15">The object to add to.</param>
    private static void Create645(FrameworkElementFactory itemsPresenter15)
    {
        itemsPresenter15.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
    }

    /// <summary>Adds more to an object of an earlier method (line 8545 of the XAML).</summary>
    /// <param name="trigger13">The object to add to.</param>
    private static void Create647(Trigger trigger13)
    {
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger13.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true, TextShdw));
        trigger13.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
    }

    /// <summary>Adds more to an object of an earlier method (line 8555 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create648(ControlTemplate controlTemplate2)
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

    /// <summary>Adds more to an object of an earlier method (line 8797 of the XAML).</summary>
    /// <param name="textBlock13">The object to add to.</param>
    private static void Create656(FrameworkElementFactory textBlock13)
    {
        textBlock13.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
    }

    /// <summary>Adds more to an object of an earlier method (line 8873 of the XAML).</summary>
    /// <param name="contentPresenter10">The object to add to.</param>
    private static void Create659(FrameworkElementFactory contentPresenter10)
    {
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 8901 of the XAML).</summary>
    /// <param name="columnDefinition18">The object to add to.</param>
    private static void Create661(FrameworkElementFactory columnDefinition18)
    {
        columnDefinition18.SetValue(ColumnDefinition.MinWidthProperty, Double24);
        columnDefinition18.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition18.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
    }

    /// <summary>Adds more to an object of an earlier method (line 8992 of the XAML).</summary>
    /// <param name="trigger18">The object to add to.</param>
    private static void Create665(Trigger trigger18)
    {
        trigger18.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
    }

    /// <summary>Adds more to an object of an earlier method (line 9031 of the XAML).</summary>
    /// <param name="contentPresenter17">The object to add to.</param>
    private static void Create667(FrameworkElementFactory contentPresenter17)
    {
        contentPresenter17.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 9121 of the XAML).</summary>
    /// <param name="contentPresenter29">The object to add to.</param>
    private static void Create671(FrameworkElementFactory contentPresenter29)
    {
        contentPresenter29.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 9148 of the XAML).</summary>
    /// <param name="columnDefinition36">The object to add to.</param>
    private static void Create673(FrameworkElementFactory columnDefinition36)
    {
        columnDefinition36.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
    }

    /// <summary>Adds more to an object of an earlier method (line 9151 of the XAML).</summary>
    /// <param name="columnDefinition37">The object to add to.</param>
    private static void Create674(FrameworkElementFactory columnDefinition37)
    {
        columnDefinition37.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
    }

    /// <summary>Adds more to an object of an earlier method (line 9283 of the XAML).</summary>
    /// <param name="trigger9">The object to add to.</param>
    private static void Create678(Trigger trigger9)
    {
        trigger9.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.SizeAll));
    }

    /// <summary>Adds more to an object of an earlier method (line 9323 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private static void Create680(FrameworkElementFactory path8)
    {
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0.5 4 L 6.5 4 L 3.5 7 Z"));
    }

    /// <summary>Adds more to an object of an earlier method (line 9325 of the XAML).</summary>
    /// <param name="canvas5">The object to add to.</param>
    private static void Create681(FrameworkElementFactory canvas5)
    {
        var path9 = new FrameworkElementFactory(typeof(ShapePath));
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M -0.5 3 L 5.5 3 L 2.5 6 Z"));
        canvas5.AppendChild(path9);
    }

    /// <summary>Adds more to an object of an earlier method (line 9384 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private static void Create684(FrameworkElementFactory path8)
    {
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 3.5 0.5 L 7 3.5 L 4 6.5 Z"));
    }

    /// <summary>Adds more to an object of an earlier method (line 9386 of the XAML).</summary>
    /// <param name="canvas5">The object to add to.</param>
    private static void Create685(FrameworkElementFactory canvas5)
    {
        var path9 = new FrameworkElementFactory(typeof(ShapePath));
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 3 -0.5 L 6 2.5 L 3 5.5 Z"));
        canvas5.AppendChild(path9);
    }

    /// <summary>Adds more to an object of an earlier method (line 9569 of the XAML).</summary>
    /// <param name="controlTemplate3">The object to add to.</param>
    private static void Create692(ControlTemplate controlTemplate3)
    {
        var trigger14 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger14.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate3.Triggers.Add(trigger14);
    }
}
