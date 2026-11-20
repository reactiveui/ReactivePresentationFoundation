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
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 17 of the theme dictionary themes/luna.homestead: instance methods that create its resources.</summary>
internal sealed partial class LunaHomesteadDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 9991 of the XAML).</summary>
    /// <param name="grid35">The object to add to.</param>
    private void Create569(FrameworkElementFactory grid35)
    {
        var canvas38 = new FrameworkElementFactory(typeof(Canvas));
        canvas38.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas38.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas38.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas38.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle39 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle39.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextSubMenuBorder });
        rectangle39.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextSubMenuBorder });
        rectangle39.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextSubMenuBorder });
        canvas38.AppendChild(rectangle39);
        grid35.AppendChild(canvas38);
        var rectangle40 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle40.SetValue(Shape.FillProperty, (Brush)_resources[Text707]!);
        rectangle40.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text012));
        grid35.AppendChild(rectangle40);
        var itemsPresenter41 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter41.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter41.SetValue(Grid.ColumnSpanProperty, Int2);
        itemsPresenter41.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter41.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text00012));
        itemsPresenter41.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid35.AppendChild(itemsPresenter41);
    }

    /// <summary>Adds more to an object of an earlier method (line 10012 of the XAML).</summary>
    /// <param name="controlTemplate19">The object to add to.</param>
    private void Create570(ControlTemplate controlTemplate19)
    {
        var trigger26 = new Trigger { Property = MenuItem.IsSuspendingPopupAnimationProperty, Value = true };
        trigger26.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, TextPART_Popup));
        controlTemplate19.Triggers.Add(trigger26);
        var trigger27 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger27.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate19.Triggers.Add(trigger27);
        var trigger28 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger28.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger28.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate19.Triggers.Add(trigger28);
        var trigger29 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger29.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text685]!, TextBorder));
        trigger29.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text683]!, TextBorder));
        trigger29.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text688]!, TextGlyphPanel));
        trigger29.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text675]!, TextGlyphPanel));
        controlTemplate19.Triggers.Add(trigger29);
        var trigger30 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger30.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger30.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true, TextShdw));
        trigger30.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate19.Triggers.Add(trigger30);
        var trigger31 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger31.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate19.Triggers.Add(trigger31);
        var trigger32 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        trigger32.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        trigger32.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        controlTemplate19.Triggers.Add(trigger32);
    }

    /// <summary>Creates top level resource 281 of the dictionary (line 10089 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create571()
    {
        var style1 = new Style(typeof(Thumb));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        var geometryDrawing7 = new GeometryDrawing { Brush = ThemeBuildSupport.BrushOf(TextWhite), Geometry = ThemeBuildSupport.GeometryOf("M 1 1 L 1 3 L 3 3 L 3 1 z") };
        ThemeBuildSupport.Freeze(geometryDrawing7);
        var geometryDrawing8 = new GeometryDrawing { Brush = (Brush)_resources[Text708]!, Geometry = ThemeBuildSupport.GeometryOf("M 0 0 L 0 2 L 2 2 L 2 0 z") };
        ThemeBuildSupport.Freeze(geometryDrawing8);
        var drawingGroup6 = new DrawingGroup();
        drawingGroup6.Children.Add(geometryDrawing7);
        drawingGroup6.Children.Add(geometryDrawing8);
        ThemeBuildSupport.Freeze(drawingGroup6);
        var drawingBrush5 = new DrawingBrush
        {
            Viewbox = ThemeBuildSupport.RectOf("0,0,4,4"),
            Viewport = ThemeBuildSupport.RectOf("0,0,4,4"),
            TileMode = TileMode.Tile,
            ViewportUnits = BrushMappingMode.Absolute,
            ViewboxUnits = BrushMappingMode.Absolute,
            Drawing = drawingGroup6
        };
        ThemeBuildSupport.Freeze(drawingBrush5);
        rectangle4.SetValue(Shape.FillProperty, drawingBrush5);
        border3.AppendChild(rectangle4);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = border3 };
        var trigger9 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        Create572(trigger9);
        controlTemplate2.Triggers.Add(trigger9);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 282 of the dictionary (line 10129 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create573()
    {
        var style1 = new Style(typeof(ToggleButton));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text710]!));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        var border4 = new FrameworkElementFactory(typeof(Border), TextBd);
        border4.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("0,3,3,0"));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var canvas5 = new FrameworkElementFactory(typeof(Canvas));
        canvas5.SetValue(FrameworkElement.WidthProperty, Double6);
        canvas5.SetValue(FrameworkElement.HeightProperty, Double7);
        canvas5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("7,2,2,2"));
        canvas5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        canvas5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        canvas5.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var path6 = new FrameworkElementFactory(typeof(ShapePath));
        path6.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite));
        path6.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1 1.5 L 6 1.5"));
        canvas5.AppendChild(path6);
        var path7 = new FrameworkElementFactory(typeof(ShapePath));
        path7.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path7.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0 0.5 L 5 0.5"));
        canvas5.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath));
        path8.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite));
        Create574(path8);
        canvas5.AppendChild(path8);
        Create575(canvas5);
        border4.AppendChild(canvas5);
        var controlTemplate3 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border4 };
        Create576(controlTemplate3);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate3));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 10168 of the XAML).</summary>
    /// <param name="controlTemplate3">The object to add to.</param>
    private void Create576(ControlTemplate controlTemplate3)
    {
        var trigger9 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text683]!, TextBd));
        controlTemplate3.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text683]!, TextBd));
        controlTemplate3.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, (Brush)_resources[Text708]!));
        controlTemplate3.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 283 of the dictionary (line 10190 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create577()
    {
        var style1 = new Style(typeof(ToggleButton));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text714]!));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        var border4 = new FrameworkElementFactory(typeof(Border), TextBd);
        border4.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text0033));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var canvas5 = new FrameworkElementFactory(typeof(Canvas));
        canvas5.SetValue(FrameworkElement.WidthProperty, Double7);
        canvas5.SetValue(FrameworkElement.HeightProperty, Double6);
        canvas5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,7,2,2"));
        canvas5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        canvas5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        canvas5.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var path6 = new FrameworkElementFactory(typeof(ShapePath));
        path6.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite));
        path6.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1.5 1 L 1.5 6"));
        canvas5.AppendChild(path6);
        var path7 = new FrameworkElementFactory(typeof(ShapePath));
        path7.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path7.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0.5 0 L 0.5 5"));
        canvas5.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath));
        path8.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite));
        Create578(path8);
        canvas5.AppendChild(path8);
        Create579(canvas5);
        border4.AppendChild(canvas5);
        var controlTemplate3 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border4 };
        Create576(controlTemplate3);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate3));
        return style1;
    }

    /// <summary>Creates top level resource 284 of the dictionary (line 10252 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create581()
    {
        var style1 = new Style(typeof(ToolBar));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text702]!));
        var grid4 = new FrameworkElementFactory(typeof(Grid), TextGrid);
        grid4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,1,1,1"));
        grid4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid5 = new FrameworkElementFactory(typeof(Grid), TextOverflowGrid);
        grid5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        var toggleButton6 = new FrameworkElementFactory(typeof(ToggleButton), "OverflowButton");
        toggleButton6.SetValue(FrameworkElement.FocusVisualStyleProperty, null);
        toggleButton6.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(ToolBar.HasOverflowItemsProperty));
        toggleButton6.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text737]!);
        toggleButton6.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(ToolBar.IsOverflowOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        toggleButton6.SetValue(ButtonBase.ClickModeProperty, ClickMode.Press);
        grid5.AppendChild(toggleButton6);
        var popup7 = new FrameworkElementFactory(typeof(Popup), TextOverflowPopup);
        popup7.SetValue(Popup.AllowsTransparencyProperty, true);
        popup7.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup7.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(ToolBar.IsOverflowOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup7.SetValue(Popup.StaysOpenProperty, false);
        popup7.SetValue(UIElement.FocusableProperty, false);
        popup7.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        var systemDropShadowChrome8 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome8.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        Create582(systemDropShadowChrome8);
        popup7.AppendChild(systemDropShadowChrome8);
        grid5.AppendChild(popup7);
        grid4.AppendChild(grid5);
        Create583(grid4);
        var controlTemplate3 = new ControlTemplate(typeof(ToolBar)) { VisualTree = grid4 };
        Create584(controlTemplate3);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate3));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 10285 of the XAML).</summary>
    /// <param name="systemDropShadowChrome8">The object to add to.</param>
    private void Create582(FrameworkElementFactory systemDropShadowChrome8)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), "ToolBarSubMenuBorder");
        border9.SetValue(Border.BackgroundProperty, (Brush)_resources[Text691]!);
        border9.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text689]!);
        border9.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border9.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var toolBarOverflowPanel10 = new FrameworkElementFactory(typeof(ToolBarOverflowPanel), "PART_ToolBarOverflowPanel");
        toolBarOverflowPanel10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        toolBarOverflowPanel10.SetValue(ToolBarOverflowPanel.WrapWidthProperty, Double200);
        toolBarOverflowPanel10.SetValue(UIElement.FocusableProperty, true);
        toolBarOverflowPanel10.SetValue(FrameworkElement.FocusVisualStyleProperty, null);
        toolBarOverflowPanel10.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        toolBarOverflowPanel10.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        toolBarOverflowPanel10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border9.AppendChild(toolBarOverflowPanel10);
        systemDropShadowChrome8.AppendChild(border9);
    }

    /// <summary>Adds more to an object of an earlier method (line 10302 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create583(FrameworkElementFactory grid4)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), "MainPanelBorder");
        border9.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border9.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border9.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border9.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text717]!);
        var dockPanel10 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel10.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        dockPanel10.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var thumb11 = new FrameworkElementFactory(typeof(Thumb), TextToolBarThumb);
        thumb11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text733]!);
        thumb11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-3,-1,0,0"));
        thumb11.SetValue(FrameworkElement.WidthProperty, Double10);
        thumb11.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("6,5,1,6"));
        dockPanel10.AppendChild(thumb11);
        var contentPresenter12 = new FrameworkElementFactory(typeof(ContentPresenter), TextToolBarHeader);
        contentPresenter12.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter12.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        contentPresenter12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("4,0,4,0"));
        contentPresenter12.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel10.AppendChild(contentPresenter12);
        var toolBarPanel13 = new FrameworkElementFactory(typeof(ToolBarPanel), "PART_ToolBarPanel");
        toolBarPanel13.SetValue(Panel.IsItemsHostProperty, true);
        toolBarPanel13.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,1,2,2"));
        toolBarPanel13.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel10.AppendChild(toolBarPanel13);
        border9.AppendChild(dockPanel10);
        grid4.AppendChild(border9);
    }

    /// <summary>Adds more to an object of an earlier method (line 10329 of the XAML).</summary>
    /// <param name="controlTemplate3">The object to add to.</param>
    private void Create584(ControlTemplate controlTemplate3)
    {
        var trigger9 = new Trigger { Property = ToolBar.IsOverflowOpenProperty, Value = true };
        trigger9.Setters.Add(new Setter(UIElement.IsEnabledProperty, false, TextToolBarThumb));
        controlTemplate3.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = HeaderedItemsControl.HeaderProperty, Value = null };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextToolBarHeader));
        controlTemplate3.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = ToolBarTray.IsLockedProperty, Value = true };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextToolBarThumb));
        controlTemplate3.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextOverflowPopup };
        trigger12.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger12.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true, TextShdw));
        trigger12.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate3.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = ToolBar.OrientationProperty, Value = Orientation.Vertical };
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,3,1,1"), TextGrid));
        trigger13.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text744]!, "OverflowButton"));
        trigger13.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double10, TextToolBarThumb));
        trigger13.Setters.Add(new Setter(FrameworkElement.WidthProperty, double.NaN, TextToolBarThumb));
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-1,-3,0,0"), TextToolBarThumb));
        trigger13.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("5,6,6,1"), TextToolBarThumb));
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,0,4"), TextToolBarHeader));
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,0,2,2"), "PART_ToolBarPanel"));
        trigger13.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top, TextToolBarThumb));
        trigger13.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top, TextToolBarHeader));
        trigger13.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch, TextOverflowGrid));
        trigger13.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom, TextOverflowGrid));
        trigger13.Setters.Add(new Setter(Popup.PlacementProperty, PlacementMode.Right, TextOverflowPopup));
        Create585(trigger13);
        controlTemplate3.Triggers.Add(trigger13);
        Create586(controlTemplate3);
    }

    /// <summary>Adds more to an object of an earlier method (line 10401 of the XAML).</summary>
    /// <param name="trigger13">The object to add to.</param>
    private void Create585(Trigger trigger13)
    {
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,0,11"), "MainPanelBorder"));
        trigger13.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text707]!));
    }

    /// <summary>Creates top level resource 285 of the dictionary (line 10418 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create587()
    {
        var style1 = new Style(typeof(ToolBarTray));
        style1.Setters.Add(new Setter(ToolBarTray.BackgroundProperty, (Brush)_resources[Text698]!));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(ToolBarTray.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        return style1;
    }

    /// <summary>Adds the top level resources 1 to 24 to the dictionary.</summary>
    private void Build588()
    {
        _resources.Add(Text0, Create1());
        _resources.Add(Text32, Create2());
        _resources.Add(Text8, Create3());
        _resources.Add(Text10, Create4());
        _resources.Add(typeof(ToggleButton), Create6());
        _resources.Add(typeof(RepeatButton), Create7());
        _resources.Add(typeof(Button), Create8());
        _resources.Add(typeof(Calendar), Create9());
        _resources.Add(typeof(CalendarItem), Create11());
        _resources.Add(typeof(CalendarDayButton), Create36());
        _resources.Add(typeof(CalendarButton), Create46());
        _resources.Add(Text87, Create53());
        _resources.Add(Text89, Create54());
        _resources.Add("\u00db", Create55());
        _resources.Add("\u00dc", Create54());
        _resources.Add(Text93, Create57());
        _resources.Add(Text95, Create58());
        _resources.Add(typeof(CheckBox), Create59());
        _resources.Add(new DataTemplateKey(typeof(CollectionViewGroup)), Create61());
        _resources.Add(Text101, Create62());
        _resources.Add(typeof(ComboBoxItem), Create63());
        _resources.Add(typeof(ContentControl), Create66());
        _resources.Add(typeof(ContextMenu), Create67());
        _resources.Add(typeof(FlowDocument), Create71());
    }

    /// <summary>Adds the top level resources 25 to 48 to the dictionary.</summary>
    private void Build589()
    {
        _resources.Add(typeof(TextBlock), Create72());
        _resources.Add(typeof(Bold), Create73());
        _resources.Add(typeof(Italic), Create74());
        _resources.Add(typeof(Underline), Create75());
        _resources.Add(typeof(Paragraph), Create76());
        _resources.Add(typeof(List), Create77());
        _resources.Add(typeof(Floater), Create78());
        _resources.Add(new DataTemplateKey(typeof(FlowDocument)), Create79());
        _resources.Add(new DataTemplateKey(typeof(FixedDocument)), Create80());
        _resources.Add(new DataTemplateKey(typeof(FixedDocumentSequence)), Create81());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), "DocumentViewerToolBarGradient"), Create82());
        _resources.Add("\u00e5", Create83());
        _resources.Add(typeof(DocumentViewer), Create84());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), "DocumentGridPageContainerWithBorder"), Create88());
        _resources.Add(Text128, Create90());
        _resources.Add(Text131, Create91());
        _resources.Add(new ComponentResourceKey(typeof(DataGrid), TextDataGridSelectAllButtonStyle), Create92());
        _resources.Add(typeof(DataGrid), Create93());
        _resources.Add(typeof(DataGridColumnHeadersPresenter), Create103());
        _resources.Add(Text144, Create104());
        _resources.Add(Text145, Create105());
        _resources.Add(DataGridColumnHeader.ColumnFloatingHeaderStyleKey, Create106());
        _resources.Add(DataGridColumnHeader.ColumnHeaderDropSeparatorStyleKey, Create107());
        _resources.Add(typeof(DataGridRow), Create108());
    }

    /// <summary>Adds the top level resources 49 to 72 to the dictionary.</summary>
    private void Build590()
    {
        _resources.Add(typeof(DataGridCellsPresenter), Create111());
        _resources.Add(DataGrid.FocusBorderBrushKey, Create112());
        _resources.Add(Text151, Create113());
        _resources.Add(typeof(DataGridCell), Create114());
        _resources.Add(DataGridComboBoxColumn.TextBlockComboBoxStyleKey, Create116());
        _resources.Add(typeof(DataGridColumnHeader), Create117());
        _resources.Add(typeof(DataGridRowHeader), Create119());
        _resources.Add(typeof(DatePicker), Create122());
        _resources.Add(typeof(DatePickerTextBox), Create144());
        _resources.Add(Text218, Create151());
        _resources.Add("\u00ef", Create152());
        _resources.Add(Text221, Create153());
        _resources.Add(Text232, Create157());
        _resources.Add(Text234, Create162());
        _resources.Add(Text237, Create167());
        _resources.Add(typeof(Expander), Create172());
        _resources.Add(SystemParameters.FocusVisualStyleKey, Create176());
        _resources.Add("\u00f4", Create177());
        _resources.Add("\u00f5", Create178());
        _resources.Add(Text243, Create179());
        _resources.Add(typeof(GridSplitter), Create180());
        _resources.Add(Text245, Create181());
        _resources.Add(Text247, Create182());
        _resources.Add(Text249, Create183());
    }

    /// <summary>Adds the top level resources 73 to 96 to the dictionary.</summary>
    private void Build591()
    {
        _resources.Add(typeof(GroupBox), Create184());
        _resources.Add(typeof(GroupItem), Create188());
        _resources.Add(typeof(HeaderedContentControl), Create189());
        _resources.Add(typeof(Hyperlink), Create190());
        _resources.Add(typeof(ItemsControl), Create191());
        _resources.Add(typeof(Label), Create192());
        _resources.Add(Text256, Create193());
        _resources.Add(typeof(ListBox), Create194());
        _resources.Add(Text258, Create62());
        _resources.Add(typeof(ListBoxItem), Create197());
        _resources.Add(GridView.GridViewItemContainerStyleKey, Create200());
        _resources.Add(typeof(Menu), Create201());
        _resources.Add(Text259, Create202());
        _resources.Add(Text260, Create203());
        _resources.Add(Text262, Create204());
        _resources.Add(Text264, Create205());
        _resources.Add(Text266, Create206());
        _resources.Add(Text273, Create207());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer), Create210());
        _resources.Add(MenuItem.SeparatorStyleKey, Create213());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), "SubmenuContent"), Create214());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextTopLevelItemTemplateKey), Create215());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextTopLevelHeaderTemplateKey), Create218());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextSubmenuItemTemplateKey), Create222());
    }

    /// <summary>Adds the top level resources 97 to 120 to the dictionary.</summary>
    private void Build592()
    {
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextSubmenuHeaderTemplateKey), Create226());
        _resources.Add(typeof(MenuItem), Create231());
        _resources.Add(Text300, Create234());
        _resources.Add(Text301, Create235());
        _resources.Add(Text311, Create236());
        _resources.Add(Text318, Create237());
        _resources.Add(Text326, Create238());
        _resources.Add(Text330, Create239());
        _resources.Add(Text335, Create240());
        _resources.Add(Text338, Create241());
        _resources.Add(Text341, Create242());
        _resources.Add(Text344, Create243());
        _resources.Add(Text348, Create244());
        _resources.Add(Text349, Create245());
        _resources.Add(Text358, Create248());
        _resources.Add(Text366, Create254());
        _resources.Add(Text367, Create255());
        _resources.Add(Text372, Create257());
        _resources.Add(Text373, Create259());
        _resources.Add(typeof(NavigationWindow), Create265());
        _resources.Add(typeof(Page), Create266());
        _resources.Add(Text388, Create267());
        _resources.Add(typeof(ProgressBar), Create268());
        _resources.Add(typeof(RadioButton), Create270());
    }

    /// <summary>Adds the top level resources 121 to 144 to the dictionary.</summary>
    private void Build593()
    {
        _resources.Add(Text398, Create271());
        _resources.Add(typeof(ResizeGrip), Create272());
        _resources.Add("\u011f", Create273());
        _resources.Add("\u0120", Create274());
        _resources.Add("\u0121", Create275());
        _resources.Add(Text413, Create276());
        _resources.Add(Text418, Create277());
        _resources.Add(Text422, Create276());
        _resources.Add(Text423, Create279());
        _resources.Add(Text425, Create280());
        _resources.Add(Text426, Create279());
        _resources.Add(Text427, Create282());
        _resources.Add(Text428, Create283());
        _resources.Add(Text429, Create284());
        _resources.Add(Text431, Create285());
        _resources.Add(typeof(ScrollBar), Create286());
        _resources.Add(typeof(ScrollViewer), Create295());
        _resources.Add(typeof(Separator), Create296());
        _resources.Add(Text433, Create297());
        _resources.Add(Text435, Create297());
        _resources.Add(Text436, Create299());
        _resources.Add(Text441, Create300());
        _resources.Add(Text442, Create301());
        _resources.Add(Text444, Create302());
    }

    /// <summary>Adds the top level resources 145 to 168 to the dictionary.</summary>
    private void Build594()
    {
        _resources.Add(Text446, Create303());
        _resources.Add(Text448, Create304());
        _resources.Add(Text450, Create305());
        _resources.Add(Text452, Create306());
        _resources.Add(Text454, Create307());
        _resources.Add(Text456, Create308());
        _resources.Add(Text460, Create309());
        _resources.Add(Text463, Create310());
        _resources.Add(Text465, Create311());
        _resources.Add(Text466, Create312());
        _resources.Add(Text467, Create313());
        _resources.Add(Text468, Create314());
        _resources.Add(Text469, Create315());
        _resources.Add(Text472, Create316());
        _resources.Add(Text475, Create317());
        _resources.Add(Text476, Create318());
        _resources.Add(Text477, Create319());
        _resources.Add(Text480, Create320());
        _resources.Add(Text483, Create321());
        _resources.Add(Text484, Create322());
        _resources.Add(Text486, Create323());
        _resources.Add(Text487, Create324());
        _resources.Add(Text497, Create327());
        _resources.Add(Text499, Create331());
    }

    /// <summary>Adds the top level resources 169 to 192 to the dictionary.</summary>
    private void Build595()
    {
        _resources.Add(Text500, Create334());
        _resources.Add(Text502, Create335());
        _resources.Add(Text503, Create336());
        _resources.Add(Text504, Create337());
        _resources.Add(Text505, Create338());
        _resources.Add(Text506, Create339());
        _resources.Add(Text507, Create340());
        _resources.Add(Text508, Create341());
        _resources.Add(Text509, Create342());
        _resources.Add(Text510, Create343());
        _resources.Add(Text511, Create344());
        _resources.Add(Text512, Create345());
        _resources.Add(Text513, Create346());
        _resources.Add(Text514, Create347());
        _resources.Add(Text515, Create322());
        _resources.Add(Text516, Create349());
        _resources.Add(Text517, Create350());
        _resources.Add(Text519, Create354());
        _resources.Add(Text520, Create358());
        _resources.Add(typeof(Slider), Create362());
        _resources.Add(typeof(StatusBar), Create372());
        _resources.Add(StatusBar.SeparatorStyleKey, Create373());
        _resources.Add(typeof(StatusBarItem), Create374());
        _resources.Add(Text532, Create375());
    }

    /// <summary>Adds the top level resources 193 to 216 to the dictionary.</summary>
    private void Build596()
    {
        _resources.Add(Text535, Create376());
        _resources.Add(Text536, Create377());
        _resources.Add(Text537, Create378());
        _resources.Add(Text538, Create379());
        _resources.Add(typeof(TabControl), Create380());
        _resources.Add(Text554, Create386());
        _resources.Add(Text556, Create387());
        _resources.Add(Text558, Create387());
        _resources.Add(Text559, Create389());
        _resources.Add(Text560, Create390());
        _resources.Add(Text561, Create391());
        _resources.Add(Text563, Create392());
        _resources.Add(Text565, Create391());
        _resources.Add(Text566, Create394());
        _resources.Add(Text568, Create395());
        _resources.Add(typeof(TabItem), Create396());
        _resources.Add(typeof(TextBoxBase), Create401());
        _resources.Add(typeof(TextBox), Create403());
        _resources.Add(typeof(RichTextBox), Create404());
        _resources.Add(typeof(PasswordBox), Create407());
        _resources.Add(typeof(Thumb), Create409());
        _resources.Add(typeof(ToolTip), Create410());
        _resources.Add(typeof(TreeView), Create412());
        _resources.Add(Text582, Create415());
    }

    /// <summary>Adds the top level resources 217 to 240 to the dictionary.</summary>
    private void Build597()
    {
        _resources.Add(Text588, Create417());
        _resources.Add(typeof(TreeViewItem), Create418());
        _resources.Add(typeof(UserControl), Create423());
        _resources.Add(Text592, Create424());
        _resources.Add(typeof(Window), Create425());
        _resources.Add(Text593, Create426());
        _resources.Add(Text594, Create427());
        _resources.Add(Text595, Create428());
        _resources.Add(Text599, Create433());
        _resources.Add(Text601, Create434());
        _resources.Add(Text620, Create443());
        _resources.Add(Text623, Create452());
        _resources.Add(SystemParameters.NavigationChromeStyleKey, Create453());
        _resources.Add(Text624, Create454());
        _resources.Add(SystemParameters.NavigationChromeDownLevelStyleKey, Create457());
        _resources.Add(Text626, Create458());
        _resources.Add(Text628, Create459());
        _resources.Add(Text629, Create461());
        _resources.Add(Text631, Create462());
        _resources.Add(typeof(ComboBox), Create467());
        _resources.Add(Text636, Create474());
        _resources.Add(typeof(Frame), Create481());
        _resources.Add(GridView.GridViewScrollViewerStyleKey, Create482());
        _resources.Add(Text649, Create487());
    }

    /// <summary>Adds the top level resources 241 to 264 to the dictionary.</summary>
    private void Build598()
    {
        _resources.Add(Text652, Create488());
        _resources.Add(Text653, Create489());
        _resources.Add(Text654, Create490());
        _resources.Add(Text656, Create491());
        _resources.Add(Text658, Create492());
        _resources.Add("\u0109", Create493());
        _resources.Add(Text662, Create494());
        _resources.Add(Text664, Create495());
        _resources.Add(typeof(GridViewColumnHeader), Create496());
        _resources.Add(GridView.GridViewStyleKey, Create500());
        _resources.Add(Text675, Create502());
        _resources.Add(Text677, Create503());
        _resources.Add(Text679, Create504());
        _resources.Add(Text681, Create505());
        _resources.Add(Text683, Create506());
        _resources.Add(Text685, Create502());
        _resources.Add(Text686, Create506());
        _resources.Add(Text687, Create502());
        _resources.Add(Text688, Create502());
        _resources.Add(Text689, Create511());
        _resources.Add(Text691, Create512());
        _resources.Add(Text693, Create513());
        _resources.Add(Text695, Create514());
        _resources.Add(Text698, Create515());
    }

    /// <summary>Adds the top level resources 265 to 285 to the dictionary.</summary>
    private void Build599()
    {
        _resources.Add(Text702, Create516());
        _resources.Add(Text707, Create517());
        _resources.Add(Text708, Create518());
        _resources.Add(Text710, Create519());
        _resources.Add(Text714, Create520());
        _resources.Add(Text715, Create521());
        _resources.Add(Text717, Create522());
        _resources.Add(ToolBar.SeparatorStyleKey, Create523());
        _resources.Add(ToolBar.ButtonStyleKey, Create524());
        _resources.Add(ToolBar.ToggleButtonStyleKey, Create527());
        _resources.Add(ToolBar.CheckBoxStyleKey, Create530());
        _resources.Add(ToolBar.RadioButtonStyleKey, Create531());
        _resources.Add(Text720, Create532());
        _resources.Add(ToolBar.ComboBoxStyleKey, Create534());
        _resources.Add(ToolBar.TextBoxStyleKey, Create543());
        _resources.Add(ToolBar.MenuStyleKey, Create545());
        _resources.Add(Text733, Create571());
        _resources.Add(Text737, Create573());
        _resources.Add(Text744, Create577());
        _resources.Add(typeof(ToolBar), Create581());
        _resources.Add(typeof(ToolBarTray), Create587());
    }
}
