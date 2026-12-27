// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>Part 6 of the theme dictionary themes/fluent: static methods that create its resources.</summary>
internal sealed partial class FluentDictionary
{
    /// <summary>Creates top level resource 1 of the dictionary (line 11 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ContextMenu Create1()
    {
        var menuItem2 = new MenuItem { Command = ApplicationCommands.Copy };
        var menuItem3 = new MenuItem { Command = ApplicationCommands.Cut };
        var menuItem4 = new MenuItem { Command = ApplicationCommands.Paste };
        var contextMenu1 = new ContextMenu();
        _ = contextMenu1.Items.Add(menuItem2);
        _ = contextMenu1.Items.Add(menuItem3);
        _ = contextMenu1.Items.Add(menuItem4);
        return contextMenu1;
    }

    /// <summary>Creates top level resource 2 of the dictionary (line 16 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create2()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Rectangle.RadiusXProperty, Double4);
        rectangle3.SetValue(Rectangle.RadiusYProperty, Double4);
        rectangle3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-3"));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        rectangle3.SetResourceReference(Shape.StrokeProperty, "KeyboardFocusBorderColorBrush");
        rectangle3.SetValue(Shape.StrokeThicknessProperty, Double2);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 3 of the dictionary (line 25 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create3()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Rectangle.RadiusXProperty, Double4);
        rectangle3.SetValue(Rectangle.RadiusYProperty, Double4);
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        rectangle3.SetResourceReference(Shape.StrokeProperty, "KeyboardFocusBorderColorBrush");
        rectangle3.SetValue(Shape.StrokeThicknessProperty, Double2);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 114 of the XAML).</summary>
    /// <param name="contentPresenter4">The object to add to.</param>
    private static void Create20(FrameworkElementFactory contentPresenter4)
    {
        contentPresenter4.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        contentPresenter4.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        contentPresenter4.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 117 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create21(ControlTemplate controlTemplate2)
    {
        var trigger5 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ButtonBackgroundPointerOver"), TextContentBorder));
        trigger5.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("ButtonBorderBrushPointerOver"), TextContentBorder));
        trigger5.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ButtonForegroundPointerOver"), TextContentPresenter));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ButtonBackgroundDisabled"), TextContentBorder));
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("ButtonBorderBrushDisabled"), TextContentBorder));
        trigger6.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ButtonForegroundDisabled"), TextContentPresenter));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ButtonBackgroundPressed"), TextContentBorder));
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("ButtonBorderBrushPressed"), TextContentBorder));
        trigger7.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ButtonForegroundPressed"), TextContentPresenter));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Adds more to an object of an earlier method (line 156 of the XAML).</summary>
    /// <param name="contentPresenter4">The object to add to.</param>
    private static void Create23(FrameworkElementFactory contentPresenter4)
    {
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        contentPresenter4.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        contentPresenter4.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 159 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create24(ControlTemplate controlTemplate2)
    {
        var trigger5 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("AccentButtonBackgroundPointerOver"), TextContentBorder));
        trigger5.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("AccentButtonBorderBrushPointerOver"), TextContentBorder));
        trigger5.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("AccentButtonForegroundPointerOver"), TextContentPresenter));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("AccentButtonBackgroundPressed"), TextContentBorder));
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("AccentButtonBorderBrushPressed"), TextContentBorder));
        trigger6.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("AccentButtonForegroundPressed"), TextContentPresenter));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("AccentButtonBackgroundDisabled"), TextContentBorder));
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("AccentButtonBorderBrushDisabled"), TextContentBorder));
        trigger7.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("AccentButtonForegroundDisabled"), TextContentPresenter));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 23 of the dictionary (line 182 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create27()
    {
        var style1 = new Style(typeof(CalendarDayButton));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double40));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double40));
        style1.Setters.Add(new Setter(FrameworkElement.MaxWidthProperty, Double60));
        style1.Setters.Add(new Setter(FrameworkElement.MaxHeightProperty, Double60));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, Double14));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), "TodayBackground");
        rectangle4.SetResourceReference(Shape.FillProperty, "CalendarViewTodayBackground");
        rectangle4.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle4.SetValue(Rectangle.RadiusXProperty, Double99);
        rectangle4.SetValue(Rectangle.RadiusYProperty, Double99);
        grid3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextSelectedBackground);
        rectangle5.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle5.SetValue(Rectangle.RadiusXProperty, Double99);
        rectangle5.SetValue(Rectangle.RadiusYProperty, Double99);
        rectangle5.SetResourceReference(Shape.StrokeProperty, "CalendarViewSelectedBorderBrush");
        rectangle5.SetValue(Shape.StrokeThicknessProperty, 1.0);
        grid3.AppendChild(rectangle5);
        var border6 = new FrameworkElementFactory(typeof(Border));
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border6.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        grid3.AppendChild(border6);
        Create28(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(CalendarDayButton)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 198 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create28(FrameworkElementFactory grid3)
    {
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), TextHighlightBackground);
        rectangle7.SetResourceReference(Shape.FillProperty, "CalendarViewItemBackgroundPointerOver");
        rectangle7.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle7.SetValue(Rectangle.RadiusXProperty, Double99);
        rectangle7.SetValue(Rectangle.RadiusYProperty, Double99);
        grid3.AppendChild(rectangle7);
        var contentPresenter8 = new FrameworkElementFactory(typeof(ContentPresenter), TextNormalText);
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,1,5,1"));
        contentPresenter8.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter8.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter8.SetResourceReference(TextBlock.ForegroundProperty, ResourceKeys.CalendarViewForeground);
        grid3.AppendChild(contentPresenter8);
        var rectangle9 = new FrameworkElementFactory(typeof(Rectangle), TextDayButtonFocusVisual);
        rectangle9.SetValue(UIElement.IsHitTestVisibleProperty, false);
        rectangle9.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle9.SetValue(Rectangle.RadiusYProperty, 1.0);
        rectangle9.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        var solidColorBrush10 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextTransparent) };
        ThemeBuildSupport.Freeze(solidColorBrush10);
        rectangle9.SetValue(Shape.StrokeProperty, solidColorBrush10);
        grid3.AppendChild(rectangle9);
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create29));
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 205 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create29()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0001) };
        var visualState3 = new VisualState { Name = TextNormal };
        var doubleAnimation6 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, TextHighlightBackground);
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        var visualState4 = new VisualState { Name = TextMouseOver, Storyboard = storyboard5 };
        var doubleAnimation9 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation9.SetValue(Storyboard.TargetNameProperty, TextHighlightBackground);
        doubleAnimation9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard8 = new Storyboard();
        storyboard8.Children.Add(doubleAnimation9);
        var visualState7 = new VisualState { Name = TextPressed, Storyboard = storyboard8 };
        var doubleAnimation12 = new DoubleAnimation { To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation12.SetValue(Storyboard.TargetNameProperty, TextHighlightBackground);
        doubleAnimation12.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var doubleAnimation13 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation13.SetValue(Storyboard.TargetNameProperty, TextNormalText);
        doubleAnimation13.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard11 = new Storyboard();
        storyboard11.Children.Add(doubleAnimation12);
        storyboard11.Children.Add(doubleAnimation13);
        var visualState10 = new VisualState { Name = TextDisabled, Storyboard = storyboard11 };
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        _ = visualStateGroup1.States.Add(visualState7);
        _ = visualStateGroup1.States.Add(visualState10);
        var visualStateGroup14 = Create30();
        var visualStateGroup15 = Create31();
        var visualStateGroup16 = Create32();
        var visualStateGroup17 = Create33();
        var visualStateGroup18 = new VisualStateGroup { Name = "BlackoutDayStates" };
        return [visualStateGroup1, visualStateGroup14, visualStateGroup15, visualStateGroup16, visualStateGroup17, visualStateGroup18];
    }

    /// <summary>Creates a part of a larger object (line 228 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create30()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualState3 = new VisualState { Name = TextUnselected };
        var doubleAnimation6 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, TextSelectedBackground);
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        var visualState4 = new VisualState { Name = TextSelected, Storyboard = storyboard5 };
        var visualStateGroup1 = new VisualStateGroup { Name = TextSelectionStates };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        return visualStateGroup1;
    }

    /// <summary>Creates a part of a larger object (line 239 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create31()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var discreteObjectKeyFrame6 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Visibility.Visible };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame6);
        var objectAnimationUsingKeyFrames5 = new ObjectAnimationUsingKeyFrames { Duration = ThemeBuildSupport.DurationOf(Text0) };
        objectAnimationUsingKeyFrames5.SetValue(Storyboard.TargetNameProperty, TextDayButtonFocusVisual);
        objectAnimationUsingKeyFrames5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames5.KeyFrames.Add(discreteObjectKeyFrame6);
        var storyboard4 = new Storyboard();
        storyboard4.Children.Add(objectAnimationUsingKeyFrames5);
        var visualState3 = new VisualState { Name = "CalendarButtonFocused", Storyboard = storyboard4 };
        var discreteObjectKeyFrame10 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Visibility.Collapsed };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame10);
        var objectAnimationUsingKeyFrames9 = new ObjectAnimationUsingKeyFrames { Duration = ThemeBuildSupport.DurationOf(Text0) };
        objectAnimationUsingKeyFrames9.SetValue(Storyboard.TargetNameProperty, TextDayButtonFocusVisual);
        objectAnimationUsingKeyFrames9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames9.KeyFrames.Add(discreteObjectKeyFrame10);
        var storyboard8 = new Storyboard();
        storyboard8.Children.Add(objectAnimationUsingKeyFrames9);
        var visualState7 = new VisualState { Name = "CalendarButtonUnfocused", Storyboard = storyboard8 };
        var visualStateGroup1 = new VisualStateGroup { Name = "CalendarButtonFocusStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState7);
        return visualStateGroup1;
    }

    /// <summary>Creates a part of a larger object (line 266 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create32()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualState3 = new VisualState { Name = "Active" };
        var visualStateGroup1 = new VisualStateGroup { Name = "ActiveStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        return visualStateGroup1;
    }

    /// <summary>Creates a part of a larger object (line 272 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create33()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualState3 = new VisualState { Name = "RegularDay" };
        var doubleAnimation6 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, "TodayBackground");
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var discreteObjectKeyFrame8 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf("0:0:0") };
        ThemeBuildSupport.SetResourceReference(discreteObjectKeyFrame8, ObjectKeyFrame.ValueProperty, "CalendarViewTodayForeground");
        var objectAnimationUsingKeyFrames7 = new ObjectAnimationUsingKeyFrames();
        objectAnimationUsingKeyFrames7.SetValue(Storyboard.TargetNameProperty, TextNormalText);
        objectAnimationUsingKeyFrames7.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text02, TextBlock.ForegroundProperty));
        _ = objectAnimationUsingKeyFrames7.KeyFrames.Add(discreteObjectKeyFrame8);
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        storyboard5.Children.Add(objectAnimationUsingKeyFrames7);
        var visualState4 = new VisualState { Name = "Today", Storyboard = storyboard5 };
        var visualStateGroup1 = new VisualStateGroup { Name = "DayStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        return visualStateGroup1;
    }

    /// <summary>Creates top level resource 24 of the dictionary (line 296 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create34()
    {
        var style1 = new Style(typeof(CalendarButton));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double40));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double40));
        style1.Setters.Add(new Setter(FrameworkElement.MaxWidthProperty, Double70));
        style1.Setters.Add(new Setter(FrameworkElement.MaxHeightProperty, Double70));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, Double14));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextSelectedBackground);
        rectangle4.SetResourceReference(Shape.FillProperty, "CalendarViewSelectedBackground");
        rectangle4.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle4.SetValue(Rectangle.RadiusXProperty, Double99);
        rectangle4.SetValue(Rectangle.RadiusYProperty, Double99);
        grid3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextBackground);
        rectangle5.SetResourceReference(Shape.FillProperty, "CalendarViewItemBackgroundPointerOver");
        rectangle5.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle5.SetValue(Rectangle.RadiusXProperty, Double99);
        rectangle5.SetValue(Rectangle.RadiusYProperty, Double99);
        grid3.AppendChild(rectangle5);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter), TextNormalText);
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1011));
        contentPresenter6.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter6.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter6.SetResourceReference(TextBlock.ForegroundProperty, ResourceKeys.CalendarViewForeground);
        grid3.AppendChild(contentPresenter6);
        Create35(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(CalendarButton)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 312 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create35(FrameworkElementFactory grid3)
    {
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), "CalendarButtonFocusVisual");
        rectangle7.SetValue(UIElement.IsHitTestVisibleProperty, false);
        rectangle7.SetValue(Rectangle.RadiusXProperty, Double99);
        rectangle7.SetValue(Rectangle.RadiusYProperty, Double99);
        rectangle7.SetResourceReference(Shape.StrokeProperty, ResourceKeys.CalendarViewForeground);
        rectangle7.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grid3.AppendChild(rectangle7);
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create36));
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 313 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create36()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0001) };
        var visualState3 = new VisualState { Name = TextNormal };
        var doubleAnimation6 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, TextBackground);
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        var visualState4 = new VisualState { Name = TextMouseOver, Storyboard = storyboard5 };
        var doubleAnimation9 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation9.SetValue(Storyboard.TargetNameProperty, TextBackground);
        doubleAnimation9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard8 = new Storyboard();
        storyboard8.Children.Add(doubleAnimation9);
        var visualState7 = new VisualState { Name = TextPressed, Storyboard = storyboard8 };
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        _ = visualStateGroup1.States.Add(visualState7);
        var visualTransition11 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualState12 = new VisualState { Name = TextUnselected };
        var doubleAnimation15 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation15.SetValue(Storyboard.TargetNameProperty, TextSelectedBackground);
        doubleAnimation15.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var discreteObjectKeyFrame17 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf("0:0:0") };
        ThemeBuildSupport.SetResourceReference(discreteObjectKeyFrame17, ObjectKeyFrame.ValueProperty, "CalendarViewTodayForeground");
        var objectAnimationUsingKeyFrames16 = new ObjectAnimationUsingKeyFrames();
        objectAnimationUsingKeyFrames16.SetValue(Storyboard.TargetNameProperty, TextNormalText);
        objectAnimationUsingKeyFrames16.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text02, TextBlock.ForegroundProperty));
        _ = objectAnimationUsingKeyFrames16.KeyFrames.Add(discreteObjectKeyFrame17);
        var storyboard14 = new Storyboard();
        storyboard14.Children.Add(doubleAnimation15);
        storyboard14.Children.Add(objectAnimationUsingKeyFrames16);
        var visualState13 = new VisualState { Name = TextSelected, Storyboard = storyboard14 };
        var visualStateGroup10 = new VisualStateGroup { Name = TextSelectionStates };
        _ = visualStateGroup10.Transitions.Add(visualTransition11);
        _ = visualStateGroup10.States.Add(visualState12);
        _ = visualStateGroup10.States.Add(visualState13);
        var visualStateGroup18 = Create32();
        var visualStateGroup19 = Create38();
        return [visualStateGroup1, visualStateGroup10, visualStateGroup18, visualStateGroup19];
    }

    /// <summary>Creates a part of a larger object (line 352 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create38()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var discreteObjectKeyFrame6 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Visibility.Visible };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame6);
        var objectAnimationUsingKeyFrames5 = new ObjectAnimationUsingKeyFrames { Duration = ThemeBuildSupport.DurationOf(Text0) };
        objectAnimationUsingKeyFrames5.SetValue(Storyboard.TargetNameProperty, "CalendarButtonFocusVisual");
        objectAnimationUsingKeyFrames5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames5.KeyFrames.Add(discreteObjectKeyFrame6);
        var storyboard4 = new Storyboard();
        storyboard4.Children.Add(objectAnimationUsingKeyFrames5);
        var visualState3 = new VisualState { Name = "CalendarButtonFocused", Storyboard = storyboard4 };
        var visualState7 = new VisualState { Name = "CalendarButtonUnfocused" };
        var visualStateGroup1 = new VisualStateGroup { Name = "CalendarButtonFocusStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState7);
        return visualStateGroup1;
    }

    /// <summary>Creates top level resource 25 of the dictionary (line 375 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create39()
    {
        var style1 = new Style(typeof(CalendarItem));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var grid3 = new FrameworkElementFactory(typeof(Grid), TextPART_Root);
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid4.AppendChild(rowDefinition7);
        var grid8 = new FrameworkElementFactory(typeof(Grid));
        grid8.SetValue(Grid.RowProperty, 0);
        grid8.SetValue(KeyboardNavigation.TabIndexProperty, 0);
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid8.AppendChild(columnDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid8.AppendChild(columnDefinition10);
        var columnDefinition11 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create40(columnDefinition11);
        grid8.AppendChild(columnDefinition11);
        Create41(grid8);
        grid4.AppendChild(grid8);
        Create44(grid4);
        grid3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(CalendarItem)) { VisualTree = grid3 };
        Create51(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 397 of the XAML).</summary>
    /// <param name="columnDefinition11">The object to add to.</param>
    private static void Create40(FrameworkElementFactory columnDefinition11)
    {
        columnDefinition11.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 399 of the XAML).</summary>
    /// <param name="grid8">The object to add to.</param>
    private static void Create41(FrameworkElementFactory grid8)
    {
        var button12 = new FrameworkElementFactory(typeof(Button), "PART_HeaderButton");
        button12.SetValue(Grid.ColumnProperty, 0);
        button12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("7,6,3,7"));
        button12.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("8,7,8,8"));
        button12.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        button12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        button12.SetValue(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        button12.SetValue(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        button12.SetValue(UIElement.FocusableProperty, true);
        button12.SetValue(Control.FontSizeProperty, Double14);
        button12.SetValue(Control.FontWeightProperty, FontWeights.SemiBold);
        button12.SetResourceReference(Control.ForegroundProperty, ResourceKeys.CalendarViewForeground);
        grid8.AppendChild(button12);
        var button13 = new FrameworkElementFactory(typeof(Button), "PART_PreviousButton");
        button13.SetValue(Grid.ColumnProperty, 1);
        button13.SetValue(FrameworkElement.WidthProperty, Double26);
        button13.SetValue(FrameworkElement.HeightProperty, Double26);
        button13.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("7,6,7,7"));
        button13.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0));
        button13.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        button13.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        button13.SetValue(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        button13.SetValue(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        button13.SetValue(UIElement.FocusableProperty, true);
        button13.SetValue(AutomationProperties.NameProperty, "Previous");
        button13.SetResourceReference(Control.ForegroundProperty, "CalendarViewNavigationButtonForeground");
        var textBlock14 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock14.SetValue(TextBlock.FontSizeProperty, Double8);
        Create42(textBlock14);
        button13.AppendChild(textBlock14);
        grid8.AppendChild(button13);
        Create43(grid8);
    }

    /// <summary>Adds more to an object of an earlier method (line 402 of the XAML).</summary>
    /// <param name="textBlock14">The object to add to.</param>
    private static void Create42(FrameworkElementFactory textBlock14)
    {
        textBlock14.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
    }

    /// <summary>Adds more to an object of an earlier method (line 405 of the XAML).</summary>
    /// <param name="grid8">The object to add to.</param>
    private static void Create43(FrameworkElementFactory grid8)
    {
        var button15 = new FrameworkElementFactory(typeof(Button), "PART_NextButton");
        button15.SetValue(Grid.ColumnProperty, Int2);
        button15.SetValue(FrameworkElement.WidthProperty, Double26);
        button15.SetValue(FrameworkElement.HeightProperty, Double26);
        button15.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("7,6,7,7"));
        button15.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0));
        button15.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        button15.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        button15.SetValue(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        button15.SetValue(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        button15.SetValue(UIElement.FocusableProperty, true);
        button15.SetValue(AutomationProperties.NameProperty, "Next");
        button15.SetResourceReference(Control.ForegroundProperty, "CalendarViewNavigationButtonForeground");
        var textBlock16 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock16.SetValue(TextBlock.FontSizeProperty, Double8);
        textBlock16.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        button15.AppendChild(textBlock16);
        grid8.AppendChild(button15);
    }

    /// <summary>Adds more to an object of an earlier method (line 411 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create44(FrameworkElementFactory grid4)
    {
        var border12 = new FrameworkElementFactory(typeof(Border));
        border12.SetValue(Grid.RowProperty, 1);
        border12.SetValue(FrameworkElement.HeightProperty, Double0_5);
        border12.SetResourceReference(Border.BackgroundProperty, "CalendarViewBorderBrush");
        grid4.AppendChild(border12);
        var grid13 = new FrameworkElementFactory(typeof(Grid), TextPART_MonthView);
        grid13.SetValue(Grid.RowProperty, Int2);
        grid13.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        grid13.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        grid13.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Once);
        grid13.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        grid13.SetValue(UIElement.VisibilityProperty, Visibility.Visible);
        var columnDefinition14 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition14.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid13.AppendChild(columnDefinition14);
        var columnDefinition15 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition15.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid13.AppendChild(columnDefinition15);
        var columnDefinition16 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition16.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid13.AppendChild(columnDefinition16);
        var columnDefinition17 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition17.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid13.AppendChild(columnDefinition17);
        var columnDefinition18 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition18.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid13.AppendChild(columnDefinition18);
        var columnDefinition19 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create45(columnDefinition19);
        grid13.AppendChild(columnDefinition19);
        var columnDefinition20 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create46(columnDefinition20);
        grid13.AppendChild(columnDefinition20);
        Create47(grid13);
        grid4.AppendChild(grid13);
        Create48(grid4);
    }

    /// <summary>Adds more to an object of an earlier method (line 420 of the XAML).</summary>
    /// <param name="columnDefinition19">The object to add to.</param>
    private static void Create45(FrameworkElementFactory columnDefinition19)
    {
        columnDefinition19.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
    }

    /// <summary>Adds more to an object of an earlier method (line 421 of the XAML).</summary>
    /// <param name="columnDefinition20">The object to add to.</param>
    private static void Create46(FrameworkElementFactory columnDefinition20)
    {
        columnDefinition20.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
    }

    /// <summary>Adds more to an object of an earlier method (line 423 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private static void Create47(FrameworkElementFactory grid13)
    {
        var rowDefinition21 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition21.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid13.AppendChild(rowDefinition21);
        var rowDefinition22 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition22.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid13.AppendChild(rowDefinition22);
        var rowDefinition23 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition23.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid13.AppendChild(rowDefinition23);
        var rowDefinition24 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition24.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid13.AppendChild(rowDefinition24);
        var rowDefinition25 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition25.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid13.AppendChild(rowDefinition25);
        var rowDefinition26 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition26.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid13.AppendChild(rowDefinition26);
        var rowDefinition27 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition27.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid13.AppendChild(rowDefinition27);
    }

    /// <summary>Adds more to an object of an earlier method (line 433 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create48(FrameworkElementFactory grid4)
    {
        var grid21 = new FrameworkElementFactory(typeof(Grid), TextPART_YearView);
        grid21.SetValue(Grid.RowProperty, Int2);
        grid21.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        grid21.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        grid21.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        grid21.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Once);
        grid21.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        var columnDefinition22 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition22.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid21.AppendChild(columnDefinition22);
        var columnDefinition23 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition23.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid21.AppendChild(columnDefinition23);
        var columnDefinition24 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition24.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid21.AppendChild(columnDefinition24);
        var columnDefinition25 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition25.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid21.AppendChild(columnDefinition25);
        var rowDefinition26 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition26.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid21.AppendChild(rowDefinition26);
        var rowDefinition27 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition27.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid21.AppendChild(rowDefinition27);
        var rowDefinition28 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition28.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid21.AppendChild(rowDefinition28);
        grid4.AppendChild(grid21);
        Create49(grid4);
    }

    /// <summary>Adds more to an object of an earlier method (line 446 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create49(FrameworkElementFactory grid4)
    {
        var rectangle29 = new FrameworkElementFactory(typeof(Rectangle), TextPART_DisabledVisual);
        rectangle29.SetValue(Grid.RowProperty, 0);
        rectangle29.SetValue(Grid.RowSpanProperty, Int2);
        rectangle29.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle29.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle29.SetValue(Rectangle.RadiusYProperty, Double2);
        rectangle29.SetValue(Shape.StretchProperty, Stretch.Fill);
        rectangle29.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        rectangle29.SetValue(Shape.StrokeThicknessProperty, 0.0);
        rectangle29.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        rectangle29.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Once);
        rectangle29.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        rectangle29.SetValue(Shape.FillProperty, ThemeBuildSupport.Fresh(Create50));
        grid4.AppendChild(rectangle29);
    }

    /// <summary>Creates a value of a template that an animation changes or that refers to a resource (line 447 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create50()
    {
        var solidColorBrush1 = new SolidColorBrush();
        ThemeBuildSupport.SetResourceReference(solidColorBrush1, SolidColorBrush.ColorProperty, "ControlFillColorDefault");
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 454 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create51(ControlTemplate controlTemplate2)
    {
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_DisabledVisual));
        controlTemplate2.Triggers.Add(trigger12);
        var dataTrigger13 = new DataTrigger
        {
            Binding = new Binding { Path = new(Calendar.DisplayModeProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Calendar) } },
            Value = CalendarMode.Year
        };
        dataTrigger13.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Hidden, TextPART_MonthView));
        dataTrigger13.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_YearView));
        controlTemplate2.Triggers.Add(dataTrigger13);
        var dataTrigger14 = new DataTrigger
        {
            Binding = new Binding { Path = new(Calendar.DisplayModeProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Calendar) } },
            Value = CalendarMode.Decade
        };
        dataTrigger14.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Hidden, TextPART_MonthView));
        dataTrigger14.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_YearView));
        controlTemplate2.Triggers.Add(dataTrigger14);
        controlTemplate2.Resources.Add(CalendarItem.DayTitleTemplateResourceKey, Create52());
    }

    /// <summary>Creates a resource of a local dictionary (line 467 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create52()
    {
        var textBlock2 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock2.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        textBlock2.SetValue(TextBlock.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text12));
        textBlock2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        textBlock2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        textBlock2.SetValue(TextBlock.FontSizeProperty, Double14);
        textBlock2.SetValue(TextBlock.FontWeightProperty, FontWeights.Bold);
        textBlock2.SetResourceReference(TextBlock.ForegroundProperty, ResourceKeys.CalendarViewForeground);
        textBlock2.SetBinding(TextBlock.TextProperty, new Binding());
        return new() { VisualTree = textBlock2 };
    }

    /// <summary>Adds more to an object of an earlier method (line 532 of the XAML).</summary>
    /// <param name="columnDefinition6">The object to add to.</param>
    private static void Create56(FrameworkElementFactory columnDefinition6)
    {
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
    }

    /// <summary>Adds more to an object of an earlier method (line 541 of the XAML).</summary>
    /// <param name="contentPresenter11">The object to add to.</param>
    private static void Create58(FrameworkElementFactory contentPresenter11)
    {
        contentPresenter11.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        contentPresenter11.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        contentPresenter11.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter11.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter11.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
    }

    /// <summary>Adds more to an object of an earlier method (line 578 of the XAML).</summary>
    /// <param name="multiTrigger11">The object to add to.</param>
    private static void Create60(MultiTrigger multiTrigger11)
    {
        multiTrigger11.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundStrokeUncheckedPointerOver"), TextStrokeBorder));
        multiTrigger11.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxBorderBrushUncheckedPointerOver"), TextRootBorder));
        multiTrigger11.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxBackgroundUncheckedPointerOver"), TextRootBorder));
    }

    /// <summary>Adds more to an object of an earlier method (line 583 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create61(ControlTemplate controlTemplate2)
    {
        var multiTrigger12 = new MultiTrigger();
        multiTrigger12.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger12.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = false });
        multiTrigger12.Conditions.Add(new Condition { Property = ButtonBase.IsPressedProperty, Value = true });
        multiTrigger12.Setters.Add(
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundFillUncheckedPressed"), TextControlBorderIconPresenter));
        multiTrigger12.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundStrokeUncheckedPressed"), TextStrokeBorder));
        multiTrigger12.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxBorderBrushUncheckedPressed"), TextRootBorder));
        multiTrigger12.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxBackgroundUncheckedPressed"), TextRootBorder));
        controlTemplate2.Triggers.Add(multiTrigger12);
        var multiTrigger13 = new MultiTrigger();
        multiTrigger13.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger13.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = null });
        multiTrigger13.Conditions.Add(new Condition { Property = ButtonBase.IsPressedProperty, Value = false });
        multiTrigger13.Setters.Add(
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundFillIndeterminatePointerOver"), TextControlBorderIconPresenter));
        multiTrigger13.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundStrokeIndeterminatePointerOver"), TextStrokeBorder));
        multiTrigger13.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxBorderBrushIndeterminatePointerOver"), TextRootBorder));
        multiTrigger13.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxBackgroundIndeterminatePointerOver"), TextRootBorder));
        controlTemplate2.Triggers.Add(multiTrigger13);
        var multiTrigger14 = new MultiTrigger();
        multiTrigger14.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger14.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = null });
        multiTrigger14.Conditions.Add(new Condition { Property = ButtonBase.IsPressedProperty, Value = true });
        multiTrigger14.Setters.Add(
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundFillIndeterminatePressed"), TextControlBorderIconPresenter));
        multiTrigger14.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundStrokeIndeterminatePressed"), TextStrokeBorder));
        multiTrigger14.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxBorderBrushIndeterminatePressed"), TextRootBorder));
        multiTrigger14.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxBackgroundIndeterminatePressed"), TextRootBorder));
        multiTrigger14.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension("CheckBoxCheckGlyphForegroundPressed"), TextControlIcon));
        controlTemplate2.Triggers.Add(multiTrigger14);
        Create62(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 620 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create62(ControlTemplate controlTemplate2)
    {
        var multiTrigger15 = new MultiTrigger();
        multiTrigger15.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger15.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger15.Conditions.Add(new Condition { Property = ButtonBase.IsPressedProperty, Value = false });
        multiTrigger15.Setters.Add(
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundFillCheckedPointerOver"), TextControlBorderIconPresenter));
        multiTrigger15.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundStrokeCheckedPointerOver"), TextStrokeBorder));
        multiTrigger15.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxBorderBrushCheckedPointerOver"), TextRootBorder));
        multiTrigger15.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxBackgroundCheckedPointerOver"), TextRootBorder));
        controlTemplate2.Triggers.Add(multiTrigger15);
        var multiTrigger16 = new MultiTrigger();
        multiTrigger16.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger16.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger16.Conditions.Add(new Condition { Property = ButtonBase.IsPressedProperty, Value = true });
        multiTrigger16.Setters.Add(
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundFillCheckedPressed"), TextControlBorderIconPresenter));
        multiTrigger16.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundStrokeCheckedPressed"), TextStrokeBorder));
        multiTrigger16.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxBorderBrushCheckedPressed"), TextRootBorder));
        multiTrigger16.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxBackgroundCheckedPressed"), TextRootBorder));
        multiTrigger16.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension("CheckBoxCheckGlyphForegroundPressed"), TextControlIcon));
        controlTemplate2.Triggers.Add(multiTrigger16);
        var trigger17 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger17.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundFillUncheckedDisabled"), TextControlBorderIconPresenter));
        trigger17.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxCheckBackgroundStrokeUncheckedDisabled"), TextStrokeBorder));
        trigger17.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension("CheckBoxForegroundUncheckedDisabled"), TextControlIcon));
        trigger17.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextFillColorDisabledBrush)));
        trigger17.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("CheckBoxBorderBrushUncheckedPressed"), TextRootBorder));
        trigger17.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("CheckBoxBackgroundUncheckedPressed"), TextRootBorder));
        controlTemplate2.Triggers.Add(trigger17);
    }

    /// <summary>Creates top level resource 30 of the dictionary (line 659 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create64()
    {
        var contentPresenter2 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter2.SetBinding(ContentPresenter.ContentProperty, new Binding { Path = new("Name") });
        contentPresenter2.SetValue(ContentPresenter.ContentStringFormatProperty, new TemplateBindingExtension(ContentPresenter.ContentStringFormatProperty));
        return new() { DataType = typeof(CollectionViewGroup), VisualTree = contentPresenter2 };
    }

    /// <summary>Creates top level resource 31 of the dictionary (line 677 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create65()
    {
        var style1 = new Style(typeof(TextBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(FrameworkElement.ContextMenuProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlContextMenu)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlForeground)));
        style1.Setters.Add(new Setter(TextBoxBase.CaretBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlForeground)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlElevationBorderBrush)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderThemeThickness)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Top));
        style1.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.IBeam));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(ResourceKeys.TextControlThemeMinHeight)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(ResourceKeys.TextControlThemeMinWidth)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, new DynamicResourceExtension(ResourceKeys.TextControlThemePadding)));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(TextBoxBase.SelectionBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlSelectionHighlightColor)));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var border4 = new FrameworkElementFactory(typeof(Border), TextContentBorder);
        border4.SetValue(FrameworkElement.MinWidthProperty, new TemplateBindingExtension(FrameworkElement.MinWidthProperty));
        border4.SetValue(FrameworkElement.MinHeightProperty, new TemplateBindingExtension(FrameworkElement.MinHeightProperty));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        Create66(border4);
        grid3.AppendChild(border4);
        Create67(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(TextBoxBase)) { VisualTree = grid3 };
        Create68(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 702 of the XAML).</summary>
    /// <param name="border4">The object to add to.</param>
    private static void Create66(FrameworkElementFactory border4)
    {
        border4.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 703 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create67(FrameworkElementFactory grid3)
    {
        var scrollViewer5 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer5.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        scrollViewer5.SetValue(ScrollViewer.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        scrollViewer5.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.HorizontalScrollBarVisibilityProperty));
        scrollViewer5.SetValue(ScrollViewer.IsDeferredScrollingEnabledProperty, new TemplateBindingExtension(ScrollViewer.IsDeferredScrollingEnabledProperty));
        scrollViewer5.SetValue(Control.IsTabStopProperty, new TemplateBindingExtension(Control.IsTabStopProperty));
        scrollViewer5.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        scrollViewer5.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        scrollViewer5.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.VerticalScrollBarVisibilityProperty));
        grid3.AppendChild(scrollViewer5);
    }

    /// <summary>Adds more to an object of an earlier method (line 706 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create68(ControlTemplate controlTemplate2)
    {
        var trigger5 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderBrushPointerOver), TextContentBorder));
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlForegroundPointerOver), TextPART_ContentHost));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsFocusedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BorderThicknessProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderThemeThicknessFocused), TextContentBorder));
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlBackgroundFocused), TextContentBorder));
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderBrushFocused), TextContentBorder));
        trigger6.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlForegroundFocused), TextPART_ContentHost));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlBackgroundDisabled), TextContentBorder));
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderBrushDisabled), TextContentBorder));
        trigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlForegroundDisabled), TextPART_ContentHost));
        controlTemplate2.Triggers.Add(trigger7);
    }
}
