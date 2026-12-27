// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>Part 16 of the theme dictionary themes/fluent: instance methods that create its resources.</summary>
internal sealed partial class FluentDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 4515 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create420(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = UIElement.IsKeyboardFocusWithinProperty, Value = true };
        trigger8.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextDeleteButton));
        trigger8.Setters.Add(new Setter(FrameworkElement.MarginProperty, (Thickness)_resources[ResourceKeys.TextBoxClearButtonMargin]!, TextDeleteButton));
        controlTemplate1.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = TextBox.TextProperty, Value = string.Empty };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextDeleteButton));
        controlTemplate1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = TextBoxBase.IsReadOnlyProperty, Value = true };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextDeleteButton));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger11.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("TextControlBackgroundPointerOver"), TextContentBorder));
        trigger11.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderBrushPointerOver), TextContentBorder));
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlForegroundPointerOver), TextPART_ContentHost));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsFocusedProperty, Value = true };
        trigger12.Setters.Add(new Setter(Border.BorderThicknessProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderThemeThicknessFocused), TextContentBorder));
        trigger12.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlBackgroundFocused), TextContentBorder));
        trigger12.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderBrushFocused), TextContentBorder));
        trigger12.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlForegroundFocused), TextPART_ContentHost));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true, SourceName = TextDeleteButton };
        trigger13.Setters.Add(new Setter(Border.BorderThicknessProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderThemeThicknessFocused), TextContentBorder));
        trigger13.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlBackgroundFocused), TextContentBorder));
        trigger13.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderBrushFocused), TextContentBorder));
        trigger13.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlForegroundFocused), TextPART_ContentHost));
        controlTemplate1.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        Create421(trigger14);
        controlTemplate1.Triggers.Add(trigger14);
        Create422(controlTemplate1);
    }

    /// <summary>Creates top level resource 193 of the dictionary (line 4558 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create423()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetResourceReference(Border.BorderBrushProperty, "SystemFillColorCriticalBrush");
        border2.SetResourceReference(Border.BorderThicknessProperty, ResourceKeys.TextControlBorderThemeThickness);
        border2.SetResourceReference(Border.CornerRadiusProperty, ResourceKeys.ControlCornerRadius);
        border2.SetValue(Border.PaddingProperty, (Thickness)_resources[ResourceKeys.TextControlErrorBorderPadding]!);
        var adornedElementPlaceholder3 = new FrameworkElementFactory(typeof(AdornedElementPlaceholder));
        border2.AppendChild(adornedElementPlaceholder3);
        return new() { VisualTree = border2 };
    }

    /// <summary>Creates top level resource 194 of the dictionary (line 4563 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create424()
    {
        var style1 = new Style(typeof(TextBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(Validation.ErrorTemplateProperty, new DynamicResourceExtension(ResourceKeys.DefaultTextBoxInvalidationStyle)));
        style1.Setters.Add(new Setter(FrameworkElement.ContextMenuProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlContextMenu)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlForeground)));
        style1.Setters.Add(new Setter(TextBoxBase.CaretBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlForeground)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlBackground)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlElevationBorderBrush)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, new DynamicResourceExtension(ResourceKeys.TextControlBorderThemeThickness)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Top));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(ResourceKeys.TextControlThemeMinHeight)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(ResourceKeys.TextControlThemeMinWidth)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, new DynamicResourceExtension(ResourceKeys.TextControlThemePadding)));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.IBeam));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(TextBoxBase.SelectionBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlSelectionHighlightColor)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.DefaultTextBoxControlTemplate]!));
        return style1;
    }

    /// <summary>Creates top level resource 195 of the dictionary (line 4588 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create425()
    {
        return new(typeof(TextBoxBase), (Style)_resources[ResourceKeys.DefaultTextBoxBaseStyle]!);
    }

    /// <summary>Creates top level resource 196 of the dictionary (line 4589 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create426()
    {
        return new(typeof(TextBox), (Style)_resources[ResourceKeys.DefaultTextBoxStyle]!);
    }

    /// <summary>Creates top level resource 198 of the dictionary (line 4610 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create428()
    {
        return new(typeof(Thumb), (Style)_resources[ResourceKeys.DefaultThumbStyle]!);
    }

    /// <summary>Creates top level resource 199 of the dictionary (line 4614 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create429()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlFocusVisualStyle)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ToggleButtonBackground")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("ToggleButtonForeground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.ControlElevationBorderBrush)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, (Thickness)_resources[ResourceKeys.ToggleButtonBorderThemeThickness]!));
        style1.Setters.Add(new Setter(Control.PaddingProperty, (Thickness)_resources[ResourceKeys.ToggleButtonPadding]!));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Normal));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextContentBorder);
        border3.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.WidthProperty));
        border3.SetValue(FrameworkElement.HeightProperty, new TemplateBindingExtension(FrameworkElement.HeightProperty));
        border3.SetValue(FrameworkElement.MinWidthProperty, new TemplateBindingExtension(FrameworkElement.MinWidthProperty));
        border3.SetValue(FrameworkElement.MinHeightProperty, new TemplateBindingExtension(FrameworkElement.MinHeightProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(FrameworkElement.HorizontalAlignmentProperty));
        border3.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(FrameworkElement.VerticalAlignmentProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        Create336(contentPresenter4);
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        Create431(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 200 of the dictionary (line 4700 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create434()
    {
        return new(typeof(ToggleButton), (Style)_resources[ResourceKeys.DefaultToggleButtonStyle]!);
    }

    /// <summary>Creates top level resource 202 of the dictionary (line 4740 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create436()
    {
        return new(typeof(Button), (Style)_resources[ResourceKeys.ToolBarButtonBaseStyle]!);
    }

    /// <summary>Creates top level resource 211 of the dictionary (line 4787 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create445()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("TextFillColorTertiaryBrush")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("0,3,3,0"));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        var textBlock5 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        textBlock5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        textBlock5.SetValue(TextBlock.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        textBlock5.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        textBlock5.SetValue(TextBlock.TextProperty, (string)_resources[ResourceKeys.ToolBarChevronDownGlyph]!);
        grid4.AppendChild(textBlock5);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter));
        grid4.AppendChild(contentPresenter6);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(FrameworkElement.WidthProperty, 0.0));
        controlTemplate2.Triggers.Add(trigger7);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 212 of the dictionary (line 4814 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create446()
    {
        var style1 = new Style(typeof(ToolBar));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text4));
        var dockPanel4 = new FrameworkElementFactory(typeof(DockPanel));
        var toggleButton5 = new FrameworkElementFactory(typeof(ToggleButton));
        toggleButton5.SetValue(ButtonBase.ClickModeProperty, ClickMode.Press);
        toggleButton5.SetValue(DockPanel.DockProperty, Dock.Right);
        toggleButton5.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(ToolBar.IsOverflowOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        toggleButton5.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(ToolBar.HasOverflowItemsProperty));
        toggleButton5.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.ToolBarOverflowButtonStyle]!);
        var popup6 = new FrameworkElementFactory(typeof(Popup), "OverflowPopup");
        popup6.SetValue(Popup.AllowsTransparencyProperty, true);
        popup6.SetValue(UIElement.FocusableProperty, false);
        popup6.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(ToolBar.IsOverflowOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup6.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup6.SetValue(Popup.PopupAnimationProperty, PopupAnimation.Slide);
        popup6.SetValue(Popup.StaysOpenProperty, false);
        var border7 = new FrameworkElementFactory(typeof(Border), TextDropDownBorder);
        Create447(border7);
        popup6.AppendChild(border7);
        toggleButton5.AppendChild(popup6);
        dockPanel4.AppendChild(toggleButton5);
        Create449(dockPanel4);
        border3.AppendChild(dockPanel4);
        var controlTemplate2 = new ControlTemplate(typeof(ToolBar)) { VisualTree = border3 };
        Create450(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4835 of the XAML).</summary>
    /// <param name="dockPanel4">The object to add to.</param>
    private void Create449(FrameworkElementFactory dockPanel4)
    {
        var thumb8 = new FrameworkElementFactory(typeof(Thumb), TextToolBarThumb);
        thumb8.SetValue(FrameworkElement.WidthProperty, Double10);
        thumb8.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.ToolBarThumbStyle]!);
        dockPanel4.AppendChild(thumb8);
        var toolBarPanel9 = new FrameworkElementFactory(typeof(ToolBarPanel), "PART_ToolBarPanel");
        toolBarPanel9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,1,2,2"));
        toolBarPanel9.SetValue(Panel.IsItemsHostProperty, true);
        dockPanel4.AppendChild(toolBarPanel9);
    }

    /// <summary>Creates top level resource 214 of the dictionary (line 4862 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create452()
    {
        var style1 = new Style(typeof(ToolTip));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("ToolTipForegroundBrush")));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.StatusFontFamilyKey)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.StatusFontSizeKey)));
        style1.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.StatusFontStyleKey)));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.StatusFontWeightKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ToolTipBackgroundBrush")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("ToolTipBorderBrush")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, new DynamicResourceExtension(ResourceKeys.ToolTipBorderThemeThickness)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, (Thickness)_resources[ResourceKeys.ToolTipBorderPadding]!));
        style1.Setters.Add(new Setter(FrameworkElement.MaxWidthProperty, (double)_resources[ResourceKeys.ToolTipMaxWidth]!));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text4));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var dropShadowEffect4 = new DropShadowEffect
        {
            BlurRadius = Double30,
            Direction = 0.0,
            Opacity = Double0_4,
            ShadowDepth = 0.0,
            Color = ThemeBuildSupport.ColorOf("#202020")
        };
        ThemeBuildSupport.Freeze(dropShadowEffect4);
        border3.SetValue(UIElement.EffectProperty, dropShadowEffect4);
        Create453(border3);
        var controlTemplate2 = new ControlTemplate(typeof(ToolTip)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 215 of the dictionary (line 4897 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create454()
    {
        return new(typeof(ToolTip), (Style)_resources[ResourceKeys.DefaultToolTipStyle]!);
    }

    /// <summary>Creates top level resource 217 of the dictionary (line 4939 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create458()
    {
        return new(typeof(TreeView), (Style)_resources[ResourceKeys.DefaultTreeViewStyle]!);
    }

    /// <summary>Creates top level resource 218 of the dictionary (line 4944 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create459()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultCollectionFocusVisualStyle)));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        var grid3 = new FrameworkElementFactory(typeof(Grid), TextChevronContainer);
        grid3.SetValue(FrameworkElement.WidthProperty, Double15);
        grid3.SetValue(FrameworkElement.HeightProperty, Double15);
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        grid3.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text05052));
        grid3.SetValue(UIElement.RenderTransformProperty, ThemeBuildSupport.Fresh(Create76));
        var textBlock4 = new FrameworkElementFactory(typeof(TextBlock), TextChevronIcon);
        textBlock4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        textBlock4.SetValue(TextBlock.FontSizeProperty, (double)_resources[ResourceKeys.TreeViewItemChevronSize]!);
        textBlock4.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        textBlock4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        textBlock4.SetValue(TextBlock.TextProperty, (string)_resources[ResourceKeys.TreeViewChevronRightGlyph]!);
        grid3.AppendChild(textBlock4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = grid3 };
        var trigger5 = new Trigger { Property = FrameworkElement.FlowDirectionProperty, Value = FlowDirection.RightToLeft };
        trigger5.Setters.Add(new Setter(TextBlock.TextProperty, (string)_resources[ResourceKeys.TreeViewChevronLeftGlyph]!, TextChevronIcon));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        var doubleAnimation9 = new DoubleAnimation { To = Double90, Duration = ThemeBuildSupport.DurationOf(Text00016) };
        doubleAnimation9.SetValue(Storyboard.TargetNameProperty, TextChevronContainer);
        doubleAnimation9.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, UIElement.RenderTransformProperty, RotateTransform.AngleProperty));
        var storyboard8 = new Storyboard();
        storyboard8.Children.Add(doubleAnimation9);
        var beginStoryboard7 = new BeginStoryboard { Storyboard = storyboard8 };
        trigger6.EnterActions.Add(beginStoryboard7);
        Create461(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 219 of the dictionary (line 4983 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create462()
    {
        var style1 = new Style(typeof(TreeViewItem));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultCollectionFocusVisualStyle)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("TreeViewItemForeground")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("TreeViewItemBackground")));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0002)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text4)));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition5);
        var border6 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border6.SetValue(Grid.RowProperty, 0);
        border6.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        border6.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(FrameworkElement.MarginProperty));
        var grid7 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition8.SetValue(ColumnDefinition.MinWidthProperty, Double19);
        grid7.AppendChild(columnDefinition8);
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create463(columnDefinition9);
        grid7.AppendChild(columnDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create464(columnDefinition10);
        grid7.AppendChild(columnDefinition10);
        Create465(grid7);
        border6.AppendChild(grid7);
        grid3.AppendChild(border6);
        Create466(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(TreeViewItem)) { VisualTree = grid3 };
        Create467(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create468(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5008 of the XAML).</summary>
    /// <param name="grid7">The object to add to.</param>
    private void Create465(FrameworkElementFactory grid7)
    {
        var rectangle11 = new FrameworkElementFactory(typeof(Rectangle), TextActiveRectangle);
        rectangle11.SetValue(Grid.ColumnProperty, 0);
        rectangle11.SetValue(FrameworkElement.WidthProperty, Double3);
        rectangle11.SetValue(FrameworkElement.HeightProperty, Double16);
        rectangle11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0000));
        rectangle11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        rectangle11.SetResourceReference(Shape.FillProperty, "TreeViewItemSelectionIndicatorForeground");
        rectangle11.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle11.SetValue(Rectangle.RadiusYProperty, Double2);
        rectangle11.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grid7.AppendChild(rectangle11);
        var toggleButton12 = new FrameworkElementFactory(typeof(ToggleButton), TextExpander);
        toggleButton12.SetValue(Grid.ColumnProperty, 0);
        toggleButton12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("8,0"));
        toggleButton12.SetValue(ButtonBase.ClickModeProperty, ClickMode.Press);
        toggleButton12.SetBinding(ToggleButton.IsCheckedProperty, new Binding { Path = new(TreeViewItem.IsExpandedProperty), RelativeSource = RelativeSource.TemplatedParent });
        toggleButton12.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.ExpandCollapseToggleButtonStyle]!);
        grid7.AppendChild(toggleButton12);
        var contentPresenter13 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_Header);
        contentPresenter13.SetValue(Grid.ColumnProperty, 1);
        contentPresenter13.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter13.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter13.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter13.SetValue(TextElement.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));
        grid7.AppendChild(contentPresenter13);
    }

    /// <summary>Creates top level resource 220 of the dictionary (line 5066 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create469()
    {
        return new(typeof(TreeViewItem), (Style)_resources[ResourceKeys.DefaultTreeViewItemStyle]!);
    }

    /// <summary>Creates top level resource 222 of the dictionary (line 5078 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create471()
    {
        return new(typeof(UserControl), (Style)_resources[ResourceKeys.DefaultUserControlStyle]!);
    }

    /// <summary>Creates top level resource 224 of the dictionary (line 5113 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create474()
    {
        var style1 = new Style(typeof(Window));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("WindowForeground")));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var adornerDecorator4 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        adornerDecorator4.AppendChild(contentPresenter5);
        border3.AppendChild(adornerDecorator4);
        var controlTemplate2 = new ControlTemplate(typeof(Window)) { VisualTree = border3 };
        var dataTrigger6 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger6.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.WindowBackground)));
        controlTemplate2.Triggers.Add(dataTrigger6);
        var dataTrigger7 = new DataTrigger { Binding = new Binding { Source = ThemeBuildSupport.DisableFluentThemeWindowBackdrop() }, Value = true };
        dataTrigger7.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.WindowBackground)));
        controlTemplate2.Triggers.Add(dataTrigger7);
        var dataTrigger8 = new DataTrigger { Binding = new Binding { Source = ThemeBuildSupport.IsWindows11OrNewer() }, Value = false };
        dataTrigger8.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.WindowBackground)));
        controlTemplate2.Triggers.Add(dataTrigger8);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        var trigger9 = new Trigger { Property = Window.ResizeModeProperty, Value = ResizeMode.CanResizeWithGrip };
        trigger9.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.WindowTemplateKey]!));
        style1.Triggers.Add(trigger9);
        var dataTrigger10 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger10.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.WindowBackground)));
        style1.Triggers.Add(dataTrigger10);
        Create475(style1);
        return style1;
    }

    /// <summary>Creates top level resource 225 of the dictionary (line 5154 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create476()
    {
        return new(typeof(Window), (Style)_resources[ResourceKeys.DefaultWindowStyle]!);
    }

    /// <summary>Adds the top level resources 1 to 24 to the dictionary.</summary>
    private void Build477()
    {
        _resources.Add(ResourceKeys.DefaultControlContextMenu, Create1());
        _resources.Add(ResourceKeys.DefaultControlFocusVisualStyle, Create2());
        _resources.Add(ResourceKeys.DefaultCollectionFocusVisualStyle, Create3());
        _resources.Add(SystemParameters.FocusVisualStyleKey, Create4());
        _resources.Add(ResourceKeys.SymbolThemeFontFamily, ThemeBuildSupport.FontFamilyOf("Segoe Fluent Icons, Segoe MDL2 Assets"));
        _resources.Add(ResourceKeys.TextFillColorLightPrimary, ThemeBuildSupport.ColorOf(TextFFFFFF));
        _resources.Add(ResourceKeys.TextFillColorLightSecondary, ThemeBuildSupport.ColorOf("#C5FFFFFF"));
        _resources.Add(ResourceKeys.TextFillColorLightTertiary, ThemeBuildSupport.ColorOf("#87FFFFFF"));
        _resources.Add(ResourceKeys.TextFillColorLightDisabled, ThemeBuildSupport.ColorOf("#5DFFFFFF"));
        _resources.Add(ResourceKeys.TextFillColorLightInverse, ThemeBuildSupport.ColorOf(TextE4000000));
        _resources.Add("TextFillColorLightPrimaryBrush", Create5());
        _resources.Add("TextFillColorLightSecondaryBrush", Create6());
        _resources.Add("TextFillColorLightTertiaryBrush", Create7());
        _resources.Add("TextFillColorLightDisabledBrush", Create8());
        _resources.Add("TextFillColorLightInverseBrush", Create9());
        _resources.Add(ResourceKeys.TextFillColorDarkPrimary, ThemeBuildSupport.ColorOf(TextE4000000));
        _resources.Add(ResourceKeys.TextFillColorDarkSecondary, ThemeBuildSupport.ColorOf("#BE000000"));
        _resources.Add(ResourceKeys.TextFillColorDarkTertiary, ThemeBuildSupport.ColorOf("#A2000000"));
        _resources.Add(ResourceKeys.TextFillColorDarkDisabled, ThemeBuildSupport.ColorOf("#5C000000"));
        _resources.Add(ResourceKeys.TextFillColorDarkInverse, ThemeBuildSupport.ColorOf(TextFFFFFF));
        _resources.Add("TextFillColorDarkPrimaryBrush", Create10());
        _resources.Add("TextFillColorDarkSecondaryBrush", Create11());
        _resources.Add("TextFillColorDarkTertiaryBrush", Create12());
        _resources.Add("TextFillColorDarkDisabledBrush", Create13());
    }

    /// <summary>Adds the top level resources 25 to 48 to the dictionary.</summary>
    private void Build478()
    {
        _resources.Add("TextFillColorDarkInverseBrush", Create14());
        _resources.Add(ResourceKeys.ApplicationBackgroundColorLight, ThemeBuildSupport.ColorOf("#FFFAFAFA"));
        _resources.Add("ApplicationBackgroundColorLightBrush", Create15());
        _resources.Add(ResourceKeys.ApplicationBackgroundColorDark, ThemeBuildSupport.ColorOf("#FF202020"));
        _resources.Add("ApplicationBackgroundColorDarkBrush", Create16());
        _resources.Add(ResourceKeys.ControlStrongFillColorLight, ThemeBuildSupport.ColorOf("#B3FFFFFF"));
        _resources.Add("ControlStrongFillColorLightBrush", Create17());
        _resources.Add(ResourceKeys.ControlStrongFillColorDark, ThemeBuildSupport.ColorOf("#72000000"));
        _resources.Add("ControlStrongFillColorDarkBrush", Create18());
        _resources.Add("DefaultIconFontSize", Double16);
        _resources.Add("ControlContentThemeFontSize", Double14);
        _resources.Add(ResourceKeys.ControlCornerRadius, ThemeBuildSupport.CornerRadiusOf("4,4,4,4"));
        _resources.Add(ResourceKeys.OverlayCornerRadius, ThemeBuildSupport.CornerRadiusOf(Text8888));
        _resources.Add(ResourceKeys.PopupCornerRadius, ThemeBuildSupport.CornerRadiusOf(Text8888));
        _resources.Add(ResourceKeys.TextControlBorderThemeThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(ResourceKeys.TextControlThemePadding, ThemeBuildSupport.ThicknessOf("10,5,6,6"));
        _resources.Add("ContentControlFontSize", Double14);
        _resources.Add(ResourceKeys.TextControlThemeMinHeight, Double32);
        _resources.Add(ResourceKeys.TextControlThemeMinWidth, 0.0);
        _resources.Add("TreeViewItemMultiSelectCheckBoxMinHeight", Double24);
        _resources.Add("TreeViewItemPresenterMargin", 0.0);
        _resources.Add("TreeViewItemPresenterPadding", 0.0);
        _resources.Add("TimePickerHostPadding", ThemeBuildSupport.ThicknessOf(Text0102));
        _resources.Add("DatePickerHostPadding", ThemeBuildSupport.ThicknessOf(Text0102));
    }

    /// <summary>Adds the top level resources 49 to 72 to the dictionary.</summary>
    private void Build479()
    {
        _resources.Add("DatePickerHostMonthPadding", ThemeBuildSupport.ThicknessOf("9,0,0,1"));
        _resources.Add(ResourceKeys.TextControlErrorBorderPadding, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add("ComboBoxMinHeight", Double24);
        _resources.Add("NavigationViewItemOnLeftMinHeight", Double32);
        _resources.Add(ResourceKeys.ButtonPadding, ThemeBuildSupport.ThicknessOf(Text115116));
        _resources.Add(ResourceKeys.ButtonBorderThemeThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add("ButtonIconMargin", ThemeBuildSupport.ThicknessOf(Text0080));
        _resources.Add(ResourceKeys.DefaultButtonStyle, Create19());
        _resources.Add("AccentButtonStyle", Create22());
        _resources.Add(typeof(ButtonBase), Create25());
        _resources.Add(typeof(Button), Create26());
        _resources.Add(ResourceKeys.DefaultCalendarDayButtonStyle, Create27());
        _resources.Add(ResourceKeys.DefaultCalendarButtonStyle, Create34());
        _resources.Add(ResourceKeys.DefaultCalendarItemStyle, Create39());
        _resources.Add(ResourceKeys.DefaultCalendarStyle, Create53());
        _resources.Add(typeof(Calendar), Create54());
        _resources.Add("FallbackColor", ThemeBuildSupport.ColorOf("#FFFF0000"));
        _resources.Add(ResourceKeys.CheckBoxBorderThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(ResourceKeys.CheckBoxPadding, ThemeBuildSupport.ThicknessOf("8,5,0,0"));
        _resources.Add(ResourceKeys.CheckBoxIconSize, Double14);
        _resources.Add(ResourceKeys.CheckBoxSize, Double20);
        _resources.Add(ResourceKeys.CheckBoxCheckedGlyph, Text175);
        _resources.Add(ResourceKeys.CheckBoxIndeterminateGlyph, Text177);
        _resources.Add(ResourceKeys.CheckBoxHeight, Double32);
    }

    /// <summary>Adds the top level resources 73 to 96 to the dictionary.</summary>
    private void Build480()
    {
        _resources.Add(ResourceKeys.CheckBoxMinWidth, Double120);
        _resources.Add(ResourceKeys.DefaultCheckBoxStyle, Create55());
        _resources.Add(typeof(CheckBox), Create63());
        _resources.Add(new DataTemplateKey(typeof(CollectionViewGroup)), Create64());
        _resources.Add("ComboBoxAccentBorderThemeThickness", ThemeBuildSupport.ThicknessOf(Text0002));
        _resources.Add("ComboBoxChevronMargin", ThemeBuildSupport.ThicknessOf("8,0,10,0"));
        _resources.Add(ResourceKeys.ComboBoxPadding, ThemeBuildSupport.ThicknessOf("12,5,0,7"));
        _resources.Add("ComboBoxEditableTextPadding", ThemeBuildSupport.ThicknessOf(Text115386));
        _resources.Add(ResourceKeys.ComboBoxBorderThemeThickness, ThemeBuildSupport.ThicknessOf(Text1111));
        _resources.Add(ResourceKeys.ComboBoxChevronSize, Double10);
        _resources.Add(ResourceKeys.ComboBoxPopupMinHeight, Double32);
        _resources.Add(ResourceKeys.ComboBoxChevronDownGlyph, Text244);
        _resources.Add(ResourceKeys.ComboBoxDropDownButtonBackgroundCornerRadius, ThemeBuildSupport.CornerRadiusOf(Text4));
        _resources.Add(ResourceKeys.ComboBoxItemMargin, ThemeBuildSupport.ThicknessOf("3,2,3,0"));
        _resources.Add(ResourceKeys.ComboBoxItemContentMargin, ThemeBuildSupport.ThicknessOf("10,8,8,8"));
        _resources.Add(ResourceKeys.DefaultComboBoxTextBoxStyle, Create65());
        _resources.Add(ResourceKeys.DefaultComboBoxToggleButtonStyle, Create69());
        _resources.Add(ResourceKeys.DefaultComboBoxItemStyle, Create70());
        _resources.Add(ResourceKeys.DefaultComboBoxTemplate, Create73());
        _resources.Add(ResourceKeys.EditableComboBoxTemplate, Create83());
        _resources.Add(ResourceKeys.DefaultComboBoxStyle, Create93());
        _resources.Add(typeof(ComboBoxItem), Create94());
        _resources.Add(typeof(ComboBox), Create95());
        _resources.Add(typeof(ContentControl), Create96());
    }

    /// <summary>Adds the top level resources 97 to 120 to the dictionary.</summary>
    private void Build481()
    {
        _resources.Add(ResourceKeys.ContextMenuBorderThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(ResourceKeys.DefaultContextMenuStyle, Create97());
        _resources.Add(typeof(ContextMenu), Create101());
        _resources.Add(ResourceKeys.BooleanToVisibilityConverter, Create102());
        _resources.Add("DefaultDataGridFontSize", Double14);
        _resources.Add("DisabledControlLightColor", ThemeBuildSupport.ColorOf("#FFE8EDF9"));
        _resources.Add("DisabledControlDarkColor", ThemeBuildSupport.ColorOf("#FFC5CBF9"));
        _resources.Add("DisabledForegroundColor", ThemeBuildSupport.ColorOf("#FF888888"));
        _resources.Add(ResourceKeys.ControlLightColor, ThemeBuildSupport.ColorOf(TextWhite));
        _resources.Add(ResourceKeys.ControlMediumColor, ThemeBuildSupport.ColorOf("#FF7381F9"));
        _resources.Add("ControlDarkColor", ThemeBuildSupport.ColorOf(TextFF211AA9));
        _resources.Add(ResourceKeys.ControlMouseOverColor, ThemeBuildSupport.ColorOf("#FF3843C4"));
        _resources.Add("ControlPressedColor", ThemeBuildSupport.ColorOf(TextFF211AA9));
        _resources.Add(ResourceKeys.GlyphColor, ThemeBuildSupport.ColorOf("#FF444444"));
        _resources.Add(ResourceKeys.DataGridCheckBoxCheckedGlyph, Text175);
        _resources.Add(ResourceKeys.DataGridCheckBoxIndeterminateGlyph, Text177);
        _resources.Add("MenuPopupBrush", Create103());
        _resources.Add("ProgressBarIndicatorAnimatedFill", Create104());
        _resources.Add(new ComponentResourceKey(typeof(DataGrid), TextDataGridSelectAllButtonStyle), Create105());
        _resources.Add(ResourceKeys.DataGridCellFocusVisual, Create109());
        _resources.Add(ResourceKeys.DefaultDataGridCellStyle, Create110());
        _resources.Add(ResourceKeys.DefaultDataGridRowStyle, Create112());
        _resources.Add(ResourceKeys.RowHeaderGripperStyle, Create115());
        _resources.Add(ResourceKeys.DefaultDataGridRowHeaderStyle, Create116());
    }

    /// <summary>Adds the top level resources 121 to 144 to the dictionary.</summary>
    private void Build482()
    {
        _resources.Add(ResourceKeys.ColumnHeaderGripperStyle, Create119());
        _resources.Add(ResourceKeys.DataGridColumnHeaderMinHeight, Double32);
        _resources.Add(ResourceKeys.DataGridHeaderDropSeparatorCornerRadius, ThemeBuildSupport.CornerRadiusOf(Text2));
        _resources.Add(ResourceKeys.DataGridHeaderDropSeparatorPadding, ThemeBuildSupport.ThicknessOf("0,4"));
        _resources.Add(ResourceKeys.DataGridColumnHeaderPadding, ThemeBuildSupport.ThicknessOf("4,0"));
        _resources.Add(ResourceKeys.DataGridHeaderDropSeparatorWidth, Double4);
        _resources.Add(ResourceKeys.DataGridColumnFloatingHeaderOpacity, Double0_8);
        _resources.Add(ResourceKeys.DataGridColumnFloatingHeaderBorderThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(ResourceKeys.DataGridSortIndicatorIconFontSize, Double8);
        _resources.Add(ResourceKeys.DataGridSortIndicatorIconMargin, ThemeBuildSupport.ThicknessOf("4,4,2,4"));
        _resources.Add(ResourceKeys.DefaultDataGridColumnFloatingHeaderStyle, Create120());
        _resources.Add(ResourceKeys.DefaultDataGridHeaderDropSeparatorStyle, Create121());
        _resources.Add(ResourceKeys.DefaultDataGridColumnHeaderStyle, Create122());
        _resources.Add(ResourceKeys.DefaultDataGridColumnHeadersPresenterStyle, Create126());
        _resources.Add("DefaultDataGridCellsPresenterStyle", Create127());
        _resources.Add("DefaultDragIndicatorStyleStyle", Create128());
        _resources.Add("TextBoxStyle", Create129());
        _resources.Add(ResourceKeys.DefaultDataGridStyle, Create130());
        _resources.Add(ResourceKeys.FallbackBrushConverter, Create139());
        _resources.Add(ResourceKeys.DataGridCheckBoxPadding, ThemeBuildSupport.ThicknessOf(Text115116));
        _resources.Add(ResourceKeys.DataGridCheckBoxBorderThemeThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(ResourceKeys.DataGridCheckBoxContentMargin, ThemeBuildSupport.ThicknessOf("8,0,0,0"));
        _resources.Add(ResourceKeys.DataGridCheckBoxIconSize, Double14);
        _resources.Add(ResourceKeys.DataGridCheckBoxHeight, Double22);
    }

    /// <summary>Adds the top level resources 145 to 168 to the dictionary.</summary>
    private void Build483()
    {
        _resources.Add(ResourceKeys.DataGridCheckBoxWidth, Double22);
        _resources.Add(ResourceKeys.DataGridCheckBoxElementDefaultStyle, Create140());
        _resources.Add("DataGridCheckBoxEditingElementDefaultStyle", Create146());
        _resources.Add(typeof(DataGridColumnHeadersPresenter), Create147());
        _resources.Add(typeof(DataGridColumnHeader), Create148());
        _resources.Add(DataGridColumnHeader.ColumnHeaderDropSeparatorStyleKey, Create149());
        _resources.Add(DataGridColumnHeader.ColumnFloatingHeaderStyleKey, Create128());
        _resources.Add(typeof(DataGrid), Create151());
        _resources.Add("DatePickerBorderThemeThickness", ThemeBuildSupport.ThicknessOf(Text1110));
        _resources.Add("DatePickerAccentBorderThemeThickness", ThemeBuildSupport.ThicknessOf(Text00012));
        _resources.Add("DatePickerLeftIconMargin", ThemeBuildSupport.ThicknessOf(Text10800));
        _resources.Add("DatePickerRightIconMargin", ThemeBuildSupport.ThicknessOf(Text08100));
        _resources.Add("DatePickerCalendarButtonPadding", ThemeBuildSupport.ThicknessOf(Text0000));
        _resources.Add("DatePickerCalendarButtonHeight", Double24);
        _resources.Add("CalendarGlyph", Text472);
        _resources.Add(ResourceKeys.DatePickerCalendarButtonMargin, ThemeBuildSupport.ThicknessOf(Text0444));
        _resources.Add(ResourceKeys.DatePickerBorderThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(ResourceKeys.DatePickerCalendarButtonIconSize, Double12);
        _resources.Add(ResourceKeys.DatePickerCalendarGlyph, Text472);
        _resources.Add(ResourceKeys.DefaultDatePickerTextBoxStyle, Create152());
        _resources.Add(ResourceKeys.DatePickerCalendarStyle, Create157());
        _resources.Add(ResourceKeys.DefaultDatePickerStyle, Create158());
        _resources.Add(typeof(DatePickerTextBox), Create164());
        _resources.Add(typeof(DatePicker), Create165());
    }

    /// <summary>Adds the top level resources 169 to 192 to the dictionary.</summary>
    private void Build484()
    {
        _resources.Add(typeof(FlowDocument), Create166());
        _resources.Add(typeof(TextBlock), Create167());
        _resources.Add(typeof(Bold), Create168());
        _resources.Add(typeof(Italic), Create169());
        _resources.Add(typeof(Underline), Create170());
        _resources.Add(typeof(Paragraph), Create171());
        _resources.Add(typeof(List), Create172());
        _resources.Add(typeof(Floater), Create173());
        _resources.Add(new DataTemplateKey(typeof(FlowDocument)), Create174());
        _resources.Add(new DataTemplateKey(typeof(FixedDocument)), Create175());
        _resources.Add(new DataTemplateKey(typeof(FixedDocumentSequence)), Create176());
        _resources.Add(typeof(DocumentViewer), Create177());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), "DocumentGridPageContainerWithBorder"), Create181());
        _resources.Add(ResourceKeys.ExpanderPadding, ThemeBuildSupport.ThicknessOf("11,11,11,11"));
        _resources.Add(ResourceKeys.ExpanderBorderThemeThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(ResourceKeys.ExpanderChevronSize, Double12);
        _resources.Add(ResourceKeys.AnimationFactorToValueConverter, Create183());
        _resources.Add(ResourceKeys.ExpanderChevronUpGlyph, "\ue70e");
        _resources.Add(ResourceKeys.ExpanderChevronDownGlyph, Text244);
        _resources.Add(ResourceKeys.ExpanderChevronLeftGlyph, Text518);
        _resources.Add(ResourceKeys.ExpanderChevronRightGlyph, Text520);
        _resources.Add(ResourceKeys.DefaultExpanderToggleButtonDownStyle, Create184());
        _resources.Add(ResourceKeys.DefaultExpanderToggleButtonUpStyle, Create188());
        _resources.Add(ResourceKeys.DefaultExpanderToggleButtonLeftStyle, Create192());
    }

    /// <summary>Adds the top level resources 193 to 216 to the dictionary.</summary>
    private void Build485()
    {
        _resources.Add(ResourceKeys.DefaultExpanderToggleButtonRightStyle, Create196());
        _resources.Add(ResourceKeys.DefaultExpanderStyle, Create200());
        _resources.Add(typeof(Expander), Create212());
        _resources.Add(ResourceKeys.JournalEntryUnifiedViewConverter, Create213());
        _resources.Add(ResourceKeys.FrameMenuItemBorderThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(ResourceKeys.FramePadding, ThemeBuildSupport.ThicknessOf(Text0));
        _resources.Add(ResourceKeys.FrameMenuItemChevronDownGlyph, Text244);
        _resources.Add(ResourceKeys.FrameMenuItemArrowLeftGlyph, Text560);
        _resources.Add(ResourceKeys.FrameMenuItemArrowRightGlyph, Text562);
        _resources.Add(ResourceKeys.FrameMenuiItemCurrentGlyph, "\ue915");
        _resources.Add(ResourceKeys.FrameNavigationButtonJournalEntryStyle, Create214());
        _resources.Add(ResourceKeys.FrameTemplateKey, Create218());
        _resources.Add(ResourceKeys.DefaultFrameStyle, Create222());
        _resources.Add(typeof(Frame), Create223());
        _resources.Add(ResourceKeys.GridsplitterThumbHeight, Double24);
        _resources.Add(ResourceKeys.GridsplitterThumbWidth, Double4);
        _resources.Add(ResourceKeys.GridsplitterThumbRadius, Double2);
        _resources.Add(ResourceKeys.GridsplitterMinHeight, Double8);
        _resources.Add("GridsplitterMinWidth", Double8);
        _resources.Add(ResourceKeys.GridsplitterPadding, ThemeBuildSupport.ThicknessOf(Text4));
        _resources.Add(ResourceKeys.DefaultGridSplitterStyle, Create224());
        _resources.Add(typeof(GridSplitter), Create227());
        _resources.Add(ResourceKeys.GridViewColumnHeaderMinHeight, Double32);
        _resources.Add(ResourceKeys.DefaultGridViewColumnHeaderGripper, Create228());
    }

    /// <summary>Adds the top level resources 217 to 240 to the dictionary.</summary>
    private void Build486()
    {
        _resources.Add(ResourceKeys.DefaultGridViewColumnHeaderStyle, Create229());
        _resources.Add(typeof(GridViewColumnHeader), Create232());
        _resources.Add(GridView.GridViewScrollViewerStyleKey, Create233());
        _resources.Add(ResourceKeys.GridViewTemplate, Create239());
        _resources.Add(ResourceKeys.GroupBoxPadding, ThemeBuildSupport.ThicknessOf("0,0,0,16"));
        _resources.Add(ResourceKeys.GroupBoxHeaderFontSize, Double20);
        _resources.Add(ResourceKeys.GroupBoxHeaderMargin, ThemeBuildSupport.ThicknessOf("0,4,0,12"));
        _resources.Add(ResourceKeys.GroupBoxBorderThickness, ThemeBuildSupport.ThicknessOf(Text0));
        _resources.Add(ResourceKeys.DefaultGroupBoxStyle, Create240());
        _resources.Add(typeof(GroupBox), Create242());
        _resources.Add(typeof(GroupItem), Create243());
        _resources.Add(typeof(HeaderedContentControl), Create244());
        _resources.Add(ResourceKeys.DefaultHyperlinkStyle, Create245());
        _resources.Add(typeof(Hyperlink), Create246());
        _resources.Add(ResourceKeys.DefaultItemsControlStyle, Create247());
        _resources.Add(typeof(ItemsControl), Create248());
        _resources.Add(ResourceKeys.DefaultLabelStyle, Create249());
        _resources.Add(typeof(Label), Create250());
        _resources.Add(ResourceKeys.DefaultListBoxStyle, Create251());
        _resources.Add(typeof(ListBox), Create254());
        _resources.Add(ResourceKeys.ListBoxItemPadding, ThemeBuildSupport.ThicknessOf(Text12));
        _resources.Add(ResourceKeys.ListBoxItemMargin, ThemeBuildSupport.ThicknessOf(Text0));
        _resources.Add(ResourceKeys.DefaultListBoxItemStyle, Create255());
        _resources.Add(typeof(ListBoxItem), Create258());
    }

    /// <summary>Adds the top level resources 241 to 264 to the dictionary.</summary>
    private void Build487()
    {
        _resources.Add(ResourceKeys.ViewIsGridViewConverter, Create259());
        _resources.Add(ResourceKeys.ListViewTemplate, Create260());
        _resources.Add(ResourceKeys.BaseListViewStyle, Create263());
        _resources.Add(ResourceKeys.DefaultListViewStyle, Create264());
        _resources.Add(typeof(ListView), Create265());
        _resources.Add(GridView.GridViewStyleKey, Create266());
        _resources.Add(ResourceKeys.ListViewItemMinHeight, Double40);
        _resources.Add(ResourceKeys.ListViewItemMinWidth, Double88);
        _resources.Add(ResourceKeys.ListViewItemPadding, ThemeBuildSupport.ThicknessOf("16,0,12,0"));
        _resources.Add(ResourceKeys.ListViewItemMargin, ThemeBuildSupport.ThicknessOf(Text0002));
        _resources.Add(ResourceKeys.DefaultListViewItemStyle, Create267());
        _resources.Add(GridView.GridViewItemContainerStyleKey, Create270());
        _resources.Add(typeof(ListViewItem), Create272());
        _resources.Add(ResourceKeys.DefaultMenuStyle, Create273());
        _resources.Add(typeof(Menu), Create274());
        _resources.Add(ResourceKeys.MenuItemChevronRightGlyph, Text520);
        _resources.Add(ResourceKeys.MenuItemCheckedGlyph, Text175);
        _resources.Add(ResourceKeys.DefaultScrollViewerStyle, Create275());
        _resources.Add(typeof(ScrollViewer), Create277());
        _resources.Add(ResourceKeys.MenuItemScrollViewerStyle, Create278());
        _resources.Add(MenuItem.SeparatorStyleKey, Create279());
        _resources.Add(MenuItem.TopLevelHeaderTemplateKey, Create280());
        _resources.Add(MenuItem.TopLevelItemTemplateKey, Create287());
        _resources.Add(MenuItem.SubmenuItemTemplateKey, Create290());
    }

    /// <summary>Adds the top level resources 265 to 288 to the dictionary.</summary>
    private void Build488()
    {
        _resources.Add(MenuItem.SubmenuHeaderTemplateKey, Create294());
        _resources.Add(ResourceKeys.DefaultMenuItemStyle, Create301());
        _resources.Add(typeof(MenuItem), Create303());
        _resources.Add(ResourceKeys.NavigationWindowMenuItemChevronDownGlyph, Text244);
        _resources.Add(ResourceKeys.NavigationWindowMenuItemArrowLeftGlyph, Text560);
        _resources.Add(ResourceKeys.NavigationWindowMenuItemArrowRightGlyph, Text562);
        _resources.Add(ResourceKeys.NavigationWindowTemplateKey, Create304());
        _resources.Add(ResourceKeys.DefaultNavigationWindowStyle, Create308());
        _resources.Add(typeof(NavigationWindow), Create309());
        _resources.Add(ResourceKeys.DefaultPageStyle, Create310());
        _resources.Add(typeof(Page), Create311());
        _resources.Add("PasswordBoxAccentBorderThemeThickness", ThemeBuildSupport.ThicknessOf(Text00012));
        _resources.Add("PasswordBoxLeftIconMargin", ThemeBuildSupport.ThicknessOf(Text10800));
        _resources.Add("PasswordBoxRightIconMargin", ThemeBuildSupport.ThicknessOf(Text08100));
        _resources.Add("PasswordBoxButtonMargin", ThemeBuildSupport.ThicknessOf("0,5,4,0"));
        _resources.Add("PasswordBoxButtonPadding", ThemeBuildSupport.ThicknessOf(Text0000));
        _resources.Add("PasswordBoxButtonHeight", Double24);
        _resources.Add("PasswordBoxButtonIconSize", Double14);
        _resources.Add(ResourceKeys.PasswordBoxBorderThemeThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(ResourceKeys.DefaultPasswordBoxContextMenu, Create312());
        _resources.Add(ResourceKeys.DefaultPasswordBoxStyle, Create313());
        _resources.Add(typeof(PasswordBox), Create317());
        _resources.Add(typeof(ProgressBar), Create318());
        _resources.Add(ResourceKeys.RadioButtonCheckGlyphSize, Double12);
    }

    /// <summary>Adds the top level resources 289 to 312 to the dictionary.</summary>
    private void Build489()
    {
        _resources.Add("RadioButtonOuterEllipseSize", Double20);
        _resources.Add(ResourceKeys.RadioButtonStrokeThickness, 1.0);
        _resources.Add(ResourceKeys.RadioButtonPadding, ThemeBuildSupport.ThicknessOf("8,6,0,0"));
        _resources.Add(ResourceKeys.DefaultRadioButtonStyle, Create323());
        _resources.Add(typeof(RadioButton), Create334());
        _resources.Add(ResourceKeys.RepeatButtonPadding, ThemeBuildSupport.ThicknessOf(Text115116));
        _resources.Add(ResourceKeys.RepeatButtonBorderThemeThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add("RepeatButtonIconMargin", ThemeBuildSupport.ThicknessOf(Text0080));
        _resources.Add(ResourceKeys.DefaultRepeatButtonStyle, Create335());
        _resources.Add(typeof(RepeatButton), Create338());
        _resources.Add(ResourceKeys.ResizeGripMinHeight, Double12);
        _resources.Add(ResourceKeys.ResizeGripMinWidth, Double12);
        _resources.Add(ResourceKeys.ResizeGripIconSize, Double8);
        _resources.Add(ResourceKeys.ResizeGripIconGlyph, "\uf169");
        _resources.Add(ResourceKeys.DefaultResizeGripStyle, Create339());
        _resources.Add(typeof(ResizeGrip), Create340());
        _resources.Add("RichTextBoxAccentBorderThemeThickness", ThemeBuildSupport.ThicknessOf(Text00012));
        _resources.Add(ResourceKeys.DefaultRichTextBoxStyle, Create341());
        _resources.Add(typeof(RichTextBox), Create345());
        _resources.Add(ResourceKeys.ScrollAnimationDuration, ThemeBuildSupport.DurationOf(Text00016));
        _resources.Add(ResourceKeys.ButtonHoverAnimationDuration, ThemeBuildSupport.DurationOf(Text00016));
        _resources.Add(ResourceKeys.LineButtonHeight, Double12);
        _resources.Add(ResourceKeys.LineButtonWidth, Double12);
        _resources.Add(ResourceKeys.ScrollBarButtonArrowIconFontSize, Double8);
    }

    /// <summary>Adds the top level resources 313 to 336 to the dictionary.</summary>
    private void Build490()
    {
        _resources.Add(ResourceKeys.ScrollBarCaretUpGlyph, "\ueddb");
        _resources.Add(ResourceKeys.ScrollBarCaretDownGlyph, "\ueddc");
        _resources.Add(ResourceKeys.ScrollBarCaretLeftGlyph, "\uedd9");
        _resources.Add(ResourceKeys.ScrollBarCaretRightGlyph, "\uedda");
        _resources.Add(ResourceKeys.ScrollBarLineButtonStyle, Create346());
        _resources.Add(ResourceKeys.ScrollBarPageButtonStyle, Create348());
        _resources.Add(ResourceKeys.ScrollBarThumbStyle, Create349());
        _resources.Add(ResourceKeys.VerticalScrollBarTemplate, Create350());
        _resources.Add(ResourceKeys.HorizontalScrollBarTemplate, Create353());
        _resources.Add(ResourceKeys.DefaultScrollBarStyle, Create356());
        _resources.Add(typeof(ScrollBar), Create357());
        _resources.Add(ResourceKeys.DefaultSeparatorStyle, Create358());
        _resources.Add(typeof(Separator), Create359());
        _resources.Add(ResourceKeys.SliderButtonStyle, Create360());
        _resources.Add(ResourceKeys.SliderThumbStyle, Create361());
        _resources.Add(ResourceKeys.HorizontalSliderTemplate, Create364());
        _resources.Add(ResourceKeys.VerticalSliderTemplate, Create369());
        _resources.Add(typeof(Slider), Create374());
        _resources.Add(StatusBar.SeparatorStyleKey, Create375());
        _resources.Add(typeof(StatusBar), Create376());
        _resources.Add(ResourceKeys.StatusBarItemPadding, ThemeBuildSupport.ThicknessOf(Text4));
        _resources.Add(ResourceKeys.DefaultStatusBarItemStyle, Create377());
        _resources.Add(typeof(StatusBarItem), Create378());
        _resources.Add(ResourceKeys.DefaultTopTabControlStyle, Create379());
    }

    /// <summary>Adds the top level resources 337 to 360 to the dictionary.</summary>
    private void Build491()
    {
        _resources.Add(ResourceKeys.DefaultBottomTabControlStyle, Create383());
        _resources.Add(ResourceKeys.DefaultLeftTabControlStyle, Create387());
        _resources.Add(ResourceKeys.DefaultRightTabControlStyle, Create391());
        _resources.Add(ResourceKeys.DefaultTabControlStyle, Create395());
        _resources.Add(ResourceKeys.DefaultTabItemStyle, Create396());
        _resources.Add(typeof(TabControl), Create402());
        _resources.Add(typeof(TabItem), Create403());
        _resources.Add(ResourceKeys.CaptionTextBlockFontSize, Double12);
        _resources.Add(ResourceKeys.BodyTextBlockFontSize, Double14);
        _resources.Add(ResourceKeys.SubtitleTextBlockFontSize, Double20);
        _resources.Add(ResourceKeys.TitleTextBlockFontSize, Double28);
        _resources.Add(ResourceKeys.TitleLargeTextBlockFontSize, Double40);
        _resources.Add(ResourceKeys.DisplayTextBlockFontSize, Double68);
        _resources.Add(ResourceKeys.BaseTextBlockStyle, Create404());
        _resources.Add("CaptionTextBlockStyle", Create405());
        _resources.Add("BodyTextBlockStyle", Create406());
        _resources.Add("BodyStrongTextBlockStyle", Create407());
        _resources.Add("SubtitleTextBlockStyle", Create408());
        _resources.Add("TitleTextBlockStyle", Create409());
        _resources.Add("TitleLargeTextBlockStyle", Create410());
        _resources.Add("DisplayTextBlockStyle", Create411());
        _resources.Add("TextBoxAccentBorderThemeThickness", ThemeBuildSupport.ThicknessOf(Text00012));
        _resources.Add("TextBoxLeftIconMargin", ThemeBuildSupport.ThicknessOf("10,0,0,0"));
        _resources.Add("TextBoxRightIconMargin", ThemeBuildSupport.ThicknessOf("0,0,10,0"));
    }
}
