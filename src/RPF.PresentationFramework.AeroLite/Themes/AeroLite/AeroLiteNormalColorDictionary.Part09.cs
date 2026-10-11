// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.AeroLite/Themes/AeroLite.NormalColor.xaml.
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
using System.Windows.Navigation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 9 of the theme dictionary themes/aerolite.normalcolor: static methods that create its resources.</summary>
internal sealed partial class AeroLiteNormalColorDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 5619 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private static void Create380(FrameworkElementFactory grid13)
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

    /// <summary>Creates top level resource 207 of the dictionary (line 5812 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create385()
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

    /// <summary>Adds more to an object of an earlier method (line 5859 of the XAML).</summary>
    /// <param name="button10">The object to add to.</param>
    private static void Create388(FrameworkElementFactory button10)
    {
        button10.SetValue(DockPanel.DockProperty, Dock.Left);
        button10.SetValue(FrameworkElement.WidthProperty, Double40);
        button10.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(NavigationWindow.CanGoForwardProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 5865 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create389(FrameworkElementFactory dockPanel3)
    {
        var border11 = new FrameworkElementFactory(typeof(Border));
        var adornerDecorator12 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter13 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_NavWinCP);
        contentPresenter13.SetValue(UIElement.ClipToBoundsProperty, true);
        adornerDecorator12.AppendChild(contentPresenter13);
        border11.AppendChild(adornerDecorator12);
        dockPanel3.AppendChild(border11);
    }

    /// <summary>Creates top level resource 217 of the dictionary (line 5898 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create397()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFBCDDEE") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 218 of the dictionary (line 5899 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create398()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF245A83") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 221 of the dictionary (line 5902 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create401()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF838383") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6021 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private static void Create414(FrameworkElementFactory path8)
    {
        path8.SetValue(Shape.FillProperty, new TemplateBindingExtension(TextElement.ForegroundProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 6022 of the XAML).</summary>
    /// <param name="grid7">The object to add to.</param>
    private static void Create415(FrameworkElementFactory grid7)
    {
        var rectangle9 = new FrameworkElementFactory(typeof(Rectangle), TextIndeterminateMark);
        rectangle9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        rectangle9.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle9.SetValue(Shape.FillProperty, new TemplateBindingExtension(TextElement.ForegroundProperty));
        grid7.AppendChild(rectangle9);
    }

    /// <summary>Adds more to an object of an earlier method (line 6025 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create416(FrameworkElementFactory grid3)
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

    /// <summary>Creates top level resource 232 of the dictionary (line 6064 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create418()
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

    /// <summary>Creates top level resource 233 of the dictionary (line 6078 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create419()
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
        Create420(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6095 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create420(Style style1)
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

    /// <summary>Adds more to an object of an earlier method (line 6214 of the XAML).</summary>
    /// <param name="canvas10">The object to add to.</param>
    private static void Create432(FrameworkElementFactory canvas10)
    {
        canvas10.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas10.SetValue(FrameworkElement.WidthProperty, 0.0);
        var rectangle11 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle11.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextDropDownBorder });
        rectangle11.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextDropDownBorder });
        rectangle11.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextDropDownBorder });
        canvas10.AppendChild(rectangle11);
    }

    /// <summary>Adds more to an object of an earlier method (line 6224 of the XAML).</summary>
    /// <param name="grid9">The object to add to.</param>
    private static void Create433(FrameworkElementFactory grid9)
    {
        var itemsPresenter11 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter11.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        itemsPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid9.AppendChild(itemsPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 6249 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create435(ControlTemplate controlTemplate1)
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

    /// <summary>Adds more to an object of an earlier method (line 6299 of the XAML).</summary>
    /// <param name="canvas10">The object to add to.</param>
    private static void Create437(FrameworkElementFactory canvas10)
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

    /// <summary>Adds more to an object of an earlier method (line 6334 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create440(ControlTemplate controlTemplate1)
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

    /// <summary>Adds more to an object of an earlier method (line 6442 of the XAML).</summary>
    /// <param name="rectangle7">The object to add to.</param>
    private static void Create446(FrameworkElementFactory rectangle7)
    {
        rectangle7.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextBorder });
        rectangle7.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextBorder });
        rectangle7.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextBorder });
    }

    /// <summary>Adds more to an object of an earlier method (line 6448 of the XAML).</summary>
    /// <param name="grid5">The object to add to.</param>
    private static void Create447(FrameworkElementFactory grid5)
    {
        var rectangle8 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle8.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle8.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text29202));
        rectangle8.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkBrushKey);
        grid5.AppendChild(rectangle8);
        var itemsPresenter9 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter9.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        itemsPresenter9.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter9.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid5.AppendChild(itemsPresenter9);
    }

    /// <summary>Adds more to an object of an earlier method (line 6460 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create448(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextContextMenuScrollViewer };
        trigger8.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextContextMenuScrollViewer }, TextOpaqueRect));
        trigger8.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextContextMenuScrollViewer }, TextOpaqueRect));
        controlTemplate2.Triggers.Add(trigger8);
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 6513 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create452()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualTransition3 = new VisualTransition { To = TextMouseOver, GeneratedDuration = ThemeBuildSupport.DurationOf(Text0001) };
        var visualTransition4 = new VisualTransition { To = TextPressed, GeneratedDuration = ThemeBuildSupport.DurationOf(Text0001) };
        var visualState5 = new VisualState { Name = TextNormal };
        var colorAnimation8 = new ColorAnimation { Duration = ThemeBuildSupport.DurationOf(Text0), To = ThemeBuildSupport.ColorOf("#FFBEE6FD") };
        colorAnimation8.SetValue(Storyboard.TargetNameProperty, TextBackground);
        colorAnimation8.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Border.BackgroundProperty, SolidColorBrush.ColorProperty));
        var storyboard7 = new Storyboard();
        storyboard7.Children.Add(colorAnimation8);
        var visualState6 = new VisualState { Name = TextMouseOver };
        visualState6.Storyboard = storyboard7;
        var colorAnimation11 = new ColorAnimation { Duration = ThemeBuildSupport.DurationOf(Text0), To = ThemeBuildSupport.ColorOf("#FFC4E5F6") };
        colorAnimation11.SetValue(Storyboard.TargetNameProperty, TextBackground);
        colorAnimation11.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Border.BackgroundProperty, SolidColorBrush.ColorProperty));
        var splineDoubleKeyFrame13 = new SplineDoubleKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0), Value = 1.0 };
        ThemeBuildSupport.Freeze(splineDoubleKeyFrame13);
        var doubleAnimationUsingKeyFrames12 = new DoubleAnimationUsingKeyFrames
        {
            BeginTime = ThemeBuildSupport.TimeSpanOf(Text0),
            Duration = ThemeBuildSupport.DurationOf("00:00:00.001")
        };
        doubleAnimationUsingKeyFrames12.SetValue(Storyboard.TargetNameProperty, "Highlight");
        doubleAnimationUsingKeyFrames12.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text02, UIElement.OpacityProperty));
        _ = doubleAnimationUsingKeyFrames12.KeyFrames.Add(splineDoubleKeyFrame13);
        var storyboard10 = new Storyboard();
        storyboard10.Children.Add(colorAnimation11);
        storyboard10.Children.Add(doubleAnimationUsingKeyFrames12);
        var visualState9 = new VisualState { Name = TextPressed };
        visualState9.Storyboard = storyboard10;
        var visualState14 = new VisualState { Name = TextDisabled };
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.Transitions.Add(visualTransition3);
        _ = visualStateGroup1.Transitions.Add(visualTransition4);
        _ = visualStateGroup1.States.Add(visualState5);
        _ = visualStateGroup1.States.Add(visualState6);
        _ = visualStateGroup1.States.Add(visualState9);
        _ = visualStateGroup1.States.Add(visualState14);
        return [visualStateGroup1];
    }

    /// <summary>Adds more to an object of an earlier method (line 6549 of the XAML).</summary>
    /// <param name="rowDefinition10">The object to add to.</param>
    private static void Create453(FrameworkElementFactory rowDefinition10)
    {
        rowDefinition10.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text192));
    }

    /// <summary>Adds more to an object of an earlier method (line 6550 of the XAML).</summary>
    /// <param name="rowDefinition11">The object to add to.</param>
    private static void Create454(FrameworkElementFactory rowDefinition11)
    {
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text192));
    }

    /// <summary>Adds more to an object of an earlier method (line 6555 of the XAML).</summary>
    /// <param name="path15">The object to add to.</param>
    private static void Create457(FrameworkElementFactory path15)
    {
        path15.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("4,3,4,3"));
        path15.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path15.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text0505));
        path15.SetValue(Grid.ColumnProperty, 0);
        path15.SetValue(Grid.RowProperty, 1);
        path15.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#FF2F2F2F"));
        path15.SetValue(Shape.StretchProperty, Stretch.Fill);
        path15.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM1142675884305077L1174902384));
        path15.SetValue(Grid.ColumnSpanProperty, Int4);
        path15.SetValue(Grid.RowSpanProperty, Int3);
    }

    /// <summary>Adds more to an object of an earlier method (line 6556 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create458(FrameworkElementFactory grid3)
    {
        var ellipse16 = new FrameworkElementFactory(typeof(Ellipse));
        ellipse16.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        ellipse16.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        ellipse16.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFFFFFFFF));
        ellipse16.SetValue(Shape.StrokeThicknessProperty, 0.0);
        ellipse16.SetValue(Grid.ColumnSpanProperty, Int4);
        ellipse16.SetValue(FrameworkElement.WidthProperty, Double3);
        ellipse16.SetValue(FrameworkElement.HeightProperty, Double3);
        grid3.AppendChild(ellipse16);
        var border17 = new FrameworkElementFactory(typeof(Border), "DisabledVisual");
        border17.SetValue(Grid.ColumnSpanProperty, Int4);
        border17.SetValue(Grid.RowProperty, 0);
        border17.SetValue(Grid.RowSpanProperty, Int4);
        border17.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border17.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf("#B2FFFFFF"));
        border17.SetValue(UIElement.OpacityProperty, 0.0);
        grid3.AppendChild(border17);
    }

    /// <summary>Adds more to an object of an earlier method (line 6567 of the XAML).</summary>
    /// <param name="button7">The object to add to.</param>
    private static void Create459(FrameworkElementFactory button7)
    {
        button7.SetValue(Control.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        button7.SetValue(FrameworkElement.WidthProperty, Double20);
        button7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3030));
        button7.SetValue(UIElement.FocusableProperty, false);
        button7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        button7.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
    }

    /// <summary>Adds more to an object of an earlier method (line 6575 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create460(FrameworkElementFactory grid4)
    {
        var datePickerTextBox8 = new FrameworkElementFactory(typeof(DatePickerTextBox), TextPART_TextBox);
        datePickerTextBox8.SetValue(Grid.RowProperty, 0);
        datePickerTextBox8.SetValue(Grid.ColumnProperty, 0);
        datePickerTextBox8.SetValue(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch);
        datePickerTextBox8.SetValue(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch);
        datePickerTextBox8.SetValue(UIElement.FocusableProperty, new TemplateBindingExtension(UIElement.FocusableProperty));
        grid4.AppendChild(datePickerTextBox8);
        var grid9 = new FrameworkElementFactory(typeof(Grid), TextPART_DisabledVisual);
        grid9.SetValue(UIElement.OpacityProperty, 0.0);
        grid9.SetValue(UIElement.IsHitTestVisibleProperty, false);
        grid9.SetValue(Grid.RowProperty, 0);
        grid9.SetValue(Grid.ColumnProperty, 0);
        grid9.SetValue(Grid.ColumnSpanProperty, Int2);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid9.AppendChild(columnDefinition10);
        var columnDefinition11 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition11.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid9.AppendChild(columnDefinition11);
        var rectangle12 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle12.SetValue(Grid.RowProperty, 0);
        rectangle12.SetValue(Grid.ColumnProperty, 0);
        rectangle12.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle12.SetValue(Rectangle.RadiusYProperty, 1.0);
        rectangle12.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextA5FFFFFF));
        grid9.AppendChild(rectangle12);
        var rectangle13 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle13.SetValue(Grid.RowProperty, 0);
        Create461(rectangle13);
        grid9.AppendChild(rectangle13);
        Create462(grid9);
        grid4.AppendChild(grid9);
    }

    /// <summary>Adds more to an object of an earlier method (line 6590 of the XAML).</summary>
    /// <param name="rectangle13">The object to add to.</param>
    private static void Create461(FrameworkElementFactory rectangle13)
    {
        rectangle13.SetValue(Grid.ColumnProperty, 1);
        rectangle13.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle13.SetValue(Rectangle.RadiusYProperty, 1.0);
        rectangle13.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextA5FFFFFF));
        rectangle13.SetValue(FrameworkElement.HeightProperty, Double18);
        rectangle13.SetValue(FrameworkElement.WidthProperty, Double19);
        rectangle13.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3030));
    }

    /// <summary>Adds more to an object of an earlier method (line 6591 of the XAML).</summary>
    /// <param name="grid9">The object to add to.</param>
    private static void Create462(FrameworkElementFactory grid9)
    {
        var popup14 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup14.SetBinding(Popup.PlacementTargetProperty, new Binding { ElementName = TextPART_TextBox });
        popup14.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup14.SetValue(Popup.StaysOpenProperty, false);
        popup14.SetValue(Popup.AllowsTransparencyProperty, true);
        grid9.AppendChild(popup14);
    }

    /// <summary>Adds more to an object of an earlier method (line 6601 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create463(ControlTemplate controlTemplate2)
    {
        var dataTrigger8 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = false };
        dataTrigger8.Setters.Add(
            new Setter(Control.ForegroundProperty, new Binding { Path = new(Control.ForegroundProperty), RelativeSource = RelativeSource.TemplatedParent }, TextPART_TextBox));
        controlTemplate2.Triggers.Add(dataTrigger8);
    }

    /// <summary>Creates top level resource 249 of the dictionary (line 6611 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create464()
    {
        var style1 = new Style(typeof(DatePickerTextBox));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.NameProperty,
                new Binding
                {
                    Path = new(Text02, AutomationProperties.NameProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DatePicker) },
                    Mode = BindingMode.OneWay
                }));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.LabeledByProperty,
                new Binding
                {
                    Path = new(Text02, AutomationProperties.LabeledByProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DatePicker) },
                    Mode = BindingMode.OneWay
                }));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.HelpTextProperty,
                new Binding
                {
                    Path = new(Text02, AutomationProperties.HelpTextProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DatePicker) },
                    Mode = BindingMode.OneWay
                }));
        Create465(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6628 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create465(Style style1)
    {
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create466));
        var border4 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border4.SetValue(UIElement.OpacityProperty, 1.0);
        var grid5 = new FrameworkElementFactory(typeof(Grid), "WatermarkContent");
        grid5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        grid5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        var border6 = new FrameworkElementFactory(typeof(Border), TextContentElement);
        border6.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border6.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.Fresh(Create468));
        grid5.AppendChild(border6);
        var border7 = new FrameworkElementFactory(typeof(Border), "watermark_decorator");
        border7.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border7.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.Fresh(Create468));
        var contentControl8 = new FrameworkElementFactory(typeof(ContentControl), "PART_Watermark");
        contentControl8.SetValue(UIElement.OpacityProperty, 0.0);
        contentControl8.SetValue(UIElement.FocusableProperty, false);
        contentControl8.SetValue(UIElement.IsHitTestVisibleProperty, false);
        contentControl8.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2));
        border7.AppendChild(contentControl8);
        grid5.AppendChild(border7);
        Create470(grid5);
        border4.AppendChild(grid5);
        grid3.AppendChild(border4);
        var controlTemplate2 = new ControlTemplate(typeof(DatePickerTextBox)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 6639 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create466()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualTransition3 = new VisualTransition { To = TextMouseOver, GeneratedDuration = ThemeBuildSupport.DurationOf(Text0001) };
        var visualState4 = new VisualState { Name = TextNormal };
        var colorAnimation7 = new ColorAnimation { To = ThemeBuildSupport.ColorOf("#FF99C1E2"), Duration = ThemeBuildSupport.DurationOf(Text0) };
        colorAnimation7.SetValue(Storyboard.TargetNameProperty, TextContentElement);
        colorAnimation7.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Border.BorderBrushProperty, SolidColorBrush.ColorProperty));
        var colorAnimation8 = new ColorAnimation { To = ThemeBuildSupport.ColorOf("#FF99C1E2"), Duration = ThemeBuildSupport.DurationOf(Text0) };
        colorAnimation8.SetValue(Storyboard.TargetNameProperty, "watermark_decorator");
        colorAnimation8.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Border.BorderBrushProperty, SolidColorBrush.ColorProperty));
        var storyboard6 = new Storyboard();
        storyboard6.Children.Add(colorAnimation7);
        storyboard6.Children.Add(colorAnimation8);
        var visualState5 = new VisualState { Name = TextMouseOver };
        visualState5.Storyboard = storyboard6;
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.Transitions.Add(visualTransition3);
        _ = visualStateGroup1.States.Add(visualState4);
        _ = visualStateGroup1.States.Add(visualState5);
        var visualTransition10 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualState11 = new VisualState { Name = "Unwatermarked" };
        var doubleAnimation14 = new DoubleAnimation { To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation14.SetValue(Storyboard.TargetNameProperty, TextContentElement);
        doubleAnimation14.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var doubleAnimation15 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation15.SetValue(Storyboard.TargetNameProperty, "PART_Watermark");
        doubleAnimation15.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard13 = new Storyboard();
        storyboard13.Children.Add(doubleAnimation14);
        storyboard13.Children.Add(doubleAnimation15);
        var visualState12 = new VisualState { Name = "Watermarked" };
        visualState12.Storyboard = storyboard13;
        var visualStateGroup9 = new VisualStateGroup { Name = "WatermarkStates" };
        _ = visualStateGroup9.Transitions.Add(visualTransition10);
        _ = visualStateGroup9.States.Add(visualState11);
        _ = visualStateGroup9.States.Add(visualState12);
        var visualStateGroup16 = Create467();
        return [visualStateGroup1, visualStateGroup9, visualStateGroup16];
    }

    /// <summary>Creates a part of a larger object (line 6665 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create467()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualState3 = new VisualState { Name = "Unfocused" };
        var doubleAnimation6 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, "FocusVisual");
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        var visualState4 = new VisualState { Name = "Focused" };
        visualState4.Storyboard = storyboard5;
        var visualStateGroup1 = new VisualStateGroup { Name = "FocusStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        return visualStateGroup1;
    }

    /// <summary>Creates a value of a template that an animation changes (line 6690 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create468()
    {
        return new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextFFFFFFFF) };
    }

    /// <summary>Adds more to an object of an earlier method (line 6704 of the XAML).</summary>
    /// <param name="grid5">The object to add to.</param>
    private static void Create470(FrameworkElementFactory grid5)
    {
        var scrollViewer9 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        scrollViewer9.SetValue(Control.HorizontalContentAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        scrollViewer9.SetValue(Control.VerticalContentAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        grid5.AppendChild(scrollViewer9);
        var border10 = new FrameworkElementFactory(typeof(Border), "FocusVisual");
        border10.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextFF45D6FA));
        border10.SetValue(UIElement.OpacityProperty, 0.0);
        border10.SetValue(UIElement.IsHitTestVisibleProperty, false);
        grid5.AppendChild(border10);
    }

    /// <summary>Adds more to an object of an earlier method (line 6794 of the XAML).</summary>
    /// <param name="path10">The object to add to.</param>
    private static void Create474(FrameworkElementFactory path10)
    {
        var scaleTransform17 = new ScaleTransform { ScaleX = Double0_667, ScaleY = Double0_667 };
        ThemeBuildSupport.Freeze(scaleTransform17);
        path10.SetValue(FrameworkElement.LayoutTransformProperty, scaleTransform17);
    }

    /// <summary>Adds more to an object of an earlier method (line 6816 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create476(FrameworkElementFactory dockPanel3)
    {
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_FrameCP");
        dockPanel3.AppendChild(contentPresenter10);
    }

    /// <summary>Adds more to an object of an earlier method (line 6820 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create477(ControlTemplate controlTemplate1)
    {
        var multiTrigger10 = new MultiTrigger();
        multiTrigger10.Conditions.Add(new Condition { Property = Frame.CanGoForwardProperty, Value = false });
        multiTrigger10.Conditions.Add(new Condition { Property = Frame.CanGoBackProperty, Value = false });
        multiTrigger10.Setters.Add(new Setter(UIElement.IsEnabledProperty, false, TextNavMenu));
        controlTemplate1.Triggers.Add(multiTrigger10);
    }

    /// <summary>Adds more to an object of an earlier method (line 6890 of the XAML).</summary>
    /// <param name="ellipse8">The object to add to.</param>
    private static void Create480(FrameworkElementFactory ellipse8)
    {
        ellipse8.SetValue(FrameworkElement.MinHeightProperty, Double6);
        ellipse8.SetValue(Shape.FillProperty, new TemplateBindingExtension(TextElement.ForegroundProperty));
    }

    /// <summary>Creates top level resource 253 of the dictionary (line 6932 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create483()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#99CCFF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 254 of the dictionary (line 6934 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create484()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#F7F7F7") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 255 of the dictionary (line 6936 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create485()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#B5B2B5") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 256 of the dictionary (line 6938 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create486()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#C6C7C6") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 257 of the dictionary (line 6940 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create487()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#BEE6FD") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 258 of the dictionary (line 6942 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create488()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#3C7FB1") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 259 of the dictionary (line 6944 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create489()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#C4E5F6") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 261 of the dictionary (line 6948 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create491()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#2C628B") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 262 of the dictionary (line 6950 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create492()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#808080") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 263 of the dictionary (line 6952 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create493()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FDFDFD") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 264 of the dictionary (line 6954 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create494()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#E6F0FA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 265 of the dictionary (line 6956 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create495()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFFBFF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 269 of the dictionary (line 6964 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create499()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#C6C3C6") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 270 of the dictionary (line 6966 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create500()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#DDDDDD") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 272 of the dictionary (line 6973 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create502()
    {
        return ThemeBuildSupport.GeometryOf("M 0,2.5 L 2.5,5 L 7,0.5");
    }

    /// <summary>Creates top level resource 273 of the dictionary (line 6975 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create503()
    {
        var style1 = new Style(typeof(Border));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0000)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,11,0")));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("3,3,3,3")));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7312 of the XAML).</summary>
    /// <param name="border7">The object to add to.</param>
    private static void Create516(FrameworkElementFactory border7)
    {
        border7.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 7366 of the XAML).</summary>
    /// <param name="itemsPresenter15">The object to add to.</param>
    private static void Create520(FrameworkElementFactory itemsPresenter15)
    {
        itemsPresenter15.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
    }

    /// <summary>Adds more to an object of an earlier method (line 7441 of the XAML).</summary>
    /// <param name="trigger13">The object to add to.</param>
    private static void Create522(Trigger trigger13)
    {
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger13.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true, TextShdw));
        trigger13.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
    }

    /// <summary>Adds more to an object of an earlier method (line 7451 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create523(ControlTemplate controlTemplate2)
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

    /// <summary>Adds more to an object of an earlier method (line 7693 of the XAML).</summary>
    /// <param name="textBlock13">The object to add to.</param>
    private static void Create531(FrameworkElementFactory textBlock13)
    {
        textBlock13.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
    }

    /// <summary>Adds more to an object of an earlier method (line 7769 of the XAML).</summary>
    /// <param name="contentPresenter10">The object to add to.</param>
    private static void Create534(FrameworkElementFactory contentPresenter10)
    {
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 7797 of the XAML).</summary>
    /// <param name="columnDefinition18">The object to add to.</param>
    private static void Create536(FrameworkElementFactory columnDefinition18)
    {
        columnDefinition18.SetValue(ColumnDefinition.MinWidthProperty, Double24);
        columnDefinition18.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition18.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
    }

    /// <summary>Adds more to an object of an earlier method (line 7888 of the XAML).</summary>
    /// <param name="trigger18">The object to add to.</param>
    private static void Create540(Trigger trigger18)
    {
        trigger18.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
    }

    /// <summary>Adds more to an object of an earlier method (line 7927 of the XAML).</summary>
    /// <param name="contentPresenter17">The object to add to.</param>
    private static void Create542(FrameworkElementFactory contentPresenter17)
    {
        contentPresenter17.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 8017 of the XAML).</summary>
    /// <param name="contentPresenter29">The object to add to.</param>
    private static void Create546(FrameworkElementFactory contentPresenter29)
    {
        contentPresenter29.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 8044 of the XAML).</summary>
    /// <param name="columnDefinition36">The object to add to.</param>
    private static void Create548(FrameworkElementFactory columnDefinition36)
    {
        columnDefinition36.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
    }

    /// <summary>Adds more to an object of an earlier method (line 8047 of the XAML).</summary>
    /// <param name="columnDefinition37">The object to add to.</param>
    private static void Create549(FrameworkElementFactory columnDefinition37)
    {
        columnDefinition37.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
    }

    /// <summary>Adds more to an object of an earlier method (line 8179 of the XAML).</summary>
    /// <param name="trigger9">The object to add to.</param>
    private static void Create553(Trigger trigger9)
    {
        trigger9.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.SizeAll));
    }

    /// <summary>Adds more to an object of an earlier method (line 8219 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private static void Create555(FrameworkElementFactory path8)
    {
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0.5 4 L 6.5 4 L 3.5 7 Z"));
    }

    /// <summary>Adds more to an object of an earlier method (line 8221 of the XAML).</summary>
    /// <param name="canvas5">The object to add to.</param>
    private static void Create556(FrameworkElementFactory canvas5)
    {
        var path9 = new FrameworkElementFactory(typeof(ShapePath));
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M -0.5 3 L 5.5 3 L 2.5 6 Z"));
        canvas5.AppendChild(path9);
    }

    /// <summary>Adds more to an object of an earlier method (line 8280 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private static void Create559(FrameworkElementFactory path8)
    {
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 3.5 0.5 L 7 3.5 L 4 6.5 Z"));
    }

    /// <summary>Adds more to an object of an earlier method (line 8282 of the XAML).</summary>
    /// <param name="canvas5">The object to add to.</param>
    private static void Create560(FrameworkElementFactory canvas5)
    {
        var path9 = new FrameworkElementFactory(typeof(ShapePath));
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 3 -0.5 L 6 2.5 L 3 5.5 Z"));
        canvas5.AppendChild(path9);
    }

    /// <summary>Adds more to an object of an earlier method (line 8465 of the XAML).</summary>
    /// <param name="controlTemplate3">The object to add to.</param>
    private static void Create567(ControlTemplate controlTemplate3)
    {
        var trigger14 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger14.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate3.Triggers.Add(trigger14);
    }
}
