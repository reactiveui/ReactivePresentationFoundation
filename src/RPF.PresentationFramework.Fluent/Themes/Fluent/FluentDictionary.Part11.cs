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

namespace Microsoft.Windows.Themes;

/// <summary>Part 11 of the theme dictionary themes/fluent: static methods that create its resources.</summary>
internal sealed partial class FluentDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 5023 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create467(ControlTemplate controlTemplate2)
    {
        var trigger11 = new Trigger { Property = ItemsControl.HasItemsProperty, Value = false };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Hidden, TextExpander));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = TreeViewItem.IsExpandedProperty, Value = true };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "ItemsHost"));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger13.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("TreeViewItemBackgroundPointerOver"), TextBorder));
        controlTemplate2.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = TreeViewItem.IsSelectedProperty, Value = true };
        trigger14.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("TreeViewItemBackgroundSelected"), TextBorder));
        trigger14.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextActiveRectangle));
        controlTemplate2.Triggers.Add(trigger14);
        var multiTrigger15 = new MultiTrigger();
        multiTrigger15.Conditions.Add(new Condition { Property = HeaderedItemsControl.HasHeaderProperty, Value = false });
        multiTrigger15.Conditions.Add(new Condition { Property = FrameworkElement.WidthProperty, Value = double.NaN });
        multiTrigger15.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double75, TextPART_Header));
        controlTemplate2.Triggers.Add(multiTrigger15);
        var multiTrigger16 = new MultiTrigger();
        multiTrigger16.Conditions.Add(new Condition { Property = HeaderedItemsControl.HasHeaderProperty, Value = false });
        multiTrigger16.Conditions.Add(new Condition { Property = FrameworkElement.HeightProperty, Value = double.NaN });
        multiTrigger16.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double19, TextPART_Header));
        controlTemplate2.Triggers.Add(multiTrigger16);
    }

    /// <summary>Adds more to an object of an earlier method (line 5055 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create468(Style style1)
    {
        var trigger11 = new Trigger { Property = VirtualizingPanel.IsVirtualizingProperty, Value = true };
        var virtualizingStackPanel13 = new FrameworkElementFactory(typeof(VirtualizingStackPanel));
        var itemsPanelTemplate12 = new ItemsPanelTemplate { VisualTree = virtualizingStackPanel13 };
        trigger11.Setters.Add(new Setter(ItemsControl.ItemsPanelProperty, itemsPanelTemplate12));
        style1.Triggers.Add(trigger11);
    }

    /// <summary>Creates top level resource 221 of the dictionary (line 5067 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create470()
    {
        var style1 = new Style(typeof(UserControl));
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
        var controlTemplate2 = new ControlTemplate(typeof(UserControl)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 223 of the dictionary (line 5079 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static ControlTemplate Create472()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var adornerDecorator4 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        adornerDecorator4.AppendChild(contentPresenter5);
        grid3.AppendChild(adornerDecorator4);
        var resizeGrip6 = new FrameworkElementFactory(typeof(ResizeGrip), TextWindowResizeGrip);
        resizeGrip6.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        resizeGrip6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        resizeGrip6.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        resizeGrip6.SetValue(Control.IsTabStopProperty, false);
        grid3.AppendChild(resizeGrip6);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(Window)) { VisualTree = border2 };
        var multiTrigger7 = new MultiTrigger();
        multiTrigger7.Conditions.Add(new Condition { Property = Window.ResizeModeProperty, Value = ResizeMode.CanResizeWithGrip });
        multiTrigger7.Conditions.Add(new Condition { Property = Window.WindowStateProperty, Value = WindowState.Normal });
        multiTrigger7.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextWindowResizeGrip));
        controlTemplate1.Triggers.Add(multiTrigger7);
        var dataTrigger8 = new DataTrigger { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true };
        dataTrigger8.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.WindowBackground)));
        controlTemplate1.Triggers.Add(dataTrigger8);
        var dataTrigger9 = new DataTrigger { Binding = new Binding { Source = ThemeBuildSupport.DisableFluentThemeWindowBackdrop() }, Value = true };
        dataTrigger9.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.WindowBackground)));
        controlTemplate1.Triggers.Add(dataTrigger9);
        Create473(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5108 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create473(ControlTemplate controlTemplate1)
    {
        var dataTrigger10 = new DataTrigger { Binding = new Binding { Source = ThemeBuildSupport.IsWindows11OrNewer() }, Value = false };
        dataTrigger10.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.WindowBackground)));
        controlTemplate1.Triggers.Add(dataTrigger10);
    }

    /// <summary>Adds more to an object of an earlier method (line 5146 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create475(Style style1)
    {
        var dataTrigger11 = new DataTrigger { Binding = new Binding { Source = ThemeBuildSupport.DisableFluentThemeWindowBackdrop() }, Value = true };
        dataTrigger11.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.WindowBackground)));
        style1.Triggers.Add(dataTrigger11);
        var dataTrigger12 = new DataTrigger { Binding = new Binding { Source = ThemeBuildSupport.IsWindows11OrNewer() }, Value = false };
        dataTrigger12.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.WindowBackground)));
        style1.Triggers.Add(dataTrigger12);
    }
}
