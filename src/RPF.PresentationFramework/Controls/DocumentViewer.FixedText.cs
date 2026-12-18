// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.Documents;

namespace System.Windows.Controls;

/// <content>Selection, copy and find over the text of a fixed document or fixed document sequence.</content>
public partial class DocumentViewer
{
    /// <summary>The name of the template part that holds the find tool bar.</summary>
    private const string FindToolBarHostName = "PART_FindToolBarHost";

    /// <summary>The position where the selection by the mouse started, or null while the mouse is not selecting.</summary>
    private ITextPointer? _selectionAnchor;

    /// <summary>What a drag extends the selection by.</summary>
    private FixedSelectionUnit _selectionUnit;

    /// <summary>The word or paragraph that a double or triple click selected, or null after a single click.</summary>
    private FixedTextRange? _selectionOrigin;

    /// <summary>Gets the access to the text of the document, or null when the document has none, such as a flow document.</summary>
    internal FixedTextContainer? FixedText => (Document as IServiceProvider)?.GetService(typeof(FixedTextContainer)) as FixedTextContainer;

    /// <summary>Gets the start of the selection of the text of the document, or the caret when nothing is selected; null when there is neither.</summary>
    internal ITextPointer? SelectionStart => FixedText is { } container ? container.Selection?.Start ?? container.SelectionActive : null;

    /// <summary>Gets the controller of the find tool bar.</summary>
    internal FindToolBarController FindController => field ??= new(new FixedFindTarget(this));

    /// <summary>Gets a value indicating whether text of the document is selected.</summary>
    internal bool HasFixedSelection => FixedText?.Selection is not null || FlowSelection?.HasSelection == true;

    /// <summary>Gets the pages that are in view.</summary>
    /// <returns>The page indices, in order.</returns>
    internal List<int> GetVisiblePages()
    {
        List<int> pages = [];
        foreach (var view in PageViews)
        {
            if (view.DocumentPage != DocumentPage.Missing && view.PageNumber >= 0)
            {
                pages.Add(view.PageNumber);
            }
        }

        return pages;
    }

    /// <summary>Gets the fixed page that a page view shows.</summary>
    /// <param name="pageNumber">The page index.</param>
    /// <returns>The page, or null when the page is not in view or is not a fixed page.</returns>
    internal FixedPage? GetFixedPage(int pageNumber)
    {
        foreach (var view in PageViews)
        {
            if (view.PageNumber == pageNumber && view.DocumentPage != DocumentPage.Missing)
            {
                return FindFixedPage(view.DocumentPage.Visual);
            }
        }

        return null;
    }

    /// <summary>Clears the selection of the text of the document.</summary>
    internal void ClearTextSelection() => FixedText?.Select(null);

    /// <summary>Selects all text of the document.</summary>
    internal void SelectAllFixedText() => FixedText?.Select(FixedText.GetAllRange() is { } all ? all with { IncludesFlowEnd = true } : null);

    /// <summary>Copies the selected text of the document to the clipboard.</summary>
    internal void CopyFixedSelection()
    {
        if (FlowSelection is { } flow)
        {
            flow.Copy();
            return;
        }

        if (FixedText is not { Selection: { } selection } container)
        {
            return;
        }

        Clipboard.SetDataObject(FixedRichCopy.Create(container, selection), true);
    }

