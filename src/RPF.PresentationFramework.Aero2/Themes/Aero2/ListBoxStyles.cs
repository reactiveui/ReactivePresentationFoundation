// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>The styles of the Aero2 theme dictionary for <see cref="ListBox"/> and <see cref="ListBoxItem"/>, and the brushes they use.</summary>
internal static class ListBoxStyles
{
    /// <summary>The name of the border of the templates of the list box and its item.</summary>
    internal const string BorderName = "Bd";

    /// <summary>The key of the border brush that the list box, the text box and the tree view share (U+0142).</summary>
    internal const string SharedBorderBrushKey = "ł";

    /// <summary>The color white.</summary>
    private const string White = "#FFFFFFFF";

    /// <summary>The color of the unused brushes U+0149 and U+014A.</summary>
    private const string Near = "#FFFCFCFC";

    /// <summary>The padding of the border of the template of the list box.</summary>
    private const double BoxPadding = 1;

    /// <summary>The padding of an item.</summary>
    private const string ItemPadding = "4,1";

    /// <summary>Gets the border brush that the list box, the text box and the tree view share (#FF828790).</summary>
    internal static SolidColorBrush SharedBorderBrush { get; } = ThemeParts.CreateBrush("#FF828790");

    /// <summary>Gets the background of a list box (U+0143).</summary>
    internal static SolidColorBrush ListBackground { get; } = ThemeParts.CreateBrush(White);

    /// <summary>Gets the border of a list box (U+0144).</summary>
    internal static SolidColorBrush ListBorder { get; } = ThemeParts.CreateBrush("#FFABADB3");

    /// <summary>Gets the background of a disabled list box (U+0147).</summary>
    internal static SolidColorBrush DisabledBackground { get; } = ThemeParts.CreateBrush(White);

    /// <summary>Gets the border of a disabled list box (U+0148).</summary>
    internal static SolidColorBrush DisabledBorder { get; } = ThemeParts.CreateBrush("#FFD9D9D9");

    /// <summary>Gets the background of an item under the mouse (U+014B).</summary>
    internal static SolidColorBrush ItemMouseOverBackground { get; } = ThemeParts.CreateBrush("#1F26A0DA");

    /// <summary>Gets the border of an item under the mouse (U+014C).</summary>
    internal static SolidColorBrush ItemMouseOverBorder { get; } = ThemeParts.CreateBrush("#A826A0DA");

    /// <summary>Gets the background of a selected item while the selection is active (U+014D).</summary>
    internal static SolidColorBrush ItemSelectedBackground { get; } = ThemeParts.CreateBrush("#3D26A0DA");

    /// <summary>Gets the border of a selected item while the selection is active (U+014E).</summary>
    internal static SolidColorBrush ItemSelectedBorder { get; } = ThemeParts.CreateBrush("#FF26A0DA");

    /// <summary>Gets the background of a selected item while the selection is inactive (U+014F).</summary>
    internal static SolidColorBrush ItemInactiveBackground { get; } = ThemeParts.CreateBrush("#3DDADADA");

    /// <summary>Gets the border of a selected item while the selection is inactive (U+0150).</summary>
    internal static SolidColorBrush ItemInactiveBorder { get; } = ThemeParts.CreateBrush("#FFDADADA");

