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
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Fluent.Controls;

namespace Microsoft.Windows.Themes;

/// <summary>Part 7 of the theme dictionary themes/fluent: static methods that create its resources.</summary>
internal sealed partial class FluentDictionary
{
    /// <summary>Creates top level resource 32 of the dictionary (line 728 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create69()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.ComboBoxForeground)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextContentBorder);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_ContentHost);
        contentPresenter4.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
        contentPresenter4.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
        contentPresenter4.SetValue(ContentPresenter.ContentTemplateSelectorProperty, new TemplateBindingExtension(ContentControl.ContentTemplateSelectorProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 761 of the XAML).</summary>
    /// <param name="rectangle7">The object to add to.</param>
    private static void Create71(FrameworkElementFactory rectangle7)
    {
        rectangle7.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle7.SetValue(Rectangle.RadiusYProperty, Double2);
        rectangle7.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
    }

    /// <summary>Adds more to an object of an earlier method (line 766 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create72(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = ComboBoxItem.IsHighlightedProperty, Value = true };
        trigger8.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ComboBoxItemBackgroundSelected"), TextContentBorder));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextActiveRectangle));
        trigger9.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ComboBoxItemForegroundSelected"), TextPART_ContentPresenter));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger10.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.ComboBoxForegroundDisabled)));
        controlTemplate2.Triggers.Add(trigger10);
    }

    /// <summary>Creates a value of a template that an animation changes or that refers to a resource (line 791 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create76()
    {
        return new RotateTransform { Angle = 0.0 };
    }

    /// <summary>Creates a value of a template that an animation changes or that refers to a resource (line 797 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create77()
    {
        return new TranslateTransform();
    }

