// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonComboBox.cs.
using System.Text;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Holds the selection and the highlight of the first gallery, and the text and the selection box that follow them.</content>
public partial class RibbonComboBox
{
    /// <summary>The offsets of the matrix that mirrors a picture: the horizontal scale.</summary>
    private const double MirrorScale = -1.0;

    /// <summary>Replaces an item that is a content control with its content, and the template and the format with its own.</summary>
    /// <param name="item">The item.</param>
    /// <param name="itemTemplate">The template of the category of the item.</param>
    /// <param name="stringFormat">The format of the category of the item.</param>
    /// <returns>The item, the template and the format to show.</returns>
    private static (object Item, DataTemplate Template, string Format) UnwrapContentControl(object item, DataTemplate itemTemplate, string stringFormat) =>
        item is ContentControl contentControl ? (contentControl.Content, contentControl.ContentTemplate, contentControl.ContentStringFormat) : (item, itemTemplate, stringFormat);

    /// <summary>Finds the text in an element: the text of a text block, or the text of the children, or of a text element.</summary>
    /// <param name="d">The element.</param>
    /// <returns>The text.</returns>
    private static string ExtractString(DependencyObject d)
    {
        if (d is TextBlock text)
        {
            return text.Text;
        }

        if (d is not Visual visual)
        {
            return d is TextElement textElement ? textElement.ContentStart?.GetTextInRun(LogicalDirection.Forward) ?? string.Empty : string.Empty;
        }

        var builder = new StringBuilder();
        var count = VisualTreeHelper.GetChildrenCount(visual);
        for (var i = 0; i < count; i++)
        {
            _ = builder.Append(ExtractString(VisualTreeHelper.GetChild(visual, i)));
        }

        return builder.ToString();
    }

    /// <summary>Takes the text of the selected item of the first gallery, which also updates the text box and the selection box.</summary>
    private void SelectedItemUpdated()
    {
        try
        {
            UpdatingSelectedItem = true;

            // A selection that came from the text or the text box does not change the text: TextUpdated does.
            if (!UpdatingText)
            {
                var text = string.Empty;
                if (_firstGallery?.SelectedCategory is { } selectedCategory)
                {
                    text = TextSearchInternal.GetPrimaryTextFromItem(selectedCategory, SelectedItem, true);
                    _firstGallery.ScrollIntoView(SelectedItem);
                }

                // Without a selected category there is no selected item, and the text is empty.
                if (!string.Equals(Text, text, StringComparison.Ordinal))
                {
                    SetValue(TextProperty, text);
                }
            }

            Update();
        }
        finally
        {
            UpdatingSelectedItem = false;
        }
    }

    /// <summary>Takes the text of the highlighted item of the first gallery, which also updates the text box and the selection box.</summary>
    private void HighlightedItemUpdated()
    {
        try
        {
            UpdatingHighlightedItem = true;

            // A highlight that came from the text or the text box does not change the text: TextUpdated does.
            if (!UpdatingText)
            {
                var text = string.Empty;
                if (_firstGallery?.HighlightedCategory is { } highlightedCategory)
                {
                    text = TextSearchInternal.GetPrimaryTextFromItem(highlightedCategory, HighlightedItem, true);
                    _firstGallery.ScrollIntoView(HighlightedItem);
                }

                // Without a highlighted category there is no highlighted item, and the text is empty.
                if (!string.Equals(Text, text, StringComparison.Ordinal))
                {
                    SetValue(TextProperty, text);
                }
            }

            Update();
        }
        finally
        {
            UpdatingHighlightedItem = false;
        }
    }

    /// <summary>Updates the text box of an editable combo box, or the selection box of one that is not editable.</summary>
    private void Update()
    {
        if (IsEditable)
        {
            UpdateEditableTextBox();
        }
        else
        {
            UpdateSelectionBoxItem();
        }
    }

    /// <summary>Gives the text box the text of the combo box.</summary>
    private void UpdateEditableTextBox()
    {
        if (UpdatingText)
        {
            return;
        }

        try
        {
            UpdatingText = true;
            var text = Text;
            if (EditableTextBoxSite is null || string.Equals(EditableTextBoxSite.Text, text, StringComparison.Ordinal))
            {
                return;
            }

            EditableTextBoxSite.Text = text;
            EditableTextBoxSite.SelectAll();
        }
        finally
        {
            UpdatingText = false;
        }
    }

