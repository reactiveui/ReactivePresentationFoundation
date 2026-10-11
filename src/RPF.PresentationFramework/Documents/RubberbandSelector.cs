// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/RubberbandSelector.cs.
using System.Windows.Input;
using MS.Internal.Annotations.Anchoring;
using MS.Internal.Documents;

namespace System.Windows.Documents;

/// <summary>
/// Selects a rectangle of a fixed page by dragging the mouse and copies what the rectangle covers: its text, line by line, and an image of the area.
/// The document grid of a viewer attaches it while the rubber band selection mode is on: the mouse is handled on the grid, and Copy on the viewer.
/// </summary>
internal sealed partial class RubberbandSelector
{
    /// <summary>The line break after each line of the copied text.</summary>
    private const string LineBreak = "\r\n";

    /// <summary>The element that the selector is attached to, which takes the mouse.</summary>
    private FrameworkElement? _scope;

    /// <summary>The element that takes the focus and the Copy command: the viewer of a document grid, else the scope.</summary>
    private FrameworkElement? _uiScope;

    /// <summary>The index of the page that is selected on.</summary>
    private int _pageIndex;

    /// <summary>The point where the drag started, in the coordinates of the page.</summary>
    private Point _origin;

    /// <summary>Whether the left button is down and the rectangle is drawn.</summary>
    private bool _isSelecting;

    /// <summary>The command binding of Copy that the selector added to the viewer.</summary>
    private CommandBinding? _copyBinding;

    /// <summary>Gets the page that is selected on, or null.</summary>
    internal FixedPage? Page { get; private set; }

    /// <summary>Gets the rectangle in the coordinates of the page, or an empty rectangle.</summary>
    internal Rect SelectionRect { get; private set; } = Rect.Empty;

    /// <summary>Gets a value indicating whether a rectangle is selected.</summary>
    internal bool HasSelection => Page is not null && !SelectionRect.IsEmpty;

    /// <summary>Gets the text of the document of the viewer of the grid that the selector is attached to, or null.</summary>
    private FixedTextContainer? TextContainer => (_scope as DocumentGrid)?.DocumentViewerOwner?.FixedText;

    /// <summary>Removes the selected rectangle.</summary>
    internal void ClearSelection()
    {
        var page = HasSelection ? Page : null;
        if (page is not null)
        {
            Page = null;
            UpdateHighlightVisual(page);
        }

        SelectionRect = Rect.Empty;
    }

    /// <summary>Starts selecting with the mouse on an element, and lets the Copy command of its viewer copy the rectangle.</summary>
    /// <param name="scope">The element, which is a document grid.</param>
    internal void AttachRubberbandSelector(FrameworkElement scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ClearSelection();
        var uiScope = (scope as DocumentGrid)?.DocumentViewerOwner ?? scope;
        scope.MouseLeftButtonDown += OnLeftMouseDown;
        scope.MouseLeftButtonUp += OnLeftMouseUp;
        scope.MouseMove += OnMouseMove;
        scope.QueryCursor += OnQueryCursor;
        _copyBinding = new(ApplicationCommands.Copy, OnCopy, QueryCopy);
        _ = uiScope.CommandBindings.Add(_copyBinding);
        _scope = scope;
        _uiScope = uiScope;
    }

    /// <summary>Stops selecting with the mouse and removes the selected rectangle.</summary>
    internal void DetachRubberbandSelector()
    {
        ClearSelection();
        if (_scope is not { } scope)
        {
            return;
        }

        scope.MouseLeftButtonDown -= OnLeftMouseDown;
        scope.MouseLeftButtonUp -= OnLeftMouseUp;
        scope.MouseMove -= OnMouseMove;
        scope.QueryCursor -= OnQueryCursor;
        if (_copyBinding is not null)
        {
            _uiScope?.CommandBindings.Remove(_copyBinding);
            _copyBinding = null;
        }

        _scope = null;
        _uiScope = null;
    }

