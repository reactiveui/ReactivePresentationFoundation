// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The styles of the Aero2 theme dictionary for <see cref="TabControl"/> and <see cref="TabItem"/>: the tab strip, the content area and the
/// header of a tab with the borders, brushes and margins of each placement of the strip and each state.
/// </summary>
internal static class TabStyles
{
    /// <summary>The name of the root grid of the template of a tab control and of a tab item.</summary>
    internal const string TemplateRootName = "templateRoot";

    /// <summary>The name of the panel that holds the headers.</summary>
    internal const string HeaderPanelName = "HeaderPanel";

    /// <summary>The name of the border around the content.</summary>
    internal const string ContentPanelName = "ContentPanel";

    /// <summary>The name of the first column of the template of a tab control.</summary>
    internal const string ColumnDefinition0Name = "ColumnDefinition0";

    /// <summary>The name of the second column of the template of a tab control.</summary>
    internal const string ColumnDefinition1Name = "ColumnDefinition1";

    /// <summary>The name of the first row of the template of a tab control.</summary>
    internal const string RowDefinition0Name = "RowDefinition0";

    /// <summary>The name of the second row of the template of a tab control.</summary>
    internal const string RowDefinition1Name = "RowDefinition1";

    /// <summary>The name of the presenter of the content of the selected tab.</summary>
    internal const string SelectedContentHostName = "PART_SelectedContentHost";

    /// <summary>The name of the outer border of the template of a tab item.</summary>
    internal const string MainBorderName = "mainBorder";

    /// <summary>The name of the inner border of the template of a tab item, which is opaque while the tab is selected.</summary>
    internal const string InnerBorderName = "innerBorder";

    /// <summary>The name of the presenter of the header.</summary>
    internal const string ContentPresenterName = "contentPresenter";

    /// <summary>The key of the background of a tab item, a gradient (U+01AE).</summary>
    internal const string ItemBackgroundKey = "Ʈ";

    /// <summary>The key of the border brush of a tab item (U+01AF).</summary>
    internal const string ItemBorderKey = "Ư";

    /// <summary>The key of the background of a tab item under the mouse, a gradient (U+01B0).</summary>
    internal const string ItemMouseOverBackgroundKey = "ư";

    /// <summary>The key of the border brush of a tab item under the mouse (U+01B1).</summary>
    internal const string ItemMouseOverBorderKey = "Ʊ";

    /// <summary>The key of the background of a tab control, which the selected tab shares (U+01B2).</summary>
    internal const string ControlBackgroundKey = "Ʋ";

    /// <summary>The key of the border brush of a tab control, which the selected tab shares (U+01B3).</summary>
    internal const string ControlBorderKey = "Ƴ";

    /// <summary>The key of the background of a disabled tab item (U+01B4).</summary>
    internal const string ItemDisabledBackgroundKey = "ƴ";

    /// <summary>The key of the border brush of a disabled tab item (U+01B5).</summary>
    internal const string ItemDisabledBorderKey = "Ƶ";

    /// <summary>The opacity of the header of a disabled tab.</summary>
    internal const double DisabledOpacity = 0.56;

    /// <summary>The panel index of a selected tab, which puts it over its neighbors.</summary>
    internal const int SelectedZIndex = 1;

    /// <summary>The color of the border brushes.</summary>
    private const string BorderColor = "#FFACACAC";

    /// <summary>The color of the border of a tab under the mouse.</summary>
    private const string MouseOverBorderColor = "#FF7EB4EA";

    /// <summary>The color of the backgrounds of the tab control, and of the inside of a tab.</summary>
    private const string WhiteColor = "#FFFFFFFF";

    /// <summary>The padding of a tab control.</summary>
    private const double ControlPadding = 2;

    /// <summary>The opacity of the inner border of a selected tab.</summary>
    private const double Opaque = 1;

    /// <summary>The column of the content when the strip is on the left or right.</summary>
    private const int SecondColumn = 1;

    /// <summary>The tab index of the header panel.</summary>
    private const int HeaderTabIndex = 1;

    /// <summary>The tab index of the content panel.</summary>
    private const int ContentTabIndex = 2;

