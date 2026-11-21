// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Royale/Themes/Royale.NormalColor.xaml.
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

/// <summary>Part 17 of the theme dictionary themes/royale.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class RoyaleNormalColorDictionary
{
    /// <summary>Creates top level resource 271 of the dictionary (line 10050 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create561()
    {
        var style1 = new Style(typeof(ToggleButton));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text698]!));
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
        Create562(path8);
        canvas5.AppendChild(path8);
        Create563(canvas5);
        border4.AppendChild(canvas5);
        var controlTemplate3 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border4 };
        Create564(controlTemplate3);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate3));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 10089 of the XAML).</summary>
    /// <param name="controlTemplate3">The object to add to.</param>
    private void Create564(ControlTemplate controlTemplate3)
    {
        var trigger9 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text669]!, TextBd));
        controlTemplate3.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text669]!, TextBd));
        controlTemplate3.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, (Brush)_resources[Text696]!));
        controlTemplate3.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 272 of the dictionary (line 10111 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create565()
    {
        var style1 = new Style(typeof(ToggleButton));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text702]!));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        var border4 = new FrameworkElementFactory(typeof(Border), TextBd);
        border4.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("0,0,3,3"));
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
        Create566(path8);
        canvas5.AppendChild(path8);
        Create567(canvas5);
        border4.AppendChild(canvas5);
        var controlTemplate3 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border4 };
        Create564(controlTemplate3);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate3));
        return style1;
    }

    /// <summary>Creates top level resource 273 of the dictionary (line 10173 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create569()
    {
        var style1 = new Style(typeof(ToolBar));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text690]!));
        var grid4 = new FrameworkElementFactory(typeof(Grid), TextGrid);
        grid4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,1,1,1"));
        grid4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid5 = new FrameworkElementFactory(typeof(Grid), TextOverflowGrid);
        grid5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        var toggleButton6 = new FrameworkElementFactory(typeof(ToggleButton), "OverflowButton");
        toggleButton6.SetValue(FrameworkElement.FocusVisualStyleProperty, null);
        toggleButton6.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(ToolBar.HasOverflowItemsProperty));
        toggleButton6.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text726]!);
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
        Create570(systemDropShadowChrome8);
        popup7.AppendChild(systemDropShadowChrome8);
        grid5.AppendChild(popup7);
        grid4.AppendChild(grid5);
        Create571(grid4);
        var controlTemplate3 = new ControlTemplate(typeof(ToolBar)) { VisualTree = grid4 };
        Create572(controlTemplate3);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate3));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 10206 of the XAML).</summary>
    /// <param name="systemDropShadowChrome8">The object to add to.</param>
    private void Create570(FrameworkElementFactory systemDropShadowChrome8)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), "ToolBarSubMenuBorder");
        border9.SetValue(Border.BackgroundProperty, (Brush)_resources[Text680]!);
        border9.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text678]!);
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

    /// <summary>Adds more to an object of an earlier method (line 10223 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create571(FrameworkElementFactory grid4)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), "MainPanelBorder");
        border9.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border9.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border9.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border9.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text705]!);
        var dockPanel10 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel10.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        dockPanel10.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var thumb11 = new FrameworkElementFactory(typeof(Thumb), TextToolBarThumb);
        thumb11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text722]!);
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

    /// <summary>Adds more to an object of an earlier method (line 10250 of the XAML).</summary>
    /// <param name="controlTemplate3">The object to add to.</param>
    private void Create572(ControlTemplate controlTemplate3)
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
        trigger13.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text733]!, "OverflowButton"));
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
        Create573(trigger13);
        controlTemplate3.Triggers.Add(trigger13);
        Create574(controlTemplate3);
    }

    /// <summary>Adds more to an object of an earlier method (line 10322 of the XAML).</summary>
    /// <param name="trigger13">The object to add to.</param>
    private void Create573(Trigger trigger13)
    {
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,0,11"), "MainPanelBorder"));
        trigger13.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text695]!));
    }

    /// <summary>Creates top level resource 274 of the dictionary (line 10339 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create575()
    {
        var style1 = new Style(typeof(ToolBarTray));
        style1.Setters.Add(new Setter(ToolBarTray.BackgroundProperty, (Brush)_resources[Text686]!));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(ToolBarTray.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        return style1;
    }

    /// <summary>Adds the top level resources 1 to 24 to the dictionary.</summary>
    private void Build576()
    {
        _resources.Add(Text0, Create1());
        _resources.Add(Text32, Create2());
        _resources.Add(Text10, Create3());
        _resources.Add(Text122, Create4());
        _resources.Add(typeof(ToggleButton), Create6());
        _resources.Add(typeof(RepeatButton), Create7());
        _resources.Add(typeof(Button), Create8());
        _resources.Add(typeof(Calendar), Create9());
        _resources.Add(typeof(CalendarItem), Create11());
        _resources.Add(typeof(CalendarDayButton), Create36());
        _resources.Add(typeof(CalendarButton), Create46());
        _resources.Add(Text89, Create53());
        _resources.Add(Text91, Create54());
        _resources.Add("\u00db", Create55());
        _resources.Add("\u00dc", Create54());
        _resources.Add(Text95, Create57());
        _resources.Add(Text97, Create58());
        _resources.Add(typeof(CheckBox), Create59());
        _resources.Add(new DataTemplateKey(typeof(CollectionViewGroup)), Create61());
        _resources.Add(Text103, Create62());
        _resources.Add(typeof(ComboBoxItem), Create63());
        _resources.Add(typeof(ContentControl), Create66());
        _resources.Add(typeof(ContextMenu), Create67());
        _resources.Add(typeof(FlowDocument), Create71());
    }

    /// <summary>Adds the top level resources 25 to 48 to the dictionary.</summary>
    private void Build577()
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
        _resources.Add(Text131, Create90());
        _resources.Add(Text134, Create91());
        _resources.Add(new ComponentResourceKey(typeof(DataGrid), TextDataGridSelectAllButtonStyle), Create92());
        _resources.Add(typeof(DataGrid), Create93());
        _resources.Add(typeof(DataGridColumnHeadersPresenter), Create103());
        _resources.Add(Text147, Create104());
        _resources.Add(Text148, Create105());
        _resources.Add(DataGridColumnHeader.ColumnFloatingHeaderStyleKey, Create106());
        _resources.Add(DataGridColumnHeader.ColumnHeaderDropSeparatorStyleKey, Create107());
        _resources.Add(typeof(DataGridRow), Create108());
    }

    /// <summary>Adds the top level resources 49 to 72 to the dictionary.</summary>
    private void Build578()
    {
        _resources.Add(typeof(DataGridCellsPresenter), Create111());
        _resources.Add(DataGrid.FocusBorderBrushKey, Create112());
        _resources.Add(Text154, Create113());
        _resources.Add(typeof(DataGridCell), Create114());
        _resources.Add(DataGridComboBoxColumn.TextBlockComboBoxStyleKey, Create116());
        _resources.Add(typeof(DataGridColumnHeader), Create117());
        _resources.Add(typeof(DataGridRowHeader), Create118());
        _resources.Add(typeof(DatePicker), Create121());
        _resources.Add(typeof(DatePickerTextBox), Create143());
        _resources.Add(Text221, Create150());
        _resources.Add("\u00ef", Create151());
        _resources.Add(Text224, Create152());
        _resources.Add(Text235, Create156());
        _resources.Add(Text237, Create161());
        _resources.Add(Text239, Create166());
        _resources.Add(typeof(Expander), Create171());
        _resources.Add(SystemParameters.FocusVisualStyleKey, Create175());
        _resources.Add("\u00f4", Create176());
        _resources.Add("\u00f5", Create177());
        _resources.Add(Text245, Create178());
        _resources.Add(typeof(GridSplitter), Create179());
        _resources.Add(Text247, Create180());
        _resources.Add(Text249, Create181());
        _resources.Add(Text251, Create182());
    }

    /// <summary>Adds the top level resources 73 to 96 to the dictionary.</summary>
    private void Build579()
    {
        _resources.Add(typeof(GroupBox), Create183());
        _resources.Add(typeof(GroupItem), Create187());
        _resources.Add(typeof(HeaderedContentControl), Create188());
        _resources.Add(typeof(Hyperlink), Create189());
        _resources.Add(typeof(ItemsControl), Create190());
        _resources.Add(typeof(Label), Create191());
        _resources.Add(Text258, Create192());
        _resources.Add(typeof(ListBox), Create193());
        _resources.Add(Text260, Create62());
        _resources.Add(typeof(ListBoxItem), Create196());
        _resources.Add(GridView.GridViewScrollViewerStyleKey, Create199());
        _resources.Add(Text269, Create204());
        _resources.Add(Text270, Create205());
        _resources.Add(Text272, Create206());
        _resources.Add(typeof(GridViewColumnHeader), Create207());
        _resources.Add(GridView.GridViewStyleKey, Create211());
        _resources.Add(GridView.GridViewItemContainerStyleKey, Create213());
        _resources.Add(typeof(Menu), Create214());
        _resources.Add(Text286, Create215());
        _resources.Add(Text287, Create216());
        _resources.Add(Text289, Create217());
        _resources.Add(Text291, Create218());
        _resources.Add(Text293, Create219());
        _resources.Add(Text300, Create220());
    }

    /// <summary>Adds the top level resources 97 to 120 to the dictionary.</summary>
    private void Build580()
    {
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer), Create223());
        _resources.Add(MenuItem.SeparatorStyleKey, Create226());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), "SubmenuContent"), Create227());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextTopLevelItemTemplateKey), Create228());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextTopLevelHeaderTemplateKey), Create230());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextSubmenuItemTemplateKey), Create234());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextSubmenuHeaderTemplateKey), Create238());
        _resources.Add(typeof(MenuItem), Create243());
        _resources.Add(Text327, Create246());
        _resources.Add(Text328, Create247());
        _resources.Add(Text338, Create248());
        _resources.Add(Text345, Create249());
        _resources.Add(Text353, Create250());
        _resources.Add(Text357, Create251());
        _resources.Add(Text362, Create252());
        _resources.Add(Text365, Create253());
        _resources.Add(Text368, Create254());
        _resources.Add(Text371, Create255());
        _resources.Add(Text375, Create256());
        _resources.Add(Text376, Create257());
        _resources.Add(Text385, Create260());
        _resources.Add(Text392, Create266());
        _resources.Add(Text393, Create267());
        _resources.Add(Text398, Create269());
    }

    /// <summary>Adds the top level resources 121 to 144 to the dictionary.</summary>
    private void Build581()
    {
        _resources.Add(Text399, Create271());
        _resources.Add(typeof(NavigationWindow), Create277());
        _resources.Add(typeof(Page), Create278());
        _resources.Add(Text414, Create279());
        _resources.Add(typeof(ProgressBar), Create280());
        _resources.Add(typeof(RadioButton), Create282());
        _resources.Add(Text427, Create180());
        _resources.Add(typeof(ResizeGrip), Create284());
        _resources.Add(Text431, Create285());
        _resources.Add(Text437, Create286());
        _resources.Add(Text441, Create287());
        _resources.Add(Text443, Create288());
        _resources.Add(Text444, Create289());
        _resources.Add(Text445, Create290());
        _resources.Add(Text447, Create291());
        _resources.Add(Text448, Create292());
        _resources.Add(typeof(ScrollBar), Create293());
        _resources.Add(typeof(ScrollViewer), Create302());
        _resources.Add(typeof(Separator), Create303());
        _resources.Add(Text450, Create304());
        _resources.Add(Text453, Create305());
        _resources.Add(Text454, Create306());
        _resources.Add(Text459, Create307());
        _resources.Add(Text460, Create308());
    }

    /// <summary>Adds the top level resources 145 to 168 to the dictionary.</summary>
    private void Build582()
    {
        _resources.Add(Text462, Create309());
        _resources.Add(Text464, Create310());
        _resources.Add(Text466, Create311());
        _resources.Add(Text468, Create312());
        _resources.Add(Text470, Create313());
        _resources.Add(Text472, Create314());
        _resources.Add(Text474, Create315());
        _resources.Add(Text478, Create316());
        _resources.Add(Text481, Create317());
        _resources.Add(Text483, Create318());
        _resources.Add(Text484, Create319());
        _resources.Add(Text485, Create320());
        _resources.Add(Text486, Create321());
        _resources.Add(Text487, Create322());
        _resources.Add(Text490, Create323());
        _resources.Add(Text493, Create324());
        _resources.Add(Text494, Create325());
        _resources.Add(Text495, Create326());
        _resources.Add(Text498, Create327());
        _resources.Add(Text501, Create328());
        _resources.Add(Text502, Create329());
        _resources.Add(Text504, Create330());
        _resources.Add(Text505, Create331());
        _resources.Add(Text515, Create334());
    }

    /// <summary>Adds the top level resources 169 to 192 to the dictionary.</summary>
    private void Build583()
    {
        _resources.Add(Text517, Create338());
        _resources.Add(Text518, Create341());
        _resources.Add(Text520, Create342());
        _resources.Add(Text521, Create343());
        _resources.Add(Text522, Create344());
        _resources.Add(Text523, Create345());
        _resources.Add(Text524, Create346());
        _resources.Add(Text525, Create347());
        _resources.Add(Text526, Create348());
        _resources.Add(Text527, Create349());
        _resources.Add(Text528, Create350());
        _resources.Add(Text529, Create351());
        _resources.Add(Text530, Create352());
        _resources.Add(Text531, Create353());
        _resources.Add(Text532, Create354());
        _resources.Add(Text533, Create329());
        _resources.Add(Text534, Create356());
        _resources.Add(Text535, Create357());
        _resources.Add(Text537, Create361());
        _resources.Add(Text538, Create365());
        _resources.Add(typeof(Slider), Create369());
        _resources.Add(typeof(StatusBar), Create379());
        _resources.Add(StatusBar.SeparatorStyleKey, Create380());
        _resources.Add(typeof(StatusBarItem), Create381());
    }

    /// <summary>Adds the top level resources 193 to 216 to the dictionary.</summary>
    private void Build584()
    {
        _resources.Add(Text552, Create382());
        _resources.Add(Text555, Create383());
        _resources.Add(Text556, Create384());
        _resources.Add("\u0153", Create385());
        _resources.Add(Text558, Create386());
        _resources.Add(Text560, Create387());
        _resources.Add(typeof(TabControl), Create388());
        _resources.Add(Text576, Create394());
        _resources.Add(Text578, Create395());
        _resources.Add(Text580, Create396());
        _resources.Add(Text582, Create397());
        _resources.Add(Text583, Create398());
        _resources.Add(Text584, Create399());
        _resources.Add(Text586, Create400());
        _resources.Add(Text588, Create399());
        _resources.Add(Text589, Create400());
        _resources.Add(typeof(TabItem), Create403());
        _resources.Add(typeof(TextBoxBase), Create408());
        _resources.Add(typeof(TextBox), Create410());
        _resources.Add(typeof(RichTextBox), Create411());
        _resources.Add(typeof(PasswordBox), Create414());
        _resources.Add(typeof(Thumb), Create416());
        _resources.Add(typeof(ToolTip), Create417());
        _resources.Add(typeof(TreeView), Create419());
    }

    /// <summary>Adds the top level resources 217 to 240 to the dictionary.</summary>
    private void Build585()
    {
        _resources.Add(Text602, Create422());
        _resources.Add(Text608, Create424());
        _resources.Add(typeof(TreeViewItem), Create425());
        _resources.Add(typeof(UserControl), Create430());
        _resources.Add(Text612, Create431());
        _resources.Add(typeof(Window), Create432());
        _resources.Add(Text613, Create433());
        _resources.Add(Text614, Create434());
        _resources.Add(Text615, Create435());
        _resources.Add(Text619, Create440());
        _resources.Add(Text621, Create441());
        _resources.Add(Text640, Create450());
        _resources.Add(Text643, Create459());
        _resources.Add(SystemParameters.NavigationChromeStyleKey, Create460());
        _resources.Add(Text644, Create461());
        _resources.Add(SystemParameters.NavigationChromeDownLevelStyleKey, Create464());
        _resources.Add(Text646, Create465());
        _resources.Add(Text648, Create466());
        _resources.Add(Text649, Create468());
        _resources.Add(Text651, Create469());
        _resources.Add(typeof(ComboBox), Create474());
        _resources.Add(Text656, Create482());
        _resources.Add(typeof(Frame), Create489());
        _resources.Add(Text661, Create490());
    }

    /// <summary>Adds the top level resources 241 to 264 to the dictionary.</summary>
    private void Build586()
    {
        _resources.Add(Text663, Create491());
        _resources.Add(Text665, Create492());
        _resources.Add(Text667, Create493());
        _resources.Add(Text669, Create494());
        _resources.Add(Text671, Create490());
        _resources.Add(Text672, Create496());
        _resources.Add(Text674, Create497());
        _resources.Add(Text676, Create498());
        _resources.Add(Text678, Create499());
        _resources.Add(Text680, Create500());
        _resources.Add(Text682, Create496());
        _resources.Add(Text683, Create502());
        _resources.Add(Text686, Create503());
        _resources.Add(Text690, Create504());
        _resources.Add(Text695, Create505());
        _resources.Add(Text696, Create506());
        _resources.Add(Text698, Create507());
        _resources.Add(Text702, Create508());
        _resources.Add(Text703, Create509());
        _resources.Add(Text705, Create510());
        _resources.Add(ToolBar.SeparatorStyleKey, Create511());
        _resources.Add(ToolBar.ButtonStyleKey, Create512());
        _resources.Add(ToolBar.ToggleButtonStyleKey, Create515());
        _resources.Add(ToolBar.CheckBoxStyleKey, Create518());
    }

    /// <summary>Adds the top level resources 265 to 274 to the dictionary.</summary>
    private void Build587()
    {
        _resources.Add(ToolBar.RadioButtonStyleKey, Create519());
        _resources.Add(Text708, Create520());
        _resources.Add(ToolBar.ComboBoxStyleKey, Create522());
        _resources.Add(ToolBar.TextBoxStyleKey, Create531());
        _resources.Add(ToolBar.MenuStyleKey, Create533());
        _resources.Add(Text722, Create559());
        _resources.Add(Text726, Create561());
        _resources.Add(Text733, Create565());
        _resources.Add(typeof(ToolBar), Create569());
        _resources.Add(typeof(ToolBarTray), Create575());
    }
}
