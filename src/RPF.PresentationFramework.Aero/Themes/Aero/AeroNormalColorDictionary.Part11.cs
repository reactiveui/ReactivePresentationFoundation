// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero/themes/Aero.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 11 of the theme dictionary themes/aero.normalcolor: static methods that create its resources.</summary>
internal sealed partial class AeroNormalColorDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 6909 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create414(FrameworkElementFactory grid3)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), TextContentPanel);
        border9.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border9.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border9.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border9.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        border9.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        border9.SetValue(KeyboardNavigation.TabIndexProperty, Int2);
        border9.SetValue(Grid.ColumnProperty, 0);
        border9.SetValue(Grid.RowProperty, 1);
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_SelectedContentHost");
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter10.SetValue(ContentPresenter.ContentSourceProperty, "SelectedContent");
        border9.AppendChild(contentPresenter10);
        grid3.AppendChild(border9);
    }

    /// <summary>Adds more to an object of an earlier method (line 6925 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create415(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Bottom };
        trigger9.Setters.Add(new Setter(Grid.RowProperty, 1, TextHeaderPanel));
        trigger9.Setters.Add(new Setter(Grid.RowProperty, 0, TextContentPanel));
        trigger9.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text36), TextRowDefinition0));
        trigger9.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto), TextRowDefinition1));
        trigger9.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,0,2,2"), TextHeaderPanel));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Left };
        trigger10.Setters.Add(new Setter(Grid.RowProperty, 0, TextHeaderPanel));
        trigger10.Setters.Add(new Setter(Grid.RowProperty, 0, TextContentPanel));
        trigger10.Setters.Add(new Setter(Grid.ColumnProperty, 0, TextHeaderPanel));
        trigger10.Setters.Add(new Setter(Grid.ColumnProperty, 1, TextContentPanel));
        trigger10.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto), TextColumnDefinition0));
        trigger10.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36), TextColumnDefinition1));
        trigger10.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text36), TextRowDefinition0));
        trigger10.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text02), TextRowDefinition1));
        trigger10.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,0,2"), TextHeaderPanel));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Right };
        trigger11.Setters.Add(new Setter(Grid.RowProperty, 0, TextHeaderPanel));
        trigger11.Setters.Add(new Setter(Grid.RowProperty, 0, TextContentPanel));
        trigger11.Setters.Add(new Setter(Grid.ColumnProperty, 1, TextHeaderPanel));
        trigger11.Setters.Add(new Setter(Grid.ColumnProperty, 0, TextContentPanel));
        trigger11.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36), TextColumnDefinition0));
        trigger11.Setters.Add(new Setter(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto), TextColumnDefinition1));
        trigger11.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text36), TextRowDefinition0));
        trigger11.Setters.Add(new Setter(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text02), TextRowDefinition1));
        trigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,2,2,2"), TextHeaderPanel));
        controlTemplate2.Triggers.Add(trigger11);
        Create416(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 7003 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create416(ControlTemplate controlTemplate2)
    {
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger12);
    }

    /// <summary>Creates top level resource 209 of the dictionary (line 7017 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create417()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,3,3,1"));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 210 of the dictionary (line 7037 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create418()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EAF6FD"), Offset = Double0_15 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#D9F0FC"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#BEE6FD"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#A7D9F5"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 211 of the dictionary (line 7051 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create419()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#F9F9F9") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 214 of the dictionary (line 7057 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create422()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFC9C7BA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7160 of the XAML).</summary>
    /// <param name="multiTrigger13">The object to add to.</param>
    private static void Create425(MultiTrigger multiTrigger13)
    {
        multiTrigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-2,-1,-2,-2")));
        multiTrigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text01002), TextContent));
    }

    /// <summary>Creates top level resource 216 of the dictionary (line 7215 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create427()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#ABADB3"), Offset = Double0_05 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E2E3EA"), Offset = Double0_07 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E3E9EF"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush
        {
            StartPoint = ThemeBuildSupport.PointOf(Text00),
            EndPoint = ThemeBuildSupport.PointOf("0,20"),
            MappingMode = BrushMappingMode.Absolute
        };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7294 of the XAML).</summary>
    /// <param name="multiTrigger6">The object to add to.</param>
    private static void Create429(MultiTrigger multiTrigger6)
    {
        multiTrigger6.Setters.Add(new Setter(TextBoxBase.SelectionBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey)));
        multiTrigger6.Setters.Add(new Setter(TextBoxBase.SelectionTextBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
    }

    /// <summary>Creates a resource of a local dictionary (line 7313 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create432()
    {
        var style1 = new Style(typeof(FlowDocument));
        style1.Setters.Add(new Setter(FrameworkContentElement.OverridesDefaultStyleProperty, true));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7396 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create435(Style style1)
    {
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = PasswordBox.IsInactiveSelectionHighlightEnabledProperty, Value = true });
        multiTrigger6.Conditions.Add(new Condition { Property = PasswordBox.IsSelectionActiveProperty, Value = false });
        multiTrigger6.Setters.Add(new Setter(PasswordBox.SelectionBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey)));
        multiTrigger6.Setters.Add(new Setter(PasswordBox.SelectionTextBrushProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
        style1.Triggers.Add(multiTrigger6);
    }

    /// <summary>Creates top level resource 221 of the dictionary (line 7424 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create436()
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

    /// <summary>Creates top level resource 222 of the dictionary (line 7460 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create437()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E4E5F0"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7515 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create439(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = ToolTip.HasDropShadowProperty, Value = true };
        trigger6.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger6.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate2.Triggers.Add(trigger6);
    }

    /// <summary>Adds more to an object of an earlier method (line 7580 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private static void Create441(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBd));
    }

    /// <summary>Adds more to an object of an earlier method (line 7584 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create442(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = VirtualizingPanel.IsVirtualizingProperty, Value = true };
        trigger7.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true, "_tv_scrollviewer_"));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Adds more to an object of an earlier method (line 7595 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create443(Style style1)
    {
        var trigger7 = new Trigger { Property = VirtualizingPanel.IsVirtualizingProperty, Value = true };
        var virtualizingStackPanel9 = new FrameworkElementFactory(typeof(VirtualizingStackPanel));
        var itemsPanelTemplate8 = new ItemsPanelTemplate { VisualTree = virtualizingStackPanel9 };
        trigger7.Setters.Add(new Setter(ItemsControl.ItemsPanelProperty, itemsPanelTemplate8));
        style1.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 225 of the dictionary (line 7608 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create444()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF989898") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 227 of the dictionary (line 7610 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create446()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF1BBBFA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 229 of the dictionary (line 7612 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create448()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF262626") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 230 of the dictionary (line 7613 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create449()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FF595959") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 233 of the dictionary (line 7622 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static PathGeometry Create452()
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

    /// <summary>Creates top level resource 235 of the dictionary (line 7715 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create455()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7746 of the XAML).</summary>
    /// <param name="columnDefinition6">The object to add to.</param>
    private static void Create457(FrameworkElementFactory columnDefinition6)
    {
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text36));
    }

    /// <summary>Adds more to an object of an earlier method (line 7774 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create459(ControlTemplate controlTemplate2)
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

    /// <summary>Creates top level resource 237 of the dictionary (line 7834 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create461()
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

    /// <summary>Creates top level resource 238 of the dictionary (line 7858 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create462()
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

    /// <summary>Creates top level resource 240 of the dictionary (line 7925 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static JournalEntryListConverter Create464()
    {
        return new();
    }

    /// <summary>Creates top level resource 241 of the dictionary (line 7928 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create465()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(new Setter(HeaderedItemsControl.HeaderProperty, new Binding { Path = new("Name") }));
        style1.Setters.Add(new Setter(MenuItem.CommandProperty, NavigationCommands.NavigateJournal));
        style1.Setters.Add(
            new Setter(MenuItem.CommandTargetProperty, new Binding { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) } }));
        style1.Setters.Add(new Setter(MenuItem.CommandParameterProperty, new Binding { RelativeSource = RelativeSource.Self }));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7998 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create470(ControlTemplate controlTemplate2)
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

    /// <summary>Creates top level resource 243 of the dictionary (line 8050 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create471()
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

    /// <summary>Adds more to an object of an earlier method (line 8114 of the XAML).</summary>
    /// <param name="rectangle7">The object to add to.</param>
    private static void Create473(FrameworkElementFactory rectangle7)
    {
        rectangle7.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
    }

    /// <summary>Adds more to an object of an earlier method (line 8148 of the XAML).</summary>
    /// <param name="ellipse14">The object to add to.</param>
    private static void Create475(FrameworkElementFactory ellipse14)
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

    /// <summary>Adds more to an object of an earlier method (line 8162 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private static void Create476(FrameworkElementFactory grid13)
    {
        var ellipse18 = new FrameworkElementFactory(typeof(Ellipse), TextEllipseShine);
        ellipse18.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        ellipse18.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,5,5,15"));
        var gradientStop20 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#aaffffff"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop20);
        var gradientStop21 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextTransparent2), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop21);
        var linearGradientBrush19 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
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

    /// <summary>Adds more to an object of an earlier method (line 8237 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create479(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        var gradientStop10 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite2), Offset = 0.0 };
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
        multiTrigger12.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent), TextNavWinMenu));
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextL1));
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextR1));
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextT1));
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextB1));
        controlTemplate2.Triggers.Add(multiTrigger12);
        Create480(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 8294 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create480(ControlTemplate controlTemplate2)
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
        var trigger24 = new Trigger { Property = MenuItem.IsSubmenuOpenProperty, Value = true };
        trigger24.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextL2));
        trigger24.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextR2));
        trigger24.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextT2));
        trigger24.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextB2));
        controlTemplate2.Triggers.Add(trigger24);
    }

    /// <summary>Adds more to an object of an earlier method (line 8439 of the XAML).</summary>
    /// <param name="grid13">The object to add to.</param>
    private static void Create485(FrameworkElementFactory grid13)
    {
        var ellipse18 = new FrameworkElementFactory(typeof(Ellipse), TextEllipseShine);
        ellipse18.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        ellipse18.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,3,5,15"));
        var gradientStop20 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#aaffffff"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop20);
        var gradientStop21 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextTransparent2), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop21);
        var linearGradientBrush19 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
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

    /// <summary>Creates top level resource 246 of the dictionary (line 8632 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create490()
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

    /// <summary>Adds more to an object of an earlier method (line 8679 of the XAML).</summary>
    /// <param name="button10">The object to add to.</param>
    private static void Create493(FrameworkElementFactory button10)
    {
        button10.SetValue(DockPanel.DockProperty, Dock.Left);
        button10.SetValue(FrameworkElement.WidthProperty, Double40);
        button10.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(NavigationWindow.CanGoForwardProperty));
    }

    /// <summary>Adds more to an object of an earlier method (line 8685 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create494(FrameworkElementFactory dockPanel3)
    {
        var border11 = new FrameworkElementFactory(typeof(Border));
        var adornerDecorator12 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter13 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_NavWinCP);
        contentPresenter13.SetValue(UIElement.ClipToBoundsProperty, true);
        adornerDecorator12.AppendChild(contentPresenter13);
        border11.AppendChild(adornerDecorator12);
        dockPanel3.AppendChild(border11);
    }

    /// <summary>Creates top level resource 250 of the dictionary (line 8711 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create496()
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

    /// <summary>Creates top level resource 251 of the dictionary (line 8725 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create497()
    {
        var style1 = new Style(typeof(TextBox));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.NameProperty,
                new Binding
                {
                    Path = new(Text03, AutomationProperties.NameProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ComboBox) },
                    Mode = BindingMode.OneWay
                }));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.LabeledByProperty,
                new Binding
                {
                    Path = new(Text03, AutomationProperties.LabeledByProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ComboBox) },
                    Mode = BindingMode.OneWay
                }));
        style1.Setters.Add(
            new Setter(
                AutomationProperties.HelpTextProperty,
                new Binding
                {
                    Path = new(Text03, AutomationProperties.HelpTextProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ComboBox) },
                    Mode = BindingMode.OneWay
                }));
        Create498(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8742 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create498(Style style1)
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

    /// <summary>Creates top level resource 252 of the dictionary (line 8784 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create499()
    {
        return ThemeBuildSupport.GeometryOf("M 0 0 L 3.5 4 L 7 0 Z");
    }

    /// <summary>Adds more to an object of an earlier method (line 8827 of the XAML).</summary>
    /// <param name="trigger7">The object to add to.</param>
    private static void Create501(Trigger trigger7)
    {
        trigger7.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#AFAFAF"), TextArrow));
    }

    /// <summary>Adds more to an object of an earlier method (line 8913 of the XAML).</summary>
    /// <param name="canvas10">The object to add to.</param>
    private static void Create504(FrameworkElementFactory canvas10)
    {
        canvas10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle11 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle11.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextDropDownBorder });
        rectangle11.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextDropDownBorder });
        rectangle11.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextDropDownBorder });
        canvas10.AppendChild(rectangle11);
    }

    /// <summary>Adds more to an object of an earlier method (line 8920 of the XAML).</summary>
    /// <param name="grid9">The object to add to.</param>
    private static void Create505(FrameworkElementFactory grid9)
    {
        var itemsPresenter11 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter11.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        itemsPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid9.AppendChild(itemsPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 8946 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create507(ControlTemplate controlTemplate1)
    {
        var trigger11 = new Trigger { Property = UIElement.IsKeyboardFocusWithinProperty, Value = true };
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextBlack)));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = ComboBox.IsDropDownOpenProperty, Value = true };
        trigger12.Setters.Add(new Setter(ListBoxChrome.RenderFocusedProperty, true, TextBorder));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger13.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double95, TextDropDownBorder));
        controlTemplate1.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger14.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        trigger14.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextFFF4F4F4)));
        controlTemplate1.Triggers.Add(trigger14);
        var multiTrigger15 = new MultiTrigger();
        multiTrigger15.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger15.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger15.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate1.Triggers.Add(multiTrigger15);
        var trigger16 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger16.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger16.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate1.Triggers.Add(trigger16);
        var trigger17 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextDropDownScrollViewer };
        trigger17.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        trigger17.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        controlTemplate1.Triggers.Add(trigger17);
    }

    /// <summary>Adds more to an object of an earlier method (line 9043 of the XAML).</summary>
    /// <param name="systemDropShadowChrome7">The object to add to.</param>
    private static void Create509(FrameworkElementFactory systemDropShadowChrome7)
    {
        systemDropShadowChrome7.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        systemDropShadowChrome7.SetBinding(FrameworkElement.MinWidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = "MainGrid" });
        systemDropShadowChrome7.SetValue(FrameworkElement.MaxHeightProperty, new TemplateBindingExtension(ComboBox.MaxDropDownHeightProperty));
        var border8 = new FrameworkElementFactory(typeof(Border), TextDropDownBorder);
        border8.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border8.SetResourceReference(Border.BorderBrushProperty, SystemColors.WindowFrameBrushKey);
        border8.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
        var scrollViewer9 = new FrameworkElementFactory(typeof(ScrollViewer), TextDropDownScrollViewer);
        var grid10 = new FrameworkElementFactory(typeof(Grid));
        grid10.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas11 = new FrameworkElementFactory(typeof(Canvas));
        canvas11.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas11.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle12 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle12.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextDropDownBorder });
        rectangle12.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextDropDownBorder });
        rectangle12.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextDropDownBorder });
        canvas11.AppendChild(rectangle12);
        grid10.AppendChild(canvas11);
        var itemsPresenter13 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter13.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        itemsPresenter13.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid10.AppendChild(itemsPresenter13);
        scrollViewer9.AppendChild(grid10);
        border8.AppendChild(scrollViewer9);
        systemDropShadowChrome7.AppendChild(border8);
    }

    /// <summary>Adds more to an object of an earlier method (line 9084 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create511(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger8.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger8.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger9.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double95, TextDropDownBorder));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger10.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        trigger10.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextFFF4F4F4)));
        controlTemplate2.Triggers.Add(trigger10);
        var multiTrigger11 = new MultiTrigger();
        multiTrigger11.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger11.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger11.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate2.Triggers.Add(multiTrigger11);
        var trigger12 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextDropDownScrollViewer };
        trigger12.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        trigger12.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextDropDownScrollViewer }, TextOpaqueRect));
        controlTemplate2.Triggers.Add(trigger12);
    }

    /// <summary>Adds more to an object of an earlier method (line 9224 of the XAML).</summary>
    /// <param name="path10">The object to add to.</param>
    private static void Create516(FrameworkElementFactory path10)
    {
        var scaleTransform17 = new ScaleTransform { ScaleX = Double0_667, ScaleY = Double0_667 };
        ThemeBuildSupport.Freeze(scaleTransform17);
        path10.SetValue(FrameworkElement.LayoutTransformProperty, scaleTransform17);
    }

    /// <summary>Adds more to an object of an earlier method (line 9246 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create518(FrameworkElementFactory dockPanel3)
    {
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_FrameCP");
        dockPanel3.AppendChild(contentPresenter10);
    }

    /// <summary>Adds more to an object of an earlier method (line 9250 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create519(ControlTemplate controlTemplate1)
    {
        var multiTrigger10 = new MultiTrigger();
        multiTrigger10.Conditions.Add(new Condition { Property = Frame.CanGoForwardProperty, Value = false });
        multiTrigger10.Conditions.Add(new Condition { Property = Frame.CanGoBackProperty, Value = false });
        multiTrigger10.Setters.Add(new Setter(UIElement.IsEnabledProperty, false, TextNavMenu));
        controlTemplate1.Triggers.Add(multiTrigger10);
    }

    /// <summary>Creates top level resource 259 of the dictionary (line 9301 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create521()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#99CCFF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 260 of the dictionary (line 9303 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create522()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf(TextF7F7F7) };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 261 of the dictionary (line 9305 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create523()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#B5B2B5") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 262 of the dictionary (line 9307 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create524()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#C6C7C6") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 263 of the dictionary (line 9309 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create525()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#C2E0FF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 264 of the dictionary (line 9311 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create526()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#3399FF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 265 of the dictionary (line 9313 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create527()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#E6F0FA") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 268 of the dictionary (line 9319 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create530()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#808080") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 269 of the dictionary (line 9321 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create531()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FDFDFD") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 271 of the dictionary (line 9325 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create533()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFBFF), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }
}
