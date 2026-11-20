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
using System.Windows.Navigation;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;
using ShapePath = System.Windows.Shapes.Path;
using SystemDropShadowChrome = aero2::Microsoft.Windows.Themes.SystemDropShadowChrome;

namespace RPF.Themes.Tests.GeneratedAero2;

/// <summary>Part 18 of the theme dictionary themes/aero2.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class Aero2NormalColorDictionary
{
    /// <summary>Creates top level resource 372 of the dictionary (line 9251 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create677()
    {
        var style1 = new Style(typeof(Thumb));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        var geometryDrawing7 = new GeometryDrawing { Brush = ThemeBuildSupport.BrushOf(TextWhite), Geometry = ThemeBuildSupport.GeometryOf("M 1 1 L 1 3 L 3 3 L 3 1 z") };
        ThemeBuildSupport.Freeze(geometryDrawing7);
        var geometryDrawing8 = new GeometryDrawing { Brush = (Brush)_resources[Text863]!, Geometry = ThemeBuildSupport.GeometryOf("M 0 0 L 0 2 L 2 2 L 2 0 z") };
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
        Create678(trigger9);
        controlTemplate2.Triggers.Add(trigger9);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 373 of the dictionary (line 9291 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create679()
    {
        var style1 = new Style(typeof(ToggleButton));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text865]!));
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
        Create680(path8);
        canvas5.AppendChild(path8);
        Create681(canvas5);
        border4.AppendChild(canvas5);
        var controlTemplate3 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border4 };
        Create682(controlTemplate3);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate3));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 9330 of the XAML).</summary>
    /// <param name="controlTemplate3">The object to add to.</param>
    private void Create682(ControlTemplate controlTemplate3)
    {
        var trigger9 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text847]!, TextBd));
        controlTemplate3.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text847]!, TextBd));
        controlTemplate3.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, (Brush)_resources[Text863]!));
        controlTemplate3.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 374 of the dictionary (line 9352 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create683()
    {
        var style1 = new Style(typeof(ToggleButton));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text866]!));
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
        Create684(path8);
        canvas5.AppendChild(path8);
        Create685(canvas5);
        border4.AppendChild(canvas5);
        var controlTemplate3 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border4 };
        Create682(controlTemplate3);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate3));
        return style1;
    }

    /// <summary>Creates top level resource 375 of the dictionary (line 9414 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create687()
    {
        var style1 = new Style(typeof(ToolBar));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text861]!));
        var grid4 = new FrameworkElementFactory(typeof(Grid), TextGrid);
        grid4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,1,1,1"));
        grid4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid5 = new FrameworkElementFactory(typeof(Grid), TextOverflowGrid);
        grid5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        var toggleButton6 = new FrameworkElementFactory(typeof(ToggleButton), "OverflowButton");
        toggleButton6.SetValue(FrameworkElement.FocusVisualStyleProperty, null);
        toggleButton6.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(ToolBar.HasOverflowItemsProperty));
        toggleButton6.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text894]!);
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
        Create688(systemDropShadowChrome8);
        popup7.AppendChild(systemDropShadowChrome8);
        grid5.AppendChild(popup7);
        grid4.AppendChild(grid5);
        Create689(grid4);
        var controlTemplate3 = new ControlTemplate(typeof(ToolBar)) { VisualTree = grid4 };
        Create690(controlTemplate3);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate3));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 9447 of the XAML).</summary>
    /// <param name="systemDropShadowChrome8">The object to add to.</param>
    private void Create688(FrameworkElementFactory systemDropShadowChrome8)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), "ToolBarSubMenuBorder");
        border9.SetValue(Border.BackgroundProperty, (Brush)_resources[Text857]!);
        border9.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text856]!);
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

    /// <summary>Adds more to an object of an earlier method (line 9464 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create689(FrameworkElementFactory grid4)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), "MainPanelBorder");
        border9.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border9.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border9.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border9.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text869]!);
        var dockPanel10 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel10.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        dockPanel10.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var thumb11 = new FrameworkElementFactory(typeof(Thumb), TextToolBarThumb);
        thumb11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text890]!);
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

    /// <summary>Adds more to an object of an earlier method (line 9491 of the XAML).</summary>
    /// <param name="controlTemplate3">The object to add to.</param>
    private void Create690(ControlTemplate controlTemplate3)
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
        trigger13.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text901]!, "OverflowButton"));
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
        Create691(trigger13);
        controlTemplate3.Triggers.Add(trigger13);
        Create692(controlTemplate3);
    }

    /// <summary>Adds more to an object of an earlier method (line 9563 of the XAML).</summary>
    /// <param name="trigger13">The object to add to.</param>
    private void Create691(Trigger trigger13)
    {
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,0,11"), "MainPanelBorder"));
        trigger13.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text862]!));
    }

    /// <summary>Creates top level resource 376 of the dictionary (line 9580 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create693()
    {
        var style1 = new Style(typeof(ToolBarTray));
        style1.Setters.Add(new Setter(ToolBarTray.BackgroundProperty, (Brush)_resources[Text860]!));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(ToolBarTray.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        return style1;
    }

    /// <summary>Adds the top level resources 1 to 24 to the dictionary.</summary>
    private void Build694()
    {
        _resources.Add(typeof(Calendar), Create1());
        _resources.Add(typeof(CalendarItem), Create3());
        _resources.Add(typeof(CalendarDayButton), Create28());
        _resources.Add(typeof(CalendarButton), Create38());
        _resources.Add(new DataTemplateKey(typeof(CollectionViewGroup)), Create45());
        _resources.Add(typeof(ContentControl), Create46());
        _resources.Add(typeof(ContextMenu), Create47());
        _resources.Add(typeof(FlowDocument), Create52());
        _resources.Add(typeof(TextBlock), Create53());
        _resources.Add(typeof(Bold), Create54());
        _resources.Add(typeof(Italic), Create55());
        _resources.Add(typeof(Underline), Create56());
        _resources.Add(typeof(Paragraph), Create57());
        _resources.Add(typeof(List), Create58());
        _resources.Add(typeof(Floater), Create59());
        _resources.Add(new DataTemplateKey(typeof(FlowDocument)), Create60());
        _resources.Add(new DataTemplateKey(typeof(FixedDocument)), Create61());
        _resources.Add(new DataTemplateKey(typeof(FixedDocumentSequence)), Create62());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), "DocumentViewerToolBarGradient"), Create63());
        _resources.Add("\u011c", Create64());
        _resources.Add(typeof(DocumentViewer), Create65());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), "DocumentGridPageContainerWithBorder"), Create69());
        _resources.Add(Text111, Create71());
        _resources.Add(Text114, Create72());
    }

    /// <summary>Adds the top level resources 25 to 48 to the dictionary.</summary>
    private void Build695()
    {
        _resources.Add(new ComponentResourceKey(typeof(DataGrid), TextDataGridSelectAllButtonStyle), Create73());
        _resources.Add(typeof(DataGrid), Create74());
        _resources.Add(typeof(DataGridColumnHeadersPresenter), Create84());
        _resources.Add(Text127, Create85());
        _resources.Add(Text128, Create86());
        _resources.Add(DataGridColumnHeader.ColumnFloatingHeaderStyleKey, Create87());
        _resources.Add(DataGridColumnHeader.ColumnHeaderDropSeparatorStyleKey, Create88());
        _resources.Add(typeof(DataGridRow), Create89());
        _resources.Add(typeof(DataGridCellsPresenter), Create92());
        _resources.Add(DataGrid.FocusBorderBrushKey, Create93());
        _resources.Add(Text135, Create94());
        _resources.Add(typeof(DataGridCell), Create95());
        _resources.Add(DataGridComboBoxColumn.TextBlockComboBoxStyleKey, Create97());
        _resources.Add(typeof(DataGridColumnHeader), Create98());
        _resources.Add(typeof(DataGridRowHeader), Create99());
        _resources.Add(typeof(DatePicker), Create102());
        _resources.Add(typeof(DatePickerTextBox), Create124());
        _resources.Add(Text204, Create131());
        _resources.Add(Text205, Create132());
        _resources.Add(Text206, Create131());
        _resources.Add(Text207, Create134());
        _resources.Add(Text209, Create135());
        _resources.Add(Text211, Create93());
        _resources.Add(Text212, Create137());
    }

    /// <summary>Adds the top level resources 49 to 72 to the dictionary.</summary>
    private void Build696()
    {
        _resources.Add(Text214, Create138());
        _resources.Add(Text216, Create93());
        _resources.Add(Text217, Create140());
        _resources.Add(Text219, Create141());
        _resources.Add(Text221, Create142());
        _resources.Add(Text223, Create143());
        _resources.Add(Text225, Create144());
        _resources.Add(Text232, Create147());
        _resources.Add(Text233, Create151());
        _resources.Add(Text235, Create155());
        _resources.Add(typeof(Expander), Create159());
        _resources.Add(SystemParameters.FocusVisualStyleKey, Create163());
        _resources.Add("\u0136", Create164());
        _resources.Add("\u0137", Create165());
        _resources.Add(Text241, Create166());
        _resources.Add(Text242, Create167());
        _resources.Add(Text244, Create168());
        _resources.Add(typeof(GridSplitter), Create169());
        _resources.Add(Text246, Create170());
        _resources.Add(typeof(GroupBox), Create171());
        _resources.Add(typeof(GroupItem), Create175());
        _resources.Add(typeof(HeaderedContentControl), Create176());
        _resources.Add(typeof(Hyperlink), Create177());
        _resources.Add(typeof(ItemsControl), Create178());
    }

    /// <summary>Adds the top level resources 73 to 96 to the dictionary.</summary>
    private void Build697()
    {
        _resources.Add(typeof(Label), Create179());
        _resources.Add(Text255, Create180());
        _resources.Add(Text257, Create132());
        _resources.Add(Text258, Create182());
        _resources.Add("\u0145", Create132());
        _resources.Add("\u0146", Create184());
        _resources.Add(Text263, Create132());
        _resources.Add(Text264, Create186());
        _resources.Add(typeof(ListBox), Create187());
        _resources.Add("\u0149", Create189());
        _resources.Add("\u014a", Create189());
        _resources.Add(Text269, Create191());
        _resources.Add(Text271, Create192());
        _resources.Add(Text273, Create193());
        _resources.Add(Text275, Create194());
        _resources.Add(Text277, Create195());
        _resources.Add(Text279, Create196());
        _resources.Add(typeof(ListBoxItem), Create197());
        _resources.Add(GridView.GridViewScrollViewerStyleKey, Create200());
        _resources.Add(Text291, Create205());
        _resources.Add(Text294, Create206());
        _resources.Add(Text296, Create207());
        _resources.Add(Text299, Create208());
        _resources.Add(Text302, Create209());
    }

    /// <summary>Adds the top level resources 97 to 120 to the dictionary.</summary>
    private void Build698()
    {
        _resources.Add(typeof(GridViewColumnHeader), Create210());
        _resources.Add(GridView.GridViewStyleKey, Create215());
        _resources.Add(Text322, Create217());
        _resources.Add(Text324, Create218());
        _resources.Add(Text327, Create219());
        _resources.Add(Text330, Create220());
        _resources.Add(Text333, Create221());
        _resources.Add(GridView.GridViewItemContainerStyleKey, Create222());
        _resources.Add(Text344, Create225());
        _resources.Add(Text346, Create226());
        _resources.Add(Text348, Create227());
        _resources.Add(Text350, Create228());
        _resources.Add("\u015f", Create195());
        _resources.Add("\u0160", Create196());
        _resources.Add(Text354, Create142());
        _resources.Add(Text355, Create193());
        _resources.Add(Text356, Create194());
        _resources.Add(Text357, Create193());
        _resources.Add(Text358, Create194());
        _resources.Add(Text359, Create236());
        _resources.Add(Text361, Create237());
        _resources.Add(typeof(Menu), Create238());
        _resources.Add(Text363, Create239());
        _resources.Add(Text364, Create240());
    }

    /// <summary>Adds the top level resources 121 to 144 to the dictionary.</summary>
    private void Build699()
    {
        _resources.Add(Text366, Create241());
        _resources.Add(Text368, Create242());
        _resources.Add(Text370, Create243());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), "SubmenuContent"), Create244());
        _resources.Add(Text373, Create245());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer), Create246());
        _resources.Add(MenuItem.SeparatorStyleKey, Create249());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextTopLevelItemTemplateKey), Create250());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextTopLevelHeaderTemplateKey), Create254());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextSubmenuItemTemplateKey), Create260());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextSubmenuHeaderTemplateKey), Create264());
        _resources.Add(typeof(MenuItem), Create270());
        _resources.Add(Text398, Create273());
        _resources.Add(Text399, Create274());
        _resources.Add(Text409, Create275());
        _resources.Add(Text416, Create276());
        _resources.Add(Text424, Create277());
        _resources.Add(Text428, Create278());
        _resources.Add(Text433, Create279());
        _resources.Add(Text436, Create280());
        _resources.Add(Text439, Create281());
        _resources.Add(Text442, Create282());
        _resources.Add(Text446, Create283());
        _resources.Add(Text447, Create284());
    }

    /// <summary>Adds the top level resources 145 to 168 to the dictionary.</summary>
    private void Build700()
    {
        _resources.Add(Text455, Create287());
        _resources.Add(Text462, Create293());
        _resources.Add(Text463, Create294());
        _resources.Add(Text468, Create296());
        _resources.Add(Text469, Create298());
        _resources.Add(typeof(NavigationWindow), Create304());
        _resources.Add(typeof(Page), Create305());
        _resources.Add(Text483, Create306());
        _resources.Add(Text485, Create141());
        _resources.Add(Text486, Create140());
        _resources.Add(typeof(ProgressBar), Create309());
        _resources.Add(Text499, Create132());
        _resources.Add(Text500, Create142());
        _resources.Add(Text501, Create227());
        _resources.Add(Text502, Create135());
        _resources.Add(Text503, Create134());
        _resources.Add(Text504, Create227());
        _resources.Add(Text505, Create138());
        _resources.Add(Text506, Create137());
        _resources.Add(Text507, Create227());
        _resources.Add(Text508, Create141());
        _resources.Add(Text509, Create140());
        _resources.Add(Text510, Create142());
        _resources.Add(typeof(RadioButton), Create326());
    }

    /// <summary>Adds the top level resources 169 to 192 to the dictionary.</summary>
    private void Build701()
    {
        _resources.Add(Text517, Create330());
        _resources.Add(typeof(ResizeGrip), Create331());
        _resources.Add(Text526, Create332());
        _resources.Add(Text528, Create332());
        _resources.Add(Text529, Create334());
        _resources.Add(Text531, Create335());
        _resources.Add(Text533, Create336());
        _resources.Add(Text535, Create336());
        _resources.Add(Text536, Create338());
        _resources.Add(Text538, Create339());
        _resources.Add(Text540, Create334());
        _resources.Add(Text541, Create334());
        _resources.Add(Text542, Create334());
        _resources.Add(Text543, Create343());
        _resources.Add(Text544, Create332());
        _resources.Add(Text545, Create332());
        _resources.Add(Text546, Create346());
        _resources.Add("\u0196", Create332());
        _resources.Add(Text549, Create348());
        _resources.Add(Text550, Create349());
        _resources.Add(Text552, Create351());
        _resources.Add(Text554, Create351());
        _resources.Add(typeof(ScrollBar), Create353());
        _resources.Add(typeof(ScrollViewer), Create361());
    }

    /// <summary>Adds the top level resources 193 to 216 to the dictionary.</summary>
    private void Build702()
    {
        _resources.Add(typeof(Separator), Create362());
        _resources.Add(Text571, Create225());
        _resources.Add(Text572, Create364());
        _resources.Add(Text574, Create365());
        _resources.Add(Text576, Create366());
        _resources.Add(Text578, Create367());
        _resources.Add(Text580, Create368());
        _resources.Add(Text582, Create369());
        _resources.Add(Text584, Create225());
        _resources.Add(Text585, Create186());
        _resources.Add(Text586, Create372());
        _resources.Add(Text588, Create373());
        _resources.Add(Text590, Create374());
        _resources.Add(Text593, Create375());
        _resources.Add(Text595, Create376());
        _resources.Add(Text597, Create377());
        _resources.Add(Text610, Create382());
        _resources.Add(Text612, Create383());
        _resources.Add(Text614, Create384());
        _resources.Add(Text616, Create385());
        _resources.Add(typeof(Slider), Create390());
        _resources.Add(typeof(StatusBar), Create391());
        _resources.Add(StatusBar.SeparatorStyleKey, Create392());
        _resources.Add(typeof(StatusBarItem), Create393());
    }

    /// <summary>Adds the top level resources 217 to 240 to the dictionary.</summary>
    private void Build703()
    {
        _resources.Add(Text623, Create394());
        _resources.Add(Text625, Create395());
        _resources.Add(Text627, Create396());
        _resources.Add(Text630, Create397());
        _resources.Add(Text632, Create343());
        _resources.Add(Text633, Create395());
        _resources.Add(Text634, Create332());
        _resources.Add(Text635, Create401());
        _resources.Add(typeof(TabControl), Create402());
        _resources.Add(typeof(TabItem), Create407());
        _resources.Add(Text658, Create132());
        _resources.Add(Text659, Create426());
        _resources.Add(Text661, Create184());
        _resources.Add(Text662, Create369());
        _resources.Add(typeof(TextBoxBase), Create429());
        _resources.Add(typeof(PasswordBox), Create432());
        _resources.Add(typeof(TextBox), Create435());
        _resources.Add(typeof(RichTextBox), Create436());
        _resources.Add(typeof(Thumb), Create439());
        _resources.Add(Text663, Create440());
        _resources.Add(Text665, Create441());
        _resources.Add(Text667, Create442());
        _resources.Add(typeof(ToolTip), Create443());
        _resources.Add(typeof(TreeView), Create444());
    }

    /// <summary>Adds the top level resources 241 to 264 to the dictionary.</summary>
    private void Build704()
    {
        _resources.Add(Text671, Create448());
        _resources.Add(Text673, Create132());
        _resources.Add(Text674, Create450());
        _resources.Add(Text676, Create451());
        _resources.Add(Text678, Create452());
        _resources.Add(Text680, Create453());
        _resources.Add(Text682, Create454());
        _resources.Add(Text684, Create455());
        _resources.Add(Text686, Create456());
        _resources.Add(Text690, Create457());
        _resources.Add(Text693, Create459());
        _resources.Add(typeof(TreeViewItem), Create460());
        _resources.Add(typeof(UserControl), Create465());
        _resources.Add(Text697, Create466());
        _resources.Add(typeof(Window), Create467());
        _resources.Add(Text698, Create468());
        _resources.Add(Text699, Create469());
        _resources.Add(Text700, Create470());
        _resources.Add(Text704, Create475());
        _resources.Add(Text706, Create476());
        _resources.Add(Text729, Create485());
        _resources.Add(Text732, Create494());
        _resources.Add(SystemParameters.NavigationChromeStyleKey, Create495());
        _resources.Add(Text733, Create496());
    }

    /// <summary>Adds the top level resources 265 to 288 to the dictionary.</summary>
    private void Build705()
    {
        _resources.Add(SystemParameters.NavigationChromeDownLevelStyleKey, Create499());
        _resources.Add(Text735, Create500());
        _resources.Add(Text736, Create142());
        _resources.Add(Text737, Create502());
        _resources.Add(Text739, Create503());
        _resources.Add(Text741, Create504());
        _resources.Add(Text743, Create505());
        _resources.Add(Text745, Create506());
        _resources.Add(Text747, Create507());
        _resources.Add(Text749, Create508());
        _resources.Add(Text751, Create509());
        _resources.Add(Text753, Create510());
        _resources.Add(Text755, Create511());
        _resources.Add(typeof(ToggleButton), Create514());
        _resources.Add(typeof(RepeatButton), Create515());
        _resources.Add(typeof(Button), Create516());
        _resources.Add(Text756, Create132());
        _resources.Add(Text757, Create142());
        _resources.Add(Text758, Create227());
        _resources.Add(Text759, Create135());
        _resources.Add(Text760, Create134());
        _resources.Add(Text761, Create227());
        _resources.Add(Text762, Create138());
        _resources.Add(Text763, Create137());
    }

    /// <summary>Adds the top level resources 289 to 312 to the dictionary.</summary>
    private void Build706()
    {
        _resources.Add(Text764, Create227());
        _resources.Add(Text765, Create141());
        _resources.Add(Text766, Create140());
        _resources.Add(Text767, Create142());
        _resources.Add(typeof(CheckBox), Create529());
        _resources.Add("\u00ef", Create535());
        _resources.Add(Text773, Create536());
        _resources.Add(Text774, Create538());
        _resources.Add(Text775, Create364());
        _resources.Add(Text776, Create540());
        _resources.Add(Text778, Create132());
        _resources.Add(Text779, Create182());
        _resources.Add(Text780, Create543());
        _resources.Add(Text781, Create543());
        _resources.Add(Text782, Create545());
        _resources.Add(Text784, Create184());
        _resources.Add(Text785, Create93());
        _resources.Add(Text786, Create132());
        _resources.Add(Text787, Create184());
        _resources.Add(Text788, Create550());
        _resources.Add(Text790, Create184());
        _resources.Add(Text791, Create552());
        _resources.Add(Text793, Create369());
        _resources.Add(Text794, Create93());
    }

    /// <summary>Adds the top level resources 313 to 336 to the dictionary.</summary>
    private void Build707()
    {
        _resources.Add(Text795, Create132());
        _resources.Add(Text796, Create369());
        _resources.Add(Text797, Create557());
        _resources.Add(Text799, Create369());
        _resources.Add(Text800, Create225());
        _resources.Add(Text801, Create186());
        _resources.Add(Text802, Create561());
        _resources.Add(Text804, Create132());
        _resources.Add(Text805, Create561());
        _resources.Add(Text806, Create543());
        _resources.Add(Text807, Create543());
        _resources.Add(Text808, Create566());
        _resources.Add(Text811, Create573());
        _resources.Add(Text819, Create578());
        _resources.Add(typeof(ComboBox), Create583());
        _resources.Add(Text821, Create191());
        _resources.Add(Text822, Create585());
        _resources.Add(Text824, Create193());
        _resources.Add(Text825, Create194());
        _resources.Add(Text826, Create588());
        _resources.Add(Text828, Create589());
        _resources.Add(Text830, Create195());
        _resources.Add(Text831, Create196());
        _resources.Add(Text832, Create194());
    }

    /// <summary>Adds the top level resources 337 to 360 to the dictionary.</summary>
    private void Build708()
    {
        _resources.Add(Text833, Create593());
        _resources.Add(Text835, Create194());
        _resources.Add(typeof(ComboBoxItem), Create595());
        _resources.Add(Text836, Create600());
        _resources.Add(typeof(Frame), Create607());
        _resources.Add(Text841, Create608());
        _resources.Add(Text843, Create196());
        _resources.Add(Text844, Create196());
        _resources.Add(Text845, Create611());
        _resources.Add(Text847, Create612());
        _resources.Add(Text849, Create613());
        _resources.Add(Text851, Create614());
        _resources.Add(Text853, Create614());
        _resources.Add(Text854, Create616());
        _resources.Add(Text856, Create611());
        _resources.Add(Text857, Create608());
        _resources.Add(Text858, Create227());
        _resources.Add(Text859, Create608());
        _resources.Add(Text860, Create608());
        _resources.Add(Text861, Create608());
        _resources.Add(Text862, Create608());
        _resources.Add(Text863, Create624());
        _resources.Add(Text865, Create608());
        _resources.Add(Text866, Create608());
    }

    /// <summary>Adds the top level resources 361 to 376 to the dictionary.</summary>
    private void Build709()
    {
        _resources.Add(Text867, Create627());
        _resources.Add(Text869, Create628());
        _resources.Add(ToolBar.SeparatorStyleKey, Create629());
        _resources.Add(ToolBar.ButtonStyleKey, Create630());
        _resources.Add(ToolBar.ToggleButtonStyleKey, Create633());
        _resources.Add(ToolBar.CheckBoxStyleKey, Create636());
        _resources.Add(ToolBar.RadioButtonStyleKey, Create637());
        _resources.Add(Text873, Create638());
        _resources.Add(ToolBar.ComboBoxStyleKey, Create640());
        _resources.Add(ToolBar.TextBoxStyleKey, Create649());
        _resources.Add(ToolBar.MenuStyleKey, Create651());
        _resources.Add(Text890, Create677());
        _resources.Add(Text894, Create679());
        _resources.Add(Text901, Create683());
        _resources.Add(typeof(ToolBar), Create687());
        _resources.Add(typeof(ToolBarTray), Create693());
    }
}
