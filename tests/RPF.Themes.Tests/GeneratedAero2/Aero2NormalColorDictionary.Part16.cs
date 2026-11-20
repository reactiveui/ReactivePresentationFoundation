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
using PlatformCulture = aero2::Microsoft.Windows.Themes.PlatformCulture;
using ShapePath = System.Windows.Shapes.Path;
using SystemDropShadowChrome = aero2::Microsoft.Windows.Themes.SystemDropShadowChrome;

namespace RPF.Themes.Tests.GeneratedAero2;

/// <summary>Part 16 of the theme dictionary themes/aero2.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class Aero2NormalColorDictionary
{
    /// <summary>Creates top level resource 263 of the dictionary (line 7131 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create495()
    {
        var style1 = new Style(typeof(NavigationWindow));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text732]!));
        return style1;
    }

    /// <summary>Creates top level resource 264 of the dictionary (line 7140 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create496()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(FrameworkElement.FlowDirectionProperty, PlatformCulture.FlowDirection);
        grid4.SetValue(DockPanel.DockProperty, Dock.Top);
        grid4.SetValue(FrameworkElement.HeightProperty, Double30);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf("silver"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextWhite2), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var linearGradientBrush5 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text10) };
        linearGradientBrush5.GradientStops.Add(gradientStop6);
        linearGradientBrush5.GradientStops.Add(gradientStop7);
        ThemeBuildSupport.Freeze(linearGradientBrush5);
        grid4.SetValue(Panel.BackgroundProperty, linearGradientBrush5);
        var dockPanel8 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel8.SetValue(DockPanel.LastChildFillProperty, false);
        var button9 = new FrameworkElementFactory(typeof(Button));
        button9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text706]!);
        button9.SetValue(DockPanel.DockProperty, Dock.Left);
        button9.SetValue(FrameworkElement.WidthProperty, Double40);
        button9.SetValue(UIElement.IsEnabledProperty, new TemplateBindingExtension(NavigationWindow.CanGoBackProperty));
        dockPanel8.AppendChild(button9);
        var button10 = new FrameworkElementFactory(typeof(Button));
        button10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text729]!);
        Create497(button10);
        dockPanel8.AppendChild(button10);
        grid4.AppendChild(dockPanel8);
        dockPanel3.AppendChild(grid4);
        Create498(dockPanel3);
        border2.AppendChild(dockPanel3);
        return new(typeof(NavigationWindow)) { VisualTree = border2 };
    }

    /// <summary>Creates top level resource 265 of the dictionary (line 7182 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create499()
    {
        var style1 = new Style(typeof(NavigationWindow));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text733]!));
        var trigger2 = new Trigger { Property = NavigationWindow.ShowsNavigationUIProperty, Value = false };
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text732]!));
        style1.Triggers.Add(trigger2);
        return style1;
    }

    /// <summary>Creates top level resource 277 of the dictionary (line 7214 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create511()
    {
        var style1 = new Style(typeof(ButtonBase));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text241]!));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text735]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text736]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder2);
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        contentPresenter4.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter4.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(UIElement.FocusableProperty, false);
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ButtonBase)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = Button.IsDefaultedProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), TextBorder2));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text737]!, TextBorder2));
        Create512(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        Create513(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7246 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private void Create512(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text739]!, TextBorder2));
    }

    /// <summary>Adds more to an object of an earlier method (line 7248 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create513(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text741]!, TextBorder2));
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text743]!, TextBorder2));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger8.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text745]!, TextBorder2));
        trigger8.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text747]!, TextBorder2));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text749]!, TextBorder2));
        trigger9.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text751]!, TextBorder2));
        trigger9.Setters.Add(new Setter(TextElement.ForegroundProperty, (Brush)_resources[Text753]!));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 278 of the dictionary (line 7268 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create514()
    {
        var style1 = new Style(typeof(ToggleButton), (Style)_resources[Text755]!);
        var multiDataTrigger2 = new MultiDataTrigger();
        multiDataTrigger2.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger2.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ToggleButton.IsCheckedProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger2.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(UIElement.IsKeyboardFocusedProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger2.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey)));
        style1.Triggers.Add(multiDataTrigger2);
        var multiDataTrigger3 = new MultiDataTrigger();
        multiDataTrigger3.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger3.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ToggleButton.IsCheckedProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger3.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(UIElement.IsKeyboardFocusedProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger3.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        style1.Triggers.Add(multiDataTrigger3);
        return style1;
    }

    /// <summary>Creates top level resource 279 of the dictionary (line 7291 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create515()
    {
        var style1 = new Style(typeof(RepeatButton), (Style)_resources[Text755]!);
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        return style1;
    }

    /// <summary>Creates top level resource 280 of the dictionary (line 7298 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create516()
    {
        return new(typeof(Button), (Style)_resources[Text755]!);
    }

    /// <summary>Creates top level resource 293 of the dictionary (line 7316 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create529()
    {
        var style1 = new Style(typeof(CheckBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text241]!));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text756]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text757]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        var grid3 = new FrameworkElementFactory(typeof(Grid), TextTemplateRoot);
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid3.AppendChild(columnDefinition5);
        var border6 = new FrameworkElementFactory(typeof(Border), TextCheckBoxBorder);
        border6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border6.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        border6.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        border6.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var grid7 = new FrameworkElementFactory(typeof(Grid), "markGrid");
        var path8 = new FrameworkElementFactory(typeof(ShapePath), TextOptionMark);
        path8.SetValue(UIElement.OpacityProperty, 0.0);
        path8.SetValue(Shape.StretchProperty, Stretch.None);
        path8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        path8.SetValue(Shape.FillProperty, (Brush)_resources[Text758]!);
        Create530(path8);
        grid7.AppendChild(path8);
        Create531(grid7);
        border6.AppendChild(grid7);
        grid3.AppendChild(border6);
        Create328(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(CheckBox)) { VisualTree = grid3 };
        Create533(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7339 of the XAML).</summary>
    /// <param name="grid7">The object to add to.</param>
    private void Create531(FrameworkElementFactory grid7)
    {
        var rectangle9 = new FrameworkElementFactory(typeof(Rectangle), TextIndeterminateMark);
        rectangle9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        rectangle9.SetValue(UIElement.OpacityProperty, 0.0);
        rectangle9.SetValue(Shape.FillProperty, (Brush)_resources[Text758]!);
        grid7.AppendChild(rectangle9);
    }

    /// <summary>Adds more to an object of an earlier method (line 7352 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create533(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = ContentControl.HasContentProperty, Value = true };
        trigger9.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text242]!));
        trigger9.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("4,-1,0,0")));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger10.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text759]!, TextCheckBoxBorder));
        trigger10.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text760]!, TextCheckBoxBorder));
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text761]!, TextOptionMark));
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text761]!, TextIndeterminateMark));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger11.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text765]!, TextCheckBoxBorder));
        trigger11.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text766]!, TextCheckBoxBorder));
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text767]!, TextOptionMark));
        trigger11.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text767]!, TextIndeterminateMark));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger12.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text762]!, TextCheckBoxBorder));
        trigger12.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text763]!, TextCheckBoxBorder));
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text764]!, TextOptionMark));
        trigger12.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text764]!, TextIndeterminateMark));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger13.Setters.Add(new Setter(UIElement.OpacityProperty, 1.0, TextOptionMark));
        trigger13.Setters.Add(new Setter(UIElement.OpacityProperty, 0.0, TextIndeterminateMark));
        controlTemplate2.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = null };
        trigger14.Setters.Add(new Setter(UIElement.OpacityProperty, 0.0, TextOptionMark));
        Create534(trigger14);
        controlTemplate2.Triggers.Add(trigger14);
    }

    /// <summary>Creates top level resource 324 of the dictionary (line 7507 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create566()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(ButtonBase.ClickModeProperty, ClickMode.Press));
        var border3 = new FrameworkElementFactory(typeof(Border), TextTemplateRoot);
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text775]!);
        border3.SetValue(Border.BackgroundProperty, (Brush)_resources[Text774]!);
        var border4 = new FrameworkElementFactory(typeof(Border), TextSplitBorder);
        border4.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        border4.SetResourceReference(FrameworkElement.WidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        border4.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border4.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(Shape.FillProperty, (Brush)_resources[Text776]!);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("F1 M 0,0 L 2.667,2.66665 L 5.3334,0 L 5.3334,-1.78168 L 2.6667,0.88501 L0,-1.78168 L0,0 Z"));
        path5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        border4.AppendChild(path5);
        border3.AppendChild(border4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        var multiDataTrigger6 = new MultiDataTrigger();
        multiDataTrigger6.Conditions.Add(
            new Condition
            {
                Binding = new Binding { Path = new(ComboBox.IsEditableProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ComboBox) } },
                Value = true
            });
        multiDataTrigger6.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(UIElement.IsMouseOverProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger6.Conditions.Add(new Condition { Binding = new Binding { Path = new(ButtonBase.IsPressedProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger6.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = true });
        Create567(multiDataTrigger6);
        controlTemplate2.Triggers.Add(multiDataTrigger6);
        Create568(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7543 of the XAML).</summary>
    /// <param name="multiDataTrigger6">The object to add to.</param>
    private void Create567(MultiDataTrigger multiDataTrigger6)
    {
        multiDataTrigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text778]!, TextTemplateRoot));
        multiDataTrigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text779]!, TextTemplateRoot));
        multiDataTrigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text780]!, TextSplitBorder));
        multiDataTrigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text781]!, TextSplitBorder));
    }

    /// <summary>Adds more to an object of an earlier method (line 7548 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create568(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger7.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text785]!, TextArrow));
        controlTemplate2.Triggers.Add(trigger7);
        var multiDataTrigger8 = new MultiDataTrigger();
        multiDataTrigger8.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsMouseOverProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger8.Conditions.Add(
            new Condition
            {
                Binding = new Binding { Path = new(ComboBox.IsEditableProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ComboBox) } },
                Value = false
            });
        multiDataTrigger8.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text782]!, TextTemplateRoot));
        multiDataTrigger8.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text784]!, TextTemplateRoot));
        controlTemplate2.Triggers.Add(multiDataTrigger8);
        var multiDataTrigger9 = new MultiDataTrigger();
        multiDataTrigger9.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsMouseOverProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger9.Conditions.Add(
            new Condition
            {
                Binding = new Binding { Path = new(ComboBox.IsEditableProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ComboBox) } },
                Value = true
            });
        multiDataTrigger9.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text786]!, TextTemplateRoot));
        multiDataTrigger9.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text787]!, TextTemplateRoot));
        multiDataTrigger9.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text788]!, TextSplitBorder));
        multiDataTrigger9.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text790]!, TextSplitBorder));
        controlTemplate2.Triggers.Add(multiDataTrigger9);
        var trigger10 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        Create569(trigger10);
        controlTemplate2.Triggers.Add(trigger10);
        Create570(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 7570 of the XAML).</summary>
    /// <param name="trigger10">The object to add to.</param>
    private void Create569(Trigger trigger10)
    {
        trigger10.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text794]!, TextArrow));
    }

    /// <summary>Adds more to an object of an earlier method (line 7572 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create570(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger11 = new MultiDataTrigger();
        multiDataTrigger11.Conditions.Add(new Condition { Binding = new Binding { Path = new(ButtonBase.IsPressedProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger11.Conditions.Add(
            new Condition
            {
                Binding = new Binding { Path = new(ComboBox.IsEditableProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ComboBox) } },
                Value = false
            });
        multiDataTrigger11.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text791]!, TextTemplateRoot));
        multiDataTrigger11.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text793]!, TextTemplateRoot));
        controlTemplate2.Triggers.Add(multiDataTrigger11);
        var multiDataTrigger12 = new MultiDataTrigger();
        multiDataTrigger12.Conditions.Add(new Condition { Binding = new Binding { Path = new(ButtonBase.IsPressedProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger12.Conditions.Add(
            new Condition
            {
                Binding = new Binding { Path = new(ComboBox.IsEditableProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ComboBox) } },
                Value = true
            });
        multiDataTrigger12.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text795]!, TextTemplateRoot));
        multiDataTrigger12.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text796]!, TextTemplateRoot));
        multiDataTrigger12.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text797]!, TextSplitBorder));
        multiDataTrigger12.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text799]!, TextSplitBorder));
        controlTemplate2.Triggers.Add(multiDataTrigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text802]!, TextArrow));
        controlTemplate2.Triggers.Add(trigger13);
        var multiDataTrigger14 = new MultiDataTrigger();
        multiDataTrigger14.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger14.Conditions.Add(
            new Condition
            {
                Binding = new Binding { Path = new(ComboBox.IsEditableProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ComboBox) } },
                Value = false
            });
        Create571(multiDataTrigger14);
        controlTemplate2.Triggers.Add(multiDataTrigger14);
        Create572(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 7598 of the XAML).</summary>
    /// <param name="multiDataTrigger14">The object to add to.</param>
    private void Create571(MultiDataTrigger multiDataTrigger14)
    {
        multiDataTrigger14.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text800]!, TextTemplateRoot));
        multiDataTrigger14.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text801]!, TextTemplateRoot));
    }

    /// <summary>Adds more to an object of an earlier method (line 7601 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create572(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger15 = new MultiDataTrigger();
        multiDataTrigger15.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger15.Conditions.Add(
            new Condition
            {
                Binding = new Binding { Path = new(ComboBox.IsEditableProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ComboBox) } },
                Value = true
            });
        multiDataTrigger15.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text804]!, TextTemplateRoot));
        multiDataTrigger15.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text805]!, TextTemplateRoot));
        multiDataTrigger15.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text806]!, TextSplitBorder));
        multiDataTrigger15.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text807]!, TextSplitBorder));
        controlTemplate2.Triggers.Add(multiDataTrigger15);
    }

    /// <summary>Creates top level resource 325 of the dictionary (line 7618 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create573()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid), TextTemplateRoot);
        grid2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition3 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition3.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid2.AppendChild(columnDefinition3);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetResourceReference(ColumnDefinition.MinWidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text0));
        grid2.AppendChild(columnDefinition4);
        var popup5 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup5.SetValue(Popup.AllowsTransparencyProperty, true);
        popup5.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup5.SetValue(Grid.ColumnSpanProperty, Int2);
        popup5.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        var systemDropShadowChrome6 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShadow);
        systemDropShadowChrome6.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        systemDropShadowChrome6.SetValue(FrameworkElement.MaxHeightProperty, new TemplateBindingExtension(ComboBox.MaxDropDownHeightProperty));
        systemDropShadowChrome6.SetBinding(FrameworkElement.MinWidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextTemplateRoot });
        var border7 = new FrameworkElementFactory(typeof(Border), TextDropDownBorder);
        border7.SetResourceReference(Border.BorderBrushProperty, SystemColors.WindowFrameBrushKey);
        border7.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
        border7.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        var scrollViewer8 = new FrameworkElementFactory(typeof(ScrollViewer), TextDropDownScrollViewer);
        var grid9 = new FrameworkElementFactory(typeof(Grid), "grid");
        grid9.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas10 = new FrameworkElementFactory(typeof(Canvas), "canvas");
        canvas10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        Create574(canvas10);
        grid9.AppendChild(canvas10);
        Create575(grid9);
        scrollViewer8.AppendChild(grid9);
        border7.AppendChild(scrollViewer8);
        systemDropShadowChrome6.AppendChild(border7);
        popup5.AppendChild(systemDropShadowChrome6);
        grid2.AppendChild(popup5);
        Create576(grid2);
        var controlTemplate1 = new ControlTemplate(typeof(ComboBox)) { VisualTree = grid2 };
        Create577(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7656 of the XAML).</summary>
    /// <param name="grid2">The object to add to.</param>
    private void Create576(FrameworkElementFactory grid2)
    {
        var toggleButton11 = new FrameworkElementFactory(typeof(ToggleButton), "toggleButton");
        toggleButton11.SetValue(Control.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        toggleButton11.SetValue(Control.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        toggleButton11.SetValue(Control.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        toggleButton11.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(ComboBox.IsDropDownOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        toggleButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text808]!);
        toggleButton11.SetValue(Grid.ColumnSpanProperty, Int2);
        grid2.AppendChild(toggleButton11);
        var border12 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border12.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border12.SetValue(Border.BackgroundProperty, (Brush)_resources[Text658]!);
        var textBox13 = new FrameworkElementFactory(typeof(TextBox), TextPART_EditableTextBox);
        textBox13.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text773]!);
        textBox13.SetBinding(TextBoxBase.IsReadOnlyProperty, new Binding { Path = new(ComboBox.IsReadOnlyProperty), RelativeSource = RelativeSource.TemplatedParent });
        textBox13.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        textBox13.SetValue(Control.HorizontalContentAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        textBox13.SetValue(Control.VerticalContentAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        border12.AppendChild(textBox13);
        grid2.AppendChild(border12);
    }

    /// <summary>Creates top level resource 326 of the dictionary (line 7702 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create578()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid), TextTemplateRoot);
        grid2.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition3 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition3.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid2.AppendChild(columnDefinition3);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetResourceReference(ColumnDefinition.MinWidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text0));
        grid2.AppendChild(columnDefinition4);
        var popup5 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup5.SetValue(Popup.AllowsTransparencyProperty, true);
        popup5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1));
        popup5.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup5.SetValue(Grid.ColumnSpanProperty, Int2);
        popup5.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.ComboBoxPopupAnimationKey);
        var systemDropShadowChrome6 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShadow);
        systemDropShadowChrome6.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        systemDropShadowChrome6.SetValue(FrameworkElement.MaxHeightProperty, new TemplateBindingExtension(ComboBox.MaxDropDownHeightProperty));
        systemDropShadowChrome6.SetBinding(FrameworkElement.MinWidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextTemplateRoot });
        var border7 = new FrameworkElementFactory(typeof(Border), TextDropDownBorder);
        border7.SetResourceReference(Border.BorderBrushProperty, SystemColors.WindowFrameBrushKey);
        border7.SetResourceReference(Border.BackgroundProperty, SystemColors.WindowBrushKey);
        border7.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        var scrollViewer8 = new FrameworkElementFactory(typeof(ScrollViewer), TextDropDownScrollViewer);
        var grid9 = new FrameworkElementFactory(typeof(Grid), "grid");
        grid9.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas10 = new FrameworkElementFactory(typeof(Canvas), "canvas");
        canvas10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        Create579(canvas10);
        grid9.AppendChild(canvas10);
        Create575(grid9);
        scrollViewer8.AppendChild(grid9);
        border7.AppendChild(scrollViewer8);
        systemDropShadowChrome6.AppendChild(border7);
        popup5.AppendChild(systemDropShadowChrome6);
        grid2.AppendChild(popup5);
        Create581(grid2);
        var controlTemplate1 = new ControlTemplate(typeof(ComboBox)) { VisualTree = grid2 };
        Create582(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7741 of the XAML).</summary>
    /// <param name="grid2">The object to add to.</param>
    private void Create581(FrameworkElementFactory grid2)
    {
        var toggleButton11 = new FrameworkElementFactory(typeof(ToggleButton), "toggleButton");
        toggleButton11.SetValue(Control.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        toggleButton11.SetValue(Control.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        toggleButton11.SetValue(Control.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        toggleButton11.SetBinding(
            ToggleButton.IsCheckedProperty,
            new Binding { Path = new(ComboBox.IsDropDownOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        toggleButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text808]!);
        toggleButton11.SetValue(Grid.ColumnSpanProperty, Int2);
        grid2.AppendChild(toggleButton11);
        var contentPresenter12 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        contentPresenter12.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemProperty));
        contentPresenter12.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemTemplateProperty));
        contentPresenter12.SetValue(ContentPresenter.ContentTemplateSelectorProperty, new TemplateBindingExtension(ItemsControl.ItemTemplateSelectorProperty));
        contentPresenter12.SetValue(ContentPresenter.ContentStringFormatProperty, new TemplateBindingExtension(ComboBox.SelectionBoxItemStringFormatProperty));
        contentPresenter12.SetValue(UIElement.IsHitTestVisibleProperty, false);
        contentPresenter12.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter12.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter12.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter12.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        grid2.AppendChild(contentPresenter12);
    }

    /// <summary>Creates top level resource 327 of the dictionary (line 7781 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create583()
    {
        var style1 = new Style(typeof(ComboBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text241]!));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text774]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text775]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("6,3,5,3")));
        style1.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text819]!));
        var trigger2 = new Trigger { Property = ComboBox.IsEditableProperty, Value = true };
        trigger2.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        trigger2.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text811]!));
        style1.Triggers.Add(trigger2);
        return style1;
    }

    /// <summary>Creates top level resource 339 of the dictionary (line 7817 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create595()
    {
        var style1 = new Style(typeof(ComboBoxItem));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("4,1")));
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
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text241]!));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        Create198(border3);
        var controlTemplate2 = new ControlTemplate(typeof(ComboBoxItem)) { VisualTree = border3 };
        Create597(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7841 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create597(ControlTemplate controlTemplate2)
    {
        var trigger4 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger4.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TextBd));
        controlTemplate2.Triggers.Add(trigger4);
        var multiTrigger5 = new MultiTrigger();
        multiTrigger5.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = false });
        multiTrigger5.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger5.Conditions.Add(new Condition { Property = UIElement.IsKeyboardFocusedProperty, Value = false });
        multiTrigger5.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text821]!, TextBd));
        multiTrigger5.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text822]!, TextBd));
        controlTemplate2.Triggers.Add(multiTrigger5);
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger6.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = false });
        multiTrigger6.Conditions.Add(new Condition { Property = UIElement.IsKeyboardFocusedProperty, Value = true });
        multiTrigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text824]!, TextBd));
        multiTrigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text825]!, TextBd));
        controlTemplate2.Triggers.Add(multiTrigger6);
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger7.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger7.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text826]!, TextBd));
        multiTrigger7.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text828]!, TextBd));
        controlTemplate2.Triggers.Add(multiTrigger7);
        var multiTrigger8 = new MultiTrigger();
        multiTrigger8.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger8.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = false });
        multiTrigger8.Conditions.Add(new Condition { Property = UIElement.IsKeyboardFocusedProperty, Value = false });
        multiTrigger8.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text830]!, TextBd));
        Create598(multiTrigger8);
        controlTemplate2.Triggers.Add(multiTrigger8);
        Create599(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 7877 of the XAML).</summary>
    /// <param name="multiTrigger8">The object to add to.</param>
    private void Create598(MultiTrigger multiTrigger8)
    {
        multiTrigger8.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text831]!, TextBd));
    }

    /// <summary>Adds more to an object of an earlier method (line 7879 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create599(ControlTemplate controlTemplate2)
    {
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = false });
        multiTrigger9.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = false });
        multiTrigger9.Conditions.Add(new Condition { Property = UIElement.IsKeyboardFocusedProperty, Value = true });
        multiTrigger9.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text832]!, TextBd));
        controlTemplate2.Triggers.Add(multiTrigger9);
        var multiTrigger10 = new MultiTrigger();
        multiTrigger10.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = false });
        multiTrigger10.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger10.Conditions.Add(new Condition { Property = UIElement.IsKeyboardFocusedProperty, Value = true });
        multiTrigger10.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text833]!, TextBd));
        multiTrigger10.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text835]!, TextBd));
        controlTemplate2.Triggers.Add(multiTrigger10);
    }

    /// <summary>Creates top level resource 340 of the dictionary (line 7905 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create600()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, (Brush)_resources[Text442]!);
        grid4.SetValue(DockPanel.DockProperty, Dock.Top);
        grid4.SetValue(FrameworkElement.HeightProperty, Double22);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("16"));
        grid4.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid4.AppendChild(columnDefinition8);
        var menu9 = new FrameworkElementFactory(typeof(Menu), TextNavMenu);
        menu9.SetValue(Grid.ColumnSpanProperty, Int3);
        menu9.SetValue(FrameworkElement.HeightProperty, Double16);
        menu9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1000));
        menu9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        menu9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text462]!);
        Create601(menu9);
        grid4.AppendChild(menu9);
        Create602(grid4);
        dockPanel3.AppendChild(grid4);
        Create605(dockPanel3);
        border2.AppendChild(dockPanel3);
        var controlTemplate1 = new ControlTemplate(typeof(Frame)) { VisualTree = border2 };
        Create606(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 7930 of the XAML).</summary>
    /// <param name="menu9">The object to add to.</param>
    private void Create601(FrameworkElementFactory menu9)
    {
        var menuItem10 = new FrameworkElementFactory(typeof(MenuItem));
        menuItem10.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("0,2,4,0"));
        menuItem10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text455]!);
        menuItem10.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text447]!);
        menuItem10.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text02, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        var binding12 = new Binding { Path = new(Frame.BackStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding13 = new Binding { Path = new(Frame.ForwardStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding11 = new MultiBinding { Converter = (IMultiValueConverter)_resources[Text398]! };
        multiBinding11.Bindings.Add(binding12);
        multiBinding11.Bindings.Add(binding13);
        menuItem10.SetBinding(ItemsControl.ItemsSourceProperty, multiBinding11);
        menu9.AppendChild(menuItem10);
    }

    /// <summary>Adds more to an object of an earlier method (line 7947 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create602(FrameworkElementFactory grid4)
    {
        var path10 = new FrameworkElementFactory(typeof(ShapePath));
        path10.SetValue(Grid.ColumnProperty, 0);
        path10.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        path10.SetValue(UIElement.IsHitTestVisibleProperty, false);
        path10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2000));
        path10.SetValue(Grid.ColumnSpanProperty, Int3);
        path10.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path10.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        path10.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path10.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM22576721035Q271937314242103));
        var gradientStop12 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#A0C2CCE7"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop12);
        var gradientStop13 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#60FFFFFF"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop13);
        var linearGradientBrush11 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush11.GradientStops.Add(gradientStop12);
        linearGradientBrush11.GradientStops.Add(gradientStop13);
        ThemeBuildSupport.Freeze(linearGradientBrush11);
        path10.SetValue(Shape.FillProperty, linearGradientBrush11);
        var gradientStop15 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFB7C2E3"), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop15);
        var gradientStop16 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextA0FFFFFF), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop16);
        var linearGradientBrush14 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush14.GradientStops.Add(gradientStop15);
        linearGradientBrush14.GradientStops.Add(gradientStop16);
        ThemeBuildSupport.Freeze(linearGradientBrush14);
        path10.SetValue(Shape.StrokeProperty, linearGradientBrush14);
        Create603(path10);
        grid4.AppendChild(path10);
        Create604(grid4);
    }

    /// <summary>Adds more to an object of an earlier method (line 7984 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create604(FrameworkElementFactory grid4)
    {
        var button17 = new FrameworkElementFactory(typeof(Button));
        button17.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text463]!);
        button17.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,0,1,0"));
        button17.SetValue(Grid.ColumnProperty, 0);
        var scaleTransform18 = new ScaleTransform { ScaleX = Double0_667, ScaleY = Double0_667 };
        ThemeBuildSupport.Freeze(scaleTransform18);
        button17.SetValue(FrameworkElement.LayoutTransformProperty, scaleTransform18);
        grid4.AppendChild(button17);
        var button19 = new FrameworkElementFactory(typeof(Button));
        button19.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text468]!);
        button19.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1000));
        button19.SetValue(Grid.ColumnProperty, 1);
        var scaleTransform20 = new ScaleTransform { ScaleX = Double0_667, ScaleY = Double0_667 };
        ThemeBuildSupport.Freeze(scaleTransform20);
        button19.SetValue(FrameworkElement.LayoutTransformProperty, scaleTransform20);
        grid4.AppendChild(button19);
    }

    /// <summary>Creates top level resource 341 of the dictionary (line 8019 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create607()
    {
        var style1 = new Style(typeof(Frame));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_FrameCP");
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(Frame)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        var trigger5 = new Trigger { Property = Frame.NavigationUIVisibilityProperty, Value = NavigationUIVisibility.Visible };
        trigger5.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text836]!));
        style1.Triggers.Add(trigger5);
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = Frame.JournalOwnershipProperty, Value = JournalOwnership.OwnsJournal });
        multiTrigger6.Conditions.Add(new Condition { Property = Frame.NavigationUIVisibilityProperty, Value = NavigationUIVisibility.Automatic });
        multiTrigger6.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text836]!));
        style1.Triggers.Add(multiTrigger6);
        return style1;
    }

    /// <summary>Creates top level resource 363 of the dictionary (line 8089 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create629()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text845]!));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 1.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 1.0));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,2,2,2")));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 364 of the dictionary (line 8110 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create630()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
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
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text849]!, TextBd));
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text847]!, TextBd));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text849]!, TextBd));
        Create631(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        Create632(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8158 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private void Create631(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text847]!, TextBd));
    }

    /// <summary>Adds more to an object of an earlier method (line 8162 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create632(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text854]!, TextBd));
        trigger7.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text853]!, TextBd));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger8.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 365 of the dictionary (line 8181 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create633()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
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
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        trigger5.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text849]!));
        trigger5.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text851]!));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger6.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text849]!));
        Create634(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        Create635(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 8225 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private void Create634(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text847]!));
    }
}