    /// <summary>The margin of the header panel of a strip at the top.</summary>
    private const string TopStripMargin = "2,2,2,0";

    /// <summary>The margin of the header panel of a strip at the bottom.</summary>
    private const string BottomStripMargin = "2,0,2,2";

    /// <summary>The margin of the header panel of a strip on the left.</summary>
    private const string LeftStripMargin = "2,2,0,2";

    /// <summary>The margin of the header panel of a strip on the right.</summary>
    private const string RightStripMargin = "0,2,2,2";

    /// <summary>The margin of a selected tab with the strip at the top, which lets it overlap its neighbors and the content.</summary>
    private const string TopSelectedMargin = "-2,-2,-2,0";

    /// <summary>The margin of a selected tab with the strip at the bottom.</summary>
    private const string BottomSelectedMargin = "-2,0,-2,-2";

    /// <summary>The margin of a selected tab with the strip on the left.</summary>
    private const string LeftSelectedMargin = "-2,-2,0,-2";

    /// <summary>The margin of a selected tab with the strip on the right.</summary>
    private const string RightSelectedMargin = "0,-2,-2,-2";

    /// <summary>The padding of a tab item.</summary>
    private const string ItemPadding = "6,2,6,2";

    /// <summary>The placements of the strip in the order of the theme sources.</summary>
    private static readonly Dock[] Placements = [Dock.Left, Dock.Bottom, Dock.Right, Dock.Top];

    /// <summary>Gets the border thickness of a tab at the top of the content.</summary>
    private static Thickness TopBorder { get; } = new(1, 1, 1, 0);

    /// <summary>Gets the border thickness of a tab at the bottom of the content.</summary>
    private static Thickness BottomBorder { get; } = new(1, 0, 1, 1);

    /// <summary>Gets the border thickness of a tab on the left of the content.</summary>
    private static Thickness LeftBorder { get; } = new(1, 1, 0, 1);

    /// <summary>Gets the border thickness of a tab on the right of the content.</summary>
    private static Thickness RightBorder { get; } = new(0, 1, 1, 1);

