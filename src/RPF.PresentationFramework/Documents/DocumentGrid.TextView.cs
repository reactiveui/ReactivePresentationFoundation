// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/DocumentGrid.cs.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace MS.Internal.Documents;

/// <summary>
/// The text of the document grid: the text view of the pages in view, bringing the selection and the caret into view, the zoom that keeps the selection in
/// the middle, and the rubber band selection, which the grid turns on for a click with Alt.
/// </summary>
internal sealed partial class DocumentGrid
{
    /// <summary>The space that a caret gets on each side when it is brought into view, as WPF's caret element gives it.</summary>
    private const double CaretPaddingWidth = 5.0;

    /// <summary>The text container of the content, or null before it is asked for.</summary>
    private ITextContainer? _textContainer;

    /// <summary>The text view of the pages in view, or null before it is asked for.</summary>
    private MultiPageTextView? _textView;

    /// <summary>Whether the grid waits for a layout to bring the selection into the middle of the viewport after a zoom.</summary>
    private bool _zoomLayoutAttached;

    /// <summary>The rubber band selector while the rubber band selection mode is on, else null.</summary>
    private RubberbandSelector? _rubberBandSelector;

    /// <summary>Initializes static members of the <see cref="DocumentGrid"/> class: the grid handles the requests to bring a rectangle of itself into view.</summary>
    static DocumentGrid() => EventManager.RegisterClassHandler(typeof(DocumentGrid), RequestBringIntoViewEvent, new RequestBringIntoViewEventHandler(OnRequestBringIntoView));

    /// <inheritdoc/>
    public ITextContainer? TextContainer => _textContainer ??= (Content as IServiceProvider)?.GetService(typeof(ITextContainer)) as ITextContainer;

    /// <inheritdoc/>
    public ITextView? TextView
    {
        get
        {
            if (_textView is null && TextContainer is { } container)
            {
                _textView = new(this, this, container);
            }

            return _textView;
        }
    }

    /// <summary>Gets a value indicating whether the rubber band selection mode is on.</summary>
    internal bool IsRubberbandMode => _rubberBandSelector is not null;

    /// <inheritdoc/>
    public void MakeSelectionVisible()
    {
        if (GetSelectionStart() is not { } start)
        {
            return;
        }

        // The position looks into the selection, so that the selected text shows.
        var position = start.CreatePointer(LogicalDirection.Forward);
        MakeContentPositionVisible(new(null, position as ContentPosition, Rect.Empty));
    }

    /// <summary>Gets the page that a point of the grid is on.</summary>
    /// <param name="point">The point, in the coordinates of the grid.</param>
    /// <returns>The page, or null when the point is not on a page.</returns>
    internal DocumentPage? GetDocumentPageFromPoint(Point point) => GetDocumentPageViewFromPoint(point)?.DocumentPage;