    /// <summary>Makes a point lie on the page and draws the rectangle from the origin to it.</summary>
    /// <param name="e">The mouse event, whose position gives the point.</param>
    private void ExtendSelection(MouseEventArgs e)
    {
        if (Page is not { } page)
        {
            return;
        }

        var point = e.GetPosition(page);
        var size = page.RenderSize;
        var clamped = new Point(Math.Clamp(point.X, 0, size.Width), Math.Clamp(point.Y, 0, size.Height));
        SelectionRect = new(_origin, clamped);
        UpdateHighlightVisual(page);
    }

    /// <summary>Draws the rectangle of a page again.</summary>
    /// <param name="page">The page.</param>
    private void UpdateHighlightVisual(FixedPage page) => HighlightVisual.GetHighlightVisual(page)?.UpdateRubberbandSelection(this);

    /// <summary>Gets the fixed page under a point of the grid, as WPF's selector asks its grid for the document page at the point.</summary>
    /// <param name="point">The point, in the coordinates of the grid.</param>
    /// <returns>The page number and the page, or null when the point is not over a fixed page.</returns>
    private (int Index, FixedPage Page)? GetFixedPageFromPoint(Point point)
    {
        if (_scope is not DocumentGrid grid || grid.GetDocumentPageViewFromPoint(point) is not { PageNumber: >= 0 } view)
        {
            return null;
        }

        return FixedAnnotationSupport.GetFixedPage(view) is { } page ? (view.PageNumber, page) : null;
    }

    /// <summary>Copies the text and an image of the rectangle to the clipboard.</summary>
    /// <param name="sender">The viewer.</param>
    /// <param name="e">The command data.</param>
    private void OnCopy(object sender, ExecutedRoutedEventArgs e)
    {
        if (!HasSelection || SelectionRect.Width <= 0 || SelectionRect.Height <= 0)
        {
            return;
        }

        var text = GetText();
        var dataObject = new DataObject();
        dataObject.SetData(DataFormats.Text, text, true);
        dataObject.SetData(DataFormats.UnicodeText, text, true);
        if (Page is { } page)
        {
            dataObject.SetData(DataFormats.Bitmap, RenderArea(page, SelectionRect).GetEncodedBytes(), true);
        }

        Clipboard.SetDataObject(dataObject, true);
    }

    /// <summary>Enables Copy while a rectangle is selected.</summary>
    /// <param name="sender">The viewer.</param>
    /// <param name="e">The query.</param>
    private void QueryCopy(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = e.CanExecute || HasSelection;
    }

    /// <summary>Starts a rectangle where the left button went down on a page.</summary>
    /// <param name="sender">The grid.</param>
    /// <param name="e">The mouse event.</param>
    private void OnLeftMouseDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (_scope is not { } scope || GetFixedPageFromPoint(e.GetPosition(scope)) is not var (index, page))
        {
            return;
        }

        _ = _uiScope?.Focus();
        _ = scope.CaptureMouse();
        ClearSelection();
        Page = page;
        _isSelecting = true;
        _origin = e.GetPosition(page);
        _pageIndex = index;
    }

    /// <summary>Ends the rectangle where the left button went up.</summary>
    /// <param name="sender">The grid.</param>
    /// <param name="e">The mouse event.</param>
    private void OnLeftMouseUp(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        _scope?.ReleaseMouseCapture();
        if (!_isSelecting)
        {
            return;
        }

        _isSelecting = false;
        ExtendSelection(e);
    }

    /// <summary>Stretches the rectangle while the left button is down.</summary>
    /// <param name="sender">The grid.</param>
    /// <param name="e">The mouse event.</param>
    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        e.Handled = true;
        if (e.LeftButton == MouseButtonState.Released)
        {
            _isSelecting = false;
        }
        else if (_isSelecting)
        {
            ExtendSelection(e);
        }
    }

    /// <summary>Shows a cross over a page while the rectangle is drawn, and an arrow elsewhere.</summary>
    /// <param name="sender">The grid.</param>
    /// <param name="e">The cursor query.</param>
    private void OnQueryCursor(object sender, QueryCursorEventArgs e)
    {
        e.Cursor = _isSelecting || (_scope is { } scope && GetFixedPageFromPoint(e.GetPosition(scope)) is not null) ? Cursors.Cross : Cursors.Arrow;
        e.Handled = true;
    }
}
