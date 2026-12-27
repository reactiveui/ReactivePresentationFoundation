// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.xaml.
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
using Fluent.Controls;

namespace Microsoft.Windows.Themes;

/// <summary>Part 8 of the theme dictionary themes/fluent: static methods that create its resources.</summary>
internal sealed partial class FluentDictionary
{
    /// <summary>Creates top level resource 84 of the dictionary (line 1877 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create177()
    {
        var style1 = new Style(typeof(DocumentViewer));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(
            new Setter(
                FrameworkElement.ContextMenuProperty,
                new DynamicResourceExtension(new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIDocumentViewerContextMenu"))));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(UIElement.FocusableProperty, false);
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid4.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid4.AppendChild(columnDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid4.AppendChild(rowDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition8.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition8);
        var contentControl9 = new FrameworkElementFactory(typeof(ContentControl));
        contentControl9.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(PresentationUIStyleResources), "PUIDocumentViewerToolBarStyleKey"));
        contentControl9.SetValue(Grid.RowProperty, 0);
        Create178(contentControl9);
        grid4.AppendChild(contentControl9);
        Create179(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(DocumentViewer)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1895 of the XAML).</summary>
    /// <param name="contentControl9">The object to add to.</param>
    private static void Create178(FrameworkElementFactory contentControl9)
    {
        contentControl9.SetValue(Grid.ColumnProperty, 0);
        contentControl9.SetValue(UIElement.FocusableProperty, new TemplateBindingExtension(UIElement.FocusableProperty));
        contentControl9.SetValue(Control.TabIndexProperty, 0);
    }

    /// <summary>Adds more to an object of an earlier method (line 1896 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create179(FrameworkElementFactory grid4)
    {
        var scrollViewer10 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer10.SetValue(Grid.RowProperty, 1);
        scrollViewer10.SetValue(Grid.ColumnProperty, 0);
        scrollViewer10.SetValue(ScrollViewer.CanContentScrollProperty, true);
        scrollViewer10.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        scrollViewer10.SetValue(UIElement.FocusableProperty, new TemplateBindingExtension(UIElement.FocusableProperty));
        scrollViewer10.SetValue(Control.IsTabStopProperty, true);
        scrollViewer10.SetValue(Control.TabIndexProperty, 1);
        grid4.AppendChild(scrollViewer10);
        var dockPanel11 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel11.SetValue(Grid.RowProperty, 1);
        var frameworkElement12 = new FrameworkElementFactory(typeof(FrameworkElement));
        frameworkElement12.SetValue(DockPanel.DockProperty, Dock.Right);
        frameworkElement12.SetResourceReference(FrameworkElement.WidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        dockPanel11.AppendChild(frameworkElement12);
        var rectangle13 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle13.SetValue(UIElement.VisibilityProperty, Visibility.Visible);
        rectangle13.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        rectangle13.SetValue(FrameworkElement.HeightProperty, Double10);
        var gradientStop15 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#66000000"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop15);
        var gradientStop16 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextTransparent), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop16);
        var linearGradientBrush14 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf("0,0"), EndPoint = ThemeBuildSupport.PointOf("0,1") };
        linearGradientBrush14.GradientStops.Add(gradientStop15);
        linearGradientBrush14.GradientStops.Add(gradientStop16);
        ThemeBuildSupport.Freeze(linearGradientBrush14);
        rectangle13.SetValue(Shape.FillProperty, linearGradientBrush14);
        dockPanel11.AppendChild(rectangle13);
        grid4.AppendChild(dockPanel11);
        Create180(grid4);
    }

    /// <summary>Adds more to an object of an earlier method (line 1912 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create180(FrameworkElementFactory grid4)
    {
        var contentControl17 = new FrameworkElementFactory(typeof(ContentControl), "PART_FindToolBarHost");
        contentControl17.SetValue(Grid.RowProperty, Int2);
        contentControl17.SetValue(Grid.ColumnProperty, 0);
        contentControl17.SetValue(Control.TabIndexProperty, Int2);
        contentControl17.SetValue(UIElement.FocusableProperty, new TemplateBindingExtension(UIElement.FocusableProperty));
        grid4.AppendChild(contentControl17);
    }

    /// <summary>Creates top level resource 85 of the dictionary (line 1919 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create181()
    {
        var style1 = new Style(typeof(ContentControl));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(rowDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid3.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(rowDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid3.AppendChild(columnDefinition8);
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text5));
        grid3.AppendChild(columnDefinition9);
        var border10 = new FrameworkElementFactory(typeof(Border));
        border10.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextWhite));
        border10.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextBlack));
        border10.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border10.SetValue(Grid.RowSpanProperty, Int2);
        border10.SetValue(Grid.ColumnSpanProperty, Int2);
        var contentPresenter11 = new FrameworkElementFactory(typeof(ContentPresenter));
        border10.AppendChild(contentPresenter11);
        grid3.AppendChild(border10);
        Create182(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ContentControl)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1938 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create182(FrameworkElementFactory grid3)
    {
        var rectangle12 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle12.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextBlack));
        rectangle12.SetValue(UIElement.OpacityProperty, Double0_35);
        rectangle12.SetValue(Grid.ColumnProperty, Int2);
        rectangle12.SetValue(Grid.RowProperty, 1);
        grid3.AppendChild(rectangle12);
        var rectangle13 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle13.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextBlack));
        rectangle13.SetValue(UIElement.OpacityProperty, Double0_35);
        rectangle13.SetValue(Grid.ColumnProperty, 1);
        rectangle13.SetValue(Grid.ColumnSpanProperty, Int2);
        rectangle13.SetValue(Grid.RowProperty, Int2);
        grid3.AppendChild(rectangle13);
    }

    /// <summary>Creates top level resource 86 of the dictionary (line 1948 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static AnimationFactorToValueConverter Create183()
    {
        return new();
    }

    /// <summary>Adds more to an object of an earlier method (line 1968 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create187(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        var doubleAnimation11 = new DoubleAnimation { To = Double180, Duration = ThemeBuildSupport.DurationOf(Text000000167) };
        doubleAnimation11.SetValue(Storyboard.TargetNameProperty, TextChevronGrid);
        doubleAnimation11.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, RotateTransform.AngleProperty));
        var storyboard10 = new Storyboard();
        storyboard10.Children.Add(doubleAnimation11);
        var beginStoryboard9 = new BeginStoryboard { Storyboard = storyboard10 };
        trigger8.EnterActions.Add(beginStoryboard9);
        var doubleAnimation14 = new DoubleAnimation { To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text000000167) };
        doubleAnimation14.SetValue(Storyboard.TargetNameProperty, TextChevronGrid);
        doubleAnimation14.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, RotateTransform.AngleProperty));
        var storyboard13 = new Storyboard();
        storyboard13.Children.Add(doubleAnimation14);
        var beginStoryboard12 = new BeginStoryboard { Storyboard = storyboard13 };
        trigger8.ExitActions.Add(beginStoryboard12);
        controlTemplate1.Triggers.Add(trigger8);
    }

    /// <summary>Adds more to an object of an earlier method (line 2114 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create202(FrameworkElementFactory dockPanel3)
    {
        var grid6 = new FrameworkElementFactory(typeof(Grid), TextContentPresenterGrid);
        grid6.SetValue(DockPanel.DockProperty, Dock.Bottom);
        grid6.SetValue(UIElement.ClipToBoundsProperty, true);
        var border7 = new FrameworkElementFactory(typeof(Border), TextAnimationFactorBorder);
        border7.SetValue(FrameworkElement.WidthProperty, 0.0);
        border7.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grid6.AppendChild(border7);
        var border8 = new FrameworkElementFactory(typeof(Border), TextContentPresenterBorder);
        border8.SetResourceReference(Border.BackgroundProperty, "ExpanderContentBackground");
        border8.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border8.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1011));
        border8.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0044));
        border8.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        var contentPresenter9 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        contentPresenter9.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter9.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter9.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter9.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        border8.AppendChild(contentPresenter9);
        grid6.AppendChild(border8);
        dockPanel3.AppendChild(grid6);
    }

    /// <summary>Adds more to an object of an earlier method (line 2178 of the XAML).</summary>
    /// <param name="multiTrigger6">The object to add to.</param>
    private static void Create204(MultiTrigger multiTrigger6)
    {
        var discreteObjectKeyFrame17 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Visibility.Visible };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame17);
        var discreteObjectKeyFrame18 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text00022), Value = Visibility.Collapsed };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame18);
        var objectAnimationUsingKeyFrames16 = new ObjectAnimationUsingKeyFrames();
        objectAnimationUsingKeyFrames16.SetValue(Storyboard.TargetNameProperty, TextContentPresenterBorder);
        objectAnimationUsingKeyFrames16.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text02, UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames16.KeyFrames.Add(discreteObjectKeyFrame17);
        _ = objectAnimationUsingKeyFrames16.KeyFrames.Add(discreteObjectKeyFrame18);
        var discreteDoubleKeyFrame20 = new DiscreteDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = 0.0 };
        ThemeBuildSupport.Freeze(discreteDoubleKeyFrame20);
        var splineDoubleKeyFrame21 = new SplineDoubleKeyFrame
        {
            KeySpline = ThemeBuildSupport.KeySplineOf(Text10100010),
            KeyTime = ThemeBuildSupport.KeyTimeOf(Text000333),
            Value = 1.0
        };
        ThemeBuildSupport.Freeze(splineDoubleKeyFrame21);
        var doubleAnimationUsingKeyFrames19 = new DoubleAnimationUsingKeyFrames();
        doubleAnimationUsingKeyFrames19.SetValue(Storyboard.TargetNameProperty, TextAnimationFactorBorder);
        doubleAnimationUsingKeyFrames19.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(FrameworkElement.WidthProperty));
        _ = doubleAnimationUsingKeyFrames19.KeyFrames.Add(discreteDoubleKeyFrame20);
        _ = doubleAnimationUsingKeyFrames19.KeyFrames.Add(splineDoubleKeyFrame21);
        var storyboard15 = new Storyboard();
        storyboard15.Children.Add(objectAnimationUsingKeyFrames16);
        storyboard15.Children.Add(doubleAnimationUsingKeyFrames19);
        var beginStoryboard14 = new BeginStoryboard { Storyboard = storyboard15 };
        multiTrigger6.ExitActions.Add(beginStoryboard14);
    }

    /// <summary>Adds more to an object of an earlier method (line 2216 of the XAML).</summary>
    /// <param name="multiTrigger14">The object to add to.</param>
    private static void Create206(MultiTrigger multiTrigger14)
    {
        var discreteObjectKeyFrame25 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Visibility.Visible };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame25);
        var discreteObjectKeyFrame26 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text00022), Value = Visibility.Collapsed };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame26);
        var objectAnimationUsingKeyFrames24 = new ObjectAnimationUsingKeyFrames();
        objectAnimationUsingKeyFrames24.SetValue(Storyboard.TargetNameProperty, TextContentPresenterBorder);
        objectAnimationUsingKeyFrames24.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text02, UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames24.KeyFrames.Add(discreteObjectKeyFrame25);
        _ = objectAnimationUsingKeyFrames24.KeyFrames.Add(discreteObjectKeyFrame26);
        var discreteDoubleKeyFrame28 = new DiscreteDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = 0.0 };
        ThemeBuildSupport.Freeze(discreteDoubleKeyFrame28);
        var splineDoubleKeyFrame29 = new SplineDoubleKeyFrame
        {
            KeySpline = ThemeBuildSupport.KeySplineOf(Text10100010),
            KeyTime = ThemeBuildSupport.KeyTimeOf(Text000333),
            Value = 1.0
        };
        ThemeBuildSupport.Freeze(splineDoubleKeyFrame29);
        var doubleAnimationUsingKeyFrames27 = new DoubleAnimationUsingKeyFrames();
        doubleAnimationUsingKeyFrames27.SetValue(Storyboard.TargetNameProperty, TextAnimationFactorBorder);
        doubleAnimationUsingKeyFrames27.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(FrameworkElement.WidthProperty));
        _ = doubleAnimationUsingKeyFrames27.KeyFrames.Add(discreteDoubleKeyFrame28);
        _ = doubleAnimationUsingKeyFrames27.KeyFrames.Add(splineDoubleKeyFrame29);
        var storyboard23 = new Storyboard();
        storyboard23.Children.Add(objectAnimationUsingKeyFrames24);
        storyboard23.Children.Add(doubleAnimationUsingKeyFrames27);
        var beginStoryboard22 = new BeginStoryboard { Storyboard = storyboard23 };
        multiTrigger14.ExitActions.Add(beginStoryboard22);
    }

    /// <summary>Adds more to an object of an earlier method (line 2254 of the XAML).</summary>
    /// <param name="multiTrigger22">The object to add to.</param>
    private static void Create208(MultiTrigger multiTrigger22)
    {
        var discreteObjectKeyFrame33 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Visibility.Visible };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame33);
        var discreteObjectKeyFrame34 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text00022), Value = Visibility.Collapsed };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame34);
        var objectAnimationUsingKeyFrames32 = new ObjectAnimationUsingKeyFrames();
        objectAnimationUsingKeyFrames32.SetValue(Storyboard.TargetNameProperty, TextContentPresenterBorder);
        objectAnimationUsingKeyFrames32.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text02, UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames32.KeyFrames.Add(discreteObjectKeyFrame33);
        _ = objectAnimationUsingKeyFrames32.KeyFrames.Add(discreteObjectKeyFrame34);
        var discreteDoubleKeyFrame36 = new DiscreteDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = 0.0 };
        ThemeBuildSupport.Freeze(discreteDoubleKeyFrame36);
        var splineDoubleKeyFrame37 = new SplineDoubleKeyFrame
        {
            KeySpline = ThemeBuildSupport.KeySplineOf(Text10100010),
            KeyTime = ThemeBuildSupport.KeyTimeOf(Text000333),
            Value = 1.0
        };
        ThemeBuildSupport.Freeze(splineDoubleKeyFrame37);
        var doubleAnimationUsingKeyFrames35 = new DoubleAnimationUsingKeyFrames();
        doubleAnimationUsingKeyFrames35.SetValue(Storyboard.TargetNameProperty, TextAnimationFactorBorder);
        doubleAnimationUsingKeyFrames35.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(FrameworkElement.WidthProperty));
        _ = doubleAnimationUsingKeyFrames35.KeyFrames.Add(discreteDoubleKeyFrame36);
        _ = doubleAnimationUsingKeyFrames35.KeyFrames.Add(splineDoubleKeyFrame37);
        var storyboard31 = new Storyboard();
        storyboard31.Children.Add(objectAnimationUsingKeyFrames32);
        storyboard31.Children.Add(doubleAnimationUsingKeyFrames35);
        var beginStoryboard30 = new BeginStoryboard { Storyboard = storyboard31 };
        multiTrigger22.ExitActions.Add(beginStoryboard30);
    }

    /// <summary>Adds more to an object of an earlier method (line 2292 of the XAML).</summary>
    /// <param name="multiTrigger30">The object to add to.</param>
    private static void Create210(MultiTrigger multiTrigger30)
    {
        var discreteObjectKeyFrame41 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = Visibility.Visible };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame41);
        var discreteObjectKeyFrame42 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text00022), Value = Visibility.Collapsed };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame42);
        var objectAnimationUsingKeyFrames40 = new ObjectAnimationUsingKeyFrames();
        objectAnimationUsingKeyFrames40.SetValue(Storyboard.TargetNameProperty, TextContentPresenterBorder);
        objectAnimationUsingKeyFrames40.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text02, UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames40.KeyFrames.Add(discreteObjectKeyFrame41);
        _ = objectAnimationUsingKeyFrames40.KeyFrames.Add(discreteObjectKeyFrame42);
        var discreteDoubleKeyFrame44 = new DiscreteDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = 0.0 };
        ThemeBuildSupport.Freeze(discreteDoubleKeyFrame44);
        var splineDoubleKeyFrame45 = new SplineDoubleKeyFrame
        {
            KeySpline = ThemeBuildSupport.KeySplineOf(Text10100010),
            KeyTime = ThemeBuildSupport.KeyTimeOf(Text000333),
            Value = 1.0
        };
        ThemeBuildSupport.Freeze(splineDoubleKeyFrame45);
        var doubleAnimationUsingKeyFrames43 = new DoubleAnimationUsingKeyFrames();
        doubleAnimationUsingKeyFrames43.SetValue(Storyboard.TargetNameProperty, TextAnimationFactorBorder);
        doubleAnimationUsingKeyFrames43.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(FrameworkElement.WidthProperty));
        _ = doubleAnimationUsingKeyFrames43.KeyFrames.Add(discreteDoubleKeyFrame44);
        _ = doubleAnimationUsingKeyFrames43.KeyFrames.Add(splineDoubleKeyFrame45);
        var storyboard39 = new Storyboard();
        storyboard39.Children.Add(objectAnimationUsingKeyFrames40);
        storyboard39.Children.Add(doubleAnimationUsingKeyFrames43);
        var beginStoryboard38 = new BeginStoryboard { Storyboard = storyboard39 };
        multiTrigger30.ExitActions.Add(beginStoryboard38);
    }

    /// <summary>Creates top level resource 93 of the dictionary (line 2341 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static JournalEntryUnifiedViewConverter Create213()
    {
        return new();
    }

    /// <summary>Adds more to an object of an earlier method (line 2373 of the XAML).</summary>
    /// <param name="contentPresenter8">The object to add to.</param>
    private static void Create216(FrameworkElementFactory contentPresenter8)
    {
        contentPresenter8.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter8.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter8.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter8.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 2442 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create220(FrameworkElementFactory dockPanel3)
    {
        var contentPresenter9 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_FrameCP");
        contentPresenter9.SetValue(UIElement.ClipToBoundsProperty, true);
        dockPanel3.AppendChild(contentPresenter9);
    }

    /// <summary>Adds more to an object of an earlier method (line 2446 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create221(ControlTemplate controlTemplate1)
    {
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = Frame.CanGoForwardProperty, Value = false });
        multiTrigger9.Conditions.Add(new Condition { Property = Frame.CanGoBackProperty, Value = false });
        multiTrigger9.Setters.Add(new Setter(UIElement.IsEnabledProperty, false, TextNavMenu));
        controlTemplate1.Triggers.Add(multiTrigger9);
    }

    /// <summary>Adds more to an object of an earlier method (line 2512 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private static void Create225(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("GridsplitterBackgroundPressed"), TextRootGrid));
    }

    /// <summary>Adds more to an object of an earlier method (line 2514 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create226(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("GridsplitterBackgroundDisabled"), TextRootGrid));
        trigger7.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_45, TextPART_Thumb));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = FrameworkElement.CursorProperty, Value = Cursors.SizeNS };
        trigger8.Setters.Add(new Setter(FrameworkElement.WidthProperty, new DynamicResourceExtension(ResourceKeys.GridsplitterThumbHeight), TextPART_Thumb));
        trigger8.Setters.Add(new Setter(FrameworkElement.HeightProperty, new DynamicResourceExtension(ResourceKeys.GridsplitterThumbWidth), TextPART_Thumb));
        controlTemplate2.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 100 of the dictionary (line 2529 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create228()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(Canvas.RightProperty, DoubleMinus4));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double8));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, new Binding { Path = new("ActualHeight"), RelativeSource = RelativeSource.TemplatedParent }));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        var border3 = new FrameworkElementFactory(typeof(Border), TextRootGrid);
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextPART_Thumb);
        rectangle4.SetValue(FrameworkElement.WidthProperty, Double2);
        rectangle4.SetValue(FrameworkElement.HeightProperty, Double16);
        rectangle4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        rectangle4.SetResourceReference(Shape.FillProperty, "GridViewColumnHeaderGripperThumbFill");
        rectangle4.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle4.SetValue(Rectangle.RadiusYProperty, 1.0);
        border3.AppendChild(rectangle4);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2566 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create230(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger8.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("GridViewColumnHeaderBackgroundPointerOver"), TextHeaderBorder));
        trigger8.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("GridViewColumnHeaderBorderBrushPointerOver"), TextHeaderBorder));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("GridViewColumnHeaderBackgroundPressed"), TextHeaderBorder));
        trigger9.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("GridViewColumnHeaderBorderBrushPressed"), TextHeaderBorder));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = FrameworkElement.HeightProperty, Value = double.NaN };
        trigger10.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(ResourceKeys.GridViewColumnHeaderMinHeight)));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("GridViewColumnHeaderBackgroundDisabled"), TextHeaderBorder));
        trigger11.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("GridViewColumnHeaderBorderBrushDisabled"), TextHeaderBorder));
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("GridViewColumnHeaderForegroundDisabled")));
        controlTemplate2.Triggers.Add(trigger11);
    }

    /// <summary>Adds more to an object of an earlier method (line 2587 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create231(Style style1)
    {
        var trigger8 = new Trigger { Property = GridViewColumnHeader.RoleProperty, Value = GridViewColumnHeaderRole.Padding };
        trigger8.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf("0,2,0,2")));
        var border10 = new FrameworkElementFactory(typeof(Border));
        border10.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border10.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border10.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var controlTemplate9 = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = border10 };
        var trigger11 = new Trigger { Property = FrameworkElement.HeightProperty, Value = double.NaN };
        trigger11.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(ResourceKeys.GridViewColumnHeaderMinHeight)));
        controlTemplate9.Triggers.Add(trigger11);
        trigger8.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate9));
        style1.Triggers.Add(trigger8);
        var trigger12 = new Trigger { Property = GridViewColumnHeader.RoleProperty, Value = GridViewColumnHeaderRole.Floating };
        trigger12.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_6));
        var canvas14 = new FrameworkElementFactory(typeof(Canvas), "PART_FloatingHeaderCanvas");
        var controlTemplate13 = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = canvas14 };
        trigger12.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate13));
        style1.Triggers.Add(trigger12);
    }

    /// <summary>Creates top level resource 102 of the dictionary (line 2615 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create232()
    {
        return new(typeof(GridViewColumnHeader));
    }

    /// <summary>Adds more to an object of an earlier method (line 2635 of the XAML).</summary>
    /// <param name="dockPanel8">The object to add to.</param>
    private static void Create235(FrameworkElementFactory dockPanel8)
    {
        var scrollContentPresenter11 = new FrameworkElementFactory(typeof(ScrollContentPresenter), TextPART_ScrollContentPresenter);
        scrollContentPresenter11.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Local);
        scrollContentPresenter11.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        scrollContentPresenter11.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        scrollContentPresenter11.SetValue(ScrollContentPresenter.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        scrollContentPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel8.AppendChild(scrollContentPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 2637 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create236(FrameworkElementFactory grid3)
    {
        var scrollBar11 = new FrameworkElementFactory(typeof(ScrollBar), TextPART_HorizontalScrollBar);
        scrollBar11.SetValue(ScrollBar.OrientationProperty, Orientation.Horizontal);
        scrollBar11.SetValue(Grid.RowProperty, 1);
        scrollBar11.SetValue(RangeBase.MinimumProperty, 0.0);
        scrollBar11.SetValue(RangeBase.MaximumProperty, new TemplateBindingExtension(ScrollViewer.ScrollableWidthProperty));
        scrollBar11.SetValue(ScrollBar.ViewportSizeProperty, new TemplateBindingExtension(ScrollViewer.ViewportWidthProperty));
        scrollBar11.SetValue(RangeBase.ValueProperty, new TemplateBindingExtension(ScrollViewer.HorizontalOffsetProperty));
        scrollBar11.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedHorizontalScrollBarVisibilityProperty));
        scrollBar11.SetValue(FrameworkElement.CursorProperty, Cursors.Arrow);
        grid3.AppendChild(scrollBar11);
        var scrollBar12 = new FrameworkElementFactory(typeof(ScrollBar), TextPART_VerticalScrollBar);
        scrollBar12.SetValue(ScrollBar.OrientationProperty, Orientation.Vertical);
        scrollBar12.SetValue(Grid.ColumnProperty, 1);
        scrollBar12.SetValue(RangeBase.MinimumProperty, 0.0);
        scrollBar12.SetValue(RangeBase.MaximumProperty, new TemplateBindingExtension(ScrollViewer.ScrollableHeightProperty));
        scrollBar12.SetValue(ScrollBar.ViewportSizeProperty, new TemplateBindingExtension(ScrollViewer.ViewportHeightProperty));
        scrollBar12.SetValue(RangeBase.ValueProperty, new TemplateBindingExtension(ScrollViewer.VerticalOffsetProperty));
        scrollBar12.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty));
        scrollBar12.SetValue(FrameworkElement.CursorProperty, Cursors.Arrow);
        grid3.AppendChild(scrollBar12);
        var dockPanel13 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel13.SetValue(Grid.ColumnProperty, 1);
        dockPanel13.SetValue(Grid.RowProperty, 1);
        dockPanel13.SetBinding(Panel.BackgroundProperty, new Binding { Path = new(Control.BackgroundProperty), ElementName = TextPART_VerticalScrollBar });
        dockPanel13.SetValue(DockPanel.LastChildFillProperty, false);
        var rectangle14 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle14.SetValue(DockPanel.DockProperty, Dock.Left);
        rectangle14.SetValue(FrameworkElement.WidthProperty, 1.0);
        Create237(rectangle14);
        dockPanel13.AppendChild(rectangle14);
        Create238(dockPanel13);
        grid3.AppendChild(dockPanel13);
    }

    /// <summary>Adds more to an object of an earlier method (line 2640 of the XAML).</summary>
    /// <param name="rectangle14">The object to add to.</param>
    private static void Create237(FrameworkElementFactory rectangle14)
    {
        rectangle14.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        rectangle14.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 2641 of the XAML).</summary>
    /// <param name="dockPanel13">The object to add to.</param>
    private static void Create238(FrameworkElementFactory dockPanel13)
    {
        var rectangle15 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle15.SetValue(DockPanel.DockProperty, Dock.Top);
        rectangle15.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle15.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        rectangle15.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedHorizontalScrollBarVisibilityProperty));
        dockPanel13.AppendChild(rectangle15);
    }

    /// <summary>Creates top level resource 104 of the dictionary (line 2649 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create239()
    {
        var border2 = new FrameworkElementFactory(typeof(Border), TextRootBorder);
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer3 = new FrameworkElementFactory(typeof(ScrollViewer));
        scrollViewer3.SetResourceReference(FrameworkElement.StyleProperty, GridView.GridViewScrollViewerStyleKey);
        scrollViewer3.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var itemsPresenter4 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        scrollViewer3.AppendChild(itemsPresenter4);
        border2.AppendChild(scrollViewer3);
        return new(typeof(ListView)) { VisualTree = border2 };
    }

    /// <summary>Creates top level resource 105 of the dictionary (line 2664 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create240()
    {
        var style1 = new Style(typeof(GroupBox));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, new DynamicResourceExtension(ResourceKeys.GroupBoxBorderThickness)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("GroupBoxBackground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("GroupBoxBorderBrush")));
        style1.Setters.Add(new Setter(Control.PaddingProperty, new DynamicResourceExtension(ResourceKeys.GroupBoxPadding)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid4.AppendChild(rowDefinition6);
        var contentPresenter7 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter7.SetValue(Grid.RowProperty, 0);
        contentPresenter7.SetResourceReference(TextElement.FontSizeProperty, ResourceKeys.GroupBoxHeaderFontSize);
        contentPresenter7.SetResourceReference(FrameworkElement.MarginProperty, ResourceKeys.GroupBoxHeaderMargin);
        contentPresenter7.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter7.SetResourceReference(TextElement.ForegroundProperty, "GroupBoxHeaderForeground");
        contentPresenter7.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter7.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid4.AppendChild(contentPresenter7);
        var contentPresenter8 = new FrameworkElementFactory(typeof(ContentPresenter));
        Create241(contentPresenter8);
        grid4.AppendChild(contentPresenter8);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(GroupBox)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2680 of the XAML).</summary>
    /// <param name="contentPresenter8">The object to add to.</param>
    private static void Create241(FrameworkElementFactory contentPresenter8)
    {
        contentPresenter8.SetValue(Grid.RowProperty, 1);
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter8.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Creates top level resource 107 of the dictionary (line 2688 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create243()
    {
        var style1 = new Style(typeof(GroupItem));
        var stackPanel3 = new FrameworkElementFactory(typeof(StackPanel));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_Header);
        stackPanel3.AppendChild(contentPresenter4);
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,0,0,0"));
        stackPanel3.AppendChild(itemsPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(GroupItem)) { VisualTree = stackPanel3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 108 of the dictionary (line 2700 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create244()
    {
        var style1 = new Style(typeof(HeaderedContentControl));
        var stackPanel3 = new FrameworkElementFactory(typeof(StackPanel));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        stackPanel3.AppendChild(contentPresenter4);
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        stackPanel3.AppendChild(contentPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(HeaderedContentControl)) { VisualTree = stackPanel3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 109 of the dictionary (line 2712 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create245()
    {
        var style1 = new Style(typeof(Hyperlink));
        style1.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("HyperlinkForeground")));
        style1.Setters.Add(new Setter(Inline.TextDecorationsProperty, TextDecorations.Underline));
        var trigger2 = new Trigger { Property = ContentElement.IsMouseOverProperty, Value = true };
        trigger2.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("HyperlinkForegroundPointerOver")));
        trigger2.Setters.Add(new Setter(Inline.TextDecorationsProperty, new TextDecorationCollection()));
        style1.Triggers.Add(trigger2);
        var trigger3 = new Trigger { Property = ContentElement.IsEnabledProperty, Value = false };
        trigger3.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("HyperlinkForegroundDisabled")));
        style1.Triggers.Add(trigger3);
        return style1;
    }

    /// <summary>Creates top level resource 111 of the dictionary (line 2726 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create247()
    {
        var style1 = new Style(typeof(ItemsControl));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var itemsPresenter4 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(itemsPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ItemsControl)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 113 of the dictionary (line 2738 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create249()
    {
        var style1 = new Style(typeof(Label));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("0,0,0,4")));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("LabelForeground")));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        return style1;
    }

    /// <summary>Creates top level resource 115 of the dictionary (line 2745 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create251()
    {
        var style1 = new Style(typeof(ListBox));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ListBoxBackground")));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(VirtualizingPanel.IsVirtualizingProperty, true));
        style1.Setters.Add(new Setter(VirtualizingPanel.VirtualizationModeProperty, VirtualizationMode.Standard));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var virtualizingStackPanel3 = new FrameworkElementFactory(typeof(VirtualizingStackPanel));
        virtualizingStackPanel3.SetValue(VirtualizingStackPanel.IsVirtualizingProperty, new TemplateBindingExtension(VirtualizingPanel.IsVirtualizingProperty));
        virtualizingStackPanel3.SetValue(VirtualizingStackPanel.VirtualizationModeProperty, new TemplateBindingExtension(VirtualizingPanel.VirtualizationModeProperty));
        var itemsPanelTemplate2 = new ItemsPanelTemplate { VisualTree = virtualizingStackPanel3 };
        style1.Setters.Add(new Setter(ItemsControl.ItemsPanelProperty, itemsPanelTemplate2));
        var border5 = new FrameworkElementFactory(typeof(Border), "Bd");
        border5.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border5.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border5.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var scrollViewer6 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer6.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        scrollViewer6.SetValue(ScrollViewer.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        scrollViewer6.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.HorizontalScrollBarVisibilityProperty));
        scrollViewer6.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.VerticalScrollBarVisibilityProperty));
        var itemsPresenter7 = new FrameworkElementFactory(typeof(ItemsPresenter));
        Create252(itemsPresenter7);
        scrollViewer6.AppendChild(itemsPresenter7);
        border5.AppendChild(scrollViewer6);
        var controlTemplate4 = new ControlTemplate(typeof(ListBox)) { VisualTree = border5 };
        Create253(controlTemplate4);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate4));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2770 of the XAML).</summary>
    /// <param name="itemsPresenter7">The object to add to.</param>
    private static void Create252(FrameworkElementFactory itemsPresenter7)
    {
        itemsPresenter7.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 2774 of the XAML).</summary>
    /// <param name="controlTemplate4">The object to add to.</param>
    private static void Create253(ControlTemplate controlTemplate4)
    {
        var trigger8 = new Trigger { Property = ItemsControl.IsGroupingProperty, Value = true };
        trigger8.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate4.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 117 of the dictionary (line 2785 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create255()
    {
        var style1 = new Style(typeof(ListBoxItem));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("ListBoxItemForeground")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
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
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultCollectionFocusVisualStyle)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, new DynamicResourceExtension(ResourceKeys.ListBoxItemMargin)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, new DynamicResourceExtension(ResourceKeys.ListBoxItemPadding)));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        Create256(border3);
        var controlTemplate2 = new ControlTemplate(typeof(ListBoxItem)) { VisualTree = border3 };
        Create257(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2801 of the XAML).</summary>
    /// <param name="border3">The object to add to.</param>
    private static void Create256(FrameworkElementFactory border3)
    {
        border3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(contentPresenter4);
    }

    /// <summary>Adds more to an object of an earlier method (line 2805 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create257(ControlTemplate controlTemplate2)
    {
        var trigger4 = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true };
        trigger4.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ListBoxItemSelectedBackgroundThemeBrush"), TextBorder));
        trigger4.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("ListBoxItemSelectedForegroundThemeBrush")));
        controlTemplate2.Triggers.Add(trigger4);
        var multiTrigger5 = new MultiTrigger();
        multiTrigger5.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = false });
        multiTrigger5.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger5.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ListBoxItemUnselectedBackgroundPointerOverThemeBrush"), TextBorder));
        controlTemplate2.Triggers.Add(multiTrigger5);
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger6.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ListBoxItemSelectedBackgroundPointerOverThemeBrush"), TextBorder));
        controlTemplate2.Triggers.Add(multiTrigger6);
    }

    /// <summary>Creates top level resource 119 of the dictionary (line 2829 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ViewIsGridViewConverter Create259()
    {
        return new();
    }

    /// <summary>Creates top level resource 120 of the dictionary (line 2830 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create260()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer4.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        scrollViewer4.SetValue(ScrollViewer.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        scrollViewer4.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.HorizontalScrollBarVisibilityProperty));
        scrollViewer4.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.VerticalScrollBarVisibilityProperty));
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        scrollViewer4.AppendChild(itemsPresenter5);
        grid3.AppendChild(scrollViewer4);
        var rectangle6 = new FrameworkElementFactory(typeof(Rectangle), TextPART_DisabledVisual);
        rectangle6.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle6.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle6.SetValue(Rectangle.RadiusYProperty, Double2);
        rectangle6.SetValue(Shape.StretchProperty, Stretch.Fill);
        rectangle6.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        rectangle6.SetValue(Shape.StrokeThicknessProperty, 0.0);
        rectangle6.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        rectangle6.SetValue(Shape.FillProperty, ThemeBuildSupport.Fresh(Create50));
        grid3.AppendChild(rectangle6);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(ListView)) { VisualTree = border2 };
        var trigger7 = new Trigger { Property = ItemsControl.IsGroupingProperty, Value = true };
        trigger7.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate1.Triggers.Add(trigger7);
        Create262(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2847 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create262(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_DisabledVisual));
        controlTemplate1.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 121 of the dictionary (line 2852 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create263()
    {
        var style1 = new Style(typeof(ListView));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ListViewBackground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("ListViewBorderBrush")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(VirtualizingPanel.IsVirtualizingProperty, true));
        style1.Setters.Add(new Setter(VirtualizingPanel.VirtualizationModeProperty, VirtualizationMode.Standard));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var virtualizingStackPanel3 = new FrameworkElementFactory(typeof(VirtualizingStackPanel));
        virtualizingStackPanel3.SetValue(VirtualizingStackPanel.IsVirtualizingProperty, new TemplateBindingExtension(VirtualizingPanel.IsVirtualizingProperty));
        virtualizingStackPanel3.SetValue(VirtualizingStackPanel.VirtualizationModeProperty, new TemplateBindingExtension(VirtualizingPanel.VirtualizationModeProperty));
        var itemsPanelTemplate2 = new ItemsPanelTemplate { VisualTree = virtualizingStackPanel3 };
        style1.Setters.Add(new Setter(ItemsControl.ItemsPanelProperty, itemsPanelTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2913 of the XAML).</summary>
    /// <param name="rectangle6">The object to add to.</param>
    private static void Create268(FrameworkElementFactory rectangle6)
    {
        rectangle6.SetValue(FrameworkElement.HeightProperty, Double16);
        rectangle6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        rectangle6.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        rectangle6.SetResourceReference(Shape.FillProperty, "ListViewItemPillFillBrush");
        rectangle6.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle6.SetValue(Rectangle.RadiusYProperty, Double2);
        rectangle6.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
    }

    /// <summary>Adds more to an object of an earlier method (line 2917 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create269(ControlTemplate controlTemplate2)
    {
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = UIElement.IsEnabledProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger7.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.ListViewItemBackgroundPointerOver), TextBorder));
        controlTemplate2.Triggers.Add(multiTrigger7);
        var trigger8 = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true };
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextActiveRectangle));
        trigger8.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.ListViewItemBackgroundPointerOver), TextBorder));
        controlTemplate2.Triggers.Add(trigger8);
    }

    /// <summary>Adds more to an object of an earlier method (line 2947 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create271(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.ListViewItemBackgroundPointerOver), TextRootBorder));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true };
        trigger8.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.ListViewItemBackgroundPointerOver), TextRootBorder));
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextActiveRectangle));
        controlTemplate2.Triggers.Add(trigger8);
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger9.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ListViewItemBackgroundSelectedPointerOver"), TextRootBorder));
        controlTemplate2.Triggers.Add(multiTrigger9);
        var trigger10 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger10.Setters.Add(new Setter(UIElement.OpacityProperty, new DynamicResourceExtension("ListViewItemDisabledThemeOpacity"), TextRootBorder));
        controlTemplate2.Triggers.Add(trigger10);
    }
}
