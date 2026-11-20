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

/// <summary>Part 15 of the theme dictionary themes/aero2.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class Aero2NormalColorDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 5322 of the XAML).</summary>
    /// <param name="thumb15">The object to add to.</param>
    private void Create388(FrameworkElementFactory thumb15)
    {
        thumb15.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        thumb15.SetValue(FrameworkElement.WidthProperty, Double18);
        thumb15.SetValue(FrameworkElement.HeightProperty, Double11);
        thumb15.SetValue(Control.TemplateProperty, (ControlTemplate)_resources[Text610]!);
    }

    /// <summary>Adds more to an object of an earlier method (line 5334 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create389(ControlTemplate controlTemplate1)
    {
        var trigger9 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.TopLeft };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextTopTick));
        trigger9.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text612]!, TextThumb));
        trigger9.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("2,5,0,5"), TextTrackBackground));
        controlTemplate1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.BottomRight };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextBottomTick));
        trigger10.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text614]!, TextThumb));
        trigger10.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,5,2,5"), TextTrackBackground));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = Slider.TickPlacementProperty, Value = TickPlacement.Both };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextTopTick));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextBottomTick));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = Slider.IsSelectionRangeEnabledProperty, Value = true };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextPART_SelectionRange));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger13.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextBlue), TextThumb));
        controlTemplate1.Triggers.Add(trigger13);
    }

    /// <summary>Creates top level resource 213 of the dictionary (line 5357 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create390()
    {
        var style1 = new Style(typeof(Slider));
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, (Brush)_resources[Text574]!));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text597]!));
        var trigger2 = new Trigger { Property = Slider.OrientationProperty, Value = Orientation.Vertical };
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text616]!));
        style1.Triggers.Add(trigger2);
        return style1;
    }

    /// <summary>Creates top level resource 225 of the dictionary (line 5476 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create402()
    {
        var style1 = new Style(typeof(TabControl));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text632]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text633]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        var grid3 = new FrameworkElementFactory(typeof(Grid), TextTemplateRoot);
        grid3.SetValue(UIElement.ClipToBoundsProperty, true);
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition), TextColumnDefinition0);
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition), TextColumnDefinition1);
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text0));
        grid3.AppendChild(columnDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition), TextRowDefinition0);
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition), TextRowDefinition1);
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid3.AppendChild(rowDefinition7);
        var tabPanel8 = new FrameworkElementFactory(typeof(TabPanel), TextHeaderPanel);
        tabPanel8.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        tabPanel8.SetValue(Grid.ColumnProperty, 0);
        tabPanel8.SetValue(Grid.RowProperty, 0);
        tabPanel8.SetValue(Panel.IsItemsHostProperty, true);
        Create403(tabPanel8);
        grid3.AppendChild(tabPanel8);
        Create404(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(TabControl)) { VisualTree = grid3 };
        Create405(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 226 of the dictionary (line 5564 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create407()
    {
        var style1 = new Style(typeof(TabItem));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text241]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, ThemeBuildSupport.BrushOf(TextBlack)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text623]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text625]!));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("6,2,6,2")));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch));
        var grid3 = new FrameworkElementFactory(typeof(Grid), TextTemplateRoot);
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var border4 = new FrameworkElementFactory(typeof(Border), TextMainBorder);
        border4.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1110));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        var border5 = new FrameworkElementFactory(typeof(Border), TextInnerBorder);
        border5.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1110));
        border5.SetValue(Border.BackgroundProperty, (Brush)_resources[Text632]!);
        border5.SetValue(Border.BorderBrushProperty, (Brush)_resources[Text633]!);
        border5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text12));
        border5.SetValue(UIElement.OpacityProperty, 0.0);
        border4.AppendChild(border5);
        grid3.AppendChild(border4);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        contentPresenter6.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter6.SetBinding(
            FrameworkElement.HorizontalAlignmentProperty,
            new Binding { Path = new(Control.HorizontalContentAlignmentProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ItemsControl) } });
        Create408(contentPresenter6);
        grid3.AppendChild(contentPresenter6);
        var controlTemplate2 = new ControlTemplate(typeof(TabItem)) { VisualTree = grid3 };
        Create409(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5599 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create409(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger7 = new MultiDataTrigger();
        multiDataTrigger7.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsMouseOverProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger7.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Left
            });
        multiDataTrigger7.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text627]!, TextMainBorder));
        multiDataTrigger7.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text630]!, TextMainBorder));
        multiDataTrigger7.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1101), TextInnerBorder));
        multiDataTrigger7.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1101), TextMainBorder));
        controlTemplate2.Triggers.Add(multiDataTrigger7);
        var multiDataTrigger8 = new MultiDataTrigger();
        multiDataTrigger8.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsMouseOverProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger8.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Bottom
            });
        Create410(multiDataTrigger8);
        controlTemplate2.Triggers.Add(multiDataTrigger8);
        Create411(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 5614 of the XAML).</summary>
    /// <param name="multiDataTrigger8">The object to add to.</param>
    private void Create410(MultiDataTrigger multiDataTrigger8)
    {
        multiDataTrigger8.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text627]!, TextMainBorder));
        multiDataTrigger8.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text630]!, TextMainBorder));
        multiDataTrigger8.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1011), TextInnerBorder));
        multiDataTrigger8.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1011), TextMainBorder));
    }

    /// <summary>Adds more to an object of an earlier method (line 5619 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create411(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger9 = new MultiDataTrigger();
        multiDataTrigger9.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsMouseOverProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger9.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Right
            });
        multiDataTrigger9.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text627]!, TextMainBorder));
        multiDataTrigger9.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text630]!, TextMainBorder));
        multiDataTrigger9.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0111), TextInnerBorder));
        multiDataTrigger9.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0111), TextMainBorder));
        controlTemplate2.Triggers.Add(multiDataTrigger9);
        var multiDataTrigger10 = new MultiDataTrigger();
        multiDataTrigger10.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(UIElement.IsMouseOverProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger10.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Top
            });
        Create412(multiDataTrigger10);
        controlTemplate2.Triggers.Add(multiDataTrigger10);
        Create413(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 5634 of the XAML).</summary>
    /// <param name="multiDataTrigger10">The object to add to.</param>
    private void Create412(MultiDataTrigger multiDataTrigger10)
    {
        multiDataTrigger10.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text627]!, TextMainBorder));
        multiDataTrigger10.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text630]!, TextMainBorder));
        multiDataTrigger10.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1110), TextInnerBorder));
        multiDataTrigger10.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1110), TextMainBorder));
    }

    /// <summary>Adds more to an object of an earlier method (line 5639 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create413(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger11 = new MultiDataTrigger();
        multiDataTrigger11.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger11.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Left
            });
        multiDataTrigger11.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_56, TextContentPresenter));
        multiDataTrigger11.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text634]!, TextMainBorder));
        multiDataTrigger11.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text635]!, TextMainBorder));
        multiDataTrigger11.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1101), TextInnerBorder));
        multiDataTrigger11.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1101), TextMainBorder));
        controlTemplate2.Triggers.Add(multiDataTrigger11);
        var multiDataTrigger12 = new MultiDataTrigger();
        multiDataTrigger12.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger12.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Bottom
            });
        Create414(multiDataTrigger12);
        controlTemplate2.Triggers.Add(multiDataTrigger12);
        Create415(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 5655 of the XAML).</summary>
    /// <param name="multiDataTrigger12">The object to add to.</param>
    private void Create414(MultiDataTrigger multiDataTrigger12)
    {
        multiDataTrigger12.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_56, TextContentPresenter));
        multiDataTrigger12.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text634]!, TextMainBorder));
        multiDataTrigger12.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text635]!, TextMainBorder));
        multiDataTrigger12.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1011), TextInnerBorder));
        multiDataTrigger12.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1011), TextMainBorder));
    }

    /// <summary>Adds more to an object of an earlier method (line 5661 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create415(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger13 = new MultiDataTrigger();
        multiDataTrigger13.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger13.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Right
            });
        multiDataTrigger13.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_56, TextContentPresenter));
        multiDataTrigger13.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text634]!, TextMainBorder));
        multiDataTrigger13.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text635]!, TextMainBorder));
        multiDataTrigger13.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0111), TextInnerBorder));
        multiDataTrigger13.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0111), TextMainBorder));
        controlTemplate2.Triggers.Add(multiDataTrigger13);
        var multiDataTrigger14 = new MultiDataTrigger();
        multiDataTrigger14.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger14.Conditions.Add(
            new Condition
            {
                Binding = new Binding
                {
                    Path = new(TabControl.TabStripPlacementProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(TabControl) }
                },
                Value = Dock.Top
            });
        Create416(multiDataTrigger14);
        controlTemplate2.Triggers.Add(multiDataTrigger14);
        Create417(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 5677 of the XAML).</summary>
    /// <param name="multiDataTrigger14">The object to add to.</param>
    private void Create416(MultiDataTrigger multiDataTrigger14)
    {
        multiDataTrigger14.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_56, TextContentPresenter));
        multiDataTrigger14.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)_resources[Text634]!, TextMainBorder));
        multiDataTrigger14.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text635]!, TextMainBorder));
        multiDataTrigger14.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1110), TextInnerBorder));
        multiDataTrigger14.Setters.Add(new Setter(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1110), TextMainBorder));
    }

    /// <summary>Creates top level resource 231 of the dictionary (line 5775 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create429()
    {
        var style1 = new Style(typeof(TextBoxBase));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text659]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder2);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer4.SetValue(UIElement.FocusableProperty, false);
        scrollViewer4.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        scrollViewer4.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(TextBoxBase)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_56, TextBorder2));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text661]!, TextBorder2));
        controlTemplate2.Triggers.Add(trigger6);
        Create430(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create431(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5806 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create430(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text662]!, TextBorder2));
        controlTemplate2.Triggers.Add(trigger7);
    }

    /// <summary>Creates top level resource 232 of the dictionary (line 5836 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create432()
    {
        var style1 = new Style(typeof(PasswordBox));
        style1.Setters.Add(new Setter(PasswordBox.PasswordCharProperty, '\u25cf'));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text659]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder2);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer4.SetValue(UIElement.FocusableProperty, false);
        scrollViewer4.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        scrollViewer4.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(PasswordBox)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger5.Setters.Add(new Setter(UIElement.OpacityProperty, Double0_56, TextBorder2));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger6.Setters.Add(new Setter(Border.BorderBrushProperty, (Brush)_resources[Text661]!, TextBorder2));
        controlTemplate2.Triggers.Add(trigger6);
        Create430(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create434(style1);
        return style1;
    }

    /// <summary>Creates top level resource 233 of the dictionary (line 5901 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create435()
    {
        return new(typeof(TextBox), (Style)_resources[typeof(TextBoxBase)]!);
    }

    /// <summary>Creates top level resource 234 of the dictionary (line 5908 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create436()
    {
        var style1 = new Style(typeof(RichTextBox), (Style)_resources[typeof(TextBoxBase)]!);
        style1.Resources.Add(typeof(FlowDocument), Create437());
        style1.Resources.Add(typeof(Hyperlink), Create438());
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double10));
        return style1;
    }

    /// <summary>Creates a resource of a local dictionary (line 5917 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create438()
    {
        var style1 = new Style(typeof(Hyperlink), (Style)_resources[typeof(Hyperlink)]!);
        var trigger2 = new Trigger { Property = ContentElement.IsMouseOverProperty, Value = true };
        trigger2.Setters.Add(new Setter(TextElement.ForegroundProperty, ThemeBuildSupport.BrushOf(TextBlue)));
        style1.Triggers.Add(trigger2);
        var trigger3 = new Trigger { Property = ContentElement.IsEnabledProperty, Value = false };
        trigger3.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        style1.Triggers.Add(trigger3);
        return style1;
    }

    /// <summary>Creates top level resource 239 of the dictionary (line 5984 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create443()
    {
        var style1 = new Style(typeof(ToolTip));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, (Brush)_resources[Text663]!));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text665]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, (Brush)_resources[Text667]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("6,4")));
        style1.Setters.Add(new Setter(Control.FontFamilyProperty, new DynamicResourceExtension(SystemFonts.StatusFontFamilyKey)));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, new DynamicResourceExtension(SystemFonts.StatusFontSizeKey)));
        style1.Setters.Add(new Setter(Control.FontStyleProperty, new DynamicResourceExtension(SystemFonts.StatusFontStyleKey)));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, new DynamicResourceExtension(SystemFonts.StatusFontWeightKey)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(ToolTip.HasDropShadowProperty, false));
        style1.Setters.Add(new Setter(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ToolTip)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 240 of the dictionary (line 6025 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create444()
    {
        var style1 = new Style(typeof(TreeView));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, (Brush)_resources[Text255]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var scrollViewer4 = new FrameworkElementFactory(typeof(ScrollViewer), "_tv_scrollviewer_");
        scrollViewer4.SetValue(Control.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        scrollViewer4.SetValue(UIElement.FocusableProperty, false);
        scrollViewer4.SetValue(ScrollViewer.CanContentScrollProperty, false);
        scrollViewer4.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.HorizontalScrollBarVisibilityProperty));
        scrollViewer4.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.VerticalScrollBarVisibilityProperty));
        scrollViewer4.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        scrollViewer4.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        scrollViewer4.AppendChild(itemsPresenter5);
        border3.AppendChild(scrollViewer4);
        var controlTemplate2 = new ControlTemplate(typeof(TreeView)) { VisualTree = border3 };
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        Create445(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        Create446(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create447(style1);
        return style1;
    }

    /// <summary>Creates top level resource 250 of the dictionary (line 6127 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create457()
    {
        var style1 = new Style(typeof(ToggleButton));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double16));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double16));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(FrameworkElement.WidthProperty, Double16);
        border3.SetValue(FrameworkElement.HeightProperty, Double16);
        border3.SetValue(Border.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        border3.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf("5,5,5,5"));
        var path4 = new FrameworkElementFactory(typeof(ShapePath), TextExpandPath);
        path4.SetValue(Shape.FillProperty, (Brush)_resources[Text673]!);
        path4.SetValue(Shape.StrokeProperty, (Brush)_resources[Text671]!);
        path4.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text686]!);
        var rotateTransform5 = new RotateTransform { Angle = Double135, CenterX = Double3, CenterY = Double3 };
        ThemeBuildSupport.Freeze(rotateTransform5);
        path4.SetValue(UIElement.RenderTransformProperty, rotateTransform5);
        border3.AppendChild(path4);
        var controlTemplate2 = new ControlTemplate(typeof(ToggleButton)) { VisualTree = border3 };
        var trigger6 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        var rotateTransform7 = new RotateTransform { Angle = Double180, CenterX = Double3, CenterY = Double3 };
        ThemeBuildSupport.Freeze(rotateTransform7);
        trigger6.Setters.Add(new Setter(UIElement.RenderTransformProperty, rotateTransform7, TextExpandPath));
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text680]!, TextExpandPath));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text678]!, TextExpandPath));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger8 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger8.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text674]!, TextExpandPath));
        trigger8.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text676]!, TextExpandPath));
        controlTemplate2.Triggers.Add(trigger8);
        Create458(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6180 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create458(ControlTemplate controlTemplate2)
    {
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = UIElement.IsMouseOverProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = ToggleButton.IsCheckedProperty, Value = true });
        multiTrigger9.Setters.Add(new Setter(Shape.StrokeProperty, (Brush)_resources[Text682]!, TextExpandPath));
        multiTrigger9.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text684]!, TextExpandPath));
        controlTemplate2.Triggers.Add(multiTrigger9);
    }

    /// <summary>Creates top level resource 252 of the dictionary (line 6213 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create460()
    {
        var style1 = new Style(typeof(TreeViewItem));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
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
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text693]!));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.MinWidthProperty, Double19);
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create461(columnDefinition6);
        grid3.AppendChild(columnDefinition6);
        Create462(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(TreeViewItem)) { VisualTree = grid3 };
        Create463(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create447(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6237 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create462(FrameworkElementFactory grid3)
    {
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        grid3.AppendChild(rowDefinition8);
        var toggleButton9 = new FrameworkElementFactory(typeof(ToggleButton), TextExpander);
        toggleButton9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text690]!);
        toggleButton9.SetBinding(ToggleButton.IsCheckedProperty, new Binding { Path = new(TreeViewItem.IsExpandedProperty), RelativeSource = RelativeSource.TemplatedParent });
        toggleButton9.SetValue(ButtonBase.ClickModeProperty, ClickMode.Press);
        grid3.AppendChild(toggleButton9);
        var border10 = new FrameworkElementFactory(typeof(Border), TextBd);
        border10.SetValue(Grid.ColumnProperty, 1);
        border10.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border10.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border10.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border10.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border10.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter11 = new FrameworkElementFactory(typeof(ContentPresenter), "PART_Header");
        contentPresenter11.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter11.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border10.AppendChild(contentPresenter11);
        grid3.AppendChild(border10);
        var itemsPresenter12 = new FrameworkElementFactory(typeof(ItemsPresenter), "ItemsHost");
        itemsPresenter12.SetValue(Grid.RowProperty, 1);
        itemsPresenter12.SetValue(Grid.ColumnProperty, 1);
        itemsPresenter12.SetValue(Grid.ColumnSpanProperty, Int2);
        grid3.AppendChild(itemsPresenter12);
    }

    /// <summary>Creates top level resource 255 of the dictionary (line 6386 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create467()
    {
        var style1 = new Style(typeof(Window));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var adornerDecorator4 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        adornerDecorator4.AppendChild(contentPresenter5);
        border3.AppendChild(adornerDecorator4);
        var controlTemplate2 = new ControlTemplate(typeof(Window)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        var trigger6 = new Trigger { Property = Window.ResizeModeProperty, Value = ResizeMode.CanResizeWithGrip };
        trigger6.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text697]!));
        style1.Triggers.Add(trigger6);
        return style1;
    }

    /// <summary>Creates top level resource 258 of the dictionary (line 6434 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create470()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel), TextPanel);
        dockPanel3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        var popup4 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup4.SetValue(Popup.AllowsTransparencyProperty, true);
        popup4.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup4.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup4.SetValue(UIElement.FocusableProperty, false);
        popup4.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        var systemDropShadowChrome5 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome5.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent));
        var border6 = new FrameworkElementFactory(typeof(Border), TextSubMenuBorder);
        border6.SetResourceReference(Border.BackgroundProperty, SystemColors.MenuBrushKey);
        border6.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border6.SetResourceReference(Border.BorderBrushProperty, SystemColors.ActiveBorderBrushKey);
        var scrollViewer7 = new FrameworkElementFactory(typeof(ScrollViewer), TextSubMenuScrollViewer);
        scrollViewer7.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid8 = new FrameworkElementFactory(typeof(Grid));
        grid8.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas9 = new FrameworkElementFactory(typeof(Canvas));
        canvas9.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas9.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas9.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle10 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        Create288(rectangle10);
        canvas9.AppendChild(rectangle10);
        grid8.AppendChild(canvas9);
        Create289(grid8);
        scrollViewer7.AppendChild(grid8);
        border6.AppendChild(scrollViewer7);
        systemDropShadowChrome5.AppendChild(border6);
        popup4.AppendChild(systemDropShadowChrome5);
        dockPanel3.AppendChild(popup4);
        Create473(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(MenuItem)) { VisualTree = dockPanel3 };
        Create474(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6477 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private void Create473(FrameworkElementFactory dockPanel3)
    {
        var path11 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0 2 0 0"));
        path11.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextWhite2));
        path11.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#AAAAAA"));
        path11.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path11.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text364]!);
        dockPanel3.AppendChild(path11);
    }

    /// <summary>Creates top level resource 260 of the dictionary (line 6568 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create476()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0000)));
        style1.Setters.Add(new Setter(UIElement.IsEnabledProperty, false));
        style1.Setters.Add(new Setter(ButtonBase.CommandProperty, NavigationCommands.BrowseBack));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextR1);
        rectangle4.SetValue(DockPanel.DockProperty, Dock.Right);
        rectangle4.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle4.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle4.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        dockPanel3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextB1);
        rectangle5.SetValue(DockPanel.DockProperty, Dock.Bottom);
        rectangle5.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle5.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle5.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        dockPanel3.AppendChild(rectangle5);
        var rectangle6 = new FrameworkElementFactory(typeof(Rectangle), TextL1);
        rectangle6.SetValue(DockPanel.DockProperty, Dock.Left);
        rectangle6.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle6.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle6.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
        dockPanel3.AppendChild(rectangle6);
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), TextT1);
        rectangle7.SetValue(DockPanel.DockProperty, Dock.Top);
        rectangle7.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle7.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        Create477(rectangle7);
        dockPanel3.AppendChild(rectangle7);
        Create478(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = dockPanel3 };
        Create483(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6608 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private void Create478(FrameworkElementFactory dockPanel3)
    {
        var grid8 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid8.AppendChild(columnDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid8.AppendChild(columnDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid8.AppendChild(rowDefinition11);
        var viewbox12 = new FrameworkElementFactory(typeof(Viewbox));
        viewbox12.SetValue(Grid.ColumnProperty, 0);
        viewbox12.SetValue(Grid.RowProperty, 0);
        var grid13 = new FrameworkElementFactory(typeof(Grid));
        grid13.SetValue(FrameworkElement.WidthProperty, Double50);
        grid13.SetValue(FrameworkElement.HeightProperty, Double50);
        grid13.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("15,0,0,0"));
        var ellipse14 = new FrameworkElementFactory(typeof(Ellipse), TextEllipseBackground);
        ellipse14.SetValue(UIElement.OpacityProperty, 1.0);
        ellipse14.SetValue(Shape.StrokeThicknessProperty, Double2);
        var gradientStop16 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#B3E2A2"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop16);
        var gradientStop17 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text25B40E), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop17);
        var linearGradientBrush15 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush15.GradientStops.Add(gradientStop16);
        linearGradientBrush15.GradientStops.Add(gradientStop17);
        ThemeBuildSupport.Freeze(linearGradientBrush15);
        ellipse14.SetValue(Shape.FillProperty, linearGradientBrush15);
        Create479(ellipse14);
        grid13.AppendChild(ellipse14);
        Create480(grid13);
        viewbox12.AppendChild(grid13);
        grid8.AppendChild(viewbox12);
        Create481(grid8);
        dockPanel3.AppendChild(grid8);
    }

    /// <summary>Adds more to an object of an earlier method (line 6687 of the XAML).</summary>
    /// <param name="grid8">The object to add to.</param>
    private void Create481(FrameworkElementFactory grid8)
    {
        var dockPanel18 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel18.SetValue(Grid.ColumnProperty, 1);
        dockPanel18.SetValue(Grid.RowProperty, 0);
        var rectangle19 = new FrameworkElementFactory(typeof(Rectangle), TextR2);
        rectangle19.SetValue(DockPanel.DockProperty, Dock.Right);
        rectangle19.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle19.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle19.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        dockPanel18.AppendChild(rectangle19);
        var rectangle20 = new FrameworkElementFactory(typeof(Rectangle), TextB2);
        rectangle20.SetValue(DockPanel.DockProperty, Dock.Bottom);
        rectangle20.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle20.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle20.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        dockPanel18.AppendChild(rectangle20);
        var rectangle21 = new FrameworkElementFactory(typeof(Rectangle), TextL2);
        rectangle21.SetValue(DockPanel.DockProperty, Dock.Left);
        rectangle21.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle21.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle21.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
        dockPanel18.AppendChild(rectangle21);
        var rectangle22 = new FrameworkElementFactory(typeof(Rectangle), TextT2);
        rectangle22.SetValue(DockPanel.DockProperty, Dock.Top);
        rectangle22.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle22.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle22.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
        dockPanel18.AppendChild(rectangle22);
        var grid23 = new FrameworkElementFactory(typeof(Grid));
        Create482(grid23);
        dockPanel18.AppendChild(grid23);
        grid8.AppendChild(dockPanel18);
    }

    /// <summary>Adds more to an object of an earlier method (line 6713 of the XAML).</summary>
    /// <param name="grid23">The object to add to.</param>
    private void Create482(FrameworkElementFactory grid23)
    {
        grid23.SetValue(FrameworkElement.WidthProperty, Double10);
        var menu24 = new FrameworkElementFactory(typeof(Menu));
        menu24.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text704]!);
        var menuItem25 = new FrameworkElementFactory(typeof(MenuItem), TextNavWinMenu);
        menuItem25.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text700]!);
        menuItem25.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text699]!);
        menuItem25.SetBinding(
            ItemsControl.ItemsSourceProperty,
            new Binding
            {
                Path = new(NavigationWindow.BackStackProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) },
                Mode = BindingMode.OneTime,
                Converter = (IValueConverter)_resources[Text698]!
            });
        menuItem25.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text02, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        menu24.AppendChild(menuItem25);
        grid23.AppendChild(menu24);
    }

    /// <summary>Creates top level resource 261 of the dictionary (line 6845 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create485()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0000)));
        style1.Setters.Add(new Setter(UIElement.IsEnabledProperty, false));
        style1.Setters.Add(new Setter(ButtonBase.CommandProperty, NavigationCommands.BrowseForward));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextR1);
        rectangle4.SetValue(DockPanel.DockProperty, Dock.Right);
        rectangle4.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle4.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle4.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        dockPanel3.AppendChild(rectangle4);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextB1);
        rectangle5.SetValue(DockPanel.DockProperty, Dock.Bottom);
        rectangle5.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle5.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle5.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        dockPanel3.AppendChild(rectangle5);
        var rectangle6 = new FrameworkElementFactory(typeof(Rectangle), TextL1);
        rectangle6.SetValue(DockPanel.DockProperty, Dock.Left);
        rectangle6.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle6.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle6.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
        dockPanel3.AppendChild(rectangle6);
        var rectangle7 = new FrameworkElementFactory(typeof(Rectangle), TextT1);
        rectangle7.SetValue(DockPanel.DockProperty, Dock.Top);
        rectangle7.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle7.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        Create477(rectangle7);
        dockPanel3.AppendChild(rectangle7);
        Create487(dockPanel3);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = dockPanel3 };
        Create483(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 6885 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private void Create487(FrameworkElementFactory dockPanel3)
    {
        var grid8 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid8.AppendChild(columnDefinition9);
        var columnDefinition10 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition10.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid8.AppendChild(columnDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text22));
        grid8.AppendChild(rowDefinition11);
        var viewbox12 = new FrameworkElementFactory(typeof(Viewbox));
        viewbox12.SetValue(Grid.ColumnProperty, 0);
        viewbox12.SetValue(Grid.RowProperty, 0);
        var grid13 = new FrameworkElementFactory(typeof(Grid));
        grid13.SetValue(FrameworkElement.WidthProperty, Double50);
        grid13.SetValue(FrameworkElement.HeightProperty, Double50);
        grid13.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("15,0,0,0"));
        var ellipse14 = new FrameworkElementFactory(typeof(Ellipse), TextEllipseBackground);
        ellipse14.SetValue(UIElement.OpacityProperty, 1.0);
        ellipse14.SetValue(Shape.StrokeThicknessProperty, Double2);
        var gradientStop16 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#B3E2A2"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop16);
        var gradientStop17 = new GradientStop { Color = ThemeBuildSupport.ColorOf(Text25B40E), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop17);
        var linearGradientBrush15 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text012) };
        linearGradientBrush15.GradientStops.Add(gradientStop16);
        linearGradientBrush15.GradientStops.Add(gradientStop17);
        ThemeBuildSupport.Freeze(linearGradientBrush15);
        ellipse14.SetValue(Shape.FillProperty, linearGradientBrush15);
        Create479(ellipse14);
        grid13.AppendChild(ellipse14);
        Create489(grid13);
        viewbox12.AppendChild(grid13);
        grid8.AppendChild(viewbox12);
        Create490(grid8);
        dockPanel3.AppendChild(grid8);
    }

    /// <summary>Adds more to an object of an earlier method (line 6964 of the XAML).</summary>
    /// <param name="grid8">The object to add to.</param>
    private void Create490(FrameworkElementFactory grid8)
    {
        var dockPanel18 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel18.SetValue(Grid.ColumnProperty, 1);
        dockPanel18.SetValue(Grid.RowProperty, 0);
        var rectangle19 = new FrameworkElementFactory(typeof(Rectangle), TextR2);
        rectangle19.SetValue(DockPanel.DockProperty, Dock.Right);
        rectangle19.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle19.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle19.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        dockPanel18.AppendChild(rectangle19);
        var rectangle20 = new FrameworkElementFactory(typeof(Rectangle), TextB2);
        rectangle20.SetValue(DockPanel.DockProperty, Dock.Bottom);
        rectangle20.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle20.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle20.SetResourceReference(Shape.FillProperty, SystemColors.ControlDarkDarkBrushKey);
        dockPanel18.AppendChild(rectangle20);
        var rectangle21 = new FrameworkElementFactory(typeof(Rectangle), TextL2);
        rectangle21.SetValue(DockPanel.DockProperty, Dock.Left);
        rectangle21.SetValue(FrameworkElement.WidthProperty, 1.0);
        rectangle21.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle21.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
        dockPanel18.AppendChild(rectangle21);
        var rectangle22 = new FrameworkElementFactory(typeof(Rectangle), TextT2);
        rectangle22.SetValue(DockPanel.DockProperty, Dock.Top);
        rectangle22.SetValue(FrameworkElement.HeightProperty, 1.0);
        rectangle22.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        rectangle22.SetResourceReference(Shape.FillProperty, SystemColors.ControlLightLightBrushKey);
        dockPanel18.AppendChild(rectangle22);
        var grid23 = new FrameworkElementFactory(typeof(Grid));
        Create491(grid23);
        dockPanel18.AppendChild(grid23);
        grid8.AppendChild(dockPanel18);
    }

    /// <summary>Adds more to an object of an earlier method (line 6990 of the XAML).</summary>
    /// <param name="grid23">The object to add to.</param>
    private void Create491(FrameworkElementFactory grid23)
    {
        grid23.SetValue(FrameworkElement.WidthProperty, Double10);
        var menu24 = new FrameworkElementFactory(typeof(Menu));
        menu24.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text704]!);
        var menuItem25 = new FrameworkElementFactory(typeof(MenuItem), TextNavWinMenu);
        menuItem25.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text700]!);
        menuItem25.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text699]!);
        menuItem25.SetBinding(
            ItemsControl.ItemsSourceProperty,
            new Binding
            {
                Path = new(NavigationWindow.ForwardStackProperty),
                RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(NavigationWindow) },
                Mode = BindingMode.OneTime,
                Converter = (IValueConverter)_resources[Text698]!
            });
        menuItem25.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text02, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        menu24.AppendChild(menuItem25);
        grid23.AppendChild(menu24);
    }
}