    /// <summary>
    /// Gives the selection box the highlighted item, or else the selected item. It runs when the selection changes, when the combo box becomes
    /// editable or not, and when the template is applied, in case the selection was set before the combo box was measured.
    /// </summary>
    private void UpdateSelectionBoxItem()
    {
        var isHighlightedItem = HighlightedItem is not null;
        var item = isHighlightedItem ? HighlightedItem : SelectedItem;
        var (itemTemplate, itemTemplateSelector, stringFormat) = GetCategoryTemplates(isHighlightedItem);

        // An item that is a content control shows its content instead, which handles the container that holds the item.
        (item, itemTemplate, stringFormat) = UnwrapContentControl(item, itemTemplate, stringFormat);
        _clonedElement?.LayoutUpdated -= CloneLayoutUpdated;
        _clonedElement = null;
        if (itemTemplate is null && itemTemplateSelector is null && stringFormat is null && item is DependencyObject logicalElement)
        {
            (item, itemTemplate) = CreateSelectionBoxContent(logicalElement);
        }

        SelectionBoxItem = item ?? string.Empty;

        // A missing item is shown as empty text.
        SelectionBoxItemTemplate = item is null ? StringContentTemplate : itemTemplate;
        SelectionBoxItemTemplateSelector = itemTemplateSelector;
        SelectionBoxItemStringFormat = stringFormat;
    }

    /// <summary>Gets the template, the selector and the format of the category of the highlighted item or of the selected item.</summary>
    /// <param name="isHighlightedItem">True for the category of the highlighted item, false for the one of the selected item.</param>
    /// <returns>The template, the selector and the format; none without a category.</returns>
    private (DataTemplate Template, DataTemplateSelector Selector, string Format) GetCategoryTemplates(bool isHighlightedItem)
    {
        var category = isHighlightedItem ? _firstGallery?.HighlightedCategory : _firstGallery?.SelectedCategory;
        return category is null ? default : (category.ItemTemplate, category.ItemTemplateSelector, category.ItemStringFormat);
    }

    /// <summary>
    /// Creates what the selection box shows for an item that is an element, which already belongs to the tree in the drop down and cannot be shown
    /// twice: a picture of it when it is a UI element, else the text found in it.
    /// </summary>
    /// <param name="logicalElement">The item.</param>
    /// <returns>The item to show and its template.</returns>
    private (object Item, DataTemplate Template) CreateSelectionBoxContent(DependencyObject logicalElement)
    {
        _clonedElement = logicalElement as UIElement;
        if (_clonedElement is null)
        {
            return (ExtractString(logicalElement), StringContentTemplate);
        }

        var visualBrush = new VisualBrush(_clonedElement)
        {
            Stretch = Stretch.None,

            // The position and the size of the content.
            ViewboxUnits = BrushMappingMode.Absolute,
            Viewbox = new(_clonedElement.RenderSize),

            // The position and the size of the tile.
            ViewportUnits = BrushMappingMode.Absolute,
            Viewport = new(_clonedElement.RenderSize),
        };

        // The picture is mirrored when the flow direction of the element differs from the one of the combo box, or from the one of its parent, but
        // not when it differs from both, because the two mirrors cancel out.
        var elementFlowDirection = (FlowDirection)_clonedElement.GetValue(FlowDirectionProperty);
        var parent = VisualTreeHelper.GetParent(_clonedElement);
        var parentFlowDirection = parent is null ? FlowDirection : (FlowDirection)parent.GetValue(FlowDirectionProperty);
        if ((elementFlowDirection != FlowDirection) != (elementFlowDirection != parentFlowDirection))
        {
            visualBrush.Transform = new MatrixTransform(new(MirrorScale, 0.0, 0.0, 1.0, _clonedElement.RenderSize.Width, 0.0));
        }

        _clonedElement.LayoutUpdated += CloneLayoutUpdated;
        return (new Rectangle { Fill = visualBrush, Width = _clonedElement.RenderSize.Width, Height = _clonedElement.RenderSize.Height }, null);
    }

    /// <summary>Makes the picture of the selected element as large as the element.</summary>
    /// <param name="sender">The element.</param>
    /// <param name="e">The event data.</param>
    private void CloneLayoutUpdated(object sender, EventArgs e)
    {
        if (SelectionBoxItem is not Rectangle { Fill: VisualBrush visualBrush } rectangle)
        {
            return;
        }

        rectangle.Width = _clonedElement.RenderSize.Width;
        rectangle.Height = _clonedElement.RenderSize.Height;
        visualBrush.Viewbox = new(_clonedElement.RenderSize);
        visualBrush.Viewport = new(_clonedElement.RenderSize);
    }
}