    /// <summary>Adds more to an object of an earlier method (line 801 of the XAML).</summary>
    /// <param name="scrollViewer12">The object to add to.</param>
    private static void Create78(FrameworkElementFactory scrollViewer12)
    {
        scrollViewer12.SetValue(FrameworkElement.MaxHeightProperty, new TemplateBindingExtension(ComboBox.MaxDropDownHeightProperty));
        scrollViewer12.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        scrollViewer12.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.HorizontalScrollBarVisibilityProperty));
        scrollViewer12.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.VerticalScrollBarVisibilityProperty));
        scrollViewer12.SetValue(TextElement.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));
        scrollViewer12.SetValue(TextElement.FontWeightProperty, new TemplateBindingExtension(Control.FontWeightProperty));
        scrollViewer12.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        var itemsPresenter13 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter13.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        scrollViewer12.AppendChild(itemsPresenter13);
    }

    /// <summary>Adds more to an object of an earlier method (line 805 of the XAML).</summary>
    /// <param name="border10">The object to add to.</param>
    private static void Create79(FrameworkElementFactory border10)
    {
        var dropShadowEffect13 = new DropShadowEffect { BlurRadius = Double20, Direction = Double270, Opacity = Double0_25, ShadowDepth = Double6 };
        ThemeBuildSupport.Freeze(dropShadowEffect13);
        border10.SetValue(UIElement.EffectProperty, dropShadowEffect13);
    }

    /// <summary>Adds more to an object of an earlier method (line 869 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create82(ControlTemplate controlTemplate1)
    {
        var trigger24 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger24.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ComboBoxBackgroundDisabled"), TextContentBorder));
        trigger24.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("ComboBoxBorderBrushDisabled"), TextContentBorder));
        trigger24.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.ComboBoxForegroundDisabled), TextPART_ContentPresenter));
        trigger24.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension("ComboBoxDropDownGlyphForegroundDisabled"), TextChevronIcon));
        controlTemplate1.Triggers.Add(trigger24);
    }

    /// <summary>Adds more to an object of an earlier method (line 893 of the XAML).</summary>
    /// <param name="border11">The object to add to.</param>
    private static void Create87(FrameworkElementFactory border11)
    {
        border11.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf("0,4,0,6"));
        border11.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf("1.5"));
        border11.SetResourceReference(Border.BackgroundProperty, "ComboBoxDropDownBackground");
        border11.SetResourceReference(Border.BorderBrushProperty, "ComboBoxDropDownBorderBrush");
        border11.SetResourceReference(Border.CornerRadiusProperty, ResourceKeys.PopupCornerRadius);
        border11.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border11.SetValue(UIElement.RenderTransformProperty, ThemeBuildSupport.Fresh(Create77));
        var grid12 = new FrameworkElementFactory(typeof(Grid));
        var scrollViewer13 = new FrameworkElementFactory(typeof(ScrollViewer));
        scrollViewer13.SetValue(FrameworkElement.MaxHeightProperty, new TemplateBindingExtension(ComboBox.MaxDropDownHeightProperty));
        scrollViewer13.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        scrollViewer13.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.HorizontalScrollBarVisibilityProperty));
        scrollViewer13.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.VerticalScrollBarVisibilityProperty));
        scrollViewer13.SetValue(TextElement.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));
        scrollViewer13.SetValue(TextElement.FontWeightProperty, new TemplateBindingExtension(Control.FontWeightProperty));
        scrollViewer13.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        var itemsPresenter14 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter14.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        scrollViewer13.AppendChild(itemsPresenter14);
        grid12.AppendChild(scrollViewer13);
        border11.AppendChild(grid12);
        var dropShadowEffect15 = new DropShadowEffect { BlurRadius = Double20, Direction = Double270, Opacity = Double0_25, ShadowDepth = Double6 };
        ThemeBuildSupport.Freeze(dropShadowEffect15);
        border11.SetValue(UIElement.EffectProperty, dropShadowEffect15);
    }

    /// <summary>Adds more to an object of an earlier method (line 965 of the XAML).</summary>
    /// <param name="multiTrigger24">The object to add to.</param>
    private static void Create91(MultiTrigger multiTrigger24)
    {
        multiTrigger24.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.ComboBoxEditableDropDownGlyphForeground), TextChevronIcon));
    }

    /// <summary>Adds more to an object of an earlier method (line 968 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create92(ControlTemplate controlTemplate1)
    {
        var multiTrigger25 = new MultiTrigger();
        multiTrigger25.Conditions.Add(new Condition { Property = UIElement.IsFocusedProperty, Value = true });
        multiTrigger25.Conditions.Add(new Condition { Property = ButtonBase.IsPressedProperty, Value = true, SourceName = TextToggleButton });
        multiTrigger25.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.ComboBoxEditableDropDownGlyphForeground), TextChevronIcon));
        multiTrigger25.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ComboBoxForegroundFocusedPressed"), TextPART_EditableTextBox));
        multiTrigger25.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ComboBoxFocusedDropDownBackgroundPointerPressed"), TextDropDownOverlay));
        controlTemplate1.Triggers.Add(multiTrigger25);
        var trigger26 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger26.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ComboBoxBackgroundDisabled"), TextContentBorder));
        trigger26.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("ComboBoxBorderBrushDisabled"), TextContentBorder));
        trigger26.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.ComboBoxForegroundDisabled), TextPART_EditableTextBox));
        trigger26.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension("ComboBoxDropDownGlyphForegroundDisabled"), TextChevronIcon));
        controlTemplate1.Triggers.Add(trigger26);
    }

    /// <summary>Creates top level resource 39 of the dictionary (line 1018 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create96()
    {
        var style1 = new Style(typeof(ContentControl));
        var contentPresenter3 = new FrameworkElementFactory(typeof(ContentPresenter));
        var controlTemplate2 = new ControlTemplate(typeof(ContentControl)) { VisualTree = contentPresenter3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1050 of the XAML).</summary>
    /// <param name="stackPanel5">The object to add to.</param>
    private static void Create99(FrameworkElementFactory stackPanel5)
    {
        stackPanel5.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        stackPanel5.SetValue(StackPanel.OrientationProperty, Orientation.Vertical);
    }

    /// <summary>Adds more to an object of an earlier method (line 1054 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create100(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = ContextMenu.IsOpenProperty, Value = true };
        var circleEase10 = new CircleEase { EasingMode = EasingMode.EaseOut };
        ThemeBuildSupport.Freeze(circleEase10);
        var doubleAnimation9 = new DoubleAnimation { From = DoubleMinus90, To = 0.0, Duration = ThemeBuildSupport.DurationOf(Text000000167), EasingFunction = circleEase10 };
        doubleAnimation9.SetValue(Storyboard.TargetNameProperty, TextBorder);
        doubleAnimation9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, TranslateTransform.YProperty));
        var storyboard8 = new Storyboard();
        storyboard8.Children.Add(doubleAnimation9);
        var beginStoryboard7 = new BeginStoryboard { Storyboard = storyboard8 };
        trigger6.EnterActions.Add(beginStoryboard7);
        controlTemplate2.Triggers.Add(trigger6);
    }

    /// <summary>Creates top level resource 42 of the dictionary (line 1073 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static BooleanToVisibilityConverter Create102()
    {
        return new();
    }

    /// <summary>Creates top level resource 43 of the dictionary (line 1086 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create103()
    {
        var gradientStop2 = new GradientStop { Offset = 0.0 };
        ThemeBuildSupport.SetResourceReference(gradientStop2, GradientStop.ColorProperty, ResourceKeys.ControlLightColor);
        var gradientStop3 = new GradientStop { Offset = Double0_5 };
        ThemeBuildSupport.SetResourceReference(gradientStop3, GradientStop.ColorProperty, ResourceKeys.ControlMediumColor);
        var gradientStop4 = new GradientStop { Offset = 1.0 };
        ThemeBuildSupport.SetResourceReference(gradientStop4, GradientStop.ColorProperty, ResourceKeys.ControlLightColor);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf("0.5,0"), EndPoint = ThemeBuildSupport.PointOf("0.5,1") };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 44 of the dictionary (line 1091 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create104()
    {
        var gradientStop2 = new GradientStop { Offset = 0.0, Color = ThemeBuildSupport.ColorOf("#000000FF") };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Offset = Double0_4, Color = ThemeBuildSupport.ColorOf("#600000FF") };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Offset = Double0_6, Color = ThemeBuildSupport.ColorOf("#600000FF") };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Offset = 1.0, Color = ThemeBuildSupport.ColorOf("#000000FF") };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf("0,0"), EndPoint = ThemeBuildSupport.PointOf("1,0") };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates a value of a template that an animation changes (line 1108 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create106()
    {
        return ThemeBuildSupport.Unfrozen(ThemeBuildSupport.BrushOf(TextTransparent));
    }

    /// <summary>Creates a value of a template that an animation changes or that refers to a resource (line 1110 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create107()
    {
        var solidColorBrush1 = new SolidColorBrush();
        ThemeBuildSupport.SetResourceReference(solidColorBrush1, SolidColorBrush.ColorProperty, ResourceKeys.GlyphColor);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 46 of the dictionary (line 1149 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create109()
    {
        var style1 = new Style();
        var border3 = new FrameworkElementFactory(typeof(Border));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        rectangle4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle4.SetResourceReference(Shape.StrokeProperty, "DataGridRowSelectedForegroundThemeBrush");
        rectangle4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border3.AppendChild(rectangle4);
        var controlTemplate2 = new ControlTemplate { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 1173 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create111()
    {
        var visualState2 = new VisualState { Name = "Unfocused" };
        var visualState3 = new VisualState { Name = "Focused" };
        var visualStateGroup1 = new VisualStateGroup { Name = "FocusStates" };
        _ = visualStateGroup1.States.Add(visualState2);
        _ = visualStateGroup1.States.Add(visualState3);
        var visualState5 = new VisualState { Name = "Regular" };
        var visualState6 = new VisualState { Name = "Current" };
        var visualStateGroup4 = new VisualStateGroup { Name = "CurrentStates" };
        _ = visualStateGroup4.States.Add(visualState5);
        _ = visualStateGroup4.States.Add(visualState6);
        return [visualStateGroup1, visualStateGroup4];
    }

    /// <summary>Creates top level resource 48 of the dictionary (line 1207 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create112()
    {
        var style1 = new Style(typeof(DataGridRow));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Validation.ErrorTemplateProperty, null));
        var textBlock3 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,0,0,0"));
        textBlock3.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        textBlock3.SetResourceReference(TextBlock.ForegroundProperty, "SystemFillColorCriticalBrush");
        textBlock3.SetValue(TextBlock.TextProperty, "!");
        var controlTemplate2 = new ControlTemplate { VisualTree = textBlock3 };
        style1.Setters.Add(new Setter(DataGridRow.ValidationErrorTemplateProperty, controlTemplate2));
        var border5 = new FrameworkElementFactory(typeof(Border), "DGR_Border");
        border5.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border5.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border5.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border5.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var selectiveScrollingGrid6 = new FrameworkElementFactory(typeof(SelectiveScrollingGrid));
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        selectiveScrollingGrid6.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        selectiveScrollingGrid6.AppendChild(columnDefinition8);
        var rowDefinition9 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition9.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        selectiveScrollingGrid6.AppendChild(rowDefinition9);
        var rowDefinition10 = new FrameworkElementFactory(typeof(RowDefinition));
        Create113(rowDefinition10);
        selectiveScrollingGrid6.AppendChild(rowDefinition10);
        Create114(selectiveScrollingGrid6);
        border5.AppendChild(selectiveScrollingGrid6);
        var controlTemplate4 = new ControlTemplate(typeof(DataGridRow)) { VisualTree = border5 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate4));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1232 of the XAML).</summary>
    /// <param name="rowDefinition10">The object to add to.</param>
    private static void Create113(FrameworkElementFactory rowDefinition10)
    {
        rowDefinition10.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 1234 of the XAML).</summary>
    /// <param name="selectiveScrollingGrid6">The object to add to.</param>
    private static void Create114(FrameworkElementFactory selectiveScrollingGrid6)
    {
        var dataGridCellsPresenter11 = new FrameworkElementFactory(typeof(DataGridCellsPresenter));
        dataGridCellsPresenter11.SetValue(Grid.ColumnProperty, 1);
        dataGridCellsPresenter11.SetValue(ItemsControl.ItemsPanelProperty, new TemplateBindingExtension(DataGridRow.ItemsPanelProperty));
        dataGridCellsPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        selectiveScrollingGrid6.AppendChild(dataGridCellsPresenter11);
        var dataGridDetailsPresenter12 = new FrameworkElementFactory(typeof(DataGridDetailsPresenter));
        dataGridDetailsPresenter12.SetValue(Grid.RowProperty, 1);
        dataGridDetailsPresenter12.SetValue(Grid.ColumnProperty, 1);
        dataGridDetailsPresenter12.SetBinding(
            SelectiveScrollingGrid.SelectiveScrollingOrientationProperty,
            new Binding
            {
                Path = new(DataGrid.AreRowDetailsFrozenProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) },
                ConverterParameter = SelectiveScrollingOrientation.Vertical,
                Converter = DataGrid.RowDetailsScrollingConverter
            });
        dataGridDetailsPresenter12.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(DataGridRow.DetailsVisibilityProperty));
        selectiveScrollingGrid6.AppendChild(dataGridDetailsPresenter12);
        var dataGridRowHeader13 = new FrameworkElementFactory(typeof(DataGridRowHeader));
        dataGridRowHeader13.SetValue(Grid.RowProperty, 0);
        dataGridRowHeader13.SetValue(Grid.RowSpanProperty, Int2);
        dataGridRowHeader13.SetValue(Grid.ColumnProperty, 0);
        dataGridRowHeader13.SetValue(SelectiveScrollingGrid.SelectiveScrollingOrientationProperty, SelectiveScrollingOrientation.Vertical);
        dataGridRowHeader13.SetBinding(
            UIElement.VisibilityProperty,
            new Binding
            {
                Path = new(DataGrid.HeadersVisibilityProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) },
                ConverterParameter = DataGridHeadersVisibility.Row,
                Converter = DataGrid.HeadersVisibilityConverter
            });
        selectiveScrollingGrid6.AppendChild(dataGridRowHeader13);
    }

    /// <summary>Creates top level resource 49 of the dictionary (line 1244 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create115()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double8));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.SizeNS));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 1274 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create118()
    {
        var visualState2 = new VisualState { Name = TextNormal };
        var visualState3 = new VisualState { Name = "Normal_CurrentRow" };
        var visualState4 = new VisualState { Name = "Unfocused_EditingRow" };
        var visualState5 = new VisualState { Name = "Normal_EditingRow" };
        var visualState6 = new VisualState { Name = TextMouseOver };
        var visualState7 = new VisualState { Name = "MouseOver_CurrentRow" };
        var visualState8 = new VisualState { Name = "MouseOver_Unfocused_EditingRow" };
        var visualState9 = new VisualState { Name = "MouseOver_EditingRow" };
        var visualState10 = new VisualState { Name = "MouseOver_Unfocused_Selected" };
        var visualState11 = new VisualState { Name = "MouseOver_Selected" };
        var visualState12 = new VisualState { Name = "MouseOver_Unfocused_CurrentRow_Selected" };
        var visualState13 = new VisualState { Name = "MouseOver_CurrentRow_Selected" };
        var visualState14 = new VisualState { Name = "Unfocused_Selected" };
        var visualState15 = new VisualState { Name = "Unfocused_CurrentRow_Selected" };
        var visualState16 = new VisualState { Name = "Normal_CurrentRow_Selected" };
        var visualState17 = new VisualState { Name = "Normal_Selected" };
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.States.Add(visualState2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        _ = visualStateGroup1.States.Add(visualState5);
        _ = visualStateGroup1.States.Add(visualState6);
        _ = visualStateGroup1.States.Add(visualState7);
        _ = visualStateGroup1.States.Add(visualState8);
        _ = visualStateGroup1.States.Add(visualState9);
        _ = visualStateGroup1.States.Add(visualState10);
        _ = visualStateGroup1.States.Add(visualState11);
        _ = visualStateGroup1.States.Add(visualState12);
        _ = visualStateGroup1.States.Add(visualState13);
        _ = visualStateGroup1.States.Add(visualState14);
        _ = visualStateGroup1.States.Add(visualState15);
        _ = visualStateGroup1.States.Add(visualState16);
        _ = visualStateGroup1.States.Add(visualState17);
        return [visualStateGroup1];
    }

    /// <summary>Creates top level resource 51 of the dictionary (line 1314 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create119()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double8));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.SizeWE));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 52 of the dictionary (line 1337 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create120()
    {
        var style1 = new Style(typeof(Control));
        style1.Setters.Add(new Setter(UIElement.OpacityProperty, new DynamicResourceExtension(ResourceKeys.DataGridColumnFloatingHeaderOpacity)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("DataGridColumnFloatingHeaderBorderBrush")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, new DynamicResourceExtension(ResourceKeys.DataGridColumnFloatingHeaderBorderThickness)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        var canvas5 = new FrameworkElementFactory(typeof(Canvas), "PART_VisualBrushCanvas");
        canvas5.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(FrameworkElement.MarginProperty));
        grid4.AppendChild(canvas5);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(Control)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 53 of the dictionary (line 1354 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create121()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("DataGridHeaderDropSeparatorBackground")));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, new DynamicResourceExtension(ResourceKeys.DataGridHeaderDropSeparatorWidth)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, new DynamicResourceExtension(ResourceKeys.DataGridHeaderDropSeparatorPadding)));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.WidthProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetResourceReference(Border.CornerRadiusProperty, ResourceKeys.DataGridHeaderDropSeparatorCornerRadius);
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1389 of the XAML).</summary>
    /// <param name="columnDefinition8">The object to add to.</param>
    private static void Create123(FrameworkElementFactory columnDefinition8)
    {
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
    }

    /// <summary>Adds more to an object of an earlier method (line 1399 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create125(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger9.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("DataGridHeaderBackgroundPointerOver")));
        trigger9.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("DataGridHeaderBorderBrushPointerOver")));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("DataGridHeaderBackgroundPressed")));
        trigger10.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("DataGridHeaderBorderBrushPressed")));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("DataGridHeaderBackgroundDisabled")));
        trigger11.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("DataGridHeaderBorderBrushDisabled")));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = DataGridColumnHeader.SortDirectionProperty, Value = System.ComponentModel.ListSortDirection.Ascending };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextSortIndicator));
        trigger12.Setters.Add(new Setter(TextBlock.TextProperty, "\uf090", TextSortIndicator));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = DataGridColumnHeader.SortDirectionProperty, Value = System.ComponentModel.ListSortDirection.Descending };
        trigger13.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextSortIndicator));
        trigger13.Setters.Add(new Setter(TextBlock.TextProperty, "\uf08e", TextSortIndicator));
        controlTemplate2.Triggers.Add(trigger13);
    }

    /// <summary>Creates top level resource 55 of the dictionary (line 1425 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create126()
    {
        var style1 = new Style(typeof(DataGridColumnHeadersPresenter));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var dataGridColumnHeader4 = new FrameworkElementFactory(typeof(DataGridColumnHeader), "PART_FillerColumnHeader");
        dataGridColumnHeader4.SetValue(UIElement.IsHitTestVisibleProperty, false);
        dataGridColumnHeader4.SetResourceReference(Control.BackgroundProperty, "DataGridHeaderBackground");
        dataGridColumnHeader4.SetValue(DataGridColumnHeader.SeparatorVisibilityProperty, Visibility.Collapsed);
        grid3.AppendChild(dataGridColumnHeader4);
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        grid3.AppendChild(itemsPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridColumnHeadersPresenter)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 56 of the dictionary (line 1438 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create127()
    {
        var style1 = new Style(typeof(DataGridCellsPresenter));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var dataGridColumnHeader4 = new FrameworkElementFactory(typeof(DataGridColumnHeader), "PART_FillerColumnHeader");
        dataGridColumnHeader4.SetValue(UIElement.IsHitTestVisibleProperty, false);
        dataGridColumnHeader4.SetValue(DataGridColumnHeader.SeparatorVisibilityProperty, Visibility.Collapsed);
        grid3.AppendChild(dataGridColumnHeader4);
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        grid3.AppendChild(itemsPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(DataGridColumnHeadersPresenter)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 58 of the dictionary (line 1453 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create129()
    {
        var style1 = new Style(typeof(TextBox));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3")));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double30));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double20));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf("Yellow")));
        var trigger2 = new Trigger { Property = TextBoxBase.IsReadOnlyProperty, Value = true };
        trigger2.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf("LightGray")));
        style1.Triggers.Add(trigger2);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1500 of the XAML).</summary>
    /// <param name="border3">The object to add to.</param>
    private static void Create131(FrameworkElementFactory border3)
    {
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), "DG_ScrollViewer");
        scrollViewer4.SetValue(UIElement.FocusableProperty, false);
        var grid6 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid6.AppendChild(columnDefinition8);
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(columnDefinition9);
        var rowDefinition10 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition10.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(rowDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid6.AppendChild(rowDefinition11);
        var rowDefinition12 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition12.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(rowDefinition12);
        var button13 = new FrameworkElementFactory(typeof(Button));
        button13.SetBinding(
            FrameworkElement.WidthProperty,
            new Binding { Path = new(DataGrid.CellsPanelHorizontalOffsetProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) } });
        button13.SetValue(ButtonBase.CommandProperty, DataGrid.SelectAllCommand);
        button13.SetValue(UIElement.FocusableProperty, false);
        button13.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(DataGrid), TextDataGridSelectAllButtonStyle));
        Create132(button13);
        grid6.AppendChild(button13);
        Create133(grid6);
        var controlTemplate5 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid6 };
        scrollViewer4.SetValue(Control.TemplateProperty, controlTemplate5);
        Create135(scrollViewer4);
        border3.AppendChild(scrollViewer4);
        Create136(border3);
    }

    /// <summary>Adds more to an object of an earlier method (line 1514 of the XAML).</summary>
    /// <param name="button13">The object to add to.</param>
    private static void Create132(FrameworkElementFactory button13)
    {
        button13.SetBinding(
            UIElement.VisibilityProperty,
            new Binding
            {
                Path = new(DataGrid.HeadersVisibilityProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) },
                ConverterParameter = DataGridHeadersVisibility.All,
                Converter = DataGrid.HeadersVisibilityConverter
            });
    }

    /// <summary>Adds more to an object of an earlier method (line 1515 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create133(FrameworkElementFactory grid6)
    {
        var dataGridColumnHeadersPresenter14 = new FrameworkElementFactory(typeof(DataGridColumnHeadersPresenter), "PART_ColumnHeadersPresenter");
        dataGridColumnHeadersPresenter14.SetValue(Grid.RowProperty, 0);
        dataGridColumnHeadersPresenter14.SetValue(Grid.ColumnProperty, 1);
        dataGridColumnHeadersPresenter14.SetBinding(
            UIElement.VisibilityProperty,
            new Binding
            {
                Path = new(DataGrid.HeadersVisibilityProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) },
                ConverterParameter = DataGridHeadersVisibility.Column,
                Converter = DataGrid.HeadersVisibilityConverter
            });
        grid6.AppendChild(dataGridColumnHeadersPresenter14);
        var scrollContentPresenter15 = new FrameworkElementFactory(typeof(ScrollContentPresenter), TextPART_ScrollContentPresenter);
        scrollContentPresenter15.SetValue(Grid.RowProperty, 1);
        scrollContentPresenter15.SetValue(Grid.ColumnProperty, 0);
        scrollContentPresenter15.SetValue(Grid.ColumnSpanProperty, Int2);
        scrollContentPresenter15.SetValue(ScrollContentPresenter.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        grid6.AppendChild(scrollContentPresenter15);
        var scrollBar16 = new FrameworkElementFactory(typeof(ScrollBar), TextPART_VerticalScrollBar);
        scrollBar16.SetValue(Grid.RowProperty, 1);
        scrollBar16.SetValue(Grid.ColumnProperty, Int2);
        scrollBar16.SetValue(RangeBase.MaximumProperty, new TemplateBindingExtension(ScrollViewer.ScrollableHeightProperty));
        scrollBar16.SetValue(ScrollBar.OrientationProperty, Orientation.Vertical);
        scrollBar16.SetValue(ScrollBar.ViewportSizeProperty, new TemplateBindingExtension(ScrollViewer.ViewportHeightProperty));
        scrollBar16.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty));
        scrollBar16.SetBinding(
            RangeBase.ValueProperty,
            new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.OneWay });
        grid6.AppendChild(scrollBar16);
        Create134(grid6);
    }

    /// <summary>Adds more to an object of an earlier method (line 1518 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private static void Create134(FrameworkElementFactory grid6)
    {
        var grid17 = new FrameworkElementFactory(typeof(Grid));
        grid17.SetValue(Grid.RowProperty, Int2);
        grid17.SetValue(Grid.ColumnProperty, 1);
        var columnDefinition18 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition18.SetBinding(
            ColumnDefinition.WidthProperty,
            new Binding
            {
                Path = new(DataGrid.NonFrozenColumnsViewportHorizontalOffsetProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DataGrid) }
            });
        grid17.AppendChild(columnDefinition18);
        var columnDefinition19 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition19.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid17.AppendChild(columnDefinition19);
        var scrollBar20 = new FrameworkElementFactory(typeof(ScrollBar), TextPART_HorizontalScrollBar);
        scrollBar20.SetValue(Grid.ColumnProperty, 1);
        scrollBar20.SetValue(RangeBase.MaximumProperty, new TemplateBindingExtension(ScrollViewer.ScrollableWidthProperty));
        scrollBar20.SetValue(ScrollBar.OrientationProperty, Orientation.Horizontal);
        scrollBar20.SetValue(ScrollBar.ViewportSizeProperty, new TemplateBindingExtension(ScrollViewer.ViewportWidthProperty));
        scrollBar20.SetValue(UIElement.VisibilityProperty, new TemplateBindingExtension(ScrollViewer.ComputedHorizontalScrollBarVisibilityProperty));
        scrollBar20.SetBinding(
            RangeBase.ValueProperty,
            new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.OneWay });
        grid17.AppendChild(scrollBar20);
        grid6.AppendChild(grid17);
    }

    /// <summary>Adds more to an object of an earlier method (line 1528 of the XAML).</summary>
    /// <param name="scrollViewer4">The object to add to.</param>
    private static void Create135(FrameworkElementFactory scrollViewer4)
    {
        var itemsPresenter14 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter14.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        scrollViewer4.AppendChild(itemsPresenter14);
    }

    /// <summary>Adds more to an object of an earlier method (line 1530 of the XAML).</summary>
    /// <param name="border3">The object to add to.</param>
    private static void Create136(FrameworkElementFactory border3)
    {
        border3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create137));
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 1530 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create137()
    {
        var easingColorKeyFrame5 = new EasingColorKeyFrame { KeyTime = ThemeBuildSupport.KeyTimeOf(Text0) };
        ThemeBuildSupport.SetResourceReference(easingColorKeyFrame5, ColorKeyFrame.ValueProperty, ResourceKeys.ControlLightColor);
        var colorAnimationUsingKeyFrames4 = new ColorAnimationUsingKeyFrames();
        colorAnimationUsingKeyFrames4.SetValue(Storyboard.TargetNameProperty, "border");
        colorAnimationUsingKeyFrames4.SetValue(
            Storyboard.TargetPropertyProperty,
            new PropertyPath("(0).                       (1)", Panel.BackgroundProperty, SolidColorBrush.ColorProperty));
        _ = colorAnimationUsingKeyFrames4.KeyFrames.Add(easingColorKeyFrame5);
        var storyboard3 = new Storyboard();
        storyboard3.Children.Add(colorAnimationUsingKeyFrames4);
        var visualState2 = new VisualState { Name = TextDisabled, Storyboard = storyboard3 };
        var visualState6 = new VisualState { Name = TextNormal };
        var visualStateGroup1 = new VisualStateGroup { Name = TextCommonStates };
        _ = visualStateGroup1.States.Add(visualState2);
        _ = visualStateGroup1.States.Add(visualState6);
        return [visualStateGroup1];
    }

    /// <summary>Adds more to an object of an earlier method (line 1547 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create138(Style style1)
    {
        var trigger4 = new Trigger { Property = ItemsControl.IsGroupingProperty, Value = true };
        trigger4.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        style1.Triggers.Add(trigger4);
    }

    /// <summary>Creates top level resource 60 of the dictionary (line 1552 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static FallbackBrushConverter Create139()
    {
        return new();
    }

    /// <summary>Creates a value of a template that an animation changes or that refers to a resource (line 1591 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static object Create142()
    {
        var solidColorBrush1 = new SolidColorBrush();
        ThemeBuildSupport.SetResourceReference(solidColorBrush1, SolidColorBrush.ColorProperty, "TextOnAccentFillColorPrimary");
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1642 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create145(ControlTemplate controlTemplate2)
    {
        var multiTrigger14 = new MultiTrigger();
        multiTrigger14.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger14.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        var solidColorBrush15 = new SolidColorBrush { Opacity = Double0_8 };
        ThemeBuildSupport.SetResourceReference(solidColorBrush15, SolidColorBrush.ColorProperty, ResourceKeys.SystemAccentColorSecondary);
        multiTrigger14.Setters.Add(new Setter(Border.BackgroundProperty, solidColorBrush15, TextControlBorderIconPresenter));
        controlTemplate2.Triggers.Add(multiTrigger14);
        var trigger16 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger16.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ControlFillColorDisabledBrush"), TextControlBorderIconPresenter));
        trigger16.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("ControlStrokeColorDefaultBrush"), TextControlBorderIconPresenter));
        trigger16.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextFillColorDisabledBrush), TextControlIcon));
        trigger16.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextFillColorDisabledBrush)));
        controlTemplate2.Triggers.Add(trigger16);
    }

    /// <summary>Creates top level resource 68 of the dictionary (line 1692 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create152()
    {
        var style1 = new Style(typeof(DatePickerTextBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.NameProperty,
                new Binding
                {
                    Path = new(Text02, AutomationProperties.NameProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(DatePicker) },
                    Mode = BindingMode.OneWay
                }));
        style1.Setters.Add(new Setter(TextBoxBase.CaretBrushProperty, new DynamicResourceExtension("DatePickerTextBoxCaretBrush")));
        style1.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.IBeam));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextRootBorder);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create153));
        var grid4 = new FrameworkElementFactory(typeof(Grid), TextRootGrid);
        grid4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        grid4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        var contentControl5 = new FrameworkElementFactory(typeof(ContentControl), "PART_Watermark");
        contentControl5.SetValue(UIElement.OpacityProperty, 0.0);
        Create154(contentControl5);
        grid4.AppendChild(contentControl5);
        Create155(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(DatePickerTextBox)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates the visual state groups of an instance of a template (line 1717 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static VisualStateGroup[] Create153()
    {
        var visualTransition2 = new VisualTransition { GeneratedDuration = ThemeBuildSupport.DurationOf(Text0) };
        var visualState3 = new VisualState { Name = "Unwatermarked" };
        var doubleAnimation6 = new DoubleAnimation { To = 1.0, Duration = ThemeBuildSupport.DurationOf(Text0) };
        doubleAnimation6.SetValue(Storyboard.TargetNameProperty, "PART_Watermark");
        doubleAnimation6.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard5 = new Storyboard();
        storyboard5.Children.Add(doubleAnimation6);
        var visualState4 = new VisualState { Name = "Watermarked", Storyboard = storyboard5 };
        var visualStateGroup1 = new VisualStateGroup { Name = "WatermarkStates" };
        _ = visualStateGroup1.Transitions.Add(visualTransition2);
        _ = visualStateGroup1.States.Add(visualState3);
        _ = visualStateGroup1.States.Add(visualState4);
        return [visualStateGroup1];
    }

    /// <summary>Adds more to an object of an earlier method (line 1731 of the XAML).</summary>
    /// <param name="contentControl5">The object to add to.</param>
    private static void Create154(FrameworkElementFactory contentControl5)
    {
        contentControl5.SetValue(UIElement.FocusableProperty, false);
        contentControl5.SetValue(UIElement.IsHitTestVisibleProperty, false);
    }

    /// <summary>Adds more to an object of an earlier method (line 1732 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private static void Create155(FrameworkElementFactory grid4)
    {
        var scrollViewer6 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer6.SetValue(FrameworkElement.StyleProperty, Create156());
        scrollViewer6.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0));
        scrollViewer6.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        grid4.AppendChild(scrollViewer6);
    }

    /// <summary>Creates a resource of a local dictionary (line 1706 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create156()
    {
        var style1 = new Style(typeof(ScrollViewer));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var scrollContentPresenter3 = new FrameworkElementFactory(typeof(ScrollContentPresenter));
        var controlTemplate2 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = scrollContentPresenter3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 1794 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private static void Create161(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("SubtleFillColorTertiaryBrush")));
    }

    /// <summary>Adds more to an object of an earlier method (line 1816 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create162(FrameworkElementFactory grid3)
    {
        var popup7 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        popup7.SetValue(Popup.AllowsTransparencyProperty, true);
        popup7.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup7.SetBinding(Popup.PlacementTargetProperty, new Binding { ElementName = TextPART_Root });
        popup7.SetValue(Popup.StaysOpenProperty, false);
        grid3.AppendChild(popup7);
    }

    /// <summary>Adds more to an object of an earlier method (line 1820 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create163(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("DatePickerBackgroundPointerOver"), TextBorderElement));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = UIElement.IsKeyboardFocusWithinProperty, Value = true };
        trigger8.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("DatePickerBackgroundFocused"), TextBorderElement));
        trigger8.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("TextControlElevationBorderFocusedBrush"), TextBorderElement));
        trigger8.Setters.Add(new Setter(Border.BorderThicknessProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderThemeThicknessFocused), TextBorderElement));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("ControlFillColorDisabledBrush"), TextBorderElement));
        trigger9.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension("ControlStrokeColorDefaultBrush"), TextBorderElement));
        trigger9.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextFillColorDisabledBrush)));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 73 of the dictionary (line 1840 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create166()
    {
        var style1 = new Style(typeof(FlowDocument));
        style1.Setters.Add(new Setter(FlowDocument.TextAlignmentProperty, TextAlignment.Justify));
        style1.Setters.Add(new Setter(FlowDocument.FontFamilyProperty, ThemeBuildSupport.FontFamilyOf("Georgia")));
        style1.Setters.Add(new Setter(FlowDocument.FontSizeProperty, Double16));
        return style1;
    }

    /// <summary>Creates top level resource 74 of the dictionary (line 1845 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create167()
    {
        var style1 = new Style(typeof(TextBlock));
        style1.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.NoWrap));
        style1.Setters.Add(new Setter(TextBlock.TextTrimmingProperty, TextTrimming.None));
        return style1;
    }

    /// <summary>Creates top level resource 75 of the dictionary (line 1849 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create168()
    {
        var style1 = new Style(typeof(Bold));
        style1.Setters.Add(new Setter(TextElement.FontWeightProperty, FontWeights.Bold));
        return style1;
    }

    /// <summary>Creates top level resource 76 of the dictionary (line 1852 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create169()
    {
        var style1 = new Style(typeof(Italic));
        style1.Setters.Add(new Setter(TextElement.FontStyleProperty, FontStyles.Italic));
        return style1;
    }

    /// <summary>Creates top level resource 77 of the dictionary (line 1855 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create170()
    {
        var style1 = new Style(typeof(Underline));
        style1.Setters.Add(new Setter(Inline.TextDecorationsProperty, TextDecorations.Underline));
        return style1;
    }

    /// <summary>Creates top level resource 78 of the dictionary (line 1858 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create171()
    {
        var style1 = new Style(typeof(Paragraph));
        style1.Setters.Add(new Setter(Block.MarginProperty, ThemeBuildSupport.ThicknessOf(TextAuto)));
        return style1;
    }

    /// <summary>Creates top level resource 79 of the dictionary (line 1861 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create172()
    {
        var style1 = new Style(typeof(List));
        style1.Setters.Add(new Setter(Block.MarginProperty, ThemeBuildSupport.ThicknessOf(TextAuto)));
        style1.Setters.Add(new Setter(Block.PaddingProperty, ThemeBuildSupport.ThicknessOf(TextAuto)));
        return style1;
    }

    /// <summary>Creates top level resource 80 of the dictionary (line 1865 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create173()
    {
        var style1 = new Style(typeof(Floater));
        style1.Setters.Add(new Setter(Floater.HorizontalAlignmentProperty, HorizontalAlignment.Right));
        return style1;
    }

    /// <summary>Creates top level resource 81 of the dictionary (line 1868 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create174()
    {
        var flowDocumentReader2 = new FrameworkElementFactory(typeof(FlowDocumentReader));
        flowDocumentReader2.SetBinding(FlowDocumentReader.DocumentProperty, new Binding());
        return new() { DataType = typeof(FlowDocument), VisualTree = flowDocumentReader2 };
    }

    /// <summary>Creates top level resource 82 of the dictionary (line 1871 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create175()
    {
        var documentViewer2 = new FrameworkElementFactory(typeof(DocumentViewer));
        documentViewer2.SetBinding(DocumentViewerBase.DocumentProperty, new Binding());
        return new() { DataType = typeof(FixedDocument), VisualTree = documentViewer2 };
    }

    /// <summary>Creates top level resource 83 of the dictionary (line 1874 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static DataTemplate Create176()
    {
        var documentViewer2 = new FrameworkElementFactory(typeof(DocumentViewer));
        documentViewer2.SetBinding(DocumentViewerBase.DocumentProperty, new Binding());
        return new() { DataType = typeof(FixedDocumentSequence), VisualTree = documentViewer2 };
    }
}
