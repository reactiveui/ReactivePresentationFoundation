// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Luna/Themes/Luna.HomeStead.xaml.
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

/// <summary>Part 8 of the theme dictionary themes/luna.homestead: static methods that create its resources.</summary>
internal sealed partial class LunaHomesteadDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 2327 of the XAML).</summary>
    /// <param name="dockPanel4">The object to add to.</param>
    private static void Create174(FrameworkElementFactory dockPanel4)
    {
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter), TextExpandSite);
        contentPresenter6.SetValue(DockPanel.DockProperty, Dock.Bottom);
        contentPresenter6.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        contentPresenter6.SetValue(UIElement.FocusableProperty, false);
        contentPresenter6.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter6.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        dockPanel4.AppendChild(contentPresenter6);
    }

    /// <summary>Creates top level resource 65 of the dictionary (line 2394 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create176()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle3.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlTextBrushKey);
        rectangle3.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text12));
        rectangle3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 66 of the dictionary (line 2407 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create177()
    {
        var style1 = new Style();
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("13,0,1,1"));
        rectangle4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle4.SetResourceReference(Shape.StrokeProperty, SystemColors.HighlightTextBrushKey);
        rectangle4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("13,0,1,1"));
        rectangle5.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle5.SetResourceReference(Shape.StrokeProperty, SystemColors.WindowTextBrushKey);
        rectangle5.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text22));
        rectangle5.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle5);
        var controlTemplate2 = new ControlTemplate { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 67 of the dictionary (line 2427 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create178()
    {
        var style1 = new Style();
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1011));
        rectangle4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle4.SetResourceReference(Shape.StrokeProperty, SystemColors.HighlightTextBrushKey);
        rectangle4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1011));
        rectangle5.SetValue(Shape.StrokeThicknessProperty, 1.0);
        rectangle5.SetResourceReference(Shape.StrokeProperty, SystemColors.WindowTextBrushKey);
        rectangle5.SetValue(Shape.StrokeDashArrayProperty, ThemeBuildSupport.DoubleCollectionOf(Text22));
        rectangle5.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.AppendChild(rectangle5);
        var controlTemplate2 = new ControlTemplate { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 68 of the dictionary (line 2451 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create179()
    {
        var style1 = new Style();
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle3.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("#80000000"));
        var controlTemplate2 = new ControlTemplate { VisualTree = rectangle3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 70 of the dictionary (line 2477 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create181()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#D0D0BF") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 71 of the dictionary (line 2480 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create182()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#99540A") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 72 of the dictionary (line 2487 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static BorderGapMaskConverter Create183()
    {
        return new();
    }

    /// <summary>Adds more to an object of an earlier method (line 2553 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create187(FrameworkElementFactory grid3)
    {
        var contentPresenter19 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter19.SetValue(Grid.RowProperty, Int2);
        contentPresenter19.SetValue(Grid.ColumnProperty, 1);
        contentPresenter19.SetValue(Grid.ColumnSpanProperty, Int2);
        contentPresenter19.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter19.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid3.AppendChild(contentPresenter19);
    }

    /// <summary>Creates top level resource 74 of the dictionary (line 2568 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create188()
    {
        var style1 = new Style(typeof(GroupItem));
        var stackPanel3 = new FrameworkElementFactory(typeof(StackPanel));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_Header");
        stackPanel3.AppendChild(contentPresenter4);
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,0,0,0"));
        stackPanel3.AppendChild(itemsPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(GroupItem)) { VisualTree = stackPanel3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 75 of the dictionary (line 2586 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create189()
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

    /// <summary>Creates top level resource 76 of the dictionary (line 2603 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create190()
    {
        var style1 = new Style(typeof(Hyperlink));
        style1.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HotTrackBrushKey)));
        style1.Setters.Add(new Setter(Inline.TextDecorationsProperty, TextDecorations.Underline));
        var multiDataTrigger2 = new MultiDataTrigger();
        multiDataTrigger2.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = false });
        multiDataTrigger2.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ContentElement.IsMouseOverProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger2.Setters.Add(new Setter(TextElement.ForegroundProperty, ThemeBuildSupport.BrushOf("Red")));
        style1.Triggers.Add(multiDataTrigger2);
        var trigger3 = new Trigger { Property = ContentElement.IsEnabledProperty, Value = false };
        trigger3.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        style1.Triggers.Add(trigger3);
        var trigger4 = new Trigger { Property = ContentElement.IsEnabledProperty, Value = true };
        trigger4.Setters.Add(new Setter(FrameworkContentElement.CursorProperty, Cursors.Hand));
        style1.Triggers.Add(trigger4);
        return style1;
    }

    /// <summary>Creates top level resource 77 of the dictionary (line 2641 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create191()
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

    /// <summary>Creates top level resource 78 of the dictionary (line 2662 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create192()
    {
        var style1 = new Style(typeof(Label));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text5)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Top));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(Label)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 79 of the dictionary (line 2699 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create193()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = ThemeBuildSupport.ColorOf("#FFA4B97F") };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2750 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create195(ControlTemplate controlTemplate2)
    {
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = ItemsControl.IsGroupingProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = VirtualizingPanel.IsVirtualizingWhenGroupingProperty, Value = false });
        multiTrigger7.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false));
        controlTemplate2.Triggers.Add(multiTrigger7);
    }

    /// <summary>Creates top level resource 83 of the dictionary (line 2851 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create200()
    {
        var style1 = new Style(typeof(ListViewItem));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var gridViewRowPresenter4 = new FrameworkElementFactory(typeof(GridViewRowPresenter));
        gridViewRowPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        gridViewRowPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(gridViewRowPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ListViewItem)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), TextBd));
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger6.Conditions.Add(new Condition { Property = Selector.IsSelectionActiveProperty, Value = false });
        multiTrigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey), TextBd));
        multiTrigger6.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(multiTrigger6);
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger7);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 84 of the dictionary (line 2907 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create201()
    {
        var style1 = new Style(typeof(Menu));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBarBrushKey)));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.MenuFontFamilyKey)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.MenuFontSizeKey)));
        style1.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.MenuFontStyleKey)));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.MenuFontWeightKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey)));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var itemsPresenter4 = new FrameworkElementFactory(typeof(ItemsPresenter));
        itemsPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(itemsPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(Menu)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 85 of the dictionary (line 2941 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static MenuScrollingVisibilityConverter Create202()
    {
        return new();
    }

    /// <summary>Creates top level resource 86 of the dictionary (line 2942 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create203()
    {
        return ThemeBuildSupport.GeometryOf("M 0,0 L 3.5,4 L 7,0 Z");
    }

    /// <summary>Creates top level resource 87 of the dictionary (line 2943 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create204()
    {
        return ThemeBuildSupport.GeometryOf("M 0,4 L 3.5,0 L 7,4 Z");
    }

    /// <summary>Creates top level resource 88 of the dictionary (line 2944 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Geometry Create205()
    {
        return ThemeBuildSupport.GeometryOf("M 0,0 L 4,3.5 L 0,7 Z");
    }

    /// <summary>Creates top level resource 89 of the dictionary (line 2948 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static PathGeometry Create206()
    {
        var lineSegment3 = new LineSegment { Point = ThemeBuildSupport.PointOf("0 4.8") };
        ThemeBuildSupport.Freeze(lineSegment3);
        var lineSegment4 = new LineSegment { Point = ThemeBuildSupport.PointOf("2.5 7.4") };
        ThemeBuildSupport.Freeze(lineSegment4);
        var lineSegment5 = new LineSegment { Point = ThemeBuildSupport.PointOf("7.1 2.8") };
        ThemeBuildSupport.Freeze(lineSegment5);
        var lineSegment6 = new LineSegment { Point = ThemeBuildSupport.PointOf("7.1 0") };
        ThemeBuildSupport.Freeze(lineSegment6);
        var lineSegment7 = new LineSegment { Point = ThemeBuildSupport.PointOf("2.5 4.6") };
        ThemeBuildSupport.Freeze(lineSegment7);
        var pathFigure2 = new PathFigure { StartPoint = ThemeBuildSupport.PointOf("0 2"), IsClosed = true, IsFilled = true };
        pathFigure2.Segments.Add(lineSegment3);
        pathFigure2.Segments.Add(lineSegment4);
        pathFigure2.Segments.Add(lineSegment5);
        pathFigure2.Segments.Add(lineSegment6);
        pathFigure2.Segments.Add(lineSegment7);
        ThemeBuildSupport.Freeze(pathFigure2);
        var pathGeometry1 = new PathGeometry();
        pathGeometry1.Figures.Add(pathFigure2);
        ThemeBuildSupport.Freeze(pathGeometry1);
        return pathGeometry1;
    }

    /// <summary>Creates top level resource 90 of the dictionary (line 2972 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create207()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Hover));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        dockPanel3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextR1);
        rectangle4.SetValue(DockPanel.DockProperty, Dock.Right);
        rectangle4.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle4.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        dockPanel3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextB1);
        rectangle5.SetValue(DockPanel.DockProperty, Dock.Bottom);
        rectangle5.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle5.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        dockPanel3.AppendChild(rectangle5);
        var rectangle6 = new FrameworkElementFactory(typeof(Rectangle), TextL1);
        rectangle6.SetValue(DockPanel.DockProperty, Dock.Left);
        rectangle6.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle6.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        dockPanel3.AppendChild(rectangle6);
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), TextT1);
        rectangle7.SetValue(DockPanel.DockProperty, Dock.Top);
        rectangle7.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle7.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        dockPanel3.AppendChild(rectangle7);
        var contentPresenter8 = new FrameworkElementFactory(typeof(ContentPresenter), "ContentContainer");
        Create208(contentPresenter8);
        dockPanel3.AppendChild(contentPresenter8);
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = dockPanel3 };
        Create209(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3006 of the XAML).</summary>
    /// <param name="contentPresenter8">The object to add to.</param>
    private static void Create208(FrameworkElementFactory contentPresenter8)
    {
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,2,2"));
        contentPresenter8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter8.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
    }

    /// <summary>Adds more to an object of an earlier method (line 3012 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create209(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger9.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey), TextR1));
        trigger9.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey), TextB1));
        trigger9.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey), TextL1));
        trigger9.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey), TextT1));
        trigger9.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,3,1,1"), "ContentContainer"));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 92 of the dictionary (line 3117 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create213()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 1.0));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 93 of the dictionary (line 3135 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create214()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetResourceReference(Border.BackgroundProperty, SystemColors.MenuBrushKey);
        border2.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border2.SetResourceReference(Border.BorderBrushProperty, SystemColors.ActiveBorderBrushKey);
        var contentPresenter3 = new FrameworkElementFactory(typeof(ContentPresenter));
        border2.AppendChild(contentPresenter3);
        return new(typeof(ContentControl)) { VisualTree = border2 };
    }

    /// <summary>Adds more to an object of an earlier method (line 3172 of the XAML).</summary>
    /// <param name="trigger7">The object to add to.</param>
    private static void Create216(Trigger trigger7)
    {
        trigger7.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
    }

    /// <summary>Adds more to an object of an earlier method (line 3176 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create217(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger8);
    }

    /// <summary>Adds more to an object of an earlier method (line 3212 of the XAML).</summary>
    /// <param name="popup7">The object to add to.</param>
    private static void Create219(FrameworkElementFactory popup7)
    {
        popup7.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup7.SetValue(UIElement.FocusableProperty, false);
        popup7.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        var systemDropShadowChrome8 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome8.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        var border9 = new FrameworkElementFactory(typeof(Border), TextSubMenuBorder);
        border9.SetResourceReference(Border.BackgroundProperty, SystemColors.MenuBrushKey);
        border9.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border9.SetResourceReference(Border.BorderBrushProperty, SystemColors.ControlDarkBrushKey);
        var scrollViewer10 = new FrameworkElementFactory(typeof(ScrollViewer), TextSubMenuScrollViewer);
        scrollViewer10.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid11 = new FrameworkElementFactory(typeof(Grid));
        grid11.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas12 = new FrameworkElementFactory(typeof(Canvas));
        canvas12.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas12.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas12.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle13 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle13.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextSubMenuBorder });
        rectangle13.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextSubMenuBorder });
        rectangle13.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextSubMenuBorder });
        canvas12.AppendChild(rectangle13);
        grid11.AppendChild(canvas12);
        var itemsPresenter14 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter14.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        itemsPresenter14.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter14.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        Create220(itemsPresenter14);
        grid11.AppendChild(itemsPresenter14);
        scrollViewer10.AppendChild(grid11);
        border9.AppendChild(scrollViewer10);
        systemDropShadowChrome8.AppendChild(border9);
        popup7.AppendChild(systemDropShadowChrome8);
    }

    /// <summary>Adds more to an object of an earlier method (line 3234 of the XAML).</summary>
    /// <param name="itemsPresenter14">The object to add to.</param>
    private static void Create220(FrameworkElementFactory itemsPresenter14)
    {
        itemsPresenter14.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        itemsPresenter14.SetValue(Grid.IsSharedSizeScopeProperty, true);
    }

    /// <summary>Adds more to an object of an earlier method (line 3247 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create221(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = MenuItem.IsSuspendingPopupAnimationProperty, Value = true };
        trigger8.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, TextPART_Popup));
        controlTemplate1.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger11.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        trigger12.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        trigger12.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        controlTemplate1.Triggers.Add(trigger12);
    }

    /// <summary>Adds more to an object of an earlier method (line 3319 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create224(FrameworkElementFactory grid3)
    {
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter10.SetValue(Grid.ColumnProperty, 1);
        contentPresenter10.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter10.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid3.AppendChild(contentPresenter10);
        var textBlock11 = new FrameworkElementFactory(typeof(TextBlock), "InputGestureText");
        textBlock11.SetValue(Grid.ColumnProperty, Int2);
        textBlock11.SetValue(TextBlock.TextProperty, new TemplateBindingExtension(MenuItem.InputGestureTextProperty));
        textBlock11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,2,0,2"));
        textBlock11.SetValue(DockPanel.DockProperty, Dock.Right);
        grid3.AppendChild(textBlock11);
    }

    /// <summary>Adds more to an object of an earlier method (line 3332 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create225(ControlTemplate controlTemplate1)
    {
        var trigger10 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger11);
    }

    /// <summary>Adds more to an object of an earlier method (line 3403 of the XAML).</summary>
    /// <param name="border14">The object to add to.</param>
    private static void Create229(FrameworkElementFactory border14)
    {
        var scrollViewer15 = new FrameworkElementFactory(typeof(ScrollViewer), TextSubMenuScrollViewer);
        scrollViewer15.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid16 = new FrameworkElementFactory(typeof(Grid));
        grid16.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas17 = new FrameworkElementFactory(typeof(Canvas));
        canvas17.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas17.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas17.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas17.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle18 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle18.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextSubMenuBorder });
        rectangle18.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextSubMenuBorder });
        rectangle18.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextSubMenuBorder });
        canvas17.AppendChild(rectangle18);
        grid16.AppendChild(canvas17);
        var itemsPresenter19 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter19.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        itemsPresenter19.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter19.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter19.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        itemsPresenter19.SetValue(Grid.IsSharedSizeScopeProperty, true);
        grid16.AppendChild(itemsPresenter19);
        scrollViewer15.AppendChild(grid16);
        border14.AppendChild(scrollViewer15);
    }

    /// <summary>Adds more to an object of an earlier method (line 3427 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create230(ControlTemplate controlTemplate1)
    {
        var trigger10 = new Trigger { Property = MenuItem.IsSuspendingPopupAnimationProperty, Value = true };
        trigger10.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, TextPART_Popup));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger13.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate1.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        trigger14.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        trigger14.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        controlTemplate1.Triggers.Add(trigger14);
    }

    /// <summary>Creates top level resource 98 of the dictionary (line 3470 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create231()
    {
        var style1 = new Style(typeof(MenuItem));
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
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey)));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextSubmenuItemTemplateKey))));
        var trigger2 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelHeader };
        trigger2.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0101)));
        trigger2.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("6,3,6,3")));
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextTopLevelHeaderTemplateKey))));
        style1.Triggers.Add(trigger2);
        var trigger3 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelItem };
        Create232(trigger3);
        style1.Triggers.Add(trigger3);
        Create233(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3498 of the XAML).</summary>
    /// <param name="trigger3">The object to add to.</param>
    private static void Create232(Trigger trigger3)
    {
        trigger3.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0101)));
        trigger3.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("6,3,6,3")));
        trigger3.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextTopLevelItemTemplateKey))));
    }

    /// <summary>Adds more to an object of an earlier method (line 3505 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create233(Style style1)
    {
        var trigger4 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.SubmenuHeader };
        trigger4.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top));
        trigger4.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0202)));
        trigger4.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextSubmenuHeaderTemplateKey))));
        style1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.SubmenuItem };
        trigger5.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top));
        trigger5.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0202)));
        style1.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey)));
        trigger6.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        style1.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        style1.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 99 of the dictionary (line 3543 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static JournalEntryUnifiedViewConverter Create234()
    {
        return new();
    }

    /// <summary>Creates top level resource 100 of the dictionary (line 3545 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create235()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#CCD4E9"), Offset = Double0_1 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#4881D2"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#001A5A"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#007BD6"), Offset = Double0_7 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#54DAFF"), Offset = Double0_85 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var gradientStop8 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#86FFFF"), Offset = Double0_95 };
        ThemeBuildSupport.Freeze(gradientStop8);
        var gradientStop9 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop9);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text0500), EndPoint = ThemeBuildSupport.PointOf(Text0510) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        linearGradientBrush1.GradientStops.Add(gradientStop6);
        linearGradientBrush1.GradientStops.Add(gradientStop7);
        linearGradientBrush1.GradientStops.Add(gradientStop8);
        linearGradientBrush1.GradientStops.Add(gradientStop9);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 101 of the dictionary (line 3562 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create236()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#DFEDF9"), Offset = Double0_1 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#3086E1"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#003B91"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#1793EF"), Offset = Double0_7 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#5AD4FF"), Offset = Double0_85 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var gradientStop8 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#BDFFFF"), Offset = Double0_95 };
        ThemeBuildSupport.Freeze(gradientStop8);
        var gradientStop9 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop9);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text0500), EndPoint = ThemeBuildSupport.PointOf(Text0510) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        linearGradientBrush1.GradientStops.Add(gradientStop6);
        linearGradientBrush1.GradientStops.Add(gradientStop7);
        linearGradientBrush1.GradientStops.Add(gradientStop8);
        linearGradientBrush1.GradientStops.Add(gradientStop9);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 102 of the dictionary (line 3579 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create237()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#C0D2F5"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#5E7A9C"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#00062D"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#005F9F"), Offset = Double0_7 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#1FA4E2"), Offset = Double0_85 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#61DAFF"), Offset = Double0_95 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var gradientStop8 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#48CFFF"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop8);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text0500), EndPoint = ThemeBuildSupport.PointOf(Text0510) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        linearGradientBrush1.GradientStops.Add(gradientStop6);
        linearGradientBrush1.GradientStops.Add(gradientStop7);
        linearGradientBrush1.GradientStops.Add(gradientStop8);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 103 of the dictionary (line 3595 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create238()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EBEEF5"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#D8DDEB"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#DFE2F0"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text0500), EndPoint = ThemeBuildSupport.PointOf(Text0510) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 104 of the dictionary (line 3608 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create239()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#6C90C4"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#315BB4"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#002091"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#08377C"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 105 of the dictionary (line 3621 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create240()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#8AB1FB"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#002874"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 106 of the dictionary (line 3630 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create241()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EEEEEE"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#B0B0B0"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 107 of the dictionary (line 3642 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create242()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#33B5DA"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#335799"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 108 of the dictionary (line 3653 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create243()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E3E8F4"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#CFD7EB"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E9ECFA"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 109 of the dictionary (line 3664 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create244()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = SystemColors.HighlightColor, Opacity = Double0_25 };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3701 of the XAML).</summary>
    /// <param name="contentPresenter5">The object to add to.</param>
    private static void Create246(FrameworkElementFactory contentPresenter5)
    {
        contentPresenter5.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("24,5,21,5"));
    }

    /// <summary>Adds more to an object of an earlier method (line 3793 of the XAML).</summary>
    /// <param name="rectangle10">The object to add to.</param>
    private static void Create249(FrameworkElementFactory rectangle10)
    {
        rectangle10.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextSubMenuBorder });
        rectangle10.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextSubMenuBorder });
        rectangle10.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextSubMenuBorder });
    }

    /// <summary>Adds more to an object of an earlier method (line 3799 of the XAML).</summary>
    /// <param name="grid8">The object to add to.</param>
    private static void Create250(FrameworkElementFactory grid8)
    {
        var itemsPresenter11 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        itemsPresenter11.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter11.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        grid8.AppendChild(itemsPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 3844 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create253(ControlTemplate controlTemplate2)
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
}
