// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Controls;
using System.Windows.Documents;
using MS.Internal.Annotations.Component;

namespace MS.Internal.Documents;

/// <content>The editing surface of the selection, which the shared selection commands of the text controls run on.</content>
internal sealed partial class FlowPageSelectionController
{
    /// <summary>The height of a line, as a multiple of the font size, that is used to count the lines of a page.</summary>
    private const double LineHeightRatio = 1.2;

    /// <summary>Finds the text view that lays out the caret, which works out the movements by line, word end and line end for the whole document.</summary>
    /// <param name="page">The selection of the document.</param>
    /// <returns>The view, or null when no page is shown.</returns>
    private RichTextBox? FindDriver(FlowPageSelection page)
    {
        List<RichTextBox> boxes = [];
        HighlightSurfaces.Collect(_viewer, boxes);
        RichTextBox? first = null;
        foreach (var box in boxes)
        {
            if (!ReferenceEquals(box.PageSelection, page))
            {
                continue;
            }

            first ??= box;
            if (box.TouchesColumn(page.Caret, page.Caret + 1))
            {
                return box.SelectionHost;
            }
        }

        return first?.SelectionHost;
    }

    /// <summary>Puts the selection into a text view that lays out the document, to move it there.</summary>
    /// <param name="surface">Receives the editing surface of the view.</param>
    /// <returns>Whether a view is shown.</returns>
    private bool TryGetDriver([NotNullWhen(true)] out ITextEditSurface? surface)
    {
        surface = null;
        if (Page is not { } page || FindDriver(page) is not { } box)
        {
            return false;
        }

        box.SelectRange(page.Anchor, page.Caret);
        surface = box.EditSurface;
        return surface is not null;
    }

    /// <summary>Takes over the selection that a text view moved.</summary>
    /// <param name="surface">The editing surface of the view.</param>
    private void Adopt(ITextEditSurface surface)
    {
        Page?.Select(surface.Anchor, surface.Caret);
        RevealCaret();
    }

    /// <summary>The editing surface of a viewer of a flow document: a selection that cannot be edited and shows no caret.</summary>
    /// <param name="owner">The controller of the viewer.</param>
    private sealed class PageSurface(FlowPageSelectionController owner) : ITextEditSurface
    {
        /// <inheritdoc/>
        public bool IsEnabled => owner._viewer.IsEnabled && !owner._printing && owner.Page is not null;

        /// <inheritdoc/>
        public bool IsReadOnly => true;

        /// <inheritdoc/>
        public bool IsReadOnlyCaretVisible => false;

        /// <inheritdoc/>
        public bool AcceptsReturn => false;

        /// <inheritdoc/>
        public bool AcceptsTab => false;

        /// <inheritdoc/>
        public bool IsRightToLeft => owner._viewer.FlowDirection == FlowDirection.RightToLeft;

        /// <inheritdoc/>
        public string Text => owner.Page?.Text ?? string.Empty;

        /// <inheritdoc/>
        public int Anchor => owner.Page?.Anchor ?? 0;

        /// <inheritdoc/>
        public int Caret => owner.Page?.Caret ?? 0;

        /// <inheritdoc/>
        public int PageLineCount
        {
            get
            {
                var views = owner._viewer.PageViews;
                var height = views.Count > 0 ? views[0].ActualHeight : 0;
                return Math.Max(1, (int)(height / (owner._viewer.FontSize * LineHeightRatio)));
            }
        }

        /// <inheritdoc/>
        public void MoveCaret(int position, bool extend)
        {
            if (owner.Page is not { } page)
            {
                return;
            }

            page.Select(extend ? page.Anchor : position, position);
            owner.RevealCaret();
        }

        /// <inheritdoc/>
        public void MoveByCharacter(bool forward, bool extend)
        {
            if (!owner.TryGetDriver(out var surface))
            {
                return;
            }

            surface.MoveByCharacter(forward, extend);
            owner.Adopt(surface);
        }

        /// <inheritdoc/>
        public void MoveToLineEdge(bool end, bool extend)
        {
            if (!owner.TryGetDriver(out var surface))
            {
                return;
            }

            surface.MoveToLineEdge(end, extend);
            owner.Adopt(surface);
        }

        /// <inheritdoc/>
        public void MoveByLines(int lines, bool extend)
        {
            if (!owner.TryGetDriver(out var surface))
            {
                return;
            }

            surface.MoveByLines(lines, extend);
            owner.Adopt(surface);
        }

        /// <inheritdoc/>
        public void DeleteCharacter(bool backwards)
        {
            // The text of a viewer cannot be changed.
        }

        /// <inheritdoc/>
        public void DeleteRange(int start, int length)
        {
            // The text of a viewer cannot be changed.
        }

        /// <inheritdoc/>
        public void InsertText(string text)
        {
            // The text of a viewer cannot be changed.
        }

        /// <inheritdoc/>
        public void SelectAll() => owner.SelectAll();

        /// <inheritdoc/>
        public void BreakUndoUnit()
        {
            // A viewer has no undo.
        }
    }
}