    /// <summary>Finds the fixed page of a page visual.</summary>
    /// <param name="visual">The visual of a document page.</param>
    /// <returns>The page, or null when the visual holds none.</returns>
    private static FixedPage? FindFixedPage(Visual? visual)
    {
        if (visual is FixedPage page)
        {
            return page;
        }

        for (var index = 0; visual is not null && index < VisualTreeHelper.GetChildrenCount(visual); index++)
        {
            if (FindFixedPage(VisualTreeHelper.GetChild(visual, index) as Visual) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Gets the squared distance from a point to a rectangle.</summary>
    /// <param name="bounds">The rectangle.</param>
    /// <param name="point">The point.</param>
    /// <returns>The squared distance, zero when the point is inside the rectangle.</returns>
    private static double GetSquaredDistance(Rect bounds, Point point)
    {
        var dx = Math.Max(Math.Max(bounds.Left - point.X, point.X - bounds.Right), 0.0);
        var dy = Math.Max(Math.Max(bounds.Top - point.Y, point.Y - bounds.Bottom), 0.0);
        return (dx * dx) + (dy * dy);
    }

    /// <summary>Starts a selection by the mouse when the mouse is over text: a click puts the anchor, a double click selects a word and a triple click a paragraph.</summary>
    /// <param name="point">The point in the coordinates of the viewer.</param>
    /// <param name="clickCount">The number of clicks in a row.</param>
    private void BeginFixedSelection(Point point, int clickCount)
    {
        if (FixedText is not { } container)
        {
            return;
        }

        _selectionUnit = FixedSelectionUnit.Character;
        _selectionAnchor = null;
        if (GetFixedPosition(container, point, false) is not { } position)
        {
            container.Select(null);
            return;
        }

        var shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
        if (shift && container.SelectionAnchor is { } existing)
        {
            _selectionAnchor = existing;
            container.Select(existing, position);
            return;
        }

        _selectionUnit = shift ? FixedSelectionUnit.Character : GetUnit(clickCount);
        _selectionOrigin = GetUnitRange(position);
        if (_selectionOrigin is { } origin)
        {
            _selectionAnchor = origin.Start;
            container.Select(origin.Start, origin.End);
            return;
        }

        _selectionAnchor = position;
        container.Select(position, position);
    }

    /// <summary>Extends the selection by the mouse to a point.</summary>
    /// <param name="point">The point in the coordinates of the viewer.</param>
    private void ExtendFixedSelection(Point point)
    {
        if (_selectionAnchor is not { } anchor || FixedText is not { } container || GetFixedPosition(container, point, true) is not { } position)
        {
            return;
        }

        if (_selectionUnit == FixedSelectionUnit.Character || _selectionOrigin is not { } origin || GetUnitRange(position) is not { } unit)
        {
            container.Select(anchor, position);
            return;
        }

        if (position.CompareTo(origin.Start) < 0)
        {
            container.Select(origin.End, unit.Start);
        }
        else
        {
            container.Select(origin.Start, unit.End);
        }
    }

    /// <summary>Gets the position of the text that is nearest to a point.</summary>
    /// <param name="container">The text of the document.</param>
    /// <param name="point">The point in the coordinates of the viewer.</param>
    /// <param name="nearest">Whether a point outside every page is given the position of the page nearest to it; otherwise there is no position.</param>
    /// <returns>The position, or null when there is no text at the point.</returns>
    private ITextPointer? GetFixedPosition(FixedTextContainer container, Point point, bool nearest)
    {
        var nearestPage = -1;
        var nearestPoint = default(Point);
        var nearestDistance = double.MaxValue;
        foreach (var view in PageViews)
        {
            if (view.PageNumber < 0 || FindFixedPage(view.DocumentPage.Visual) is not { } page || TransformToDescendant(page) is not { } transform)
            {
                continue;
            }

            var local = transform.Transform(point);
            var bounds = new Rect(page.RenderSize);
            if (bounds.Contains(local))
            {
                return container.GetTextView(view.PageNumber).GetPointerFromPoint(local, true);
            }

            var distance = GetSquaredDistance(bounds, local);
            if (nearest && distance < nearestDistance)
            {
                nearestPage = view.PageNumber;
                nearestPoint = local;
                nearestDistance = distance;
            }
        }

        return nearestPage < 0 ? null : container.GetTextView(nearestPage).GetPointerFromPoint(nearestPoint, true);
    }

    /// <summary>Lets the find tool bar search the fixed text of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    private sealed class FixedFindTarget(DocumentViewer viewer) : IFindTarget
    {
        /// <inheritdoc/>
        public bool CanFind => viewer.FixedText is not null || viewer.FlowSelection is not null;

        /// <inheritdoc/>
        public void FocusForFind() => viewer.Focus();

        /// <inheritdoc/>
        public bool FindAndShow(FindToolBar findToolBar)
        {
            if (viewer.FlowSelection is { } flow)
            {
                return new FlowFindTarget(new FlowViewerFindSurface(viewer, flow)).FindAndShow(findToolBar);
            }

            if (viewer.FixedText is not { } container || container.GetAllRange() is not { } whole)
            {
                return false;
            }

            var flags = DocumentViewerHelper.GetFlags(findToolBar);
            var culture = DocumentViewerHelper.GetDocumentCultureInfo(viewer.Document as DependencyObject);
            var from = GetStart(container, findToolBar, flags, culture, whole);
            var found = findToolBar.SearchUp
                ? container.Find(findToolBar.SearchText, flags, culture, whole.Start, from)
                : container.Find(findToolBar.SearchText, flags, culture, from, whole.End);
            if (found is not { } result)
            {
                return false;
            }

            container.Select(result);

            // As WPF's viewer does after a find, the grid brings the selection into view: it goes to the page of the match and scrolls the match into the viewport.
            viewer._documentScrollInfo.MakeSelectionVisible();
            return true;
        }

        /// <summary>Gets where the search starts: after the selection when it is the match that was found last, else at its start, else at the edge of the view.</summary>
        /// <param name="container">The text of the document.</param>
        /// <param name="findToolBar">The find tool bar.</param>
        /// <param name="flags">The search flags.</param>
        /// <param name="culture">The culture of the document.</param>
        /// <param name="whole">The range of all text.</param>
        /// <returns>The position to search from.</returns>
        private ITextPointer GetStart(FixedTextContainer container, FindToolBar findToolBar, FindFlags flags, CultureInfo culture, FixedTextRange whole)
        {
            var up = findToolBar.SearchUp;
            if (container.Selection is not { } selection)
            {
                return GetViewAnchor(container, up, whole);
            }

            var current = container.Find(findToolBar.SearchText, flags & ~FindFlags.FindInReverse, culture, selection.Start, selection.End);
            var selected = current == selection;
            return selected == up ? selection.Start : selection.End;
        }

        /// <summary>Gets the position at the edge of the view where a search starts when nothing is selected.</summary>
        /// <param name="container">The text of the document.</param>
        /// <param name="up">Whether the search goes up.</param>
        /// <param name="whole">The range of all text.</param>
        /// <returns>The start of the first page in view, or the end of the last page in view when the search goes up.</returns>
        private ITextPointer GetViewAnchor(FixedTextContainer container, bool up, FixedTextRange whole)
        {
            var pages = viewer.GetVisiblePages();
            if (pages.Count == 0)
            {
                return up ? whole.End : whole.Start;
            }

            var page = up ? pages[^1] : pages[0];
            var runs = container.GetRuns(page);
            if (runs.Count == 0)
            {
                return up ? whole.End : whole.Start;
            }

            return container.CreateFrozenPointer(up ? new(page, runs.Count - 1, runs[^1].Text.Length) : new(page, 0, 0), LogicalDirection.Forward);
        }
    }
}
