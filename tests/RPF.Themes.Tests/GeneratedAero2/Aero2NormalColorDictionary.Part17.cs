// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
extern alias aero2;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;
using ShapePath = System.Windows.Shapes.Path;
using SystemDropShadowChrome = aero2::Microsoft.Windows.Themes.SystemDropShadowChrome;

namespace RPF.Themes.Tests.GeneratedAero2;

/// <summary>Part 17 of the theme dictionary themes/aero2.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class Aero2NormalColorDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 8228 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create635(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text849]!));
        trigger7.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text847]!));
        controlTemplate2.Triggers.Add(trigger7);
        var multiTrigger8 = new MultiTrigger();
        multiTrigger8.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger8.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger8.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text854]!));
        multiTrigger8.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text853]!));
        controlTemplate2.Triggers.Add(multiTrigger8);
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = UIElement.IsKeyboardFocusedProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger9.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text854]!));
        multiTrigger9.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text853]!));
        controlTemplate2.Triggers.Add(multiTrigger9);
        var trigger10 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text854]!));
        trigger10.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text853]!));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 366 of the dictionary (line 8276 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create636()
    {
        return new(typeof(CheckBox), (Style)_resources[ToolBar.ToggleButtonStyleKey]!);
    }

    /// <summary>Creates top level resource 367 of the dictionary (line 8279 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create637()
    {
        return new(typeof(RadioButton), (Style)_resources[ToolBar.ToggleButtonStyleKey]!);
    }

    /// <summary>Creates top level resource 368 of the dictionary (line 8284 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create638()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, double.NaN));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Press));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition5.SetValue(DefinitionBase.SharedSizeGroupProperty, "ComboBoxButton");
        grid3.AppendChild(columnDefinition5);
        var border6 = new FrameworkElementFactory(typeof(Border), TextChrome);
        border6.SetValue(Grid.ColumnProperty, 1);
        border6.SetValue(FrameworkElement.WidthProperty, Double13);
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border6.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border6.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var path7 = new FrameworkElementFactory(typeof(ShapePath), TextArrowDownPath);
        path7.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 2.5 0 L 8.5 0 L 5.5 3 Z"));
        path7.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf("black"));
        path7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border6.AppendChild(path7);
        grid3.AppendChild(border6);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = grid3 };
        Create639(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8321 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create639(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger8.Setters.Add(new Setter(Border.BorderBrushProperty, null, TextChrome));
        controlTemplate2.Triggers.Add(trigger8);
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = false });
        multiTrigger9.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text847]!, TextChrome));
        controlTemplate2.Triggers.Add(multiTrigger9);
        var trigger10 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger10.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text854]!, TextChrome));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger11.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text853]!, TextChrome));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text844]!, TextArrowDownPath));
        controlTemplate2.Triggers.Add(trigger12);
        var multiDataTrigger13 = new MultiDataTrigger();
        multiDataTrigger13.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger13.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger13.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), TextArrowDownPath));
        multiDataTrigger13.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), TextChrome));
        controlTemplate2.Triggers.Add(multiDataTrigger13);
    }

    /// <summary>Creates top level resource 369 of the dictionary (line 8374 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create640()
    {
        var style1 = new Style(typeof(ComboBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text10)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double18));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Grid.IsSharedSizeScopeProperty, true);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid4.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition6.SetValue(DefinitionBase.SharedSizeGroupProperty, "ComboBoxButton");
        grid4.AppendChild(columnDefinition6);
        var border7 = new FrameworkElementFactory(typeof(Border), TextBackground);
        Create641(border7);
        grid4.AppendChild(border7);
        Create642(grid4);
        grid3.AppendChild(grid4);
        Create644(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ComboBox)) { VisualTree = grid3 };
        Create646(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8418 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create642(FrameworkElementFactory grid4)
    {
        var border8 = new FrameworkElementFactory(typeof(Border), "SelectedContentBorder");
        border8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,1,2"));
        var contentPresenter9 = new FrameworkElementFactory(typeof(ContentPresenter), "ContentSite");
        contentPresenter9.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemProperty));
        contentPresenter9.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemTemplateProperty));
        contentPresenter9.SetValue(ContentPresenter.ContentTemplateSelectorProperty, new TemplateBindingExtension(ItemsControl.ItemTemplateSelectorProperty));
        contentPresenter9.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter9.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border8.AppendChild(contentPresenter9);
        grid4.AppendChild(border8);
        var border10 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border10.SetValue(Grid.ColumnSpanProperty, Int2);
        border10.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border10.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        grid4.AppendChild(border10);
        var toggleButton11 = new FrameworkElementFactory(typeof(ToggleButton), TextDropDownButton);
        toggleButton11.SetValue(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextWhite2));
        toggleButton11.SetValue(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        toggleButton11.SetValue(Grid.ColumnSpanProperty, Int2);
        toggleButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text873]!);
        toggleButton11.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(ComboBox.IsDropDownOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        grid4.AppendChild(toggleButton11);
        var textBox12 = new FrameworkElementFactory(typeof(TextBox), TextPART_EditableTextBox);
        textBox12.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        textBox12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1101));
        Create643(textBox12);
        grid4.AppendChild(textBox12);
    }

    /// <summary>Adds more to an object of an earlier method (line 8438 of the XAML).</summary>
    /// <param name="textBox12">The object to add to.</param>
    private void Create643(FrameworkElementFactory textBox12)
    {
        textBox12.SetValue(FrameworkElement.MinHeightProperty, Double18);
        textBox12.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text773]!);
        textBox12.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        textBox12.SetBinding(TextBoxBase.IsReadOnlyProperty, new Binding { Path = new(ComboBox.IsReadOnlyProperty), RelativeSource = RelativeSource.TemplatedParent });
        textBox12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
    }

    /// <summary>Adds more to an object of an earlier method (line 8447 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create644(FrameworkElementFactory grid3)
    {
        var popup8 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup8.SetValue(Popup.AllowsTransparencyProperty, true);
        popup8.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup8.SetValue(UIElement.FocusableProperty, false);
        popup8.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        var systemDropShadowChrome9 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome9.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        systemDropShadowChrome9.SetValue(FrameworkElement.MinWidthProperty, new TemplateBindingExtension(FrameworkElement.ActualWidthProperty));
        systemDropShadowChrome9.SetValue(FrameworkElement.MaxHeightProperty, new TemplateBindingExtension(ComboBox.MaxDropDownHeightProperty));
        var border10 = new FrameworkElementFactory(typeof(Border), TextDropDownBorder);
        border10.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border10.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border10.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text856]!);
        var scrollViewer11 = new FrameworkElementFactory(typeof(ScrollViewer), TextDropDownScrollViewer);
        var grid12 = new FrameworkElementFactory(typeof(Grid));
        grid12.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas13 = new FrameworkElementFactory(typeof(Canvas));
        canvas13.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas13.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas13.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas13.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle14 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle14.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextDropDownBorder });
        rectangle14.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextDropDownBorder });
        rectangle14.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextDropDownBorder });
        canvas13.AppendChild(rectangle14);
        grid12.AppendChild(canvas13);
        var itemsPresenter15 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        Create645(itemsPresenter15);
        grid12.AppendChild(itemsPresenter15);
        scrollViewer11.AppendChild(grid12);
        border10.AppendChild(scrollViewer11);
        systemDropShadowChrome9.AppendChild(border10);
        popup8.AppendChild(systemDropShadowChrome9);
        grid3.AppendChild(popup8);
    }

    /// <summary>Adds more to an object of an earlier method (line 8478 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create646(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger8.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        trigger8.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text843]!, TextBackground));
        trigger8.Setters.Add(new Setter(Grid.ColumnSpanProperty, Int2, TextBackground));
        trigger8.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text844]!, TextBorder));
        controlTemplate2.Triggers.Add(trigger8);
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = UIElement.IsKeyboardFocusWithinProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = ComboBox.IsDropDownOpenProperty, Value = false });
        multiTrigger9.Conditions.Add(new Condition { Property = ComboBox.IsEditableProperty, Value = false });
        multiTrigger9.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), "SelectedContentBorder"));
        controlTemplate2.Triggers.Add(multiTrigger9);
        var trigger10 = new Trigger { Property = ComboBox.IsEditableProperty, Value = true };
        trigger10.Setters.Add(new Setter(Control.BackgroundProperty, null, TextDropDownButton));
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "ContentSite"));
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_EditableTextBox));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger11.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text849]!, TextDropDownButton));
        trigger11.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text847]!, TextDropDownButton));
        trigger11.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text849]!, TextBorder));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsKeyboardFocusWithinProperty, Value = true };
        trigger12.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text849]!, TextDropDownButton));
        trigger12.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text847]!, TextDropDownButton));
        trigger12.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text849]!, TextBorder));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        Create647(trigger13);
        controlTemplate2.Triggers.Add(trigger13);
        Create648(controlTemplate2);
    }

    /// <summary>Creates top level resource 370 of the dictionary (line 8605 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create649()
    {
        var style1 = new Style(typeof(TextBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text10)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double18));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        scrollViewer4.SetValue(FrameworkElement.MinHeightProperty, Double18);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(TextBox)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text843]!, TextBorder));
        trigger5.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text844]!, TextBorder));
        controlTemplate2.Triggers.Add(trigger5);
        Create650(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8655 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create650(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text849]!, TextBorder));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = UIElement.IsKeyboardFocusWithinProperty, Value = true };
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text849]!, TextBorder));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 371 of the dictionary (line 8674 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create651()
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
        style1.Resources.Add(MenuItem.SeparatorStyleKey, Create652());
        style1.Resources.Add(typeof(MenuItem), Create653());
        return style1;
    }

    /// <summary>Creates a resource of a local dictionary (line 8704 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create652()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text845]!));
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
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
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

    /// <summary>Creates a resource of a local dictionary (line 8725 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create653()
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
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,1,0,0")));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("8,3,8,3")));
        style1.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        Create654(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid3 };
        Create657(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create658(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8753 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create654(FrameworkElementFactory grid3)
    {
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.MinWidthProperty, Double24);
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition4.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid3.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition6.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIGTColumnGroup);
        grid3.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("14"));
        grid3.AppendChild(columnDefinition7);
        var border8 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border8.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border8.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border8.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border8.SetValue(Grid.ColumnSpanProperty, Int4);
        border8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text10));
        grid3.AppendChild(border8);
        var contentPresenter9 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        contentPresenter9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter9.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        contentPresenter9.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid3.AppendChild(contentPresenter9);
        Create655(grid3);
    }

    /// <summary>Adds more to an object of an earlier method (line 8776 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create655(FrameworkElementFactory grid3)
    {
        var border10 = new FrameworkElementFactory(typeof(Border), TextGlyphPanel);
        border10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text012));
        border10.SetValue(FrameworkElement.WidthProperty, Double20);
        border10.SetValue(FrameworkElement.HeightProperty, Double20);
        border10.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        border10.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text849]!);
        border10.SetValue(Border.BackgroundProperty, (Brush)_resources[Text858]!);
        border10.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        var path11 = new FrameworkElementFactory(typeof(ShapePath));
        path11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path11.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path11.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path11.SetValue(Shape.StrokeThicknessProperty, Double1_2);
        path11.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text867]!);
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
        Create656(textBlock13);
        grid3.AppendChild(textBlock13);
    }

    /// <summary>Adds more to an object of an earlier method (line 8803 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create657(ControlTemplate controlTemplate2)
    {
        var trigger4 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger4.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate2.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger5.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger5.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text849]!, TextBorder));
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text847]!, TextBorder));
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text854]!, TextGlyphPanel));
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text841]!, TextGlyphPanel));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Adds more to an object of an earlier method (line 8843 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create658(Style style1)
    {
        var trigger4 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelHeader };
        trigger4.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("6,2,7,2")));
        trigger4.Setters.Add(new Setter(Grid.IsSharedSizeScopeProperty, true));
        var border6 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border6.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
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
        path9.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text867]!);
        dockPanel7.AppendChild(path9);
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter10.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter10.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        Create659(contentPresenter10);
        dockPanel7.AppendChild(contentPresenter10);
        Create660(dockPanel7);
        border6.AppendChild(dockPanel7);
        var controlTemplate5 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border6 };
        Create664(controlTemplate5);
        trigger4.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate5));
        style1.Triggers.Add(trigger4);
        Create666(style1);
    }

    /// <summary>Adds more to an object of an earlier method (line 8878 of the XAML).</summary>
    /// <param name="dockPanel7">The object to add to.</param>
    private void Create660(FrameworkElementFactory dockPanel7)
    {
        var popup11 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup11.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup11.SetValue(Popup.HorizontalOffsetProperty, -1.0);
        popup11.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup11.SetValue(UIElement.FocusableProperty, false);
        popup11.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        popup11.SetValue(Popup.AllowsTransparencyProperty, true);
        var systemDropShadowChrome12 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome12.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        var border13 = new FrameworkElementFactory(typeof(Border), TextSubMenuBorder);
        border13.SetValue(Border.BackgroundProperty, (Brush)_resources[Text857]!);
        border13.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text856]!);
        border13.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        var grid14 = new FrameworkElementFactory(typeof(Grid));
        var rectangle15 = new FrameworkElementFactory(typeof(Rectangle));
        rectangle15.SetValue(Shape.FillProperty, (Brush)_resources[Text857]!);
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
        Create661(columnDefinition18);
        grid17.AppendChild(columnDefinition18);
        var columnDefinition19 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create80(columnDefinition19);
        grid17.AppendChild(columnDefinition19);
        Create663(grid17);
        scrollViewer16.AppendChild(grid17);
        grid14.AppendChild(scrollViewer16);
        border13.AppendChild(grid14);
        systemDropShadowChrome12.AppendChild(border13);
        popup11.AppendChild(systemDropShadowChrome12);
        dockPanel7.AppendChild(popup11);
    }

    /// <summary>Adds more to an object of an earlier method (line 8906 of the XAML).</summary>
    /// <param name="grid17">The object to add to.</param>
    private void Create663(FrameworkElementFactory grid17)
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
        rectangle22.SetValue(Shape.FillProperty, (Brush)_resources[Text862]!);
        rectangle22.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text012));
        grid17.AppendChild(rectangle22);
        var itemsPresenter23 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter23.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter23.SetValue(Grid.ColumnSpanProperty, Int2);
        itemsPresenter23.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter23.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text00012));
        itemsPresenter23.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid17.AppendChild(itemsPresenter23);
    }

    /// <summary>Adds more to an object of an earlier method (line 8929 of the XAML).</summary>
    /// <param name="controlTemplate5">The object to add to.</param>
    private void Create664(ControlTemplate controlTemplate5)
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
        trigger14.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text849]!, TextBorder));
        trigger14.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text847]!, TextBorder));
        controlTemplate5.Triggers.Add(trigger14);
        var trigger15 = new Trigger { Property = MenuItem.IsSubmenuOpenProperty, Value = true };
        trigger15.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text856]!, TextBorder));
        trigger15.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text859]!, TextBorder));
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
        Create665(trigger18);
        controlTemplate5.Triggers.Add(trigger18);
    }

    /// <summary>Adds more to an object of an earlier method (line 9001 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create666(Style style1)
    {
        var trigger11 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelItem };
        trigger11.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0101)));
        trigger11.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("7,1,8,2")));
        var border13 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border13.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border13.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border13.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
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
        path16.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text867]!);
        dockPanel14.AppendChild(path16);
        var contentPresenter17 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter17.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter17.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter17.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        Create667(contentPresenter17);
        dockPanel14.AppendChild(contentPresenter17);
        border13.AppendChild(dockPanel14);
        var controlTemplate12 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border13 };
        Create668(controlTemplate12);
        trigger11.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate12));
        style1.Triggers.Add(trigger11);
        Create669(style1);
    }

    /// <summary>Adds more to an object of an earlier method (line 9038 of the XAML).</summary>
    /// <param name="controlTemplate12">The object to add to.</param>
    private void Create668(ControlTemplate controlTemplate12)
    {
        var trigger18 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger18.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate12.Triggers.Add(trigger18);
        var trigger19 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger19.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger19.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate12.Triggers.Add(trigger19);
        var trigger20 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger20.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text849]!, TextBorder));
        trigger20.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text847]!, TextBorder));
        controlTemplate12.Triggers.Add(trigger20);
        var trigger21 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger21.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate12.Triggers.Add(trigger21);
    }

    /// <summary>Adds more to an object of an earlier method (line 9072 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create669(Style style1)
    {
        var trigger18 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.SubmenuHeader };
        trigger18.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top));
        trigger18.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("8,3,8,3")));
        trigger18.Setters.Add(new Setter(Grid.IsSharedSizeScopeProperty, true));
        var grid20 = new FrameworkElementFactory(typeof(Grid));
        grid20.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid20.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition21 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition21.SetValue(ColumnDefinition.MinWidthProperty, Double24);
        columnDefinition21.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition21.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIconColumnGroup);
        grid20.AppendChild(columnDefinition21);
        var columnDefinition22 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition22.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid20.AppendChild(columnDefinition22);
        var columnDefinition23 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition23.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition23.SetValue(DefinitionBase.SharedSizeGroupProperty, TextMenuItemIGTColumnGroup);
        grid20.AppendChild(columnDefinition23);
        var columnDefinition24 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition24.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("14"));
        grid20.AppendChild(columnDefinition24);
        var border25 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border25.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border25.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border25.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border25.SetValue(Grid.ColumnSpanProperty, Int4);
        border25.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text10));
        grid20.AppendChild(border25);
        Create670(grid20);
        var controlTemplate19 = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid20 };
        Create676(controlTemplate19);
        trigger18.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate19));
        style1.Triggers.Add(trigger18);
    }

    /// <summary>Adds more to an object of an earlier method (line 9101 of the XAML).</summary>
    /// <param name="grid20">The object to add to.</param>
    private void Create670(FrameworkElementFactory grid20)
    {
        var contentPresenter26 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter26.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text3));
        contentPresenter26.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter26.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        contentPresenter26.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid20.AppendChild(contentPresenter26);
        var border27 = new FrameworkElementFactory(typeof(Border), TextGlyphPanel);
        border27.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text012));
        border27.SetValue(FrameworkElement.WidthProperty, Double20);
        border27.SetValue(FrameworkElement.HeightProperty, Double20);
        border27.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        border27.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text849]!);
        border27.SetValue(Border.BackgroundProperty, (Brush)_resources[Text858]!);
        border27.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        var path28 = new FrameworkElementFactory(typeof(ShapePath));
        path28.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path28.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path28.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path28.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path28.SetValue(Shape.StrokeThicknessProperty, Double1_2);
        path28.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text867]!);
        border27.AppendChild(path28);
        grid20.AppendChild(border27);
        var contentPresenter29 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter29.SetValue(Grid.ColumnProperty, 1);
        contentPresenter29.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter29.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter29.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        Create671(contentPresenter29);
        grid20.AppendChild(contentPresenter29);
        Create672(grid20);
    }

    /// <summary>Adds more to an object of an earlier method (line 9126 of the XAML).</summary>
    /// <param name="grid20">The object to add to.</param>
    private void Create672(FrameworkElementFactory grid20)
    {
        var path30 = new FrameworkElementFactory(typeof(ShapePath));
        path30.SetValue(Grid.ColumnProperty, Int3);
        path30.SetValue(DockPanel.DockProperty, Dock.Right);
        path30.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path30.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        path30.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path30.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text368]!);
        grid20.AppendChild(path30);
        var popup31 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup31.SetValue(Popup.PlacementProperty, PlacementMode.Right);
        popup31.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup31.SetValue(UIElement.FocusableProperty, false);
        popup31.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        popup31.SetValue(Popup.AllowsTransparencyProperty, true);
        var systemDropShadowChrome32 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome32.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        var border33 = new FrameworkElementFactory(typeof(Border), TextSubMenuBorder);
        border33.SetValue(Border.BackgroundProperty, (Brush)_resources[Text857]!);
        border33.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text856]!);
        border33.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border33.SetValue(Grid.IsSharedSizeScopeProperty, true);
        var scrollViewer34 = new FrameworkElementFactory(typeof(ScrollViewer), TextSubMenuScrollViewer);
        scrollViewer34.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid35 = new FrameworkElementFactory(typeof(Grid));
        grid35.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var columnDefinition36 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition36.SetValue(ColumnDefinition.MinWidthProperty, Double24);
        columnDefinition36.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        Create673(columnDefinition36);
        grid35.AppendChild(columnDefinition36);
        var columnDefinition37 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create674(columnDefinition37);
        grid35.AppendChild(columnDefinition37);
        Create675(grid35);
        scrollViewer34.AppendChild(grid35);
        border33.AppendChild(scrollViewer34);
        systemDropShadowChrome32.AppendChild(border33);
        popup31.AppendChild(systemDropShadowChrome32);
        grid20.AppendChild(popup31);
    }

    /// <summary>Adds more to an object of an earlier method (line 9153 of the XAML).</summary>
    /// <param name="grid35">The object to add to.</param>
    private void Create675(FrameworkElementFactory grid35)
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
        rectangle40.SetValue(Shape.FillProperty, (Brush)_resources[Text862]!);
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

    /// <summary>Adds more to an object of an earlier method (line 9174 of the XAML).</summary>
    /// <param name="controlTemplate19">The object to add to.</param>
    private void Create676(ControlTemplate controlTemplate19)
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
        trigger29.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text849]!, TextBorder));
        trigger29.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text847]!, TextBorder));
        trigger29.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text854]!, TextGlyphPanel));
        trigger29.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text841]!, TextGlyphPanel));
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
}
