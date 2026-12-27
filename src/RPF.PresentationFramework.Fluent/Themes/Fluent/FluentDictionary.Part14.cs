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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>Part 14 of the theme dictionary themes/fluent: instance methods that create its resources.</summary>
internal sealed partial class FluentDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 2306 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create211(ControlTemplate controlTemplate2)
    {
        var trigger38 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Right };
        trigger38.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Right, TextContentPresenterGrid));
        trigger38.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Left, TextToggleButtonBorder));
        trigger38.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.DefaultExpanderToggleButtonRightStyle]!, TextHeaderSite));
        trigger38.Setters.Add(new Setter(UIElement.RenderTransformProperty, new DynamicResourceExtension("WidthAnimationNegative"), TextContentPresenterBorder));
        controlTemplate2.Triggers.Add(trigger38);
        var trigger39 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Up };
        trigger39.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top, TextContentPresenterGrid));
        trigger39.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Bottom, TextToggleButtonBorder));
        trigger39.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.DefaultExpanderToggleButtonUpStyle]!, TextHeaderSite));
        trigger39.Setters.Add(new Setter(UIElement.RenderTransformProperty, new DynamicResourceExtension("HeightAnimationPositive"), TextContentPresenterBorder));
        controlTemplate2.Triggers.Add(trigger39);
        var trigger40 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Down };
        trigger40.Setters.Add(new Setter(UIElement.RenderTransformProperty, new DynamicResourceExtension("HeightAnimationNegative"), TextContentPresenterBorder));
        controlTemplate2.Triggers.Add(trigger40);
        var trigger41 = new Trigger { Property = Expander.ExpandDirectionProperty, Value = ExpandDirection.Left };
        trigger41.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Left, TextContentPresenterGrid));
        trigger41.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Right, TextToggleButtonBorder));
        trigger41.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.DefaultExpanderToggleButtonLeftStyle]!, TextHeaderSite));
        trigger41.Setters.Add(new Setter(UIElement.RenderTransformProperty, new DynamicResourceExtension("WidthAnimationPositive"), TextContentPresenterBorder));
        controlTemplate2.Triggers.Add(trigger41);
        var trigger42 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger42.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("ExpanderHeaderDisabledForeground"), TextContentPresenter));
        trigger42.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("ExpanderHeaderDisabledForeground"), TextHeaderSite));
        trigger42.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("ExpanderHeaderDisabledBorderBrush"), TextHeaderSite));
        controlTemplate2.Triggers.Add(trigger42);
        var trigger43 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true, SourceName = TextHeaderSite };
        trigger43.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("ExpanderHeaderBorderPointerOverBrush"), TextHeaderSite));
        controlTemplate2.Triggers.Add(trigger43);
    }

    /// <summary>Creates top level resource 92 of the dictionary (line 2340 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create212()
    {
        return new(typeof(Expander), (Style)_resources[ResourceKeys.DefaultExpanderStyle]!);
    }

    /// <summary>Creates top level resource 94 of the dictionary (line 2348 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create214()
    {
        var style1 = new Style(typeof(MenuItem));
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
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultCollectionFocusVisualStyle)));
        style1.Setters.Add(new Setter(KeyboardNavigation.IsTabStopProperty, true));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("FrameMenuItemBackground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("FrameMenuItemBorderBrush")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, (Thickness)_resources[ResourceKeys.FrameMenuItemBorderThickness]!));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(HeaderedItemsControl.HeaderProperty, new Binding { Path = new(Text02, JournalEntry.NameProperty) }));
        style1.Setters.Add(new Setter(MenuItem.CommandProperty, NavigationCommands.NavigateJournal));
        style1.Setters.Add(
            new Setter(
                MenuItem.CommandTargetProperty,
                new Binding { Path = new("TemplatedParent"), RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Menu) } }));
        Create215(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2361 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create215(Style style1)
    {
        style1.Setters.Add(new Setter(MenuItem.CommandParameterProperty, new Binding { RelativeSource = RelativeSource.Self }));
        style1.Setters.Add(
            new Setter(
                JournalEntryUnifiedViewConverter.JournalEntryPositionProperty,
                new Binding { Path = new(Text02, JournalEntryUnifiedViewConverter.JournalEntryPositionProperty) }));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        grid4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text8));
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid4.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid4.AppendChild(columnDefinition6);
        var contentPresenter7 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter7.SetValue(Grid.ColumnProperty, 0);
        contentPresenter7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0080));
        contentPresenter7.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter7.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(MenuItem.IconProperty));
        grid4.AppendChild(contentPresenter7);
        var contentPresenter8 = new FrameworkElementFactory(typeof(ContentPresenter), TextHeaderPresenter);
        contentPresenter8.SetValue(Grid.ColumnProperty, 1);
        contentPresenter8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        Create216(contentPresenter8);
        grid4.AppendChild(contentPresenter8);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border3 };
        Create217(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
    }

    /// <summary>Adds more to an object of an earlier method (line 2377 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private void Create217(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("FrameMenuItemBackgroundSelected"), TextBorder));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = HeaderedItemsControl.HeaderProperty, Value = null };
        trigger10.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0), TextIcon));
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextHeaderPresenter));
        controlTemplate2.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = JournalEntryUnifiedViewConverter.JournalEntryPositionProperty, Value = JournalEntryPosition.Current };
        var textBlock12 = new TextBlock { Text = (string)_resources[ResourceKeys.FrameMenuiItemCurrentGlyph]! };
        textBlock12.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        trigger11.Setters.Add(new Setter(ContentPresenter.ContentProperty, textBlock12, TextIcon));
        controlTemplate2.Triggers.Add(trigger11);
        var multiTrigger13 = new MultiTrigger();
        multiTrigger13.Conditions.Add(new Condition { Property = MenuItem.IsHighlightedProperty, Value = true });
        multiTrigger13.Conditions.Add(new Condition { Property = JournalEntryUnifiedViewConverter.JournalEntryPositionProperty, Value = JournalEntryPosition.Forward });
        var textBlock14 = new TextBlock { Text = (string)_resources[ResourceKeys.FrameMenuItemArrowRightGlyph]! };
        textBlock14.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        multiTrigger13.Setters.Add(new Setter(ContentPresenter.ContentProperty, textBlock14, TextIcon));
        controlTemplate2.Triggers.Add(multiTrigger13);
        var multiTrigger15 = new MultiTrigger();
        multiTrigger15.Conditions.Add(new Condition { Property = MenuItem.IsHighlightedProperty, Value = true });
        multiTrigger15.Conditions.Add(new Condition { Property = JournalEntryUnifiedViewConverter.JournalEntryPositionProperty, Value = JournalEntryPosition.Back });
        var textBlock16 = new TextBlock { Text = (string)_resources[ResourceKeys.FrameMenuItemArrowLeftGlyph]! };
        textBlock16.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        multiTrigger15.Setters.Add(new Setter(ContentPresenter.ContentProperty, textBlock16, TextIcon));
        controlTemplate2.Triggers.Add(multiTrigger15);
        var trigger17 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger17.Setters.Add(new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension("FrameMenuItemForegroundDisabled"), TextIcon));
        controlTemplate2.Triggers.Add(trigger17);
    }

    /// <summary>Creates top level resource 95 of the dictionary (line 2421 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create218()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var menu4 = new FrameworkElementFactory(typeof(Menu), TextNavMenu);
        menu4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        menu4.SetValue(DockPanel.DockProperty, Dock.Top);
        var menuItem5 = new FrameworkElementFactory(typeof(MenuItem));
        menuItem5.SetValue(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        menuItem5.SetValue(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        menuItem5.SetValue(MenuItem.CommandProperty, NavigationCommands.BrowseBack);
        menuItem5.SetResourceReference(Control.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        menuItem5.SetValue(HeaderedItemsControl.HeaderProperty, _resources[ResourceKeys.FrameMenuItemArrowLeftGlyph]!);
        menu4.AppendChild(menuItem5);
        var menuItem6 = new FrameworkElementFactory(typeof(MenuItem));
        menuItem6.SetValue(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        menuItem6.SetValue(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        menuItem6.SetValue(MenuItem.CommandProperty, NavigationCommands.BrowseForward);
        menuItem6.SetResourceReference(Control.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        menuItem6.SetValue(HeaderedItemsControl.HeaderProperty, _resources[ResourceKeys.FrameMenuItemArrowRightGlyph]!);
        menu4.AppendChild(menuItem6);
        var separator7 = new FrameworkElementFactory(typeof(Separator));
        menu4.AppendChild(separator7);
        var menuItem8 = new FrameworkElementFactory(typeof(MenuItem), TextArrow);
        menuItem8.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        menuItem8.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        menuItem8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        Create219(menuItem8);
        menu4.AppendChild(menuItem8);
        dockPanel3.AppendChild(menu4);
        Create220(dockPanel3);
        border2.AppendChild(dockPanel3);
        var controlTemplate1 = new ControlTemplate(typeof(Frame)) { VisualTree = border2 };
        Create221(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2428 of the XAML).</summary>
    /// <param name="menuItem8">The object to add to.</param>
    private void Create219(FrameworkElementFactory menuItem8)
    {
        menuItem8.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[ResourceKeys.FrameNavigationButtonJournalEntryStyle]!);
        menuItem8.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text02, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        var textBlock9 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock9.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        textBlock9.SetValue(TextBlock.TextProperty, (string)_resources[ResourceKeys.FrameMenuItemChevronDownGlyph]!);
        menuItem8.AppendChild(textBlock9);
        var binding11 = new Binding { Path = new(Frame.BackStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding12 = new Binding { Path = new(Frame.ForwardStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding10 = new MultiBinding { Converter = (IMultiValueConverter)_resources[ResourceKeys.JournalEntryUnifiedViewConverter]! };
        multiBinding10.Bindings.Add(binding11);
        multiBinding10.Bindings.Add(binding12);
        menuItem8.SetBinding(ItemsControl.ItemsSourceProperty, multiBinding10);
    }

    /// <summary>Creates top level resource 96 of the dictionary (line 2455 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create222()
    {
        var style1 = new Style(typeof(Frame));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("FrameForeground")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("FrameBackground")));
        style1.Setters.Add(new Setter(Control.PaddingProperty, new DynamicResourceExtension(ResourceKeys.FramePadding)));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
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
        trigger5.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.FrameTemplateKey]!));
        style1.Triggers.Add(trigger5);
        var multiTrigger6 = new MultiTrigger();
        multiTrigger6.Conditions.Add(new Condition { Property = Frame.JournalOwnershipProperty, Value = JournalOwnership.OwnsJournal });
        multiTrigger6.Conditions.Add(new Condition { Property = Frame.NavigationUIVisibilityProperty, Value = NavigationUIVisibility.Automatic });
        multiTrigger6.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.FrameTemplateKey]!));
        style1.Triggers.Add(multiTrigger6);
        return style1;
    }

    /// <summary>Creates top level resource 97 of the dictionary (line 2483 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create223()
    {
        return new(typeof(Frame), (Style)_resources[ResourceKeys.DefaultFrameStyle]!);
    }

    /// <summary>Creates top level resource 98 of the dictionary (line 2490 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create224()
    {
        var style1 = new Style(typeof(GridSplitter));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(ResourceKeys.GridsplitterMinHeight)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(ResourceKeys.GridsplitterMinHeight)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, new DynamicResourceExtension(ResourceKeys.GridsplitterPadding)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("GridsplitterForeground")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("GridsplitterBackground")));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var border3 = new FrameworkElementFactory(typeof(Border), TextRootGrid);
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), TextPART_Thumb);
        rectangle4.SetResourceReference(FrameworkElement.WidthProperty, ResourceKeys.GridsplitterThumbWidth);
        rectangle4.SetResourceReference(FrameworkElement.HeightProperty, ResourceKeys.GridsplitterThumbHeight);
        rectangle4.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        rectangle4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        rectangle4.SetValue(Rectangle.RadiusXProperty, (double)_resources[ResourceKeys.GridsplitterThumbRadius]!);
        rectangle4.SetValue(Rectangle.RadiusYProperty, (double)_resources[ResourceKeys.GridsplitterThumbRadius]!);
        border3.AppendChild(rectangle4);
        var controlTemplate2 = new ControlTemplate(typeof(GridSplitter)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger5.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("GridsplitterBackgroundPointerOver"), TextRootGrid));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        Create225(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        Create226(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 99 of the dictionary (line 2527 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create227()
    {
        return new(typeof(GridSplitter), (Style)_resources[ResourceKeys.DefaultGridSplitterStyle]!);
    }

    /// <summary>Creates top level resource 101 of the dictionary (line 2545 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create229()
    {
        var style1 = new Style(typeof(GridViewColumnHeader));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("GridViewColumnHeaderBackground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("GridViewColumnHeaderBorderBrush")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("GridViewColumnHeaderForeground")));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf("0,2,0,2")));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("12,0")));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var border4 = new FrameworkElementFactory(typeof(Border), TextHeaderBorder);
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border4.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border4.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border4.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf("4 4 0 0"));
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter5.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        contentPresenter5.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        contentPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        border4.AppendChild(contentPresenter5);
        grid3.AppendChild(border4);
        var canvas6 = new FrameworkElementFactory(typeof(Canvas));
        var thumb7 = new FrameworkElementFactory(typeof(Thumb), "PART_HeaderGripper");
        thumb7.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.DefaultGridViewColumnHeaderGripper]!);
        canvas6.AppendChild(thumb7);
        grid3.AppendChild(canvas6);
        var controlTemplate2 = new ControlTemplate(typeof(GridViewColumnHeader)) { VisualTree = grid3 };
        Create230(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        Create231(style1);
        return style1;
    }

    /// <summary>Creates top level resource 103 of the dictionary (line 2617 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create233()
    {
        var style1 = new Style(typeof(ScrollViewer));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(columnDefinition5);
        var rowDefinition6 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition6.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid3.AppendChild(rowDefinition6);
        var rowDefinition7 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition7.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition7);
        var dockPanel8 = new FrameworkElementFactory(typeof(DockPanel));
        dockPanel8.SetValue(Grid.ColumnSpanProperty, Int2);
        dockPanel8.SetValue(Grid.RowSpanProperty, Int2);
        dockPanel8.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var scrollViewer9 = new FrameworkElementFactory(typeof(ScrollViewer));
        scrollViewer9.SetValue(DockPanel.DockProperty, Dock.Top);
        scrollViewer9.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        scrollViewer9.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden);
        scrollViewer9.SetValue(UIElement.FocusableProperty, false);
        var gridViewHeaderRowPresenter10 = new FrameworkElementFactory(typeof(GridViewHeaderRowPresenter));
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewRowPresenterBase.ColumnsProperty,
            new Binding { Path = new("TemplatedParent.View.Columns"), RelativeSource = RelativeSource.TemplatedParent });
        Create234(gridViewHeaderRowPresenter10);
        scrollViewer9.AppendChild(gridViewHeaderRowPresenter10);
        dockPanel8.AppendChild(scrollViewer9);
        Create235(dockPanel8);
        grid3.AppendChild(dockPanel8);
        Create236(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(ScrollViewer)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 2633 of the XAML).</summary>
    /// <param name="gridViewHeaderRowPresenter10">The object to add to.</param>
    private void Create234(FrameworkElementFactory gridViewHeaderRowPresenter10)
    {
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderContainerStyleProperty,
            new Binding
            {
                Path = new("TemplatedParent.View.ColumnHeaderContainerStyle"),
                RelativeSource = RelativeSource.TemplatedParent,
                FallbackValue = _resources[ResourceKeys.DefaultGridViewColumnHeaderStyle]!
            });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderTemplateProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderTemplate"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderTemplateSelectorProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderTemplateSelector"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderStringFormatProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderStringFormat"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.AllowsColumnReorderProperty,
            new Binding { Path = new("TemplatedParent.View.AllowsColumnReorder"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderContextMenuProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderContextMenu"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetBinding(
            GridViewHeaderRowPresenter.ColumnHeaderToolTipProperty,
            new Binding { Path = new("TemplatedParent.View.ColumnHeaderToolTip"), RelativeSource = RelativeSource.TemplatedParent });
        gridViewHeaderRowPresenter10.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
    }

    /// <summary>Creates top level resource 106 of the dictionary (line 2687 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create242()
    {
        return new(typeof(GroupBox), (Style)_resources[ResourceKeys.DefaultGroupBoxStyle]!);
    }

    /// <summary>Creates top level resource 110 of the dictionary (line 2725 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create246()
    {
        return new(typeof(Hyperlink), (Style)_resources[ResourceKeys.DefaultHyperlinkStyle]!);
    }

    /// <summary>Creates top level resource 112 of the dictionary (line 2737 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create248()
    {
        return new(typeof(ItemsControl), (Style)_resources[ResourceKeys.DefaultItemsControlStyle]!);
    }

    /// <summary>Creates top level resource 114 of the dictionary (line 2744 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create250()
    {
        return new(typeof(Label), (Style)_resources[ResourceKeys.DefaultLabelStyle]!);
    }

    /// <summary>Creates top level resource 116 of the dictionary (line 2782 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create254()
    {
        return new(typeof(ListBox), (Style)_resources[ResourceKeys.DefaultListBoxStyle]!);
    }

    /// <summary>Creates top level resource 118 of the dictionary (line 2828 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create258()
    {
        return new(typeof(ListBoxItem), (Style)_resources[ResourceKeys.DefaultListBoxItemStyle]!);
    }

    /// <summary>Creates top level resource 122 of the dictionary (line 2874 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create264()
    {
        var style1 = new Style(typeof(ListView), (Style)_resources[ResourceKeys.BaseListViewStyle]!);
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.ListViewTemplate]!));
        var dataTrigger2 = new DataTrigger
        {
            Binding = new Binding
            {
                Path = new(ListView.ViewProperty),
                RelativeSource = RelativeSource.Self,
                Converter = (IValueConverter)_resources[ResourceKeys.ViewIsGridViewConverter]!
            },
            Value = true
        };
        dataTrigger2.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.GridViewTemplate]!));
        dataTrigger2.Setters.Add(new Setter(ItemsControl.ItemContainerStyleProperty, new DynamicResourceExtension(GridView.GridViewItemContainerStyleKey)));
        dataTrigger2.Setters.Add(new Setter(GridView.ColumnHeaderContainerStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultGridViewColumnHeaderStyle)));
        style1.Triggers.Add(dataTrigger2);
        return style1;
    }

    /// <summary>Creates top level resource 123 of the dictionary (line 2884 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create265()
    {
        return new(typeof(ListView), (Style)_resources[ResourceKeys.DefaultListViewStyle]!);
    }

    /// <summary>Creates top level resource 124 of the dictionary (line 2885 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create266()
    {
        var style1 = new Style(typeof(ListView), (Style)_resources[ResourceKeys.BaseListViewStyle]!);
        style1.Setters.Add(new Setter(ItemsControl.ItemContainerStyleProperty, new DynamicResourceExtension(GridView.GridViewItemContainerStyleKey)));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.GridViewTemplate]!));
        style1.Setters.Add(new Setter(GridView.ColumnHeaderContainerStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultGridViewColumnHeaderStyle)));
        return style1;
    }

    /// <summary>Creates top level resource 125 of the dictionary (line 2894 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create267()
    {
        var style1 = new Style(typeof(ListViewItem));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("ListViewItemForeground")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, (double)_resources[ResourceKeys.ListViewItemMinHeight]!));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, (double)_resources[ResourceKeys.ListViewItemMinWidth]!));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, new DynamicResourceExtension(ResourceKeys.ListViewItemMargin)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, new DynamicResourceExtension(ResourceKeys.ListViewItemPadding)));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultCollectionFocusVisualStyle)));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        border3.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        var grid4 = new FrameworkElementFactory(typeof(Grid));
        var contentPresenter5 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter5.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter5.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
        contentPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        grid4.AppendChild(contentPresenter5);
        var rectangle6 = new FrameworkElementFactory(typeof(Rectangle), TextActiveRectangle);
        rectangle6.SetValue(FrameworkElement.WidthProperty, Double3);
        Create268(rectangle6);
        grid4.AppendChild(rectangle6);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ListBoxItem)) { VisualTree = border3 };
        Create269(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 126 of the dictionary (line 2933 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create270()
    {
        var style1 = new Style(typeof(ListViewItem), (Style)_resources[ResourceKeys.DefaultListViewItemStyle]!);
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("6,0,6,0")));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension("GridViewItemContainerMinHeight")));
        var border3 = new FrameworkElementFactory(typeof(Border), TextRootBorder);
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        border3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var grid4 = new FrameworkElementFactory(typeof(Grid), "ContentGrid");
        var gridViewRowPresenter5 = new FrameworkElementFactory(typeof(GridViewRowPresenter));
        gridViewRowPresenter5.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        gridViewRowPresenter5.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
        gridViewRowPresenter5.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        grid4.AppendChild(gridViewRowPresenter5);
        var rectangle6 = new FrameworkElementFactory(typeof(Rectangle), TextActiveRectangle);
        rectangle6.SetValue(FrameworkElement.WidthProperty, Double3);
        rectangle6.SetValue(FrameworkElement.HeightProperty, Double16);
        rectangle6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        rectangle6.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        rectangle6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        rectangle6.SetResourceReference(Shape.FillProperty, "ListViewItemPillFillBrush");
        rectangle6.SetValue(Rectangle.RadiusXProperty, Double2);
        rectangle6.SetValue(Rectangle.RadiusYProperty, Double2);
        rectangle6.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grid4.AppendChild(rectangle6);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(ListViewItem)) { VisualTree = border3 };
        Create271(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 127 of the dictionary (line 2969 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create272()
    {
        return new(typeof(ListViewItem), (Style)_resources[ResourceKeys.DefaultListViewItemStyle]!);
    }

    /// <summary>Creates top level resource 129 of the dictionary (line 2986 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create274()
    {
        return new(typeof(Menu), (Style)_resources[ResourceKeys.DefaultMenuStyle]!);
    }

    /// <summary>Creates top level resource 131 of the dictionary (line 3959 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create277()
    {
        return new(typeof(ScrollViewer), (Style)_resources[ResourceKeys.DefaultScrollViewerStyle]!);
    }

    /// <summary>Creates top level resource 132 of the dictionary (line 2989 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create278()
    {
        var style1 = new Style(typeof(ScrollViewer), (Style)_resources[typeof(ScrollViewer)]!);
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        return style1;
    }

    /// <summary>Creates top level resource 134 of the dictionary (line 3009 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create280()
    {
        var border2 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border2.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text4));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text6));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid3.AppendChild(rowDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid3.AppendChild(rowDefinition5);
        var grid6 = new FrameworkElementFactory(typeof(Grid));
        grid6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text10));
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid6.AppendChild(columnDefinition8);
        var contentPresenter9 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter9.SetValue(Grid.ColumnProperty, 0);
        contentPresenter9.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0060));
        contentPresenter9.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter9.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter9.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(MenuItem.IconProperty));
        grid6.AppendChild(contentPresenter9);
        Create281(grid6);
        grid3.AppendChild(grid6);
        Create282(grid3);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border2 };
        Create286(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3024 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private void Create282(FrameworkElementFactory grid3)
    {
        var popup10 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup10.SetValue(Grid.RowProperty, 1);
        popup10.SetValue(Grid.ColumnProperty, 0);
        popup10.SetValue(Popup.AllowsTransparencyProperty, true);
        popup10.SetValue(UIElement.FocusableProperty, false);
        popup10.SetValue(Popup.HorizontalOffsetProperty, DoubleMinus12);
        popup10.SetValue(Popup.IsOpenProperty, new TemplateBindingExtension(MenuItem.IsSubmenuOpenProperty));
        popup10.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup10.SetBinding(Popup.PlacementTargetProperty, new Binding { ElementName = TextBorder });
        popup10.SetValue(Popup.PopupAnimationProperty, PopupAnimation.None);
        popup10.SetValue(Popup.VerticalOffsetProperty, 1.0);
        var grid11 = new FrameworkElementFactory(typeof(Grid));
        var border12 = new FrameworkElementFactory(typeof(Border), TextSubmenuBorder);
        border12.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("12,0,12,18"));
        border12.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0303));
        border12.SetResourceReference(Border.BackgroundProperty, "FlyoutBackground");
        border12.SetResourceReference(Border.BorderBrushProperty, "FlyoutBorderBrush");
        border12.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border12.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text8));
        border12.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border12.SetValue(UIElement.RenderTransformProperty, ThemeBuildSupport.Fresh(Create77));
        var scrollViewer13 = new FrameworkElementFactory(typeof(ScrollViewer));
        scrollViewer13.SetValue(ScrollViewer.CanContentScrollProperty, true);
        scrollViewer13.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.MenuItemScrollViewerStyle]!);
        var grid14 = new FrameworkElementFactory(typeof(Grid));
        var itemsPresenter15 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter15.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter15.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        Create284(itemsPresenter15);
        grid14.AppendChild(itemsPresenter15);
        scrollViewer13.AppendChild(grid14);
        border12.AppendChild(scrollViewer13);
        Create285(border12);
        grid11.AppendChild(border12);
        popup10.AppendChild(grid11);
        grid3.AppendChild(popup10);
    }

    /// <summary>Creates top level resource 136 of the dictionary (line 3109 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create290()
    {
        var border2 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border2.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("4,1,4,1"));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text4));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("8,6,8,6"));
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition4.SetValue(DefinitionBase.SharedSizeGroupProperty, "MenuItemCheckBoxIconColumnGroup");
        grid3.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition5.SetValue(DefinitionBase.SharedSizeGroupProperty, "MenuItemIconColumnGroup");
        grid3.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition6.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid3.AppendChild(columnDefinition6);
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition7.SetValue(DefinitionBase.SharedSizeGroupProperty, "Shortcut");
        grid3.AppendChild(columnDefinition7);
        var border8 = new FrameworkElementFactory(typeof(Border), "CheckBoxIconBorder");
        border8.SetValue(Grid.ColumnProperty, 0);
        border8.SetValue(FrameworkElement.WidthProperty, Double20);
        border8.SetValue(FrameworkElement.HeightProperty, Double20);
        border8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0060));
        Create291(border8);
        grid3.AppendChild(border8);
        Create292(grid3);
        border2.AppendChild(grid3);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = border2 };
        Create293(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3127 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create293(ControlTemplate controlTemplate1)
    {
        var trigger9 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger9.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.MenuBarItemBackgroundSelected), TextBorder));
        controlTemplate1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = MenuItem.IsCheckableProperty, Value = true };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "CheckBoxIconBorder"));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger12.Setters.Add(new Setter(TextBlock.TextProperty, (string)_resources[ResourceKeys.MenuItemCheckedGlyph]!, "CheckBoxIcon"));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextFillColorDisabledBrush)));
        controlTemplate1.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = MenuItem.InputGestureTextProperty, Value = Text192 };
        trigger14.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "InputGestureText"));
        controlTemplate1.Triggers.Add(trigger14);
    }

    /// <summary>Creates top level resource 137 of the dictionary (line 3152 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create294()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition3 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition3.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid2.AppendChild(rowDefinition3);
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid2.AppendChild(rowDefinition4);
        var border5 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border5.SetValue(Grid.RowProperty, 1);
        border5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("4,1,4,1"));
        border5.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border5.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border5.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border5.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text4));
        var grid6 = new FrameworkElementFactory(typeof(Grid), "MenuItemContent");
        grid6.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("8,6,8,6"));
        var columnDefinition7 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition7.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        columnDefinition7.SetValue(DefinitionBase.SharedSizeGroupProperty, "MenuItemIconColumnGroup");
        grid6.AppendChild(columnDefinition7);
        var columnDefinition8 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition8.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid6.AppendChild(columnDefinition8);
        var columnDefinition9 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition9.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid6.AppendChild(columnDefinition9);
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter), TextIcon);
        contentPresenter10.SetValue(Grid.ColumnProperty, 0);
        Create295(contentPresenter10);
        grid6.AppendChild(contentPresenter10);
        Create296(grid6);
        border5.AppendChild(grid6);
        grid2.AppendChild(border5);
        Create297(grid2);
        var controlTemplate1 = new ControlTemplate(typeof(MenuItem)) { VisualTree = grid2 };
        Create300(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3166 of the XAML).</summary>
    /// <param name="grid6">The object to add to.</param>
    private void Create296(FrameworkElementFactory grid6)
    {
        var contentPresenter11 = new FrameworkElementFactory(typeof(ContentPresenter), "HeaderHost");
        contentPresenter11.SetValue(Grid.ColumnProperty, 1);
        contentPresenter11.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        contentPresenter11.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter11.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter11.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        grid6.AppendChild(contentPresenter11);
        var grid12 = new FrameworkElementFactory(typeof(Grid));
        grid12.SetValue(Grid.ColumnProperty, Int2);
        var textBlock13 = new FrameworkElementFactory(typeof(TextBlock), "Chevron");
        textBlock13.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,3,0,0"));
        textBlock13.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        textBlock13.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        textBlock13.SetValue(TextBlock.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));
        textBlock13.SetValue(TextBlock.TextProperty, (string)_resources[ResourceKeys.MenuItemChevronRightGlyph]!);
        grid12.AppendChild(textBlock13);
        grid6.AppendChild(grid12);
    }

    /// <summary>Adds more to an object of an earlier method (line 3172 of the XAML).</summary>
    /// <param name="grid2">The object to add to.</param>
    private void Create297(FrameworkElementFactory grid2)
    {
        var popup11 = new FrameworkElementFactory(typeof(Popup), TextPART_Popup);
        popup11.SetValue(Grid.RowProperty, 1);
        popup11.SetValue(Popup.AllowsTransparencyProperty, true);
        popup11.SetValue(UIElement.FocusableProperty, false);
        popup11.SetValue(Popup.IsOpenProperty, new TemplateBindingExtension(MenuItem.IsSubmenuOpenProperty));
        popup11.SetValue(Popup.PlacementProperty, PlacementMode.Right);
        popup11.SetBinding(Popup.PlacementTargetProperty, new Binding { ElementName = "MenuItemContent" });
        popup11.SetValue(Popup.PopupAnimationProperty, PopupAnimation.None);
        popup11.SetValue(Popup.VerticalOffsetProperty, DoubleMinus20);
        var grid12 = new FrameworkElementFactory(typeof(Grid));
        var border13 = new FrameworkElementFactory(typeof(Border), TextSubmenuBorder);
        border13.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("12,10,12,18"));
        border13.SetValue(Border.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0303));
        border13.SetResourceReference(Border.BackgroundProperty, "FlyoutBackground");
        border13.SetResourceReference(Border.BorderBrushProperty, "FlyoutBorderBrush");
        border13.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1));
        border13.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text8));
        border13.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border13.SetValue(UIElement.RenderTransformProperty, ThemeBuildSupport.Fresh(Create77));
        var scrollViewer14 = new FrameworkElementFactory(typeof(ScrollViewer));
        scrollViewer14.SetValue(ScrollViewer.CanContentScrollProperty, true);
        scrollViewer14.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.MenuItemScrollViewerStyle]!);
        var itemsPresenter15 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter15.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter15.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter15.SetValue(Grid.IsSharedSizeScopeProperty, true);
        itemsPresenter15.SetValue(UIElement.SnapsToDevicePixelsProperty, new TemplateBindingExtension(UIElement.SnapsToDevicePixelsProperty));
        scrollViewer14.AppendChild(itemsPresenter15);
        border13.AppendChild(scrollViewer14);
        Create299(border13);
        grid12.AppendChild(border13);
        popup11.AppendChild(grid12);
        grid2.AppendChild(popup11);
    }

    /// <summary>Creates top level resource 138 of the dictionary (line 3227 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create301()
    {
        var style1 = new Style(typeof(MenuItem));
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
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultCollectionFocusVisualStyle)));
        style1.Setters.Add(new Setter(KeyboardNavigation.IsTabStopProperty, true));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text1)));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var trigger2 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelHeader };
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[MenuItem.TopLevelHeaderTemplateKey]!));
        trigger2.Setters.Add(new Setter(Grid.IsSharedSizeScopeProperty, true));
        style1.Triggers.Add(trigger2);
        Create302(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3242 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private void Create302(Style style1)
    {
        var trigger3 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelItem };
        trigger3.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[MenuItem.TopLevelItemTemplateKey]!));
        style1.Triggers.Add(trigger3);
        var trigger4 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.SubmenuHeader };
        trigger4.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[MenuItem.SubmenuHeaderTemplateKey]!));
        style1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.SubmenuItem };
        trigger5.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[MenuItem.SubmenuItemTemplateKey]!));
        style1.Triggers.Add(trigger5);
    }

    /// <summary>Creates top level resource 139 of the dictionary (line 3253 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create303()
    {
        return new(typeof(MenuItem), (Style)_resources[ResourceKeys.DefaultMenuItemStyle]!);
    }

    /// <summary>Creates top level resource 140 of the dictionary (line 3257 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create304()
    {
        var border2 = new FrameworkElementFactory(typeof(Border));
        border2.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border2.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border2.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var menu4 = new FrameworkElementFactory(typeof(Menu), TextNavMenu);
        menu4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        menu4.SetValue(DockPanel.DockProperty, Dock.Top);
        var menuItem5 = new FrameworkElementFactory(typeof(MenuItem));
        menuItem5.SetValue(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        menuItem5.SetValue(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        menuItem5.SetValue(MenuItem.CommandProperty, NavigationCommands.BrowseBack);
        menuItem5.SetResourceReference(Control.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        menuItem5.SetValue(HeaderedItemsControl.HeaderProperty, _resources[ResourceKeys.NavigationWindowMenuItemArrowLeftGlyph]!);
        menu4.AppendChild(menuItem5);
        var menuItem6 = new FrameworkElementFactory(typeof(MenuItem));
        menuItem6.SetValue(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        menuItem6.SetValue(Control.BorderBrushProperty, ThemeBuildSupport.BrushOf(TextTransparent));
        menuItem6.SetValue(MenuItem.CommandProperty, NavigationCommands.BrowseForward);
        menuItem6.SetResourceReference(Control.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        menuItem6.SetValue(HeaderedItemsControl.HeaderProperty, _resources[ResourceKeys.NavigationWindowMenuItemArrowRightGlyph]!);
        menu4.AppendChild(menuItem6);
        var separator7 = new FrameworkElementFactory(typeof(Separator));
        menu4.AppendChild(separator7);
        var menuItem8 = new FrameworkElementFactory(typeof(MenuItem), TextArrow);
        menuItem8.SetValue(UIElement.SnapsToDevicePixelsProperty, false);
        menuItem8.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        menuItem8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        Create305(menuItem8);
        menu4.AppendChild(menuItem8);
        dockPanel3.AppendChild(menu4);
        Create306(dockPanel3);
        border2.AppendChild(dockPanel3);
        var controlTemplate1 = new ControlTemplate(typeof(NavigationWindow)) { VisualTree = border2 };
        Create307(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3264 of the XAML).</summary>
    /// <param name="menuItem8">The object to add to.</param>
    private void Create305(FrameworkElementFactory menuItem8)
    {
        menuItem8.SetValue(ItemsControl.ItemContainerStyleProperty, (Style)_resources[ResourceKeys.FrameNavigationButtonJournalEntryStyle]!);
        menuItem8.SetBinding(
            MenuItem.IsSubmenuOpenProperty,
            new Binding { Path = new(Text02, MenuItem.IsSubmenuOpenProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.TwoWay });
        var textBlock9 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock9.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        textBlock9.SetValue(TextBlock.TextProperty, (string)_resources[ResourceKeys.NavigationWindowMenuItemChevronDownGlyph]!);
        menuItem8.AppendChild(textBlock9);
        var binding11 = new Binding { Path = new(Text02, NavigationWindow.BackStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding12 = new Binding { Path = new(Text02, NavigationWindow.ForwardStackProperty), RelativeSource = RelativeSource.TemplatedParent };
        var multiBinding10 = new MultiBinding { Converter = (IMultiValueConverter)_resources[ResourceKeys.JournalEntryUnifiedViewConverter]! };
        multiBinding10.Bindings.Add(binding11);
        multiBinding10.Bindings.Add(binding12);
        menuItem8.SetBinding(ItemsControl.ItemsSourceProperty, multiBinding10);
    }

    /// <summary>Creates top level resource 141 of the dictionary (line 3306 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create308()
    {
        var style1 = new Style(typeof(NavigationWindow));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("NavigationWindowForeground")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("NavigationWindowBackground")));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.NavigationWindowTemplateKey]!));
        return style1;
    }

    /// <summary>Creates top level resource 142 of the dictionary (line 3312 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create309()
    {
        return new(typeof(NavigationWindow), (Style)_resources[ResourceKeys.DefaultNavigationWindowStyle]!);
    }
}
