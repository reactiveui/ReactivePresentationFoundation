// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The resources of the Aero2 theme dictionary for item presentation: the styles of <see cref="ItemsControl"/> and <see cref="GroupItem"/>,
/// and the data template of a <see cref="CollectionViewGroup"/>.
/// </summary>
internal static class ItemsStyles
{
    /// <summary>The name of the presenter of the header of a group item.</summary>
    internal const string HeaderPartName = "PART_Header";

    /// <summary>The name of the presenter of the items of a group item.</summary>
    internal const string ItemsPresenterName = "ItemsPresenter";

    /// <summary>The margin of the items of a group item, which indents them.</summary>
    private const string GroupItemsMargin = "5,0,0,0";

    /// <summary>Adds the resources to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(new DataTemplateKey(typeof(CollectionViewGroup)), CreateGroupTemplate());
        dictionary.Add(typeof(GroupItem), CreateGroupItemStyle());
        dictionary.Add(typeof(ItemsControl), CreateItemsControlStyle());
    }

    /// <summary>Creates the data template of a group: the name of the group, in the string format of the presenter.</summary>
    /// <returns>The data template.</returns>
    private static DataTemplate CreateGroupTemplate()
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(ContentPresenter.ContentProperty, new Binding(nameof(CollectionViewGroup.Name)));
        ThemeParts.TemplateBind(presenter, ContentPresenter.ContentStringFormatProperty, ContentPresenter.ContentStringFormatProperty);
        return new(typeof(CollectionViewGroup)) { VisualTree = presenter };
    }

    /// <summary>Creates the style of a group item: the header above the items, which are indented.</summary>
    /// <returns>The style.</returns>
    private static Style CreateGroupItemStyle()
    {
        var items = new FrameworkElementFactory(typeof(ItemsPresenter), ItemsPresenterName);
        items.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(GroupItemsMargin));
        var panel = new FrameworkElementFactory(typeof(StackPanel));
        panel.AppendChild(new(typeof(ContentPresenter), HeaderPartName));
        panel.AppendChild(items);
        var style = new Style(typeof(GroupItem));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(GroupItem)) { VisualTree = panel }));
        return style;
    }

    /// <summary>Creates the style of an items control: its items in a border that takes the background, border and padding of the control.</summary>
    /// <returns>The style.</returns>
    private static Style CreateItemsControlStyle()
    {
        var border = ThemeParts.CreateContentBorder();
        var items = new FrameworkElementFactory(typeof(ItemsPresenter));
        ThemeParts.TemplateBind(items, UIElement.SnapsToDevicePixelsProperty, UIElement.SnapsToDevicePixelsProperty);
        border.AppendChild(items);
        var style = new Style(typeof(ItemsControl));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(ItemsControl)) { VisualTree = border }));
        return style;
    }
}