    /// <summary>Adds the brushes and the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(ItemBackgroundKey, ThemeParts.CreateGradient("#FFF0F0F0", "#FFE5E5E5"));
        dictionary.Add(ItemBorderKey, ThemeParts.CreateBrush(BorderColor));
        dictionary.Add(ItemMouseOverBackgroundKey, ThemeParts.CreateGradient("#FFECF4FC", "#FFDCECFC"));
        dictionary.Add(ItemMouseOverBorderKey, ThemeParts.CreateBrush(MouseOverBorderColor));
        dictionary.Add(ControlBackgroundKey, ThemeParts.CreateBrush(WhiteColor));
        dictionary.Add(ControlBorderKey, ThemeParts.CreateBrush(BorderColor));
        dictionary.Add(ItemDisabledBackgroundKey, ThemeParts.CreateBrush("#FFF0F0F0"));
        dictionary.Add(ItemDisabledBorderKey, ThemeParts.CreateBrush("#FFD9D9D9"));
        dictionary.Add(typeof(TabControl), CreateControlStyle(dictionary));
        dictionary.Add(typeof(TabItem), CreateItemStyle(dictionary));
    }

    /// <summary>Creates the style of a tab control: the header strip and a bordered area for the content of the selected tab.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateControlStyle(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(TabControl));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(ControlPadding)));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.BackgroundProperty, dictionary[ControlBackgroundKey]));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, dictionary[ControlBorderKey]));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.ControlTextBrush));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateControlTemplate()));
        return style;
    }

    /// <summary>Creates the template of a tab control: a grid with the strip of the headers and the content, placed by the strip placement.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateControlTemplate()
    {
        var root = new FrameworkElementFactory(typeof(Grid), TemplateRootName);
        root.SetValue(UIElement.ClipToBoundsProperty, true);
        root.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        root.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var column0 = new FrameworkElementFactory(typeof(ColumnDefinition), ColumnDefinition0Name);
        root.AppendChild(column0);
        var column1 = new FrameworkElementFactory(typeof(ColumnDefinition), ColumnDefinition1Name);
        column1.SetValue(ColumnDefinition.WidthProperty, new GridLength(0));
        root.AppendChild(column1);
        var row0 = new FrameworkElementFactory(typeof(RowDefinition), RowDefinition0Name);
        row0.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
        root.AppendChild(row0);
        var row1 = new FrameworkElementFactory(typeof(RowDefinition), RowDefinition1Name);
        row1.SetValue(RowDefinition.HeightProperty, new GridLength(1, GridUnitType.Star));
        root.AppendChild(row1);
        root.AppendChild(CreateHeaderPanel());
        root.AppendChild(CreateContentPanel());
        var template = new ControlTemplate(typeof(TabControl)) { VisualTree = root };
        template.Triggers.Add(CreateStripTrigger(Dock.Bottom, false, true));
        template.Triggers.Add(CreateStripTrigger(Dock.Left, true, false));
        template.Triggers.Add(CreateStripTrigger(Dock.Right, true, true));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), TemplateRootName)));
        return template;
    }

    /// <summary>Creates the panel of the template of a tab control that holds the headers, which hosts the tabs.</summary>
    /// <returns>The factory of the panel.</returns>
    private static FrameworkElementFactory CreateHeaderPanel()
    {
        var panel = new FrameworkElementFactory(typeof(TabPanel), HeaderPanelName);
        panel.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
        panel.SetValue(Grid.ColumnProperty, 0);
        panel.SetValue(Grid.RowProperty, 0);
        panel.SetValue(Panel.IsItemsHostProperty, true);
        panel.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(TopStripMargin));
        panel.SetValue(KeyboardNavigation.TabIndexProperty, HeaderTabIndex);
        panel.SetValue(Panel.ZIndexProperty, SelectedZIndex);
        return panel;
    }

    /// <summary>Creates the border of the template of a tab control that surrounds the content of the selected tab.</summary>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateContentPanel()
    {
        var border = new FrameworkElementFactory(typeof(Border), ContentPanelName);
        border.SetValue(Grid.ColumnProperty, 0);
        border.SetValue(Grid.RowProperty, 1);
        border.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Contained);
        border.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        border.SetValue(KeyboardNavigation.TabIndexProperty, ContentTabIndex);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter), SelectedContentHostName);
        ThemeParts.TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        ThemeParts.TemplateBind(presenter, FrameworkElement.MarginProperty, Control.PaddingProperty);
        presenter.SetValue(ContentPresenter.ContentSourceProperty, "SelectedContent");
        border.AppendChild(presenter);
        return border;
    }

    /// <summary>
    /// Creates the trigger that moves the header strip to another edge: for the bottom the strip goes below the content, for the left and the
    /// right the strip and the content share one row and the strip takes the first or the second column.
    /// </summary>
    /// <param name="placement">The strip placement.</param>
    /// <param name="sideways">Whether the strip is on the left or the right.</param>
    /// <param name="second">Whether the strip is below, or on the right of, the content.</param>
    /// <returns>The trigger.</returns>
    private static Trigger CreateStripTrigger(Dock placement, bool sideways, bool second)
    {
        var margin = placement switch
        {
            Dock.Bottom => BottomStripMargin,
            Dock.Left => LeftStripMargin,
            _ => RightStripMargin,
        };
        var trigger = ThemeParts.CreateTrigger(TabControl.TabStripPlacementProperty, placement);
        if (!sideways)
        {
            trigger.Setters.Add(new Setter(Grid.RowProperty, 1, HeaderPanelName));
            trigger.Setters.Add(new Setter(Grid.RowProperty, 0, ContentPanelName));
            trigger.Setters.Add(new Setter(RowDefinition.HeightProperty, new GridLength(1, GridUnitType.Star), RowDefinition0Name));
            trigger.Setters.Add(new Setter(RowDefinition.HeightProperty, GridLength.Auto, RowDefinition1Name));
            trigger.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(margin), HeaderPanelName));
            return trigger;
        }

        var header = second ? SecondColumn : 0;
        var content = second ? 0 : SecondColumn;
        trigger.Setters.Add(new Setter(Grid.RowProperty, 0, HeaderPanelName));
        trigger.Setters.Add(new Setter(Grid.RowProperty, 0, ContentPanelName));
        trigger.Setters.Add(new Setter(Grid.ColumnProperty, header, HeaderPanelName));
        trigger.Setters.Add(new Setter(Grid.ColumnProperty, content, ContentPanelName));
        trigger.Setters.Add(new Setter(ColumnDefinition.WidthProperty, second ? new GridLength(1, GridUnitType.Star) : GridLength.Auto, ColumnDefinition0Name));
        trigger.Setters.Add(new Setter(ColumnDefinition.WidthProperty, second ? GridLength.Auto : new GridLength(1, GridUnitType.Star), ColumnDefinition1Name));
        trigger.Setters.Add(new Setter(RowDefinition.HeightProperty, new GridLength(1, GridUnitType.Star), RowDefinition0Name));
        trigger.Setters.Add(new Setter(RowDefinition.HeightProperty, new GridLength(0), RowDefinition1Name));
        trigger.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(margin), HeaderPanelName));
        return trigger;
    }

    /// <summary>Creates the style of a tab item: the colors and padding of its header, and the template with the borders of each state.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The style.</returns>
    private static Style CreateItemStyle(ResourceDictionary dictionary)
    {
        var style = new Style(typeof(TabItem));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, FocusVisualStyles.FocusVisual));
        style.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.Black));
        style.Setters.Add(new Setter(Control.BackgroundProperty, dictionary[ItemBackgroundKey]));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, dictionary[ItemBorderKey]));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0)));
        style.Setters.Add(new Setter(Control.PaddingProperty, ThemeParts.ParseThickness(ItemPadding)));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Stretch));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateItemTemplate(dictionary)));
        return style;
    }

    /// <summary>Creates the template of a tab item: two borders and the header, with the triggers of the placement and the states.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateItemTemplate(ResourceDictionary dictionary)
    {
        var root = new FrameworkElementFactory(typeof(Grid), TemplateRootName);
        root.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var main = new FrameworkElementFactory(typeof(Border), MainBorderName);
        main.SetValue(Border.BorderThicknessProperty, TopBorder);
        ThemeParts.TemplateBind(main, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(main, Border.BorderBrushProperty, Control.BorderBrushProperty);
        main.SetValue(FrameworkElement.MarginProperty, new Thickness(0));
        var inner = new FrameworkElementFactory(typeof(Border), InnerBorderName);
        inner.SetValue(Border.BorderThicknessProperty, TopBorder);
        inner.SetValue(Border.BackgroundProperty, dictionary[ControlBackgroundKey]);
        inner.SetValue(Border.BorderBrushProperty, dictionary[ControlBorderKey]);
        inner.SetValue(FrameworkElement.MarginProperty, new Thickness(-1));
        inner.SetValue(UIElement.OpacityProperty, 0.0);
        main.AppendChild(inner);
        root.AppendChild(main);
        root.AppendChild(CreateItemPresenter());
        var template = new ControlTemplate(typeof(TabItem)) { VisualTree = root };
        AddItemTriggers(template, dictionary);
        return template;
    }

    /// <summary>Creates the presenter of the header of a tab item, which takes its alignments from the tab control.</summary>
    /// <returns>The factory of the presenter.</returns>
    private static FrameworkElementFactory CreateItemPresenter()
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter), ContentPresenterName);
        presenter.SetValue(ContentPresenter.ContentSourceProperty, "Header");
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, ThemeParts.CreateAncestorBinding(typeof(ItemsControl), Control.HorizontalContentAlignmentProperty));
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, ThemeParts.CreateAncestorBinding(typeof(ItemsControl), Control.VerticalContentAlignmentProperty));
        ThemeParts.TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        presenter.SetValue(UIElement.FocusableProperty, false);
        ThemeParts.TemplateBind(presenter, FrameworkElement.MarginProperty, Control.PaddingProperty);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        return presenter;
    }

    /// <summary>Adds the triggers of a tab item in the order of the theme sources: mouse over, disabled, and then unselected and selected for each placement.</summary>
    /// <param name="template">The template.</param>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    private static void AddItemTriggers(ControlTemplate template, ResourceDictionary dictionary)
    {
        foreach (var placement in Placements)
        {
            template.Triggers.Add(CreatePlacementTrigger(UIElement.IsMouseOverProperty, true, placement, GetBorder(placement), CreateMouseOverSetters(dictionary)));
        }

        foreach (var placement in Placements)
        {
            template.Triggers.Add(CreatePlacementTrigger(UIElement.IsEnabledProperty, false, placement, GetBorder(placement), CreateDisabledSetters(dictionary)));
        }

        foreach (var placement in Placements)
        {
            template.Triggers.Add(CreatePlacementTrigger(Selector.IsSelectedProperty, false, placement, GetBorder(placement), []));
            template.Triggers.Add(CreatePlacementTrigger(Selector.IsSelectedProperty, true, placement, GetBorder(placement), CreateSelectedSetters(placement)));
        }
    }

    /// <summary>Gets the border thickness of a tab for a placement of the strip.</summary>
    /// <param name="placement">The strip placement.</param>
    /// <returns>The thickness, which leaves out the side that faces the content.</returns>
    private static Thickness GetBorder(Dock placement) => placement switch
    {
        Dock.Left => LeftBorder,
        Dock.Bottom => BottomBorder,
        Dock.Right => RightBorder,
        _ => TopBorder,
    };

    /// <summary>Creates the setters of a tab under the mouse: the highlighted background and border.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The setters.</returns>
    private static Setter[] CreateMouseOverSetters(ResourceDictionary dictionary) =>
    [
        new(Border.BackgroundProperty, dictionary[ItemMouseOverBackgroundKey], MainBorderName),
        new(Border.BorderBrushProperty, dictionary[ItemMouseOverBorderKey], MainBorderName),
    ];

    /// <summary>Creates the setters of a disabled tab: the faded header and the gray background and border.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes.</param>
    /// <returns>The setters.</returns>
    private static Setter[] CreateDisabledSetters(ResourceDictionary dictionary) =>
    [
        new(UIElement.OpacityProperty, DisabledOpacity, ContentPresenterName),
        new(Border.BackgroundProperty, dictionary[ItemDisabledBackgroundKey], MainBorderName),
        new(Border.BorderBrushProperty, dictionary[ItemDisabledBorderKey], MainBorderName),
    ];

    /// <summary>Creates the setters of a selected tab: it is raised over its neighbors and the border of the content, and its inner border shows.</summary>
    /// <param name="placement">The strip placement.</param>
    /// <returns>The setters.</returns>
    private static Setter[] CreateSelectedSetters(Dock placement)
    {
        var margin = ThemeParts.ParseThickness(placement switch
        {
            Dock.Left => LeftSelectedMargin,
            Dock.Bottom => BottomSelectedMargin,
            Dock.Right => RightSelectedMargin,
            _ => TopSelectedMargin,
        });
        return
        [
            new(Panel.ZIndexProperty, SelectedZIndex),
            new(FrameworkElement.MarginProperty, margin),
            new(UIElement.OpacityProperty, Opaque, InnerBorderName),
        ];
    }

    /// <summary>
    /// Creates a trigger that holds while a property of the tab has a value and the strip of its tab control has a placement. It sets the
    /// border thickness of the tab for the placement after the setters it is given.
    /// </summary>
    /// <param name="property">The property of the tab.</param>
    /// <param name="value">The value of the property.</param>
    /// <param name="placement">The strip placement.</param>
    /// <param name="border">The border thickness for the placement.</param>
    /// <param name="setters">The setters that come before the thickness.</param>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreatePlacementTrigger(DependencyProperty property, bool value, Dock placement, Thickness border, Setter[] setters)
    {
        var trigger = new MultiDataTrigger();
        trigger.Conditions.Add(new(new Binding { RelativeSource = new(RelativeSourceMode.Self), Path = new(property) }, value));
        trigger.Conditions.Add(new(ThemeParts.CreateAncestorBinding(typeof(TabControl), TabControl.TabStripPlacementProperty), placement));
        foreach (var setter in setters)
        {
            trigger.Setters.Add(setter);
        }

        trigger.Setters.Add(new Setter(Border.BorderThicknessProperty, border, InnerBorderName));
        trigger.Setters.Add(new Setter(Border.BorderThicknessProperty, border, MainBorderName));
        return trigger;
    }
}
