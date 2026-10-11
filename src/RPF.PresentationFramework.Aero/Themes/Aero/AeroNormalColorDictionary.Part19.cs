// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero/themes/Aero.NormalColor.xaml.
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

/// <summary>Part 19 of the theme dictionary themes/aero.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class AeroNormalColorDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 10652 of the XAML).</summary>
    /// <param name="controlTemplate3">The object to add to.</param>
    private void Create595(ControlTemplate controlTemplate3)
    {
        var trigger9 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text771]!, TextBd));
        controlTemplate3.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text771]!, TextBd));
        controlTemplate3.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, (Brush)_resources[Text790]!));
        controlTemplate3.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 291 of the dictionary (line 10674 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create596()
    {
        var style1 = new Style(typeof(ToggleButton));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text795]!));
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
        Create597(path8);
        canvas5.AppendChild(path8);
        Create598(canvas5);
        border4.AppendChild(canvas5);
        var controlTemplate3 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border4 };
        Create595(controlTemplate3);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate3));
        return style1;
    }

    /// <summary>Creates top level resource 292 of the dictionary (line 10736 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create600()
    {
        var style1 = new Style(typeof(ToolBar));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text788]!));
        var grid4 = new FrameworkElementFactory(typeof(Grid), TextGrid);
        grid4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,1,1,1"));
        grid4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid5 = new FrameworkElementFactory(typeof(Grid), TextOverflowGrid);
        grid5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        var toggleButton6 = new FrameworkElementFactory(typeof(ToggleButton), "OverflowButton");
        toggleButton6.SetValue(FrameworkElement.FocusVisualStyleProperty, null);
        toggleButton6.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(ToolBar.HasOverflowItemsProperty));
        toggleButton6.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text819]!);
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
        Create601(systemDropShadowChrome8);
        popup7.AppendChild(systemDropShadowChrome8);
        grid5.AppendChild(popup7);
        grid4.AppendChild(grid5);
        Create602(grid4);
        var controlTemplate3 = new ControlTemplate(typeof(ToolBar)) { VisualTree = grid4 };
        Create603(controlTemplate3);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate3));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 10769 of the XAML).</summary>
    /// <param name="systemDropShadowChrome8">The object to add to.</param>
    private void Create601(FrameworkElementFactory systemDropShadowChrome8)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), "ToolBarSubMenuBorder");
        border9.SetValue(Border.BackgroundProperty, (Brush)_resources[Text781]!);
        border9.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text779]!);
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

    /// <summary>Adds more to an object of an earlier method (line 10786 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create602(FrameworkElementFactory grid4)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), "MainPanelBorder");
        border9.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border9.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border9.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border9.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text798]!);
        var dockPanel10 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel10.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        dockPanel10.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var thumb11 = new FrameworkElementFactory(typeof(Thumb), TextToolBarThumb);
        thumb11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text815]!);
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

    /// <summary>Adds more to an object of an earlier method (line 10813 of the XAML).</summary>
    /// <param name="controlTemplate3">The object to add to.</param>
    private void Create603(ControlTemplate controlTemplate3)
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
        trigger13.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text826]!, "OverflowButton"));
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
        Create604(trigger13);
        controlTemplate3.Triggers.Add(trigger13);
        Create605(controlTemplate3);
    }

    /// <summary>Adds more to an object of an earlier method (line 10885 of the XAML).</summary>
    /// <param name="trigger13">The object to add to.</param>
    private void Create604(Trigger trigger13)
    {
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,0,11"), "MainPanelBorder"));
        trigger13.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text789]!));
    }

    /// <summary>Creates top level resource 293 of the dictionary (line 10902 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create606()
    {
        var style1 = new Style(typeof(ToolBarTray));
        style1.Setters.Add(new Setter(ToolBarTray.BackgroundProperty, (Brush)_resources[Text786]!));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(ToolBarTray.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        return style1;
    }

    /// <summary>Adds the top level resources 1 to 24 to the dictionary.</summary>
    private void Build607()
    {
        _resources.Add(Text0, Create1());
        _resources.Add(Text3, Create2());
        _resources.Add(Text10, Create3());
        _resources.Add(Text122, Create4());
        _resources.Add(typeof(ToggleButton), Create7());
        _resources.Add(typeof(RepeatButton), Create8());
        _resources.Add(typeof(Button), Create9());
        _resources.Add(typeof(Calendar), Create10());
        _resources.Add(typeof(CalendarItem), Create12());
        _resources.Add(typeof(CalendarDayButton), Create37());
        _resources.Add(typeof(CalendarButton), Create47());
        _resources.Add(Text93, Create54());
        _resources.Add(Text95, Create55());
        _resources.Add("\u00db", Create56());
        _resources.Add("\u00dc", Create55());
        _resources.Add(Text99, Create58());
        _resources.Add(Text101, Create59());
        _resources.Add(typeof(CheckBox), Create60());
        _resources.Add(new DataTemplateKey(typeof(CollectionViewGroup)), Create62());
        _resources.Add(Text106, Create63());
        _resources.Add(typeof(ComboBoxItem), Create64());
        _resources.Add(typeof(ContentControl), Create67());
        _resources.Add(typeof(ContextMenu), Create68());
        _resources.Add(typeof(FlowDocument), Create73());
    }

    /// <summary>Adds the top level resources 25 to 48 to the dictionary.</summary>
    private void Build608()
    {
        _resources.Add(typeof(TextBlock), Create74());
        _resources.Add(typeof(Bold), Create75());
        _resources.Add(typeof(Italic), Create76());
        _resources.Add(typeof(Underline), Create77());
        _resources.Add(typeof(Paragraph), Create78());
        _resources.Add(typeof(List), Create79());
        _resources.Add(typeof(Floater), Create80());
        _resources.Add(new DataTemplateKey(typeof(FlowDocument)), Create81());
        _resources.Add(new DataTemplateKey(typeof(FixedDocument)), Create82());
        _resources.Add(new DataTemplateKey(typeof(FixedDocumentSequence)), Create83());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), "DocumentViewerToolBarGradient"), Create84());
        _resources.Add("\u00e7", Create85());
        _resources.Add(typeof(DocumentViewer), Create86());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), "DocumentGridPageContainerWithBorder"), Create90());
        _resources.Add(Text138, Create92());
        _resources.Add(Text141, Create93());
        _resources.Add(new ComponentResourceKey(typeof(DataGrid), TextDataGridSelectAllButtonStyle), Create94());
        _resources.Add(typeof(DataGrid), Create95());
        _resources.Add(typeof(DataGridColumnHeadersPresenter), Create105());
        _resources.Add(Text154, Create106());
        _resources.Add(Text155, Create107());
        _resources.Add(DataGridColumnHeader.ColumnFloatingHeaderStyleKey, Create108());
        _resources.Add(DataGridColumnHeader.ColumnHeaderDropSeparatorStyleKey, Create109());
        _resources.Add(typeof(DataGridRow), Create110());
    }

    /// <summary>Adds the top level resources 49 to 72 to the dictionary.</summary>
    private void Build609()
    {
        _resources.Add(typeof(DataGridCellsPresenter), Create113());
        _resources.Add(DataGrid.FocusBorderBrushKey, Create114());
        _resources.Add(Text162, Create115());
        _resources.Add(typeof(DataGridCell), Create116());
        _resources.Add(DataGridComboBoxColumn.TextBlockComboBoxStyleKey, Create118());
        _resources.Add(typeof(DataGridColumnHeader), Create119());
        _resources.Add(typeof(DataGridRowHeader), Create120());
        _resources.Add(typeof(DatePicker), Create123());
        _resources.Add(typeof(DatePickerTextBox), Create145());
        _resources.Add("\u00f0", Create152());
        _resources.Add("\u00f1", Create153());
        _resources.Add("\u00f2", Create154());
        _resources.Add(Text240, Create155());
        _resources.Add(Text242, Create156());
        _resources.Add(Text243, Create157());
        _resources.Add(Text245, Create158());
        _resources.Add(Text247, Create156());
        _resources.Add(Text248, Create160());
        _resources.Add(Text250, Create161());
        _resources.Add(Text252, Create156());
        _resources.Add(Text253, Create163());
        _resources.Add(Text255, Create155());
        _resources.Add(Text256, Create156());
        _resources.Add(Text257, Create157());
    }

    /// <summary>Adds the top level resources 73 to 96 to the dictionary.</summary>
    private void Build610()
    {
        _resources.Add(Text258, Create167());
        _resources.Add(Text259, Create168());
        _resources.Add(Text265, Create171());
        _resources.Add(Text266, Create175());
        _resources.Add(Text268, Create179());
        _resources.Add(typeof(Expander), Create183());
        _resources.Add(SystemParameters.FocusVisualStyleKey, Create187());
        _resources.Add("\u0104", Create188());
        _resources.Add("\u0105", Create189());
        _resources.Add(Text274, Create190());
        _resources.Add(typeof(GridSplitter), Create191());
        _resources.Add(Text276, Create192());
        _resources.Add(typeof(GroupBox), Create193());
        _resources.Add(typeof(GroupItem), Create197());
        _resources.Add(typeof(HeaderedContentControl), Create198());
        _resources.Add(typeof(Hyperlink), Create199());
        _resources.Add(typeof(ItemsControl), Create200());
        _resources.Add(typeof(Label), Create201());
        _resources.Add(Text285, Create202());
        _resources.Add(typeof(ListBox), Create203());
        _resources.Add(Text287, Create63());
        _resources.Add(typeof(ListBoxItem), Create206());
        _resources.Add(GridView.GridViewScrollViewerStyleKey, Create209());
        _resources.Add(Text297, Create214());
    }

    /// <summary>Adds the top level resources 97 to 120 to the dictionary.</summary>
    private void Build611()
    {
        _resources.Add(Text300, Create215());
        _resources.Add(Text302, Create216());
        _resources.Add(Text305, Create217());
        _resources.Add(Text308, Create218());
        _resources.Add(typeof(GridViewColumnHeader), Create219());
        _resources.Add(GridView.GridViewStyleKey, Create224());
        _resources.Add(Text327, Create226());
        _resources.Add(Text329, Create227());
        _resources.Add(Text332, Create228());
        _resources.Add(Text335, Create229());
        _resources.Add(Text338, Create230());
        _resources.Add(GridView.GridViewItemContainerStyleKey, Create231());
        _resources.Add(Text349, Create234());
        _resources.Add(typeof(Menu), Create235());
        _resources.Add(Text353, Create236());
        _resources.Add(Text354, Create237());
        _resources.Add(Text356, Create238());
        _resources.Add(Text358, Create239());
        _resources.Add(Text360, Create240());
        _resources.Add(Text362, Create241());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), "SubmenuContent"), Create242());
        _resources.Add(Text366, Create243());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer), Create246());
        _resources.Add(Text376, Create249());
    }

    /// <summary>Adds the top level resources 121 to 144 to the dictionary.</summary>
    private void Build612()
    {
        _resources.Add(Text379, Create250());
        _resources.Add(MenuItem.SeparatorStyleKey, Create251());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextTopLevelItemTemplateKey), Create252());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextTopLevelHeaderTemplateKey), Create256());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextSubmenuItemTemplateKey), Create263());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextSubmenuHeaderTemplateKey), Create270());
        _resources.Add(typeof(MenuItem), Create281());
        _resources.Add(Text419, Create283());
        _resources.Add(Text420, Create284());
        _resources.Add(Text430, Create285());
        _resources.Add(Text437, Create286());
        _resources.Add(Text445, Create287());
        _resources.Add(Text449, Create288());
        _resources.Add(Text454, Create289());
        _resources.Add(Text457, Create290());
        _resources.Add(Text460, Create291());
        _resources.Add(Text463, Create292());
        _resources.Add(Text467, Create293());
        _resources.Add(Text468, Create294());
        _resources.Add(Text476, Create297());
        _resources.Add(Text483, Create303());
        _resources.Add(Text484, Create304());
        _resources.Add(Text489, Create306());
        _resources.Add(Text490, Create308());
    }

    /// <summary>Adds the top level resources 145 to 168 to the dictionary.</summary>
    private void Build613()
    {
        _resources.Add(typeof(NavigationWindow), Create314());
        _resources.Add(typeof(Page), Create315());
        _resources.Add(Text503, Create316());
        _resources.Add(Text506, Create317());
        _resources.Add(Text509, Create318());
        _resources.Add(Text511, Create319());
        _resources.Add(Text512, Create320());
        _resources.Add(Text514, Create321());
        _resources.Add(Text518, Create322());
        _resources.Add(Text519, Create323());
        _resources.Add(Text521, Create324());
        _resources.Add(Text525, Create325());
        _resources.Add(Text526, Create326());
        _resources.Add(typeof(ProgressBar), Create327());
        _resources.Add(typeof(RadioButton), Create334());
        _resources.Add(Text548, Create335());
        _resources.Add(typeof(ResizeGrip), Create336());
        _resources.Add(Text557, Create58());
        _resources.Add(Text558, Create338());
        _resources.Add(Text562, Create339());
        _resources.Add(Text563, Create340());
        _resources.Add(Text564, Create341());
        _resources.Add(Text565, Create342());
        _resources.Add(Text566, Create342());
    }

    /// <summary>Adds the top level resources 169 to 192 to the dictionary.</summary>
    private void Build614()
    {
        _resources.Add(typeof(ScrollBar), Create344());
        _resources.Add(typeof(ScrollViewer), Create354());
        _resources.Add(typeof(Separator), Create355());
        _resources.Add(Text569, Create356());
        _resources.Add(Text571, Create357());
        _resources.Add("\u0144", Create358());
        _resources.Add(Text575, Create359());
        _resources.Add(Text577, Create360());
        _resources.Add(Text579, Create361());
        _resources.Add(Text581, Create362());
        _resources.Add(Text583, Create363());
        _resources.Add(Text586, Create364());
        _resources.Add(Text587, Create365());
        _resources.Add(Text588, Create366());
        _resources.Add(Text589, Create367());
        _resources.Add(Text593, Create368());
        _resources.Add(Text594, Create369());
        _resources.Add(Text595, Create370());
        _resources.Add(Text596, Create371());
        _resources.Add(Text598, Create372());
        _resources.Add(Text602, Create373());
        _resources.Add(Text603, Create374());
        _resources.Add(Text604, Create375());
        _resources.Add(Text605, Create376());
    }

    /// <summary>Adds the top level resources 193 to 216 to the dictionary.</summary>
    private void Build615()
    {
        _resources.Add(Text607, Create377());
        _resources.Add(Text609, Create378());
        _resources.Add(Text611, Create379());
        _resources.Add(Text612, Create380());
        _resources.Add(Text617, Create382());
        _resources.Add(Text618, Create385());
        _resources.Add(Text619, Create388());
        _resources.Add(Text620, Create389());
        _resources.Add(Text621, Create392());
        _resources.Add(Text622, Create395());
        _resources.Add(typeof(Slider), Create398());
        _resources.Add(typeof(StatusBar), Create408());
        _resources.Add(StatusBar.SeparatorStyleKey, Create409());
        _resources.Add(typeof(StatusBarItem), Create410());
        _resources.Add(Text638, Create411());
        _resources.Add(typeof(TabControl), Create412());
        _resources.Add(Text654, Create417());
        _resources.Add(Text656, Create418());
        _resources.Add(Text661, Create419());
        _resources.Add(Text662, Create58());
        _resources.Add(Text663, Create371());
        _resources.Add(Text664, Create422());
        _resources.Add(typeof(TabItem), Create423());
        _resources.Add(Text675, Create427());
    }

    /// <summary>Adds the top level resources 217 to 240 to the dictionary.</summary>
    private void Build616()
    {
        _resources.Add(typeof(TextBoxBase), Create428());
        _resources.Add(typeof(TextBox), Create430());
        _resources.Add(typeof(RichTextBox), Create431());
        _resources.Add(typeof(PasswordBox), Create434());
        _resources.Add(typeof(Thumb), Create436());
        _resources.Add(Text681, Create437());
        _resources.Add(typeof(ToolTip), Create438());
        _resources.Add(typeof(TreeView), Create440());
        _resources.Add(Text687, Create444());
        _resources.Add(Text689, Create156());
        _resources.Add(Text690, Create446());
        _resources.Add(Text692, Create156());
        _resources.Add(Text693, Create448());
        _resources.Add(Text695, Create449());
        _resources.Add(Text697, Create448());
        _resources.Add(Text698, Create449());
        _resources.Add(Text699, Create452());
        _resources.Add(Text703, Create453());
        _resources.Add(Text706, Create455());
        _resources.Add(typeof(TreeViewItem), Create456());
        _resources.Add(typeof(UserControl), Create461());
        _resources.Add(Text709, Create462());
        _resources.Add(typeof(Window), Create463());
        _resources.Add(Text710, Create464());
    }

    /// <summary>Adds the top level resources 241 to 264 to the dictionary.</summary>
    private void Build617()
    {
        _resources.Add(Text711, Create465());
        _resources.Add(Text712, Create466());
        _resources.Add(Text715, Create471());
        _resources.Add(Text717, Create472());
        _resources.Add(Text736, Create481());
        _resources.Add(Text739, Create490());
        _resources.Add(SystemParameters.NavigationChromeStyleKey, Create491());
        _resources.Add(Text740, Create492());
        _resources.Add(SystemParameters.NavigationChromeDownLevelStyleKey, Create495());
        _resources.Add(Text742, Create496());
        _resources.Add(Text744, Create497());
        _resources.Add(Text745, Create499());
        _resources.Add(Text747, Create500());
        _resources.Add(Text750, Create502());
        _resources.Add(Text751, Create503());
        _resources.Add(typeof(ComboBox), Create508());
        _resources.Add(Text758, Create513());
        _resources.Add(typeof(Frame), Create520());
        _resources.Add(Text763, Create521());
        _resources.Add(Text765, Create522());
        _resources.Add(Text767, Create523());
        _resources.Add(Text769, Create524());
        _resources.Add(Text771, Create525());
        _resources.Add(Text773, Create526());
    }

    /// <summary>Adds the top level resources 265 to 288 to the dictionary.</summary>
    private void Build618()
    {
        _resources.Add(Text775, Create527());
        _resources.Add(Text777, Create521());
        _resources.Add(Text778, Create526());
        _resources.Add(Text779, Create530());
        _resources.Add(Text781, Create531());
        _resources.Add(Text783, Create527());
        _resources.Add(Text784, Create533());
        _resources.Add(Text786, Create534());
        _resources.Add(Text788, Create535());
        _resources.Add(Text789, Create536());
        _resources.Add(Text790, Create537());
        _resources.Add(Text792, Create538());
        _resources.Add(Text795, Create539());
        _resources.Add(Text796, Create540());
        _resources.Add(Text798, Create541());
        _resources.Add(ToolBar.SeparatorStyleKey, Create542());
        _resources.Add(ToolBar.ButtonStyleKey, Create543());
        _resources.Add(ToolBar.ToggleButtonStyleKey, Create546());
        _resources.Add(ToolBar.CheckBoxStyleKey, Create549());
        _resources.Add(ToolBar.RadioButtonStyleKey, Create550());
        _resources.Add(Text801, Create551());
        _resources.Add(ToolBar.ComboBoxStyleKey, Create553());
        _resources.Add(ToolBar.TextBoxStyleKey, Create562());
        _resources.Add(ToolBar.MenuStyleKey, Create564());
    }

    /// <summary>Adds the top level resources 289 to 293 to the dictionary.</summary>
    private void Build619()
    {
        _resources.Add(Text815, Create590());
        _resources.Add(Text819, Create592());
        _resources.Add(Text826, Create596());
        _resources.Add(typeof(ToolBar), Create600());
        _resources.Add(typeof(ToolBarTray), Create606());
    }
}