    /// <summary>Finds the page view at a point.</summary>
    /// <param name="point">The point, in the coordinates of the grid.</param>
    /// <returns>The page view, or null.</returns>
    /// <remarks>
    /// WPF hits the page border that its grid draws behind each page; RPF draws none, so a point over a part of a page without content is found by the bounds of
    /// the page views.
    /// </remarks>
    internal DocumentPageView? GetDocumentPageViewFromPoint(Point point)
    {
        DependencyObject? current = VisualTreeHelper.HitTest(this, point)?.VisualHit;
        while (current is not null)
        {
            if (current is DocumentPageView page)
            {
                return page;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        var pageViews = _pageViews;
        for (var index = 0; pageViews is not null && index < pageViews.Count; index++)
        {
            var view = pageViews[index];
            if (view.Visibility == Visibility.Visible && TransformToDescendant(view) is { } transform && new Rect(view.RenderSize).Contains(transform.Transform(point)))
            {
                return view;
            }
        }

        return null;
    }

    /// <summary>
    /// Scrolls a caret into view as little as possible, as WPF's caret element does for a text view whose render scope scrolls: the caret and a little space
    /// on each side come into the viewport.
    /// </summary>
    /// <param name="position">The position of the caret.</param>
    /// <returns>Whether the position is in a page in view; otherwise nothing moved.</returns>
    internal bool BringCaretIntoView(ITextPointer position)
    {
        if (!TextViewContains(position))
        {
            return false;
        }

        var caret = TextView!.GetRectangleFromTextPosition(position);
        if (caret == Rect.Empty || caret.Height <= 0)
        {
            return true;
        }

        BringRectIntoViewMinimally(new(caret.X - CaretPaddingWidth, caret.Y, (CaretPaddingWidth * Half) + SystemParameters.CaretWidth, caret.Height));
        return true;
    }

    /// <summary>Turns the rubber band selection mode on for a click with Alt, and off for a click without Alt, as WPF's grid does.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonDown(e);
        UpdateRubberbandMode((Keyboard.Modifiers & ModifierKeys.Alt) != 0);
    }

    /// <summary>Brings a rectangle of the grid into view when the request is for the grid itself, as the caret of WPF's text editor asks.</summary>
    /// <param name="sender">The grid that the event passes.</param>
    /// <param name="args">The event data.</param>
    private static void OnRequestBringIntoView(object sender, RequestBringIntoViewEventArgs args)
    {
        if (sender is DocumentGrid senderGrid && ReferenceEquals(args.TargetObject, senderGrid))
        {
            args.Handled = true;
            senderGrid.MakeIPVisible(args.TargetRect);
        }
    }

    /// <summary>Forgets the text container and the text view, because the content changed.</summary>
    private void ResetTextView()
    {
        _textContainer = null;
        _textView = null;
        if (_zoomLayoutAttached)
        {
            _zoomLayoutAttached = false;
            LayoutUpdated -= OnZoomLayoutUpdated;
        }

        EndRubberbandMode();
    }

    /// <summary>Tells the text view that the page views changed.</summary>
    private void UpdateTextViewPages() => _textView?.OnPagesUpdated();

    /// <summary>Tells the text view that the pages moved or were scaled.</summary>
    private void UpdateTextView() => _textView?.OnPageLayoutChanged();

    /// <summary>Gets the start of the selection of the viewer, or the caret when nothing is selected.</summary>
    /// <returns>The position, or null when the viewer has no selection.</returns>
    private ITextPointer? GetSelectionStart() => _documentViewerOwner?.SelectionStart;

    /// <summary>Gets the start of the selection when it is on a page in view.</summary>
    /// <returns>The position, or null.</returns>
    private ITextPointer? GetVisibleSelection() => GetSelectionStart() is { } start && TextViewContains(start) ? start : null;

    /// <summary>Gets the number of the page in view that holds the selection.</summary>
    /// <param name="selection">The start of the selection, which a page in view holds.</param>
    /// <returns>The zero-based page number.</returns>
    private int GetPageNumberForVisibleSelection(ITextPointer selection) => _textView?.GetPageViewFromPosition(selection)?.PageNumber ?? _firstVisiblePageNumber;

    /// <summary>Gets the point that the layout is built around: the top left corner of the selection when it is in view, else the top left corner of the grid.</summary>
    /// <returns>The point, in the coordinates of the grid.</returns>
    private Point GetActiveFocusPoint() =>
        GetVisibleSelection() is { } selection && TextView!.GetRectangleFromTextPosition(selection) is var selectionRect && selectionRect != Rect.Empty
            ? new(selectionRect.Left, selectionRect.Top)
            : default;

    /// <summary>Gets whether the text view holds a position: it is valid and a page in view holds the position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>Whether the position is in view.</returns>
    private bool TextViewContains(ITextPointer position) => TextView is { IsValid: true } view && view.Contains(position);

    /// <summary>Scrolls an insertion point into view when it is not fully in view, as little as possible.</summary>
    /// <param name="r">The rectangle of the insertion point, in the coordinates of the extent.</param>
    private void MakeIPVisible(Rect r)
    {
        if (r == Rect.Empty || TextView is null)
        {
            return;
        }

        Rect viewportRect = new(HorizontalOffset, VerticalOffset, ViewportWidth, ViewportHeight);
        if (viewportRect.Contains(r))
        {
            return;
        }

        if (r.X < HorizontalOffset)
        {
            SetHorizontalOffsetInternal(r.X);
        }
        else if (r.X > HorizontalOffset + ViewportWidth)
        {
            SetHorizontalOffsetInternal(HorizontalOffset + (r.X - (HorizontalOffset + ViewportWidth)));
        }

        if (r.Y < VerticalOffset)
        {
            SetVerticalOffsetInternal(r.Y);
        }
        else if (r.Y + r.Height > VerticalOffset + ViewportHeight)
        {
            SetVerticalOffsetInternal(VerticalOffset + (r.Y + r.Height - (VerticalOffset + ViewportHeight)));
        }
    }

    /// <summary>Scrolls a rectangle of the grid into the viewport as little as possible, as WPF's text view does for a render scope that scrolls.</summary>
    /// <param name="rect">The rectangle, in the coordinates of the grid.</param>
    private void BringRectIntoViewMinimally(Rect rect)
    {
        Rect viewport = new(HorizontalOffset, VerticalOffset, ViewportWidth, ViewportHeight);
        rect.X += viewport.X;
        rect.Y += viewport.Y;
        SetHorizontalOffset(ScrollContentPresenter.ComputeScrollOffsetWithMinimalScroll(viewport.Left, viewport.Right, rect.Left, rect.Right));
        SetVerticalOffset(ScrollContentPresenter.ComputeScrollOffsetWithMinimalScroll(viewport.Top, viewport.Bottom, rect.Top, rect.Bottom));
    }

    /// <summary>Brings the selection into the middle of the viewport once the layout of a zoom completed.</summary>
    /// <param name="sender">The grid.</param>
    /// <param name="args">The event data.</param>
    private void OnZoomLayoutUpdated(object? sender, EventArgs args)
    {
        _zoomLayoutAttached = false;
        LayoutUpdated -= OnZoomLayoutUpdated;
        if (GetVisibleSelection() is { } selection)
        {
            MakeRectVisible(TextView!.GetRectangleFromTextPosition(selection), true);
        }
    }

    /// <summary>Scales the pages and keeps the selection in view: the page of the selection comes into view, and after the layout the selection is centred.</summary>
    /// <param name="scale">The new scale.</param>
    /// <returns>Whether the selection was in view; otherwise nothing changed.</returns>
    private bool ZoomAroundSelection(double scale)
    {
        if (GetVisibleSelection() is not { } selection)
        {
            return false;
        }

        var selectionPage = GetPageNumberForVisibleSelection(selection);
        UpdateLayoutScale(scale);
        MakePageVisible(selectionPage);
        if (!_zoomLayoutAttached)
        {
            _zoomLayoutAttached = true;
            LayoutUpdated += OnZoomLayoutUpdated;
        }

        return true;
    }

    /// <summary>Turns the rubber band selection mode on or off.</summary>
    /// <param name="altKeyDown">Whether Alt is held.</param>
    private void UpdateRubberbandMode(bool altKeyDown)
    {
        if (altKeyDown && _rubberBandSelector is null)
        {
            if ((Content as IServiceProvider)?.GetService(typeof(RubberbandSelector)) is not RubberbandSelector selector)
            {
                return;
            }

            // The viewer is focused and its selection cleared before the rectangle is drawn.
            _ = _documentViewerOwner?.Focus();
            _documentViewerOwner?.ClearTextSelection();
            _rubberBandSelector = selector;
            selector.AttachRubberbandSelector(this);
        }
        else if (!altKeyDown && _rubberBandSelector is not null)
        {
            EndRubberbandMode();
        }
    }

    /// <summary>Leaves the rubber band selection mode and removes the rectangle.</summary>
    private void EndRubberbandMode()
    {
        _rubberBandSelector?.DetachRubberbandSelector();
        _rubberBandSelector = null;
    }
}
