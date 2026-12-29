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
        trigger8.Setters.Add(new Setter(FrameworkElement.MarginProperty, (Thickness)_resources[TextTextBoxClearButtonMargin]!, TextDeleteButton));
        controlTemplate1.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = TextBox.TextProperty, Value = string.Empty };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextDeleteButton));
        controlTemplate1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = TextBoxBase.IsReadOnlyProperty, Value = true };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextDeleteButton));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger11.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("TextControlBackgroundPointerOver"), TextContentBorder));
        trigger11.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(TextTextControlBorderBrushPointe), TextContentBorder));
        trigger11.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(TextTextControlForegroundPointer), TextPART_ContentHost));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsFocusedProperty, Value = true };
        trigger12.Setters.Add(new Setter(Border.BorderThicknessProperty, new DynamicResourceExtension(TextTextControlBorderThemeThickn2), TextContentBorder));
        trigger12.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(TextTextControlBackgroundFocused), TextContentBorder));
        trigger12.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(TextTextControlBorderBrushFocuse), TextContentBorder));
        trigger12.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(TextTextControlForegroundFocused), TextPART_ContentHost));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true, SourceName = TextDeleteButton };
        trigger13.Setters.Add(new Setter(Border.BorderThicknessProperty, new DynamicResourceExtension(TextTextControlBorderThemeThickn2), TextContentBorder));
        trigger13.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(TextTextControlBackgroundFocused), TextContentBorder));
        trigger13.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(TextTextControlBorderBrushFocuse), TextContentBorder));
        trigger13.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(TextTextControlForegroundFocused), TextPART_ContentHost));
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
        border2.SetResourceReference(Border.BorderThicknessProperty, TextTextControlBorderThemeThickn);
        border2.SetResourceReference(Border.CornerRadiusProperty, TextControlCornerRadius);
        border2.SetValue(Border.PaddingProperty, (Thickness)_resources[TextTextControlErrorBorderPaddin]!);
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
        style1.Setters.Add(new Setter(Validation.ErrorTemplateProperty, new DynamicResourceExtension(TextDefaultTextBoxInvalidationSt)));
        style1.Setters.Add(new Setter(FrameworkElement.ContextMenuProperty, new DynamicResourceExtension(TextDefaultControlContextMenu)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(TextTextControlForeground)));
        style1.Setters.Add(new Setter(TextBoxBase.CaretBrushProperty, new DynamicResourceExtension(TextTextControlForeground)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(TextTextControlBackground)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(TextTextControlElevationBorderBr)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, new DynamicResourceExtension(TextTextControlBorderThemeThickn)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Top));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(TextTextControlThemeMinHeight)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(TextTextControlThemeMinWidth)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, new DynamicResourceExtension(TextTextControlThemePadding)));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(TextControlCornerRadius)));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.IBeam));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(TextBoxBase.SelectionBrushProperty, new DynamicResourceExtension(TextTextControlSelectionHighligh)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[TextDefaultTextBoxControlTemplat]!));
        return style1;
    }

    /// <summary>Creates top level resource 195 of the dictionary (line 4588 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create425()
    {
        return new(typeof(TextBoxBase), (Style)_resources[TextDefaultTextBoxBaseStyle]!);
    }

    /// <summary>Creates top level resource 196 of the dictionary (line 4589 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create426()
    {
        return new(typeof(TextBox), (Style)_resources[TextDefaultTextBoxStyle]!);
    }

    /// <summary>Creates top level resource 198 of the dictionary (line 4610 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create428()
    {
        return new(typeof(Thumb), (Style)_resources[TextDefaultThumbStyle]!);
    }

    /// <summary>Creates top level resource 199 of the dictionary (line 4614 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create429()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(TextDefaultControlFocusVisualSty)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ToggleButtonBackground")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("ToggleButtonForeground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(TextControlElevationBorderBrush)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, (Thickness)_resources[TextToggleButtonBorderThemeThick]!));
        style1.Setters.Add(new Setter(Control.PaddingProperty, (Thickness)_resources[TextToggleButtonPadding]!));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Normal));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(TextControlCornerRadius)));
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
        return new(typeof(ToggleButton), (Style)_resources[TextDefaultToggleButtonStyle]!);
    }

    /// <summary>Creates top level resource 202 of the dictionary (line 4740 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create436()
    {
        return new(typeof(Button), (Style)_resources[TextToolBarButtonBaseStyle]!);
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
        textBlock5.SetResourceReference(TextBlock.FontFamilyProperty, TextSymbolThemeFontFamily);
        textBlock5.SetValue(TextBlock.TextProperty, (string)_resources[TextToolBarChevronDownGlyph]!);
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
        toggleButton5.SetValue(FrameworkElement.StyleProperty, (Style)_resources[TextToolBarOverflowButtonStyle]!);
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
        thumb8.SetValue(FrameworkElement.StyleProperty, (Style)_resources[TextToolBarThumbStyle]!);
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
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, new DynamicResourceExtension(TextToolTipBorderThemeThickness)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, (Thickness)_resources[TextToolTipBorderPadding]!));
        style1.Setters.Add(new Setter(FrameworkElement.MaxWidthProperty, (double)_resources[TextToolTipMaxWidth]!));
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
        return new(typeof(ToolTip), (Style)_resources[TextDefaultToolTipStyle]!);
    }

    /// <summary>Creates top level resource 217 of the dictionary (line 4939 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create458()
    {
        return new(typeof(TreeView), (Style)_resources[TextDefaultTreeViewStyle]!);
    }

    /// <summary>Creates top level resource 218 of the dictionary (line 4944 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create459()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(TextDefaultCollectionFocusVisual)));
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
        textBlock4.SetValue(TextBlock.FontSizeProperty, (double)_resources[TextTreeViewItemChevronSize]!);
        textBlock4.SetResourceReference(TextBlock.FontFamilyProperty, TextSymbolThemeFontFamily);
        textBlock4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        textBlock4.SetValue(TextBlock.TextProperty, (string)_resources[TextTreeViewChevronRightGlyph]!);
        grid3.AppendChild(textBlock4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = grid3 };
        var trigger5 = new Trigger { Property = FrameworkElement.FlowDirectionProperty, Value = FlowDirection.RightToLeft };
        trigger5.Setters.Add(new Setter(TextBlock.TextProperty, (string)_resources[TextTreeViewChevronLeftGlyph]!, TextChevronIcon));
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
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(TextDefaultCollectionFocusVisual)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("TreeViewItemForeground")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("TreeViewItemBackground")));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0002)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text4)));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(TextControlCornerRadius)));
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
        toggleButton12.SetValue(FrameworkElement.StyleProperty, (Style)_resources[TextExpandCollapseToggleButtonSt]!);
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
        return new(typeof(TreeViewItem), (Style)_resources[TextDefaultTreeViewItemStyle]!);
    }

    /// <summary>Creates top level resource 222 of the dictionary (line 5078 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create471()
    {
        return new(typeof(UserControl), (Style)_resources[TextDefaultUserControlStyle]!);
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
        dataTrigger6.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(TextWindowBackground)));
        controlTemplate2.Triggers.Add(dataTrigger6);
        var dataTrigger7 = new DataTrigger { Binding = new Binding { Source = ThemeBuildSupport.DisableFluentThemeWindowBackdrop() }, Value = true };
        dataTrigger7.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(TextWindowBackground)));
        controlTemplate2.Triggers.Add(dataTrigger7);
        var dataTrigger8 = new DataTrigger { Binding = new Binding { Source = ThemeBuildSupport.IsWindows11OrNewer() }, Value = false };
        dataTrigger8.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(TextWindowBackground)));
        controlTemplate2.Triggers.Add(dataTrigger8);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        var trigger9 = new Trigger { Property = Window.ResizeModeProperty, Value = ResizeMode.CanResizeWithGrip };
        trigger9.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[TextWindowTemplateKey]!));
        style1.Triggers.Add(trigger9);
        var dataTrigger10 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger10.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(TextWindowBackground)));
        style1.Triggers.Add(dataTrigger10);
        Create475(style1);
        return style1;
    }

    /// <summary>Creates top level resource 225 of the dictionary (line 5154 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create476()
    {
        return new(typeof(Window), (Style)_resources[TextDefaultWindowStyle]!);
    }

    /// <summary>Adds the top level resources 1 to 24 to the dictionary.</summary>
    private void Build477()
    {
        _resources.Add(TextDefaultControlContextMenu, Create1());
        _resources.Add(TextDefaultControlFocusVisualSty, Create2());
        _resources.Add(TextDefaultCollectionFocusVisual, Create3());
        _resources.Add(SystemParameters.FocusVisualStyleKey, Create4());
        _resources.Add(TextSymbolThemeFontFamily, ThemeBuildSupport.FontFamilyOf("Segoe Fluent Icons, Segoe MDL2 Assets"));
        _resources.Add(TextTextFillColorLightPrimary, ThemeBuildSupport.ColorOf(TextFFFFFF));
        _resources.Add(TextTextFillColorLightSecondary, ThemeBuildSupport.ColorOf("#C5FFFFFF"));
        _resources.Add(TextTextFillColorLightTertiary, ThemeBuildSupport.ColorOf("#87FFFFFF"));
        _resources.Add(TextTextFillColorLightDisabled, ThemeBuildSupport.ColorOf("#5DFFFFFF"));
        _resources.Add(TextTextFillColorLightInverse, ThemeBuildSupport.ColorOf(TextE4000000));
        _resources.Add("TextFillColorLightPrimaryBrush", Create5());
        _resources.Add("TextFillColorLightSecondaryBrush", Create6());
        _resources.Add("TextFillColorLightTertiaryBrush", Create7());
        _resources.Add("TextFillColorLightDisabledBrush", Create8());
        _resources.Add("TextFillColorLightInverseBrush", Create9());
        _resources.Add(TextTextFillColorDarkPrimary, ThemeBuildSupport.ColorOf(TextE4000000));
        _resources.Add(TextTextFillColorDarkSecondary, ThemeBuildSupport.ColorOf("#BE000000"));
        _resources.Add(TextTextFillColorDarkTertiary, ThemeBuildSupport.ColorOf("#A2000000"));
        _resources.Add(TextTextFillColorDarkDisabled, ThemeBuildSupport.ColorOf("#5C000000"));
        _resources.Add(TextTextFillColorDarkInverse, ThemeBuildSupport.ColorOf(TextFFFFFF));
        _resources.Add("TextFillColorDarkPrimaryBrush", Create10());
        _resources.Add("TextFillColorDarkSecondaryBrush", Create11());
        _resources.Add("TextFillColorDarkTertiaryBrush", Create12());
        _resources.Add("TextFillColorDarkDisabledBrush", Create13());
    }

    /// <summary>Adds the top level resources 25 to 48 to the dictionary.</summary>
    private void Build478()
    {
        _resources.Add("TextFillColorDarkInverseBrush", Create14());
        _resources.Add(TextApplicationBackgroundColorLi, ThemeBuildSupport.ColorOf("#FFFAFAFA"));
        _resources.Add("ApplicationBackgroundColorLightBrush", Create15());
        _resources.Add(TextApplicationBackgroundColorDa, ThemeBuildSupport.ColorOf("#FF202020"));
        _resources.Add("ApplicationBackgroundColorDarkBrush", Create16());
        _resources.Add(TextControlStrongFillColorLight, ThemeBuildSupport.ColorOf("#B3FFFFFF"));
        _resources.Add("ControlStrongFillColorLightBrush", Create17());
        _resources.Add(TextControlStrongFillColorDark, ThemeBuildSupport.ColorOf("#72000000"));
        _resources.Add("ControlStrongFillColorDarkBrush", Create18());
        _resources.Add("DefaultIconFontSize", Double16);
        _resources.Add("ControlContentThemeFontSize", Double14);
        _resources.Add(TextControlCornerRadius, ThemeBuildSupport.CornerRadiusOf("4,4,4,4"));
        _resources.Add(TextOverlayCornerRadius, ThemeBuildSupport.CornerRadiusOf(Text8888));
        _resources.Add(TextPopupCornerRadius, ThemeBuildSupport.CornerRadiusOf(Text8888));
        _resources.Add(TextTextControlBorderThemeThickn, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(TextTextControlThemePadding, ThemeBuildSupport.ThicknessOf("10,5,6,6"));
        _resources.Add("ContentControlFontSize", Double14);
        _resources.Add(TextTextControlThemeMinHeight, Double32);
        _resources.Add(TextTextControlThemeMinWidth, 0.0);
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
        _resources.Add(TextTextControlErrorBorderPaddin, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add("ComboBoxMinHeight", Double24);
        _resources.Add("NavigationViewItemOnLeftMinHeight", Double32);
        _resources.Add(TextButtonPadding, ThemeBuildSupport.ThicknessOf(Text115116));
        _resources.Add(TextButtonBorderThemeThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add("ButtonIconMargin", ThemeBuildSupport.ThicknessOf(Text0080));
        _resources.Add(TextDefaultButtonStyle, Create19());
        _resources.Add("AccentButtonStyle", Create22());
        _resources.Add(typeof(ButtonBase), Create25());
        _resources.Add(typeof(Button), Create26());
        _resources.Add(TextDefaultCalendarDayButtonStyl, Create27());
        _resources.Add(TextDefaultCalendarButtonStyle, Create34());
        _resources.Add(TextDefaultCalendarItemStyle, Create39());
        _resources.Add(TextDefaultCalendarStyle, Create53());
        _resources.Add(typeof(Calendar), Create54());
        _resources.Add("FallbackColor", ThemeBuildSupport.ColorOf("#FFFF0000"));
        _resources.Add(TextCheckBoxBorderThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(TextCheckBoxPadding, ThemeBuildSupport.ThicknessOf("8,5,0,0"));
        _resources.Add(TextCheckBoxIconSize, Double14);
        _resources.Add(TextCheckBoxSize, Double20);
        _resources.Add(TextCheckBoxCheckedGlyph, Text175);
        _resources.Add(TextCheckBoxIndeterminateGlyph, Text177);
        _resources.Add(TextCheckBoxHeight, Double32);
    }

    /// <summary>Adds the top level resources 73 to 96 to the dictionary.</summary>
    private void Build480()
    {
        _resources.Add(TextCheckBoxMinWidth, Double120);
        _resources.Add(TextDefaultCheckBoxStyle, Create55());
        _resources.Add(typeof(CheckBox), Create63());
        _resources.Add(new DataTemplateKey(typeof(CollectionViewGroup)), Create64());
        _resources.Add("ComboBoxAccentBorderThemeThickness", ThemeBuildSupport.ThicknessOf(Text0002));
        _resources.Add("ComboBoxChevronMargin", ThemeBuildSupport.ThicknessOf("8,0,10,0"));
        _resources.Add(TextComboBoxPadding, ThemeBuildSupport.ThicknessOf("12,5,0,7"));
        _resources.Add("ComboBoxEditableTextPadding", ThemeBuildSupport.ThicknessOf(Text115386));
        _resources.Add(TextComboBoxBorderThemeThickness, ThemeBuildSupport.ThicknessOf(Text1111));
        _resources.Add(TextComboBoxChevronSize, Double10);
        _resources.Add(TextComboBoxPopupMinHeight, Double32);
        _resources.Add(TextComboBoxChevronDownGlyph, Text244);
        _resources.Add(TextComboBoxDropDownButtonBackgr, ThemeBuildSupport.CornerRadiusOf(Text4));
        _resources.Add(TextComboBoxItemMargin, ThemeBuildSupport.ThicknessOf("3,2,3,0"));
        _resources.Add(TextComboBoxItemContentMargin, ThemeBuildSupport.ThicknessOf("10,8,8,8"));
        _resources.Add(TextDefaultComboBoxTextBoxStyle, Create65());
        _resources.Add(TextDefaultComboBoxToggleButtonS, Create69());
        _resources.Add(TextDefaultComboBoxItemStyle, Create70());
        _resources.Add(TextDefaultComboBoxTemplate, Create73());
        _resources.Add(TextEditableComboBoxTemplate, Create83());
        _resources.Add(TextDefaultComboBoxStyle, Create93());
        _resources.Add(typeof(ComboBoxItem), Create94());
        _resources.Add(typeof(ComboBox), Create95());
        _resources.Add(typeof(ContentControl), Create96());
    }

    /// <summary>Adds the top level resources 97 to 120 to the dictionary.</summary>
    private void Build481()
    {
        _resources.Add(TextContextMenuBorderThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(TextDefaultContextMenuStyle, Create97());
        _resources.Add(typeof(ContextMenu), Create101());
        _resources.Add(TextBooleanToVisibilityConverter, Create102());
        _resources.Add("DefaultDataGridFontSize", Double14);
        _resources.Add("DisabledControlLightColor", ThemeBuildSupport.ColorOf("#FFE8EDF9"));
        _resources.Add("DisabledControlDarkColor", ThemeBuildSupport.ColorOf("#FFC5CBF9"));
        _resources.Add("DisabledForegroundColor", ThemeBuildSupport.ColorOf("#FF888888"));
        _resources.Add(TextControlLightColor, ThemeBuildSupport.ColorOf(TextWhite));
        _resources.Add(TextControlMediumColor, ThemeBuildSupport.ColorOf("#FF7381F9"));
        _resources.Add("ControlDarkColor", ThemeBuildSupport.ColorOf(TextFF211AA9));
        _resources.Add(TextControlMouseOverColor, ThemeBuildSupport.ColorOf("#FF3843C4"));
        _resources.Add("ControlPressedColor", ThemeBuildSupport.ColorOf(TextFF211AA9));
        _resources.Add(TextGlyphColor, ThemeBuildSupport.ColorOf("#FF444444"));
        _resources.Add(TextDataGridCheckBoxCheckedGlyph, Text175);
        _resources.Add(TextDataGridCheckBoxIndeterminat, Text177);
        _resources.Add("MenuPopupBrush", Create103());
        _resources.Add("ProgressBarIndicatorAnimatedFill", Create104());
        _resources.Add(new ComponentResourceKey(typeof(DataGrid), TextDataGridSelectAllButtonStyle), Create105());
        _resources.Add(TextDataGridCellFocusVisual, Create109());
        _resources.Add(TextDefaultDataGridCellStyle, Create110());
        _resources.Add(TextDefaultDataGridRowStyle, Create112());
        _resources.Add(TextRowHeaderGripperStyle, Create115());
        _resources.Add(TextDefaultDataGridRowHeaderStyl, Create116());
    }

    /// <summary>Adds the top level resources 121 to 144 to the dictionary.</summary>
    private void Build482()
    {
        _resources.Add(TextColumnHeaderGripperStyle, Create119());
        _resources.Add(TextDataGridColumnHeaderMinHeigh, Double32);
        _resources.Add(TextDataGridHeaderDropSeparatorC, ThemeBuildSupport.CornerRadiusOf(Text2));
        _resources.Add(TextDataGridHeaderDropSeparatorP, ThemeBuildSupport.ThicknessOf("0,4"));
        _resources.Add(TextDataGridColumnHeaderPadding, ThemeBuildSupport.ThicknessOf("4,0"));
        _resources.Add(TextDataGridHeaderDropSeparatorW, Double4);
        _resources.Add(TextDataGridColumnFloatingHeader, Double0_8);
        _resources.Add(TextDataGridColumnFloatingHeader2, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(TextDataGridSortIndicatorIconFon, Double8);
        _resources.Add(TextDataGridSortIndicatorIconMar, ThemeBuildSupport.ThicknessOf("4,4,2,4"));
        _resources.Add(TextDefaultDataGridColumnFloatin, Create120());
        _resources.Add(TextDefaultDataGridHeaderDropSep, Create121());
        _resources.Add(TextDefaultDataGridColumnHeaderS, Create122());
        _resources.Add(TextDefaultDataGridColumnHeaders, Create126());
        _resources.Add("DefaultDataGridCellsPresenterStyle", Create127());
        _resources.Add("DefaultDragIndicatorStyleStyle", Create128());
        _resources.Add("TextBoxStyle", Create129());
        _resources.Add(TextDefaultDataGridStyle, Create130());
        _resources.Add(TextFallbackBrushConverter, Create139());
        _resources.Add(TextDataGridCheckBoxPadding, ThemeBuildSupport.ThicknessOf(Text115116));
        _resources.Add(TextDataGridCheckBoxBorderThemeT, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(TextDataGridCheckBoxContentMargi, ThemeBuildSupport.ThicknessOf("8,0,0,0"));
        _resources.Add(TextDataGridCheckBoxIconSize, Double14);
        _resources.Add(TextDataGridCheckBoxHeight, Double22);
    }

    /// <summary>Adds the top level resources 145 to 168 to the dictionary.</summary>
    private void Build483()
    {
        _resources.Add(TextDataGridCheckBoxWidth, Double22);
        _resources.Add(TextDataGridCheckBoxElementDefau, Create140());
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
        _resources.Add(TextDatePickerCalendarButtonMarg, ThemeBuildSupport.ThicknessOf(Text0444));
        _resources.Add(TextDatePickerBorderThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(TextDatePickerCalendarButtonIcon, Double12);
        _resources.Add(TextDatePickerCalendarGlyph, Text472);
        _resources.Add(TextDefaultDatePickerTextBoxStyl, Create152());
        _resources.Add(TextDatePickerCalendarStyle, Create157());
        _resources.Add(TextDefaultDatePickerStyle, Create158());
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
        _resources.Add(TextExpanderPadding, ThemeBuildSupport.ThicknessOf("11,11,11,11"));
        _resources.Add(TextExpanderBorderThemeThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(TextExpanderChevronSize, Double12);
        _resources.Add(TextAnimationFactorToValueConver, Create183());
        _resources.Add(TextExpanderChevronUpGlyph, "\ue70e");
        _resources.Add(TextExpanderChevronDownGlyph, Text244);
        _resources.Add(TextExpanderChevronLeftGlyph, Text518);
        _resources.Add(TextExpanderChevronRightGlyph, Text520);
        _resources.Add(TextDefaultExpanderToggleButtonD, Create184());
        _resources.Add(TextDefaultExpanderToggleButtonU, Create188());
        _resources.Add(TextDefaultExpanderToggleButtonL, Create192());
    }

    /// <summary>Adds the top level resources 193 to 216 to the dictionary.</summary>
    private void Build485()
    {
        _resources.Add(TextDefaultExpanderToggleButtonR, Create196());
        _resources.Add(TextDefaultExpanderStyle, Create200());
        _resources.Add(typeof(Expander), Create212());
        _resources.Add(TextJournalEntryUnifiedViewConve, Create213());
        _resources.Add(TextFrameMenuItemBorderThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(TextFramePadding, ThemeBuildSupport.ThicknessOf(Text0));
        _resources.Add(TextFrameMenuItemChevronDownGlyp, Text244);
        _resources.Add(TextFrameMenuItemArrowLeftGlyph, Text560);
        _resources.Add(TextFrameMenuItemArrowRightGlyph, Text562);
        _resources.Add(TextFrameMenuiItemCurrentGlyph, "\ue915");
        _resources.Add(TextFrameNavigationButtonJournal, Create214());
        _resources.Add(TextFrameTemplateKey, Create218());
        _resources.Add(TextDefaultFrameStyle, Create222());
        _resources.Add(typeof(Frame), Create223());
        _resources.Add(TextGridsplitterThumbHeight, Double24);
        _resources.Add(TextGridsplitterThumbWidth, Double4);
        _resources.Add(TextGridsplitterThumbRadius, Double2);
        _resources.Add(TextGridsplitterMinHeight, Double8);
        _resources.Add("GridsplitterMinWidth", Double8);
        _resources.Add(TextGridsplitterPadding, ThemeBuildSupport.ThicknessOf(Text4));
        _resources.Add(TextDefaultGridSplitterStyle, Create224());
        _resources.Add(typeof(GridSplitter), Create227());
        _resources.Add(TextGridViewColumnHeaderMinHeigh, Double32);
        _resources.Add(TextDefaultGridViewColumnHeaderG, Create228());
    }

    /// <summary>Adds the top level resources 217 to 240 to the dictionary.</summary>
    private void Build486()
    {
        _resources.Add(TextDefaultGridViewColumnHeaderS, Create229());
        _resources.Add(typeof(GridViewColumnHeader), Create232());
        _resources.Add(GridView.GridViewScrollViewerStyleKey, Create233());
        _resources.Add(TextGridViewTemplate, Create239());
        _resources.Add(TextGroupBoxPadding, ThemeBuildSupport.ThicknessOf("0,0,0,16"));
        _resources.Add(TextGroupBoxHeaderFontSize, Double20);
        _resources.Add(TextGroupBoxHeaderMargin, ThemeBuildSupport.ThicknessOf("0,4,0,12"));
        _resources.Add(TextGroupBoxBorderThickness, ThemeBuildSupport.ThicknessOf(Text0));
        _resources.Add(TextDefaultGroupBoxStyle, Create240());
        _resources.Add(typeof(GroupBox), Create242());
        _resources.Add(typeof(GroupItem), Create243());
        _resources.Add(typeof(HeaderedContentControl), Create244());
        _resources.Add(TextDefaultHyperlinkStyle, Create245());
        _resources.Add(typeof(Hyperlink), Create246());
        _resources.Add(TextDefaultItemsControlStyle, Create247());
        _resources.Add(typeof(ItemsControl), Create248());
        _resources.Add(TextDefaultLabelStyle, Create249());
        _resources.Add(typeof(Label), Create250());
        _resources.Add(TextDefaultListBoxStyle, Create251());
        _resources.Add(typeof(ListBox), Create254());
        _resources.Add(TextListBoxItemPadding, ThemeBuildSupport.ThicknessOf(Text12));
        _resources.Add(TextListBoxItemMargin, ThemeBuildSupport.ThicknessOf(Text0));
        _resources.Add(TextDefaultListBoxItemStyle, Create255());
        _resources.Add(typeof(ListBoxItem), Create258());
    }

    /// <summary>Adds the top level resources 241 to 264 to the dictionary.</summary>
    private void Build487()
    {
        _resources.Add(TextViewIsGridViewConverter, Create259());
        _resources.Add(TextListViewTemplate, Create260());
        _resources.Add(TextBaseListViewStyle, Create263());
        _resources.Add(TextDefaultListViewStyle, Create264());
        _resources.Add(typeof(ListView), Create265());
        _resources.Add(GridView.GridViewStyleKey, Create266());
        _resources.Add(TextListViewItemMinHeight, Double40);
        _resources.Add(TextListViewItemMinWidth, Double88);
        _resources.Add(TextListViewItemPadding, ThemeBuildSupport.ThicknessOf("16,0,12,0"));
        _resources.Add(TextListViewItemMargin, ThemeBuildSupport.ThicknessOf(Text0002));
        _resources.Add(TextDefaultListViewItemStyle, Create267());
        _resources.Add(GridView.GridViewItemContainerStyleKey, Create270());
        _resources.Add(typeof(ListViewItem), Create272());
        _resources.Add(TextDefaultMenuStyle, Create273());
        _resources.Add(typeof(Menu), Create274());
        _resources.Add(TextMenuItemChevronRightGlyph, Text520);
        _resources.Add(TextMenuItemCheckedGlyph, Text175);
        _resources.Add(TextDefaultScrollViewerStyle, Create275());
        _resources.Add(typeof(ScrollViewer), Create277());
        _resources.Add(TextMenuItemScrollViewerStyle, Create278());
        _resources.Add(MenuItem.SeparatorStyleKey, Create279());
        _resources.Add(MenuItem.TopLevelHeaderTemplateKey, Create280());
        _resources.Add(MenuItem.TopLevelItemTemplateKey, Create287());
        _resources.Add(MenuItem.SubmenuItemTemplateKey, Create290());
    }

    /// <summary>Adds the top level resources 265 to 288 to the dictionary.</summary>
    private void Build488()
    {
        _resources.Add(MenuItem.SubmenuHeaderTemplateKey, Create294());
        _resources.Add(TextDefaultMenuItemStyle, Create301());
        _resources.Add(typeof(MenuItem), Create303());
        _resources.Add(TextNavigationWindowMenuItemChev, Text244);
        _resources.Add(TextNavigationWindowMenuItemArro, Text560);
        _resources.Add(TextNavigationWindowMenuItemArro2, Text562);
        _resources.Add(TextNavigationWindowTemplateKey, Create304());
        _resources.Add(TextDefaultNavigationWindowStyle, Create308());
        _resources.Add(typeof(NavigationWindow), Create309());
        _resources.Add(TextDefaultPageStyle, Create310());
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
        _resources.Add(TextRadioButtonCheckGlyphSize, Double12);
    }

    /// <summary>Adds the top level resources 289 to 312 to the dictionary.</summary>
    private void Build489()
    {
        _resources.Add("RadioButtonOuterEllipseSize", Double20);
        _resources.Add(TextRadioButtonStrokeThickness, 1.0);
        _resources.Add(TextRadioButtonPadding, ThemeBuildSupport.ThicknessOf("8,6,0,0"));
        _resources.Add(TextDefaultRadioButtonStyle, Create323());
        _resources.Add(typeof(RadioButton), Create334());
        _resources.Add(TextRepeatButtonPadding, ThemeBuildSupport.ThicknessOf(Text115116));
        _resources.Add(TextRepeatButtonBorderThemeThick, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add("RepeatButtonIconMargin", ThemeBuildSupport.ThicknessOf(Text0080));
        _resources.Add(TextDefaultRepeatButtonStyle, Create335());
        _resources.Add(typeof(RepeatButton), Create338());
        _resources.Add(TextResizeGripMinHeight, Double12);
        _resources.Add(TextResizeGripMinWidth, Double12);
        _resources.Add(TextResizeGripIconSize, Double8);
        _resources.Add(TextResizeGripIconGlyph, "\uf169");
        _resources.Add(TextDefaultResizeGripStyle, Create339());
        _resources.Add(typeof(ResizeGrip), Create340());
        _resources.Add("RichTextBoxAccentBorderThemeThickness", ThemeBuildSupport.ThicknessOf(Text00012));
        _resources.Add(TextDefaultRichTextBoxStyle, Create341());
        _resources.Add(typeof(RichTextBox), Create345());
        _resources.Add(TextScrollAnimationDuration, ThemeBuildSupport.DurationOf(Text00016));
        _resources.Add(TextButtonHoverAnimationDuration, ThemeBuildSupport.DurationOf(Text00016));
        _resources.Add(TextLineButtonHeight, Double12);
        _resources.Add(TextLineButtonWidth, Double12);
        _resources.Add(TextScrollBarButtonArrowIconFont, Double8);
    }

    /// <summary>Adds the top level resources 313 to 336 to the dictionary.</summary>
    private void Build490()
    {
        _resources.Add(TextScrollBarCaretUpGlyph, "\ueddb");
        _resources.Add(TextScrollBarCaretDownGlyph, "\ueddc");
        _resources.Add(TextScrollBarCaretLeftGlyph, "\uedd9");
        _resources.Add(TextScrollBarCaretRightGlyph, "\uedda");
        _resources.Add(TextScrollBarLineButtonStyle, Create346());
        _resources.Add(TextScrollBarPageButtonStyle, Create348());
        _resources.Add(TextScrollBarThumbStyle, Create349());
        _resources.Add(TextVerticalScrollBarTemplate, Create350());
        _resources.Add(TextHorizontalScrollBarTemplate, Create353());
        _resources.Add(TextDefaultScrollBarStyle, Create356());
        _resources.Add(typeof(ScrollBar), Create357());
        _resources.Add(TextDefaultSeparatorStyle, Create358());
        _resources.Add(typeof(Separator), Create359());
        _resources.Add(TextSliderButtonStyle, Create360());
        _resources.Add(TextSliderThumbStyle, Create361());
        _resources.Add(TextHorizontalSliderTemplate, Create364());
        _resources.Add(TextVerticalSliderTemplate, Create369());
        _resources.Add(typeof(Slider), Create374());
        _resources.Add(StatusBar.SeparatorStyleKey, Create375());
        _resources.Add(typeof(StatusBar), Create376());
        _resources.Add(TextStatusBarItemPadding, ThemeBuildSupport.ThicknessOf(Text4));
        _resources.Add(TextDefaultStatusBarItemStyle, Create377());
        _resources.Add(typeof(StatusBarItem), Create378());
        _resources.Add(TextDefaultTopTabControlStyle, Create379());
    }

    /// <summary>Adds the top level resources 337 to 360 to the dictionary.</summary>
    private void Build491()
    {
        _resources.Add(TextDefaultBottomTabControlStyle, Create383());
        _resources.Add(TextDefaultLeftTabControlStyle, Create387());
        _resources.Add(TextDefaultRightTabControlStyle, Create391());
        _resources.Add(TextDefaultTabControlStyle, Create395());
        _resources.Add(TextDefaultTabItemStyle, Create396());
        _resources.Add(typeof(TabControl), Create402());
        _resources.Add(typeof(TabItem), Create403());
        _resources.Add(TextCaptionTextBlockFontSize, Double12);
        _resources.Add(TextBodyTextBlockFontSize, Double14);
        _resources.Add(TextSubtitleTextBlockFontSize, Double20);
        _resources.Add(TextTitleTextBlockFontSize, Double28);
        _resources.Add(TextTitleLargeTextBlockFontSize, Double40);
        _resources.Add(TextDisplayTextBlockFontSize, Double68);
        _resources.Add(TextBaseTextBlockStyle, Create404());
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