    /// <summary>Adds the brushes and the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(SharedBorderBrushKey, SharedBorderBrush);
        dictionary.Add("Ń", ListBackground);
        dictionary.Add("ń", ListBorder);
        dictionary.Add("Ņ", ThemeParts.CreateBrush(White));
        dictionary.Add("ņ", ThemeParts.CreateBrush("#FF7EB4EA"));
        dictionary.Add("Ň", DisabledBackground);
        dictionary.Add("ň", DisabledBorder);
        dictionary.Add("ŉ", ThemeParts.CreateBrush(Near));
        dictionary.Add("Ŋ", ThemeParts.CreateBrush(Near));
        dictionary.Add("ŋ", ItemMouseOverBackground);
        dictionary.Add("Ō", ItemMouseOverBorder);
        dictionary.Add("ō", ItemSelectedBackground);
        dictionary.Add("Ŏ", ItemSelectedBorder);
        dictionary.Add("ŏ", ItemInactiveBackground);
        dictionary.Add("Ő", ItemInactiveBorder);
        dictionary.Add(typeof(ListBox), CreateListBoxStyle());
        dictionary.Add(typeof(ListBoxItem), CreateItemStyle());
    }

    /// <summary>Creates the style of a list box: a border around a scroll viewer that shows the items.</summary>
    /// <returns>The style.</returns>
    private static Style CreateListBoxStyle()
    {
        var style = new Style(typeof(ListBox));
        style.Setters.Add(new Setter(Control.BackgroundProperty, ListBackground));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, ListBorder));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.ControlTextBrush));
        style.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        style.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, true));
        style.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateListBoxTemplate()));
        return style;
    }

    /// <summary>Creates the template of a list box: the items in a scroll viewer, in a border; grouped items that are not virtualized scroll by pixel.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateListBoxTemplate()
    {
        var viewer = new FrameworkElementFactory(typeof(ScrollViewer));
        ThemeParts.TemplateBind(viewer, Control.PaddingProperty, Control.PaddingProperty);
        viewer.SetValue(UIElement.FocusableProperty, false);
        var items = new FrameworkElementFactory(typeof(ItemsPresenter));
        ThemeParts.TemplateBind(items, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        viewer.AppendChild(items);
        var border = new FrameworkElementFactory(typeof(Border), BorderName);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border.SetValue(Border.PaddingProperty, new Thickness(BoxPadding));
        border.AppendChild(viewer);
        var template = new ControlTemplate(typeof(ListBox)) { VisualTree = border };
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(Border.BackgroundProperty, DisabledBackground, BorderName),
            new Setter(Border.BorderBrushProperty, DisabledBorder, BorderName)));
        template.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(ItemsControl.IsGroupingProperty, true), new(VirtualizingPanel.IsVirtualizingWhenGroupingProperty, false)],
            new Setter(ScrollViewer.CanContentScrollProperty, false)));
        return template;
    }

    /// <summary>Creates the style of a list box item: its content in a border with padding, with the brushes of its states.</summary>
    /// <returns>The style.</returns>
    private static Style CreateItemStyle()
    {
        var style = new Style(typeof(ListBoxItem));
        style.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style.Setters.Add(new Setter(Control.PaddingProperty, ThemeParts.ParseThickness(ItemPadding)));
        style.Setters.Add(new Setter(
            Control.HorizontalContentAlignmentProperty,
            ThemeParts.CreateAncestorBinding(typeof(ItemsControl), Control.HorizontalContentAlignmentProperty)));
        style.Setters.Add(new Setter(
            Control.VerticalContentAlignmentProperty,
            ThemeParts.CreateAncestorBinding(typeof(ItemsControl), Control.VerticalContentAlignmentProperty)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, FocusVisualStyles.FocusVisual));
        style.Setters.Add(new Setter(Control.TemplateProperty, CreateItemTemplate()));
        return style;
    }

    /// <summary>Creates the template of a list box item: the content in a border that takes the brushes of the states.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateItemTemplate()
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        ThemeParts.TemplateBind(presenter, FrameworkElement.HorizontalAlignmentProperty, Control.HorizontalContentAlignmentProperty);
        ThemeParts.TemplateBind(presenter, FrameworkElement.VerticalAlignmentProperty, Control.VerticalContentAlignmentProperty);
        ThemeParts.TemplateBind(presenter, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        var border = new FrameworkElementFactory(typeof(Border), BorderName);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        border.AppendChild(presenter);
        var template = new ControlTemplate(typeof(ListBoxItem)) { VisualTree = border };
        template.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(UIElement.IsMouseOverProperty, true)],
            new Setter(Border.BackgroundProperty, ItemMouseOverBackground, BorderName),
            new Setter(Border.BorderBrushProperty, ItemMouseOverBorder, BorderName)));
        template.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(Selector.IsSelectionActiveProperty, false), new(ListBoxItem.IsSelectedProperty, true)],
            new Setter(Border.BackgroundProperty, ItemInactiveBackground, BorderName),
            new Setter(Border.BorderBrushProperty, ItemInactiveBorder, BorderName)));
        template.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(Selector.IsSelectionActiveProperty, true), new(ListBoxItem.IsSelectedProperty, true)],
            new Setter(Border.BackgroundProperty, ItemSelectedBackground, BorderName),
            new Setter(Border.BorderBrushProperty, ItemSelectedBorder, BorderName)));
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), BorderName)));
        return template;
    }
}
