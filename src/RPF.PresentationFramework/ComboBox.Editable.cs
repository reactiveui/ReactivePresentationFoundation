// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ComboBox.cs.
namespace System.Windows.Controls;

/// <content>Completes the text typed into the text box of an editable combo box with the text of the first matching item.</content>
public partial class ComboBox
{
    /// <summary>Stores the start of the selection of the text box before the last change, to tell typing from deleting.</summary>
    private int _textBoxSelectionStart;

    /// <summary>Stores whether the combo box itself changes the text or the selection, so that the change is not handled as input.</summary>
    private bool _isUpdatingText;

    /// <summary>Finds the first item whose text starts with a prefix.</summary>
    /// <param name="prefix">The prefix.</param>
    /// <param name="comparison">The comparison rules.</param>
    /// <returns>The index of the item, or -1.</returns>
    private int FindPrefixMatch(string prefix, StringComparison comparison)
    {
        for (var index = 0; index < Items.Count; index++)
        {
            if (IsEligibleItem(index) && GetItemText(Items[index]).StartsWith(prefix, comparison))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Remembers where the selection of the text box starts.</summary>
    /// <param name="sender">The text box.</param>
    /// <param name="args">The event data.</param>
    private void HandleEditorSelectionChanged(object sender, RoutedEventArgs args) => _textBoxSelectionStart = ((TextBox)sender).SelectionStart;

    /// <summary>Commits editable text changes, and completes the typed text with the text of the first matching item while text search is enabled.</summary>
    /// <param name="sender">The text editor.</param>
    /// <param name="args">The text change.</param>
    private void HandleEditorTextChanged(object? sender, TextChangedEventArgs args)
    {
        if (!IsEditable || _isUpdatingText || sender is not TextBox editor || Text == editor.Text)
        {
            return;
        }

        _isUpdatingText = true;
        try
        {
            var newText = editor.Text;
            if (IsTextSearchEnabled)
            {
                newText = SearchEditorText(editor, newText);
            }

            SetCurrentValue(TextProperty, newText);
        }
        finally
        {
            _isUpdatingText = false;
        }
    }

    /// <summary>Selects the item that matches the typed text and completes the text box with the rest of its text.</summary>
    /// <param name="editor">The text box.</param>
    /// <param name="newText">The text that was typed.</param>
    /// <returns>The text of the text box after the completion.</returns>
    private string SearchEditorText(TextBox editor, string newText)
    {
        var comparison = IsTextSearchCaseSensitive ? StringComparison.CurrentCulture : StringComparison.CurrentCultureIgnoreCase;
        var matchedIndex = newText.Length == 0 ? -1 : FindPrefixMatch(newText, comparison);
        if (matchedIndex >= 0)
        {
            var selectionStart = editor.SelectionStart;

            // Only typing at the end of the text completes it; deleting leaves the text as it is.
            if (selectionStart == newText.Length && selectionStart > _textBoxSelectionStart)
            {
                newText = CompleteEditorText(editor, newText, GetItemText(Items[matchedIndex]));
            }
        }

        if (matchedIndex != SelectedIndex)
        {
            SetCurrentValue(SelectedIndexProperty, matchedIndex);
        }

        return newText;
    }

    /// <summary>Replaces the typed text with the text of the matched item and selects the part the user did not type.</summary>
    /// <param name="editor">The text box.</param>
    /// <param name="typed">The text that was typed.</param>
    /// <param name="matched">The text of the matched item.</param>
    /// <returns>The new text of the text box.</returns>
    private string CompleteEditorText(TextBox editor, string typed, string matched)
    {
        var rest = Math.Max(0, matched.Length - typed.Length);
        var completed = ShouldPreserveUserEnteredPrefix ? string.Concat(typed, matched.AsSpan(matched.Length - rest)) : matched;
        editor.Text = completed;
        editor.Select(completed.Length - rest, rest);
        return completed;
    }
}
