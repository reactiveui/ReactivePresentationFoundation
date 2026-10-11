// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonComboBox.cs.
using System.Globalization;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Holds the search of the first gallery for the text, with the completion of the text the user types.</content>
public partial class RibbonComboBox
{
    /// <summary>Highlights the item of the first gallery that matches the text typed in the text box, or set as the text.</summary>
    /// <param name="sender">The text box.</param>
    /// <param name="e">The event data.</param>
    private void OnEditableTextBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        // A combo box that is not editable has nothing to do.
        if (!IsEditable)
        {
            return;
        }

        TextUpdated(EditableTextBoxSite.Text, true);
    }

    /// <summary>Remembers where the selection of the text box starts, which tells whether the user is typing or deleting.</summary>
    /// <param name="sender">The text box.</param>
    /// <param name="e">The event data.</param>
    private void OnEditableTextBoxSelectionChanged(object sender, RoutedEventArgs e) => _textBoxSelectionStart = EditableTextBoxSite.SelectionStart;

    /// <summary>
    /// Searches the first gallery for an item that matches new text, when text search is on: a prefix of the text the user types, and exactly the
    /// text that was set as the text of the combo box. The matching item is highlighted. The text and the text box are updated to match.
    /// </summary>
    /// <param name="newText">The new text.</param>
    /// <param name="textBoxUpdated">True when the text box changed, false when the text of the combo box was set.</param>
    private void TextUpdated(string newText, bool textBoxUpdated)
    {
        // Only a change from the outside is processed, not one this class makes.
        if (UpdatingText || UpdatingSelectedItem || UpdatingHighlightedItem)
        {
            return;
        }

        try
        {
            // The flag keeps this method from running again for the changes it makes.
            UpdatingText = true;
            if (IsTextSearchEnabled && _firstGallery is not null)
            {
                newText = SearchGallery(newText, textBoxUpdated);
            }

            // The text of the combo box follows the text box, and the text box follows the text of the combo box.
            if (textBoxUpdated)
            {
                SetValue(TextProperty, newText);
            }
            else
            {
                EditableTextBoxSite?.Text = newText;
            }
        }
        finally
        {
            UpdatingText = false;
        }
    }

    /// <summary>Finds the item of the first gallery that matches text, highlights it, and completes the text the user typed.</summary>
    /// <param name="newText">The text.</param>
    /// <param name="textBoxUpdated">True when the text box changed, which accepts a partial match; false requires an exact match.</param>
    /// <returns>The text the combo box takes: the text of the matching item when it completed what the user typed, else the given text.</returns>
    private string SearchGallery(string newText, bool textBoxUpdated)
    {
        var matchedItem = TextSearchInternal.FindMatchingPrefix(_firstGallery, newText, true, out var matchedGalleryCategory);
        if (matchedItem is null)
        {
            return newText;
        }

        if (textBoxUpdated)
        {
            // A partial match completes the text when the user is typing at the end of the text.
            newText = CompleteTypedText(newText, matchedGalleryCategory, matchedItem);
        }
        else if (CultureInfo.CurrentCulture.CompareInfo.Compare(newText, TextSearchInternal.GetPrimaryTextFromItem(matchedGalleryCategory, matchedItem, true), CompareOptions.None) != 0)
        {
            // Setting the text needs an exact match, and the strings differ.
            matchedItem = null;
        }

        if (!ReferenceEquals(matchedItem, _firstGallery.HighlightedItem))
        {
            HighlightMatch(matchedGalleryCategory, matchedItem);
        }

        return newText;
    }

    /// <summary>
    /// Replaces the text the user typed with the text of the item that matched it, and selects the part the user did not type, when the selection
    /// is at the end of the text and moved forward.
    /// </summary>
    /// <param name="newText">The text the user typed.</param>
    /// <param name="matchedGalleryCategory">The category of the item.</param>
    /// <param name="matchedItem">The item.</param>
    /// <returns>The text of the item when the text was completed, else the given text.</returns>
    private string CompleteTypedText(string newText, ItemsControl matchedGalleryCategory, object matchedItem)
    {
        var selectionStart = EditableTextBoxSite.SelectionStart;
        if (selectionStart != newText.Length || selectionStart <= _textBoxSelectionStart)
        {
            return newText;
        }

        var matchedText = TextSearchInternal.GetPrimaryTextFromItem(matchedGalleryCategory, matchedItem, true);

        // WPF waits for a text composition to complete, and replaces the text later when an input method is typing: RPF has no composition.
        UpdateTextBox(matchedText, newText);
        return matchedText;
    }

    /// <summary>Replaces the text of the text box with the text of the matching item and selects the part beyond what the user typed.</summary>
    /// <param name="matchedText">The text of the item.</param>
    /// <param name="newText">The text the user typed.</param>
    private void UpdateTextBox(string matchedText, string newText)
    {
        EditableTextBoxSite.Text = matchedText;
        EditableTextBoxSite.SelectionStart = newText.Length;
        EditableTextBoxSite.SelectionLength = matchedText.Length - newText.Length;
    }

    /// <summary>Highlights an item of the first gallery, and scrolls it into view, for the text that matched it.</summary>
    /// <param name="matchedGalleryCategory">The category of the item.</param>
    /// <param name="matchedItem">The item; null to clear the highlight.</param>
    private void HighlightMatch(ItemsControl matchedGalleryCategory, object matchedItem)
    {
        // The selection of the gallery is put aside for this session of editing.
        CacheSelectedItem();
        try
        {
            // The command of the gallery runs for a highlight only while the drop down is open.
            _firstGallery.ShouldExecuteCommand = IsDropDownOpen;
            if (matchedGalleryCategory is not null
                && matchedItem is not null
                && matchedGalleryCategory.ItemContainerGenerator.ContainerFromItem(matchedItem) is RibbonGalleryItem galleryItem)
            {
                galleryItem.IsHighlighted = true;
            }
            else
            {
                _firstGallery.HighlightedItem = matchedItem;
            }
        }
        finally
        {
            _firstGallery.ShouldExecuteCommand = true;
        }

        _firstGallery.ScrollIntoView(matchedItem);
    }
}
