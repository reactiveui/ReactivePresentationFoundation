// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Builds and lays out the galleries of the tests, and reaches into them.</summary>
internal static class RibbonGalleryScene
{
    /// <summary>The width of an item.</summary>
    internal const double ItemWidth = 40;

    /// <summary>The height of an item.</summary>
    internal const double ItemHeight = 20;

    /// <summary>Creates a gallery of categories that hold items of a fixed size.</summary>
    /// <param name="itemCounts">The number of items of each category.</param>
    /// <returns>The gallery; its categories have the headers Category 0, Category 1 and so on and its items the tag 0.0, 0.1 and so on.</returns>
    internal static RibbonGallery CreateGallery(params int[] itemCounts)
    {
        var gallery = new RibbonGallery();
        for (var category = 0; category < itemCounts.Length; category++)
        {
            _ = gallery.Items.Add(CreateCategory(category, itemCounts[category]));
        }

        return gallery;
    }

    /// <summary>Creates a category of items of a fixed size.</summary>
    /// <param name="index">The index of the category.</param>
    /// <param name="itemCount">The number of items.</param>
    /// <returns>The category.</returns>
    internal static RibbonGalleryCategory CreateCategory(int index, int itemCount)
    {
        var category = new RibbonGalleryCategory { Header = string.Create(CultureInfo.InvariantCulture, $"Category {index}") };
        for (var item = 0; item < itemCount; item++)
        {
            _ = category.Items.Add(CreateItem(index, item));
        }

        return category;
    }

    /// <summary>Creates an item of a minimal size, which it keeps because it has no content.</summary>
    /// <param name="category">The index of the category.</param>
    /// <param name="index">The index of the item.</param>
    /// <returns>The item.</returns>
    internal static RibbonGalleryItem CreateItem(int category, int index) => new()
    {
        MinWidth = ItemWidth,
        MinHeight = ItemHeight,
        Tag = string.Create(CultureInfo.InvariantCulture, $"{category}.{index}"),
    };

    /// <summary>Applies the template of a gallery and lays it out.</summary>
    /// <param name="gallery">The gallery.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    internal static void Layout(RibbonGallery gallery, double width, double height)
    {
        gallery.UpdateDefaultStyle();
        _ = gallery.ApplyTemplate();
        gallery.Measure(new(width, height));
        gallery.Arrange(new(0, 0, width, height));
    }

    /// <summary>Lays a gallery out again after something changed.</summary>
    /// <param name="gallery">The gallery.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    internal static void Relayout(RibbonGallery gallery, double width, double height)
    {
        InvalidateTree(gallery);
        gallery.Measure(new(width, height));
        gallery.Arrange(new(0, 0, width, height));
    }

    /// <summary>Invalidates the measure of an element and of everything below it, so that the next layout measures all of it again.</summary>
    /// <param name="root">The element.</param>
    internal static void InvalidateTree(DependencyObject root)
    {
        (root as UIElement)?.InvalidateMeasure();
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            InvalidateTree(VisualTreeHelper.GetChild(root, index));
        }
    }

    /// <summary>Finds the first descendant of a type in the visual tree.</summary>
    /// <typeparam name="T">The type.</typeparam>
    /// <param name="root">The root.</param>
    /// <returns>The descendant; throws when there is none.</returns>
    internal static T FindDescendant<T>(DependencyObject root)
        where T : DependencyObject => TryFindDescendant<T>(root) ?? throw new InvalidOperationException($"{typeof(T).Name} not found.");

    /// <summary>Finds the first descendant of a type in the visual tree.</summary>
    /// <typeparam name="T">The type.</typeparam>
    /// <param name="root">The root.</param>
    /// <returns>The descendant; null when there is none.</returns>
    internal static T? TryFindDescendant<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is T found)
            {
                return found;
            }

            var inner = TryFindDescendant<T>(child);
            if (inner is not null)
            {
                return inner;
            }
        }

        return null;
    }

    /// <summary>Gets the first child of a panel as an item.</summary>
    /// <param name="panel">The panel.</param>
    /// <returns>The item.</returns>
    internal static RibbonGalleryItem ItemAt0(Panel panel) => (RibbonGalleryItem)panel.Children[0];

    /// <summary>Gets the container of an item of a category.</summary>
    /// <param name="category">The category.</param>
    /// <param name="index">The index of the item.</param>
    /// <returns>The container.</returns>
    internal static RibbonGalleryItem ItemAt(RibbonGalleryCategory category, int index) => (RibbonGalleryItem)category.ItemContainerGenerator.ContainerFromIndex(index)!;

    /// <summary>Gets the category container of an item of a gallery.</summary>
    /// <param name="gallery">The gallery.</param>
    /// <param name="index">The index of the category.</param>
    /// <returns>The category.</returns>
    internal static RibbonGalleryCategory CategoryAt(RibbonGallery gallery, int index) => (RibbonGalleryCategory)gallery.ItemContainerGenerator.ContainerFromIndex(index)!;

    /// <summary>Reads a property of an object that is not public.</summary>
    /// <typeparam name="T">The type of the property.</typeparam>
    /// <param name="instance">The object.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    internal static T Read<T>(object instance, string name) =>
        (T)instance.GetType().GetProperty(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)!.GetValue(instance)!;

    /// <summary>Reads a property that an object implements explicitly.</summary>
    /// <typeparam name="T">The type of the property.</typeparam>
    /// <param name="instance">The object.</param>
    /// <param name="name">The full name of the property, with the name of the interface.</param>
    /// <returns>The value; null when the property has none.</returns>
    internal static T? ReadExplicit<T>(object instance, string name)
        where T : class => (T?)instance.GetType().GetProperty(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(instance);

    /// <summary>Writes a property of an object that is not public.</summary>
    /// <param name="instance">The object.</param>
    /// <param name="name">The name of the property.</param>
    /// <param name="value">The value.</param>
    internal static void Write(object instance, string name, object value) =>
        instance.GetType().GetProperty(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)!.GetSetMethod(true)!.Invoke(instance, [value]);
}
