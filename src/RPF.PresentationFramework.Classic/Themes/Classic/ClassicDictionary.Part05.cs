// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Classic/Themes/Classic.xaml.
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

/// <summary>Part 5 of the theme dictionary themes/classic: static methods that create its resources.</summary>
internal sealed partial class ClassicDictionary
{
    /// <summary>Creates top level resource 1 of the dictionary (line 26 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static JournalEntryListConverter Create1()
    {
        return new();
    }

    /// <summary>Creates top level resource 2 of the dictionary (line 29 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create2()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(new Setter(HeaderedItemsControl.HeaderProperty, new Binding { Path = new("Name") }));
        style1.Setters.Add(new Setter(MenuItem.CommandProperty, NavigationCommands.NavigateJournal));
        style1.Setters.Add(
            new Setter(MenuItem.CommandTargetProperty, new Binding { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) } }));
        style1.Setters.Add(new Setter(MenuItem.CommandParameterProperty, new Binding { RelativeSource = RelativeSource.Self }));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 90 of the XAML).</summary>
    /// <param name="rectangle7">The object to add to.</param>
    private static void Create4(FrameworkElementFactory rectangle7)
    {
        rectangle7.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle7.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
    }

    /// <summary>Adds more to an object of an earlier method (line 124 of the XAML).</summary>
    /// <param name="ellipse14">The object to add to.</param>
    private static void Create6(FrameworkElementFactory ellipse14)
    {
        var gradientStop19 = new GradientStop { Color = ThemeBuildSupport.ColorOf("black"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop19);
        var gradientStop20 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#ccffffff"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop20);
        var linearGradientBrush18 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush18.GradientStops.Add(gradientStop19);
        linearGradientBrush18.GradientStops.Add(gradientStop20);
        ThemeBuildSupport.Freeze(linearGradientBrush18);
        ellipse14.SetValue(Shape.StrokeProperty, linearGradientBrush18);
    }

    /// <summary>Adds more to an object of an earlier method (line 138 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private static void Create7(FrameworkElementFactory grid13)
    {
        var ellipse18 = new FrameworkElementFactory(typeof(Ellipse), TextEllipseShine);
        ellipse18.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        ellipse18.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,3,5,15"));
        var gradientStop20 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#aaffffff"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop20);
        var gradientStop21 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextTransparent), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop21);
        var linearGradientBrush19 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush19.GradientStops.Add(gradientStop20);
        linearGradientBrush19.GradientStops.Add(gradientStop21);
        ThemeBuildSupport.Freeze(linearGradientBrush19);
        ellipse18.SetValue(Shape.FillProperty, linearGradientBrush19);
        grid13.AppendChild(ellipse18);
        var path22 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path22.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite));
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

    /// <summary>Adds more to an object of an earlier method (line 197 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create9(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        var gradientStop10 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop10);
        var gradientStop11 = new GradientStop { Color = ThemeBuildSupport.ColorOf("gray"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop11);
        var linearGradientBrush9 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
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
        var linearGradientBrush13 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush13.GradientStops.Add(gradientStop14);
        linearGradientBrush13.GradientStops.Add(gradientStop15);
        ThemeBuildSupport.Freeze(linearGradientBrush13);
        multiTrigger12.Setters.Add(new Setter(Shape.FillProperty, linearGradientBrush13, TextEllipseBackground));
        multiTrigger12.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2), TextNavWinMenu));
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextL1));
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextR1));
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextT1));
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextB1));
        controlTemplate2.Triggers.Add(multiTrigger12);
        Create10(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 254 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create10(ControlTemplate controlTemplate2)
    {
        var trigger16 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        var gradientStop18 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text25B40E), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop18);
        var gradientStop19 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text086403), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop19);
        var linearGradientBrush17 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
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
    }

    /// <summary>Adds more to an object of an earlier method (line 386 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private static void Create15(FrameworkElementFactory grid13)
    {
        var ellipse18 = new FrameworkElementFactory(typeof(Ellipse), TextEllipseShine);
        ellipse18.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        ellipse18.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,3,5,15"));
        var gradientStop20 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#aaffffff"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop20);
        var gradientStop21 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextTransparent), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop21);
        var linearGradientBrush19 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush19.GradientStops.Add(gradientStop20);
        linearGradientBrush19.GradientStops.Add(gradientStop21);
        ThemeBuildSupport.Freeze(linearGradientBrush19);
        ellipse18.SetValue(Shape.FillProperty, linearGradientBrush19);
        grid13.AppendChild(ellipse18);
        var path22 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path22.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite));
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

    /// <summary>Creates top level resource 5 of the dictionary (line 548 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create19()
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

    /// <summary>Adds more to an object of an earlier method (line 595 of the XAML).</summary>
    /// <param name="button10">The object to add to.</param>
    private static void Create22(FrameworkElementFactory button10)
    {
        button10.SetValue(DockPanel.DockProperty, Dock.Left);
        button10.SetValue(FrameworkElement.WidthProperty, Double40);
        button10.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(NavigationWindow.CanGoForwardProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 601 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create23(FrameworkElementFactory dockPanel3)
    {
        var border11 = new FrameworkElementFactory(typeof(Border));
        var adornerDecorator12 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter13 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_NavWinCP);
        contentPresenter13.SetValue(UIElement.ClipToBoundsProperty, true);
        adornerDecorator12.AppendChild(contentPresenter13);
        border11.AppendChild(adornerDecorator12);
        dockPanel3.AppendChild(border11);
    }

    /// <summary>Creates top level resource 9 of the dictionary (line 628 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create25()
    {
        var style1 = new Style();
        var border3 = new FrameworkElementFactory(typeof(Border));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("4"));
        rectangle4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle4.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle4.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        rectangle4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border3.AppendChild(rectangle4);
        var controlTemplate2 = new ControlTemplate { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 694 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create27(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger7.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.RaisedPressed, TextContentContainer));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger8.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.RaisedPressed, TextContentContainer));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger9.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger9);
        var multiDataTrigger10 = new MultiDataTrigger();
        multiDataTrigger10.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger10.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger10.Setters.Add(new Setter(Control.BorderBrushProperty, new Binding { Path = new(Control.ForegroundProperty), RelativeSource = RelativeSource.Self }));
        controlTemplate2.Triggers.Add(multiDataTrigger10);
        var multiDataTrigger11 = new MultiDataTrigger();
        multiDataTrigger11.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger11.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(UIElement.IsKeyboardFocusedProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger11.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        multiDataTrigger11.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey)));
        controlTemplate2.Triggers.Add(multiDataTrigger11);
    }

    /// <summary>Creates top level resource 14 of the dictionary (line 779 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create31()
    {
        var gradientStop2 = new GradientStop { Color = SystemColors.ActiveCaptionColor, Offset = 0.0 };
        var gradientStop3 = new GradientStop { Color = SystemColors.ActiveCaptionColor, Offset = Double0_16 };
        var gradientStop4 = new GradientStop { Color = SystemColors.WindowColor, Offset = Double0_16 };
        var gradientStop5 = new GradientStop { Color = SystemColors.WindowColor, Offset = 1.0 };
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf("0.5,0"), EndPoint = ThemeBuildSupport.PointOf("0.5,1") };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 15 of the dictionary (line 787 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create32()
    {
        var style1 = new Style(typeof(Calendar));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, SystemColors.ControlDarkDarkBrush));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(Calendar), TextCalendarBackgroundBrush))));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13)));
        var stackPanel3 = new FrameworkElementFactory(typeof(StackPanel), TextPART_Root);
        stackPanel3.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        var calendarItem4 = new FrameworkElementFactory(typeof(CalendarItem), "PART_CalendarItem");
        calendarItem4.SetValue(FrameworkElement.StyleProperty, new TemplateBindingExtension(Calendar.CalendarItemStyleProperty));
        calendarItem4.SetValue(Control.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        calendarItem4.SetValue(Control.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        calendarItem4.SetValue(Control.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        stackPanel3.AppendChild(calendarItem4);
        var controlTemplate2 = new ControlTemplate(typeof(Calendar)) { VisualTree = stackPanel3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 16 of the dictionary (line 809 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create33()
    {
        var style1 = new Style(typeof(CalendarItem));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,3,0,3")));
        var grid3 = new FrameworkElementFactory(typeof(Grid), TextPART_Root);
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create34));
        var border4 = new FrameworkElementFactory(typeof(Border));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var grid5 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid5.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid5.AppendChild(rowDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid5.AppendChild(columnDefinition8);
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid5.AppendChild(columnDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid5.AppendChild(columnDefinition10);
        var button11 = new FrameworkElementFactory(typeof(Button), "PART_PreviousButton");
        button11.SetValue(Grid.RowProperty, 0);
        button11.SetValue(Grid.ColumnProperty, 0);
        button11.SetValue(FrameworkElement.HeightProperty, Double15);
        Create35(button11);
        grid5.AppendChild(button11);
        Create36(grid5);
        border4.AppendChild(grid5);
        grid3.AppendChild(border4);
        Create49(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(CalendarItem)) { VisualTree = grid3 };
        controlTemplate2.Resources.Add(CalendarItem.DayTitleTemplateResourceKey, Create51());
        Create52(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 833 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create34()
    {
        var visualState2 = new VisualState { Name = TextNormal };
        var doubleAnimation5 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation5.SetValue(Storyboard.TargetNameProperty, TextPART_DisabledVisual);
        doubleAnimation5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard4 = new Storyboard();
        storyboard4.Children.Add(doubleAnimation5);
        var visualState3 = new VisualState { Name = TextDisabled };
        visualState3.Storyboard = storyboard4;
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.States.Add(visualState2);
        _ = visualStateGroup1.States.Add(visualState3);
        return [visualStateGroup1];
    }

    /// <summary>Adds more to an object of an earlier method (line 894 of the XAML).</summary>
    /// <param name="button11">The object to add to.</param>
    private static void Create35(FrameworkElementFactory button11)
    {
        button11.SetValue(FrameworkElement.WidthProperty, Double20);
        button11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("8,0,0,0"));
        button11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        button11.SetValue(UIElement.FocusableProperty, false);
        var grid12 = new FrameworkElementFactory(typeof(Grid));
        var path13 = new FrameworkElementFactory(typeof(ShapePath));
        path13.SetValue(FrameworkElement.HeightProperty, Double10);
        path13.SetValue(FrameworkElement.WidthProperty, Double6);
        path13.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path13.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path13.SetValue(Shape.StretchProperty, Stretch.Fill);
        path13.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        path13.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M288.75,232.25 L288.75,240.625 L283,236.625 z"));
        grid12.AppendChild(path13);
        button11.AppendChild(grid12);
    }

    /// <summary>Adds more to an object of an earlier method (line 911 of the XAML).</summary>
    /// <param name="grid5">The object to add to.</param>
    private static void Create36(FrameworkElementFactory grid5)
    {
        var button12 = new FrameworkElementFactory(typeof(Button), "PART_HeaderButton");
        button12.SetValue(Grid.RowProperty, 0);
        button12.SetValue(Grid.ColumnProperty, 1);
        button12.SetValue(Control.TemplateProperty, Create37());
        button12.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        button12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        button12.SetValue(Control.FontWeightProperty, FontWeights.Bold);
        button12.SetValue(Control.FontSizeProperty, Double10_5);
        button12.SetValue(UIElement.FocusableProperty, false);
        grid5.AppendChild(button12);
        var button13 = new FrameworkElementFactory(typeof(Button), "PART_NextButton");
        button13.SetValue(Grid.RowProperty, 0);
        button13.SetValue(Grid.ColumnProperty, Int2);
        button13.SetValue(FrameworkElement.HeightProperty, Double15);
        button13.SetValue(FrameworkElement.WidthProperty, Double20);
        button13.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,8,0"));
        button13.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        button13.SetValue(UIElement.FocusableProperty, false);
        var grid14 = new FrameworkElementFactory(typeof(Grid));
        var path15 = new FrameworkElementFactory(typeof(ShapePath));
        path15.SetValue(FrameworkElement.HeightProperty, Double10);
        path15.SetValue(FrameworkElement.WidthProperty, Double6);
        path15.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path15.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path15.SetValue(Shape.StretchProperty, Stretch.Fill);
        path15.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        path15.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M282.875,231.875 L282.875,240.375 L288.625,236 z"));
        grid14.AppendChild(path15);
        button13.AppendChild(grid14);
        grid5.AppendChild(button13);
        Create40(grid5);
    }

    /// <summary>Creates a resource of a local dictionary (line 860 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create37()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        grid2.SetValue(FrameworkElement.CursorProperty, Cursors.Hand);
        grid2.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create38));
        var contentPresenter3 = new FrameworkElementFactory(typeof(ContentPresenter), TextButtonContent);
        contentPresenter3.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        contentPresenter3.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        contentPresenter3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,4,1,9"));
        contentPresenter3.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter3.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter3.SetValue(TextElement.ForegroundProperty, ThemeBuildSupport.Fresh(Create39));
        grid2.AppendChild(contentPresenter3);
        return new(typeof(Button)) { VisualTree = grid2 };
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 862 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create38()
    {
        var visualState2 = new VisualState { Name = TextNormal };
        var colorAnimation5 = new ColorAnimation { To = SystemColors.ControlDarkColor, Duration = ThemeBuildSupport.DurationOf(Text02) };
        colorAnimation5.SetValue(Storyboard.TargetNameProperty, TextButtonContent);
        colorAnimation5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text012, TextElement.ForegroundProperty, SolidColorBrush.ColorProperty));
        var storyboard4 = new Storyboard();
        storyboard4.Children.Add(colorAnimation5);
        var visualState3 = new VisualState { Name = TextMouseOver };
        visualState3.Storyboard = storyboard4;
        var doubleAnimation8 = new DoubleAnimation { To = Double0_5, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation8.SetValue(Storyboard.TargetNameProperty, TextButtonContent);
        doubleAnimation8.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard7 = new Storyboard();
        storyboard7.Children.Add(doubleAnimation8);
        var visualState6 = new VisualState { Name = TextDisabled };
        visualState6.Storyboard = storyboard7;
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.States.Add(visualState2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState6);
        return [visualStateGroup1];
    }

    /// <summary>Creates a value of a template that an animation changes (line 884 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create39()
    {
        return new DynamicResourceExtension(SystemColors.ActiveCaptionTextBrushKey);
    }

    /// <summary>Adds more to an object of an earlier method (line 938 of the XAML).</summary>
    /// <param name="grid5">The object to add to.</param>
    private static void Create40(FrameworkElementFactory grid5)
    {
        var grid16 = new FrameworkElementFactory(typeof(Grid), TextPART_MonthView);
        grid16.SetValue(Grid.RowProperty, 1);
        grid16.SetValue(Grid.ColumnSpanProperty, Int3);
        grid16.SetValue(UIElement.VisibilityProperty, Visibility.Visible);
        grid16.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("6,-1,6,6"));
        grid16.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        var rowDefinition17 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition17.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid16.AppendChild(rowDefinition17);
        var rowDefinition18 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition18.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid16.AppendChild(rowDefinition18);
        var rowDefinition19 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition19.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid16.AppendChild(rowDefinition19);
        var rowDefinition20 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition20.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid16.AppendChild(rowDefinition20);
        var rowDefinition21 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition21.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid16.AppendChild(rowDefinition21);
        var rowDefinition22 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition22.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid16.AppendChild(rowDefinition22);
        var rowDefinition23 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition23.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid16.AppendChild(rowDefinition23);
        var columnDefinition24 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create41(columnDefinition24);
        grid16.AppendChild(columnDefinition24);
        var columnDefinition25 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create42(columnDefinition25);
        grid16.AppendChild(columnDefinition25);
        var columnDefinition26 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create43(columnDefinition26);
        grid16.AppendChild(columnDefinition26);
        var columnDefinition27 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create44(columnDefinition27);
        grid16.AppendChild(columnDefinition27);
        var columnDefinition28 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create45(columnDefinition28);
        grid16.AppendChild(columnDefinition28);
        var columnDefinition29 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create46(columnDefinition29);
        grid16.AppendChild(columnDefinition29);
        var columnDefinition30 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create47(columnDefinition30);
        grid16.AppendChild(columnDefinition30);
        grid5.AppendChild(grid16);
        Create48(grid5);
    }

    /// <summary>Adds more to an object of an earlier method (line 949 of the XAML).</summary>
    /// <param name="columnDefinition24">The object to add to.</param>
    private static void Create41(FrameworkElementFactory columnDefinition24)
    {
        columnDefinition24.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 950 of the XAML).</summary>
    /// <param name="columnDefinition25">The object to add to.</param>
    private static void Create42(FrameworkElementFactory columnDefinition25)
    {
        columnDefinition25.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 951 of the XAML).</summary>
    /// <param name="columnDefinition26">The object to add to.</param>
    private static void Create43(FrameworkElementFactory columnDefinition26)
    {
        columnDefinition26.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 952 of the XAML).</summary>
    /// <param name="columnDefinition27">The object to add to.</param>
    private static void Create44(FrameworkElementFactory columnDefinition27)
    {
        columnDefinition27.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 953 of the XAML).</summary>
    /// <param name="columnDefinition28">The object to add to.</param>
    private static void Create45(FrameworkElementFactory columnDefinition28)
    {
        columnDefinition28.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 954 of the XAML).</summary>
    /// <param name="columnDefinition29">The object to add to.</param>
    private static void Create46(FrameworkElementFactory columnDefinition29)
    {
        columnDefinition29.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 955 of the XAML).</summary>
    /// <param name="columnDefinition30">The object to add to.</param>
    private static void Create47(FrameworkElementFactory columnDefinition30)
    {
        columnDefinition30.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 961 of the XAML).</summary>
    /// <param name="grid5">The object to add to.</param>
    private static void Create48(FrameworkElementFactory grid5)
    {
        var grid31 = new FrameworkElementFactory(typeof(Grid), TextPART_YearView);
        grid31.SetValue(Grid.RowProperty, 1);
        grid31.SetValue(Grid.ColumnSpanProperty, Int3);
        grid31.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        grid31.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("6,-3,7,6"));
        grid31.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        var rowDefinition32 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition32.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid31.AppendChild(rowDefinition32);
        var rowDefinition33 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition33.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid31.AppendChild(rowDefinition33);
        var rowDefinition34 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition34.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid31.AppendChild(rowDefinition34);
        var columnDefinition35 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition35.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid31.AppendChild(columnDefinition35);
        var columnDefinition36 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition36.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid31.AppendChild(columnDefinition36);
        var columnDefinition37 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition37.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid31.AppendChild(columnDefinition37);
        var columnDefinition38 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition38.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid31.AppendChild(columnDefinition38);
        grid5.AppendChild(grid31);
    }

    /// <summary>Adds more to an object of an earlier method (line 977 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create49(FrameworkElementFactory grid3)
    {
        var rectangle12 = new FrameworkElementFactory(typeof(Rectangle), TextPART_DisabledVisual);
        rectangle12.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle12.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        rectangle12.SetValue(Shape.StretchProperty, Stretch.Fill);
        rectangle12.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle12.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle12.SetValue(Rectangle.RadiusYProperty, Double2);
        rectangle12.SetValue(Shape.StrokeProperty, Create50());
        rectangle12.SetValue(Shape.FillProperty, Create50());
        grid3.AppendChild(rectangle12);
    }

    /// <summary>Creates a resource of a local dictionary (line 831 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create50()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextA5FFFFFF) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates a resource of a local dictionary (line 816 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create51()
    {
        var textBlock2 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock2.SetValue(TextBlock.FontWeightProperty, FontWeights.Bold);
        textBlock2.SetValue(TextBlock.FontFamilyProperty, ThemeBuildSupport.FontFamilyOf("Verdana"));
        textBlock2.SetValue(TextBlock.FontSizeProperty, Double9_5);
        textBlock2.SetResourceReference(TextBlock.ForegroundProperty, SystemColors.ControlDarkDarkBrushKey);
        textBlock2.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        textBlock2.SetBinding(TextBlock.TextProperty, new Binding());
        textBlock2.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,6,0,6"));
        textBlock2.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        return new() { VisualTree = textBlock2 };
    }

    /// <summary>Adds more to an object of an earlier method (line 980 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create52(ControlTemplate controlTemplate2)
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
    }

    /// <summary>Creates top level resource 17 of the dictionary (line 1012 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create53()
    {
        var style1 = new Style(typeof(CalendarDayButton));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double5));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double5));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, Double10));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create54));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), "TodayBackground");
        rectangle4.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle4.SetValue(Rectangle.RadiusYProperty, 1.0);
        rectangle4.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle4.SetResourceReference(Shape.FillProperty, SystemColors.ActiveCaptionBrushKey);
        grid3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextSelectedBackground);
        rectangle5.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle5.SetValue(Rectangle.RadiusYProperty, 1.0);
        rectangle5.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle5.SetResourceReference(Shape.FillProperty, SystemColors.HighlightBrushKey);
        grid3.AppendChild(rectangle5);
        var border6 = new FrameworkElementFactory(typeof(Border));
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        grid3.AppendChild(border6);
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), TextHighlightBackground);
        rectangle7.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle7.SetValue(Rectangle.RadiusYProperty, 1.0);
        Create60(rectangle7);
        grid3.AppendChild(rectangle7);
        Create61(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(CalendarDayButton)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 1022 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create54()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0001) };
        var visualState3 = new VisualState { Name = TextNormal };
        var doubleAnimation6 = new DoubleAnimation { To = Double0_5, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, TextHighlightBackground);
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        var visualState4 = new VisualState { Name = TextMouseOver };
        visualState4.Storyboard = storyboard5;
        var doubleAnimation9 = new DoubleAnimation { To = Double0_5, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation9.SetValue(Storyboard.TargetNameProperty, TextHighlightBackground);
        doubleAnimation9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard8 = new Storyboard();
        storyboard8.Children.Add(doubleAnimation9);
        var visualState7 = new VisualState { Name = TextPressed };
        visualState7.Storyboard = storyboard8;
        var doubleAnimation12 = new DoubleAnimation { To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation12.SetValue(Storyboard.TargetNameProperty, TextHighlightBackground);
        doubleAnimation12.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var doubleAnimation13 = new DoubleAnimation { To = Double0_35, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation13.SetValue(Storyboard.TargetNameProperty, TextNormalText);
        doubleAnimation13.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard11 = new Storyboard();
        storyboard11.Children.Add(doubleAnimation12);
        storyboard11.Children.Add(doubleAnimation13);
        var visualState10 = new VisualState { Name = TextDisabled };
        visualState10.Storyboard = storyboard11;
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        _ = visualStateGroup1.States.Add(visualState7);
        _ = visualStateGroup1.States.Add(visualState10);
        var visualStateGroup14 = Create55();
        var visualStateGroup15 = Create56();
        var visualStateGroup16 = Create57();
        var visualStateGroup17 = Create58();
        var visualStateGroup18 = Create59();
        return [visualStateGroup1, visualStateGroup14, visualStateGroup15, visualStateGroup16, visualStateGroup17, visualStateGroup18];
    }

    /// <summary>Creates a part of a larger object (line 1045 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create55()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text02) };
        var visualState3 = new VisualState { Name = "Unselected" };
        var doubleAnimation6 = new DoubleAnimation { To = Double0_75, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, TextSelectedBackground);
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var colorAnimation7 = new ColorAnimation { Duration = ThemeBuildSupport.DurationOf(Text02), To = SystemColors.HighlightTextColor };
        colorAnimation7.SetValue(Storyboard.TargetNameProperty, TextNormalText);
        colorAnimation7.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text012, TextElement.ForegroundProperty, SolidColorBrush.ColorProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        storyboard5.Children.Add(colorAnimation7);
        var visualState4 = new VisualState { Name = "Selected" };
        visualState4.Storyboard = storyboard5;
        var visualStateGroup1 = new VisualStateGroup { Name = "SelectionStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        return visualStateGroup1;
    }

    /// <summary>Creates a part of a larger object (line 1057 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create56()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text02) };
        var discreteObjectKeyFrame6 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text02), Value = Visibility.Visible };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame6);
        var objectAnimationUsingKeyFrames5 = new ObjectAnimationUsingKeyFrames { Duration = ThemeBuildSupport.DurationOf(Text02) };
        objectAnimationUsingKeyFrames5.SetValue(Storyboard.TargetNameProperty, TextDayButtonFocusVisual);
        objectAnimationUsingKeyFrames5.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames5.KeyFrames.Add(discreteObjectKeyFrame6);
        var storyboard4 = new Storyboard();
        storyboard4.Children.Add(objectAnimationUsingKeyFrames5);
        var visualState3 = new VisualState { Name = "CalendarButtonFocused" };
        visualState3.Storyboard = storyboard4;
        var discreteObjectKeyFrame10 = new DiscreteObjectKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text02), Value = Visibility.Collapsed };
        ThemeBuildSupport.Freeze(discreteObjectKeyFrame10);
        var objectAnimationUsingKeyFrames9 = new ObjectAnimationUsingKeyFrames { Duration = ThemeBuildSupport.DurationOf(Text02) };
        objectAnimationUsingKeyFrames9.SetValue(Storyboard.TargetNameProperty, TextDayButtonFocusVisual);
        objectAnimationUsingKeyFrames9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.VisibilityProperty));
        _ = objectAnimationUsingKeyFrames9.KeyFrames.Add(discreteObjectKeyFrame10);
        var storyboard8 = new Storyboard();
        storyboard8.Children.Add(objectAnimationUsingKeyFrames9);
        var visualState7 = new VisualState { Name = "CalendarButtonUnfocused" };
        visualState7.Storyboard = storyboard8;
        var visualStateGroup1 = new VisualStateGroup { Name = "CalendarButtonFocusStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState7);
        return visualStateGroup1;
    }

    /// <summary>Creates a part of a larger object (line 1084 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create57()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text02) };
        var visualState3 = new VisualState { Name = "Active" };
        var colorAnimation6 = new ColorAnimation { Duration = ThemeBuildSupport.DurationOf(Text02), To = ThemeBuildSupport.ColorOf("#FF777777") };
        colorAnimation6.SetValue(Storyboard.TargetNameProperty, TextNormalText);
        colorAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text012, TextElement.ForegroundProperty, SolidColorBrush.ColorProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(colorAnimation6);
        var visualState4 = new VisualState { Name = "Inactive" };
        visualState4.Storyboard = storyboard5;
        var visualStateGroup1 = new VisualStateGroup { Name = "ActiveStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        return visualStateGroup1;
    }

    /// <summary>Creates a part of a larger object (line 1095 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create58()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text02) };
        var visualState3 = new VisualState { Name = "RegularDay" };
        var doubleAnimation6 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text02) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, "TodayBackground");
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var colorAnimation7 = new ColorAnimation { Duration = ThemeBuildSupport.DurationOf(Text02), To = SystemColors.ActiveCaptionTextColor };
        colorAnimation7.SetValue(Storyboard.TargetNameProperty, TextNormalText);
        colorAnimation7.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text012, TextElement.ForegroundProperty, SolidColorBrush.ColorProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        storyboard5.Children.Add(colorAnimation7);
        var visualState4 = new VisualState { Name = "Today" };
        visualState4.Storyboard = storyboard5;
        var visualStateGroup1 = new VisualStateGroup { Name = "DayStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        return visualStateGroup1;
    }

    /// <summary>Creates a part of a larger object (line 1107 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup Create59()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text02) };
        var visualState3 = new VisualState { Name = "NormalDay" };
        var doubleAnimation6 = new DoubleAnimation { Duration = ThemeBuildSupport.DurationOf(Text02), To = Double0_2 };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, "Blackout");
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        var visualState4 = new VisualState { Name = "BlackoutDay" };
        visualState4.Storyboard = storyboard5;
        var visualStateGroup1 = new VisualStateGroup { Name = "BlackoutDayStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        return visualStateGroup1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1122 of the XAML).</summary>
    /// <param name="rectangle7">The object to add to.</param>
    private static void Create60(FrameworkElementFactory rectangle7)
    {
        rectangle7.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle7.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
    }

    /// <summary>Adds more to an object of an earlier method (line 1123 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create61(FrameworkElementFactory grid3)
    {
        var contentPresenter8 = new FrameworkElementFactory(typeof(ContentPresenter), TextNormalText);
        contentPresenter8.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter8.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,1,5,1"));
        contentPresenter8.SetValue(TextElement.ForegroundProperty, ThemeBuildSupport.Fresh(Create62));
        grid3.AppendChild(contentPresenter8);
        var path9 = new FrameworkElementFactory(typeof(ShapePath), "Blackout");
        path9.SetValue(UIElement.OpacityProperty, 0.0);
        path9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text32));
        path9.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
        path9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        path9.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf("0.5,0.5"));
        path9.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextFF000000));
        path9.SetValue(Shape.StretchProperty, Stretch.Fill);
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM8177246111029181L1043310511));
        grid3.AppendChild(path9);
        var rectangle10 = new FrameworkElementFactory(typeof(Rectangle), TextDayButtonFocusVisual);
        rectangle10.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        rectangle10.SetValue(UIElement.IsHitTestVisibleProperty, false);
        rectangle10.SetValue(Rectangle.RadiusXProperty, 1.0);
        rectangle10.SetValue(Rectangle.RadiusYProperty, 1.0);
        rectangle10.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextFF45D6FA));
        grid3.AppendChild(rectangle10);
    }

    /// <summary>Creates a value of a template that an animation changes (line 1128 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create62()
    {
        return new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey);
    }
}
