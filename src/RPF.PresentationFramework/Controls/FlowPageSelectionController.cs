// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using MS.Internal.Annotations.Component;

namespace MS.Internal.Documents;

/// <summary>
/// Selects text of the flow document that a paginated viewer shows. The viewer owns one controller; the selection itself belongs to the document
/// (<see cref="FlowPageSelection"/>) and is drawn by the column views of the pages, so the controller maps the pointer and the editing commands to it
/// and repaints only the columns that the old or the new selection touches.
/// </summary>
internal sealed partial class FlowPageSelectionController
{
    /// <summary>The default opacity of the selection.</summary>
    private const double DefaultOpacity = 0.4;

    /// <summary>The viewer that the controller selects in.</summary>
    private readonly DocumentViewerBase _viewer;

    /// <summary>The selection of the document that the controller listens to.</summary>
    private FlowPageSelection? _attached;

    /// <summary>The brush of the selection.</summary>
    private Brush? _brush = SystemColors.HighlightBrush;

    /// <summary>The opacity of the selection.</summary>
    private double _opacity = DefaultOpacity;

    /// <summary>Whether the selection is drawn without the focus.</summary>
    private bool _inactiveHighlight;

    /// <summary>Whether the document prints, which hides the selection and stops the pointer from changing it.</summary>
    private bool _printing;

    /// <summary>Initializes a new instance of the <see cref="FlowPageSelectionController"/> class.</summary>
    /// <param name="viewer">The viewer that shows the document.</param>
    internal FlowPageSelectionController(DocumentViewerBase viewer)
    {
        _viewer = viewer;
        viewer.IsKeyboardFocusWithinChanged += (_, _) => UpdateAppearance();
    }

    /// <summary>Gets the selection of the flow document that the viewer shows, or null when the viewer shows no flow document.</summary>
    internal FlowPageSelection? Page
    {
        get
        {
            var page = _viewer.Document is FlowDocument document ? document.PageSelection : null;
            if (!ReferenceEquals(page, _attached))
            {
                Attach(page);
            }

            return page;
        }
    }

    /// <summary>Gets the text selection of the document, or null when the viewer shows no flow document.</summary>
    internal TextSelection? Selection => Page?.Selection;

    /// <summary>Gets whether any text is selected.</summary>
    internal bool HasSelection => Page is { Length: > 0 };

    /// <summary>Gets the editing surface that the selection commands run on, or null when the viewer shows no flow document.</summary>
    internal ITextEditSurface? Surface => Page is null ? null : field ??= new PageSurface(this);

    /// <summary>Sets how the selection is drawn.</summary>
    /// <param name="brush">The selection brush.</param>
    /// <param name="opacity">The selection opacity.</param>
    /// <param name="inactiveHighlight">Whether the selection is drawn without the focus.</param>
    internal void SetAppearance(Brush? brush, double opacity, bool inactiveHighlight)
    {
        _brush = brush;
        _opacity = opacity;
        _inactiveHighlight = inactiveHighlight;
        UpdateAppearance();
    }

    /// <summary>Hides the selection while the document prints, and shows it again afterwards.</summary>
    /// <param name="printing">Whether the document prints.</param>
    internal void SetPrinting(bool printing)
    {
        _printing = printing;
        Page?.Suppress(printing);
    }

    /// <summary>Selects all text of the document.</summary>
    internal void SelectAll() => Page?.Select(0, Page.TextLength);

    /// <summary>Copies the selected text to the clipboard in the formats that a rich text box copies.</summary>
    internal void Copy()
    {
        if (Page is not { Length: > 0 } page)
        {
            return;
        }

        Clipboard.SetDataObject(RichDocumentFormats.CopySelection(page.Selection));
    }

    /// <summary>Pushes the brush, the opacity and the focus state of the viewer to the selection that the pages draw.</summary>
    internal void UpdateAppearance() => Page?.SetAppearance(_brush, _opacity, _viewer.IsKeyboardFocusWithin || _inactiveHighlight);

    /// <summary>Brings the page of the caret into view when it is not.</summary>
    internal void RevealCaret()
    {
        if (Page is not { } page || _viewer.Document is not FlowDocument document || ((IDocumentPaginatorSource)document).DocumentPaginator is not DynamicDocumentPaginator paginator)
        {
            return;
        }

        var number = paginator.GetPageNumber(TextPointer.FromTextOffset(document, page.Caret));
        foreach (var view in _viewer.PageViews)
        {
            if (view.PageNumber == number && view.DocumentPage != DocumentPage.Missing)
            {
                return;
            }
        }

        _viewer.GoToPage(number + 1);
    }

    /// <summary>Starts listening to the selection of another document.</summary>
    /// <param name="page">The selection of the document, or null.</param>
    private void Attach(FlowPageSelection? page)
    {
        if (_attached is { } old)
        {
            old.RangeChanged -= OnRangeChanged;
            old.AppearanceChanged -= OnAppearanceChanged;
        }

        _attached = page;
        if (page is null)
        {
            return;
        }

        page.RangeChanged += OnRangeChanged;
        page.AppearanceChanged += OnAppearanceChanged;
        UpdateAppearance();
        page.Suppress(_printing);
    }

    /// <summary>Draws the columns that the old or the new range of the selection touches.</summary>
    /// <param name="sender">The selection.</param>
    /// <param name="e">The old and the new range.</param>
    private void OnRangeChanged(object? sender, FlowPageSelectionRangeEventArgs e) => InvalidateColumns(e.OldStart, e.OldEnd, e.NewStart, e.NewEnd);

    /// <summary>Draws the columns that two ranges of the text touch.</summary>
    /// <param name="oldStart">The start of the first range.</param>
    /// <param name="oldEnd">The end of the first range.</param>
    /// <param name="newStart">The start of the second range.</param>
    /// <param name="newEnd">The end of the second range.</param>
    private void InvalidateColumns(int oldStart, int oldEnd, int newStart, int newEnd)
    {
        List<RichTextBox> boxes = [];
        HighlightSurfaces.Collect(_viewer, boxes);
        foreach (var box in boxes)
        {
            if (ReferenceEquals(box.PageSelection, _attached) && (box.TouchesColumn(oldStart, oldEnd) || box.TouchesColumn(newStart, newEnd)))
            {
                box.InvalidateHighlights();
            }
        }
    }

    /// <summary>Draws the columns that the selection touches, after the way it is drawn changed.</summary>
    /// <param name="sender">The selection.</param>
    /// <param name="e">The event data.</param>
    private void OnAppearanceChanged(object? sender, EventArgs e)
    {
        if (_attached is not { } page)
        {
            return;
        }

        InvalidateColumns(page.Start, page.End, page.Start, page.End);
    }
}
