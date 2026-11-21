// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Classic/Themes/Classic.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 15 of the theme dictionary themes/classic: instance methods that create its resources.</summary>
internal sealed partial class ClassicDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 7727 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create403(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text499]!, TextBorder));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = UIElement.IsKeyboardFocusWithinProperty, Value = true };
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text499]!, TextBorder));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 183 of the dictionary (line 7746 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create404()
    {
        var style1 = new Style(typeof(Menu));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.MenuFontFamilyKey)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.MenuFontSizeKey)));
        style1.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.MenuFontStyleKey)));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.MenuFontWeightKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey)));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Continue));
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
        style1.Resources.Add(MenuItem.SeparatorStyleKey, Create405());
        style1.Resources.Add(typeof(MenuItem), Create406());
        return style1;
    }

    /// <summary>Creates a resource of a local dictionary (line 7776 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create405()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text495]!));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, 1.0));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,1,0,0")));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.MinWidthProperty, Double24);
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition4.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid3.AppendChild(columnDefinition5);
        var border6 = new FrameworkElementFactory(typeof(Border));
        border6.SetValue(Grid.ColumnProperty, 1);
        border6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("8,0,0,0"));
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border6.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        grid3.AppendChild(border6);
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates a resource of a local dictionary (line 7797 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create406()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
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
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,1,0,0")));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("8,3,8,3")));
        style1.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        Create407(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid3 };
        Create410(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create411(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7825 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create407(FrameworkElementFactory grid3)
    {
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.MinWidthProperty, Double24);
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition4.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid3.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition6.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIGTColumnGroup);
        grid3.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text142));
        grid3.AppendChild(columnDefinition7);
        var border8 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border8.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border8.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border8.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border8.SetValue(Grid.ColumnSpanProperty, Int4);
        border8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text10));
        grid3.AppendChild(border8);
        var contentPresenter9 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text02));
        contentPresenter9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter9.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        contentPresenter9.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid3.AppendChild(contentPresenter9);
        Create408(grid3);
    }

    /// <summary>Adds more to an object of an earlier method (line 7848 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create408(FrameworkElementFactory grid3)
    {
        var border10 = new FrameworkElementFactory(typeof(Border), TextGlyphPanel);
        border10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text01));
        border10.SetValue(FrameworkElement.WidthProperty, Double20);
        border10.SetValue(FrameworkElement.HeightProperty, Double20);
        border10.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        border10.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text499]!);
        border10.SetValue(Border.BackgroundProperty, (Brush)_resources[Text509]!);
        border10.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        var path11 = new FrameworkElementFactory(typeof(ShapePath));
        path11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path11.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path11.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path11.SetValue(Shape.StrokeThicknessProperty, Double1_2);
        path11.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text529]!);
        border10.AppendChild(path11);
        grid3.AppendChild(border10);
        var contentPresenter12 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter12.SetValue(Grid.ColumnProperty, 1);
        contentPresenter12.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter12.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter12.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter12.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid3.AppendChild(contentPresenter12);
        var textBlock13 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock13.SetValue(Grid.ColumnProperty, Int2);
        textBlock13.SetValue(TextBlock.TextProperty, new TemplateBindingExtension(MenuItem.InputGestureTextProperty));
        textBlock13.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("4,3,2,3"));
        Create409(textBlock13);
        grid3.AppendChild(textBlock13);
    }

    /// <summary>Adds more to an object of an earlier method (line 7875 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create410(ControlTemplate controlTemplate2)
    {
        var trigger4 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger4.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate2.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger5.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger5.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text499]!, TextBorder));
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text497]!, TextBorder));
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text504]!, TextGlyphPanel));
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text489]!, TextGlyphPanel));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Adds more to an object of an earlier method (line 7915 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create411(Style style1)
    {
        var trigger4 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelHeader };
        trigger4.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("6,2,7,2")));
        trigger4.Setters.Add(new Setter(Grid.IsSharedSizeScopeProperty, true));
        var border6 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border6.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        border6.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var dockPanel7 = new FrameworkElementFactory(typeof(DockPanel), TextHeader);
        var contentPresenter8 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        contentPresenter8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter8.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        contentPresenter8.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel7.AppendChild(contentPresenter8);
        var path9 = new FrameworkElementFactory(typeof(ShapePath), TextGlyphPanel);
        path9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        path9.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        path9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path9.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path9.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(Shape.StrokeThicknessProperty, Double1_2);
        path9.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text529]!);
        dockPanel7.AppendChild(path9);
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter10.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter10.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        Create412(contentPresenter10);
        dockPanel7.AppendChild(contentPresenter10);
        Create413(dockPanel7);
        border6.AppendChild(dockPanel7);
        var controlTemplate5 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border6 };
        Create417(controlTemplate5);
        trigger4.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate5));
        style1.Triggers.Add(trigger4);
        Create419(style1);
    }

    /// <summary>Adds more to an object of an earlier method (line 7950 of the XAML).</summary>
    /// <param name="dockPanel7">The object to add to.</param>
    private void Create413(FrameworkElementFactory dockPanel7)
    {
        var popup11 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup11.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup11.SetValue(Popup.HorizontalOffsetProperty, -1.0);
        popup11.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup11.SetValue(UIElement.FocusableProperty, false);
        popup11.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        popup11.SetValue(Popup.AllowsTransparencyProperty, true);
        var systemDropShadowChrome12 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome12.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent2));
        var border13 = new FrameworkElementFactory(typeof(Border), TextSubMenuBorder);
        border13.SetValue(Border.BackgroundProperty, (Brush)_resources[Text507]!);
        border13.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text505]!);
        border13.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        var grid14 = new FrameworkElementFactory(typeof(Grid));
        var rectangle15 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle15.SetValue(Shape.FillProperty, (Brush)_resources[Text507]!);
        rectangle15.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0100));
        rectangle15.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        rectangle15.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle15.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle15.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextHeader });
        grid14.AppendChild(rectangle15);
        var scrollViewer16 = new FrameworkElementFactory(typeof(ScrollViewer), TextSubMenuScrollViewer);
        scrollViewer16.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid17 = new FrameworkElementFactory(typeof(Grid));
        grid17.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        grid17.SetValue(Grid.IsSharedSizeScopeProperty, true);
        var columnDefinition18 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create414(columnDefinition18);
        grid17.AppendChild(columnDefinition18);
        var columnDefinition19 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create127(columnDefinition19);
        grid17.AppendChild(columnDefinition19);
        Create416(grid17);
        scrollViewer16.AppendChild(grid17);
        grid14.AppendChild(scrollViewer16);
        border13.AppendChild(grid14);
        systemDropShadowChrome12.AppendChild(border13);
        popup11.AppendChild(systemDropShadowChrome12);
        dockPanel7.AppendChild(popup11);
    }

    /// <summary>Adds more to an object of an earlier method (line 7978 of the XAML).</summary>
    /// <param name="grid17">The object to add to.</param>
    private void Create416(FrameworkElementFactory grid17)
    {
        var canvas20 = new FrameworkElementFactory(typeof(Canvas));
        canvas20.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas20.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas20.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas20.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle21 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle21.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextSubMenuBorder });
        rectangle21.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextSubMenuBorder });
        rectangle21.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextSubMenuBorder });
        canvas20.AppendChild(rectangle21);
        grid17.AppendChild(canvas20);
        var rectangle22 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle22.SetValue(Shape.FillProperty, (Brush)_resources[Text521]!);
        rectangle22.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text01));
        grid17.AppendChild(rectangle22);
        var itemsPresenter23 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter23.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter23.SetValue(Grid.ColumnSpanProperty, Int2);
        itemsPresenter23.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter23.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text00012));
        itemsPresenter23.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid17.AppendChild(itemsPresenter23);
    }

    /// <summary>Adds more to an object of an earlier method (line 8001 of the XAML).</summary>
    /// <param name="controlTemplate5">The object to add to.</param>
    private void Create417(ControlTemplate controlTemplate5)
    {
        var trigger11 = new Trigger { Property = MenuItem.IsSuspendingPopupAnimationProperty, Value = true };
        trigger11.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, TextPART_Popup));
        controlTemplate5.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate5.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger13.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger13.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate5.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger14.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text499]!, TextBorder));
        trigger14.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text497]!, TextBorder));
        controlTemplate5.Triggers.Add(trigger14);
        var trigger15 = new Trigger { Property = MenuItem.IsSubmenuOpenProperty, Value = true };
        trigger15.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text505]!, TextBorder));
        trigger15.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text510]!, TextBorder));
        controlTemplate5.Triggers.Add(trigger15);
        var trigger16 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger16.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger16.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true, TextShdw));
        trigger16.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate5.Triggers.Add(trigger16);
        var trigger17 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger17.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate5.Triggers.Add(trigger17);
        var trigger18 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        trigger18.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        Create418(trigger18);
        controlTemplate5.Triggers.Add(trigger18);
    }

    /// <summary>Adds more to an object of an earlier method (line 8073 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create419(Style style1)
    {
        var trigger11 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelItem };
        trigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0101)));
        trigger11.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("7,1,8,2")));
        var border13 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border13.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border13.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border13.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        border13.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var dockPanel14 = new FrameworkElementFactory(typeof(DockPanel));
        var contentPresenter15 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter15.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        contentPresenter15.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter15.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        contentPresenter15.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        dockPanel14.AppendChild(contentPresenter15);
        var path16 = new FrameworkElementFactory(typeof(ShapePath), TextGlyphPanel);
        path16.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        path16.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        path16.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path16.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path16.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path16.SetValue(Shape.StrokeThicknessProperty, Double1_2);
        path16.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text529]!);
        dockPanel14.AppendChild(path16);
        var contentPresenter17 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter17.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter17.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter17.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        Create420(contentPresenter17);
        dockPanel14.AppendChild(contentPresenter17);
        border13.AppendChild(dockPanel14);
        var controlTemplate12 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border13 };
        Create421(controlTemplate12);
        trigger11.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate12));
        style1.Triggers.Add(trigger11);
        Create422(style1);
    }

    /// <summary>Adds more to an object of an earlier method (line 8110 of the XAML).</summary>
    /// <param name="controlTemplate12">The object to add to.</param>
    private void Create421(ControlTemplate controlTemplate12)
    {
        var trigger18 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger18.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate12.Triggers.Add(trigger18);
        var trigger19 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger19.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger19.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate12.Triggers.Add(trigger19);
        var trigger20 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger20.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text499]!, TextBorder));
        trigger20.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text497]!, TextBorder));
        controlTemplate12.Triggers.Add(trigger20);
        var trigger21 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger21.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate12.Triggers.Add(trigger21);
    }

    /// <summary>Adds more to an object of an earlier method (line 8144 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create422(Style style1)
    {
        var trigger18 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.SubmenuHeader };
        trigger18.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top));
        trigger18.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("8,3,8,3")));
        trigger18.Setters.Add(new Setter(Grid.IsSharedSizeScopeProperty, true));
        var grid20 = new FrameworkElementFactory(typeof(Grid));
        grid20.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        grid20.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition21 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition21.SetValue(ColumnDefinition.MinWidthProperty, Double24);
        columnDefinition21.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition21.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
        grid20.AppendChild(columnDefinition21);
        var columnDefinition22 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition22.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid20.AppendChild(columnDefinition22);
        var columnDefinition23 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition23.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition23.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIGTColumnGroup);
        grid20.AppendChild(columnDefinition23);
        var columnDefinition24 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition24.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text142));
        grid20.AppendChild(columnDefinition24);
        var border25 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border25.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border25.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border25.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border25.SetValue(Grid.ColumnSpanProperty, Int4);
        border25.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text10));
        grid20.AppendChild(border25);
        Create423(grid20);
        var controlTemplate19 = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid20 };
        Create429(controlTemplate19);
        trigger18.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate19));
        style1.Triggers.Add(trigger18);
    }

    /// <summary>Adds more to an object of an earlier method (line 8173 of the XAML).</summary>
    /// <param name="grid20">The object to add to.</param>
    private void Create423(FrameworkElementFactory grid20)
    {
        var contentPresenter26 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter26.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text32));
        contentPresenter26.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter26.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        contentPresenter26.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid20.AppendChild(contentPresenter26);
        var border27 = new FrameworkElementFactory(typeof(Border), TextGlyphPanel);
        border27.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text01));
        border27.SetValue(FrameworkElement.WidthProperty, Double20);
        border27.SetValue(FrameworkElement.HeightProperty, Double20);
        border27.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        border27.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text499]!);
        border27.SetValue(Border.BackgroundProperty, (Brush)_resources[Text509]!);
        border27.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        var path28 = new FrameworkElementFactory(typeof(ShapePath));
        path28.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path28.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path28.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path28.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path28.SetValue(Shape.StrokeThicknessProperty, Double1_2);
        path28.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text529]!);
        border27.AppendChild(path28);
        grid20.AppendChild(border27);
        var contentPresenter29 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter29.SetValue(Grid.ColumnProperty, 1);
        contentPresenter29.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter29.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter29.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        Create424(contentPresenter29);
        grid20.AppendChild(contentPresenter29);
        Create425(grid20);
    }

    /// <summary>Adds more to an object of an earlier method (line 8198 of the XAML).</summary>
    /// <param name="grid20">The object to add to.</param>
    private void Create425(FrameworkElementFactory grid20)
    {
        var path30 = new FrameworkElementFactory(typeof(ShapePath));
        path30.SetValue(Grid.ColumnProperty, Int3);
        path30.SetValue(DockPanel.DockProperty, Dock.Right);
        path30.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path30.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        path30.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path30.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text285]!);
        grid20.AppendChild(path30);
        var popup31 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup31.SetValue(Popup.PlacementProperty, PlacementMode.Right);
        popup31.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup31.SetValue(UIElement.FocusableProperty, false);
        popup31.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        popup31.SetValue(Popup.AllowsTransparencyProperty, true);
        var systemDropShadowChrome32 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome32.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent2));
        var border33 = new FrameworkElementFactory(typeof(Border), TextSubMenuBorder);
        border33.SetValue(Border.BackgroundProperty, (Brush)_resources[Text507]!);
        border33.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text505]!);
        border33.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        border33.SetValue(Grid.IsSharedSizeScopeProperty, true);
        var scrollViewer34 = new FrameworkElementFactory(typeof(ScrollViewer), TextSubMenuScrollViewer);
        scrollViewer34.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid35 = new FrameworkElementFactory(typeof(Grid));
        grid35.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var columnDefinition36 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition36.SetValue(ColumnDefinition.MinWidthProperty, Double24);
        columnDefinition36.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        Create426(columnDefinition36);
        grid35.AppendChild(columnDefinition36);
        var columnDefinition37 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create427(columnDefinition37);
        grid35.AppendChild(columnDefinition37);
        Create428(grid35);
        scrollViewer34.AppendChild(grid35);
        border33.AppendChild(scrollViewer34);
        systemDropShadowChrome32.AppendChild(border33);
        popup31.AppendChild(systemDropShadowChrome32);
        grid20.AppendChild(popup31);
    }

    /// <summary>Adds more to an object of an earlier method (line 8225 of the XAML).</summary>
    /// <param name="grid35">The object to add to.</param>
    private void Create428(FrameworkElementFactory grid35)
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
        rectangle40.SetValue(Shape.FillProperty, (Brush)_resources[Text521]!);
        rectangle40.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text01));
        grid35.AppendChild(rectangle40);
        var itemsPresenter41 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter41.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter41.SetValue(Grid.ColumnSpanProperty, Int2);
        itemsPresenter41.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter41.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text00012));
        itemsPresenter41.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid35.AppendChild(itemsPresenter41);
    }

    /// <summary>Adds more to an object of an earlier method (line 8246 of the XAML).</summary>
    /// <param name="controlTemplate19">The object to add to.</param>
    private void Create429(ControlTemplate controlTemplate19)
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
        trigger29.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text499]!, TextBorder));
        trigger29.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text497]!, TextBorder));
        trigger29.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text504]!, TextGlyphPanel));
        trigger29.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text489]!, TextGlyphPanel));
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

    /// <summary>Creates top level resource 184 of the dictionary (line 8323 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create430()
    {
        var style1 = new Style(typeof(Thumb));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle));
        var geometryDrawing7 = new GeometryDrawing { Brush = ThemeBuildSupport.BrushOf(TextWhite2), Geometry = ThemeBuildSupport.GeometryOf("M 1 1 L 1 3 L 3 3 L 3 1 z") };
        ThemeBuildSupport.Freeze(geometryDrawing7);
        var geometryDrawing8 = new GeometryDrawing { Brush = (Brush)_resources[Text522]!, Geometry = ThemeBuildSupport.GeometryOf("M 0 0 L 0 2 L 2 2 L 2 0 z") };
        ThemeBuildSupport.Freeze(geometryDrawing8);
        var drawingGroup6 = new DrawingGroup();
        drawingGroup6.Children.Add(geometryDrawing7);
        drawingGroup6.Children.Add(geometryDrawing8);
        ThemeBuildSupport.Freeze(drawingGroup6);
        var drawingBrush5 = new DrawingBrush
        {
            Viewbox = ThemeBuildSupport.RectOf(Text0044),
            Viewport = ThemeBuildSupport.RectOf(Text0044),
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
        Create431(trigger9);
        controlTemplate2.Triggers.Add(trigger9);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 185 of the dictionary (line 8363 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create432()
    {
        var style1 = new Style(typeof(ToggleButton));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text524]!));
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
        path6.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite2));
        path6.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1 1.5 L 6 1.5"));
        canvas5.AppendChild(path6);
        var path7 = new FrameworkElementFactory(typeof(ShapePath));
        path7.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path7.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0 0.5 L 5 0.5"));
        canvas5.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath));
        path8.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite2));
        Create433(path8);
        canvas5.AppendChild(path8);
        Create434(canvas5);
        border4.AppendChild(canvas5);
        var controlTemplate3 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border4 };
        Create435(controlTemplate3);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate3));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8402 of the XAML).</summary>
    /// <param name="controlTemplate3">The object to add to.</param>
    private void Create435(ControlTemplate controlTemplate3)
    {
        var trigger9 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text497]!, TextBd));
        controlTemplate3.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text497]!, TextBd));
        controlTemplate3.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, (Brush)_resources[Text522]!));
        controlTemplate3.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 186 of the dictionary (line 8424 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create436()
    {
        var style1 = new Style(typeof(ToggleButton));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text528]!));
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
        path6.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite2));
        path6.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1.5 1 L 1.5 6"));
        canvas5.AppendChild(path6);
        var path7 = new FrameworkElementFactory(typeof(ShapePath));
        path7.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path7.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0.5 0 L 0.5 5"));
        canvas5.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath));
        path8.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite2));
        Create437(path8);
        canvas5.AppendChild(path8);
        Create438(canvas5);
        border4.AppendChild(canvas5);
        var controlTemplate3 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border4 };
        Create435(controlTemplate3);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate3));
        return style1;
    }

    /// <summary>Creates top level resource 187 of the dictionary (line 8486 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create440()
    {
        var style1 = new Style(typeof(ToolBar));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text516]!));
        var grid4 = new FrameworkElementFactory(typeof(Grid), TextGrid);
        grid4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,1,1,1"));
        grid4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid5 = new FrameworkElementFactory(typeof(Grid), TextOverflowGrid);
        grid5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        var toggleButton6 = new FrameworkElementFactory(typeof(ToggleButton), "OverflowButton");
        toggleButton6.SetValue(FrameworkElement.FocusVisualStyleProperty, null);
        toggleButton6.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(ToolBar.HasOverflowItemsProperty));
        toggleButton6.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text552]!);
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
        systemDropShadowChrome8.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent2));
        Create441(systemDropShadowChrome8);
        popup7.AppendChild(systemDropShadowChrome8);
        grid5.AppendChild(popup7);
        grid4.AppendChild(grid5);
        Create442(grid4);
        var controlTemplate3 = new ControlTemplate(typeof(ToolBar)) { VisualTree = grid4 };
        Create443(controlTemplate3);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate3));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8519 of the XAML).</summary>
    /// <param name="systemDropShadowChrome8">The object to add to.</param>
    private void Create441(FrameworkElementFactory systemDropShadowChrome8)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), "ToolBarSubMenuBorder");
        border9.SetValue(Border.BackgroundProperty, (Brush)_resources[Text507]!);
        border9.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text505]!);
        border9.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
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

    /// <summary>Adds more to an object of an earlier method (line 8536 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create442(FrameworkElementFactory grid4)
    {
        var border9 = new FrameworkElementFactory(typeof(Border), "MainPanelBorder");
        border9.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border9.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border9.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border9.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text531]!);
        var dockPanel10 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel10.SetValue(KeyboardNavigation.TabIndexProperty, 1);
        dockPanel10.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var thumb11 = new FrameworkElementFactory(typeof(Thumb), TextToolBarThumb);
        thumb11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text549]!);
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

    /// <summary>Adds more to an object of an earlier method (line 8563 of the XAML).</summary>
    /// <param name="controlTemplate3">The object to add to.</param>
    private void Create443(ControlTemplate controlTemplate3)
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
        trigger13.Setters.Add(new Setter(FrameworkElement.StyleProperty, (Style)_resources[Text559]!, "OverflowButton"));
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
        Create444(trigger13);
        controlTemplate3.Triggers.Add(trigger13);
        Create445(controlTemplate3);
    }

    /// <summary>Adds more to an object of an earlier method (line 8635 of the XAML).</summary>
    /// <param name="trigger13">The object to add to.</param>
    private void Create444(Trigger trigger13)
    {
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,0,11"), "MainPanelBorder"));
        trigger13.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text521]!));
    }

    /// <summary>Creates top level resource 188 of the dictionary (line 8652 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create446()
    {
        var style1 = new Style(typeof(ToolBarTray));
        style1.Setters.Add(new Setter(ToolBarTray.BackgroundProperty, (Brush)_resources[Text513]!));
        var dataTrigger2 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger2.Setters.Add(new Setter(ToolBarTray.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Triggers.Add(dataTrigger2);
        return style1;
    }

    /// <summary>Creates top level resource 193 of the dictionary (line 8852 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create454()
    {
        var style1 = new Style(typeof(TreeViewItem));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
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
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text1000)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text593]!));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.MinWidthProperty, Double19);
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create455(columnDefinition6);
        grid3.AppendChild(columnDefinition6);
        Create456(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(TreeViewItem)) { VisualTree = grid3 };
        Create457(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create451(style1);
        return style1;
    }
}
