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
using System.Windows.Navigation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 13 of the theme dictionary themes/classic: instance methods that create its resources.</summary>
internal sealed partial class ClassicDictionary
{
    /// <summary>Creates top level resource 76 of the dictionary (line 3322 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create201()
    {
        var style1 = new Style(typeof(GroupBox));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text6));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid3.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text6));
        grid3.AppendChild(columnDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition8.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition8);
        var rowDefinition9 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition9.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition9);
        var rowDefinition10 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition10.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid3.AppendChild(rowDefinition10);
        var rowDefinition11 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition11.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text6));
        grid3.AppendChild(rowDefinition11);
        Create202(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(GroupBox)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3347 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create202(FrameworkElementFactory grid3)
    {
        var border12 = new FrameworkElementFactory(typeof(Border));
        border12.SetValue(Grid.RowProperty, 1);
        border12.SetValue(Grid.RowSpanProperty, Int3);
        border12.SetValue(Grid.ColumnProperty, 0);
        border12.SetValue(Grid.ColumnSpanProperty, Int4);
        border12.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border12.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        border12.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid3.AppendChild(border12);
        var classicBorderDecorator13 = new FrameworkElementFactory(typeof(ClassicBorderDecorator));
        classicBorderDecorator13.SetValue(Grid.RowProperty, 1);
        classicBorderDecorator13.SetValue(Grid.RowSpanProperty, Int3);
        classicBorderDecorator13.SetValue(Grid.ColumnSpanProperty, Int4);
        classicBorderDecorator13.SetValue(ClassicBorderDecorator.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        classicBorderDecorator13.SetValue(ClassicBorderDecorator.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        classicBorderDecorator13.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Etched);
        var binding15 = new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextHeader };
        var binding16 = new Binding { Path = new(FrameworkElement.ActualWidthProperty), RelativeSource = RelativeSource.Self };
        var binding17 = new Binding { Path = new(FrameworkElement.ActualHeightProperty), RelativeSource = RelativeSource.Self };
        var multiBinding14 = new MultiBinding { Converter = (IMultiValueConverter)_resources[Text257]!, ConverterParameter = "7" };
        multiBinding14.Bindings.Add(binding15);
        multiBinding14.Bindings.Add(binding16);
        multiBinding14.Bindings.Add(binding17);
        classicBorderDecorator13.SetBinding(UIElement.OpacityMaskProperty, multiBinding14);
        grid3.AppendChild(classicBorderDecorator13);
        var border18 = new FrameworkElementFactory(typeof(Border), TextHeader);
        border18.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text3030));
        border18.SetValue(Grid.RowProperty, 0);
        Create203(border18);
        grid3.AppendChild(border18);
        Create204(grid3);
    }

    /// <summary>Creates top level resource 84 of the dictionary (line 3609 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create213()
    {
        var style1 = new Style(typeof(ListBoxItem));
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
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2000)));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBd);
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        Create93(contentPresenter4);
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(ListBoxItem)) { VisualTree = border3 };
        Create215(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3633 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create215(ControlTemplate controlTemplate2)
    {
        var trigger5 = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), TextBd));
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = ListBoxItem.IsSelectedProperty, Value = true });
        multiTrigger6.Conditions.Add(new Condition { Property = Selector.IsSelectionActiveProperty, Value = false });
        multiTrigger6.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightBrushKey), TextBd));
        multiTrigger6.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.InactiveSelectionHighlightTextBrushKey)));
        controlTemplate2.Triggers.Add(multiTrigger6);
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger7);
        var multiDataTrigger8 = new MultiDataTrigger();
        multiDataTrigger8.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger8.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text263]!));
        controlTemplate2.Triggers.Add(multiDataTrigger8);
    }

    /// <summary>Creates top level resource 87 of the dictionary (line 3786 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create222()
    {
        var style1 = new Style(typeof(GridViewColumnHeader));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text32)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("2,0,2,0")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var classicBorderDecorator4 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextContentContainer);
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Raised);
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter5.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter5.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        classicBorderDecorator4.AppendChild(contentPresenter5);
        grid3.AppendChild(classicBorderDecorator4);
        var canvas6 = new FrameworkElementFactory(typeof(Canvas));
        var thumb7 = new FrameworkElementFactory(typeof(Thumb), "PART_HeaderGripper");
        thumb7.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text272]!);
        thumb7.SetValue(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        canvas6.AppendChild(thumb7);
        grid3.AppendChild(canvas6);
        Create223(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = grid3 };
        Create224(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create225(style1);
        return style1;
    }

    /// <summary>Creates top level resource 98 of the dictionary (line 4125 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create237()
    {
        var style1 = new Style(typeof(ScrollViewer));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid3.AppendChild(columnDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid3.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition7);
        var border8 = new FrameworkElementFactory(typeof(Border));
        border8.SetValue(Grid.RowProperty, 1);
        border8.SetValue(Grid.ColumnProperty, 0);
        var scrollContentPresenter9 = new FrameworkElementFactory(typeof(ScrollContentPresenter));
        scrollContentPresenter9.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        scrollContentPresenter9.SetValue(ScrollContentPresenter.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        border8.AppendChild(scrollContentPresenter9);
        grid3.AppendChild(border8);
        var repeatButton10 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text295]!);
        repeatButton10.SetValue(Grid.RowProperty, 0);
        repeatButton10.SetValue(Grid.ColumnProperty, 0);
        Create238(repeatButton10);
        grid3.AppendChild(repeatButton10);
        Create239(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4148 of the XAML).</summary>
    /// <param name="repeatButton10">The object to add to.</param>
    private void Create238(FrameworkElementFactory repeatButton10)
    {
        repeatButton10.SetValue(ButtonBase.CommandProperty, ScrollBar.LineUpCommand);
        repeatButton10.SetBinding(ButtonBase.CommandTargetProperty, new Binding { RelativeSource = RelativeSource.TemplatedParent });
        repeatButton10.SetValue(UIElement.FocusableProperty, false);
        var binding12 = new Binding { Path = new(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding13 = new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding14 = new Binding { Path = new(ScrollViewer.ExtentHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding15 = new Binding { Path = new(ScrollViewer.ViewportHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding11 = new MultiBinding { FallbackValue = "Visibility.Collapsed", Converter = (IMultiValueConverter)_resources[Text280]!, ConverterParameter = Text02 };
        multiBinding11.Bindings.Add(binding12);
        multiBinding11.Bindings.Add(binding13);
        multiBinding11.Bindings.Add(binding14);
        multiBinding11.Bindings.Add(binding15);
        repeatButton10.SetBinding(UIElement.VisibilityProperty, multiBinding11);
        var path16 = new FrameworkElementFactory(typeof(ShapePath));
        path16.SetResourceReference(Shape.FillProperty, SystemColors.MenuTextBrushKey);
        path16.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text283]!);
        repeatButton10.AppendChild(path16);
    }

    /// <summary>Adds more to an object of an earlier method (line 4172 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create239(FrameworkElementFactory grid3)
    {
        var repeatButton11 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text295]!);
        repeatButton11.SetValue(Grid.RowProperty, Int2);
        repeatButton11.SetValue(Grid.ColumnProperty, 0);
        repeatButton11.SetValue(ButtonBase.CommandProperty, ScrollBar.LineDownCommand);
        repeatButton11.SetBinding(ButtonBase.CommandTargetProperty, new Binding { RelativeSource = RelativeSource.TemplatedParent });
        repeatButton11.SetValue(UIElement.FocusableProperty, false);
        var binding13 = new Binding { Path = new(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding14 = new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding15 = new Binding { Path = new(ScrollViewer.ExtentHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding16 = new Binding { Path = new(ScrollViewer.ViewportHeightProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding12 = new MultiBinding { FallbackValue = "Visibility.Collapsed", Converter = (IMultiValueConverter)_resources[Text280]!, ConverterParameter = "100" };
        multiBinding12.Bindings.Add(binding13);
        multiBinding12.Bindings.Add(binding14);
        multiBinding12.Bindings.Add(binding15);
        multiBinding12.Bindings.Add(binding16);
        repeatButton11.SetBinding(UIElement.VisibilityProperty, multiBinding12);
        var path17 = new FrameworkElementFactory(typeof(ShapePath));
        path17.SetResourceReference(Shape.FillProperty, SystemColors.MenuTextBrushKey);
        path17.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text281]!);
        repeatButton11.AppendChild(path17);
        grid3.AppendChild(repeatButton11);
    }

    /// <summary>Creates top level resource 100 of the dictionary (line 4221 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create241()
    {
        var classicBorderDecorator2 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextClassicBorder);
        classicBorderDecorator2.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.None);
        classicBorderDecorator2.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator2.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        classicBorderDecorator2.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel), TextContentPanel);
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter4.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        dockPanel3.AppendChild(contentPresenter4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextGlyphPanel);
        path5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        path5.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path5.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path5.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text287]!);
        dockPanel3.AppendChild(path5);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter6.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter6.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        dockPanel3.AppendChild(contentPresenter6);
        classicBorderDecorator2.AppendChild(dockPanel3);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = classicBorderDecorator2 };
        var trigger7 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger7.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger7);
        Create242(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 101 of the dictionary (line 4284 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create243()
    {
        var classicBorderDecorator2 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextClassicBorder);
        classicBorderDecorator2.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.None);
        classicBorderDecorator2.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator2.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        classicBorderDecorator2.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        contentPresenter4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter4.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        dockPanel3.AppendChild(contentPresenter4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextGlyphPanel);
        path5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        path5.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path5.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path5.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text287]!);
        dockPanel3.AppendChild(path5);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter6.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter6.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        dockPanel3.AppendChild(contentPresenter6);
        var popup7 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup7.SetValue(Popup.AllowsTransparencyProperty, true);
        popup7.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup7.SetValue(Popup.HorizontalOffsetProperty, DoubleMinus2);
        Create244(popup7);
        dockPanel3.AppendChild(popup7);
        classicBorderDecorator2.AppendChild(dockPanel3);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = classicBorderDecorator2 };
        Create246(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Creates top level resource 102 of the dictionary (line 4411 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create248()
    {
        var border2 = new FrameworkElementFactory(typeof(Border), TextBd);
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.MinWidthProperty, Double17);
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
        var contentPresenter8 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        contentPresenter8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter8.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        grid3.AppendChild(contentPresenter8);
        var path9 = new FrameworkElementFactory(typeof(ShapePath), TextGlyphPanel);
        path9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        path9.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        Create249(path9);
        grid3.AppendChild(path9);
        Create250(grid3);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border2 };
        Create251(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4432 of the XAML).</summary>
    /// <param name="path9">The object to add to.</param>
    private void Create249(FrameworkElementFactory path9)
    {
        path9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path9.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text287]!);
    }

    /// <summary>Creates top level resource 103 of the dictionary (line 4482 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create252()
    {
        var border2 = new FrameworkElementFactory(typeof(Border), TextBd);
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.MinWidthProperty, Double17);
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
        var contentPresenter8 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        contentPresenter8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter8.SetValue(ContentPresenter.ContentSourceProperty, TextIcon);
        grid3.AppendChild(contentPresenter8);
        var path9 = new FrameworkElementFactory(typeof(ShapePath), TextGlyphPanel);
        path9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        path9.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        Create249(path9);
        grid3.AppendChild(path9);
        Create254(grid3);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border2 };
        Create256(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4510 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create254(FrameworkElementFactory grid3)
    {
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter10.SetValue(Grid.ColumnProperty, 1);
        contentPresenter10.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter10.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        grid3.AppendChild(contentPresenter10);
        var path11 = new FrameworkElementFactory(typeof(ShapePath), "ArrowPanel");
        path11.SetValue(Grid.ColumnProperty, Int3);
        path11.SetValue(DockPanel.DockProperty, Dock.Right);
        path11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4060));
        path11.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path11.SetValue(ShapePath.DataProperty, (Geometry)_resources[Text285]!);
        grid3.AppendChild(path11);
        var popup12 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup12.SetValue(Popup.AllowsTransparencyProperty, true);
        popup12.SetValue(Popup.PlacementProperty, PlacementMode.Right);
        popup12.SetValue(Popup.VerticalOffsetProperty, DoubleMinus2);
        popup12.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup12.SetValue(UIElement.FocusableProperty, false);
        popup12.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        var systemDropShadowChrome13 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome13.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent2));
        var classicBorderDecorator14 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextSubMenuBorder);
        classicBorderDecorator14.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.AltRaised);
        classicBorderDecorator14.SetResourceReference(ClassicBorderDecorator.BackgroundProperty, SystemColors.ControlBrushKey);
        classicBorderDecorator14.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        classicBorderDecorator14.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2));
        Create255(classicBorderDecorator14);
        systemDropShadowChrome13.AppendChild(classicBorderDecorator14);
        popup12.AppendChild(systemDropShadowChrome13);
        grid3.AppendChild(popup12);
    }

    /// <summary>Creates top level resource 116 of the dictionary (line 4799 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create271()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(HeaderedItemsControl.HeaderProperty, new Binding { Path = new(Text03, JournalEntry.NameProperty) }));
        style1.Setters.Add(new Setter(MenuItem.CommandProperty, NavigationCommands.NavigateJournal));
        style1.Setters.Add(
            new Setter(
                MenuItem.CommandTargetProperty,
                new Binding { Path = new("TemplatedParent"), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Menu) } }));
        style1.Setters.Add(new Setter(MenuItem.CommandParameterProperty, new Binding { RelativeSource = RelativeSource.Self }));
        style1.Setters.Add(
            new Setter(
                JournalEntryUnifiedViewConverter.JournalEntryPositionProperty,
                new Binding { Path = new(Text03, JournalEntryUnifiedViewConverter.JournalEntryPositionProperty) }));
        var grid3 = new FrameworkElementFactory(typeof(Grid), TextPanel);
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var path4 = new FrameworkElementFactory(typeof(ShapePath), TextGlyph);
        path4.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        path4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("7,5"));
        path4.SetValue(FrameworkElement.WidthProperty, Double10);
        path4.SetValue(FrameworkElement.HeightProperty, Double10);
        path4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        path4.SetValue(Shape.StrokeStartLineCapProperty, PenLineCap.Triangle);
        path4.SetValue(Shape.StrokeEndLineCapProperty, PenLineCap.Triangle);
        path4.SetValue(Shape.StrokeThicknessProperty, Double2);
        path4.SetValue(Shape.StrokeProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        grid3.AppendChild(path4);
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        Create272(contentPresenter5);
        grid3.AppendChild(contentPresenter5);
        var controlTemplate2 = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid3 };
        Create273(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4835 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create273(ControlTemplate controlTemplate2)
    {
        var trigger6 = new Trigger { Property = JournalEntryUnifiedViewConverter.JournalEntryPositionProperty, Value = JournalEntryPosition.Current };
        trigger6.Setters.Add(new Setter(Panel.BackgroundProperty, (Brush)_resources[Text366]!, TextPanel));
        trigger6.Setters.Add(new Setter(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0,5 L 2.5,8 L 7,3"), TextGlyph));
        trigger6.Setters.Add(new Setter(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight, TextGlyph));
        trigger6.Setters.Add(new Setter(Shape.StrokeLineJoinProperty, PenLineJoin.Miter, TextGlyph));
        controlTemplate2.Triggers.Add(trigger6);
        var trigger7 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger7.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        trigger7.Setters.Add(new Setter(Panel.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), TextPanel));
        controlTemplate2.Triggers.Add(trigger7);
        var multiTrigger8 = new MultiTrigger();
        multiTrigger8.Conditions.Add(new Condition { Property = MenuItem.IsHighlightedProperty, Value = true });
        multiTrigger8.Conditions.Add(new Condition { Property = JournalEntryUnifiedViewConverter.JournalEntryPositionProperty, Value = JournalEntryPosition.Forward });
        multiTrigger8.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite2), TextGlyph));
        multiTrigger8.Setters.Add(new Setter(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1,5 L 7,5 M 5,1 L 9,5 L 5,9"), TextGlyph));
        controlTemplate2.Triggers.Add(multiTrigger8);
        var multiTrigger9 = new MultiTrigger();
        multiTrigger9.Conditions.Add(new Condition { Property = MenuItem.IsHighlightedProperty, Value = true });
        multiTrigger9.Conditions.Add(new Condition { Property = JournalEntryUnifiedViewConverter.JournalEntryPositionProperty, Value = JournalEntryPosition.Back });
        multiTrigger9.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite2), TextGlyph));
        multiTrigger9.Setters.Add(new Setter(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 9,5 L 3,5 M 5,1 L 1,5 L 5,9"), TextGlyph));
        controlTemplate2.Triggers.Add(multiTrigger9);
    }

    /// <summary>Creates top level resource 117 of the dictionary (line 4893 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create274()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var popup4 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup4.SetValue(Popup.AllowsTransparencyProperty, true);
        popup4.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup4.SetValue(Popup.VerticalOffsetProperty, Double2);
        popup4.SetBinding(Popup.IsOpenProperty, new Binding { Path = new(Text03, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent });
        popup4.SetValue(UIElement.FocusableProperty, false);
        popup4.SetResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        var systemDropShadowChrome5 = new FrameworkElementFactory(typeof(SystemDropShadowChrome), TextShdw);
        systemDropShadowChrome5.SetValue(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(TextTransparent2));
        var border6 = new FrameworkElementFactory(typeof(Border), TextSubMenuBorder);
        border6.SetResourceReference(Border.BackgroundProperty, SystemColors.MenuBrushKey);
        border6.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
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
        Create275(rectangle10);
        canvas9.AppendChild(rectangle10);
        grid8.AppendChild(canvas9);
        Create276(grid8);
        scrollViewer7.AppendChild(grid8);
        border6.AppendChild(scrollViewer7);
        systemDropShadowChrome5.AppendChild(border6);
        popup4.AppendChild(systemDropShadowChrome5);
        grid3.AppendChild(popup4);
        Create277(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid3 };
        Create279(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4938 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create277(FrameworkElementFactory grid3)
    {
        var grid11 = new FrameworkElementFactory(typeof(Grid), TextPanel);
        grid11.SetValue(FrameworkElement.WidthProperty, Double26);
        grid11.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        grid11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        var border12 = new FrameworkElementFactory(typeof(Border), "HighlightBorder");
        border12.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border12.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        border12.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1111));
        border12.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextB0B5BACE));
        border12.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text2));
        var gradientStop14 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#20DDDDDD"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop14);
        var gradientStop15 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#80FFFFFF"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop15);
        var linearGradientBrush13 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush13.GradientStops.Add(gradientStop14);
        linearGradientBrush13.GradientStops.Add(gradientStop15);
        ThemeBuildSupport.Freeze(linearGradientBrush13);
        border12.SetValue(Border.BackgroundProperty, linearGradientBrush13);
        var border16 = new FrameworkElementFactory(typeof(Border));
        border16.SetValue(Border.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextA0FFFFFF));
        border16.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("1.5"));
        border16.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        border12.AppendChild(border16);
        grid11.AppendChild(border12);
        var path17 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path17.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        path17.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        Create278(path17);
        grid11.AppendChild(path17);
        grid3.AppendChild(grid11);
    }

    /// <summary>Adds more to an object of an earlier method (line 4961 of the XAML).</summary>
    /// <param name="path17">The object to add to.</param>
    private void Create278(FrameworkElementFactory path17)
    {
        path17.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path17.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        path17.SetValue(Shape.FillProperty, (Brush)_resources[Text359]!);
        path17.SetValue(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextWhite2));
        path17.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path17.SetValue(Shape.StrokeLineJoinProperty, PenLineJoin.Round);
        path17.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0 0 L 4.5 5 L 9 0 Z"));
    }

    /// <summary>Creates top level resource 119 of the dictionary (line 5038 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create281()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(ButtonBase.CommandProperty, NavigationCommands.BrowseBack));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(FrameworkElement.WidthProperty, Double24);
        grid3.SetValue(FrameworkElement.HeightProperty, Double24);
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        var ellipse4 = new FrameworkElementFactory(typeof(Ellipse), TextCircle);
        ellipse4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        ellipse4.SetValue(Shape.FillProperty, (Brush)_resources[Text319]!);
        ellipse4.SetValue(Shape.StrokeProperty, (Brush)_resources[Text348]!);
        grid3.AppendChild(ellipse4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path5.SetValue(Shape.StrokeThicknessProperty, Double0_75);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM037769L5741420A151501010261));
        path5.SetValue(Shape.StrokeProperty, (Brush)_resources[Text353]!);
        path5.SetValue(Shape.FillProperty, (Brush)_resources[Text356]!);
        grid3.AppendChild(path5);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = grid3 };
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text344]!, TextCircle));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#B5BACE"), TextCircle));
        trigger6.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextB0B5BACE), TextArrow));
        trigger6.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#D0FFFFFF"), TextArrow));
        controlTemplate2.Triggers.Add(trigger6);
        Create282(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5085 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create282(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger7.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text329]!, TextCircle));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger8.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text336]!, TextCircle));
        controlTemplate2.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 120 of the dictionary (line 5106 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create283()
    {
        var style1 = new Style(typeof(Button));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(ButtonBase.CommandProperty, NavigationCommands.BrowseForward));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(FrameworkElement.WidthProperty, Double24);
        grid3.SetValue(FrameworkElement.HeightProperty, Double24);
        grid3.SetValue(Panel.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        var ellipse4 = new FrameworkElementFactory(typeof(Ellipse), TextCircle);
        ellipse4.SetValue(Grid.ColumnProperty, 0);
        ellipse4.SetValue(Shape.StrokeThicknessProperty, 1.0);
        ellipse4.SetValue(Shape.FillProperty, (Brush)_resources[Text319]!);
        ellipse4.SetValue(Shape.StrokeProperty, (Brush)_resources[Text348]!);
        grid3.AppendChild(ellipse4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextArrow);
        path5.SetValue(Grid.ColumnProperty, 0);
        path5.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path5.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path5.SetValue(Shape.StrokeThicknessProperty, Double0_75);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM037769L5741420A151501010261));
        path5.SetValue(Shape.StrokeProperty, (Brush)_resources[Text353]!);
        path5.SetValue(Shape.FillProperty, (Brush)_resources[Text356]!);
        path5.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf("0.5,0"));
        var scaleTransform6 = new ScaleTransform { ScaleX = -1.0 };
        ThemeBuildSupport.Freeze(scaleTransform6);
        path5.SetValue(UIElement.RenderTransformProperty, scaleTransform6);
        grid3.AppendChild(path5);
        var controlTemplate2 = new ControlTemplate(typeof(Button)) { VisualTree = grid3 };
        Create284(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5146 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create284(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger7.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text344]!, TextCircle));
        trigger7.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf("#B5BACE"), TextCircle));
        trigger7.Setters.Add(new Setter(Shape.StrokeProperty, ThemeBuildSupport.BrushOf(TextB0B5BACE), TextArrow));
        trigger7.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#D0FFFFFF"), TextArrow));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger8.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text329]!, TextCircle));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger9.Setters.Add(new Setter(Shape.FillProperty, (Brush)_resources[Text336]!, TextCircle));
        controlTemplate2.Triggers.Add(trigger9);
    }

    /// <summary>Creates top level resource 121 of the dictionary (line 5181 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create285()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var grid4 = new FrameworkElementFactory(typeof(Grid), "NavChrome");
        grid4.SetValue(Panel.BackgroundProperty, (Brush)_resources[Text362]!);
        grid4.SetValue(DockPanel.DockProperty, Dock.Top);
        grid4.SetValue(FrameworkElement.HeightProperty, Double30);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("29"));
        grid4.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("26"));
        grid4.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("17"));
        grid4.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid4.AppendChild(columnDefinition8);
        var menu9 = new FrameworkElementFactory(typeof(Menu), TextNavMenu);
        menu9.SetValue(Grid.ColumnSpanProperty, Int3);
        menu9.SetValue(FrameworkElement.HeightProperty, Double23);
        menu9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("1,0,0,1"));
        menu9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        menu9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text384]!);
        var menuItem10 = new FrameworkElementFactory(typeof(MenuItem));
        Create286(menuItem10);
        menu9.AppendChild(menuItem10);
        grid4.AppendChild(menu9);
        Create287(grid4);
        dockPanel3.AppendChild(grid4);
        Create289(dockPanel3);
        border2.AppendChild(dockPanel3);
        var controlTemplate1 = new ControlTemplate(typeof(NavigationWindow)) { VisualTree = border2 };
        Create290(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5206 of the XAML).</summary>
    /// <param name="menuItem10">The object to add to.</param>
    private void Create286(FrameworkElementFactory menuItem10)
    {
        menuItem10.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("0,2,5,0"));
        menuItem10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text376]!);
        menuItem10.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text367]!);
        menuItem10.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text03, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        var binding12 = new Binding { Path = new(Text03, NavigationWindow.BackStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding13 = new Binding { Path = new(Text03, NavigationWindow.ForwardStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding11 = new MultiBinding { Converter = (IMultiValueConverter)_resources[Text318]! };
        multiBinding11.Bindings.Add(binding12);
        multiBinding11.Bindings.Add(binding13);
        menuItem10.SetBinding(ItemsControl.ItemsSourceProperty, multiBinding11);
    }

    /// <summary>Adds more to an object of an earlier method (line 5223 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create287(FrameworkElementFactory grid4)
    {
        var path11 = new FrameworkElementFactory(typeof(ShapePath));
        path11.SetValue(Grid.ColumnProperty, 0);
        path11.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        path11.SetValue(UIElement.IsHitTestVisibleProperty, false);
        path11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2000));
        path11.SetValue(Grid.ColumnSpanProperty, Int3);
        path11.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path11.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        path11.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path11.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf(TextM22576721035Q271937314242103));
        var gradientStop13 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#A0C2CCE7"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop13);
        var gradientStop14 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#60FFFFFF"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop14);
        var linearGradientBrush12 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush12.GradientStops.Add(gradientStop13);
        linearGradientBrush12.GradientStops.Add(gradientStop14);
        ThemeBuildSupport.Freeze(linearGradientBrush12);
        path11.SetValue(Shape.FillProperty, linearGradientBrush12);
        var gradientStop16 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFB7C2E3"), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop16);
        var gradientStop17 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextA0FFFFFF), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop17);
        var linearGradientBrush15 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush15.GradientStops.Add(gradientStop16);
        linearGradientBrush15.GradientStops.Add(gradientStop17);
        ThemeBuildSupport.Freeze(linearGradientBrush15);
        path11.SetValue(Shape.StrokeProperty, linearGradientBrush15);
        grid4.AppendChild(path11);
        Create288(grid4);
    }

    /// <summary>Adds more to an object of an earlier method (line 5257 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create288(FrameworkElementFactory grid4)
    {
        var button18 = new FrameworkElementFactory(typeof(Button));
        button18.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text385]!);
        button18.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,0,2,0"));
        button18.SetValue(Grid.ColumnProperty, 0);
        grid4.AppendChild(button18);
        var button19 = new FrameworkElementFactory(typeof(Button));
        button19.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text390]!);
        button19.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2000));
        button19.SetValue(Grid.ColumnProperty, 1);
        grid4.AppendChild(button19);
    }

    /// <summary>Creates top level resource 122 of the dictionary (line 5316 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create291()
    {
        var style1 = new Style(typeof(NavigationWindow));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text391]!));
        return style1;
    }

    /// <summary>Creates top level resource 131 of the dictionary (line 5607 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create302()
    {
        var style1 = new Style(typeof(ScrollBar));
        style1.Setters.Add(new Setter(Stylus.IsPressAndHoldEnabledProperty, false));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlLightBrushKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text02)));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarWidthKey)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarWidthKey)));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetResourceReference(RowDefinition.MaxHeightProperty, SystemParameters.VerticalScrollBarButtonHeightKey);
        grid3.AppendChild(rowDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf("0.00001*"));
        grid3.AppendChild(rowDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetResourceReference(RowDefinition.MaxHeightProperty, SystemParameters.VerticalScrollBarButtonHeightKey);
        grid3.AppendChild(rowDefinition6);
        var viewbox7 = new FrameworkElementFactory(typeof(Viewbox));
        viewbox7.SetValue(Viewbox.StretchProperty, Stretch.Fill);
        var repeatButton8 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton8.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text414]!);
        repeatButton8.SetResourceReference(FrameworkElement.HeightProperty, SystemParameters.VerticalScrollBarButtonHeightKey);
        repeatButton8.SetResourceReference(FrameworkElement.MinWidthProperty, SystemParameters.VerticalScrollBarWidthKey);
        repeatButton8.SetValue(ButtonBase.CommandProperty, ScrollBar.LineUpCommand);
        repeatButton8.SetValue(ContentControl.ContentProperty, "M 0 4 L 7 4 L 3.5 0 Z");
        viewbox7.AppendChild(repeatButton8);
        grid3.AppendChild(viewbox7);
        Create303(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollBar)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create304(style1);
        return style1;
    }
}
