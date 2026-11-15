// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Builds and prepares the combo boxes of the tests, and reaches into them.</summary>
internal static class RibbonComboBoxScene
{
    /// <summary>The width of the window a combo box is shown in.</summary>
    internal const double WindowWidth = 500;

    /// <summary>The height of the window a combo box is shown in.</summary>
    internal const double WindowHeight = 400;

    /// <summary>The width of the selection box of the combo boxes of the tests.</summary>
    internal const double SelectionWidth = 100;

    /// <summary>The binding flags of the internal members.</summary>
    private const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>Creates a combo box whose first gallery has categories of text items.</summary>
    /// <param name="editable">Whether the combo box is editable.</param>
    /// <param name="categories">The items of each category.</param>
    /// <returns>The combo box, whose template is not applied.</returns>
    internal static RibbonComboBox Create(bool editable, params string[][] categories)
    {
        var comboBox = new RibbonComboBox { IsEditable = editable, SelectionBoxWidth = SelectionWidth };
        var gallery = new RibbonGallery();
        for (var index = 0; index < categories.Length; index++)
        {
            var category = new RibbonGalleryCategory { Header = $"Category {index}" };
            foreach (var text in categories[index])
            {
                _ = category.Items.Add(text);
            }

            _ = gallery.Items.Add(category);
        }

        _ = comboBox.Items.Add(gallery);
        return comboBox;
    }

    /// <summary>Activates the default style of a combo box, applies its template and lays it out.</summary>
    /// <param name="comboBox">The combo box.</param>
    /// <returns>The same combo box.</returns>
    internal static RibbonComboBox Prepare(RibbonComboBox comboBox)
    {
        comboBox.UpdateDefaultStyle();
        _ = comboBox.ApplyTemplate();
        comboBox.Measure(new(WindowWidth, WindowHeight));
        comboBox.Arrange(new(0, 0, WindowWidth, WindowHeight));
        return comboBox;
    }

    /// <summary>Shows a combo box in a window and waits for the layout.</summary>
    /// <param name="comboBox">The combo box.</param>
    /// <returns>The window.</returns>
    internal static Window Show(RibbonComboBox comboBox)
    {
        var window = new Window { Content = comboBox, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        RibbonMenuScene.Pump();
        return window;
    }

    /// <summary>Gets the first gallery the combo box found.</summary>
    /// <param name="comboBox">The combo box.</param>
    /// <returns>The gallery, or null.</returns>
    internal static RibbonGallery? FirstGallery(RibbonComboBox comboBox) => (RibbonGallery?)typeof(RibbonComboBox).GetProperty(nameof(FirstGallery), Internal)!.GetValue(comboBox);

    /// <summary>Gets the text box of the template of an editable combo box.</summary>
    /// <param name="comboBox">The combo box.</param>
    /// <returns>The text box, or null.</returns>
    internal static TextBox? TextBox(RibbonComboBox comboBox) => (TextBox?)typeof(RibbonComboBox).GetProperty("EditableTextBoxSite", Internal)!.GetValue(comboBox);

    /// <summary>Tells whether the selection of the gallery is put aside.</summary>
    /// <param name="comboBox">The combo box.</param>
    /// <returns>True when it is.</returns>
    internal static bool IsSelectedItemCached(RibbonComboBox comboBox) => (bool)typeof(RibbonComboBox).GetProperty(nameof(IsSelectedItemCached), Internal)!.GetValue(comboBox)!;

    /// <summary>Finds a named element of the template of a control.</summary>
    /// <typeparam name="T">The type of the element.</typeparam>
    /// <param name="control">The control.</param>
    /// <param name="name">The name of the element.</param>
    /// <returns>The element.</returns>
    internal static T Find<T>(Control control, string name)
        where T : FrameworkElement => (T)control.Template!.FindName(name, control)!;

    /// <summary>Gets the container of an item of a category of the first gallery.</summary>
    /// <param name="gallery">The gallery.</param>
    /// <param name="category">The index of the category.</param>
    /// <param name="item">The index of the item.</param>
    /// <returns>The container.</returns>
    internal static RibbonGalleryItem Container(RibbonGallery gallery, int category, int item)
    {
        var galleryCategory = (RibbonGalleryCategory)gallery.ItemContainerGenerator.ContainerFromIndex(category)!;
        return (RibbonGalleryItem)galleryCategory.ItemContainerGenerator.ContainerFromIndex(item)!;
    }

    /// <summary>Sets the highlighted item of a gallery, which only the ribbon can do.</summary>
    /// <param name="gallery">The gallery.</param>
    /// <param name="item">The item; null for none.</param>
    internal static void Highlight(RibbonGallery gallery, object? item) => typeof(RibbonGallery).GetProperty(nameof(RibbonGallery.HighlightedItem))!.GetSetMethod(true)!.Invoke(gallery, [item]);

    /// <summary>Runs the search for text that the combo box does when the text of its text box changed, with the selection of the text box as it is now.</summary>
    /// <param name="comboBox">The combo box.</param>
    /// <param name="text">The text of the text box.</param>
    /// <param name="previousSelectionStart">The start of the selection the combo box knew before.</param>
    internal static void UpdateText(RibbonComboBox comboBox, string text, int previousSelectionStart)
    {
        typeof(RibbonComboBox).GetField("_textBoxSelectionStart", Internal)!.SetValue(comboBox, previousSelectionStart);
        _ = typeof(RibbonComboBox).GetMethod("TextUpdated", Internal)!.Invoke(comboBox, [text, true]);
    }

    /// <summary>Gets the item of a category of the first gallery.</summary>
    /// <param name="gallery">The gallery.</param>
    /// <param name="category">The index of the category.</param>
    /// <param name="item">The index of the item.</param>
    /// <returns>The item.</returns>
    internal static object Item(RibbonGallery gallery, int category, int item) => ((RibbonGalleryCategory)gallery.Items[category]).Items[item];
}
