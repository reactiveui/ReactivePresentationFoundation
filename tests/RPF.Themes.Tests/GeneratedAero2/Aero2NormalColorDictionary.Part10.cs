// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
extern alias aero2;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;

namespace RPF.Themes.Tests.GeneratedAero2;

/// <summary>Part 10 of the theme dictionary themes/aero2.normalcolor: static methods that create its resources.</summary>
internal sealed partial class Aero2NormalColorDictionary
{
    /// <summary>Creates top level resource 152 of the dictionary (line 4424 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create306()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF06B025") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 4437 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create310()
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

    /// <summary>Creates a value of a template that an animation changes (line 4469 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create311()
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

    /// <summary>Adds more to an object of an earlier method (line 4482 of the XAML).</summary>
    /// <param name="trigger9">The object to add to.</param>
    private static void Create312(Trigger trigger9)
    {
        var rotateTransform10 = new RotateTransform { Angle = DoubleMinus90 };
        ThemeBuildSupport.Freeze(rotateTransform10);
        trigger9.Setters.Add(new Setter(FrameworkElement.LayoutTransformProperty, rotateTransform10, "TemplateRoot"));
    }

    /// <summary>Adds more to an object of an earlier method (line 4488 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create313(ControlTemplate controlTemplate2)
    {
        var trigger10 = new Trigger { Property = ProgressBar.IsIndeterminateProperty, Value = true };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "Indicator"));
        controlTemplate2.Triggers.Add(trigger10);
    }

    /// <summary>Adds more to an object of an earlier method (line 4539 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create328(FrameworkElementFactory grid3)
    {
        var contentPresenter9 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        contentPresenter9.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter9.SetValue(Grid.ColumnProperty, 1);
        contentPresenter9.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter9.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter9.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter9.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter9.SetValue(UIElement.FocusableProperty, false);
        grid3.AppendChild(contentPresenter9);
    }

    /// <summary>Creates top level resource 169 of the dictionary (line 4581 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create330()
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

    /// <summary>Creates top level resource 171 of the dictionary (line 4640 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create332()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#F0F0F0") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 173 of the dictionary (line 4642 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create334()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#606060") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 174 of the dictionary (line 4643 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create335()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#CDCDCD") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 175 of the dictionary (line 4644 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create336()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#DADADA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 177 of the dictionary (line 4646 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create338()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#000000") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 178 of the dictionary (line 4647 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create339()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#A6A6A6") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 182 of the dictionary (line 4651 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create343()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFFFFFF) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 185 of the dictionary (line 4654 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create346()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#BFBFBF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 187 of the dictionary (line 4658 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create348()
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

    /// <summary>Creates top level resource 192 of the dictionary (line 4961 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create361()
    {
        var style1 = new Style(typeof(ScrollViewer));
        var trigger2 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger2.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        style1.Triggers.Add(trigger2);
        return style1;
    }

    /// <summary>Creates top level resource 193 of the dictionary (line 4975 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create362()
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

    /// <summary>Creates top level resource 195 of the dictionary (line 4999 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create364()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFACACAC") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 196 of the dictionary (line 5000 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create365()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFE5E5E5") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 197 of the dictionary (line 5001 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create366()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFFDCECFC) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 198 of the dictionary (line 5002 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create367()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF7Eb4EA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 199 of the dictionary (line 5003 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create368()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFDAECFC") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 200 of the dictionary (line 5004 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create369()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF569DE5") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 203 of the dictionary (line 5007 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create372()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFE7EAEA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 204 of the dictionary (line 5008 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create373()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFD6D6D6") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5119 of the XAML).</summary>
    /// <param name="tickBar8">The object to add to.</param>
    private static void Create378(FrameworkElementFactory tickBar8)
    {
        tickBar8.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        tickBar8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,2,0,0"));
        tickBar8.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 5288 of the XAML).</summary>
    /// <param name="tickBar8">The object to add to.</param>
    private static void Create386(FrameworkElementFactory tickBar8)
    {
        tickBar8.SetValue(FrameworkElement.WidthProperty, Double4);
        tickBar8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2000));
        tickBar8.SetValue(TickBar.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
    }

    /// <summary>Creates top level resource 214 of the dictionary (line 5377 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create391()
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

    /// <summary>Creates top level resource 215 of the dictionary (line 5405 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create392()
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

    /// <summary>Creates top level resource 216 of the dictionary (line 5426 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create393()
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

    /// <summary>Creates top level resource 217 of the dictionary (line 5461 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create394()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#F0F0F0"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E5E5E5"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 218 of the dictionary (line 5465 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create395()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#ACACAC") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 219 of the dictionary (line 5466 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create396()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#ECF4FC"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#DCECFC"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 220 of the dictionary (line 5470 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create397()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#7EB4EA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 224 of the dictionary (line 5474 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create401()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#D9D9D9") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5499 of the XAML).</summary>
    /// <param name="tabPanel8">The object to add to.</param>
    private static void Create403(FrameworkElementFactory tabPanel8)
    {
        tabPanel8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,2,0"));
        tabPanel8.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        tabPanel8.SetValue(Panel.ZIndexProperty, 1);
    }

    /// <summary>Adds more to an object of an earlier method (line 5507 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create404(FrameworkElementFactory grid3)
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

    /// <summary>Adds more to an object of an earlier method (line 5523 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create405(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Bottom };
        trigger9.Setters.Add(new Setter(Grid.RowProperty, 1, TextHeaderPanel));
        trigger9.Setters.Add(new Setter(Grid.RowProperty, 0, TextContentPanel));
        trigger9.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text22), TextRowDefinition0));
        trigger9.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto), TextRowDefinition1));
        trigger9.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,0,2,2"), TextHeaderPanel));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Left };
        trigger10.Setters.Add(new Setter(Grid.RowProperty, 0, TextHeaderPanel));
        trigger10.Setters.Add(new Setter(Grid.RowProperty, 0, TextContentPanel));
        trigger10.Setters.Add(new Setter(Grid.ColumnProperty, 0, TextHeaderPanel));
        trigger10.Setters.Add(new Setter(Grid.ColumnProperty, 1, TextContentPanel));
        trigger10.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto), TextColumnDefinition0));
        trigger10.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22), TextColumnDefinition1));
        trigger10.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text22), TextRowDefinition0));
        trigger10.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text0), TextRowDefinition1));
        trigger10.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,0,2"), TextHeaderPanel));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Right };
        trigger11.Setters.Add(new Setter(Grid.RowProperty, 0, TextHeaderPanel));
        trigger11.Setters.Add(new Setter(Grid.RowProperty, 0, TextContentPanel));
        trigger11.Setters.Add(new Setter(Grid.ColumnProperty, 1, TextHeaderPanel));
        trigger11.Setters.Add(new Setter(Grid.ColumnProperty, 0, TextContentPanel));
        trigger11.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22), TextColumnDefinition0));
        trigger11.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto), TextColumnDefinition1));
        trigger11.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text22), TextRowDefinition0));
        trigger11.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text0), TextRowDefinition1));
        trigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,2,2,2"), TextHeaderPanel));
        controlTemplate2.Triggers.Add(trigger11);
        Create406(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 5552 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create406(ControlTemplate controlTemplate2)
    {
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TextTemplateRoot));
        controlTemplate2.Triggers.Add(trigger12);
    }

    /// <summary>Adds more to an object of an earlier method (line 5589 of the XAML).</summary>
    /// <param name="contentPresenter6">The object to add to.</param>
    private static void Create408(FrameworkElementFactory contentPresenter6)
    {
        contentPresenter6.SetBinding(
            FrameworkElement.VerticalAlignmentProperty,
            new Binding { Path = new(Control.VerticalContentAlignmentProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ItemsControl) } });
        contentPresenter6.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter6.SetValue(UIElement.FocusableProperty, false);
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter6.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
    }

    /// <summary>Adds more to an object of an earlier method (line 5683 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create417(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger15 = new MultiDataTrigger();
        multiDataTrigger15.Conditions.Add(new Condition { Binding = new Binding { Path = new(TabItem.IsSelectedProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger15.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Left
            });
        multiDataTrigger15.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1101), TextInnerBorder));
        multiDataTrigger15.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1101), TextMainBorder));
        controlTemplate2.Triggers.Add(multiDataTrigger15);
        var multiDataTrigger16 = new MultiDataTrigger();
        multiDataTrigger16.Conditions.Add(new Condition { Binding = new Binding { Path = new(TabItem.IsSelectedProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger16.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Left
            });
        multiDataTrigger16.Setters.Add(new Setter(Panel.ZIndexProperty, 1));
        Create418(multiDataTrigger16);
        controlTemplate2.Triggers.Add(multiDataTrigger16);
        Create419(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 5697 of the XAML).</summary>
    /// <param name="multiDataTrigger16">The object to add to.</param>
    private static void Create418(MultiDataTrigger multiDataTrigger16)
    {
        multiDataTrigger16.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-2,-2,0,-2")));
        multiDataTrigger16.Setters.Add(new Setter(UIElement.OpacityProperty, 1.0, TextInnerBorder));
        multiDataTrigger16.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1101), TextInnerBorder));
        multiDataTrigger16.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1101), TextMainBorder));
    }

    /// <summary>Adds more to an object of an earlier method (line 5702 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create419(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger17 = new MultiDataTrigger();
        multiDataTrigger17.Conditions.Add(new Condition { Binding = new Binding { Path = new(TabItem.IsSelectedProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger17.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Bottom
            });
        multiDataTrigger17.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1011), TextInnerBorder));
        multiDataTrigger17.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1011), TextMainBorder));
        controlTemplate2.Triggers.Add(multiDataTrigger17);
        var multiDataTrigger18 = new MultiDataTrigger();
        multiDataTrigger18.Conditions.Add(new Condition { Binding = new Binding { Path = new(TabItem.IsSelectedProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger18.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Bottom
            });
        multiDataTrigger18.Setters.Add(new Setter(Panel.ZIndexProperty, 1));
        Create420(multiDataTrigger18);
        controlTemplate2.Triggers.Add(multiDataTrigger18);
        Create421(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 5716 of the XAML).</summary>
    /// <param name="multiDataTrigger18">The object to add to.</param>
    private static void Create420(MultiDataTrigger multiDataTrigger18)
    {
        multiDataTrigger18.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-2,0,-2,-2")));
        multiDataTrigger18.Setters.Add(new Setter(UIElement.OpacityProperty, 1.0, TextInnerBorder));
        multiDataTrigger18.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1011), TextInnerBorder));
        multiDataTrigger18.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1011), TextMainBorder));
    }

    /// <summary>Adds more to an object of an earlier method (line 5721 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create421(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger19 = new MultiDataTrigger();
        multiDataTrigger19.Conditions.Add(new Condition { Binding = new Binding { Path = new(TabItem.IsSelectedProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger19.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Right
            });
        multiDataTrigger19.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0111), TextInnerBorder));
        multiDataTrigger19.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0111), TextMainBorder));
        controlTemplate2.Triggers.Add(multiDataTrigger19);
        var multiDataTrigger20 = new MultiDataTrigger();
        multiDataTrigger20.Conditions.Add(new Condition { Binding = new Binding { Path = new(TabItem.IsSelectedProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger20.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Right
            });
        multiDataTrigger20.Setters.Add(new Setter(Panel.ZIndexProperty, 1));
        Create422(multiDataTrigger20);
        controlTemplate2.Triggers.Add(multiDataTrigger20);
        Create423(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 5735 of the XAML).</summary>
    /// <param name="multiDataTrigger20">The object to add to.</param>
    private static void Create422(MultiDataTrigger multiDataTrigger20)
    {
        multiDataTrigger20.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,-2,-2,-2")));
        multiDataTrigger20.Setters.Add(new Setter(UIElement.OpacityProperty, 1.0, TextInnerBorder));
        multiDataTrigger20.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0111), TextInnerBorder));
        multiDataTrigger20.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0111), TextMainBorder));
    }

    /// <summary>Adds more to an object of an earlier method (line 5740 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create423(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger21 = new MultiDataTrigger();
        multiDataTrigger21.Conditions.Add(new Condition { Binding = new Binding { Path = new(TabItem.IsSelectedProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger21.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Top
            });
        multiDataTrigger21.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1110), TextInnerBorder));
        multiDataTrigger21.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1110), TextMainBorder));
        controlTemplate2.Triggers.Add(multiDataTrigger21);
        var multiDataTrigger22 = new MultiDataTrigger();
        multiDataTrigger22.Conditions.Add(new Condition { Binding = new Binding { Path = new(TabItem.IsSelectedProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger22.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Top
            });
        multiDataTrigger22.Setters.Add(new Setter(Panel.ZIndexProperty, 1));
        Create424(multiDataTrigger22);
        controlTemplate2.Triggers.Add(multiDataTrigger22);
    }

    /// <summary>Adds more to an object of an earlier method (line 5754 of the XAML).</summary>
    /// <param name="multiDataTrigger22">The object to add to.</param>
    private static void Create424(MultiDataTrigger multiDataTrigger22)
    {
        multiDataTrigger22.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-2,-2,-2,0")));
        multiDataTrigger22.Setters.Add(new Setter(UIElement.OpacityProperty, 1.0, TextInnerBorder));
        multiDataTrigger22.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1110), TextInnerBorder));
        multiDataTrigger22.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1110), TextMainBorder));
    }

    /// <summary>Creates top level resource 228 of the dictionary (line 5768 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create426()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFABAdB3") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5814 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create431(Style style1)
    {
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = TextBoxBase.IsInactiveSelectionHighlightEnabledProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = TextBoxBase.IsSelectionActiveProperty, Value = false });
        multiTrigger7.Setters.Add(new Setter(TextBoxBase.SelectionBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey)));
        multiTrigger7.Setters.Add(new Setter(TextBoxBase.SelectionTextBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
        style1.Triggers.Add(multiTrigger7);
    }

    /// <summary>Adds more to an object of an earlier method (line 5877 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create434(Style style1)
    {
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = PasswordBox.IsInactiveSelectionHighlightEnabledProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = PasswordBox.IsSelectionActiveProperty, Value = false });
        multiTrigger7.Setters.Add(new Setter(PasswordBox.SelectionBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey)));
        multiTrigger7.Setters.Add(new Setter(PasswordBox.SelectionTextBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
        style1.Triggers.Add(multiTrigger7);
    }

    /// <summary>Creates a resource of a local dictionary (line 5912 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create437()
    {
        var style1 = new Style(typeof(FlowDocument));
        style1.Setters.Add(new Setter(FrameworkContentElement.OverridesDefaultStyleProperty, true));
        return style1;
    }

    /// <summary>Creates top level resource 235 of the dictionary (line 5947 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create439()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        var border5 = new FrameworkElementFactory(typeof(Border));
        border5.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0011));
        border5.SetResourceReference(Border.BackgroundProperty, SystemColors.ControlBrushKey);
        border5.SetResourceReference(Border.BorderBrushProperty, SystemColors.ControlDarkDarkBrushKey);
        grid4.AppendChild(border5);
        var border6 = new FrameworkElementFactory(typeof(Border));
        border6.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0011));
        border6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border6.SetResourceReference(Border.BackgroundProperty, SystemColors.ControlLightLightBrushKey);
        border6.SetResourceReference(Border.BorderBrushProperty, SystemColors.ControlDarkBrushKey);
        grid4.AppendChild(border6);
        var border7 = new FrameworkElementFactory(typeof(Border));
        border7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        border7.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid4.AppendChild(border7);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 236 of the dictionary (line 5980 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create440()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFF1F2F7") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 237 of the dictionary (line 5981 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create441()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF767676") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 238 of the dictionary (line 5982 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create442()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF575757") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6068 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private static void Create445(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
    }

    /// <summary>Adds more to an object of an earlier method (line 6072 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create446(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = VirtualizingPanel.IsVirtualizingProperty, Value = true };
        trigger7.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true, "_tv_scrollviewer_"));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Adds more to an object of an earlier method (line 6083 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create447(Style style1)
    {
        var trigger7 = new Trigger { Property = VirtualizingPanel.IsVirtualizingProperty, Value = true };
        var virtualizingStackPanel9 = new FrameworkElementFactory(typeof(VirtualizingStackPanel));
        var itemsPanelTemplate8 = new ItemsPanelTemplate { VisualTree = virtualizingStackPanel9 };
        trigger7.Setters.Add(new Setter(ItemsControl.ItemsPanelProperty, itemsPanelTemplate8));
        style1.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 241 of the dictionary (line 6096 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create448()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF818181") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 243 of the dictionary (line 6098 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create450()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF27C7F7") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 244 of the dictionary (line 6099 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create451()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFCCEEFB") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 245 of the dictionary (line 6100 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create452()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF262626") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 246 of the dictionary (line 6101 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create453()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF595959") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 247 of the dictionary (line 6102 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create454()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF1CC4F7") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 248 of the dictionary (line 6103 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create455()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF82DFFB") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 249 of the dictionary (line 6111 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static PathGeometry Create456()
    {
        var lineSegment3 = new LineSegment { Point = ThemeBuildSupport.PointOf("0 6") };
        ThemeBuildSupport.Freeze(lineSegment3);
        var lineSegment4 = new LineSegment { Point = ThemeBuildSupport.PointOf("6 0") };
        ThemeBuildSupport.Freeze(lineSegment4);
        var pathFigure2 = new PathFigure { IsFilled = true, StartPoint = ThemeBuildSupport.PointOf("0 0"), IsClosed = true };
        pathFigure2.Segments.Add(lineSegment3);
        pathFigure2.Segments.Add(lineSegment4);
        ThemeBuildSupport.Freeze(pathFigure2);
        var pathGeometry1 = new PathGeometry();
        pathGeometry1.Figures.Add(pathFigure2);
        ThemeBuildSupport.Freeze(pathGeometry1);
        return pathGeometry1;
    }

    /// <summary>Creates top level resource 251 of the dictionary (line 6204 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create459()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6235 of the XAML).</summary>
    /// <param name="columnDefinition6">The object to add to.</param>
    private static void Create461(FrameworkElementFactory columnDefinition6)
    {
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
    }

    /// <summary>Adds more to an object of an earlier method (line 6263 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create463(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = TreeViewItem.IsExpandedProperty, Value = false };
        trigger7.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "ItemsHost"));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Hidden, TextExpander));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = TreeViewItem.IsSelectedProperty, Value = true };
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), TextBd));
        trigger9.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger9);
        var multiTrigger10 = new MultiTrigger();
        multiTrigger10.Conditions.Add(new Condition { Property = TreeViewItem.IsSelectedProperty, Value = true });
        multiTrigger10.Conditions.Add(new Condition { Property = TreeViewItem.IsSelectionActiveProperty, Value = false });
        multiTrigger10.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey), TextBd));
        multiTrigger10.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(multiTrigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 253 of the dictionary (line 6323 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create465()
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

    /// <summary>Creates top level resource 254 of the dictionary (line 6347 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create466()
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

    /// <summary>Creates top level resource 256 of the dictionary (line 6414 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static JournalEntryListConverter Create468()
    {
        return new();
    }

    /// <summary>Creates top level resource 257 of the dictionary (line 6417 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create469()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(new Setter(HeaderedItemsControl.HeaderProperty, new Binding { Path = new("Name") }));
        style1.Setters.Add(new Setter(MenuItem.CommandProperty, NavigationCommands.NavigateJournal));
        style1.Setters.Add(
            new Setter(MenuItem.CommandTargetProperty, new Binding { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) } }));
        style1.Setters.Add(new Setter(MenuItem.CommandParameterProperty, new Binding { RelativeSource = RelativeSource.Self }));
        return style1;
    }
}
