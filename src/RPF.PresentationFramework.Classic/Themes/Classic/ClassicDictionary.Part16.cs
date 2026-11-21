// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Classic/Themes/Classic.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 16 of the theme dictionary themes/classic: instance methods that create its resources.</summary>
internal sealed partial class ClassicDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 8876 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create456(FrameworkElementFactory grid3)
    {
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition7);
        var rowDefinition8 = new FrameworkElementFactory(typeof(RowDefinition));
        grid3.AppendChild(rowDefinition8);
        var toggleButton9 = new FrameworkElementFactory(typeof(ToggleButton), TextExpander);
        toggleButton9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text589]!);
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

    /// <summary>Creates top level resource 196 of the dictionary (line 9025 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create461()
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
        trigger6.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text597]!));
        style1.Triggers.Add(trigger6);
        return style1;
    }

    /// <summary>Creates top level resource 201 of the dictionary (line 9113 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create466()
    {
        var style1 = new Style(typeof(CheckBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text598]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2000)));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text600]!));
        var bulletDecorator3 = new FrameworkElementFactory(typeof(BulletDecorator));
        bulletDecorator3.SetValue(BulletDecorator.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        bulletDecorator3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var classicBorderDecorator4 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextCheckMark);
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Sunken);
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var path5 = new FrameworkElementFactory(typeof(ShapePath), TextCheckMarkPath);
        path5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1111));
        path5.SetValue(FrameworkElement.WidthProperty, Double7);
        path5.SetValue(FrameworkElement.HeightProperty, Double7);
        path5.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        path5.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0 2.0 L 0 4.8 L 2.5 7.4 L 7.1 2.8 L 7.1 0 L 2.5 4.6 Z"));
        classicBorderDecorator4.AppendChild(path5);
        bulletDecorator3.AppendChild(classicBorderDecorator4);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter6.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        Create467(contentPresenter6);
        bulletDecorator3.AppendChild(contentPresenter6);
        var controlTemplate2 = new ControlTemplate(typeof(CheckBox)) { VisualTree = bulletDecorator3 };
        Create468(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 9157 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create468(ControlTemplate controlTemplate2)
    {
        var trigger7 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = false };
        trigger7.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Hidden, TextCheckMarkPath));
        controlTemplate2.Triggers.Add(trigger7);
        var trigger8 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = null };
        trigger8.Setters.Add(new Setter(ClassicBorderDecorator.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey), TextCheckMark));
        trigger8.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), TextCheckMarkPath));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger9.Setters.Add(new Setter(ClassicBorderDecorator.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextCheckMark));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger10.Setters.Add(new Setter(ClassicBorderDecorator.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextCheckMark));
        trigger10.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TextCheckMarkPath));
        trigger10.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger10);
        var multiDataTrigger11 = new MultiDataTrigger();
        multiDataTrigger11.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger11.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger11.Setters.Add(
            new Setter(
                Control.ForegroundProperty,
                new Binding { Path = new(Control.ForegroundProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Control) } }));
        controlTemplate2.Triggers.Add(multiDataTrigger11);
        var multiDataTrigger12 = new MultiDataTrigger();
        multiDataTrigger12.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger12.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger12.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrush)));
        controlTemplate2.Triggers.Add(multiDataTrigger12);
        Create469(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 9209 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create469(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger13 = new MultiDataTrigger();
        multiDataTrigger13.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger13.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ContentControl.HasContentProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger13.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text601]!));
        controlTemplate2.Triggers.Add(multiDataTrigger13);
        var multiDataTrigger14 = new MultiDataTrigger();
        multiDataTrigger14.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger14.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ContentControl.HasContentProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger14.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text603]!));
        controlTemplate2.Triggers.Add(multiDataTrigger14);
        var multiDataTrigger15 = new MultiDataTrigger();
        multiDataTrigger15.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger15.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger15.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ContentControl.HasContentProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger15.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text252]!));
        controlTemplate2.Triggers.Add(multiDataTrigger15);
        var multiDataTrigger16 = new MultiDataTrigger();
        multiDataTrigger16.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger16.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger16.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ContentControl.HasContentProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger16.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text254]!));
        controlTemplate2.Triggers.Add(multiDataTrigger16);
    }

    /// <summary>Creates top level resource 202 of the dictionary (line 9253 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create470()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(Panel.BackgroundProperty, (Brush)_resources[Text362]!);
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
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text9));
        grid4.AppendChild(columnDefinition8);
        var menu9 = new FrameworkElementFactory(typeof(Menu), TextNavMenu);
        menu9.SetValue(Grid.ColumnSpanProperty, Int3);
        menu9.SetValue(FrameworkElement.HeightProperty, Double16);
        menu9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1000));
        menu9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        menu9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text384]!);
        Create471(menu9);
        grid4.AppendChild(menu9);
        Create472(grid4);
        dockPanel3.AppendChild(grid4);
        Create475(dockPanel3);
        border2.AppendChild(dockPanel3);
        var controlTemplate1 = new ControlTemplate(typeof(Frame)) { VisualTree = border2 };
        Create476(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 9278 of the XAML).</summary>
    /// <param name="menu9">The object to add to.</param>
    private void Create471(FrameworkElementFactory menu9)
    {
        var menuItem10 = new FrameworkElementFactory(typeof(MenuItem));
        menuItem10.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("0,2,4,0"));
        menuItem10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text376]!);
        menuItem10.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[Text367]!);
        menuItem10.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text03, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        var binding12 = new Binding { Path = new(Frame.BackStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding13 = new Binding { Path = new(Frame.ForwardStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding11 = new MultiBinding { Converter = (IMultiValueConverter)_resources[Text318]! };
        multiBinding11.Bindings.Add(binding12);
        multiBinding11.Bindings.Add(binding13);
        menuItem10.SetBinding(ItemsControl.ItemsSourceProperty, multiBinding11);
        menu9.AppendChild(menuItem10);
    }

    /// <summary>Adds more to an object of an earlier method (line 9295 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create472(FrameworkElementFactory grid4)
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
        var linearGradientBrush11 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush11.GradientStops.Add(gradientStop12);
        linearGradientBrush11.GradientStops.Add(gradientStop13);
        ThemeBuildSupport.Freeze(linearGradientBrush11);
        path10.SetValue(Shape.FillProperty, linearGradientBrush11);
        var gradientStop15 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#FFB7C2E3"), Offset = Double0_2 };
        ThemeBuildSupport.Freeze(gradientStop15);
        var gradientStop16 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextA0FFFFFF), Offset = Double0_9 };
        ThemeBuildSupport.Freeze(gradientStop16);
        var linearGradientBrush14 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush14.GradientStops.Add(gradientStop15);
        linearGradientBrush14.GradientStops.Add(gradientStop16);
        ThemeBuildSupport.Freeze(linearGradientBrush14);
        path10.SetValue(Shape.StrokeProperty, linearGradientBrush14);
        Create473(path10);
        grid4.AppendChild(path10);
        Create474(grid4);
    }

    /// <summary>Adds more to an object of an earlier method (line 9332 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create474(FrameworkElementFactory grid4)
    {
        var button17 = new FrameworkElementFactory(typeof(Button));
        button17.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text385]!);
        button17.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("3,0,1,0"));
        button17.SetValue(Grid.ColumnProperty, 0);
        var scaleTransform18 = new ScaleTransform { ScaleX = Double0_667, ScaleY = Double0_667 };
        ThemeBuildSupport.Freeze(scaleTransform18);
        button17.SetValue(FrameworkElement.LayoutTransformProperty, scaleTransform18);
        grid4.AppendChild(button17);
        var button19 = new FrameworkElementFactory(typeof(Button));
        button19.SetValue(FrameworkElement.StyleProperty, (Style)_resources[Text390]!);
        button19.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text1000));
        button19.SetValue(Grid.ColumnProperty, 1);
        var scaleTransform20 = new ScaleTransform { ScaleX = Double0_667, ScaleY = Double0_667 };
        ThemeBuildSupport.Freeze(scaleTransform20);
        button19.SetValue(FrameworkElement.LayoutTransformProperty, scaleTransform20);
        grid4.AppendChild(button19);
    }

    /// <summary>Creates top level resource 203 of the dictionary (line 9367 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create477()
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
        trigger5.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text607]!));
        style1.Triggers.Add(trigger5);
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = Frame.JournalOwnershipProperty, Value = JournalOwnership.OwnsJournal });
        multiTrigger6.Conditions.Add(new Condition { Property = Frame.NavigationUIVisibilityProperty, Value = NavigationUIVisibility.Automatic });
        multiTrigger6.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[Text607]!));
        style1.Triggers.Add(multiTrigger6);
        return style1;
    }

    /// <summary>Creates top level resource 204 of the dictionary (line 9403 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create478()
    {
        var style1 = new Style(typeof(RadioButton));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text598]!));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text2000)));
        var bulletDecorator3 = new FrameworkElementFactory(typeof(BulletDecorator));
        bulletDecorator3.SetValue(BulletDecorator.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        var classicBorderDecorator4 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextBorder);
        classicBorderDecorator4.SetValue(FrameworkElement.WidthProperty, Double13);
        classicBorderDecorator4.SetValue(FrameworkElement.HeightProperty, Double13);
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.RadioButton);
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator4.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf("4,4,5,5"));
        var ellipse5 = new FrameworkElementFactory(typeof(Ellipse), TextDot);
        ellipse5.SetValue(UIElement.VisibilityProperty, Visibility.Hidden);
        ellipse5.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        ellipse5.SetValue(FrameworkElement.WidthProperty, Double4);
        ellipse5.SetValue(FrameworkElement.HeightProperty, Double4);
        classicBorderDecorator4.AppendChild(ellipse5);
        bulletDecorator3.AppendChild(classicBorderDecorator4);
        var contentPresenter6 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter6.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter6.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter6.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter6.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        bulletDecorator3.AppendChild(contentPresenter6);
        var controlTemplate2 = new ControlTemplate(typeof(RadioButton)) { VisualTree = bulletDecorator3 };
        var trigger7 = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        Create479(trigger7);
        controlTemplate2.Triggers.Add(trigger7);
        Create480(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 9444 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create480(ControlTemplate controlTemplate2)
    {
        var trigger8 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger8.Setters.Add(new Setter(ClassicBorderDecorator.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBorder));
        controlTemplate2.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger9.Setters.Add(new Setter(ClassicBorderDecorator.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), TextBorder));
        trigger9.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TextDot));
        trigger9.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate2.Triggers.Add(trigger9);
        var multiDataTrigger10 = new MultiDataTrigger();
        multiDataTrigger10.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger10.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger10.Setters.Add(
            new Setter(
                Control.ForegroundProperty,
                new Binding { Path = new(Control.ForegroundProperty), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Control) } }));
        controlTemplate2.Triggers.Add(multiDataTrigger10);
        var multiDataTrigger11 = new MultiDataTrigger();
        multiDataTrigger11.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger11.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger11.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrush)));
        controlTemplate2.Triggers.Add(multiDataTrigger11);
        var multiDataTrigger12 = new MultiDataTrigger();
        multiDataTrigger12.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger12.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ContentControl.HasContentProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger12.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text601]!));
        controlTemplate2.Triggers.Add(multiDataTrigger12);
        var multiDataTrigger13 = new MultiDataTrigger();
        multiDataTrigger13.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger13.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ContentControl.HasContentProperty), RelativeSource = RelativeSource.Self }, Value = false });
        Create481(multiDataTrigger13);
        controlTemplate2.Triggers.Add(multiDataTrigger13);
        Create482(controlTemplate2);
    }

    /// <summary>Adds more to an object of an earlier method (line 9496 of the XAML).</summary>
    /// <param name="multiDataTrigger13">The object to add to.</param>
    private void Create481(MultiDataTrigger multiDataTrigger13)
    {
        multiDataTrigger13.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text603]!));
    }

    /// <summary>Adds more to an object of an earlier method (line 9498 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create482(ControlTemplate controlTemplate2)
    {
        var multiDataTrigger14 = new MultiDataTrigger();
        multiDataTrigger14.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger14.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text252]!));
        controlTemplate2.Triggers.Add(multiDataTrigger14);
        var multiDataTrigger15 = new MultiDataTrigger();
        multiDataTrigger15.Conditions.Add(new Condition { Binding = ThemeBuildSupport.HighContrastBinding(), Value = true });
        multiDataTrigger15.Conditions.Add(new Condition { Binding = new Binding { Path = new(UIElement.IsEnabledProperty), RelativeSource = RelativeSource.Self }, Value = true });
        multiDataTrigger15.Conditions.Add(
            new Condition { Binding = new Binding { Path = new(ContentControl.HasContentProperty), RelativeSource = RelativeSource.Self }, Value = false });
        multiDataTrigger15.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, (Style)_resources[Text254]!));
        controlTemplate2.Triggers.Add(multiDataTrigger15);
    }

    /// <summary>Adds the top level resources 1 to 24 to the dictionary.</summary>
    private void Build483()
    {
        _resources.Add(Text0, Create1());
        _resources.Add(Text1, Create2());
        _resources.Add(Text3, Create3());
        _resources.Add(Text31, Create11());
        _resources.Add(Text33, Create19());
        _resources.Add(SystemParameters.NavigationChromeStyleKey, Create20());
        _resources.Add(Text35, Create21());
        _resources.Add(SystemParameters.NavigationChromeDownLevelStyleKey, Create24());
        _resources.Add(Text38, Create25());
        _resources.Add(Text41, Create26());
        _resources.Add(typeof(ToggleButton), Create28());
        _resources.Add(typeof(RepeatButton), Create29());
        _resources.Add(typeof(Button), Create30());
        _resources.Add(new ComponentResourceKey(typeof(Calendar), TextCalendarBackgroundBrush), Create31());
        _resources.Add(typeof(Calendar), Create32());
        _resources.Add(typeof(CalendarItem), Create33());
        _resources.Add(typeof(CalendarDayButton), Create53());
        _resources.Add(typeof(CalendarButton), Create63());
        _resources.Add(new DataTemplateKey(typeof(CollectionViewGroup)), Create70());
        _resources.Add(Text108, Create71());
        _resources.Add(Text110, Create72());
        _resources.Add(Text113, Create74());
        _resources.Add(Text114, Create75());
        _resources.Add(Text115, Create76());
    }

    /// <summary>Adds the top level resources 25 to 48 to the dictionary.</summary>
    private void Build484()
    {
        _resources.Add(Text118, Create79());
        _resources.Add(typeof(ComboBox), Create84());
        _resources.Add(Text131, Create91());
        _resources.Add(typeof(ComboBoxItem), Create92());
        _resources.Add(typeof(ContentControl), Create95());
        _resources.Add(typeof(ContextMenu), Create96());
        _resources.Add(typeof(FlowDocument), Create100());
        _resources.Add(typeof(TextBlock), Create101());
        _resources.Add(typeof(Bold), Create102());
        _resources.Add(typeof(Italic), Create103());
        _resources.Add(typeof(Underline), Create104());
        _resources.Add(typeof(Paragraph), Create105());
        _resources.Add(typeof(List), Create106());
        _resources.Add(typeof(Floater), Create107());
        _resources.Add(new DataTemplateKey(typeof(FlowDocument)), Create108());
        _resources.Add(new DataTemplateKey(typeof(FixedDocument)), Create109());
        _resources.Add(new DataTemplateKey(typeof(FixedDocumentSequence)), Create110());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), "DocumentViewerToolBarGradient"), Create111());
        _resources.Add(typeof(DocumentViewer), Create112());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), "DocumentGridPageContainerWithBorder"), Create116());
        _resources.Add(Text147, Create118());
        _resources.Add(Text149, Create119());
        _resources.Add(new ComponentResourceKey(typeof(DataGrid), TextDataGridSelectAllButtonStyle), Create120());
        _resources.Add(typeof(DataGrid), Create121());
    }

    /// <summary>Adds the top level resources 49 to 72 to the dictionary.</summary>
    private void Build485()
    {
        _resources.Add(typeof(DataGridColumnHeadersPresenter), Create131());
        _resources.Add(Text160, Create132());
        _resources.Add(Text161, Create133());
        _resources.Add(DataGridColumnHeader.ColumnFloatingHeaderStyleKey, Create134());
        _resources.Add(DataGridColumnHeader.ColumnHeaderDropSeparatorStyleKey, Create135());
        _resources.Add(typeof(DataGridRow), Create136());
        _resources.Add(typeof(DataGridCellsPresenter), Create139());
        _resources.Add(DataGrid.FocusBorderBrushKey, Create140());
        _resources.Add(Text168, Create141());
        _resources.Add(typeof(DataGridCell), Create142());
        _resources.Add(DataGridComboBoxColumn.TextBlockComboBoxStyleKey, Create144());
        _resources.Add(typeof(DataGridColumnHeader), Create145());
        _resources.Add(typeof(DataGridRowHeader), Create146());
        _resources.Add(typeof(DatePicker), Create149());
        _resources.Add(typeof(DatePickerTextBox), Create171());
        _resources.Add(Text238, Create178());
        _resources.Add(Text240, Create179());
        _resources.Add(Text246, Create182());
        _resources.Add(Text247, Create185());
        _resources.Add(Text249, Create188());
        _resources.Add(typeof(Expander), Create191());
        _resources.Add(SystemParameters.FocusVisualStyleKey, Create195());
        _resources.Add(Text252, Create196());
        _resources.Add(Text254, Create197());
    }

    /// <summary>Adds the top level resources 73 to 96 to the dictionary.</summary>
    private void Build486()
    {
        _resources.Add(Text255, Create198());
        _resources.Add(typeof(GridSplitter), Create199());
        _resources.Add(Text257, Create200());
        _resources.Add(typeof(GroupBox), Create201());
        _resources.Add(typeof(GroupItem), Create205());
        _resources.Add(typeof(HeaderedContentControl), Create206());
        _resources.Add(typeof(Hyperlink), Create207());
        _resources.Add(typeof(ItemsControl), Create208());
        _resources.Add(typeof(Label), Create209());
        _resources.Add(typeof(ListBox), Create210());
        _resources.Add(Text263, Create91());
        _resources.Add(typeof(ListBoxItem), Create213());
        _resources.Add(GridView.GridViewScrollViewerStyleKey, Create216());
        _resources.Add(Text272, Create221());
        _resources.Add(typeof(GridViewColumnHeader), Create222());
        _resources.Add(GridView.GridViewStyleKey, Create226());
        _resources.Add(GridView.GridViewItemContainerStyleKey, Create228());
        _resources.Add(typeof(Menu), Create229());
        _resources.Add(Text280, Create230());
        _resources.Add(Text281, Create231());
        _resources.Add(Text283, Create232());
        _resources.Add(Text285, Create233());
        _resources.Add(Text287, Create234());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), "SubmenuContent"), Create235());
    }

    /// <summary>Adds the top level resources 97 to 120 to the dictionary.</summary>
    private void Build487()
    {
        _resources.Add(Text295, Create236());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer), Create237());
        _resources.Add(MenuItem.SeparatorStyleKey, Create240());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextTopLevelItemTemplateKey), Create241());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextTopLevelHeaderTemplateKey), Create243());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextSubmenuItemTemplateKey), Create248());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextSubmenuHeaderTemplateKey), Create252());
        _resources.Add(typeof(MenuItem), Create257());
        _resources.Add(Text318, Create260());
        _resources.Add(Text319, Create261());
        _resources.Add(Text329, Create262());
        _resources.Add(Text336, Create263());
        _resources.Add(Text344, Create264());
        _resources.Add(Text348, Create265());
        _resources.Add(Text353, Create266());
        _resources.Add(Text356, Create267());
        _resources.Add(Text359, Create268());
        _resources.Add(Text362, Create269());
        _resources.Add(Text366, Create270());
        _resources.Add(Text367, Create271());
        _resources.Add(Text376, Create274());
        _resources.Add(Text384, Create280());
        _resources.Add(Text385, Create281());
        _resources.Add(Text390, Create283());
    }

    /// <summary>Adds the top level resources 121 to 144 to the dictionary.</summary>
    private void Build488()
    {
        _resources.Add(Text391, Create285());
        _resources.Add(typeof(NavigationWindow), Create291());
        _resources.Add(typeof(Page), Create292());
        _resources.Add(typeof(ProgressBar), Create293());
        _resources.Add(typeof(ResizeGrip), Create295());
        _resources.Add(Text413, Create296());
        _resources.Add(Text414, Create297());
        _resources.Add(Text415, Create299());
        _resources.Add(Text417, Create300());
        _resources.Add(Text418, Create301());
        _resources.Add(typeof(ScrollBar), Create302());
        _resources.Add(typeof(ScrollViewer), Create307());
        _resources.Add(typeof(Separator), Create308());
        _resources.Add(Text423, Create309());
        _resources.Add(Text424, Create310());
        _resources.Add(Text426, Create311());
        _resources.Add(Text433, Create315());
        _resources.Add(Text440, Create319());
        _resources.Add(Text441, Create320());
        _resources.Add(Text448, Create324());
        _resources.Add(typeof(Slider), Create327());
        _resources.Add(typeof(StatusBar), Create335());
        _resources.Add(StatusBar.SeparatorStyleKey, Create336());
        _resources.Add(typeof(StatusBarItem), Create337());
    }

    /// <summary>Adds the top level resources 145 to 168 to the dictionary.</summary>
    private void Build489()
    {
        _resources.Add(typeof(TabControl), Create338());
        _resources.Add(Text481, Create343());
        _resources.Add(typeof(TabItem), Create344());
        _resources.Add(Text486, Create348());
        _resources.Add(typeof(TextBoxBase), Create349());
        _resources.Add(typeof(PasswordBox), Create353());
        _resources.Add(typeof(TextBox), Create356());
        _resources.Add(typeof(RichTextBox), Create357());
        _resources.Add(typeof(Thumb), Create360());
        _resources.Add(Text489, Create361());
        _resources.Add(Text491, Create362());
        _resources.Add(Text493, Create363());
        _resources.Add(Text495, Create364());
        _resources.Add(Text497, Create365());
        _resources.Add(Text499, Create366());
        _resources.Add(Text501, Create367());
        _resources.Add(Text503, Create361());
        _resources.Add(Text504, Create366());
        _resources.Add(Text505, Create370());
        _resources.Add(Text507, Create371());
        _resources.Add(Text509, Create367());
        _resources.Add(Text510, Create373());
        _resources.Add(Text513, Create374());
        _resources.Add(Text516, Create375());
    }

    /// <summary>Adds the top level resources 169 to 192 to the dictionary.</summary>
    private void Build490()
    {
        _resources.Add(Text521, Create376());
        _resources.Add(Text522, Create377());
        _resources.Add(Text524, Create378());
        _resources.Add(Text528, Create379());
        _resources.Add(Text529, Create380());
        _resources.Add(Text531, Create381());
        _resources.Add(ToolBar.SeparatorStyleKey, Create382());
        _resources.Add(ToolBar.ButtonStyleKey, Create383());
        _resources.Add(ToolBar.ToggleButtonStyleKey, Create386());
        _resources.Add(ToolBar.CheckBoxStyleKey, Create389());
        _resources.Add(ToolBar.RadioButtonStyleKey, Create390());
        _resources.Add(Text534, Create391());
        _resources.Add(ToolBar.ComboBoxStyleKey, Create393());
        _resources.Add(ToolBar.TextBoxStyleKey, Create402());
        _resources.Add(ToolBar.MenuStyleKey, Create404());
        _resources.Add(Text549, Create430());
        _resources.Add(Text552, Create432());
        _resources.Add(Text559, Create436());
        _resources.Add(typeof(ToolBar), Create440());
        _resources.Add(typeof(ToolBarTray), Create446());
        _resources.Add(typeof(ToolTip), Create447());
        _resources.Add(typeof(TreeView), Create449());
        _resources.Add(Text589, Create452());
        _resources.Add(Text593, Create453());
    }

    /// <summary>Adds the top level resources 193 to 204 to the dictionary.</summary>
    private void Build491()
    {
        _resources.Add(typeof(TreeViewItem), Create454());
        _resources.Add(typeof(UserControl), Create459());
        _resources.Add(Text597, Create460());
        _resources.Add(typeof(Window), Create461());
        _resources.Add(Text598, Create462());
        _resources.Add(Text600, Create463());
        _resources.Add(Text601, Create464());
        _resources.Add(Text603, Create463());
        _resources.Add(typeof(CheckBox), Create466());
        _resources.Add(Text607, Create470());
        _resources.Add(typeof(Frame), Create477());
        _resources.Add(typeof(RadioButton), Create478());
    }
}
