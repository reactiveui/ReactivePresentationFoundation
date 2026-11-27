// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Keeps the selection when the viewing mode changes, and gives the composed viewers the look of the selection of the reader.</content>
public partial class FlowDocumentReader
{
    /// <summary>Gives the viewers that the reader composes its selection brush, selection opacity and inactive highlight setting.</summary>
    private void SyncSelectionAppearance()
    {
        var page = PageViewer;
        var scroll = ScrollViewer;
        page.SelectionBrush = SelectionBrush;
        page.SelectionOpacity = SelectionOpacity;
        page.IsInactiveSelectionHighlightEnabled = IsInactiveSelectionHighlightEnabled;
        scroll.SelectionBrush = SelectionBrush;
        scroll.SelectionOpacity = SelectionOpacity;
        scroll.IsInactiveSelectionHighlightEnabled = IsInactiveSelectionHighlightEnabled;
    }

    /// <summary>Reads the range that the visible viewer has selected.</summary>
    /// <returns>The start and the end of the selection, or null when no text is selected.</returns>
    private (int Start, int End)? CaptureSelection()
    {
        var selection = _active switch
        {
            ReaderScrollViewer => ScrollViewer.Selection,
            ReaderPageViewer => PageViewer.Selection,
            _ => null,
        };
        return selection is { IsEmpty: false } ? (selection.Start.Utf16Offset, selection.End.Utf16Offset) : null;
    }

    /// <summary>Selects a range in the visible viewer, which shows the document after the viewing mode changed.</summary>
    /// <param name="range">The start and the end of the selection, or null for no selection.</param>
    private void RestoreSelection((int Start, int End)? range)
    {
        var selection = _active is ReaderScrollViewer ? ScrollViewer.Selection : PageViewer.Selection;
        if (range is not { } kept || selection is null)
        {
            return;
        }

        // The scroll viewer selects in its own copy of the document, so the positions come from the document that the selection is in.
        var document = selection.Start.Document;
        selection.Select(TextPointer.FromTextOffset(document, kept.Start), TextPointer.FromTextOffset(document, kept.End));
    }
}
