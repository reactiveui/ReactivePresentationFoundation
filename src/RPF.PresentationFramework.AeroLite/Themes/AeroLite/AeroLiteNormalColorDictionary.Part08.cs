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
using System.Windows.Media.Animation;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 8 of the theme dictionary themes/aerolite.normalcolor: static methods that create its resources.</summary>
internal sealed partial class AeroLiteNormalColorDictionary
{
    /// <summary>Creates the visual state groups of an instance of a template (line 3552 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create251()
    {
        var visualState2 = new VisualState { Name = "Determinate" };
        var easingDoubleKeyFrame6 = new EasingDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Double0_25 };
        ThemeBuildSupport.Freeze(easingDoubleKeyFrame6);
        var easingDoubleKeyFrame7 = new EasingDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf("0:0:1"), Value = Double0_25 };
        ThemeBuildSupport.Freeze(easingDoubleKeyFrame7);
        var easingDoubleKeyFrame8 = new EasingDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf("0:0:2"), Value = Double0_25 };
        ThemeBuildSupport.Freeze(easingDoubleKeyFrame8);
        var doubleAnimationUsingKeyFrames5 = new DoubleAnimationUsingKeyFrames();
        doubleAnimationUsingKeyFrames5.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).(1)[0].(2)", UIElement.RenderTransformProperty, TransformGroup.ChildrenProperty, ScaleTransform.ScaleXProperty));
        doubleAnimationUsingKeyFrames5.SetValue(Storyboard.TargetNameProperty, TextAnimation);
        _ = doubleAnimationUsingKeyFrames5.KeyFrames.Add(easingDoubleKeyFrame6);
        _ = doubleAnimationUsingKeyFrames5.KeyFrames.Add(easingDoubleKeyFrame7);
        _ = doubleAnimationUsingKeyFrames5.KeyFrames.Add(easingDoubleKeyFrame8);
        var easingPointKeyFrame10 = new EasingPointKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = ThemeBuildSupport.PointOf("-0.5,0.5") };
        ThemeBuildSupport.Freeze(easingPointKeyFrame10);
        var easingPointKeyFrame11 = new EasingPointKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf("0:0:1"), Value = ThemeBuildSupport.PointOf(Text0505) };
        ThemeBuildSupport.Freeze(easingPointKeyFrame11);
        var easingPointKeyFrame12 = new EasingPointKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf("0:0:2"), Value = ThemeBuildSupport.PointOf("1.5,0.5") };
        ThemeBuildSupport.Freeze(easingPointKeyFrame12);
        var pointAnimationUsingKeyFrames9 = new PointAnimationUsingKeyFrames();
        pointAnimationUsingKeyFrames9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text02, UIElement.RenderTransformOriginProperty));
        pointAnimationUsingKeyFrames9.SetValue(Storyboard.TargetNameProperty, TextAnimation);
        _ = pointAnimationUsingKeyFrames9.KeyFrames.Add(easingPointKeyFrame10);
        _ = pointAnimationUsingKeyFrames9.KeyFrames.Add(easingPointKeyFrame11);
        _ = pointAnimationUsingKeyFrames9.KeyFrames.Add(easingPointKeyFrame12);
        var storyboard4 = new Storyboard { RepeatBehavior = ThemeBuildSupport.RepeatBehaviorOf("Forever") };
        storyboard4.Children.Add(doubleAnimationUsingKeyFrames5);
        storyboard4.Children.Add(pointAnimationUsingKeyFrames9);
        var visualState3 = new VisualState { Name = "Indeterminate" };
        visualState3.Storyboard = storyboard4;
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.States.Add(visualState2);
        _ = visualStateGroup1.States.Add(visualState3);
        return [visualStateGroup1];
    }

    /// <summary>Creates a value of a template that an animation changes (line 3584 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create252()
    {
        var scaleTransform2 = new ScaleTransform();
        ThemeBuildSupport.Freeze(scaleTransform2);
        var skewTransform3 = new SkewTransform();
        ThemeBuildSupport.Freeze(skewTransform3);
        var rotateTransform4 = new RotateTransform();
        ThemeBuildSupport.Freeze(rotateTransform4);
        var translateTransform5 = new TranslateTransform();
        ThemeBuildSupport.Freeze(translateTransform5);
        var transformGroup1 = new TransformGroup();
        transformGroup1.Children.Add(scaleTransform2);
        transformGroup1.Children.Add(skewTransform3);
        transformGroup1.Children.Add(rotateTransform4);
        transformGroup1.Children.Add(translateTransform5);
        return transformGroup1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3597 of the XAML).</summary>
    /// <param name="trigger9">The object to add to.</param>
    private static void Create253(Trigger trigger9)
    {
        var rotateTransform10 = new RotateTransform { Angle = DoubleMinus90 };
        ThemeBuildSupport.Freeze(rotateTransform10);
        trigger9.Setters.Add(new Setter(FrameworkElement.LayoutTransformProperty, rotateTransform10, "TemplateRoot"));
    }

    /// <summary>Adds more to an object of an earlier method (line 3603 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create254(ControlTemplate controlTemplate2)
    {
        var trigger10 = new Trigger { Property = ProgressBar.IsIndeterminateProperty, Value = true };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "Indicator"));
        controlTemplate2.Triggers.Add(trigger10);
    }

    /// <summary>Creates top level resource 135 of the dictionary (line 3613 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create255()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFAFAFAF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 138 of the dictionary (line 3662 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create258()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFBFBFBF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 139 of the dictionary (line 3663 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create259()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFBDE6FD") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 143 of the dictionary (line 3669 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create263()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        rectangle3.SetValue(FrameworkElement.HeightProperty, new TemplateBindingExtension(FrameworkElement.HeightProperty));
        rectangle3.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.WidthProperty));
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3715 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create265(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_56, TextContentPresenter));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 145 of the dictionary (line 3724 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create266()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        var scrollChrome3 = new FrameworkElementFactory(typeof(ScrollChrome));
        scrollChrome3.SetValue(ScrollChrome.ScrollGlyphProperty, ScrollGlyph.VerticalGripper);
        scrollChrome3.SetValue(ScrollChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        scrollChrome3.SetValue(ScrollChrome.RenderPressedProperty, new TemplateBindingExtension(Thumb.IsDraggingProperty));
        scrollChrome3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = scrollChrome3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 146 of the dictionary (line 3740 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create267()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        var scrollChrome3 = new FrameworkElementFactory(typeof(ScrollChrome));
        scrollChrome3.SetValue(ScrollChrome.ScrollGlyphProperty, ScrollGlyph.HorizontalGripper);
        scrollChrome3.SetValue(ScrollChrome.RenderMouseOverProperty, new TemplateBindingExtension(UIElement.IsMouseOverProperty));
        scrollChrome3.SetValue(ScrollChrome.RenderPressedProperty, new TemplateBindingExtension(Thumb.IsDraggingProperty));
        scrollChrome3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = scrollChrome3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3843 of the XAML).</summary>
    /// <param name="path17">The object to add to.</param>
    private static void Create272(FrameworkElementFactory path17)
    {
        path17.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM3187C3187575757181351813518));
        path17.SetValue(Shape.StretchProperty, Stretch.Uniform);
        path17.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3));
        path17.SetValue(Shape.FillProperty, new TemplateBindingExtension(TextElement.ForegroundProperty));
    }

    /// <summary>Creates top level resource 148 of the dictionary (line 3886 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create274()
    {
        var style1 = new Style(typeof(ScrollViewer));
        var trigger2 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger2.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        style1.Triggers.Add(trigger2);
        return style1;
    }

    /// <summary>Creates top level resource 149 of the dictionary (line 3900 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create275()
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

    /// <summary>Creates top level resource 150 of the dictionary (line 3923 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create276()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFDDDDDD") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 151 of the dictionary (line 3924 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create277()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF707070") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 152 of the dictionary (line 3925 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create278()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFB0B0B0") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 153 of the dictionary (line 3926 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create279()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFBEE6FD") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 155 of the dictionary (line 3928 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create281()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFC4E5F6") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 157 of the dictionary (line 3930 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create283()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFF4F4F4") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 158 of the dictionary (line 3931 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create284()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFADB2B5") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 159 of the dictionary (line 3932 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create285()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFE7EAEA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4044 of the XAML).</summary>
    /// <param name="tickBar8">The object to add to.</param>
    private static void Create291(FrameworkElementFactory tickBar8)
    {
        tickBar8.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        tickBar8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,2,0,0"));
        tickBar8.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 4213 of the XAML).</summary>
    /// <param name="tickBar8">The object to add to.</param>
    private static void Create299(FrameworkElementFactory tickBar8)
    {
        tickBar8.SetValue(FrameworkElement.WidthProperty, Double4);
        tickBar8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2000));
        tickBar8.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
    }

    /// <summary>Creates top level resource 170 of the dictionary (line 4299 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create304()
    {
        var style1 = new Style(typeof(StatusBar));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf("#FFFBFF")));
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

    /// <summary>Creates top level resource 171 of the dictionary (line 4327 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create305()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlLightBrushKey)));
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

    /// <summary>Creates top level resource 172 of the dictionary (line 4348 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create306()
    {
        var style1 = new Style(typeof(StatusBarItem));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text3)));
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

    /// <summary>Creates top level resource 173 of the dictionary (line 4383 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create307()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFEBEBEB") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 174 of the dictionary (line 4384 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create308()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF898C95") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 175 of the dictionary (line 4385 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create309()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFD9F0FC") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4413 of the XAML).</summary>
    /// <param name="tabPanel8">The object to add to.</param>
    private static void Create314(FrameworkElementFactory tabPanel8)
    {
        tabPanel8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,2,0"));
        tabPanel8.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        tabPanel8.SetValue(Panel.ZIndexProperty, 1);
    }

    /// <summary>Adds more to an object of an earlier method (line 4421 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create315(FrameworkElementFactory grid3)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), TextContentPanel);
        border9.SetValue(Grid.ColumnProperty, 0);
        border9.SetValue(Grid.RowProperty, 1);
        border9.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        border9.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        border9.SetValue(KeyboardNavigation.TabIndexProperty, Int2);
        border9.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border9.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border9.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_SelectedContentHost");
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter10.SetValue(ContentPresenter.ContentSourceProperty, "SelectedContent");
        border9.AppendChild(contentPresenter10);
        grid3.AppendChild(border9);
    }

    /// <summary>Adds more to an object of an earlier method (line 4437 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create316(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Bottom };
        trigger9.Setters.Add(new Setter(Grid.RowProperty, 1, TextHeaderPanel));
        trigger9.Setters.Add(new Setter(Grid.RowProperty, 0, TextContentPanel));
        trigger9.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14), TextRowDefinition0));
        trigger9.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto), TextRowDefinition1));
        trigger9.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,0,2,2"), TextHeaderPanel));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Left };
        trigger10.Setters.Add(new Setter(Grid.RowProperty, 0, TextHeaderPanel));
        trigger10.Setters.Add(new Setter(Grid.RowProperty, 0, TextContentPanel));
        trigger10.Setters.Add(new Setter(Grid.ColumnProperty, 0, TextHeaderPanel));
        trigger10.Setters.Add(new Setter(Grid.ColumnProperty, 1, TextContentPanel));
        trigger10.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto), TextColumnDefinition0));
        trigger10.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14), TextColumnDefinition1));
        trigger10.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14), TextRowDefinition0));
        trigger10.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text0), TextRowDefinition1));
        trigger10.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,0,2"), TextHeaderPanel));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Right };
        trigger11.Setters.Add(new Setter(Grid.RowProperty, 0, TextHeaderPanel));
        trigger11.Setters.Add(new Setter(Grid.RowProperty, 0, TextContentPanel));
        trigger11.Setters.Add(new Setter(Grid.ColumnProperty, 1, TextHeaderPanel));
        trigger11.Setters.Add(new Setter(Grid.ColumnProperty, 0, TextContentPanel));
        trigger11.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14), TextColumnDefinition0));
        trigger11.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto), TextColumnDefinition1));
        trigger11.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14), TextRowDefinition0));
        trigger11.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text0), TextRowDefinition1));
        trigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,2,2,2"), TextHeaderPanel));
        controlTemplate2.Triggers.Add(trigger11);
        Create317(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 4466 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create317(ControlTemplate controlTemplate2)
    {
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TextTemplateRoot));
        controlTemplate2.Triggers.Add(trigger12);
    }

    /// <summary>Adds more to an object of an earlier method (line 4502 of the XAML).</summary>
    /// <param name="contentPresenter6">The object to add to.</param>
    private static void Create319(FrameworkElementFactory contentPresenter6)
    {
        contentPresenter6.SetBinding(
            FrameworkElement.VerticalAlignmentProperty,
            new Binding { Path = new(Control.VerticalContentAlignmentProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ItemsControl) } });
        contentPresenter6.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter6.SetValue(UIElement.FocusableProperty, false);
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter6.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
    }

    /// <summary>Creates top level resource 182 of the dictionary (line 4533 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create322()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFE2E3EA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 183 of the dictionary (line 4534 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create323()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFC5DAED") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 184 of the dictionary (line 4535 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create324()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFB5CFE7") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4579 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create327(Style style1)
    {
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = TextBoxBase.IsInactiveSelectionHighlightEnabledProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = TextBoxBase.IsSelectionActiveProperty, Value = false });
        multiTrigger7.Setters.Add(new Setter(TextBoxBase.SelectionBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey)));
        multiTrigger7.Setters.Add(new Setter(TextBoxBase.SelectionTextBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
        style1.Triggers.Add(multiTrigger7);
    }

    /// <summary>Adds more to an object of an earlier method (line 4642 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create330(Style style1)
    {
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = PasswordBox.IsInactiveSelectionHighlightEnabledProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = PasswordBox.IsSelectionActiveProperty, Value = false });
        multiTrigger7.Setters.Add(new Setter(PasswordBox.SelectionBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey)));
        multiTrigger7.Setters.Add(new Setter(PasswordBox.SelectionTextBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
        style1.Triggers.Add(multiTrigger7);
    }

    /// <summary>Creates a resource of a local dictionary (line 4676 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create333()
    {
        var style1 = new Style(typeof(FlowDocument));
        style1.Setters.Add(new Setter(FrameworkContentElement.OverridesDefaultStyleProperty, true));
        return style1;
    }

    /// <summary>Creates top level resource 189 of the dictionary (line 4706 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create335()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, SystemColors.ControlBrush));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 190 of the dictionary (line 4724 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create336()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFF1F2F7") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 191 of the dictionary (line 4725 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create337()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF767676") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 192 of the dictionary (line 4726 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create338()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF575757") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4812 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private static void Create341(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
    }

    /// <summary>Adds more to an object of an earlier method (line 4816 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create342(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = VirtualizingPanel.IsVirtualizingProperty, Value = true };
        trigger7.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true, "_tv_scrollviewer_"));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Adds more to an object of an earlier method (line 4827 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create343(Style style1)
    {
        var trigger7 = new Trigger { Property = VirtualizingPanel.IsVirtualizingProperty, Value = true };
        var virtualizingStackPanel9 = new FrameworkElementFactory(typeof(VirtualizingStackPanel));
        var itemsPanelTemplate8 = new ItemsPanelTemplate { VisualTree = virtualizingStackPanel9 };
        trigger7.Setters.Add(new Setter(ItemsControl.ItemsPanelProperty, itemsPanelTemplate8));
        style1.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 195 of the dictionary (line 4841 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create344()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(FrameworkElement.WidthProperty, Double15);
        grid3.SetValue(FrameworkElement.HeightProperty, Double13);
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0100));
        var path4 = new FrameworkElementFactory(typeof(ShapePath), "Collapsed");
        path4.SetValue(FrameworkElement.WidthProperty, Double5);
        path4.SetValue(FrameworkElement.HeightProperty, Double9);
        path4.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0,9 C0,9 5,4.5 5,4.5 5,4.5 0,0 0,0 0,0 0,9 0,9 z"));
        path4.SetValue(Shape.StretchProperty, Stretch.Fill);
        path4.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,1,1,1"));
        path4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        path4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path4.SetValue(UIElement.OpacityProperty, Double0_4);
        path4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(path4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), "Expanded");
        path5.SetValue(FrameworkElement.WidthProperty, Double6);
        path5.SetValue(FrameworkElement.HeightProperty, Double6);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0,6 C0,6 6,6 6,6 6,6 6,0 6,0 6,0 0,6 0,6 z"));
        path5.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#FFA3A3A3"));
        path5.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path5.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path5.SetValue(Shape.StretchProperty, Stretch.Fill);
        Create345(path5);
        grid3.AppendChild(path5);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = grid3 };
        Create346(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4859 of the XAML).</summary>
    /// <param name="path5">The object to add to.</param>
    private static void Create345(FrameworkElementFactory path5)
    {
        path5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        path5.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        path5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,2,1,1"));
    }

    /// <summary>Adds more to an object of an earlier method (line 4874 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create346(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger6.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Hidden, "Collapsed"));
        trigger6.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "Expanded"));
        controlTemplate2.Triggers.Add(trigger6);
    }

    /// <summary>Creates top level resource 196 of the dictionary (line 4886 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create347()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4911 of the XAML).</summary>
    /// <param name="columnDefinition5">The object to add to.</param>
    private static void Create349(FrameworkElementFactory columnDefinition5)
    {
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
    }

    /// <summary>Adds more to an object of an earlier method (line 4931 of the XAML).</summary>
    /// <param name="toggleButton11">The object to add to.</param>
    private static void Create351(FrameworkElementFactory toggleButton11)
    {
        toggleButton11.SetValue(Control.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 4936 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create352(FrameworkElementFactory grid3)
    {
        var itemsPresenter12 = new FrameworkElementFactory(typeof(ItemsPresenter), "ItemsHost");
        itemsPresenter12.SetValue(Grid.RowProperty, 1);
        itemsPresenter12.SetValue(Grid.ColumnProperty, 1);
        itemsPresenter12.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grid3.AppendChild(itemsPresenter12);
    }

    /// <summary>Adds more to an object of an earlier method (line 4976 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create354(ControlTemplate controlTemplate2)
    {
        var trigger12 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Hidden, TextExpander));
        controlTemplate2.Triggers.Add(trigger12);
        var multiTrigger13 = new MultiTrigger();
        multiTrigger13.Conditions.Add(new Condition { Property = HeaderedItemsControl.HasHeaderProperty, Value = false });
        multiTrigger13.Conditions.Add(new Condition { Property = FrameworkElement.WidthProperty, Value = double.NaN });
        multiTrigger13.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double75, TextPART_Header));
        controlTemplate2.Triggers.Add(multiTrigger13);
        var multiTrigger14 = new MultiTrigger();
        multiTrigger14.Conditions.Add(new Condition { Property = HeaderedItemsControl.HasHeaderProperty, Value = false });
        multiTrigger14.Conditions.Add(new Condition { Property = FrameworkElement.HeightProperty, Value = double.NaN });
        multiTrigger14.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double21, TextPART_Header));
        controlTemplate2.Triggers.Add(multiTrigger14);
    }

    /// <summary>Adds more to an object of an earlier method (line 4998 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create355(Style style1)
    {
        var trigger6 = new Trigger { Property = VirtualizingPanel.IsVirtualizingProperty, Value = true };
        var virtualizingStackPanel8 = new FrameworkElementFactory(typeof(VirtualizingStackPanel));
        var itemsPanelTemplate7 = new ItemsPanelTemplate { VisualTree = virtualizingStackPanel8 };
        trigger6.Setters.Add(new Setter(ItemsControl.ItemsPanelProperty, itemsPanelTemplate7));
        style1.Triggers.Add(trigger6);
    }

    /// <summary>Creates top level resource 198 of the dictionary (line 5014 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create356()
    {
        var style1 = new Style(typeof(UserControl));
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
        var controlTemplate2 = new ControlTemplate(typeof(UserControl)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 199 of the dictionary (line 5038 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create357()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var adornerDecorator4 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        adornerDecorator4.AppendChild(contentPresenter5);
        grid3.AppendChild(adornerDecorator4);
        var resizeGrip6 = new FrameworkElementFactory(typeof(ResizeGrip), TextWindowResizeGrip);
        resizeGrip6.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        resizeGrip6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        resizeGrip6.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        resizeGrip6.SetValue(Control.IsTabStopProperty, false);
        grid3.AppendChild(resizeGrip6);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(Window)) { VisualTree = border2 };
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = Window.ResizeModeProperty, Value = ResizeMode.CanResizeWithGrip });
        multiTrigger7.Conditions.Add(new Condition { Property = Window.WindowStateProperty, Value = WindowState.Normal });
        multiTrigger7.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextWindowResizeGrip));
        controlTemplate1.Triggers.Add(multiTrigger7);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 201 of the dictionary (line 5105 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static JournalEntryListConverter Create359()
    {
        return new();
    }

    /// <summary>Creates top level resource 202 of the dictionary (line 5108 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create360()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(new Setter(HeaderedItemsControl.HeaderProperty, new Binding { Path = new("Name") }));
        style1.Setters.Add(new Setter(MenuItem.CommandProperty, NavigationCommands.NavigateJournal));
        style1.Setters.Add(
            new Setter(MenuItem.CommandTargetProperty, new Binding { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) } }));
        style1.Setters.Add(new Setter(MenuItem.CommandParameterProperty, new Binding { RelativeSource = RelativeSource.Self }));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5178 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create365(ControlTemplate controlTemplate2)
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

    /// <summary>Creates top level resource 204 of the dictionary (line 5230 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create366()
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

    /// <summary>Adds more to an object of an earlier method (line 5294 of the XAML).</summary>
    /// <param name="rectangle7">The object to add to.</param>
    private static void Create368(FrameworkElementFactory rectangle7)
    {
        rectangle7.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
    }

    /// <summary>Adds more to an object of an earlier method (line 5328 of the XAML).</summary>
    /// <param name="ellipse14">The object to add to.</param>
    private static void Create370(FrameworkElementFactory ellipse14)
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

    /// <summary>Adds more to an object of an earlier method (line 5342 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private static void Create371(FrameworkElementFactory grid13)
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

    /// <summary>Adds more to an object of an earlier method (line 5417 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create374(ControlTemplate controlTemplate2)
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
        Create375(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 5474 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create375(ControlTemplate controlTemplate2)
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
}
